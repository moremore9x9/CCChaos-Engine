using System.Text.Json.Nodes;
using CCChaos.Game.Farming;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class FarmingDomainTests
{
    private static ItemCatalog Items() => FarmingTestData.Items();
    private static CropCatalog Crops() => FarmingTestData.Crops();
    private static FarmlandCatalog Farmland() => FarmingTestData.Farmland();
    private static FarmingMessages Messages() => FarmingTestData.Messages();

    private static FarmTileState Grown(FarmTileState tile, CropDefinition crop, CropCatalog crops)
    {
        for (int day = 0; day < crop.TotalGrowthDays; day++)
            tile = tile.Water().AdvanceDay(crops);
        return tile;
    }

    [Fact]
    public void StartingInventoryHasTwelveSlotsAndTheExpectedStacks()
    {
        Inventory inventory = Inventory.CreateStarting(Items());

        Assert.Equal(Inventory.SlotCount, inventory.Slots.Count);
        Assert.Equal(12, inventory.Slots.Count);
        Assert.Equal(1, inventory.Count(FarmingItemIds.Hoe));
        Assert.Equal(1, inventory.Count(FarmingItemIds.WateringCan));
        Assert.Equal(1, inventory.Count(FarmingItemIds.Axe));
        Assert.Equal(1, inventory.Count(FarmingItemIds.Pickaxe));
        Assert.Equal(6, inventory.Count(FarmingItemIds.CropASeed));
        Assert.Equal(4, inventory.Count(FarmingItemIds.CropBSeed));
        Assert.Equal(1, inventory.Count(FarmingItemIds.StarterSword));
        Assert.Equal(5, inventory.Slots.Count(slot => slot.IsEmpty));
        Assert.Equal(FarmingItemIds.Hoe, inventory.Slots[0].ItemId);
        Assert.Equal(FarmingItemIds.WateringCan, inventory.Slots[1].ItemId);
        Assert.Equal(FarmingItemIds.Axe, inventory.Slots[2].ItemId);
        Assert.Equal(FarmingItemIds.Pickaxe, inventory.Slots[3].ItemId);
        Assert.Equal(FarmingItemIds.CropASeed, inventory.Slots[4].ItemId);
        Assert.Equal(6, inventory.Slots[4].Quantity);
        Assert.Equal(FarmingItemIds.CropBSeed, inventory.Slots[5].ItemId);
        Assert.Equal(4, inventory.Slots[5].Quantity);
        Assert.Equal(FarmingItemIds.StarterSword, inventory.Slots[6].ItemId);
        Assert.Equal(1, inventory.Slots[6].Quantity);
    }

    [Fact]
    public void AddStacksIntoExistingSlotBeforeUsingAnEmptySlot()
    {
        ItemCatalog items = Items();
        Inventory inventory = Inventory.CreateStarting(items);

        int added = inventory.Add(FarmingItemIds.CropASeed, 93, items);

        Assert.Equal(93, added);
        Assert.Equal(99, inventory.Count(FarmingItemIds.CropASeed));
        Assert.Equal(99, inventory.Slots[4].Quantity);
        Assert.True(inventory.Slots[7].IsEmpty);

        added = inventory.Add(FarmingItemIds.CropASeed, 2, items);
        Assert.Equal(2, added);
        Assert.Equal(101, inventory.Count(FarmingItemIds.CropASeed));
        Assert.Equal(99, inventory.Slots[4].Quantity);
        Assert.Equal(FarmingItemIds.CropASeed, inventory.Slots[7].ItemId);
        Assert.Equal(2, inventory.Slots[7].Quantity);
    }

    [Fact]
    public void ToolsDoNotStackOrDuplicate()
    {
        ItemCatalog items = Items();
        Inventory inventory = Inventory.CreateStarting(items);

        Assert.Equal(1, inventory.Count(FarmingItemIds.Hoe));
        Assert.Equal(0, inventory.Add(FarmingItemIds.Hoe, 1, items));
        Assert.Equal(1, inventory.Count(FarmingItemIds.Hoe));

        Inventory empty = Inventory.Restore(new InventorySaveData
        {
            Slots = Enumerable.Repeat(new InventorySlotSaveData(), Inventory.SlotCount).ToArray(),
        }, items);
        Assert.Equal(0, empty.Add(FarmingItemIds.Hoe, 2, items));
        Assert.Equal(0, empty.Count(FarmingItemIds.Hoe));
        Assert.True(empty.CanAdd(FarmingItemIds.Hoe, 1, items));
        Assert.False(empty.CanAdd(FarmingItemIds.Hoe, 2, items));
        Assert.Equal(1, empty.Add(FarmingItemIds.Hoe, 1, items));
        Assert.False(empty.CanAdd(FarmingItemIds.Hoe, 1, items));
    }

    [Fact]
    public void CanAddHonorsSlotCapacityAndRemoveRejectsInsufficientQuantity()
    {
        ItemCatalog items = Items();
        Inventory inventory = Inventory.CreateStarting(items);

        Assert.True(inventory.CanAdd(FarmingItemIds.CropAProduce, 99 * 5, items));
        Assert.Equal(99 * 5, inventory.Add(FarmingItemIds.CropAProduce, 99 * 5, items));
        Assert.False(inventory.CanAdd(FarmingItemIds.CropAProduce, 1, items));
        Assert.Equal(0, inventory.Add(FarmingItemIds.CropAProduce, 1, items));

        Assert.False(inventory.Remove(FarmingItemIds.CropBSeed, 5, items));
        Assert.Equal(4, inventory.Count(FarmingItemIds.CropBSeed));
        Assert.True(inventory.Remove(FarmingItemIds.CropBSeed, 2, items));
        Assert.Equal(2, inventory.Count(FarmingItemIds.CropBSeed));
        Assert.True(inventory.Remove(FarmingItemIds.CropBSeed, 2, items));
        Assert.Equal(0, inventory.Count(FarmingItemIds.CropBSeed));
        Assert.True(inventory.Slots[5].IsEmpty);
    }

    [Fact]
    public void InventoryCaptureAndRestoreRoundTrip()
    {
        ItemCatalog items = Items();
        Inventory inventory = Inventory.CreateStarting(items);
        InventorySaveData data = inventory.CaptureState();

        Inventory restored = Inventory.Restore(data, items);

        Assert.Equal(inventory.Slots.Count, restored.Slots.Count);
        for (int index = 0; index < inventory.Slots.Count; index++)
        {
            Assert.Equal(inventory.Slots[index].ItemId, restored.Slots[index].ItemId);
            Assert.Equal(inventory.Slots[index].Quantity, restored.Slots[index].Quantity);
        }
    }

    [Fact]
    public void InventoryRestoreRejectsWrongSlotCount()
    {
        Assert.Throws<InvalidDataException>(() => Inventory.Restore(new InventorySaveData { Slots = [] }, Items()));
    }

    [Fact]
    public void InventoryRestoreRejectsUnknownItems()
    {
        InventorySaveData data = InvalidSave(new InventorySlotSaveData { ItemId = "missing", Quantity = 1 });

        Assert.Throws<InvalidDataException>(() => Inventory.Restore(data, Items()));
    }

    [Fact]
    public void InventoryRestoreRejectsQuantitiesOutsideTheStackLimit()
    {
        InventorySaveData zero = InvalidSave(new InventorySlotSaveData
        {
            ItemId = FarmingItemIds.CropASeed,
            Quantity = 0,
        });
        InventorySaveData above = InvalidSave(new InventorySlotSaveData
        {
            ItemId = FarmingItemIds.CropASeed,
            Quantity = 100,
        });

        Assert.Throws<InvalidDataException>(() => Inventory.Restore(zero, Items()));
        Assert.Throws<InvalidDataException>(() => Inventory.Restore(above, Items()));
    }

    [Fact]
    public void InventoryRestoreRejectsRepeatedTools()
    {
        InventorySaveData data = InvalidSave(
            new InventorySlotSaveData { ItemId = FarmingItemIds.Hoe, Quantity = 1 },
            new InventorySlotSaveData { ItemId = FarmingItemIds.Hoe, Quantity = 1 });

        Assert.Throws<InvalidDataException>(() => Inventory.Restore(data, Items()));
    }

    [Fact]
    public void InventoryRestoreRejectsAnEmptySlotWithQuantity()
    {
        InventorySaveData data = InvalidSave(new InventorySlotSaveData { ItemId = null, Quantity = 1 });

        Assert.Throws<InvalidDataException>(() => Inventory.Restore(data, Items()));
    }

    [Fact]
    public void TillWaterAndPlantProduceValidTileStates()
    {
        CropCatalog crops = Crops();
        ItemCatalog items = Items();
        Inventory inventory = Inventory.CreateStarting(items);
        FarmingMessages messages = Messages();

        FarmTileState tile = FarmTileState.Untilled;
        FarmingActionResult till = FarmingActions.Till(tile, messages);
        Assert.True(till.Succeeded);
        Assert.Equal(FarmingActionStatus.Success, till.Status);
        Assert.True(till.Tile.IsTilled);
        Assert.Equal(messages.Tilled, till.Message);

        FarmingActionResult water = FarmingActions.Water(till.Tile, messages);
        Assert.True(water.Succeeded);
        Assert.True(water.Tile.IsWatered);

        int before = inventory.Count(FarmingItemIds.CropASeed);
        FarmingActionResult plant = FarmingActions.Plant(water.Tile, FarmingItemIds.CropASeed, inventory,
            items, crops, messages);
        Assert.True(plant.Succeeded);
        Assert.Equal(before - 1, inventory.Count(FarmingItemIds.CropASeed));
        Assert.NotNull(plant.Tile.Crop);
        Assert.Equal("cropA", plant.Tile.Crop.CropId);
        Assert.Equal(0, plant.Tile.Crop.Phase);
        Assert.Contains("Cultivo A", plant.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void InvalidTileActionsReturnTheOriginalTile()
    {
        ItemCatalog items = Items();
        CropCatalog crops = Crops();
        FarmingMessages messages = Messages();
        Inventory inventory = Inventory.CreateStarting(items);
        FarmTileState tilled = FarmTileState.Untilled.Till();
        FarmTileState planted = tilled.Plant(crops.Get("cropA"));

        Assert.Equal(FarmingActionStatus.AlreadyTilled, FarmingActions.Till(tilled, messages).Status);
        Assert.Equal(FarmingActionStatus.Occupied, FarmingActions.Till(planted, messages).Status);
        Assert.Equal(FarmingActionStatus.NotTilled, FarmingActions.Water(FarmTileState.Untilled, messages).Status);
        Assert.Equal(FarmingActionStatus.AlreadyWatered, FarmingActions.Water(tilled.Water(), messages).Status);
        Assert.Equal(FarmingActionStatus.NotTilled,
            FarmingActions.Plant(FarmTileState.Untilled, FarmingItemIds.CropASeed, inventory, items, crops,
                messages).Status);
        Assert.Equal(FarmingActionStatus.Occupied,
            FarmingActions.Plant(planted, FarmingItemIds.CropASeed, inventory, items, crops, messages).Status);
        Assert.Equal(FarmingActionStatus.InvalidSeed,
            FarmingActions.Plant(tilled, FarmingItemIds.Hoe, inventory, items, crops, messages).Status);
        Assert.Equal(FarmingActionStatus.InvalidSeed,
            FarmingActions.Plant(tilled, "missing", inventory, items, crops, messages).Status);
    }

    [Fact]
    public void PlantFailsWithoutSeedsAndDoesNotChangeTheTile()
    {
        ItemCatalog items = Items();
        CropCatalog crops = Crops();
        Inventory inventory = Inventory.CreateStarting(items);
        Assert.True(inventory.Remove(FarmingItemIds.CropASeed, 6, items));

        FarmingActionResult result = FarmingActions.Plant(FarmTileState.Untilled.Till(),
            FarmingItemIds.CropASeed, inventory, items, crops, Messages());

        Assert.Equal(FarmingActionStatus.SeedMissing, result.Status);
        Assert.Null(result.Tile.Crop);
        Assert.Equal(0, inventory.Count(FarmingItemIds.CropASeed));
    }

    [Fact]
    public void WaterIsConsumedAtTheDayBoundaryAndOnlyWateredDaysGrow()
    {
        CropCatalog crops = Crops();
        CropDefinition cropA = crops.Get("cropA");
        FarmTileState tile = FarmTileState.Untilled.Till().Water().Plant(cropA);

        FarmTileState firstDay = tile.AdvanceDay(crops);
        Assert.False(firstDay.IsWatered);
        Assert.Equal(1, firstDay.Crop!.Phase);
        Assert.Equal(0, firstDay.Crop.DaysInPhase);

        FarmTileState dryDay = firstDay.AdvanceDay(crops);
        Assert.Equal(1, dryDay.Crop!.Phase);
        Assert.Equal(0, dryDay.Crop.DaysInPhase);
        Assert.False(dryDay.IsWatered);
    }

    [Fact]
    public void CropAReachesMaturityAfterFourWateredDaysAndStaysMature()
    {
        CropCatalog crops = Crops();
        CropDefinition cropA = crops.Get("cropA");
        FarmTileState tile = FarmTileState.Untilled.Till().Plant(cropA);

        tile = Grown(tile, cropA, crops);

        Assert.True(tile.IsMature(crops));
        Assert.Equal(2, tile.Crop!.Phase);
        Assert.Equal(2, tile.Crop.DaysInPhase);
        FarmTileState afterExtraDay = tile.Water().AdvanceDay(crops);
        Assert.True(afterExtraDay.IsMature(crops));
        Assert.False(afterExtraDay.IsWatered);
    }

    [Fact]
    public void WateringClearsEvenWithoutACrop()
    {
        CropCatalog crops = Crops();
        FarmTileState tile = FarmTileState.Untilled.Till().Water();

        FarmTileState next = tile.AdvanceDay(crops);

        Assert.True(next.IsTilled);
        Assert.False(next.IsWatered);
        Assert.Null(next.Crop);
    }

    [Fact]
    public void HarvestOfASingleUseCropClearsItAndAddsProduce()
    {
        ItemCatalog items = Items();
        CropCatalog crops = Crops();
        Inventory inventory = Inventory.CreateStarting(items);
        CropDefinition cropA = crops.Get("cropA");
        FarmTileState tile = Grown(FarmTileState.Untilled.Till().Plant(cropA), cropA, crops);

        FarmingActionResult result = FarmingActions.Harvest(tile, inventory, items, crops, Messages());

        Assert.True(result.Succeeded);
        Assert.Null(result.Tile.Crop);
        Assert.True(result.Tile.IsTilled);
        Assert.Equal(FarmingItemIds.CropAProduce, result.ItemId);
        Assert.Equal(1, result.Quantity);
        Assert.Equal(1, inventory.Count(FarmingItemIds.CropAProduce));
        Assert.Null(result.SecondaryMessage);
    }

    [Fact]
    public void HarvestOfARegrowingCropStartsRegrowthAndAllowsASecondHarvest()
    {
        ItemCatalog items = Items();
        CropCatalog crops = Crops();
        Inventory inventory = Inventory.CreateStarting(items);
        CropDefinition cropB = crops.Get("cropB");
        FarmTileState tile = Grown(FarmTileState.Untilled.Till().Plant(cropB), cropB, crops);

        FarmingActionResult first = FarmingActions.Harvest(tile, inventory, items, crops, Messages());
        Assert.True(first.Succeeded);
        Assert.NotNull(first.Tile.Crop);
        Assert.True(first.Tile.Crop.IsRegrowing);
        Assert.Equal(2, first.Tile.Crop.RegrowDaysRemaining);
        Assert.NotNull(first.SecondaryMessage);
        Assert.Contains("2 dias", first.SecondaryMessage, StringComparison.Ordinal);

        FarmTileState stillRegrowing = first.Tile.AdvanceDay(crops);
        Assert.True(stillRegrowing.Crop!.IsRegrowing);
        Assert.Equal(2, stillRegrowing.Crop.RegrowDaysRemaining);

        FarmTileState regrowing = first.Tile.Water().AdvanceDay(crops);
        Assert.Equal(1, regrowing.Crop!.RegrowDaysRemaining);
        regrowing = regrowing.Water().AdvanceDay(crops);
        Assert.False(regrowing.Crop!.IsRegrowing);
        Assert.True(regrowing.IsMature(crops));

        FarmingActionResult second = FarmingActions.Harvest(regrowing, inventory, items, crops, Messages());
        Assert.True(second.Succeeded);
        Assert.Equal(2, inventory.Count(FarmingItemIds.CropBProduce));
        Assert.True(second.Tile.Crop!.IsRegrowing);
        Assert.Equal(2, second.Tile.Crop.RegrowDaysRemaining);
    }

    [Fact]
    public void HarvestFailsBeforeMaturityOrWithoutACrop()
    {
        ItemCatalog items = Items();
        CropCatalog crops = Crops();
        Inventory inventory = Inventory.CreateStarting(items);

        FarmingActionResult empty = FarmingActions.Harvest(FarmTileState.Untilled.Till(), inventory, items,
            crops, Messages());
        Assert.Equal(FarmingActionStatus.NothingToHarvest, empty.Status);

        FarmTileState seedling = FarmTileState.Untilled.Till().Plant(crops.Get("cropA"));
        FarmingActionResult immature = FarmingActions.Harvest(seedling, inventory, items, crops, Messages());
        Assert.Equal(FarmingActionStatus.NotMature, immature.Status);
        Assert.NotNull(immature.Tile.Crop);
    }

    [Fact]
    public void HarvestFailsWhenTheInventoryIsFullWithoutChangingTheCrop()
    {
        ItemCatalog items = Items();
        CropCatalog crops = Crops();
        Inventory inventory = Inventory.CreateStarting(items);
        Assert.Equal(99 * 5, inventory.Add(FarmingItemIds.CropAProduce, 99 * 5, items));
        CropDefinition cropA = crops.Get("cropA");
        FarmTileState tile = Grown(FarmTileState.Untilled.Till().Plant(cropA), cropA, crops);

        FarmingActionResult result = FarmingActions.Harvest(tile, inventory, items, crops, Messages());

        Assert.Equal(FarmingActionStatus.InventoryFull, result.Status);
        Assert.NotNull(result.Tile.Crop);
        Assert.Equal(99 * 5, inventory.Count(FarmingItemIds.CropAProduce));
    }

    [Fact]
    public void FarmingStateStoresOnlyTilesInsideFarmland()
    {
        ItemCatalog items = Items();
        CropCatalog crops = Crops();
        FarmlandCatalog farmland = Farmland();
        FarmingState state = FarmingState.CreateStarting(items);

        state.SetTile("courtyard", 12, 20, FarmTileState.Untilled.Till().Water(), crops, farmland);
        Assert.Equal(1, state.Count);
        Assert.True(state.GetTile("courtyard", 12, 20).IsWatered);

        state.SetTile("courtyard", 12, 20, FarmTileState.Untilled, crops, farmland);
        Assert.Equal(0, state.Count);
        Assert.True(state.GetTile("courtyard", 12, 20).IsDefault);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            state.SetTile("courtyard", 11, 20, FarmTileState.Untilled.Till(), crops, farmland));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            state.SetTile("room", 12, 20, FarmTileState.Untilled.Till(), crops, farmland));
    }

    [Fact]
    public void FarmingStateAdvanceDayIsMonotonic()
    {
        CropCatalog crops = Crops();
        FarmingState state = FarmingState.CreateStarting(Items());

        Assert.Throws<ArgumentOutOfRangeException>(() => state.AdvanceDay(-1, crops));
        Assert.Equal(0, state.AdvanceDay(0, crops));
        Assert.Equal(0, state.AdvanceDay(2, crops));
        Assert.Throws<ArgumentOutOfRangeException>(() => state.AdvanceDay(1, crops));
    }

    [Fact]
    public void FarmingStateAppliesOneGrowthStepForADayJump()
    {
        ItemCatalog items = Items();
        CropCatalog crops = Crops();
        FarmlandCatalog farmland = Farmland();
        FarmingState state = FarmingState.CreateStarting(items);
        state.SetTile("courtyard", 12, 20,
            FarmTileState.Untilled.Till().Water().Plant(crops.Get("cropA")), crops, farmland);

        int changed = state.AdvanceDay(1, crops);
        Assert.Equal(1, changed);
        Assert.Equal(1, state.GetTile("courtyard", 12, 20).Crop!.Phase);

        state.SetTile("courtyard", 12, 20, state.GetTile("courtyard", 12, 20).Water(), crops, farmland);
        changed = state.AdvanceDay(5, crops);
        Assert.Equal(1, changed);
        Assert.Equal(2, state.GetTile("courtyard", 12, 20).Crop!.Phase);
        Assert.Equal(5, state.LastProcessedDay);
    }

    [Fact]
    public void FarmingStateCaptureAndRestoreRoundTrip()
    {
        ItemCatalog items = Items();
        CropCatalog crops = Crops();
        FarmlandCatalog farmland = Farmland();
        FarmingState state = FarmingState.CreateStarting(items);
        state.SetTile("courtyard", 12, 20,
            FarmTileState.Untilled.Till().Water().Plant(crops.Get("cropA")), crops, farmland);
        state.SetTile("courtyard", 13, 20, FarmTileState.Untilled.Till(), crops, farmland);
        state.AdvanceDay(1, crops);

        FarmingStateSaveData data = state.CaptureState();
        FarmingState restored = FarmingState.Restore(data, items, crops, farmland);

        Assert.Equal(state.LastProcessedDay, restored.LastProcessedDay);
        Assert.Equal(state.Count, restored.Count);
        Assert.Equal(state.Inventory.Count(FarmingItemIds.CropASeed),
            restored.Inventory.Count(FarmingItemIds.CropASeed));
        Assert.Equal(state.GetTile("courtyard", 12, 20), restored.GetTile("courtyard", 12, 20));
        Assert.Equal(state.GetTile("courtyard", 13, 20), restored.GetTile("courtyard", 13, 20));
        Assert.True(restored.GetTile("courtyard", 12, 20).Crop!.Phase == 1);
    }

    [Fact]
    public void RestoreRejectsAnInvalidLastProcessedDay()
    {
        FarmingStateSaveData data = EmptySave() with { LastProcessedDay = -1 };

        Assert.Throws<InvalidDataException>(() => FarmingState.Restore(data, Items(), Crops(), Farmland()));
    }

    [Fact]
    public void RestoreRejectsMissingInventory()
    {
        FarmingStateSaveData data = EmptySave() with { Inventory = null! };

        Assert.Throws<InvalidDataException>(() => FarmingState.Restore(data, Items(), Crops(), Farmland()));
    }

    [Fact]
    public void RestoreRejectsTilesOutsideTheAuthoredFarmland()
    {
        FarmingStateSaveData data = EmptySave() with
        {
            Areas =
            [
                new FarmAreaSaveData
                {
                    AreaId = "courtyard",
                    Tiles = [new FarmTileSaveData { TileX = 11, TileY = 20, IsTilled = true }],
                },
            ],
        };

        Assert.Throws<InvalidDataException>(() => FarmingState.Restore(data, Items(), Crops(), Farmland()));
    }

    [Fact]
    public void RestoreRejectsUnknownAreasAndDuplicateTiles()
    {
        FarmingStateSaveData unknownArea = EmptySave() with
        {
            Areas = [new FarmAreaSaveData { AreaId = "room", Tiles = [] }],
        };
        FarmingStateSaveData duplicate = EmptySave() with
        {
            Areas =
            [
                new FarmAreaSaveData
                {
                    AreaId = "courtyard",
                    Tiles =
                    [
                        new FarmTileSaveData { TileX = 12, TileY = 20, IsTilled = true },
                        new FarmTileSaveData { TileX = 12, TileY = 20, IsTilled = true },
                    ],
                },
            ],
        };
        FarmingStateSaveData duplicateArea = EmptySave() with
        {
            Areas =
            [
                new FarmAreaSaveData { AreaId = "courtyard", Tiles = [] },
                new FarmAreaSaveData { AreaId = "courtyard", Tiles = [] },
            ],
        };

        Assert.Throws<InvalidDataException>(() => FarmingState.Restore(unknownArea, Items(), Crops(), Farmland()));
        Assert.Throws<InvalidDataException>(() => FarmingState.Restore(duplicate, Items(), Crops(), Farmland()));
        Assert.Throws<InvalidDataException>(() => FarmingState.Restore(duplicateArea, Items(), Crops(), Farmland()));
    }

    [Fact]
    public void RestoreRejectsDefaultTilesAndUnknownCrops()
    {
        FarmingStateSaveData defaultTile = EmptySave() with
        {
            Areas =
            [
                new FarmAreaSaveData
                {
                    AreaId = "courtyard",
                    Tiles = [new FarmTileSaveData { TileX = 12, TileY = 20 }],
                },
            ],
        };
        FarmingStateSaveData unknownCrop = EmptySave() with
        {
            Areas =
            [
                new FarmAreaSaveData
                {
                    AreaId = "courtyard",
                    Tiles =
                    [
                        new FarmTileSaveData
                        {
                            TileX = 12,
                            TileY = 20,
                            IsTilled = true,
                            Crop = new CropSaveData { CropId = "missing", Phase = 0, DaysInPhase = 0 },
                        },
                    ],
                },
            ],
        };

        Assert.Throws<InvalidDataException>(() => FarmingState.Restore(defaultTile, Items(), Crops(), Farmland()));
        Assert.Throws<InvalidDataException>(() => FarmingState.Restore(unknownCrop, Items(), Crops(), Farmland()));
    }

    [Fact]
    public void RestoreRejectsAnAreaCountAboveTheLimit()
    {
        FarmAreaSaveData[] areas = Enumerable.Range(0, FarmingSaveLimits.MaximumAreas + 1)
            .Select(index => new FarmAreaSaveData { AreaId = $"area{index}", Tiles = [] })
            .ToArray();
        FarmingStateSaveData data = EmptySave() with { Areas = areas };

        Assert.Throws<InvalidDataException>(() => FarmingState.Restore(data, Items(), Crops(), Farmland()));
    }

    [Fact]
    public void RestoreRejectsATileCountAboveTheLimit()
    {
        FarmlandCatalog farmland = LargeFarmland();
        var tiles = new List<FarmTileSaveData>(FarmingSaveLimits.MaximumTiles + 1);
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
                tiles.Add(new FarmTileSaveData { TileX = x, TileY = y, IsTilled = true });
        tiles.Add(new FarmTileSaveData { TileX = 64, TileY = 0, IsTilled = true });
        FarmingStateSaveData data = EmptySave() with
        {
            Areas = [new FarmAreaSaveData { AreaId = "big", Tiles = tiles.ToArray() }],
        };

        Assert.Throws<InvalidDataException>(() => FarmingState.Restore(data, Items(), Crops(), farmland));
    }

    [Fact]
    public void CalendarUsesWholeDayBoundaries()
    {
        const long day = 864000000000;

        Assert.Equal(3, FarmingCalendar.DayIndex(day * 3 + 5, day));
        Assert.Equal(5, FarmingCalendar.TicksIntoDay(day * 3 + 5, day));
        Assert.Equal(day, FarmingCalendar.NextDayBoundary(0, day));
        Assert.Equal(day * 4, FarmingCalendar.NextDayBoundary(day * 3, day));
        Assert.Equal(day * 4, FarmingCalendar.NextDayBoundary(day * 3 + 1, day));
        Assert.Equal(day * 3, FarmingCalendar.DayStart(3, day));
        Assert.Throws<ArgumentOutOfRangeException>(() => FarmingCalendar.DayIndex(-1, day));
        Assert.Throws<ArgumentOutOfRangeException>(() => FarmingCalendar.TicksIntoDay(0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => FarmingCalendar.DayStart(-1, day));
        Assert.Throws<OverflowException>(() => FarmingCalendar.NextDayBoundary(long.MaxValue, day));
        Assert.Throws<OverflowException>(() => FarmingCalendar.DayStart(long.MaxValue, 2));
    }

    private static InventorySaveData InvalidSave(params InventorySlotSaveData[] used)
    {
        var slots = new InventorySlotSaveData[Inventory.SlotCount];
        for (int index = 0; index < slots.Length; index++)
            slots[index] = index < used.Length
                ? used[index]
                : new InventorySlotSaveData();
        return new InventorySaveData { Slots = slots };
    }

    private static FarmingStateSaveData EmptySave() => new()
    {
        LastProcessedDay = 0,
        Inventory = Inventory.CreateStarting(Items()).CaptureState(),
        Areas = [],
    };

    private static FarmlandCatalog LargeFarmland()
    {
        var regions = new JsonArray
        {
            new JsonObject
            {
                ["id"] = "big.main",
                ["areaId"] = "big",
                ["tileX"] = 0,
                ["tileY"] = 0,
                ["width"] = 64,
                ["height"] = 64,
            },
            new JsonObject
            {
                ["id"] = "big.extra",
                ["areaId"] = "big",
                ["tileX"] = 64,
                ["tileY"] = 0,
                ["width"] = 1,
                ["height"] = 1,
            },
        };
        var document = new JsonObject
        {
            ["dayLengthWorldTicks"] = 864000000000L,
            ["regions"] = regions,
        };
        return FarmingTestData.Read(document.ToJsonString(), FarmlandCatalog.ReadDocument);
    }
}
