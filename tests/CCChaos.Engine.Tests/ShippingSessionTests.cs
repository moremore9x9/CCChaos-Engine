using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>Fluxo modal da remessa: envio por clique e retirada restrita ao último envio.</summary>
public sealed class ShippingSessionTests
{
    private static readonly ItemCatalog Catalog = FarmingTestData.Items();
    private static readonly EconomyPricing Pricing = EconomyTestData.ProductionPricing();

    [Fact]
    public void LeftClickShipsWholeStackAndRightClickShipsOneUnitInOrder()
    {
        Inventory inventory = Inventory.CreateStarting(Catalog);
        ShippingBin bin = ShippingBin.Create(Catalog);
        var session = new ShippingSession(bin, inventory, Catalog, Pricing);
        int produceSlot = EmptySlot(inventory);
        Assert.Equal(5, inventory.Add("cropAProduce", 5, Catalog, CropQuality.Silver));
        Assert.True(produceSlot < 0 || inventory.Slots[produceSlot].ItemId == "cropAProduce");
        produceSlot = FindSlot(inventory, "cropAProduce");
        int woodSlot = FirstEmptySlot(inventory);
        Assert.Equal(4, inventory.Add("wood", 4, Catalog));

        Assert.True(session.Ship(produceSlot, single: false));
        Assert.True(inventory.Slots[produceSlot].IsEmpty);
        Assert.Single(bin.Items);
        Assert.Equal("cropAProduce", bin.Items[0].ItemId);
        Assert.Equal(5, bin.Items[0].Quantity);
        Assert.Equal(CropQuality.Silver,
            InventoryQuality.FromAttributes(bin.Items[0].Attributes));

        woodSlot = FindSlot(inventory, "wood");
        Assert.True(session.Ship(woodSlot, single: true));
        Assert.Equal(3, inventory.Slots[woodSlot].Quantity);
        Assert.Equal(2, bin.Items.Count);
        Assert.Equal("wood", bin.Items[1].ItemId);
        Assert.Equal(1, bin.Items[1].Quantity);
        Assert.Equal("wood", session.LastItem!.ItemId);
        Assert.Equal(1, session.LastItem.Quantity);

        Assert.True(session.RetrieveLast());
        Assert.Single(bin.Items);
        Assert.Equal("cropAProduce", bin.Items[0].ItemId);
        Assert.Equal(4, inventory.Slots[woodSlot].Quantity);
        Assert.Equal(0, bin.RetrievableCount);
        Assert.Null(session.LastItem);
        Assert.True(session.HasUnretrievableItems);
        Assert.False(session.RetrieveLast());
        Assert.Single(bin.Items);
        Assert.Equal(5, bin.Items[0].Quantity);
        Assert.DoesNotContain(inventory.Slots, slot => slot.ItemId == "cropAProduce");
    }

    [Fact]
    public void RepeatedSingleShipmentsAccumulateLastItemAndRetrieveTogether()
    {
        Inventory inventory = Inventory.CreateStarting(Catalog);
        ShippingBin bin = ShippingBin.Create(Catalog);
        var session = new ShippingSession(bin, inventory, Catalog, Pricing);
        Assert.Equal(5, inventory.Add("wood", 5, Catalog));
        int woodSlot = FindSlot(inventory, "wood");

        for (int index = 0; index < 3; index++)
            Assert.True(session.Ship(woodSlot, single: true));

        Assert.Equal(2, inventory.Slots[woodSlot].Quantity);
        Assert.Equal(3, bin.Items.Count);
        Assert.Equal(3, bin.RetrievableCount);
        Assert.Equal("wood", session.LastItem!.ItemId);
        Assert.Equal(3, session.LastItem.Quantity);
        Assert.True(session.RetrieveLast());
        Assert.Equal(5, inventory.Count("wood"));
        Assert.True(bin.IsEmpty);
        Assert.Equal(0, bin.RetrievableCount);
        Assert.Null(session.LastItem);
        Assert.False(session.HasUnretrievableItems);
    }

