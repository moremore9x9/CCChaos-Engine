namespace CCChaos.Game.Farming;

internal readonly record struct InventorySlot(string? ItemId, int Quantity,
    CropQuality Quality = CropQuality.Normal)
{
    public bool IsEmpty => ItemId is null;
    public static InventorySlot Empty => new(null, 0);
}

internal sealed record InventorySlotSaveData
{
    public string? ItemId { get; init; }
    public int Quantity { get; init; }
    /// <summary>Qualidade do produto; saves anteriores não têm o campo e migram para Normal.</summary>
    public CropQuality Quality { get; init; } = CropQuality.Normal;
}

internal sealed record InventorySaveData
{
    public required InventorySlotSaveData[] Slots { get; init; }

    /// <summary>
    /// Marca que uma reconciliação legada ainda não pôde devolver machado/picareta por falta
    /// de slot. O marcador é persistido e a próxima restauração tenta novamente.
    /// </summary>
    public bool ToolReconciliationPending { get; init; }
}

/// <summary>
/// Inventário game-owned de 12 a 36 slots (mochila base e duas ampliações). O estado é
/// mutável em runtime, mas Captura e Restore usam DTOs independentes e Restore valida tudo
/// antes de devolver uma nova instância.
/// </summary>
internal sealed class Inventory
{
    public const int SlotCount = 12;
    public const int MaxSlotCount = 36;
    public const int UpgradeSlotIncrement = 12;

    private static readonly string[] LegacyTools = [FarmingItemIds.Axe, FarmingItemIds.Pickaxe];

    private InventorySlot[] _slots;
    private IReadOnlyList<InventorySlot> _slotsView;

    public IReadOnlyList<InventorySlot> Slots => _slotsView;
    public int Capacity => _slots.Length;

    /// <summary>Versão monotônica usada pela apresentação para evitar reconstruir entradas sem mudança.</summary>
    public long Revision { get; private set; }

    /// <summary>Indica que a reconciliação de ferramentas legadas ainda está pendente.</summary>
    public bool ToolReconciliationPending { get; private set; }

    private Inventory(InventorySlot[] slots)
    {
        _slots = slots;
        _slotsView = Array.AsReadOnly(slots);
    }

