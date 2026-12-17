using CCChaos.Game.Farming;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class CropQualityInventoryTests
{
    private static ItemCatalog Items() => FarmingTestData.Items();
    private static CropCatalog Crops() => FarmingTestData.Crops();
    private static FarmlandCatalog Farmland() => FarmingTestData.Farmland();
    private static FarmingMessages Messages() => FarmingTestData.Messages();

    private static FarmTileState Grown(CropDefinition crop, CropCatalog crops)
    {
        FarmTileState tile = FarmTileState.Untilled.Till().Plant(crop);
        for (int day = 0; day < crop.TotalGrowthDays; day++)
            tile = tile.Water().AdvanceDay(crops);
        return tile;
    }

    [Fact]
    public void HarvestedQualitiesUseDistinctStacks()
    {
        ItemCatalog items = Items();
        CropCatalog crops = Crops();
        CropDefinition crop = crops.Get("cropA");
        Inventory inventory = Inventory.CreateStarting(items);

        FarmingActionResult gold = FarmingActions.Harvest(Grown(crop, crops), inventory, items, crops,
            Messages(), CropQuality.Gold);
        FarmingActionResult silver = FarmingActions.Harvest(Grown(crop, crops), inventory, items, crops,
            Messages(), CropQuality.Silver);
        FarmingActionResult normal = FarmingActions.Harvest(Grown(crop, crops), inventory, items, crops,
            Messages());

        Assert.True(gold.Succeeded);
        Assert.Equal(CropQuality.Gold, gold.Quality);
        Assert.Equal(CropQuality.Silver, silver.Quality);
        Assert.Equal(CropQuality.Normal, normal.Quality);
        InventorySlot[] produce = inventory.Slots
            .Where(slot => slot.ItemId == FarmingItemIds.CropAProduce).ToArray();
        Assert.Equal(3, produce.Length);
        Assert.Contains(produce, slot => slot.Quality == CropQuality.Gold && slot.Quantity == 1);
        Assert.Contains(produce, slot => slot.Quality == CropQuality.Silver && slot.Quantity == 1);
        Assert.Contains(produce, slot => slot.Quality == CropQuality.Normal && slot.Quantity == 1);
    }

    [Fact]
    public void SameQualityStacksTogetherButDifferentQualityDoesNotMerge()
    {
        ItemCatalog items = Items();
        Inventory inventory = Inventory.CreateStarting(items);

        Assert.Equal(2, inventory.Add(FarmingItemIds.CropAProduce, 2, items, CropQuality.Gold));
        Assert.Equal(2, inventory.Add(FarmingItemIds.CropAProduce, 2, items, CropQuality.Gold));
        Assert.Equal(1, inventory.Add(FarmingItemIds.CropAProduce, 1, items, CropQuality.Silver));

        Assert.Equal(4, inventory.Slots.Single(slot =>
            slot.ItemId == FarmingItemIds.CropAProduce && slot.Quality == CropQuality.Gold).Quantity);
        Assert.Equal(1, inventory.Slots.Single(slot =>
            slot.ItemId == FarmingItemIds.CropAProduce && slot.Quality == CropQuality.Silver).Quantity);
        Assert.Equal(5, inventory.Count(FarmingItemIds.CropAProduce));
    }

    [Fact]
    public void QualityRoundTripsThroughFarmingSaveAndLegacySlotIsNormal()
    {
        ItemCatalog items = Items();
        CropCatalog crops = Crops();
        FarmlandCatalog farmland = Farmland();
        FarmingState state = FarmingState.CreateStarting(items);
        Assert.Equal(2, state.Inventory.Add(FarmingItemIds.CropAProduce, 2, items, CropQuality.Iridium));

        FarmingState restored = FarmingState.Restore(state.CaptureState(), items, crops, farmland);
        InventorySlot quality = restored.Inventory.Slots.Single(slot =>
            slot.ItemId == FarmingItemIds.CropAProduce);
        Assert.Equal(CropQuality.Iridium, quality.Quality);
        Assert.Equal(2, quality.Quantity);

        InventorySlotSaveData legacy = new() { ItemId = FarmingItemIds.CropAProduce, Quantity = 1 };
        Assert.Equal(CropQuality.Normal, legacy.Quality);
        Inventory restoredLegacy = Inventory.Restore(new InventorySaveData
        {
            Slots =
            [
                new InventorySlotSaveData { ItemId = FarmingItemIds.CropAProduce, Quantity = 1 },
                .. Enumerable.Range(1, Inventory.SlotCount - 1)
                    .Select(_ => new InventorySlotSaveData { Quantity = 0 }),
            ],
        }, items);
        Assert.Equal(CropQuality.Normal, restoredLegacy.Slots[0].Quality);
    }

    [Fact]
    public void OrganizeKeepsSeparateQualityStacks()
    {
        ItemCatalog items = Items();
        Inventory inventory = Inventory.CreateStarting(items);
        inventory.Add(FarmingItemIds.CropAProduce, 3, items, CropQuality.Gold);
        inventory.Add(FarmingItemIds.CropAProduce, 2, items, CropQuality.Silver);
        var edit = new InventoryEdit();

        Assert.True(edit.Organize(inventory, items));

        InventorySlot[] produce = inventory.Slots
            .Where(slot => slot.ItemId == FarmingItemIds.CropAProduce).ToArray();
        Assert.Equal(2, produce.Length);
        Assert.Contains(produce, slot => slot.Quality == CropQuality.Gold && slot.Quantity == 3);
        Assert.Contains(produce, slot => slot.Quality == CropQuality.Silver && slot.Quantity == 2);
    }

    [Fact]
    public void DeterministicRollerRepeatsAndStaysInRange()
    {
        Func<double> first = FarmingQualityRandom.CreateRoller("farm", 12, 20, 7, 3);
        Func<double> second = FarmingQualityRandom.CreateRoller("farm", 12, 20, 7, 3);
        for (int index = 0; index < 16; index++)
        {
            double a = first();
            double b = second();
            Assert.Equal(a, b);
            Assert.InRange(a, 0.0, 0.9999999999999999);
        }
    }

    [Fact]
    public void ToolsAndSeedsNeverCarryQuality()
    {
        ItemCatalog items = Items();
        Inventory inventory = Inventory.CreateStarting(items);

        Assert.Equal(1, inventory.Add(FarmingItemIds.CropASeed, 1, items, CropQuality.Iridium));
        Assert.All(inventory.Slots.Where(slot => slot.ItemId == FarmingItemIds.CropASeed),
            slot => Assert.Equal(CropQuality.Normal, slot.Quality));
        Assert.All(inventory.Slots.Where(slot => slot.ItemId == FarmingItemIds.Hoe),
            slot => Assert.Equal(CropQuality.Normal, slot.Quality));
    }
}
