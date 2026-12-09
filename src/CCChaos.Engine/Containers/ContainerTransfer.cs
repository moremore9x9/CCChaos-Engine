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

/// <summary>
/// Cursor de item único com compromisso atômico. A pilha em trânsito pertence ao cursor até
/// ser colocada por inteiro; cancelar devolve a pilha à origem por operação explícita do host.
/// </summary>
public sealed class ContainerCursor
{
    public ItemStack? Held { get; private set; }

    public bool TryPickup(ItemContainer container, int index, int quantity)
    {
        ArgumentNullException.ThrowIfNull(container);
        if (Held is not null || quantity <= 0) return false;
        ItemStack? stack = container.Slots[index];
        if (stack is null) return false;
        int taken = Math.Min(quantity, stack.Quantity);
        ItemStack remainder = stack.WithQuantity(stack.Quantity - taken);
        ItemStack picked = stack.WithQuantity(taken);
        if (!container.TrySet(index, stack.Quantity == taken ? null : remainder)) return false;
        Held = picked;
        return true;
    }

    public bool TryPlace(ItemContainer container, int index)
    {
        ArgumentNullException.ThrowIfNull(container);
        if (Held is not ItemStack held) return false;
        var staging = new ItemContainer(1, container.Policy, [null]);
        staging.TrySet(0, held);
        TransferResult result = ContainerTransfer.Transfer(staging, 0, container, index, held.Quantity);
        if (result.Outcome != TransferOutcome.Moved) return false;
        Held = null;
        return true;
    }

    public bool TryReturn(ItemContainer container, int index)
    {
        ArgumentNullException.ThrowIfNull(container);
        if (Held is not ItemStack held) return false;
        var staging = new ItemContainer(1, container.Policy, [held]);
        TransferResult result = ContainerTransfer.Transfer(staging, 0, container, index, held.Quantity);
        if (result.Outcome != TransferOutcome.Moved) return false;
        Held = null;
        return true;
    }

    /// <summary>Usado por snapshots transacionais; o host decide a origem e valida antes de publicar.</summary>
    public void Restore(ItemStack? stack) => Held = stack;
}
