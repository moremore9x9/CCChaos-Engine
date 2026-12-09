using CCChaos.Engine.Entities;
using CCChaos.Engine.Persistence;
using CCChaos.Engine.Simulation;
using CCChaos.Engine.World;
using CCChaos.Game;
using CCChaos.Game.Farming;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Fixtures A-H do Stage 17C. Os testes usam catálogos reais, o mesmo JsonSaveStore do jogo
/// e diretórios temporários; nenhum save pessoal ou GraphicsDevice é acessado.
/// </summary>
public sealed class FarmingPersistenceTests : IDisposable
{
    private const string Courtyard = "farm";
    private const string Room = "farmhouse";
    private const int TileX = 12;
    private const int TileY = 20;
    private const long DayLength = 864000000000;

    private readonly string _directory = Path.Combine(Path.GetTempPath(),
        "ccchaos-farming-persistence-" + Guid.NewGuid().ToString("N"));

    private static ItemCatalog Items() => FarmingTestData.Items();
    private static CropCatalog Crops() => FarmingTestData.Crops();
    private static FarmlandCatalog Farmland() => FarmingTestData.Farmland();
    private static FarmingMessages Messages() => FarmingTestData.Messages();

    private static FarmingSession NewSession() =>
        FarmingSession.CreateStarting(Items(), Crops(), Farmland(), Messages());

    private static FarmingSession PlantedSession(string seedItemId)
    {
        FarmingSession session = NewSession();
        Assert.Equal(FarmingActionStatus.Success,
            session.UseTool(Courtyard, TileX, TileY, FarmingItemIds.Hoe).Status);
        Assert.Equal(FarmingActionStatus.Success,
            session.Plant(Courtyard, TileX, TileY, seedItemId).Status);
        return session;
    }

    private static void WaterAndAdvance(FarmingSession session)
    {
        Assert.Equal(FarmingActionStatus.Success,
            session.UseTool(Courtyard, TileX, TileY, FarmingItemIds.WateringCan).Status);
        session.AdvanceToDay(session.LastProcessedDay + 1);
    }

    [Fact]
    public void FixtureA_NewGameStartsWithTwelveSlotsAndNoCultivatedTiles()
    {
        FarmingSession session = NewSession();

        Assert.Equal(0, session.LastProcessedDay);
        Assert.Equal(0, session.State.Count);
        Assert.Equal(Inventory.SlotCount, session.Inventory.Slots.Count);
        AssertSlot(session.Inventory, 0, FarmingItemIds.Hoe, 1);
        AssertSlot(session.Inventory, 1, FarmingItemIds.WateringCan, 1);
        AssertSlot(session.Inventory, 2, FarmingItemIds.Axe, 1);
        AssertSlot(session.Inventory, 3, FarmingItemIds.Pickaxe, 1);
        AssertSlot(session.Inventory, 4, FarmingItemIds.CropASeed, 6);
        AssertSlot(session.Inventory, 5, FarmingItemIds.CropBSeed, 4);
        AssertSlot(session.Inventory, 6, FarmingItemIds.StarterSword, 1);
        for (int index = 7; index < Inventory.SlotCount; index++)
            Assert.True(session.Inventory.Slots[index].IsEmpty);
    }

    [Fact]
    public void FixtureB_SaveBeforeGrowthRestoresInventoryAndSoilExactly()
    {
        FarmingSession session = PlantedSession(FarmingItemIds.CropASeed);
        Assert.Equal(FarmingActionStatus.Success,
            session.UseTool(Courtyard, TileX, TileY, FarmingItemIds.WateringCan).Status);
        Assert.Equal(5, session.Inventory.Count(FarmingItemIds.CropASeed));

        FarmingSession restored = SaveLoadAndRestore(
            CreateData(session.State.CaptureState(), worldTicks: 0, Courtyard));

        Assert.Equal(0, restored.LastProcessedDay);
        AssertSlot(restored.Inventory, 0, FarmingItemIds.Hoe, 1);
        AssertSlot(restored.Inventory, 1, FarmingItemIds.WateringCan, 1);
        AssertSlot(restored.Inventory, 2, FarmingItemIds.Axe, 1);
        AssertSlot(restored.Inventory, 3, FarmingItemIds.Pickaxe, 1);
        AssertSlot(restored.Inventory, 4, FarmingItemIds.CropASeed, 5);
        AssertSlot(restored.Inventory, 5, FarmingItemIds.CropBSeed, 4);
        FarmTileState tile = restored.State.GetTile(Courtyard, TileX, TileY);
        Assert.True(tile.IsTilled);
        Assert.True(tile.IsWatered);
        Assert.Equal(FarmingCropIds.CropA, tile.Crop!.CropId);
        Assert.Equal(0, tile.Crop.Phase);
        Assert.Equal(0, tile.Crop.DaysInPhase);
    }

