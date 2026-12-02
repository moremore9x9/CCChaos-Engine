using System.Text.Json;
using System.Text.Json.Nodes;
using CCChaos.Engine.Entities;
using CCChaos.Engine.Persistence;
using CCChaos.Engine.Simulation;
using CCChaos.Engine.World;
using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Combat;
using CCChaos.Game.Farming;
using CCChaos.Game.Resources;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class SeasonalIntegrationTests
{
    private const uint Seed = 0xC21A2026;
    private const string Farm = "farm";
    private const string Garden = "courtyard";

    [Fact]
    public void OneHundredFourteenNightsThroughAllSeasonsAndReplayTheFinalCheckpoint()
    {
        var world = new DayTransitionTestWorld();
        string directory = Directory.CreateTempSubdirectory("ccchaos-21-soak-").FullName;
        try
        {
            var slot = new JsonSaveStore<DemoSaveData>(new Location(directory), "save.json", 1);
            var failingSlot = new JsonSaveStore<DemoSaveData>(new Location(directory), "save.json", 1, maxFileBytes: 128);
            var arenaSlot = new JsonSaveStore<DemoSaveData>(new Location(directory), "arena.json", 1);
            var replaySlot = new JsonSaveStore<DemoSaveData>(new Location(directory), "replay.json", 1);
            var arena = new CombatLifecycleTests.ArenaTestWorld();
            MapAssets.Definition[] maps = [.. world.Maps, arena.Map];
            Assert.Empty(MapAssets.Definition.FindLinkErrors(maps, "start", requireSleepPoint: true));
            (string From, string To)[] links =
            [
                (Farm, Garden), (Garden, Farm), (Garden, "room"), ("room", Garden),
                (Garden, ArenaVisit.ArenaAreaId), (ArenaVisit.ArenaAreaId, Garden),
            ];
            foreach ((string from, string to) in links)
                Assert.Contains(maps.Single(map => map.Id == from).Transitions, link => link.TargetMap == to);
            var resources = new ResourceGameplayHarness(world.Maps[0].Map, world.Catalog, Farm);
            FarmingSession farming = resources.Farming;
            WorldState placed = world.World;
            ResourceSession resourceState = resources.Session;
            SimulationClock clock = world.Clock;
            ValleyWeather weather = ValleyWeather.Create(Seed);
            using FileStream scheduleFile = File.OpenRead(Path.Combine(FarmingTestData.ContentRoot(), "Data", "schedules.json"));
            NpcScheduleCatalog schedules = NpcScheduleCatalog.ReadDocument(scheduleFile);
            PlayerAssets assets = NpcScheduleTests.CreateHeadlessPlayerAssets();
            NpcRoster NewRoster(long? start = null) =>
                new(maps, schedules, assets, interactionRange: 48, TimeSpan.FromSeconds(1), start);
            NpcRoster roster = NewRoster(0);
            int saves = 0;
            int failures = 0;
            int checkpoints = 0;
            int snowDays = 0;

            Assert.True(farming.UseTool(Farm, 9, 20, FarmingItemIds.Hoe).Succeeded);
            Assert.True(farming.Plant(Farm, 9, 20, FarmingItemIds.CropBSeed).Succeeded);
            Assert.True(farming.UseTool(Farm, 9, 20, FarmingItemIds.WateringCan).Succeeded);
            Assert.True(farming.UseTool(Farm, 10, 20, FarmingItemIds.Hoe).Succeeded);
            Assert.True(farming.UseTool(Garden, 12, 20, FarmingItemIds.Hoe).Succeeded);
            Assert.True(farming.Plant(Garden, 12, 20, FarmingItemIds.CropASeed).Succeeded);
            AreaWorldState farmArea = placed.GetOrCreate(Farm);
            Assert.True(farmArea.TryAdd("tree", new Point(6, 9), out PlacedObjectState? treeProp));

            ResourceState tree = resourceState.Get("farm.tree.west_b");
            for (int hit = 0; hit < 9; hit++)
                Assert.Equal(ResourceHitResult.Damaged, resources.Execute(tree, FarmingItemIds.Axe).Outcome);
            Assert.Equal(0, farming.Inventory.Count(FarmingItemIds.Wood));
            Assert.Equal(ResourceHitResult.BecameStump, resources.Execute(tree, FarmingItemIds.Axe).Outcome);
            Assert.Equal(12, farming.Inventory.Count(FarmingItemIds.Wood));
            for (int hit = 0; hit < 4; hit++)
                Assert.Equal(ResourceHitResult.Damaged, resources.Execute(tree, FarmingItemIds.Axe).Outcome);
            Assert.Equal(12, farming.Inventory.Count(FarmingItemIds.Wood));
            Assert.Equal(ResourceHitResult.Removed, resources.Execute(tree, FarmingItemIds.Axe).Outcome);
            ResourceState rock = resourceState.Get("farm.rock.west");
            int fill = farming.Inventory.Add(FarmingItemIds.Wood, 1200, farming.Items);
            Assert.All(farming.Inventory.Slots, slot => Assert.False(slot.IsEmpty));
            ResourceActionResult refused = resources.Execute(rock, FarmingItemIds.Pickaxe);
            Assert.False(refused.Accepted);
            Assert.Equal(farming.Messages.InventoryFull, refused.Message);
            Assert.Equal(1, rock.RemainingHits);
            Assert.Equal(0, farming.Inventory.Count(FarmingItemIds.Stone));
            Assert.True(farming.Inventory.Remove(FarmingItemIds.Wood, fill, farming.Items));
            Assert.Equal(ResourceHitResult.Removed, resources.Execute(rock, FarmingItemIds.Pickaxe).Outcome);
            Assert.Equal(17, farming.Inventory.Count(FarmingItemIds.Wood));
            Assert.Equal(1, farming.Inventory.Count(FarmingItemIds.Stone));
            Assert.False(resources.Grid.IsSolid(3, 25));
            Assert.True(resources.Grid.IsSolid(9, 19));
            Assert.Equal(ResourceHitResult.Damaged, resources.Execute(resourceState.Get("farm.tree.west_a"),
                FarmingItemIds.Axe).Outcome);

            DemoSaveData? checkpoint = null;
            DemoSaveData? final = null;
            for (int day = 0; day < 114; day++)
            {
                try
                {
                    RunDailyActions(day);
                    bool sleep = day % 2 == 0;
                    int hours = sleep ? 16 : 20;
                    clock.Advance(TimeSpan.FromTicks(hours * TimeSpan.TicksPerHour * 7 / 600));
                    Assert.Equal((sleep ? 22 : 26, 0), GameCalendar.DisplayTime(clock.WorldTicks));
                    string activeArea = day % 2 == 0 ? Farm : Garden;
                    roster.Advance(clock.WorldTicks, activeArea);
                    DemoNpc.State[] beforeDuplicate = roster.CaptureStates(activeArea);
                    Assert.Equal(2, beforeDuplicate.Select(npc => npc.Entity.Id).Distinct().Count());
                    roster.Advance(clock.WorldTicks, activeArea);
                    Assert.Equal(beforeDuplicate, roster.CaptureStates(activeArea));
                    if (day == 27)
                    {
                        byte[] previous = File.ReadAllBytes(slot.FilePath);
                        FarmingSession live = farming;
                        NpcRoster liveRoster = roster;
                        ValleyWeather previousWeather = weather;
                        Assert.False(Advance(sleep, failingSlot, out _));
                        Assert.Same(live, farming);
                        Assert.Same(liveRoster, roster);
                        Assert.Same(previousWeather, weather);
                        Assert.Equal(day, farming.LastProcessedDay);
                        Assert.Equal(previous, File.ReadAllBytes(slot.FilePath));
                    }

                    WeatherKind forecast = weather.Tomorrow;
                    Assert.True(Advance(sleep, slot, out final));
                    Assert.Equal(day + 1, farming.LastProcessedDay);
                    Assert.Equal((6, 0), GameCalendar.DisplayTime(clock.WorldTicks));
                    Assert.Equal(forecast, weather.Today);
                    if (weather.Today == WeatherKind.Snow) snowDays++;
                    Assert.Equal(sleep ? 100 : 50, final!.SavedPlayerHealth);
                    Assert.Null(final.Combat!.Arena);
                    Assert.Equal(weather.IsRainy, farming.State.GetTile(Farm, 10, 20).IsWatered);
                    Assert.Equal(weather.IsRainy, farming.State.GetTile(Garden, 12, 20).IsWatered);
                    if (day + 1 is 28 or 56 or 84 or 112)
                    {
                        checkpoints++;
                        DemoSaveData restored = Read(slot);
                        Assert.True(JsonNode.DeepEquals(JsonSerializer.SerializeToNode(final), JsonSerializer.SerializeToNode(restored)));
                        Assert.Equal(new GameDate(day == 111 ? 2 : 1, (day + 1) / 28 % 4, 1),
                            GameDate.FromDayIndex(GameCalendar.DayIndex(restored.WorldTime.WorldTicks)));
                        Assert.Equal(WeatherKind.Sunny, weather.Today);
                        Assert.Equal(1, restored.Npcs.Count(npc => npc.Entity.Id == "courtyard.greeter"));
                        Assert.Equal(treeProp, Assert.Single(restored.Areas!.Single(area => area.AreaId == Farm).PlacedObjects));
                        if (day == 111) checkpoint = restored;
                    }
                }
                catch (Exception failure)
                {
                    throw new InvalidOperationException($"Seed {Seed:X8}, dia {day}, checkpoints {checkpoints}.", failure);
                }
            }

            Assert.Equal(114, saves);
            Assert.Equal(1, failures);
            Assert.Equal(4, checkpoints);
            Assert.True(snowDays > 0);
            Assert.Equal(new GameDate(2, 0, 3), GameDate.FromDayIndex(GameCalendar.DayIndex(clock.WorldTicks)));
            Assert.Equal(2, farming.Inventory.Count(FarmingItemIds.CropBProduce));
            Assert.Equal(1, farming.Inventory.Count(FarmingItemIds.CropAProduce));
            Assert.Equal(17, farming.Inventory.Count(FarmingItemIds.Wood));
            Assert.Equal(1, farming.Inventory.Count(FarmingItemIds.Stone));
            Assert.Equal(1, farming.Inventory.Count(FarmingItemIds.Slime));
            weather.Validate(114);

            DemoSaveData resume = checkpoint!;
            (clock, placed) = resume.CreateRestoredState(clock);
            farming = FarmingSession.RestoreForWorldDay(resume.Farming, farming.Items, farming.Crops,
                farming.Farmland, farming.Messages, 112);
            resourceState = ResourceSession.Restore(world.Catalog, resume.Resources);
            weather = resume.Weather!;
            roster = NewRoster();
            roster.RestoreStates(resume.Npcs, resume.AreaId, clock.WorldTicks);
            for (int day = 112; day < 114; day++)
            {
                RunDailyActions(day);
                bool sleep = day % 2 == 0;
                clock.Advance(TimeSpan.FromTicks((sleep ? 16 : 20) * TimeSpan.TicksPerHour * 7 / 600));
                roster.Advance(clock.WorldTicks, sleep ? Farm : Garden);
                Assert.True(Advance(sleep, replaySlot, out _));
            }
            Assert.Equal(116, saves);
            Assert.True(JsonNode.DeepEquals(JsonSerializer.SerializeToNode(final), JsonSerializer.SerializeToNode(Read(replaySlot))));
            Assert.Equal(ResourceStage.Removed, resourceState.Get("farm.tree.west_b").Stage);
            Assert.Equal(9, resourceState.Get("farm.tree.west_a").RemainingHits);

            void RunDailyActions(int day)
            {
                if (day == 1)
                {
                    Assert.Equal(1, farming.State.GetTile(Farm, 9, 20).Crop!.Phase);
                    Assert.Equal(0, farming.State.GetTile(Garden, 12, 20).Crop!.Phase);
                }
                if (day == 2)
                {
                    Assert.Equal(WeatherKind.Rain, weather.Today);
                    Assert.Equal(0, farming.State.GetTile(Garden, 12, 20).Crop!.Phase);
                    Assert.True(farming.UseTool(Farm, 11, 20, FarmingItemIds.Hoe, rainWater: weather.IsRainy).Succeeded);
                    Assert.True(farming.State.GetTile(Farm, 11, 20).IsWatered);
                    VisitArena();
                }
                if (day is 4 or 6)
                    Assert.True(farming.Harvest(Farm, 9, 20).Succeeded);
                if (day == 6) Assert.True(farming.Harvest(Garden, 12, 20).Succeeded);
                if (day is >= 1 and <= 5 && !weather.IsRainy)
                {
                    Assert.True(farming.UseTool(Farm, 9, 20, FarmingItemIds.WateringCan).Succeeded);
                    if (day >= 3) Assert.True(farming.UseTool(Garden, 12, 20, FarmingItemIds.WateringCan).Succeeded);
                }
                if (day == 112) Assert.True(farming.Plant(Farm, 10, 20, FarmingItemIds.CropASeed).Succeeded);
            }

            void VisitArena()
            {
                Vector2 spawn = arena.Map.GetSpawn("start");
                ArenaVisit visit = ArenaVisit.Restore(arena.Catalog, null, arena.EnemyCollision);
                var player = new PlayerCombatState();
                Assert.True(player.TryStartGuard(new Point(1, 0), eligible: true));
                Assert.True(player.ResolveContact(5, 0, new Vector2(10, 0), Vector2.Zero).GuardBlocked);
                player.Update(TimeSpan.FromSeconds(1));
                Assert.True(player.ResolveContact(5, 0, new Vector2(10, 0), Vector2.Zero).Accepted);
                Assert.True(player.IsRecoiling);
                ArenaPickup drop = CombatLifecycleTests.Defeat(arena, visit).Life.Pickup!.Value;

                DemoSaveData Capture() => DemoSaveData.Capture(arena.Map.Id, new EntityState("player", spawn.X, spawn.Y),
                    roster.CaptureStates(arena.Map.Id), world.Audio, placed, clock.CaptureState(), farming.State.CaptureState(),
                    resourceState.CaptureState(), DemoSaveData.CurrentCalendarVersion) with
                {
                    Weather = weather, Combat = CombatSaveData.Capture(player.Health.CurrentHealth, visit),
                };
                Assert.True(arenaSlot.Save(Capture()).Succeeded);
                DemoSaveData pending = Read(arenaSlot);
                Assert.Equal(95, pending.SavedPlayerHealth);
                ArenaVisit pendingVisit = ArenaVisit.Restore(arena.Catalog, pending.Combat!.Arena, arena.EnemyCollision);
                Assert.Equal(1, pendingVisit.Collect(drop.Center, arena.Grid, farming.Inventory, farming.Items));
                Assert.Equal(0, pendingVisit.Collect(drop.Center, arena.Grid, farming.Inventory, farming.Items));
                visit = pendingVisit;
                Assert.True(arenaSlot.Save(Capture()).Succeeded);
                DemoSaveData collected = Read(arenaSlot);
                ArenaVisit restored = ArenaVisit.Restore(arena.Catalog, collected.Combat!.Arena, arena.EnemyCollision);
                Assert.Empty(restored.Capture().Pickups);
                Assert.Equal(1, Inventory.Restore(collected.Farming!.Inventory, farming.Items).Count(FarmingItemIds.Slime));
                Assert.Single(ArenaVisit.Restore(arena.Catalog, null, arena.EnemyCollision).Enemies,
                    gel => gel.Health.CurrentHealth == 24);
            }

            bool Advance(bool sleep, JsonSaveStore<DemoSaveData> store, out DemoSaveData? snapshot)
            {
                DemoSaveData? next = null;
                NpcRoster? candidateRoster = null;
                var context = world.Context(clock.CaptureState()) with
                {
                    Farming = farming, Resources = resourceState, WorldState = placed,
                    Maps = maps, ValidationClock = clock, PlayerHealth = 28, Weather = weather,
                };
                bool ok = DayTransitionRunner.TryRun(clock.WorldTicks, sleep, context,
                    (map, wakeTicks) =>
                    {
                        candidateRoster = NewRoster(wakeTicks);
                        return candidateRoster.CaptureStates(map.Id);
                    },
                    (_, _, _, _) => new object(), store.Save,
                    prepared =>
                    {
                        next = prepared.Candidate;
                        clock.RestoreState(next.WorldTime);
                        farming = prepared.Farming;
                        weather = next.Weather!;
                        roster = candidateRoster!;
                        saves++;
                    },
                    _ => { },
                    message => throw new InvalidDataException(message),
                    _ => failures++);
                snapshot = next;
                return ok;
            }

            DemoSaveData Read(JsonSaveStore<DemoSaveData> store)
            {
                SaveLoadResult<DemoSaveData> result = store.Load();
                Assert.True(result.Status == SaveLoadStatus.Loaded, result.Error);
                DemoSaveData state = result.Value!.MigrateCalendar();
                state.Validate(maps, new Vector2(16), world.GetProp, clock, world.Farmland, world.Catalog);
                return state;
            }
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private sealed record Location(string DirectoryPath) : IStorageLocation;
}