    [Fact]
    public void OlderShipmentsBecomeUnretrievableAndAreNotRevivedByNewShipmentsOfSameType()
    {
        Inventory inventory = Inventory.CreateStarting(Catalog);
        ShippingBin bin = ShippingBin.Create(Catalog);
        var session = new ShippingSession(bin, inventory, Catalog, Pricing);
        Assert.Equal(2, inventory.Add("cropAProduce", 2, Catalog));
        Assert.Equal(2, inventory.Add("wood", 2, Catalog));
        int produceSlot = FindSlot(inventory, "cropAProduce");
        int woodSlot = FindSlot(inventory, "wood");

        Assert.True(session.Ship(produceSlot, single: true));
        Assert.True(session.Ship(produceSlot, single: true));
        Assert.Equal(2, session.LastItem!.Quantity);
        Assert.True(session.Ship(woodSlot, single: true));
        Assert.Equal("wood", session.LastItem!.ItemId);
        Assert.Equal(1, session.LastItem.Quantity);
        Assert.Equal(1, bin.RetrievableCount);
        Assert.True(session.HasUnretrievableItems);

        Assert.True(session.RetrieveLast());
        Assert.Equal(2, inventory.Count("wood"));
        Assert.Equal(2, bin.Items.Count);
        Assert.Equal(0, bin.RetrievableCount);
        Assert.Null(session.LastItem);
        Assert.False(session.RetrieveLast());

        Assert.Equal(2, inventory.Add("cropAProduce", 2, Catalog));
        produceSlot = FindSlot(inventory, "cropAProduce");
        Assert.True(session.Ship(produceSlot, single: true));
        Assert.Equal(1, bin.RetrievableCount);
        Assert.Equal("cropAProduce", session.LastItem!.ItemId);
        Assert.Equal(1, session.LastItem.Quantity);
        Assert.True(session.RetrieveLast());
        Assert.Equal(2, inventory.Count("cropAProduce"));
        Assert.Equal(2, bin.Items.Count);
        Assert.Equal(0, bin.RetrievableCount);
        Assert.Null(session.LastItem);
        Assert.Equal(2, bin.Items.Sum(stack => stack.Quantity));
    }

    [Fact]
    public void DifferentQualitiesFormSeparateRetrievableGroups()
    {
        Inventory inventory = Inventory.CreateStarting(Catalog);
        ShippingBin bin = ShippingBin.Create(Catalog);
        var session = new ShippingSession(bin, inventory, Catalog, Pricing);
        Assert.Equal(2, inventory.Add("cropAProduce", 2, Catalog, CropQuality.Normal));
        Assert.Equal(2, inventory.Add("cropAProduce", 2, Catalog, CropQuality.Silver));
        int normalSlot = inventory.Slots.ToList().FindIndex(
            slot => slot.ItemId == "cropAProduce" && slot.Quality == CropQuality.Normal);
        int silverSlot = inventory.Slots.ToList().FindIndex(
            slot => slot.ItemId == "cropAProduce" && slot.Quality == CropQuality.Silver);

        Assert.True(session.Ship(normalSlot, single: true));
        Assert.Equal(CropQuality.Normal, InventoryQuality.FromAttributes(session.LastItem!.Attributes));
        Assert.True(session.Ship(silverSlot, single: true));
        Assert.Equal(CropQuality.Silver, InventoryQuality.FromAttributes(session.LastItem!.Attributes));
        Assert.Equal(1, session.LastItem.Quantity);
        Assert.Equal(1, bin.RetrievableCount);

        Assert.True(session.RetrieveLast());
        Assert.Equal(3, inventory.Count("cropAProduce"));
        Assert.Equal(2, inventory.Slots[silverSlot].Quantity);
        Assert.Equal(CropQuality.Silver, inventory.Slots[silverSlot].Quality);
        Assert.Single(bin.Items);
        Assert.Equal(CropQuality.Normal, InventoryQuality.FromAttributes(bin.Items[0].Attributes));
        Assert.Equal(0, bin.RetrievableCount);
        Assert.False(session.RetrieveLast());
    }

    [Fact]
    public void AggregatedGroupSurvivesSaveRoundTripAndRetrievesTogether()
    {
        Inventory inventory = Inventory.CreateStarting(Catalog);
        ShippingBin bin = ShippingBin.Create(Catalog);
        var session = new ShippingSession(bin, inventory, Catalog, Pricing);
        Assert.Equal(5, inventory.Add("wood", 5, Catalog));
        int woodSlot = FindSlot(inventory, "wood");
        for (int index = 0; index < 3; index++)
            Assert.True(session.Ship(woodSlot, single: true));

        ShippingBinSaveData saved = bin.Capture();
        Assert.Equal(3, saved.RetrievableCount);
        ShippingBin restored = ShippingBin.Restore(saved, Catalog, Pricing);
        Assert.Equal(3, restored.RetrievableCount);
        Assert.Equal(3, restored.LastItem!.Quantity);
        var restoredSession = new ShippingSession(restored, inventory, Catalog, Pricing);
        Assert.True(restoredSession.RetrieveLast());
        Assert.Equal(5, inventory.Count("wood"));
        Assert.True(restored.IsEmpty);
    }

