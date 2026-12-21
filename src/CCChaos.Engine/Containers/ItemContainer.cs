namespace CCChaos.Engine.Containers;

/// <summary>
/// Contêiner de slots com validação atômica. Não conhece UI, jogo, texturas ou save.
/// </summary>
public sealed class ItemContainer
{
    private readonly ItemStack?[] _slots;

    public ItemContainer(int capacity, IContainerPolicy policy, IEnumerable<ItemStack?>? slots = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        ArgumentNullException.ThrowIfNull(policy);
        Capacity = capacity;
        Policy = policy;
        _slots = new ItemStack?[capacity];
        if (slots is not null)
        {
            int index = 0;
            foreach (ItemStack? stack in slots)
            {
                if (index >= capacity) throw new ArgumentException("Há mais pilhas que slots disponíveis.", nameof(slots));
                _slots[index++] = stack;
            }
            ValidateAll();
        }
    }

    public int Capacity { get; }
    public IContainerPolicy Policy { get; }
    public IReadOnlyList<ItemStack?> Slots => _slots;
    public long Revision { get; private set; }

    /// <summary>Substitui todos os slots somente depois de validar o candidato inteiro.</summary>
    public void Restore(IReadOnlyList<ItemStack?> slots)
    {
        ArgumentNullException.ThrowIfNull(slots);
        if (slots.Count != Capacity)
            throw new ArgumentException($"O contêiner exige {Capacity} slots, mas recebeu {slots.Count}.", nameof(slots));
        var candidate = new ItemStack?[Capacity];
        for (int index = 0; index < slots.Count; index++)
        {
            ItemStack? stack = slots[index];
            ValidateStack(stack, index);
            candidate[index] = stack;
        }
        Array.Copy(candidate, _slots, Capacity);
        Revision++;
    }

    /// <summary>Limpa e recompõe um slot com validação. Uso interno de transferências e testes de contrato.</summary>
    public bool TrySet(int index, ItemStack? stack)
    {
        if ((uint)index >= (uint)Capacity) return false;
        if (!ValidateStack(stack, index)) return false;
        if (StackEquals(_slots[index], stack)) return true;
        _slots[index] = stack;
        Revision++;
        return true;
    }

    public int Count(string itemId, IReadOnlyDictionary<string, string>? attributes = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(itemId);
        int total = 0;
        foreach (ItemStack? stack in _slots)
        {
            if (stack is null || !string.Equals(stack.ItemId, itemId, StringComparison.Ordinal)) continue;
            if (attributes is not null && !AttributesEqual(stack.Attributes, attributes)) continue;
            total = checked(total + stack.Quantity);
        }
        return total;
    }

    internal bool ValidateStack(ItemStack? stack, int index)
    {
        if (stack is null) return true;
        if (!Policy.Accepts(stack.ItemId))
            throw new ArgumentException($"O item '{stack.ItemId}' não é aceito no slot {index}.");
        int maximum = Policy.MaxStack(stack.ItemId);
        if (maximum <= 0)
            throw new ArgumentException($"A política devolveu capacidade inválida para '{stack.ItemId}'.");
        if (stack.Quantity > maximum)
            throw new ArgumentException($"A pilha do slot {index} excede o máximo de {maximum}.");
        return true;
    }

    /// <summary>
    /// Aplica um snapshot inteiro já validado pela transação. A cópia é feita por inteiro e a
    /// revisão avança uma única vez; falhas são decididas antes desta chamada.
    /// </summary>
    internal void ApplyValidatedSnapshot(ItemStack?[] snapshot)
    {
        if (snapshot.Length != Capacity)
            throw new ArgumentException($"O snapshot precisa ter {Capacity} slots.", nameof(snapshot));
        Array.Copy(snapshot, _slots, Capacity);
        Revision++;
    }

    private void ValidateAll()
    {
        for (int index = 0; index < _slots.Length; index++) ValidateStack(_slots[index], index);
    }

    private static bool StackEquals(ItemStack? left, ItemStack? right)
    {
        if (left is null || right is null) return left is null && right is null;
        return left.HasSameKindAs(right) && left.Quantity == right.Quantity;
    }

    private static bool AttributesEqual(IReadOnlyDictionary<string, string> left, IReadOnlyDictionary<string, string> right)
    {
        if (left.Count != right.Count) return false;
        foreach ((string key, string value) in left)
            if (!right.TryGetValue(key, out string? other) || !string.Equals(value, other, StringComparison.Ordinal))
                return false;
        return true;
    }
}
