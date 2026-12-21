namespace CCChaos.Engine.Containers;

public enum TransferOutcome
{
    Moved,
    PartiallyMoved,
    Refused,
    Invalid,
}

public readonly record struct TransferResult(TransferOutcome Outcome, int Moved, int Remaining)
{
    public bool Changed => Moved > 0;
}

/// <summary>
/// Transferência atômica entre dois contêineres. A política do destino decide aceitação e
/// capacidade. Uma recusa não altera nenhum dos dois lados.
/// </summary>
public static class ContainerTransfer
{
    public static TransferResult Transfer(ItemContainer source, int sourceIndex,
        ItemContainer destination, int destinationIndex, int requestedQuantity)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(destination);
        if ((uint)sourceIndex >= (uint)source.Capacity || (uint)destinationIndex >= (uint)destination.Capacity)
            return new(TransferOutcome.Invalid, 0, 0);
        if (requestedQuantity <= 0)
            return new(TransferOutcome.Invalid, 0, 0);

        ItemStack? from = source.Slots[sourceIndex];
        if (from is null) return new(TransferOutcome.Refused, 0, 0);
        int quantity = Math.Min(requestedQuantity, from.Quantity);
        ItemStack? to = destination.Slots[destinationIndex];
        if (to is not null && !destination.Policy.CanStack(to, from))
            return new(TransferOutcome.Refused, 0, 0);
        if (!destination.Policy.Accepts(from.ItemId))
            return new(TransferOutcome.Refused, 0, 0);

        int maximum = destination.Policy.MaxStack(from.ItemId);
        if (maximum <= 0) return new(TransferOutcome.Refused, 0, 0);
        int capacity = maximum - (to?.Quantity ?? 0);
        int moved = Math.Min(quantity, capacity);
        if (moved <= 0) return new(TransferOutcome.Refused, 0, 0);

        ItemStack sourceRemainder = from.Quantity == moved ? null! : from.WithQuantity(from.Quantity - moved);
        ItemStack destinationStack = to is null ? from.WithQuantity(moved) : to.WithQuantity(to.Quantity + moved);

        // Valida os dois candidatos antes de qualquer mutação observável.
        destination.ValidateStack(destinationStack, destinationIndex);
        source.ValidateStack(sourceRemainder, sourceIndex);
        if (!source.TrySet(sourceIndex, sourceRemainder))
            return new(TransferOutcome.Invalid, 0, 0);
        if (!destination.TrySet(destinationIndex, destinationStack))
        {
            // A validação anterior garante que este ramo não deveria ocorrer; revertemos para
            // preservar a atomicidade se uma política stateful mudar entre as chamadas.
            source.TrySet(sourceIndex, from);
            return new(TransferOutcome.Invalid, 0, 0);
        }

        int remaining = from.Quantity - moved;
        return new(remaining == 0 ? TransferOutcome.Moved : TransferOutcome.PartiallyMoved,
            moved, remaining);
    }

    public static TransferResult TransferAll(ItemContainer source, int sourceIndex,
        ItemContainer destination, int destinationIndex)
    {
        ArgumentNullException.ThrowIfNull(source);
        if ((uint)sourceIndex >= (uint)source.Capacity) return new(TransferOutcome.Invalid, 0, 0);
        ItemStack? stack = source.Slots[sourceIndex];
        return stack is null
            ? new(TransferOutcome.Refused, 0, 0)
            : Transfer(source, sourceIndex, destination, destinationIndex, stack.Quantity);
    }
}

public enum ContainerTransactionFailure
{
    None,
    InvalidSlot,
    InvalidQuantity,
    MissingStack,
    RejectedItem,
    IncompatibleStack,
    InsufficientCapacity,
    InsufficientQuantity,
    StaleState,
}

public readonly record struct ContainerOperationResult(ContainerTransactionFailure Failure, int Quantity)
{
    public bool Succeeded => Failure == ContainerTransactionFailure.None;
}

public readonly record struct ContainerCommitResult(ContainerTransactionFailure Failure, int ContainersCommitted)
{
    public bool Succeeded => Failure == ContainerTransactionFailure.None;
    public static ContainerCommitResult Success(int containersCommitted) =>
        new(ContainerTransactionFailure.None, containersCommitted);
    public static ContainerCommitResult Refused(ContainerTransactionFailure failure) =>
        new(failure, 0);
}

