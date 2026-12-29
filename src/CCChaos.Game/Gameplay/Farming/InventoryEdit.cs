namespace CCChaos.Game.Farming;

/// <summary>Enquanto há uma pilha no cursor, as alterações pertencem ao candidato e o inventário
/// continua completo. Uma entrega integral publica os slots juntos; cancelar abandona o candidato.</summary>
internal sealed class InventoryEdit
{
    private InventorySlot[] _candidate = new InventorySlot[Inventory.SlotCount];
    private int _candidateLength;
    private Inventory? _inventory;
    private long _revision;

    public InventorySlot Held { get; private set; }
    public InventorySlot Read(Inventory inventory, int index)
    {
        if (ReferenceEquals(_inventory, inventory) && _revision == inventory.Revision
            && (uint)index < (uint)_candidateLength)
            return _candidate[index];
        return (uint)index < (uint)inventory.Slots.Count ? inventory.Slots[index] : InventorySlot.Empty;
    }

    public void Cancel()
    {
        Held = default;
        _inventory = null;
        _candidateLength = 0;
    }

    public bool Transfer(Inventory inventory, ItemCatalog catalog, int index, bool single)
    {
        if ((uint)index >= (uint)inventory.Slots.Count) return false;
        if (_inventory is not null && (!ReferenceEquals(_inventory, inventory) || _revision != inventory.Revision))
            Cancel();
        InventorySlot slot = Read(inventory, index);
        if (Held.IsEmpty)
        {
            if (slot.IsEmpty) return false;
            Begin(inventory);
            int count = single ? 1 : slot.Quantity;
            Held = slot with { Quantity = count };
            _candidate[index] = Remainder(slot, count);
            return true;
        }

        if (single)
        {
            // Clique direito, como em Stardew: somente acumula no cursor a partir de uma
            // pilha compatível; slot vazio, tipo diferente ou cursor cheio não mudam nada.
            if (slot.IsEmpty || slot.ItemId != Held.ItemId || slot.Quality != Held.Quality) return false;
            if (Held.Quantity >= catalog.Get(Held.ItemId!).MaxStack) return false;
            _candidate[index] = Remainder(slot, 1);
            Held = Held with { Quantity = Held.Quantity + 1 };
            return true;
        }

        if (!slot.IsEmpty && (slot.ItemId != Held.ItemId || slot.Quality != Held.Quality))
        {
            _candidate[index] = Held;
            Held = slot;
            return true;
        }

        int capacity = catalog.Get(Held.ItemId!).MaxStack - slot.Quantity;
        int moved = Math.Min(capacity, Held.Quantity);
        if (moved == 0) return false;
        _candidate[index] = Held with { Quantity = slot.Quantity + moved };
        Held = Remainder(Held, moved);
        return !Held.IsEmpty || Complete();
    }

    public bool Discard(ItemCatalog catalog)
    {
        if (Held.IsEmpty || catalog.Get(Held.ItemId!).UsesSingleSlot) return false;
        return Complete();
    }

    /// <summary>
    /// Retira a pilha segurada para largá-la no chão. A publicação só ocorre quando o candidato
    /// ainda corresponde à revisão atual do inventário; ferramentas, armas, varas e mochilas
    /// nunca podem ser descartadas.
    /// </summary>
    public bool TryTakeHeldForDrop(ItemCatalog catalog, out InventorySlot dropped)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        dropped = Held;
        if (Held.IsEmpty || _inventory is null)
        {
            dropped = default;
            return false;
        }
        ItemDefinition item = catalog.Get(Held.ItemId!);
        if (item.UsesSingleSlot || item.IsBackpack)
        {
            dropped = default;
            return false;
        }
        if (!Complete())
        {
            dropped = default;
            return false;
        }
        return true;
    }

    public bool Organize(Inventory inventory, ItemCatalog catalog)
    {
        if (!Held.IsEmpty) return false;
        Begin(inventory);
        for (int index = 0; index < _candidateLength; index++)
        {
            InventorySlot slot = _candidate[index];
            if (!slot.IsEmpty && !catalog.Get(slot.ItemId!).UsesSingleSlot) _candidate[index] = default;
        }
        int target = 0;
        foreach (ItemDefinition item in catalog.Items)
        {
            if (item.UsesSingleSlot) continue;
            for (CropQuality quality = CropQuality.Normal; quality <= CropQuality.Iridium; quality++)
            {
                int remaining = 0;
                foreach (InventorySlot slot in inventory.Slots)
                    if (slot.ItemId == item.Id && slot.Quality == quality)
                        remaining = checked(remaining + slot.Quantity);
                while (remaining > 0)
                {
                    while (!_candidate[target].IsEmpty) target++;
                    int count = Math.Min(remaining, item.MaxStack);
                    _candidate[target++] = new InventorySlot(item.Id, count, quality);
                    remaining -= count;
                }
            }
        }
        return Complete();
    }

    private void Begin(Inventory inventory)
    {
        int count = inventory.Slots.Count;
        if (_candidate.Length < count) _candidate = new InventorySlot[count];
        for (int i = 0; i < count; i++) _candidate[i] = inventory.Slots[i];
        _candidateLength = count;
        _inventory = inventory;
        _revision = inventory.Revision;
    }

    private bool Complete()
    {
        bool applied = _inventory!.PublishMenuEdit(_revision, _candidate.AsSpan(0, _candidateLength));
        Cancel();
        return applied;
    }

    private static InventorySlot Remainder(InventorySlot slot, int removed) =>
        slot.Quantity == removed ? default : slot with { Quantity = slot.Quantity - removed };
}