    public static Inventory CreateStarting(ItemCatalog catalog, bool includeSword = true)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        var slots = new InventorySlot[SlotCount];
        Array.Fill(slots, InventorySlot.Empty);
        var inventory = new Inventory(slots);
        inventory.AddRequired(catalog, FarmingItemIds.Hoe, 1);
        inventory.AddRequired(catalog, FarmingItemIds.WateringCan, 1);
        inventory.AddRequired(catalog, FarmingItemIds.Axe, 1);
        inventory.AddRequired(catalog, FarmingItemIds.Pickaxe, 1);
        inventory.AddRequired(catalog, FarmingItemIds.CropASeed, 6);
        inventory.AddRequired(catalog, FarmingItemIds.CropBSeed, 4);
        if (includeSword) inventory.AddRequired(catalog, FarmingItemIds.StarterSword, 1);
        return inventory;
    }

    public int Count(string itemId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(itemId);
        int total = 0;
        foreach (InventorySlot slot in _slots)
            if (slot.ItemId == itemId) total = checked(total + slot.Quantity);
        return total;
    }

    public int Add(string itemId, int quantity, ItemCatalog catalog,
        CropQuality quality = CropQuality.Normal)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(itemId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        ArgumentNullException.ThrowIfNull(catalog);
        ItemDefinition item = catalog.Get(itemId);
        if (item.IsBackpack) return 0;
        CropQuality normalized = NormalizeQuality(item, quality);
        if (item.UsesSingleSlot)
        {
            if (quantity != 1 || Count(itemId) > 0) return 0;
            int emptyIndex = Array.FindIndex(_slots, slot => slot.IsEmpty);
            if (emptyIndex < 0) return 0;
            _slots[emptyIndex] = new InventorySlot(itemId, 1);
            Revision++;
            return 1;
        }

        long remaining = quantity;
        for (int index = 0; index < _slots.Length && remaining > 0; index++)
        {
            InventorySlot slot = _slots[index];
            if (slot.ItemId != itemId || slot.Quality != normalized
                || slot.Quantity >= item.MaxStack) continue;
            int take = (int)Math.Min(remaining, item.MaxStack - slot.Quantity);
            _slots[index] = slot with { Quantity = slot.Quantity + take };
            remaining -= take;
        }

        for (int index = 0; index < _slots.Length && remaining > 0; index++)
        {
            if (!_slots[index].IsEmpty) continue;
            int take = (int)Math.Min(remaining, item.MaxStack);
            _slots[index] = new InventorySlot(itemId, take, normalized);
            remaining -= take;
        }

        int added = quantity - (int)remaining;
        if (added > 0) Revision++;
        return added;
    }

    public bool CanAdd(string itemId, int quantity, ItemCatalog catalog,
        CropQuality quality = CropQuality.Normal)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(itemId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        ArgumentNullException.ThrowIfNull(catalog);
        ItemDefinition item = catalog.Get(itemId);
        if (item.IsBackpack) return false;
        CropQuality normalized = NormalizeQuality(item, quality);
        if (item.UsesSingleSlot)
            return Count(itemId) == 0 && quantity == 1
                && Array.Exists(_slots, slot => slot.IsEmpty);

        long capacity = 0;
        foreach (InventorySlot slot in _slots)
        {
            if (slot.ItemId == itemId && slot.Quality == normalized)
                capacity += item.MaxStack - slot.Quantity;
            else if (slot.IsEmpty) capacity += item.MaxStack;
        }
        return capacity >= quantity;
    }

    /// <summary>
    /// Reconciliação única de saves legados anteriores ao machado/picareta. Adiciona somente
    /// ferramentas ausentes em slots vazios, nunca recria o kit inicial nem sobrescreve itens.
    /// Se não houver slot, mantém o marcador pendente para uma nova tentativa.
    /// </summary>
    public bool ReconcileLegacyTools(ItemCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        bool pending = false;
        foreach (string toolId in LegacyTools)
        {
            if (Count(toolId) > 0) continue;
            if (Add(toolId, 1, catalog) == 1) continue;
            pending = true;
        }

        ToolReconciliationPending = pending;
        return pending;
    }

    public bool Remove(string itemId, int quantity, ItemCatalog catalog)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(itemId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        ArgumentNullException.ThrowIfNull(catalog);
        _ = catalog.Get(itemId);
        if (Count(itemId) < quantity) return false;

        int remaining = quantity;
        for (int index = 0; index < _slots.Length && remaining > 0; index++)
        {
            InventorySlot slot = _slots[index];
            if (slot.ItemId != itemId) continue;
            int take = Math.Min(slot.Quantity, remaining);
            int left = slot.Quantity - take;
            _slots[index] = left == 0 ? InventorySlot.Empty : slot with { Quantity = left };
            remaining -= take;
        }
        if (remaining == 0) Revision++;
        return remaining == 0;
    }

    internal bool PublishMenuEdit(long expectedRevision, ReadOnlySpan<InventorySlot> candidate)
    {
        if (expectedRevision != Revision) return false;
        if (candidate.Length == _slots.Length)
        {
            if (candidate.SequenceEqual(_slots)) return true;
            candidate.CopyTo(_slots);
            Revision++;
            return true;
        }
        if (candidate.Length != _slots.Length + UpgradeSlotIncrement
            || candidate.Length > MaxSlotCount) return false;
        for (int index = _slots.Length; index < candidate.Length; index++)
            if (!candidate[index].IsEmpty) return false;
        var expanded = new InventorySlot[candidate.Length];
        candidate.CopyTo(expanded);
        _slots = expanded;
        _slotsView = Array.AsReadOnly(expanded);
        Revision++;
        return true;
    }

    public InventorySaveData CaptureState()
    {
        var slots = new InventorySlotSaveData[_slots.Length];
        for (int index = 0; index < _slots.Length; index++)
            slots[index] = new InventorySlotSaveData
            {
                ItemId = _slots[index].ItemId,
                Quantity = _slots[index].Quantity,
                Quality = _slots[index].Quality,
            };
        return new InventorySaveData
        {
            Slots = slots,
            ToolReconciliationPending = ToolReconciliationPending,
        };
    }

    /// <summary>Valida o DTO completo e só então constrói o inventário; a entrada não é modificada.</summary>
    public static Inventory Restore(InventorySaveData data, ItemCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(catalog);
        if (data.Slots is null || data.Slots.Length is not (SlotCount or SlotCount + UpgradeSlotIncrement or MaxSlotCount))
            throw new InvalidDataException($"O inventário salvo precisa ter 12, 24 ou 36 slots.");

        var slots = new InventorySlot[data.Slots.Length];
        var tools = new HashSet<string>(StringComparer.Ordinal);
        var weapons = new HashSet<string>(StringComparer.Ordinal);
        var rods = new HashSet<string>(StringComparer.Ordinal);
        for (int index = 0; index < data.Slots.Length; index++)
        {
            InventorySlotSaveData slot = data.Slots[index]
                ?? throw new InvalidDataException($"O slot {index} do inventário salvo é nulo.");
            if (slot.ItemId is null)
            {
                if (slot.Quantity != 0)
                    throw new InvalidDataException($"O slot vazio {index} precisa ter quantidade zero.");
                slots[index] = InventorySlot.Empty;
                continue;
            }

            if (!catalog.TryGet(slot.ItemId, out ItemDefinition? item) || item is null)
                throw new InvalidDataException($"O slot {index} referencia o item desconhecido '{slot.ItemId}'.");
            if (item.Category == ItemCategory.Backpack)
                throw new InvalidDataException($"O item '{item.Id}' é uma ampliação de mochila e não pode ocupar um slot.");
            if (slot.Quantity < 1 || slot.Quantity > item.MaxStack)
                throw new InvalidDataException($"O slot {index} tem quantidade fora de 1..{item.MaxStack} para '{item.Id}'.");
            if (item.IsTool && !tools.Add(item.Id))
                throw new InvalidDataException($"A ferramenta '{item.Id}' aparece mais de uma vez no inventário salvo.");
            if (item.IsWeapon && !weapons.Add(item.Id))
                throw new InvalidDataException($"A arma '{item.Id}' aparece mais de uma vez no inventário salvo.");
            if (item.Category == ItemCategory.FishingRod && !rods.Add(item.Id))
                throw new InvalidDataException($"A vara '{item.Id}' aparece mais de uma vez no inventário salvo.");
            if (slot.Quality is < CropQuality.Normal or > CropQuality.Iridium)
                throw new InvalidDataException($"O slot {index} tem qualidade inválida: {(int)slot.Quality}.");
            slots[index] = new InventorySlot(item.Id, slot.Quantity,
                NormalizeQuality(item, slot.Quality));
        }
        return new Inventory(slots) { ToolReconciliationPending = data.ToolReconciliationPending };
    }

    private static CropQuality NormalizeQuality(ItemDefinition item, CropQuality quality)
    {
        if (quality is < CropQuality.Normal or > CropQuality.Iridium)
            throw new ArgumentOutOfRangeException(nameof(quality),
                "A qualidade deve estar entre Normal e Irídio.");
        return item.AllowsQuality ? quality : CropQuality.Normal;
    }

    private void AddRequired(ItemCatalog catalog, string itemId, int quantity)
    {
        int added = Add(itemId, quantity, catalog);
        if (added != quantity)
            throw new InvalidDataException(
                $"O inventário inicial requer {quantity} unidade(s) de '{itemId}', mas apenas {added} couberam.");
    }
}