    [Fact]
    public void FixtureC_WateredBoundaryAppliesExactlyOneIncrementAcrossReloads()
    {
        FarmingSession session = PlantedSession(FarmingItemIds.CropASeed);
        WaterAndAdvance(session);

        FarmTileState afterBoundary = session.State.GetTile(Courtyard, TileX, TileY);
        Assert.Equal(1, afterBoundary.Crop!.Phase);
        Assert.Equal(0, afterBoundary.Crop.DaysInPhase);
        Assert.False(afterBoundary.IsWatered);

        FarmingSession restored = SaveLoadAndRestore(
            CreateData(session.State.CaptureState(), DayLength, Courtyard));
        FarmTileState restoredTile = restored.State.GetTile(Courtyard, TileX, TileY);
        Assert.Equal(1, restored.LastProcessedDay);
        Assert.Equal(1, restoredTile.Crop!.Phase);
        Assert.Equal(0, restoredTile.Crop.DaysInPhase);

        FarmingSession dryRestore = FarmingSession.RestoreForWorldDay(restored.State.CaptureState(),
            Items(), Crops(), Farmland(), Messages(), currentDay: 2);
        Assert.Equal(2, dryRestore.LastProcessedDay);
        Assert.Equal(1, dryRestore.State.GetTile(Courtyard, TileX, TileY).Crop!.Phase);
    }

    [Fact]
    public void FixtureD_DryInactiveDaysConsumeTheRecordedWateringOnlyOnce()
    {
        FarmingSession session = PlantedSession(FarmingItemIds.CropASeed);
        Assert.Equal(FarmingActionStatus.Success,
            session.UseTool(Courtyard, TileX, TileY, FarmingItemIds.WateringCan).Status);

        session.AdvanceToDay(7);

        FarmTileState skipped = session.State.GetTile(Courtyard, TileX, TileY);
        Assert.Equal(7, session.LastProcessedDay);
        Assert.Equal(1, skipped.Crop!.Phase);
        Assert.False(skipped.IsWatered);

        FarmingSession restored = SaveLoadAndRestore(CreateData(session.State.CaptureState(),
            7 * DayLength, Room));
        Assert.Equal(7, restored.LastProcessedDay);
        Assert.Equal(1, restored.State.GetTile(Courtyard, TileX, TileY).Crop!.Phase);
        Assert.Equal(5, restored.Inventory.Count(FarmingItemIds.CropASeed));

        FarmingSession reentered = FarmingSession.RestoreForWorldDay(restored.State.CaptureState(),
            Items(), Crops(), Farmland(), Messages(), currentDay: 8);
        Assert.Equal(1, reentered.State.GetTile(Courtyard, TileX, TileY).Crop!.Phase);
    }

