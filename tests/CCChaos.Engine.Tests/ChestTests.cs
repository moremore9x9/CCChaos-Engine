using CCChaos.Engine.Containers;
using CCChaos.Game.Containers;
using CCChaos.Game.Farming;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Contratos do baú real: política do catálogo, persistência validada e transferência atômica
/// entre dois contêineres com cursor único.
/// </summary>
public sealed class ChestTests
{
    private static ItemCatalog Catalog() => FarmingTestData.Items();

    private static ItemContainer NewChest(ItemCatalog catalog) =>
        new(ChestStore.SlotCount, new ItemCatalogContainerPolicy(catalog));

    private static Inventory NewInventory(ItemCatalog catalog) => Inventory.CreateStarting(catalog);

    [Fact]
    public void StoreCreatesExactlyThirtySixSlotsPerChestAndReusesTheSameInstance()
    {
        ItemCatalog catalog = Catalog();
        var store = new ChestStore(catalog);

        ItemContainer first = store.GetOrCreate("farmhouse.chest");
        ItemContainer second = store.GetOrCreate("farmhouse.chest");

        Assert.Same(first, second);
        Assert.Equal(36, first.Capacity);
        Assert.Equal(36, ChestStore.SlotCount);
        Assert.All(first.Slots, Assert.Null);
    }

    [Fact]
    public void StoreRoundTripsQuantitiesAndAttributesWithoutChangingItemIdentity()
    {
        ItemCatalog catalog = Catalog();
        var store = new ChestStore(catalog);
        ItemContainer chest = store.GetOrCreate("farmhouse.chest");
        Assert.True(chest.TrySet(0,
            new ItemStack("wood", 47, new Dictionary<string, string> { ["quality"] = "silver" })));
        Assert.True(chest.TrySet(35, new ItemStack("stone", 2)));

        ChestCollectionSaveData snapshot = store.Capture();
        ChestStore restored = ChestStore.Restore(snapshot, catalog);
        ItemContainer copy = restored.GetOrCreate("farmhouse.chest");

        Assert.Equal(47, copy.Slots[0]!.Quantity);
        Assert.Equal("silver", copy.Slots[0]!.Attributes["quality"]);
        Assert.Equal("stone", copy.Slots[35]!.ItemId);
        Assert.Empty(snapshot.Chests.Single().Slots[1].ItemId ?? string.Empty);
    }

    [Fact]
    public void StoreRestoresLegacyMissingBlockAsEmpty()
    {
        ChestStore store = ChestStore.Restore(null, Catalog());

        Assert.Empty(store.Chests);
    }

    [Theory]
    [InlineData("count")]
    [InlineData("duplicate")]
    [InlineData("unknown")]
    [InlineData("quantity")]
    [InlineData("empty")]
    [InlineData("blocked")]
    public void StoreRejectsMalformedSnapshotsWithoutMutatingTheOriginal(string defect)
    {
        ItemCatalog catalog = Catalog();
        var store = new ChestStore(catalog);
        ItemContainer chest = store.GetOrCreate("farmhouse.chest");
        Assert.True(chest.TrySet(0, new ItemStack("wood", 3)));
        ChestCollectionSaveData valid = store.Capture();
        ChestCollectionSaveData broken = defect switch
        {
            "count" => valid with
            {
                Chests = [valid.Chests[0] with { Slots = valid.Chests[0].Slots[..^1] }],
            },
            "duplicate" => valid with { Chests = [valid.Chests[0], valid.Chests[0]] },
            "unknown" => valid with
            {
                Chests = [valid.Chests[0] with
                {
                    Slots = Replace(valid.Chests[0].Slots, 0,
                        new ChestSlotSaveData { ItemId = "unknown.item", Quantity = 1 }),
                }],
            },
            "quantity" => valid with
            {
                Chests = [valid.Chests[0] with
                {
                    Slots = Replace(valid.Chests[0].Slots, 0,
                        new ChestSlotSaveData { ItemId = "wood", Quantity = 0 }),
                }],
            },
            "empty" => valid with
            {
                Chests = [valid.Chests[0] with
                {
                    Slots = Replace(valid.Chests[0].Slots, 1,
                        new ChestSlotSaveData { Quantity = 2 }),
                }],
            },
            "blocked" => valid with { Chests = [valid.Chests[0] with { Id = " " }] },
            _ => throw new InvalidOperationException(),
        };

        Assert.Throws<InvalidDataException>(() => ChestStore.Restore(broken, catalog));
        Assert.Equal(3, chest.Slots[0]!.Quantity);
    }