/// <summary>
/// Plano transacional de operações sobre um ou mais contêineres. As operações são preparadas
/// em cópias de trabalho e validadas imediatamente; nenhum contêiner real muda até
/// <see cref="Commit"/>. O commit valida todas as revisões esperadas e todos os candidatos
/// antes de aplicar qualquer snapshot, recusando o plano inteiro se algum contêiner tiver
/// mudado desde o preparo, se houver estado obsoleto ou se um candidato deixar de ser válido.
/// </summary>
public sealed class ContainerTransaction
{
    private sealed class Entry
    {
        public Entry(ItemContainer container)
        {
            Container = container;
            ExpectedRevision = container.Revision;
            Initial = new ItemStack?[container.Capacity];
            for (int index = 0; index < container.Capacity; index++)
                Initial[index] = container.Slots[index];
            Working = (ItemStack?[])Initial.Clone();
        }

        public ItemContainer Container { get; }
        public long ExpectedRevision { get; }
        public ItemStack?[] Initial { get; }
        public ItemStack?[] Working { get; set; }
        public bool Changed => !SlotsEqual(Initial, Working);
    }

    private readonly List<Entry> _entries = new();
    private readonly Dictionary<ItemContainer, Entry> _byContainer = new();
    private bool _committed;

    public static ContainerTransaction Begin() => new();

    private ContainerTransaction()
    {
    }

    /// <summary>Adiciona a pilha inteira em slots compatíveis e/ou vazios; não aceita adição parcial.</summary>
    public ContainerOperationResult Add(ItemContainer container, ItemStack stack)
    {
        ArgumentNullException.ThrowIfNull(container);
        ArgumentNullException.ThrowIfNull(stack);
        if (!container.Policy.Accepts(stack.ItemId))
            return new(ContainerTransactionFailure.RejectedItem, 0);
        int maximum = container.Policy.MaxStack(stack.ItemId);
        if (maximum <= 0) return new(ContainerTransactionFailure.RejectedItem, 0);

        Entry entry = GetEntry(container);
        var candidate = (ItemStack?[])entry.Working.Clone();
        int remaining = stack.Quantity;
        for (int index = 0; index < candidate.Length && remaining > 0; index++)
        {
            if (candidate[index] is not ItemStack existing
                || !container.Policy.CanStack(existing, stack)) continue;
            int room = maximum - existing.Quantity;
            if (room <= 0) continue;
            int take = Math.Min(remaining, room);
            candidate[index] = existing.WithQuantity(existing.Quantity + take);
            remaining -= take;
        }
        for (int index = 0; index < candidate.Length && remaining > 0; index++)
        {
            if (candidate[index] is not null) continue;
            int take = Math.Min(remaining, maximum);
            candidate[index] = stack.WithQuantity(take);
            remaining -= take;
        }
        if (remaining > 0) return new(ContainerTransactionFailure.InsufficientCapacity, 0);

        ContainerTransactionFailure failure = ValidateCandidate(container, candidate);
        if (failure != ContainerTransactionFailure.None) return new(failure, 0);
        entry.Working = candidate;
        return new(ContainerTransactionFailure.None, stack.Quantity);
    }

    /// <summary>Remove uma quantidade exata de um slot; quantidade insuficiente recusa sem efeitos.</summary>
    public ContainerOperationResult Remove(ItemContainer container, int index, int quantity,
        out ItemStack? removed)
    {
        removed = null;
        ArgumentNullException.ThrowIfNull(container);
        if ((uint)index >= (uint)container.Capacity)
            return new(ContainerTransactionFailure.InvalidSlot, 0);
        if (quantity <= 0)
            return new(ContainerTransactionFailure.InvalidQuantity, 0);

        Entry entry = GetEntry(container);
        ItemStack? stack = entry.Working[index];
        if (stack is null) return new(ContainerTransactionFailure.MissingStack, 0);
        if (quantity > stack.Quantity)
            return new(ContainerTransactionFailure.InsufficientQuantity, 0);

        var candidate = (ItemStack?[])entry.Working.Clone();
        candidate[index] = quantity == stack.Quantity ? null : stack.WithQuantity(stack.Quantity - quantity);
        ContainerTransactionFailure failure = ValidateCandidate(container, candidate);
        if (failure != ContainerTransactionFailure.None) return new(failure, 0);
        entry.Working = candidate;
        removed = stack.WithQuantity(quantity);
        return new(ContainerTransactionFailure.None, quantity);
    }

    /// <summary>
    /// Move quantidade entre dois slots (inclusive entre slots do mesmo contêiner). A política
    /// do destino decide empilhamento e capacidade; o movimento pode ser parcial até o limite.
    /// </summary>
    public ContainerOperationResult Transfer(ItemContainer source, int sourceIndex,
        ItemContainer destination, int destinationIndex, int requestedQuantity)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(destination);
        if ((uint)sourceIndex >= (uint)source.Capacity
            || (uint)destinationIndex >= (uint)destination.Capacity)
            return new(ContainerTransactionFailure.InvalidSlot, 0);
        if (requestedQuantity <= 0)
            return new(ContainerTransactionFailure.InvalidQuantity, 0);
        if (ReferenceEquals(source, destination) && sourceIndex == destinationIndex)
            return new(ContainerTransactionFailure.InvalidSlot, 0);

