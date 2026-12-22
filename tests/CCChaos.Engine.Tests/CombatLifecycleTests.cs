using System.Text;
using System.Text.Json.Nodes;
using CCChaos.Engine.Collision;
using CCChaos.Engine.Entities;
using CCChaos.Engine.Maps;
using CCChaos.Engine.Persistence;
using CCChaos.Engine.Simulation;
using CCChaos.Game;
using CCChaos.Game.Combat;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;
using CCChaos.Game.Resources;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class CombatLifecycleTests
{
    private static readonly Vector2 Footprint = new(16);

    [Fact]
    public void SessionHealthSurvivesRebindAndProtectionDoesNotHeal()
    {
        var player = new PlayerCombatState();
        Assert.False(player.ShouldShowHealth(isArena: false));
        Assert.True(player.ShouldShowHealth(isArena: true));
        Assert.True(player.ResolveContact(5, 0, new Vector2(10, 0), Vector2.Zero).Accepted);
        player.ClearTransient();
        Assert.True(player.ShouldShowHealth(isArena: false));
        player.ProtectArenaEntry();
        Assert.True(player.ResolveContact(5, 0, new Vector2(10, 0), Vector2.Zero).Invulnerable);
        player.Update(TimeSpan.FromMilliseconds(499));
        Assert.True(player.IsInvulnerable);
        player.Update(TimeSpan.FromMilliseconds(1));
        Assert.False(player.IsInvulnerable);
        Assert.Equal(95, player.Health.CurrentHealth);
        player.Restore(37);
        Assert.Equal(37, player.Health.CurrentHealth);
        Assert.False(player.IsRecoiling);
    }

    [Fact]
    public void LethalContactBlocksSaveAndRecoveryRetriesOnlyOnRequest()
    {
        var player = new PlayerCombatState();
        Assert.True(player.TryStartGuard(new Point(-1, 0), eligible: true));
        PlayerContactResult lethal = player.ResolveContact(100, 0, new Vector2(10, 0), Vector2.Zero);
        Assert.True(lethal.Defeated);
        Assert.False(player.IsGuarding);
        Assert.False(player.IsRecoiling);
        Assert.False(player.TryStartGuard(new Point(1, 0), eligible: true));
        Assert.False(player.ResolveContact(5, 0, new Vector2(10, 0), Vector2.Zero).Defeated);
        Assert.Throws<InvalidDataException>(() => CombatSaveData.Capture(player.Health.CurrentHealth));
        Assert.Throws<InvalidDataException>(() => PlayerCombatState.GetWakeHealth(0, voluntarySleep: false));
        int prepared = 0;
        int published = 0;
        int disposed = 0;
        int errors = 0;

        bool Attempt(bool request, string? failure) => player.TryRescue(request,
            () =>
            {
                prepared++;
                if (failure == "prepare") throw new InvalidOperationException(failure);
                return new object();
            },
            _ => { if (failure == "validate") throw new InvalidDataException(failure); },
            _ => { Assert.Equal(0, player.Health.CurrentHealth); published++; },
            _ => disposed++, _ => errors++);

        Assert.False(Attempt(false, "prepare"));
        Assert.False(Attempt(false, null));
        Assert.False(Attempt(true, "validate"));
        Assert.False(Attempt(false, null));
        Assert.Equal(0, player.Health.CurrentHealth);
        Assert.Equal(0, published);
        Assert.Equal(1, disposed);
        Assert.Equal(2, errors);
        Assert.True(Attempt(true, null));
        Assert.False(Attempt(true, null));
        Assert.Equal(3, prepared);
        Assert.Equal(1, published);
        Assert.Equal(10, player.Health.CurrentHealth);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(101, 1)]
    [InlineData(-1, 1)]
    [InlineData(63, 0)]
    [InlineData(63, 2)]
    public void InvalidHealthOrVersionCannotBeInterpretedAsLegacy(int hp, int version)
    {
        var snapshot = new CombatSaveData { PlayerHealth = hp, Version = version };
        Assert.Throws<InvalidDataException>(() => snapshot.Validate("farm"));
    }

    [Theory]
    [InlineData(10, false, 50)]
    [InlineData(63, false, 63)]
    [InlineData(100, false, 100)]
    [InlineData(10, true, 100)]
    public void WakeHealthIsCalculatedWithoutMutatingLife(int hp, bool voluntary, int expected)
    {
        var player = new PlayerCombatState();
        player.Restore(hp);
        Assert.Equal(expected, PlayerCombatState.GetWakeHealth(player.Health.CurrentHealth, voluntary));
        Assert.Equal(hp, player.Health.CurrentHealth);
    }

    [Fact]
    public void SwordGrantPreservesToolsOrderAndPendingReconciliationAcrossLoad()
    {
        ItemCatalog items = FarmingTestData.Items();
        FarmingSession preFarming = FarmingSession.RestoreForWorldDay(null, items, FarmingTestData.Crops(),
            FarmingTestData.Farmland(), FarmingTestData.Messages(), currentDay: 2);
        Assert.Equal(0, preFarming.Inventory.Count(FarmingItemIds.StarterSword));
        Inventory newGame = Inventory.CreateStarting(items);
        Assert.Equal(FarmingItemIds.StarterSword, newGame.Slots[6].ItemId);
        Assert.Equal(SwordGrantResult.AlreadyOwned, ArenaVisit.GrantSword(newGame, items));

        InventorySlotSaveData[] oldSlots = Enumerable.Range(0, Inventory.SlotCount).Select(i =>
            new InventorySlotSaveData { ItemId = i == 0 ? FarmingItemIds.Hoe : FarmingItemIds.CropASeed,
                Quantity = i == 0 ? 1 : 99 }).ToArray();
        var legacy = Inventory.Restore(new InventorySaveData { Slots = oldSlots, ToolReconciliationPending = true }, items);
        InventorySlot[] before = legacy.Slots.ToArray();
        Assert.Equal(SwordGrantResult.InventoryFull, ArenaVisit.GrantSword(legacy, items));
        Assert.Equal(before, legacy.Slots);
        Assert.True(legacy.Remove(FarmingItemIds.CropASeed, 99, items));
        Assert.Equal(SwordGrantResult.Granted, ArenaVisit.GrantSword(legacy, items));
        Assert.Equal(FarmingItemIds.Hoe, legacy.Slots[0].ItemId);
        Assert.Equal(FarmingItemIds.StarterSword, legacy.Slots[1].ItemId);
        Assert.True(legacy.ToolReconciliationPending);
        var restored = Inventory.Restore(legacy.CaptureState(), items);
        Assert.Equal(SwordGrantResult.AlreadyOwned, ArenaVisit.GrantSword(restored, items));
        Assert.Equal(1, restored.Count(FarmingItemIds.StarterSword));
        Assert.Equal(legacy.Slots.ToArray(), restored.Slots);
    }

    [Fact]
    public void TwoGelsRewardRealFatalSwingsOnceIncludingWhenInventoryIsFull()
    {
        var world = new ArenaTestWorld(twoGels: true);
        ArenaVisit visit = ArenaVisit.Restore(world.Catalog, null, world.EnemyCollision);
        GreenGel[] gels = visit.Enemies.Select(life => new GreenGel(life, world.EnemyCollision)).ToArray();
        var executor = new CombatActionExecutor(world.Grid, gels, visit.RecordDefeat);
        ItemCatalog items = FarmingTestData.Items();
        Inventory full = Inventory.Restore(new InventorySaveData
        {
            Slots = Enumerable.Range(0, Inventory.SlotCount).Select(_ =>
                new InventorySlotSaveData { ItemId = FarmingItemIds.Wood, Quantity = 99 }).ToArray(),
        }, items);

        for (int hit = 1; hit <= 12; hit++)
        {
            Swing(executor, new Vector2(1368, 1064), expectedHits: 2);
            Assert.All(gels, gel =>
            {
                Assert.Equal(24 - hit * 2, gel.Health.CurrentHealth);
                Assert.Equal(hit == 12, gel.Life.Pickup.HasValue);
                gel.Update(TimeSpan.FromMilliseconds(400), new Vector2(1368, 1064), lineOfSight: false);
            });
        }
        Swing(executor, new Vector2(1360, 1064), expectedHits: 0);
        Vector2 midpoint = (gels[0].Life.Pickup!.Value.Center + gels[1].Life.Pickup!.Value.Center) * 0.5f;
        Assert.Equal(0, visit.Collect(midpoint, world.Grid, full, items));
        Assert.True(gels[0].Life.Pickup.HasValue);
        Assert.True(full.Remove(FarmingItemIds.Wood, 99, items));
        Assert.True(full.CanAdd(FarmingItemIds.Slime, 1, items));
        Assert.Equal(2, visit.Collect(midpoint, world.Grid, full, items));
        Assert.Equal(2, full.Count(FarmingItemIds.Slime));
        visit.RecordDefeat(gels[0]);
        Assert.Empty(visit.Capture().Pickups);

        var fresh = ArenaVisit.Restore(world.Catalog, null, world.EnemyCollision);
        fresh.RecordDefeat(gels[0]);
        Assert.All(fresh.Enemies, enemy => Assert.Equal(24, enemy.Health.CurrentHealth));
        Assert.Empty(fresh.Capture().Pickups);
    }

    [Fact]
    public void PickupRequiresRangeSightAndUsesStackCapacityInAnOccupiedInventory()
    {
        var world = new ArenaTestWorld();
        ArenaVisit visit = ArenaVisit.Restore(world.Catalog, null, world.EnemyCollision);
        GreenGel gel = Defeat(world, visit);
        ArenaPickup pickup = gel.Life.Pickup!.Value;
        ItemCatalog items = FarmingTestData.Items();
        Inventory inventory = Inventory.Restore(new InventorySaveData
        {
            Slots = Enumerable.Range(0, Inventory.SlotCount).Select(i => new InventorySlotSaveData
            {
                ItemId = i == 0 ? FarmingItemIds.Slime : FarmingItemIds.Wood,
                Quantity = i == 0 ? 98 : 99,
            }).ToArray(),
        }, items);
        Assert.Equal(0, visit.Collect(pickup.Center + new Vector2(13, 0), world.Grid, inventory, items));
        float side = pickup.Center.X % 16 < 8 ? -10 : 10;
        Vector2 near = pickup.Center + new Vector2(side, 0);
        var blocker = new Point((int)near.X / 16, (int)near.Y / 16);
        world.Grid.AddObstacle(blocker, new Point(1, 1));
        Assert.Equal(0, visit.Collect(near, world.Grid, inventory, items));
        Assert.True(world.Grid.RemoveObstacle(blocker.X, blocker.Y));
        Assert.Equal(1, visit.Collect(near, world.Grid, inventory, items));
        Assert.Equal(99, inventory.Count(FarmingItemIds.Slime));
        Assert.Equal(0, visit.Collect(pickup.Center, world.Grid, inventory, items));
    }

    [Fact]
    public void SaveStoreRoundTripsWoundedAndDeadGelsAndPickupBeforeAndAfterCollection()
    {
        var arena = new ArenaTestWorld(twoGels: true);
        var world = new DayTransitionTestWorld();
        world.PrepareDirtyLiveState();
        ValleyWeather rainyDay = ValleyWeather.Create(0xDEBAC123, 2);
        world.Farming.State.WaterOutdoorSoil(world.Maps);
        ArenaVisit visit = ArenaVisit.Restore(arena.Catalog, null, arena.EnemyCollision);
        GreenGel gel = Defeat(arena, visit);
        GreenGel wounded = new(visit.Enemies[1], arena.EnemyCollision);
        Assert.True(wounded.ApplyAttack(3, new Vector2(300, 232)).Accepted);
        Assert.Equal(22, wounded.Health.CurrentHealth);
        ArenaPickup reward = gel.Life.Pickup!.Value;

        string directory = Directory.CreateTempSubdirectory("ccchaos-19c-save-").FullName;
        try
        {
            var store = new JsonSaveStore<DemoSaveData>(new TestLocation(directory), "save.json", 1);
            DemoSaveData Snapshot() => DemoSaveData.Capture("farm", new EntityState("player", 80, 224),
                [
                    new DemoNpc.State(new EntityState("farm.neighbor", 12 * 16, 18 * 16), 0) { AreaId = "farm" },
                    new DemoNpc.State(new EntityState("farm.traveler", 88 * 16, 18 * 16), 0) { AreaId = "farm" },
                    new DemoNpc.State(new EntityState("farm.itinerant", 48 * 16, 18 * 16), 0) { AreaId = "farm" },
                ],
                world.Audio, world.World, new SimulationClockState(2 * TimeSpan.TicksPerDay, 0,
                    DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator),
                world.Farming.State.CaptureState(), world.Resources.CaptureState(), 1)
                with { Combat = CombatSaveData.Capture(67, visit), Weather = rainyDay };

            Assert.True(store.Save(Snapshot()).Succeeded);
            DemoSaveData pending = store.Load().Value!;
            Assert.Equal(67, pending.SavedPlayerHealth);
            Assert.Equal(rainyDay, pending.Weather);
            Assert.Equal(0, pending.Validate([arena.Map, world.Maps[1]], Footprint,
                world.GetProp, world.Clock, world.Farmland, world.Catalog));
            Assert.Equal(ResourceStage.Removed, ResourceSession.Restore(world.Catalog, pending.Resources)
                .Get("farm.rock.west").Stage);
            ArenaVisit loaded = ArenaVisit.Restore(arena.Catalog, pending.Combat!.Arena, arena.EnemyCollision);
            Assert.Equal(reward, loaded.Enemies[0].Pickup);
            Assert.Equal(22, loaded.Enemies[1].Health.CurrentHealth);
            var rebound = new GreenGel(loaded.Enemies[0], arena.EnemyCollision);
            Assert.True(rebound.IsDefeated);
            Assert.False(rebound.IsRecoiling);
            Assert.False(rebound.CanDealContact);
            Assert.Equal(1, loaded.Collect(reward.Center, arena.Grid, world.Farming.Inventory, world.Farming.Items));
            Assert.Equal(0, loaded.Collect(reward.Center, arena.Grid, world.Farming.Inventory, world.Farming.Items));
            visit = loaded;
            byte[] previousBytes = File.ReadAllBytes(store.FilePath);
            var boundedStore = new JsonSaveStore<DemoSaveData>(new TestLocation(directory), "save.json", 1,
                maxFileBytes: 512);
            Assert.False(boundedStore.Save(Snapshot()).Succeeded);
            Assert.Equal(previousBytes, File.ReadAllBytes(store.FilePath));
            Assert.Equal(1, world.Farming.Inventory.Count(FarmingItemIds.Slime));
            Assert.Empty(visit.Capture().Pickups);

            Assert.True(store.Save(Snapshot()).Succeeded);
            DemoSaveData consumed = store.Load().Value!;
            ArenaVisit restored = ArenaVisit.Restore(arena.Catalog, consumed.Combat!.Arena, arena.EnemyCollision);
            Assert.Equal(0, restored.Enemies[0].Health.CurrentHealth);
            Assert.Empty(restored.Capture().Pickups);
            Inventory savedItems = Inventory.Restore(consumed.Farming!.Inventory, world.Farming.Items);
            Assert.Equal(1, savedItems.Count(FarmingItemIds.Slime));
            Assert.Equal(0, restored.Collect(reward.Center, arena.Grid, savedItems, world.Farming.Items));

            JsonNode json = JsonNode.Parse(File.ReadAllText(store.FilePath))!;
            json["data"]!.AsObject().Remove("combat");
            json["data"]!.AsObject().Remove("weather");
            File.WriteAllText(store.FilePath, json.ToJsonString());
            DemoSaveData legacy = store.Load().Value!;
            Assert.Null(legacy.Combat);
            Assert.Equal(100, legacy.SavedPlayerHealth);
            Assert.All(ArenaVisit.Restore(arena.Catalog, legacy.Combat?.Arena, arena.EnemyCollision).Enemies,
                life => Assert.Equal(24, life.Health.CurrentHealth));
            json["data"]!["combat"] = null;
            File.WriteAllText(store.FilePath, json.ToJsonString());
            Assert.Equal(SaveLoadStatus.Invalid, store.Load().Status);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void RejectsIncoherentVisitWhileLiveVisitRemainsUntouched()
    {
        var arena = new ArenaTestWorld(twoGels: true);
        ArenaVisit live = ArenaVisit.Restore(arena.Catalog, null, arena.EnemyCollision);
        GreenGel gel = Defeat(arena, live);
        ArenaVisitSaveData good = live.Capture();
        ArenaEnemySaveData first = good.Enemies[0];
        ArenaEnemySaveData other = good.Enemies[1];
        ArenaPickupSaveData pickup = Assert.Single(good.Pickups);
        ArenaVisitSaveData[] invalid =
        [
            good with { AreaId = "farmhouse" },
            good with { Enemies = [first] },
            good with { Enemies = [first, first] },
            good with { Enemies = [first with { InstanceId = "unknown" }, other] },
            good with { Enemies = [first with { Health = 1 }, other] },
            good with { Enemies = [first with { X = float.NaN }, other] },
            good with { Enemies = [first with { X = 80, Y = 224 }, other] },
            good with { Enemies = [first with { X = -1 }, other] },
            good with { Enemies = [first with { X = 288, Y = 176 }, other] },
            good with { Pickups = [pickup, pickup] },
            good with { Pickups = [pickup with { EnemyId = other.InstanceId }] },
            good with { Pickups = [pickup with { Quantity = 2 }] },
            good with { Pickups = [pickup with { ItemId = "wood" }] },
            good with { Pickups = [pickup with { X = pickup.X + 1 }] },
        ];
        foreach (ArenaVisitSaveData malformed in invalid)
            Assert.Throws<InvalidDataException>(() => ArenaVisit.Restore(arena.Catalog, malformed, arena.EnemyCollision));
        Assert.Throws<InvalidDataException>(() => CombatSaveData.Capture(80, live).Validate("farmhouse"));
        Assert.Null(CombatSaveData.Capture(80).Arena);
        Assert.Equal(0, gel.Health.CurrentHealth);
        Assert.Equal(good.Pickups, live.Capture().Pickups);
    }

    internal static GreenGel Defeat(ArenaTestWorld world, ArenaVisit visit)
    {
        GreenGel gel = new(visit.Enemies[0], world.EnemyCollision);
        var executor = new CombatActionExecutor(world.Grid, [gel], visit.RecordDefeat);
        for (int hit = 0; hit < 12; hit++)
        {
            var origin = gel.Position - new Vector2(31, 0);
            Swing(executor, origin, expectedHits: 1);
            gel.Update(TimeSpan.FromMilliseconds(400), origin + new Vector2(8), lineOfSight: false);
        }
        return gel;
    }

    private static void Swing(CombatActionExecutor executor, Vector2 origin, int expectedHits)
    {
        Assert.True(executor.TryBegin(FarmingTestData.Items().Get(FarmingItemIds.StarterSword), origin,
            Footprint, new Point(1, 0), pointerWorld: null));
        Assert.Equal(expectedHits, executor.Advance(TimeSpan.FromMilliseconds(80)).HitCount);
        Assert.Equal(0, executor.Advance(TimeSpan.FromMilliseconds(100)).HitCount);
        Assert.True(executor.Advance(TimeSpan.FromMilliseconds(220)).Completed);
    }

    private sealed record TestLocation(string DirectoryPath) : IStorageLocation;

    internal sealed class ArenaTestWorld
    {
        public EnemyCatalog Catalog { get; }
        public MapAssets.Definition Map { get; }
        public DynamicObstacleGrid Grid { get; }
        public ArenaEnemyCollision EnemyCollision { get; }

        public ArenaTestWorld(bool twoGels = false)
        {
            string root = FarmingTestData.ContentRoot();
            TileMap map = TiledMapReader.Load(Path.Combine(root, "Content", "Maps", "Farm.tmj"));
            PropAssets.Definition propDoc;
            using (FileStream propStream = File.OpenRead(Path.Combine(root, "Content", "Data", "props.json")))
                propDoc = PropAssets.ReadDocument(propStream);
            Dictionary<string, PropAssets.PropDefinition> props =
                PropAssets.BuildDefinitions(propDoc, textureSize: null);
            Map = MapAssets.Definition.Read(map, "Content/Maps/Farm.tmj", 16, Footprint, id => props[id]);
            Grid = new DynamicObstacleGrid(map);
            EnemyCollision = new ArenaEnemyCollision(Grid, Map.Spawns.Values, Footprint);
            string json = File.ReadAllText(Path.Combine(root, "Content", "Data", "enemies.json"));
            if (twoGels)
                json = FarmingTestData.MutateContentFile("Content/Data/enemies.json", node =>
                {
                    JsonObject other = (JsonObject)node["spawns"]![0]!.DeepClone();
                    other["id"] = "farm.green_gel.02";
                    other["x"] = 1392;
                    other["y"] = 1072;
                    node["types"]![0]!["recoilDistance"] = 0;
                    node["spawns"]!.AsArray().Add(other);
                });
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
            Catalog = EnemyCatalog.ReadDocument(stream);
        }
    }
}
