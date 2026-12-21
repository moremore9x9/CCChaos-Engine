using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>Migração dos 36 slots legados da remessa para a sequência ordenada atual.</summary>
public sealed class ShippingStorageMigrationTests
{
    private static readonly ItemCatalog Catalog = FarmingTestData.Items();
    private static readonly EconomyPricing Pricing = EconomyTestData.ProductionPricing();

    [Fact]
    public void LegacySlotsRestoreInIndexOrderAndCaptureWritesOnlyItems()
    {
        ShippingSlotSaveData[] slots = EmptySlots();
        slots[2] = new ShippingSlotSaveData { ItemId = "wood", Quantity = 4 };
        slots[0] = new ShippingSlotSaveData
        {
            ItemId = "cropAProduce",
            Quantity = 2,
            Attributes = new Dictionary<string, string>(
                InventoryQuality.ToAttributes(CropQuality.Silver)!),
        };
        slots[35] = new ShippingSlotSaveData { ItemId = "cropASeed", Quantity = 1 };
        var legacy = new ShippingBinSaveData { Slots = slots };

        ShippingBin restored = ShippingBin.Restore(legacy, Catalog, Pricing);

        Assert.Equal(3, restored.Items.Count);
        Assert.Equal("cropAProduce", restored.Items[0].ItemId);
        Assert.Equal(2, restored.Items[0].Quantity);
        Assert.Equal("wood", restored.Items[1].ItemId);
        Assert.Equal(4, restored.Items[1].Quantity);
        Assert.Equal("cropASeed", restored.Items[2].ItemId);
        Assert.Equal(1, restored.Items[2].Quantity);
        Assert.Equal(CropQuality.Silver,
            InventoryQuality.FromAttributes(restored.Items[0].Attributes));
        Assert.Equal(1, restored.RetrievableCount);
        Assert.Equal("cropASeed", restored.LastItem!.ItemId);
        Assert.Equal(1, restored.LastItem.Quantity);

        ShippingBinSaveData current = restored.Capture();
        Assert.NotNull(current.Items);
        Assert.Equal(3, current.Items!.Length);
        Assert.Equal("cropAProduce", current.Items[0].ItemId);
        Assert.Equal(1, current.RetrievableCount);
        Assert.Null(current.Slots);

        ShippingBin roundTrip = ShippingBin.Restore(current, Catalog, Pricing);
        Assert.Equal(3, roundTrip.Items.Count);
        Assert.Equal(1, roundTrip.RetrievableCount);
        Assert.Equal("cropASeed", roundTrip.LastItem!.ItemId);
    }

    [Fact]
    public void EmptyLegacySlotsRestoreAsEmptyCurrentFormat()
    {
        ShippingBin restored = ShippingBin.Restore(
            new ShippingBinSaveData { Slots = EmptySlots() }, Catalog, Pricing);

        Assert.True(restored.IsEmpty);
        ShippingBinSaveData captured = restored.Capture();
        Assert.NotNull(captured.Items);
        Assert.Empty(captured.Items!);
        Assert.Equal(0, captured.RetrievableCount);
        Assert.Null(captured.Slots);
    }

    [Fact]
    public void LegacySlotsRejectExplicitRetrievableCount()
    {
        ShippingSlotSaveData[] slots = EmptySlots();
        slots[0] = new ShippingSlotSaveData { ItemId = "wood", Quantity = 1 };
        var legacy = new ShippingBinSaveData { Slots = slots, RetrievableCount = 1 };

        Assert.Throws<InvalidDataException>(() => legacy.ValidateStructure());
        Assert.Throws<InvalidDataException>(() => ShippingBin.Restore(legacy, Catalog, Pricing));
    }

    [Fact]
    public void OlderCurrentItemsWithoutRetrievableCountInferFinalSameTypeGroup()
    {
        var older = new ShippingBinSaveData
        {
            Items =
            [
                new ShippingItemSaveData { ItemId = "cropAProduce", Quantity = 2 },
                new ShippingItemSaveData { ItemId = "wood", Quantity = 1 },
                new ShippingItemSaveData { ItemId = "wood", Quantity = 2 },
            ],
        };

        ShippingBin restored = ShippingBin.Restore(older, Catalog, Pricing);

        Assert.Equal(2, restored.RetrievableCount);
        Assert.Equal("wood", restored.LastItem!.ItemId);
        Assert.Equal(3, restored.LastItem.Quantity);
        Assert.True(restored.HasUnretrievableItems);
        Assert.Equal(2, restored.Capture().RetrievableCount);
    }

    [Fact]
    public void MixedLegacyAndCurrentEntriesAreRejected()
    {
        ShippingItemSaveData[] items =
        [
            new ShippingItemSaveData { ItemId = "wood", Quantity = 1 },
        ];
        var mixed = new ShippingBinSaveData { Items = items, Slots = EmptySlots() };

        Assert.Throws<InvalidDataException>(() => ShippingBin.Restore(mixed, Catalog, Pricing));
    }

    [Fact]
    public void CurrentItemsMalformedEntriesAreRejectedByStructureAndRestore()
    {
        ShippingBinSaveData[] structurallyInvalid =
        [
            new ShippingBinSaveData { Items = [null!] },
            new ShippingBinSaveData { Items = [new ShippingItemSaveData { ItemId = "", Quantity = 1 }] },
            new ShippingBinSaveData { Items = [new ShippingItemSaveData { ItemId = "wood", Quantity = 0 }] },
            new ShippingBinSaveData { Items = [new ShippingItemSaveData { ItemId = "wood", Quantity = -1 }] },
        ];
        foreach (ShippingBinSaveData data in structurallyInvalid)
        {
            Assert.Throws<InvalidDataException>(() => data.ValidateStructure());
            Assert.Throws<InvalidDataException>(() => ShippingBin.Restore(data, Catalog, Pricing));
        }

        ShippingBinSaveData[] catalogInvalid =
        [
            new ShippingBinSaveData { Items = [new ShippingItemSaveData { ItemId = "unknown", Quantity = 1 }] },
            new ShippingBinSaveData { Items = [new ShippingItemSaveData { ItemId = "cropAProduce", Quantity = 100 }] },
        ];
        foreach (ShippingBinSaveData data in catalogInvalid)
        {
            data.ValidateStructure();
            Assert.Throws<InvalidDataException>(() => ShippingBin.Restore(data, Catalog, Pricing));
        }
    }

    private static ShippingSlotSaveData[] EmptySlots()
    {
        var slots = new ShippingSlotSaveData[ShippingBin.SlotCount];
        for (int index = 0; index < slots.Length; index++) slots[index] = new ShippingSlotSaveData();
        return slots;
    }
}
