using CCChaos.Engine.Collision;
using CCChaos.Engine.Entities;
using CCChaos.Engine.Maps;
using CCChaos.Engine.Persistence;
using CCChaos.Engine.Simulation;
using CCChaos.Engine.World;
using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;
using CCChaos.Game.Resources;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Round-trip real do 18C: o snapshot de recursos acompanha o save principal, restaura em uma
/// sessão nova e reidrata a colisão sem depender de cena, GraphicsDevice ou save pessoal.
/// </summary>
public sealed class ResourcePersistenceTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(),
        "ccchaos-resource-persistence-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void SnapshotRoundTripsThroughTheMainSaveAndRehydratesAnInactiveArea()
    {
        ResourceCatalog catalog = LoadResources();
        ItemCatalog items = FarmingTestData.Items();
        ResourceSession live = ResourceSession.CreateStarting(catalog);
        for (int hit = 0; hit < 9; hit++)
            Assert.Equal(ResourceHitResult.Damaged,
                live.ApplyHit("farm.tree.west_b", FarmingItemIds.Axe).Result);
        Assert.Equal(ResourceHitResult.BecameStump,
            live.ApplyHit("farm.tree.west_b", FarmingItemIds.Axe).Result);
        for (int hit = 0; hit < 4; hit++)
            Assert.Equal(ResourceHitResult.Damaged,
                live.ApplyHit("farm.tree.west_b", FarmingItemIds.Axe).Result);
        Assert.Equal(ResourceHitResult.Removed,
            live.ApplyHit("farm.rock.west", FarmingItemIds.Pickaxe).Result);

        Inventory inventory = Inventory.CreateStarting(items);
        Assert.Equal(17, inventory.Add(FarmingItemIds.Wood, 17, items));
        var farming = new FarmingStateSaveData
        {
            LastProcessedDay = 0,
            Inventory = inventory.CaptureState(),
            Areas = [],
        };
        DemoSaveData data = CreateData(live.CaptureState(), farming);

        Assert.True(Store().Save(data).Succeeded);
        SaveLoadResult<DemoSaveData> loaded = Store().Load();
        Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
        Assert.NotNull(loaded.Value!.Resources);

        ResourceSession restored = ResourceSession.Restore(catalog, loaded.Value.Resources);
        ResourceState tree = restored.Get("farm.tree.west_b");
        ResourceState rock = restored.Get("farm.rock.west");
        Assert.Equal(ResourceStage.Stump, tree.Stage);
        Assert.Equal(1, tree.RemainingHits);
        Assert.Equal(3, tree.Instance.Visual.StumpMinimumRow);
        Assert.Equal(ResourceStage.Removed, rock.Stage);
        Assert.Equal(0, rock.RemainingHits);
        Assert.True(tree.Blocks);
        Assert.False(rock.Blocks);

        // F9 repetido restaura a mesma sessão, sem recriar obstáculos nem conceder materiais.
        ResourceSession second = ResourceSession.Restore(catalog, loaded.Value.Resources);
        Assert.Equal(1, second.Get("farm.tree.west_b").RemainingHits);
        Assert.Equal(ResourceStage.Removed, second.Get("farm.rock.west").Stage);
        Inventory restoredInventory = Inventory.Restore(loaded.Value.Farming!.Inventory, items);
        Assert.Equal(17, restoredInventory.Count(FarmingItemIds.Wood));

        var grid = new DynamicObstacleGrid(LoadFarm());
        var hydrator = new ResourceCollisionHydrator(grid);
        hydrator.Apply(restored, "farm");
        int blocked = hydrator.BlockedCells.Count;
        Assert.Equal(21, blocked);
        Assert.True(grid.IsSolid(3, 25), "O toco salvo continua bloqueando.");
        Assert.False(grid.IsSolid(4, 27), "A pedra removida não volta a bloquear.");
        Assert.False(grid.IsSolid(5, 27));
        Assert.True(grid.IsSolid(9, 19), "Cerca estática permanece sólida.");
        Assert.True(grid.IsSolid(60, 40), "Água estática permanece sólida.");

        // Rebind de área com recursos já alterados: a cena de destino libera a contribuição da
        // área anterior e, ao voltar, reidrata exatamente o mesmo conjunto sem acumular blockers.
        hydrator.Apply(restored, "courtyard");
        Assert.Empty(hydrator.BlockedCells);
        Assert.False(grid.IsSolid(3, 25), "O toco do Farm não bloqueia a área Courtyard.");
        Assert.True(grid.IsSolid(9, 19), "A cerca estática do mapa permanece sólida.");

        hydrator.Apply(restored, "farm");
        Assert.Equal(blocked, hydrator.BlockedCells.Count);
        Assert.True(grid.IsSolid(3, 25));
        Assert.False(grid.IsSolid(4, 27));

        hydrator.Apply(second, "farm");
        Assert.Equal(blocked, hydrator.BlockedCells.Count);
    }

    [Fact]
    public void DayTransitionCandidateCarriesResourcesAndInventoryWithoutMutatingLiveState()
    {
        ResourceCatalog catalog = LoadResources();
        ItemCatalog items = FarmingTestData.Items();
        ResourceSession liveResources = ResourceSession.CreateStarting(catalog);
        for (int hit = 0; hit < 15; hit++)
            Assert.NotEqual(ResourceHitResult.Unchanged,
                liveResources.ApplyHit("farm.tree.west_b", FarmingItemIds.Axe).Result);
        FarmingSession liveFarming = FarmingSession.CreateStarting(items, FarmingTestData.Crops(),
            FarmingTestData.Farmland(), FarmingTestData.Messages());
        Assert.Equal(17, liveFarming.Inventory.Add(FarmingItemIds.Wood, 17, items));

        DayTransitionPlan plan = DayTransitionPlan.Create(0);
        FarmingSession candidateFarming = plan.PrepareFarming(liveFarming);
        DemoSaveData candidate = CreateData(liveResources.CaptureState(),
            candidateFarming.State.CaptureState());

        Assert.Equal(17, liveFarming.Inventory.Count(FarmingItemIds.Wood));
        Assert.Equal(ResourceStage.Removed, liveResources.Get("farm.tree.west_b").Stage);
        Assert.True(Store().Save(candidate).Succeeded);

        SaveLoadResult<DemoSaveData> loaded = Store().Load();
        Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
        ResourceSession restoredResources = ResourceSession.Restore(catalog, loaded.Value!.Resources);
        Assert.Equal(ResourceStage.Removed, restoredResources.Get("farm.tree.west_b").Stage);
        Inventory restoredInventory = Inventory.Restore(loaded.Value.Farming!.Inventory, items);
        Assert.Equal(17, restoredInventory.Count(FarmingItemIds.Wood));

        // Repetir a preparação do mesmo candidato não duplica itens nem loot.
        FarmingSession retry = plan.PrepareFarming(liveFarming);
        Assert.Equal(17, retry.Inventory.Count(FarmingItemIds.Wood));
        Assert.Equal(ResourceStage.Removed, liveResources.Get("farm.tree.west_b").Stage);
    }

    [Fact]
    public void SleepCandidateCarriesResourcesAndInventoryWithoutTouchingLiveState()
    {
        ResourceCatalog catalog = LoadResources();
        ItemCatalog items = FarmingTestData.Items();
        ResourceSession liveResources = ResourceSession.CreateStarting(catalog);
        for (int hit = 0; hit < 9; hit++)
            Assert.Equal(ResourceHitResult.Damaged,
                liveResources.ApplyHit("farm.tree.west_b", FarmingItemIds.Axe).Result);
        ResourceHitOutcome fell = liveResources.ApplyHit("farm.tree.west_b", FarmingItemIds.Axe);
        Assert.Equal(ResourceHitResult.BecameStump, fell.Result);
        for (int hit = 0; hit < 4; hit++)
            Assert.Equal(ResourceHitResult.Damaged,
                liveResources.ApplyHit("farm.tree.west_b", FarmingItemIds.Axe).Result);

        FarmingSession liveFarming = FarmingSession.CreateStarting(items, FarmingTestData.Crops(),
            FarmingTestData.Farmland(), FarmingTestData.Messages());
        Assert.Equal(12, liveFarming.Inventory.Add(fell.Reward!.ItemId, fell.Reward.Quantity, items));

        long sleepAt = 14 * TimeSpan.TicksPerHour;
        DayTransitionPlan plan = DayTransitionPlanner.PlanSleep(sleepAt);
        FarmingSession candidateFarming = plan.PrepareFarming(liveFarming);
        DemoSaveData candidate = DemoSaveData.Capture("farm", new EntityState("player", 5 * 16, 9 * 16), [],
            new DemoAudioSettings { MusicVolume = 0.1f, EffectsVolume = 0.35f, Muted = false },
            new WorldState(), plan.CreateClockState(new SimulationClockState(sleepAt, 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator)),
            candidateFarming.State.CaptureState(), liveResources.CaptureState(),
            DemoSaveData.CurrentCalendarVersion);

        Assert.Equal(1, liveResources.Get("farm.tree.west_b").RemainingHits);
        Assert.Equal(12, liveFarming.Inventory.Count(FarmingItemIds.Wood));
        Assert.True(Store().Save(candidate).Succeeded);

        SaveLoadResult<DemoSaveData> loaded = Store().Load();
        Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
        ResourceSession restored = ResourceSession.Restore(catalog, loaded.Value!.Resources);
        Assert.Equal(ResourceStage.Stump, restored.Get("farm.tree.west_b").Stage);
        Assert.Equal(1, restored.Get("farm.tree.west_b").RemainingHits);
        Inventory restoredInventory = Inventory.Restore(loaded.Value.Farming!.Inventory, items);
        Assert.Equal(12, restoredInventory.Count(FarmingItemIds.Wood));

        // Repetir o candidato a partir do mesmo estado vivo não duplica recompensa nem avança o toco.
        FarmingSession retry = plan.PrepareFarming(liveFarming);
        Assert.Equal(12, retry.Inventory.Count(FarmingItemIds.Wood));
        Assert.Equal(1, liveResources.Get("farm.tree.west_b").RemainingHits);
    }

    [Fact]
    public void LegacySaveWithoutResourcesRestoresEveryInstanceIntact()
    {
        ResourceCatalog catalog = LoadResources();
        Assert.True(Store().Save(CreateData(null)).Succeeded);
        SaveLoadResult<DemoSaveData> loaded = Store().Load();

        Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
        Assert.Null(loaded.Value!.Resources);
        ResourceSession restored = ResourceSession.Restore(catalog, loaded.Value.Resources);
        Assert.All(restored.States, state =>
        {
            Assert.Equal(ResourceStage.Intact, state.Stage);
            Assert.Equal(state.Type.IntactHits, state.RemainingHits);
            Assert.True(state.Blocks);
        });

        var grid = new DynamicObstacleGrid(LoadFarm());
        new ResourceCollisionHydrator(grid).Apply(restored, "farm");
        Assert.True(grid.IsSolid(3, 25));
        Assert.True(grid.IsSolid(4, 27));
        Assert.True(grid.IsSolid(5, 27));
    }

    [Fact]
    public void RestoreRejectsMalformedSnapshotsBeforePublishing()
    {
        ResourceCatalog catalog = LoadResources();
        ResourceInstanceSaveData stump = Entry("farm.tree.west_b", "stump", 1);

        Assert.Throws<InvalidDataException>(() => ResourceSession.Restore(catalog, new ResourceSaveData
        {
            Instances = [stump, Entry("farm.tree.west_b", "removed", 0)],
        }));
        Assert.Throws<InvalidDataException>(() => ResourceSession.Restore(catalog, new ResourceSaveData
        {
            Instances = [Entry("farm.tree.unknown", "intact", 10)],
        }));
        Assert.Throws<InvalidDataException>(() => ResourceSession.Restore(catalog, new ResourceSaveData
        {
            Instances = [Entry("farm.tree.west_b", "removed", 0) with { AreaId = "courtyard" }],
        }));
        Assert.Throws<InvalidDataException>(() => ResourceSession.Restore(catalog, new ResourceSaveData
        {
            Instances = [Entry("farm.tree.west_b", "intact", 0)],
        }));
        Assert.Throws<InvalidDataException>(() => ResourceSession.Restore(catalog, new ResourceSaveData
        {
            Instances = [Entry("farm.tree.west_b", "removed", 1)],
        }));
        Assert.Throws<InvalidDataException>(() => ResourceSession.Restore(catalog, new ResourceSaveData
        {
            Instances = [Entry("farm.rock.west", "stump", 1)],
        }));
        Assert.Throws<InvalidDataException>(() => ResourceSession.Restore(catalog, new ResourceSaveData
        {
            Instances = [Entry("farm.tree.west_b", "unknown", 1)],
        }));
        Assert.Throws<InvalidDataException>(() => ResourceSession.Restore(catalog, new ResourceSaveData
        {
            Instances = null!,
        }));
    }

    private static ResourceInstanceSaveData Entry(string instanceId, string stage, int remainingHits) => new()
    {
        AreaId = "farm",
        InstanceId = instanceId,
        Stage = stage,
        RemainingHits = remainingHits,
    };

    private static DemoSaveData CreateData(ResourceSaveData? resources,
        FarmingStateSaveData? farming = null) => new()
    {
        AreaId = "courtyard",
        Player = new EntityState("player", 32, 32),
        Npcs = [],
        Audio = new DemoAudioSettings { MusicVolume = 0.1f, EffectsVolume = 0.35f, Muted = false },
        WorldTime = new SimulationClockState(0, 0,
            DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator),
        Farming = farming,
        Resources = resources,
    };

    private JsonSaveStore<DemoSaveData> Store() =>
        new(new TestLocation(_directory), "save.json", version: 1);

    private static ResourceCatalog LoadResources()
    {
        string path = Path.Combine(FarmingTestData.ContentRoot(), "Data", "resources.json");
        using FileStream stream = File.OpenRead(path);
        return ResourceCatalog.ReadDocument(stream);
    }

    private static TileMap LoadFarm() =>
        TiledMapReader.Load(Path.Combine(FarmingTestData.ContentRoot(), "Data", "Maps", "Farm.tmj"));

    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }

    private sealed record TestLocation(string DirectoryPath) : IStorageLocation;
}