        Entry sourceEntry = GetEntry(source);
        Entry destinationEntry = GetEntry(destination);
        ItemStack? from = sourceEntry.Working[sourceIndex];
        if (from is null) return new(ContainerTransactionFailure.MissingStack, 0);
        ItemStack? to = destinationEntry.Working[destinationIndex];
        if (to is not null && !destination.Policy.CanStack(to, from))
            return new(ContainerTransactionFailure.IncompatibleStack, 0);
        if (!destination.Policy.Accepts(from.ItemId))
            return new(ContainerTransactionFailure.RejectedItem, 0);
        int maximum = destination.Policy.MaxStack(from.ItemId);
        if (maximum <= 0) return new(ContainerTransactionFailure.RejectedItem, 0);
        int available = maximum - (to?.Quantity ?? 0);
        int moved = Math.Min(Math.Min(requestedQuantity, from.Quantity), available);
        if (moved <= 0) return new(ContainerTransactionFailure.InsufficientCapacity, 0);

        var sourceCandidate = (ItemStack?[])sourceEntry.Working.Clone();
        sourceCandidate[sourceIndex] = from.Quantity == moved ? null : from.WithQuantity(from.Quantity - moved);
        ItemStack destinationStack = to is null
            ? from.WithQuantity(moved)
            : to.WithQuantity(to.Quantity + moved);
        bool sameContainer = ReferenceEquals(sourceEntry, destinationEntry);
        var destinationCandidate = sameContainer
            ? (ItemStack?[])sourceCandidate.Clone()
            : (ItemStack?[])destinationEntry.Working.Clone();
        destinationCandidate[destinationIndex] = destinationStack;
        if (!sameContainer)
        {
            ContainerTransactionFailure failure = ValidateCandidate(source, sourceCandidate);
            if (failure != ContainerTransactionFailure.None) return new(failure, 0);
        }
        ContainerTransactionFailure destinationFailure =
            ValidateCandidate(destination, destinationCandidate);
        if (destinationFailure != ContainerTransactionFailure.None)
            return new(destinationFailure, 0);
        if (sameContainer)
        {
            sourceEntry.Working = destinationCandidate;
        }
        else
        {
            sourceEntry.Working = sourceCandidate;
            destinationEntry.Working = destinationCandidate;
        }
        return new(ContainerTransactionFailure.None, moved);
    }

    /// <summary>Indica se o preparo já produziria uma mudança observável neste contêiner.</summary>
    public bool HasChangesFor(ItemContainer container)
    {
        ArgumentNullException.ThrowIfNull(container);
        return _byContainer.TryGetValue(container, out Entry? entry) && entry.Changed;
    }

    /// <summary>Revalida revisões e candidatos sem aplicar nada; não consome o plano.</summary>
    public ContainerCommitResult Validate()
    {
        if (_committed) return ContainerCommitResult.Refused(ContainerTransactionFailure.StaleState);
        int changed = 0;
        foreach (Entry entry in _entries)
        {
            if (!entry.Changed) continue;
            if (entry.Container.Revision != entry.ExpectedRevision)
                return ContainerCommitResult.Refused(ContainerTransactionFailure.StaleState);
            ContainerTransactionFailure failure = ValidateCandidate(entry.Container, entry.Working);
            if (failure != ContainerTransactionFailure.None)
                return ContainerCommitResult.Refused(failure);
            changed++;
        }
        return ContainerCommitResult.Success(changed);
    }

    /// <summary>
    /// Aplica todos os snapshots explicitamente modificados somente se todas as revisões
    /// esperadas ainda forem atuais e todos os candidatos forem válidos. Um plano já
    /// confirmado não pode ser confirmado de novo.
    /// </summary>
    public ContainerCommitResult Commit()
    {
        ContainerCommitResult validation = Validate();
        if (!validation.Succeeded) return validation;
        foreach (Entry entry in _entries)
        {
            if (!entry.Changed) continue;
            if (entry.Container.Revision != entry.ExpectedRevision)
                return ContainerCommitResult.Refused(ContainerTransactionFailure.StaleState);
        }
        int committed = 0;
        foreach (Entry entry in _entries)
        {
            if (!entry.Changed) continue;
            entry.Container.ApplyValidatedSnapshot(entry.Working);
            committed++;
        }
        _committed = true;
        return ContainerCommitResult.Success(committed);
    }

    private Entry GetEntry(ItemContainer container)
    {
        if (!_byContainer.TryGetValue(container, out Entry? entry))
        {
            entry = new Entry(container);
            _byContainer.Add(container, entry);
            _entries.Add(entry);
        }
        return entry;
    }

    private static ContainerTransactionFailure ValidateCandidate(ItemContainer container, ItemStack?[] slots)
    {
        for (int index = 0; index < slots.Length; index++)
        {
            ItemStack? stack = slots[index];
            if (stack is null) continue;
            if (!container.Policy.Accepts(stack.ItemId))
                return ContainerTransactionFailure.RejectedItem;
            int maximum = container.Policy.MaxStack(stack.ItemId);
            if (maximum <= 0) return ContainerTransactionFailure.RejectedItem;
            if (stack.Quantity > maximum) return ContainerTransactionFailure.InsufficientCapacity;
        }
        return ContainerTransactionFailure.None;
    }

    private static bool SlotsEqual(ItemStack?[] left, ItemStack?[] right)
    {
        if (left.Length != right.Length) return false;
        for (int index = 0; index < left.Length; index++)
        {
            ItemStack? a = left[index];
            ItemStack? b = right[index];
            if (a is null || b is null)
            {
                if (a is not null || b is not null) return false;
                continue;
            }
            if (a.Quantity != b.Quantity || !a.HasSameKindAs(b)) return false;
        }
        return true;
    }
}