    [Fact]
    public void FixtureE_RegrowingCropYieldsTwoRewardsWithoutDuplicationAcrossReloads()
    {
        CropDefinition cropB = Crops().Get(FarmingCropIds.CropB);
        FarmingSession session = PlantedSession(FarmingItemIds.CropBSeed);
        for (int day = 0; day < cropB.TotalGrowthDays; day++)
            WaterAndAdvance(session);
        Assert.True(session.State.GetTile(Courtyard, TileX, TileY).IsMature(Crops()));

        Assert.Equal(FarmingActionStatus.Success,
            session.Harvest(Courtyard, TileX, TileY).Status);
        Assert.Equal(1, session.Inventory.Count(FarmingItemIds.CropBProduce));
        Assert.True(session.State.GetTile(Courtyard, TileX, TileY).Crop!.IsRegrowing);

        WaterAndAdvance(session);
        Assert.Equal(1, session.State.GetTile(Courtyard, TileX, TileY).Crop!.RegrowDaysRemaining);

        FarmingSession restored = SaveLoadAndRestore(CreateData(session.State.CaptureState(),
            session.LastProcessedDay * DayLength, Courtyard));
        Assert.Equal(1, restored.Inventory.Count(FarmingItemIds.CropBProduce));
        CropState regrowing = restored.State.GetTile(Courtyard, TileX, TileY).Crop!;
        Assert.True(regrowing.IsRegrowing);
        Assert.Equal(1, regrowing.RegrowDaysRemaining);

        WaterAndAdvance(restored);
        Assert.True(restored.State.GetTile(Courtyard, TileX, TileY).IsMature(Crops()));
        Assert.Equal(FarmingActionStatus.Success,
            restored.Harvest(Courtyard, TileX, TileY).Status);
        Assert.Equal(2, restored.Inventory.Count(FarmingItemIds.CropBProduce));
        Assert.True(restored.State.GetTile(Courtyard, TileX, TileY).Crop!.IsRegrowing);
        Assert.Equal(FarmingActionStatus.NotMature,
            restored.Harvest(Courtyard, TileX, TileY).Status);
        Assert.Equal(2, restored.Inventory.Count(FarmingItemIds.CropBProduce));

        FarmingSession reloaded = SaveLoadAndRestore(CreateData(restored.State.CaptureState(),
            restored.LastProcessedDay * DayLength, Courtyard));
        Assert.Equal(2, reloaded.Inventory.Count(FarmingItemIds.CropBProduce));
        Assert.True(reloaded.State.GetTile(Courtyard, TileX, TileY).Crop!.IsRegrowing);
    }

