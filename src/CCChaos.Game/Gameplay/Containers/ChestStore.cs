using CCChaos.Engine.Containers;
using CCChaos.Game.Farming;

namespace CCChaos.Game.Containers;

/// <summary>Política do contêiner do baú: catálogo real do jogo, sem conhecer UI ou save.</summary>
internal sealed class ItemCatalogContainerPolicy(ItemCatalog catalog) : IContainerPolicy
{
    private readonly ItemCatalog _catalog = catalog;

    public int MaxStack(string itemId)
    {
        ItemDefinition item = _catalog.Get(itemId);
        if (item.IsBackpack) return 1;
        return item.UsesSingleSlot ? 1 : item.MaxStack;
    }

    public bool Accepts(string itemId) =>
        _catalog.TryGet(itemId, out ItemDefinition? item) && item is not null && !item.IsBackpack;

    public bool CanStack(ItemStack existing, ItemStack incoming)
    {
        if (!existing.HasSameKindAs(incoming)) return false;
        return _catalog.TryGet(incoming.ItemId, out ItemDefinition? item) && item is not null
            && !item.IsBackpack && !item.UsesSingleSlot;
    }
}

internal sealed record ChestSlotSaveData
{
    public string? ItemId { get; init; }
    public int Quantity { get; init; }
    public Dictionary<string, string>? Attributes { get; init; }
}

internal sealed record ChestSaveData
{
    public required string Id { get; init; }
    public required ChestSlotSaveData[] Slots { get; init; }
}

internal sealed record ChestCollectionSaveData
{
    public required ChestSaveData[] Chests { get; init; }
}

/// <summary>
/// Persistência de baús por save/slot. O bloco ausente em um save reconhecido é tratado como
/// vazio uma única vez pelo chamador; um bloco presente é validado integralmente.
/// </summary>
internal sealed class ChestStore
{
    public const int SlotCount = 36;
    public int Count => _chests.Count;
    private readonly Dictionary<string, ItemContainer> _chests = new(StringComparer.Ordinal);
    private readonly ItemCatalog _catalog;
    private readonly ItemCatalogContainerPolicy _policy;

    public ChestStore(ItemCatalog catalog)
    {
        _catalog = catalog;
        _policy = new ItemCatalogContainerPolicy(catalog);
    }

    public IReadOnlyDictionary<string, ItemContainer> Chests => _chests;

    public ItemContainer GetOrCreate(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        if (!_chests.TryGetValue(id, out ItemContainer? chest))
        {
            chest = new ItemContainer(SlotCount, _policy);
            _chests.Add(id, chest);
        }
        return chest;
    }

    public ChestCollectionSaveData Capture()
    {
        var saved = new List<ChestSaveData>();
        foreach ((string id, ItemContainer chest) in _chests.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            var slots = new ChestSlotSaveData[SlotCount];
            for (int i = 0; i < SlotCount; i++)
            {
                ItemStack? stack = chest.Slots[i];
                slots[i] = stack is null
                    ? new ChestSlotSaveData { ItemId = null, Quantity = 0 }
                    : new ChestSlotSaveData
                    {
                        ItemId = stack.ItemId,
                        Quantity = stack.Quantity,
                        Attributes = stack.Attributes.Count == 0 ? null : new Dictionary<string, string>(stack.Attributes),
                    };
            }
            saved.Add(new ChestSaveData { Id = id, Slots = slots });
        }
        return new ChestCollectionSaveData { Chests = saved.ToArray() };
    }

    public static ChestStore Restore(ChestCollectionSaveData? data, ItemCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        var store = new ChestStore(catalog);
        if (data is null) return store;
        if (data.Chests is null) throw new InvalidDataException("O bloco de baús não contém a lista 'chests'.");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (ChestSaveData chest in data.Chests)
        {
            if (chest is null || string.IsNullOrWhiteSpace(chest.Id) || !ids.Add(chest.Id))
                throw new InvalidDataException("O save contém um baú sem ID ou com ID repetido.");
            if (chest.Slots is null || chest.Slots.Length != SlotCount)
                throw new InvalidDataException($"O baú '{chest.Id}' precisa ter exatamente {SlotCount} slots.");
            var stacks = new ItemStack?[SlotCount];
            for (int i = 0; i < SlotCount; i++)
            {
                ChestSlotSaveData slot = chest.Slots[i]
                    ?? throw new InvalidDataException($"O slot {i} do baú '{chest.Id}' é nulo.");
                if (slot.ItemId is null)
                {
                    if (slot.Quantity != 0 || slot.Attributes is not null)
                        throw new InvalidDataException($"O slot vazio {i} do baú '{chest.Id}' tem conteúdo inválido.");
                    continue;
                }
                if (!catalog.TryGet(slot.ItemId, out ItemDefinition? item) || item is null)
                    throw new InvalidDataException($"O baú '{chest.Id}' referencia item desconhecido '{slot.ItemId}'.");
                int maximum = item.UsesSingleSlot ? 1 : item.MaxStack;
                if (slot.Quantity < 1 || slot.Quantity > maximum)
                    throw new InvalidDataException($"O slot {i} do baú '{chest.Id}' tem quantidade fora de 1..{maximum}.");
                IReadOnlyDictionary<string, string>? attributes = slot.Attributes is null
                    ? null : new Dictionary<string, string>(slot.Attributes, StringComparer.Ordinal);
                stacks[i] = new ItemStack(slot.ItemId, slot.Quantity, attributes);
            }
            ItemContainer container = store.GetOrCreate(chest.Id);
            container.Restore(stacks);
        }
        return store;
    }
}