    [Fact]
    public void StoreRejectsAnExplicitlyNullChestsArray()
    {
        ItemCatalog catalog = Catalog();
        var broken = new ChestCollectionSaveData { Chests = null! };

        Assert.Throws<InvalidDataException>(() => ChestStore.Restore(broken, catalog));
    }

    [Fact]
    public void SessionMovesWholeStacksBothWaysWithoutCreatingOrLosingItems()
    {
        ItemCatalog catalog = Catalog();
        Inventory inventory = NewInventory(catalog);
        Assert.Equal(8, inventory.Add("wood", 8, catalog));
        int woodSlot = FindSlot(inventory, "wood");
        ItemContainer chest = NewChest(catalog);
        var session = new ChestSession(chest, inventory, catalog);

        Assert.True(session.Take(ChestSide.Inventory, woodSlot, single: false));
        Assert.Equal(8, session.Held!.Quantity);
        Assert.Equal(0, inventory.Count("wood"));
        Assert.True(session.Place(ChestSide.Chest, 7));
        Assert.False(session.IsHolding);
        Assert.Equal(8, chest.Slots[7]!.Quantity);

        Assert.True(session.Take(ChestSide.Chest, 7, single: false));
        Assert.True(session.Place(ChestSide.Inventory, woodSlot));
        Assert.False(session.IsHolding);
        Assert.Equal(8, inventory.Count("wood"));
        Assert.Null(chest.Slots[7]);
        Assert.Equal(23, Total(inventory, chest));
    }

    [Fact]
    public void SessionSplitsOneUnitAndMergesIntoAnExistingStack()
    {
        ItemCatalog catalog = Catalog();
        Inventory inventory = NewInventory(catalog);
        ItemContainer chest = NewChest(catalog);
        var session = new ChestSession(chest, inventory, catalog);
        int seedSlot = FindSlot(inventory, "cropASeed");

        Assert.True(session.Take(ChestSide.Inventory, seedSlot, single: true));
        Assert.Equal(1, session.Held!.Quantity);
        Assert.True(session.Take(ChestSide.Inventory, seedSlot, single: true) is false,
            "Um cursor já ocupado recusa uma segunda retirada.");
        Assert.True(session.Place(ChestSide.Chest, 0));
        Assert.Equal(1, chest.Slots[0]!.Quantity);

        Assert.True(session.Take(ChestSide.Inventory, seedSlot, single: true));
        Assert.True(session.Place(ChestSide.Chest, 0));
        Assert.Equal(2, chest.Slots[0]!.Quantity);
        Assert.Equal(4, inventory.Count("cropASeed"));
    }

    [Fact]
    public void SessionSwapsNonStackableItemsAndKeepsBothContainersAuthoritative()
    {
        ItemCatalog catalog = Catalog();
        Inventory inventory = NewInventory(catalog);
        int hoeSlot = FindSlot(inventory, "hoe");
        ItemContainer chest = NewChest(catalog);
        Assert.True(chest.TrySet(0, new ItemStack("axe", 1)));
        var session = new ChestSession(chest, inventory, catalog);

        Assert.True(session.Take(ChestSide.Inventory, hoeSlot, single: false));
        Assert.True(session.Place(ChestSide.Chest, 0));
        Assert.Equal("axe", session.Held!.ItemId);
        Assert.Equal("hoe", chest.Slots[0]!.ItemId);
        Assert.True(session.Place(ChestSide.Inventory, hoeSlot));

        Assert.Equal("axe", inventory.Slots[hoeSlot].ItemId);
        Assert.Equal("hoe", chest.Slots[0]!.ItemId);
        Assert.Equal(16, Total(inventory, chest));
    }

