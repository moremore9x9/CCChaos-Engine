using CCChaos.Engine.Entities;
using CCChaos.Engine.Persistence;
using CCChaos.Engine.Simulation;
using CCChaos.Game;
using CCChaos.Game.Farming;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class FarmingIntegrationTests : IDisposable
{
    private const string AreaId = "farm";
    private const int TileX = 12;
    private const int TileY = 20;

    private readonly string _directory =
        Path.Combine(Path.GetTempPath(), "ccchaos-farming-integration-" + Guid.NewGuid().ToString("N"));

    private static ItemCatalog Items() => FarmingTestData.Items();
    private static CropCatalog Crops() => FarmingTestData.Crops();
    private static FarmlandCatalog Farmland() => FarmingTestData.Farmland();
    private static FarmingMessages Messages() => FarmingTestData.Messages();

    private static FarmingSession NewSession() =>
        FarmingSession.CreateStarting(Items(), Crops(), Farmland(), Messages());

    [Fact]
    public void SelectedToolAndSeedDriveTheSessionTransactions()
    {
        FarmingSession session = NewSession();

        Assert.Equal(FarmingActionStatus.NotFarmland,
            session.UseTool("farmhouse", TileX, TileY, FarmingItemIds.Hoe).Status);
        Assert.Equal(FarmingActionStatus.SelectTool,
            session.UseTool(AreaId, TileX, TileY, FarmingItemIds.CropASeed).Status);
        Assert.Equal(FarmingActionStatus.Success,
            session.UseTool(AreaId, TileX, TileY, FarmingItemIds.Hoe).Status);
        Assert.Equal(FarmingActionStatus.Success,
            session.UseTool(AreaId, TileX, TileY, FarmingItemIds.WateringCan).Status);
        Assert.Equal(FarmingActionStatus.SelectSeed,
            session.Plant(AreaId, TileX, TileY, FarmingItemIds.Hoe).Status);
        Assert.Equal(FarmingActionStatus.Success,
            session.Plant(AreaId, TileX, TileY, FarmingItemIds.CropASeed).Status);

        Assert.Equal(5, session.Inventory.Count(FarmingItemIds.CropASeed));
        Assert.Equal(FarmingCropIds.CropA, session.State.GetTile(AreaId, TileX, TileY).Crop!.CropId);
    }

    [Fact]
    public void WateredDaysGrowTheCropAndHarvestUsesTheRealInventory()
    {
        FarmingSession session = NewSession();
        session.UseTool(AreaId, TileX, TileY, FarmingItemIds.Hoe);
        session.Plant(AreaId, TileX, TileY, FarmingItemIds.CropASeed);

        for (int day = 0; day < 4; day++)
        {
            Assert.Equal(FarmingActionStatus.Success,
                session.UseTool(AreaId, TileX, TileY, FarmingItemIds.WateringCan).Status);
            session.AdvanceToDay(session.LastProcessedDay + 1);
        }

        FarmTileState tile = session.State.GetTile(AreaId, TileX, TileY);
        Assert.True(tile.IsMature(session.Crops));
        Assert.Equal(FarmingActionStatus.Success, session.Harvest(AreaId, TileX, TileY).Status);
        Assert.Equal(1, session.Inventory.Count(FarmingItemIds.CropAProduce));
        Assert.Null(session.State.GetTile(AreaId, TileX, TileY).Crop);
        Assert.Equal(FarmingActionStatus.NothingToHarvest,
            session.Harvest(AreaId, TileX, TileY).Status);
    }

    [Fact]
    public void FarmAreaSupportsTillingWateringGrowthSleepAndHarvest()
    {
        const string farm = "farm";
        const int tileX = 20;
        const int tileY = 28;
        FarmingSession session = NewSession();
        Assert.True(session.OverlapsFarmland(farm, tileX, tileY, 1, 1));

        Assert.Equal(FarmingActionStatus.Success,
            session.UseTool(farm, tileX, tileY, FarmingItemIds.Hoe).Status);
        Assert.Equal(FarmingActionStatus.Success,
            session.Plant(farm, tileX, tileY, FarmingItemIds.CropASeed).Status);

        // AdvanceToDay é a fronteira acionada pelo sono; quatro regas completam o ciclo.
        for (int day = 0; day < 4; day++)
        {
            Assert.Equal(FarmingActionStatus.Success,
                session.UseTool(farm, tileX, tileY, FarmingItemIds.WateringCan).Status);
            session.AdvanceToDay(session.LastProcessedDay + 1);
        }

        FarmTileState mature = session.State.GetTile(farm, tileX, tileY);
        Assert.True(mature.IsMature(session.Crops));
        Assert.Equal(FarmingActionStatus.Success, session.Harvest(farm, tileX, tileY).Status);
        Assert.Equal(1, session.Inventory.Count(FarmingItemIds.CropAProduce));
        Assert.Null(session.State.GetTile(farm, tileX, tileY).Crop);

        // Um dia seco não avança a fase: a rega é consumida no primeiro limite.
        Assert.Equal(FarmingActionStatus.Success,
            session.Plant(farm, tileX, tileY, FarmingItemIds.CropASeed).Status);
        session.AdvanceToDay(session.LastProcessedDay + 1);
        FarmTileState dry = session.State.GetTile(farm, tileX, tileY);
        Assert.False(dry.IsWatered);
        Assert.Equal(0, dry.Crop!.Phase);
        Assert.Equal(0, dry.Crop.DaysInPhase);
    }

    [Fact]
    public void FarmFarmingStateSurvivesSaveRoundTripWithInactiveCourtyardProgress()
    {
        const string farm = "farm";
        const int tileX = 36;
        const int tileY = 24;
        FarmingSession session = NewSession();
        session.UseTool(farm, tileX, tileY, FarmingItemIds.Hoe);
        session.Plant(farm, tileX, tileY, FarmingItemIds.CropASeed);

        var store = new JsonSaveStore<DemoSaveData>(new TestLocation(_directory), "save.json", version: 1);
        var data = new DemoSaveData
        {
            AreaId = farm,
            Player = new EntityState("player", 5 * 16, 9 * 16),
            Npcs = [],
            Audio = new DemoAudioSettings { MusicVolume = 0.1f, EffectsVolume = 0.35f, Muted = false },
            Areas =
            [
                new AreaSaveData
                {
                    AreaId = "farm",
                    PlacedObjects = [],
                    LastProcessedWorldTicks = 2 * TimeSpan.TicksPerHour,
                },
            ],
            WorldTime = new SimulationClockState(0, 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator),
            Farming = session.State.CaptureState(),
        };
        Assert.True(store.Save(data).Succeeded);

        SaveLoadResult<DemoSaveData> loaded = new JsonSaveStore<DemoSaveData>(
            new TestLocation(_directory), "save.json", version: 1).Load();
        Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
        Assert.Equal("farm", loaded.Value!.AreaId);
        AreaSaveData courtyard = Assert.Single(loaded.Value.Areas!);
        Assert.Equal("farm", courtyard.AreaId);
        Assert.Equal(2 * TimeSpan.TicksPerHour, courtyard.LastProcessedWorldTicks);

        FarmingSession restored = FarmingSession.RestoreForWorldDay(loaded.Value.Farming, Items(), Crops(),
            Farmland(), Messages(), currentDay: 0);
        FarmTileState tile = restored.State.GetTile(farm, tileX, tileY);
        Assert.True(tile.IsTilled);
        Assert.Equal(FarmingCropIds.CropA, tile.Crop!.CropId);
        Assert.True(restored.OverlapsFarmland("farm", tileX, tileY, 1, 1));
    }

    [Fact]
    public void AdvanceToDayProcessesOneGrowthStepAndClearsWatering()
    {
        FarmingSession session = NewSession();
        session.UseTool(AreaId, TileX, TileY, FarmingItemIds.Hoe);
        session.UseTool(AreaId, TileX, TileY, FarmingItemIds.WateringCan);
        session.Plant(AreaId, TileX, TileY, FarmingItemIds.CropASeed);

        session.AdvanceToDay(5);

        FarmTileState tile = session.State.GetTile(AreaId, TileX, TileY);
        Assert.Equal(5, session.LastProcessedDay);
        Assert.False(tile.IsWatered);
        Assert.Equal(1, tile.Crop!.Phase);
        Assert.Equal(0, tile.Crop.DaysInPhase);
    }

    [Fact]
    public void RestoreForWorldDayHandlesLegacyLateAndAheadSaves()
    {
        FarmingSession legacy = FarmingSession.RestoreForWorldDay(null, Items(), Crops(), Farmland(),
            Messages(), currentDay: 3);
        Assert.Equal(3, legacy.LastProcessedDay);
        InventorySlot[] expected = Inventory.CreateStarting(Items()).Slots.ToArray();
        expected[6] = InventorySlot.Empty;
        Assert.Equal(expected, legacy.Inventory.Slots);

        FarmingSession source = NewSession();
        source.UseTool(AreaId, TileX, TileY, FarmingItemIds.Hoe);
        source.UseTool(AreaId, TileX, TileY, FarmingItemIds.WateringCan);
        source.Plant(AreaId, TileX, TileY, FarmingItemIds.CropASeed);
        FarmingStateSaveData data = source.State.CaptureState();

        FarmingSession late = FarmingSession.RestoreForWorldDay(data, Items(), Crops(), Farmland(),
            Messages(), currentDay: 4);
        Assert.Equal(4, late.LastProcessedDay);
        FarmTileState lateTile = late.State.GetTile(AreaId, TileX, TileY);
        Assert.False(lateTile.IsWatered);
        Assert.Equal(1, lateTile.Crop!.Phase);

        FarmingStateSaveData ahead = data with { LastProcessedDay = 5 };
        Assert.Throws<InvalidDataException>(() => FarmingSession.RestoreForWorldDay(ahead, Items(), Crops(),
            Farmland(), Messages(), currentDay: 4));
    }

    [Fact]
    public void FarmlandRejectsDynamicFootprintsOnlyInsideAuthoredRegions()
    {
        FarmingSession session = NewSession();

        Assert.True(session.OverlapsFarmland(AreaId, 12, 20, 1, 1));
        Assert.True(session.OverlapsFarmland(AreaId, 16, 23, 2, 1));
        Assert.True(session.OverlapsFarmland(AreaId, 31, 20, 1, 1));
        Assert.False(session.OverlapsFarmland(AreaId, 8, 20, 1, 1));
        Assert.False(session.OverlapsFarmland(AreaId, 60, 20, 1, 1));
        Assert.False(session.OverlapsFarmland("farmhouse", 12, 20, 1, 1));
    }

    [Fact]
    public void SaveRoundTripEmbedsAndRestoresFarmingState()
    {
        FarmingSession session = NewSession();
        session.UseTool(AreaId, TileX, TileY, FarmingItemIds.Hoe);
        session.Plant(AreaId, TileX, TileY, FarmingItemIds.CropASeed);

        var store = new JsonSaveStore<DemoSaveData>(new TestLocation(_directory), "save.json", version: 1);
        var data = new DemoSaveData
        {
            AreaId = AreaId,
            Player = new EntityState("player", 32, 32),
            Npcs = [],
            Audio = new DemoAudioSettings { MusicVolume = 0.1f, EffectsVolume = 0.35f, Muted = false },
            Farming = session.State.CaptureState(),
        };
        Assert.True(store.Save(data).Succeeded);

        SaveLoadResult<DemoSaveData> loaded = new JsonSaveStore<DemoSaveData>(
            new TestLocation(_directory), "save.json", version: 1).Load();
        Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
        Assert.NotNull(loaded.Value!.Farming);

        FarmingSession restored = FarmingSession.RestoreForWorldDay(loaded.Value.Farming, Items(), Crops(),
            Farmland(), Messages(), currentDay: 0);
        Assert.Equal(5, restored.Inventory.Count(FarmingItemIds.CropASeed));
        FarmTileState tile = restored.State.GetTile(AreaId, TileX, TileY);
        Assert.True(tile.IsTilled);
        Assert.Equal(FarmingCropIds.CropA, tile.Crop!.CropId);
    }

    [Fact]
    public void VisualFramesFollowSoilWaterAndCropState()
    {
        CropCatalog crops = Crops();
        FarmTileState dry = FarmTileState.Untilled.Till();
        FarmTileState wet = dry.Water();

        Assert.Equal(FarmingAtlas.TilledDryFrame, FarmingVisuals.SoilFrame(dry));
        Assert.Equal(FarmingAtlas.TilledWetFrame, FarmingVisuals.SoilFrame(wet));

        CropDefinition cropA = crops.Get(FarmingCropIds.CropA);
        FarmTileState plantedDry = dry.Plant(cropA);
        FarmTileState plantedWet = wet.Plant(cropA);
        Assert.Equal(FarmingAtlas.TilledDryFrame, FarmingVisuals.SoilFrame(plantedDry));
        Assert.Equal(FarmingAtlas.TilledWetFrame, FarmingVisuals.SoilFrame(plantedWet));

        FarmTileState wateredAfterPlant = plantedDry.Water();
        Assert.Equal(FarmingAtlas.TilledWetFrame, FarmingVisuals.SoilFrame(wateredAfterPlant));

        CropState seedling = CropState.Plant(cropA);
        Assert.Equal(FarmingAtlas.CropASeedlingFrame, FarmingVisuals.CropFrame(seedling, crops));
        Assert.Equal(FarmingAtlas.CropAMatureFrame,
            FarmingVisuals.CropFrame(seedling with { Phase = cropA.MaturePhase, DaysInPhase = 2 }, crops));

        CropDefinition cropB = crops.Get(FarmingCropIds.CropB);
        CropState regrowing = new()
        {
            CropId = cropB.Id,
            Phase = cropB.MaturePhase,
            DaysInPhase = 0,
            IsRegrowing = true,
            RegrowDaysRemaining = 2,
        };
        Assert.Equal(FarmingAtlas.CropBRegrowFrame, FarmingVisuals.CropFrame(regrowing, crops));
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }

    private sealed record TestLocation(string DirectoryPath) : IStorageLocation;
}