/// <summary>
/// Cursor de item único com compromisso atômico. A pilha em trânsito pertence ao cursor até
/// ser colocada por inteiro; cancelar devolve a pilha à origem por operação explícita do host.
/// Quando construído com uma política, acumula retiradas unitárias no cursor enquanto a
/// pilha clicada for empilhável e houver capacidade, sem exceder o máximo do item.
/// </summary>
public sealed class ContainerCursor
{
    private readonly IContainerPolicy? _policy;

    public ContainerCursor(IContainerPolicy? policy = null)
    {
        _policy = policy;
    }

    public ItemStack? Held { get; private set; }

    public bool TryPickup(ItemContainer container, int index, int quantity)
    {
        ArgumentNullException.ThrowIfNull(container);
        if ((uint)index >= (uint)container.Capacity || quantity <= 0) return false;
        ItemStack? stack = container.Slots[index];
        if (stack is null) return false;
        if (Held is null)
        {
            int taken = Math.Min(quantity, stack.Quantity);
            ItemStack? remainder = stack.Quantity == taken ? null : stack.WithQuantity(stack.Quantity - taken);
            ItemStack picked = stack.WithQuantity(taken);
            if (!container.TrySet(index, remainder)) return false;
            Held = picked;
            return true;
        }

        if (_policy is null || !_policy.CanStack(Held, stack)) return false;
        int maximum = _policy.MaxStack(Held.ItemId);
        int capacity = maximum - Held.Quantity;
        if (capacity <= 0) return false;
        int moved = Math.Min(quantity, Math.Min(stack.Quantity, capacity));
        if (moved <= 0) return false;
        ItemStack? sourceRemainder = stack.Quantity == moved ? null : stack.WithQuantity(stack.Quantity - moved);
        ItemStack grown = Held.WithQuantity(Held.Quantity + moved);
        if (!container.TrySet(index, sourceRemainder)) return false;
        Held = grown;
        return true;
    }

    public bool TryPlace(ItemContainer container, int index)
    {
        ArgumentNullException.ThrowIfNull(container);
        if (Held is not ItemStack held) return false;
        if (!CanPlaceWhole(container, index, held)) return false;
        var staging = new ItemContainer(1, container.Policy, [held]);
        TransferResult result = ContainerTransfer.Transfer(staging, 0, container, index, held.Quantity);
        if (result.Outcome != TransferOutcome.Moved) return false;
        Held = null;
        return true;
    }

    public bool TryReturn(ItemContainer container, int index)
    {
        ArgumentNullException.ThrowIfNull(container);
        if (Held is not ItemStack held) return false;
        if (!CanPlaceWhole(container, index, held)) return false;
        var staging = new ItemContainer(1, container.Policy, [held]);
        TransferResult result = ContainerTransfer.Transfer(staging, 0, container, index, held.Quantity);
        if (result.Outcome != TransferOutcome.Moved) return false;
        Held = null;
        return true;
    }

    private static bool CanPlaceWhole(ItemContainer destination, int index, ItemStack held)
    {
        if ((uint)index >= (uint)destination.Capacity) return false;
        if (!destination.Policy.Accepts(held.ItemId)) return false;
        int maximum = destination.Policy.MaxStack(held.ItemId);
        if (maximum <= 0) return false;
        ItemStack? existing = destination.Slots[index];
        if (existing is not null && !destination.Policy.CanStack(existing, held)) return false;
        return held.Quantity <= maximum - (existing?.Quantity ?? 0);
    }

    /// <summary>Usado por snapshots transacionais; o host decide a origem e valida antes de publicar.</summary>
    public void Restore(ItemStack? stack) => Held = stack;
}