    [Fact]
    public void SessionRefusesBlockedIndicesAndFullDestinationWithoutChangingAnything()
    {
        ItemCatalog catalog = Catalog();
        Inventory inventory = NewInventory(catalog);
        ItemContainer chest = NewChest(catalog);
        Assert.True(chest.TrySet(0, new ItemStack("wood", 3)));
        for (int slot = 0; slot < ChestStore.SlotCount; slot++)
            if (chest.Slots[slot] is null) Assert.True(chest.TrySet(slot, new ItemStack("stone", 1)));
        var session = new ChestSession(chest, inventory, catalog);

        Assert.False(session.Take(ChestSide.Chest, -1, single: false));
        Assert.False(session.Take(ChestSide.Chest, ChestStore.SlotCount, single: false));
        Assert.False(session.Place(ChestSide.Chest, 0));
        Assert.True(session.Take(ChestSide.Chest, 0, single: false));
        Assert.True(session.IsHolding);
        Assert.False(session.Place(ChestSide.Chest, ChestStore.SlotCount));
        Assert.False(session.Place(ChestSide.Inventory, Inventory.SlotCount));
        Assert.Equal(3, session.Held!.Quantity);
        Assert.True(session.Resolve());
        Assert.False(session.IsHolding);
        Assert.Equal(3, chest.Slots[0]!.Quantity);
        Assert.Equal(53, Total(inventory, chest));
    }

    [Fact]
    public void ResolveReturnsTheCursorToItsOriginOrFindsAValidSlot()
    {
        ItemCatalog catalog = Catalog();
        Inventory inventory = NewInventory(catalog);
        ItemContainer chest = NewChest(catalog);
        Assert.True(chest.TrySet(4, new ItemStack("wood", 9)));
        var session = new ChestSession(chest, inventory, catalog);

        Assert.True(session.Take(ChestSide.Chest, 4, single: false));
        Assert.True(session.IsHolding);
        Assert.True(session.Resolve());

        Assert.False(session.IsHolding);
        Assert.Equal(9, chest.Slots[4]!.Quantity);
        Assert.Equal(24, Total(inventory, chest));
    }

    [Fact]
    public void OrganizeMergesStacksDeterministicallyAndPreservesTotals()
    {
        ItemCatalog catalog = Catalog();
        Inventory inventory = NewInventory(catalog);
        ItemContainer chest = NewChest(catalog);
        Assert.True(chest.TrySet(2, new ItemStack("wood", 5)));
        Assert.True(chest.TrySet(9, new ItemStack("wood", 7)));
        Assert.True(chest.TrySet(4, new ItemStack("stone", 3)));
        var session = new ChestSession(chest, inventory, catalog);

        Assert.True(session.Organize());

        Assert.Equal(12, chest.Slots[0]!.Quantity);
        Assert.Equal(3, chest.Slots[1]!.Quantity);
        Assert.All(chest.Slots.Skip(2), Assert.Null);
        Assert.Equal(30, Total(inventory, chest));
    }

    [Fact]
    public void SessionRejectsAStoreWithTheWrongCapacity()
    {
        ItemCatalog catalog = Catalog();
        var tooSmall = new ItemContainer(12, new ItemCatalogContainerPolicy(catalog));

        Assert.Throws<ArgumentException>(() => new ChestSession(tooSmall, NewInventory(catalog), catalog));
    }

    private static ChestSlotSaveData[] Replace(ChestSlotSaveData[] slots, int index, ChestSlotSaveData value)
    {
        ChestSlotSaveData[] copy = [.. slots];
        copy[index] = value;
        return copy;
    }

    private static int FindSlot(Inventory inventory, string itemId) =>
        Enumerable.Range(0, Inventory.SlotCount).Single(index => inventory.Slots[index].ItemId == itemId);

    private static int Total(Inventory inventory, ItemContainer chest)
    {
        int inventoryTotal = inventory.Slots.Sum(slot => slot.Quantity);
        int chestTotal = chest.Slots.Sum(stack => stack?.Quantity ?? 0);
        return inventoryTotal + chestTotal;
    }
}