    [Fact]
    public void RetrieveLastFailsAtomicallyForAggregatedGroupWhenInventoryIsFull()
    {
        Inventory inventory = Inventory.CreateStarting(Catalog);
        ShippingBin bin = ShippingBin.Create(Catalog);
        var session = new ShippingSession(bin, inventory, Catalog, Pricing);
        int seedSlot = FindSlot(inventory, "cropASeed");
        for (int index = 0; index < 6; index++)
            Assert.True(session.Ship(seedSlot, single: true));
        int maxStack = Catalog.Get("wood").MaxStack;
        Assert.Equal(maxStack * EmptySlotCount(inventory),
            inventory.Add("wood", maxStack * EmptySlotCount(inventory), Catalog));
        Assert.All(inventory.Slots, slot => Assert.False(slot.IsEmpty));
        long revision = inventory.Revision;
        InventorySlot[] before = inventory.Slots.ToArray();

        Assert.False(session.RetrieveLast());
        Assert.Equal(6, bin.RetrievableCount);
        Assert.Equal(6, bin.Items.Count);
        Assert.Equal(6, session.LastItem!.Quantity);
        Assert.Equal(revision, inventory.Revision);
        Assert.Equal(before, inventory.Slots);
    }

    [Fact]
    public void RetrievedOlderShipmentStaysBlockedAfterSaveRoundTripAndIsPaidAtNight()
    {
        Inventory inventory = Inventory.CreateStarting(Catalog);
        ShippingBin bin = ShippingBin.Create(Catalog);
        var session = new ShippingSession(bin, inventory, Catalog, Pricing);
        Assert.Equal(2, inventory.Add("cropAProduce", 2, Catalog, CropQuality.Silver));
        Assert.Equal(2, inventory.Add("wood", 2, Catalog));
        int produceSlot = FindSlot(inventory, "cropAProduce");
        int woodSlot = FindSlot(inventory, "wood");
        Assert.True(session.Ship(produceSlot, single: false));
        Assert.True(session.Ship(woodSlot, single: true));
        Assert.True(session.RetrieveLast());

        ShippingBinSaveData saved = bin.Capture();
        Assert.Equal(0, saved.RetrievableCount);
        Assert.Single(saved.Items!);
        ShippingBin restored = ShippingBin.Restore(saved, Catalog, Pricing);
        Assert.Equal(0, restored.RetrievableCount);
        Assert.Null(restored.LastItem);
        Assert.True(restored.HasUnretrievableItems);
        var restoredInventory = Inventory.CreateStarting(Catalog);
        var restoredSession = new ShippingSession(restored, restoredInventory, Catalog, Pricing);
        Assert.False(restoredSession.RetrieveLast());

        ShippingSale sale = ShippingBin.SellAll(
            restored, Wallet.Create(Pricing), Pricing, Catalog, day: 4);
        Assert.Equal(500 + 2 * 43, sale.Wallet.Gold);
        ShippingSummaryLineSaveData line = Assert.Single(sale.Summary!.Items);
        Assert.Equal("cropAProduce", line.ItemId);
        Assert.Equal(CropQuality.Silver, line.Quality);
        Assert.Equal(2, line.Quantity);
        Assert.Equal(0, sale.ClearedBin.RetrievableCount);
        Assert.Empty(sale.ClearedBin.Items!);
    }

    [Fact]
    public void EmptyNonSellableAndOutOfRangeSlotsAreRejectedWithoutMutation()
    {
        Inventory inventory = Inventory.CreateStarting(Catalog);
        ShippingBin bin = ShippingBin.Create(Catalog);
        var session = new ShippingSession(bin, inventory, Catalog, Pricing);
        int hoeSlot = FindSlot(inventory, "hoe");
        int emptySlot = FirstEmptySlot(inventory);
        long revision = inventory.Revision;
        InventorySlot hoeBefore = inventory.Slots[hoeSlot];

        Assert.False(session.Ship(hoeSlot, single: false));
        Assert.False(session.Ship(hoeSlot, single: true));
        Assert.False(session.Ship(emptySlot, single: true));
        Assert.False(session.Ship(-1, single: false));
        Assert.False(session.Ship(Inventory.SlotCount, single: false));
        Assert.False(session.RetrieveLast());
        Assert.Equal(hoeBefore, inventory.Slots[hoeSlot]);
        Assert.True(inventory.Slots[emptySlot].IsEmpty);
        Assert.Equal(revision, inventory.Revision);
        Assert.True(bin.IsEmpty);
    }