    [Fact]
    public void FixtureF_SaveInAnotherAreaRestoresOutdoorFarmingAndWorldClock()
    {
        FarmingSession session = PlantedSession(FarmingItemIds.CropASeed);
        WaterAndAdvance(session);
        session.AdvanceToDay(3);
        Assert.Equal(1, session.State.GetTile(Courtyard, TileX, TileY).Crop!.Phase);

        long worldTicks = 3 * DayLength + 12 * TimeSpan.TicksPerHour;
        DemoSaveData saved = CreateData(session.State.CaptureState(), worldTicks, Room);
        Assert.True(Store().Save(saved).Succeeded);

        SaveLoadResult<DemoSaveData> loaded = Store().Load();
        Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
        Assert.Equal(Room, loaded.Value!.AreaId);
        Assert.NotNull(loaded.Value.Farming);

        var template = new SimulationClock(
            DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
        (SimulationClock clock, WorldState _) = loaded.Value.CreateRestoredState(template);
        Assert.Equal(worldTicks, clock.WorldTicks);
        long currentDay = FarmingCalendar.DayIndex(clock.WorldTicks, DayLength);
        Assert.Equal(3, currentDay);

        FarmingSession restored = FarmingSession.RestoreForWorldDay(loaded.Value.Farming,
            Items(), Crops(), Farmland(), Messages(), currentDay);
        Assert.Equal(3, restored.LastProcessedDay);
        Assert.Equal(1, restored.State.GetTile(Courtyard, TileX, TileY).Crop!.Phase);
        Assert.Equal(5, restored.Inventory.Count(FarmingItemIds.CropASeed));
    }

    [Fact]
    public void FixtureG_LegacySavePreservesWorldAndTimeAndInitializesStarterOnlyOnce()
    {
        const long worldTicks = 2 * DayLength;
        JsonSaveStore<DemoSaveData> store = Store();
        DemoSaveData legacyData = CreateData(null, worldTicks, Courtyard) with
        {
            Areas =
            [
                new AreaSaveData
                {
                    AreaId = Room,
                    PlacedObjects =
                    [
                        new PlacedObjectState
                        {
                            Id = "placed.room.3.4.1",
                            DefinitionId = "tree",
                            TileX = 3,
                            TileY = 4,
                        },
                    ],
                    LastProcessedWorldTicks = 0,
                },
            ],
        };
        Assert.True(store.Save(legacyData).Succeeded);

        SaveLoadResult<DemoSaveData> loaded = store.Load();
        Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
        Assert.Null(loaded.Value!.Farming);

        var template = new SimulationClock(
            DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
        (SimulationClock clock, WorldState world) = loaded.Value.CreateRestoredState(template);
        Assert.Equal(worldTicks, clock.WorldTicks);
        Assert.True(world.TryGet(Room, out AreaWorldState? room));
        Assert.Equal(1, room!.Count);

        FarmingSession legacy = FarmingSession.RestoreForWorldDay(null, Items(), Crops(), Farmland(),
            Messages(), currentDay: 2);
        Assert.Equal(2, legacy.LastProcessedDay);
        Assert.Equal(0, legacy.State.Count);
        Assert.Equal(6, legacy.Inventory.Count(FarmingItemIds.CropASeed));
        Assert.Equal(4, legacy.Inventory.Count(FarmingItemIds.CropBSeed));

        DemoSaveData resaved = loaded.Value with { Farming = legacy.State.CaptureState() };
        Assert.True(Store().Save(resaved).Succeeded);
        SaveLoadResult<DemoSaveData> reloaded = Store().Load();
        Assert.Equal(SaveLoadStatus.Loaded, reloaded.Status);
        Assert.NotNull(reloaded.Value!.Farming);
        FarmingSession restored = FarmingSession.RestoreForWorldDay(reloaded.Value.Farming,
            Items(), Crops(), Farmland(), Messages(), currentDay: 2);
        Assert.Equal(6, restored.Inventory.Count(FarmingItemIds.CropASeed));
        Assert.Equal(4, restored.Inventory.Count(FarmingItemIds.CropBSeed));
        Assert.Equal(0, restored.State.Count);
    }

    [Fact]
    public void LegacyInventoryMissingToolsIsReconciledWithoutRecreatingTheStartingKit()
    {
        Inventory inventory = LegacyInventory(
            Stack(FarmingItemIds.Hoe, 1),
            Stack(FarmingItemIds.WateringCan, 1),
            Stack(FarmingItemIds.CropASeed, 6),
            Stack(FarmingItemIds.CropBSeed, 4));

        Assert.False(inventory.ReconcileLegacyTools(Items()));
        Assert.False(inventory.ToolReconciliationPending);
        Assert.Equal(1, inventory.Count(FarmingItemIds.Axe));
        Assert.Equal(1, inventory.Count(FarmingItemIds.Pickaxe));
        Assert.Equal(6, inventory.Count(FarmingItemIds.CropASeed));
        Assert.Equal(4, inventory.Count(FarmingItemIds.CropBSeed));

        Assert.False(inventory.ReconcileLegacyTools(Items()));
        Assert.Equal(1, inventory.Count(FarmingItemIds.Axe));
        Assert.Equal(1, inventory.Count(FarmingItemIds.Pickaxe));
    }

    [Fact]
    public void FullLegacyInventoryKeepsThePendingMarkerUntilRealSpaceAppears()
    {
        Inventory inventory = LegacyInventory(Enumerable.Range(0, Inventory.SlotCount)
            .Select(_ => Stack(FarmingItemIds.CropASeed, 99)).ToArray());
        Assert.True(inventory.ReconcileLegacyTools(Items()));
        Assert.True(inventory.ToolReconciliationPending);
        Assert.Equal(0, inventory.Count(FarmingItemIds.Axe));
        Assert.Equal(0, inventory.Count(FarmingItemIds.Pickaxe));

        Inventory restored = Inventory.Restore(inventory.CaptureState(), Items());
        Assert.True(restored.ToolReconciliationPending);
        Assert.True(restored.ReconcileLegacyTools(Items()));
        Assert.Equal(0, restored.Count(FarmingItemIds.Axe));

        Assert.True(restored.Remove(FarmingItemIds.CropASeed, 99, Items()));
        Assert.True(restored.ReconcileLegacyTools(Items()));
        Assert.Equal(1, restored.Count(FarmingItemIds.Axe));
        Assert.Equal(0, restored.Count(FarmingItemIds.Pickaxe));
        Assert.True(restored.ToolReconciliationPending);

        Assert.True(restored.Remove(FarmingItemIds.CropASeed, 99, Items()));
        Assert.False(restored.ReconcileLegacyTools(Items()));
        Assert.Equal(1, restored.Count(FarmingItemIds.Axe));
        Assert.Equal(1, restored.Count(FarmingItemIds.Pickaxe));
        Assert.False(restored.ToolReconciliationPending);
        Assert.Equal(10 * 99, restored.Count(FarmingItemIds.CropASeed));
    }

    [Fact]
    public void LegacyToolReconciliationOnLoadIsOneShotAndPendingBlocksRetry()
    {
        Inventory legacy = LegacyInventory(
            Stack(FarmingItemIds.Hoe, 1),
            Stack(FarmingItemIds.WateringCan, 1),
            Stack(FarmingItemIds.CropASeed, 6),
            Stack(FarmingItemIds.CropBSeed, 4));
        FarmingSession firstLoad = SessionWith(legacy);

        Assert.False(firstLoad.ReconcileLegacyToolsOnLoad());
        Assert.Equal(1, firstLoad.Inventory.Count(FarmingItemIds.Axe));
        Assert.Equal(1, firstLoad.Inventory.Count(FarmingItemIds.Pickaxe));
        Assert.False(firstLoad.Inventory.ToolReconciliationPending);

        Inventory full = LegacyInventory(Enumerable.Range(0, Inventory.SlotCount)
            .Select(_ => Stack(FarmingItemIds.CropASeed, 99)).ToArray());
        Assert.True(full.ReconcileLegacyTools(Items()));
        Assert.True(full.Remove(FarmingItemIds.CropASeed, 99, Items()));
        FarmingSession pendingWithSpace = SessionWith(full);

        // O load não reinterpreta a pendência como nova oportunidade, mesmo com slot livre.
        Assert.True(pendingWithSpace.ReconcileLegacyToolsOnLoad());
        Assert.Equal(0, pendingWithSpace.Inventory.Count(FarmingItemIds.Axe));
        Assert.True(pendingWithSpace.Inventory.ToolReconciliationPending);

        // Um evento explícito de capacidade consome a pendência e concede só o que cabe.
        Assert.True(pendingWithSpace.ReconcileLegacyTools());
        Assert.Equal(1, pendingWithSpace.Inventory.Count(FarmingItemIds.Axe));
        Assert.Equal(0, pendingWithSpace.Inventory.Count(FarmingItemIds.Pickaxe));
        Assert.True(pendingWithSpace.Inventory.ToolReconciliationPending);
    }

    [Fact]
    public void PlantingTheLastSeedConsumesThePendingToolReconciliation()
    {
        Inventory inventory = LegacyInventory(
            new[]
            {
                Stack(FarmingItemIds.Hoe, 1),
                Stack(FarmingItemIds.WateringCan, 1),
                Stack(FarmingItemIds.CropASeed, 1),
            }.Concat(Enumerable.Range(0, 9)
                .Select(_ => Stack(FarmingItemIds.CropBSeed, 99))).ToArray());
        var state = new FarmingStateSaveData
        {
            LastProcessedDay = 0,
            Inventory = inventory.CaptureState(),
            Areas = [],
        };
        FarmingSession session = FarmingSession.Restore(state, Items(), Crops(), Farmland(), Messages());
        Assert.True(session.ReconcileLegacyTools());
        Assert.True(session.Inventory.ToolReconciliationPending);

        Assert.Equal(FarmingActionStatus.Success,
            session.UseTool(Courtyard, TileX, TileY, FarmingItemIds.Hoe).Status);
        Assert.Equal(FarmingActionStatus.Success,
            session.Plant(Courtyard, TileX, TileY, FarmingItemIds.CropASeed).Status);

        Assert.Equal(0, session.Inventory.Count(FarmingItemIds.CropASeed));
        Assert.Equal(1, session.Inventory.Count(FarmingItemIds.Axe));
        Assert.Equal(0, session.Inventory.Count(FarmingItemIds.Pickaxe));
        Assert.True(session.Inventory.ToolReconciliationPending);

        Assert.True(session.Inventory.Remove(FarmingItemIds.CropBSeed, 99, Items()));
        Assert.False(session.ReconcileLegacyTools());
        Assert.Equal(1, session.Inventory.Count(FarmingItemIds.Axe));
        Assert.Equal(1, session.Inventory.Count(FarmingItemIds.Pickaxe));
        Assert.False(session.Inventory.ToolReconciliationPending);
    }

    [Fact]
    public void FixtureH_CorruptFarmingDataIsRejectedWithoutReplacingTheLiveSession()
    {
        FarmingSession live = PlantedSession(FarmingItemIds.CropASeed);
        Assert.Equal(FarmingActionStatus.Success,
            live.UseTool(Courtyard, TileX, TileY, FarmingItemIds.WateringCan).Status);
        live.AdvanceToDay(1);
        Assert.Equal(FarmingActionStatus.Success,
            live.UseTool(Courtyard, TileX, TileY, FarmingItemIds.WateringCan).Status);

        InventorySaveData validInventory = Inventory.CreateStarting(Items()).CaptureState();
        FarmingStateSaveData valid = new()
        {
            LastProcessedDay = 0,
            Inventory = validInventory,
            Areas = [],
        };

        AssertRejected(live, valid with { LastProcessedDay = -1 }, currentDay: 1);
        AssertRejected(live, valid with { LastProcessedDay = 2 }, currentDay: 1);

        InventorySaveData wrongSlots = validInventory with { Slots = [] };
        AssertRejected(live, valid with { Inventory = wrongSlots }, currentDay: 1);

        InventorySaveData overflow = Inventory.CreateStarting(Items()).CaptureState();
        overflow.Slots[4] = overflow.Slots[4] with { Quantity = 100 };
        AssertRejected(live, valid with { Inventory = overflow }, currentDay: 1);

        InventorySaveData unknownItem = Inventory.CreateStarting(Items()).CaptureState();
        unknownItem.Slots[0] = new InventorySlotSaveData { ItemId = "missing", Quantity = 1 };
        AssertRejected(live, valid with { Inventory = unknownItem }, currentDay: 1);

        FarmTileSaveData unknownCrop = new()
        {
            TileX = TileX,
            TileY = TileY,
            IsTilled = true,
            Crop = new CropSaveData { CropId = "missing", Phase = 0, DaysInPhase = 0 },
        };
        AssertRejected(live, valid with
        {
            Areas =
            [
                new FarmAreaSaveData { AreaId = Courtyard, Tiles = [unknownCrop] },
            ],
        }, currentDay: 1);

        FarmTileSaveData duplicate = new() { TileX = TileX, TileY = TileY, IsTilled = true };
        AssertRejected(live, valid with
        {
            Areas =
            [
                new FarmAreaSaveData
                {
                    AreaId = Courtyard,
                    Tiles = [duplicate, duplicate],
                },
            ],
        }, currentDay: 1);

        FarmAreaSaveData[] tooManyAreas = Enumerable.Range(0, FarmingSaveLimits.MaximumAreas + 1)
            .Select(index => new FarmAreaSaveData { AreaId = $"area{index}", Tiles = [] })
            .ToArray();
        AssertRejected(live, valid with { Areas = tooManyAreas }, currentDay: 1);
    }

    [Fact]
    public void FixtureH_MalformedFarmingObjectIsRejectedInsteadOfBecomingLegacy()
    {
        JsonSaveStore<DemoSaveData> store = Store();
        Assert.True(store.Save(CreateData(null, worldTicks: 0, Courtyard)).Succeeded);

        SaveLoadResult<DemoSaveData> legacy = store.Load();
        Assert.Equal(SaveLoadStatus.Loaded, legacy.Status);
        Assert.Null(legacy.Value!.Farming);

        string malformed = File.ReadAllText(store.FilePath)
            .Replace("\"farming\": null", "\"farming\": {\"lastProcessedDay\":0,\"inventory\":{\"slots\":[]}}",
                StringComparison.Ordinal);
        File.WriteAllText(store.FilePath, malformed);

        SaveLoadResult<DemoSaveData> loaded = store.Load();
        Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
        Assert.NotNull(loaded.Value!.Farming);
        Assert.Throws<InvalidDataException>(() => FarmingSession.RestoreForWorldDay(loaded.Value.Farming,
            Items(), Crops(), Farmland(), Messages(), currentDay: 0));
    }

    [Fact]
    public void FixtureH_OversizedSaveFileIsRejectedAndPreserved()
    {
        JsonSaveStore<DemoSaveData> store = Store();
        Directory.CreateDirectory(_directory);
        byte[] oversized = new byte[1024 * 1024 + 1];
        Array.Fill(oversized, (byte)' ');
        File.WriteAllBytes(store.FilePath, oversized);

        SaveLoadResult<DemoSaveData> result = store.Load();

        Assert.Equal(SaveLoadStatus.Invalid, result.Status);
        Assert.Equal(oversized, File.ReadAllBytes(store.FilePath));
    }

    private static FarmingSession SessionWith(Inventory inventory) =>
        FarmingSession.Restore(new FarmingStateSaveData
        {
            LastProcessedDay = 0,
            Inventory = inventory.CaptureState(),
            Areas = [],
        }, Items(), Crops(), Farmland(), Messages());

    private static Inventory LegacyInventory(params InventorySlotSaveData[] entries)
    {
        var slots = new InventorySlotSaveData[Inventory.SlotCount];
        for (int index = 0; index < slots.Length; index++)
            slots[index] = index < entries.Length ? entries[index] : Stack(null, 0);
        return Inventory.Restore(new InventorySaveData { Slots = slots }, Items());
    }

    private static InventorySlotSaveData Stack(string? itemId, int quantity) =>
        new() { ItemId = itemId, Quantity = quantity };

    private static void AssertSlot(Inventory inventory, int index, string itemId, int quantity)
    {
        Assert.Equal(itemId, inventory.Slots[index].ItemId);
        Assert.Equal(quantity, inventory.Slots[index].Quantity);
    }

    private static void AssertRejected(FarmingSession live, FarmingStateSaveData malformed, long currentDay)
    {
        FarmingStateSaveData before = live.State.CaptureState();
        int beforeCount = live.State.Count;

        Assert.Throws<InvalidDataException>(() => FarmingSession.RestoreForWorldDay(malformed,
            Items(), Crops(), Farmland(), Messages(), currentDay));

        Assert.Equal(before.LastProcessedDay, live.LastProcessedDay);
        Assert.Equal(beforeCount, live.State.Count);
        foreach (FarmAreaSaveData area in before.Areas!)
            foreach (FarmTileSaveData tile in area.Tiles)
                Assert.Equal(ExpectedTile(tile), live.State.GetTile(area.AreaId, tile.TileX, tile.TileY));
        for (int index = 0; index < Inventory.SlotCount; index++)
        {
            Assert.Equal(before.Inventory.Slots[index].ItemId, live.Inventory.Slots[index].ItemId);
            Assert.Equal(before.Inventory.Slots[index].Quantity, live.Inventory.Slots[index].Quantity);
        }
    }

    private static FarmTileState ExpectedTile(FarmTileSaveData data) => new()
    {
        IsTilled = data.IsTilled,
        IsWatered = data.IsWatered,
        Crop = data.Crop is null ? null : new CropState
        {
            CropId = data.Crop.CropId,
            Phase = data.Crop.Phase,
            DaysInPhase = data.Crop.DaysInPhase,
            IsRegrowing = data.Crop.IsRegrowing,
            RegrowDaysRemaining = data.Crop.RegrowDaysRemaining,
        },
    };

    private FarmingSession SaveLoadAndRestore(DemoSaveData data)
    {
        Assert.True(Store().Save(data).Succeeded);
        SaveLoadResult<DemoSaveData> loaded = Store().Load();
        Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
        var template = new SimulationClock(
            DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
        (SimulationClock clock, WorldState _) = loaded.Value!.CreateRestoredState(template);
        long day = FarmingCalendar.DayIndex(clock.WorldTicks, DayLength);
        return FarmingSession.RestoreForWorldDay(loaded.Value.Farming, Items(), Crops(), Farmland(),
            Messages(), day);
    }

    private static DemoSaveData CreateData(FarmingStateSaveData? farming, long worldTicks, string areaId) => new()
    {
        AreaId = areaId,
        Player = new EntityState("player", 32, 32),
        Npcs = [],
        Audio = new DemoAudioSettings { MusicVolume = 0.1f, EffectsVolume = 0.35f, Muted = false },
        WorldTime = new SimulationClockState(worldTicks, 0,
            DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator),
        Farming = farming,
    };

    private JsonSaveStore<DemoSaveData> Store() =>
        new(new TestLocation(_directory), "save.json", version: 1);

    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }

    private sealed record TestLocation(string DirectoryPath) : IStorageLocation;
}