    [Fact]
    public void RevisionChangedBeforeClickIsSynchronizedInsteadOfMutatingStaleState()
    {
        Inventory inventory = Inventory.CreateStarting(Catalog);
        ShippingBin bin = ShippingBin.Create(Catalog);
        var session = new ShippingSession(bin, inventory, Catalog, Pricing);
        Assert.Equal(2, inventory.Add("wood", 2, Catalog));
        int woodSlot = FindSlot(inventory, "wood");
        long revision = inventory.Revision;

        Assert.True(session.Ship(woodSlot, single: true));
        Assert.Equal(1, inventory.Slots[woodSlot].Quantity);
        Assert.Equal(1, session.LastItem!.Quantity);
        Assert.True(inventory.Revision > revision);
    }

    [Fact]
    public void RetrieveLastFailsWithoutMutationWhenInventoryCannotReceiveIt()
    {
        Inventory inventory = Inventory.CreateStarting(Catalog);
        ShippingBin bin = ShippingBin.Create(Catalog);
        var session = new ShippingSession(bin, inventory, Catalog, Pricing);
        int woodMaxStack = Catalog.Get("wood").MaxStack;
        Assert.True(EmptySlotCount(inventory) > 0);
        Assert.Equal(woodMaxStack * EmptySlotCount(inventory),
            inventory.Add("wood", woodMaxStack * EmptySlotCount(inventory), Catalog));
        Assert.All(inventory.Slots, slot => Assert.False(slot.IsEmpty));

        int seedSlot = FindSlot(inventory, "cropASeed");
        Assert.True(session.Ship(seedSlot, single: false));
        Assert.Equal(1, inventory.Add("wood", 1, Catalog));
        Assert.All(inventory.Slots, slot => Assert.False(slot.IsEmpty));
        long revision = inventory.Revision;
        InventorySlot[] before = inventory.Slots.ToArray();

        Assert.False(session.RetrieveLast());
        Assert.Equal("cropASeed", session.LastItem!.ItemId);
        Assert.Single(bin.Items);
        Assert.Equal(6, session.LastItem.Quantity);
        Assert.Equal(revision, inventory.Revision);
        Assert.Equal(before, inventory.Slots);
    }

    [Fact]
    public void SessionAndBinRoundTripAcrossRestore()
    {
        Inventory inventory = Inventory.CreateStarting(Catalog);
        ShippingBin bin = ShippingBin.Create(Catalog);
        var session = new ShippingSession(bin, inventory, Catalog, Pricing);
        int seedSlot = FindSlot(inventory, "cropASeed");
        Assert.True(session.Ship(seedSlot, single: true));
        Assert.Equal(5, inventory.Slots[seedSlot].Quantity);

        ShippingBinSaveData saved = bin.Capture();
        Assert.NotNull(saved.Items);
        Assert.Null(saved.Slots);
        ShippingBin restored = ShippingBin.Restore(saved, Catalog, Pricing);
        Assert.Single(restored.Items);
        Assert.Equal(1, restored.LastItem!.Quantity);
    }

    private static int FindSlot(Inventory inventory, string itemId)
    {
        for (int index = 0; index < Inventory.SlotCount; index++)
            if (inventory.Slots[index].ItemId == itemId) return index;
        return -1;
    }

    private static int FirstEmptySlot(Inventory inventory) => EmptySlot(inventory);

    private static int EmptySlot(Inventory inventory)
    {
        for (int index = 0; index < Inventory.SlotCount; index++)
            if (inventory.Slots[index].IsEmpty) return index;
        return -1;
    }

    private static int EmptySlotCount(Inventory inventory)
    {
        int count = 0;
        for (int index = 0; index < Inventory.SlotCount; index++)
            if (inventory.Slots[index].IsEmpty) count++;
        return count;
    }
}
