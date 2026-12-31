using CCChaos.Engine.Persistence;
using CCChaos.Engine.Simulation;
using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;
using CCChaos.Game.Foraging;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>§10.5 — save/load estrito, migração de save anterior, evento persistido e transição diária canônica.</summary>
public sealed class ForagingPersistenceTests
{
    private static readonly ItemCatalog Items = ForagingTestData.Items;

    private static JsonSaveStore<DemoSaveData> Store(string directory) =>
        new(new DesktopStorageLocation(directory), "save.json", version: 1);

    private static string NewDirectory()
    {
        const string root = "/tmp/opencode";
        Directory.CreateDirectory(root);
        string directory = Path.Combine(root, "ccchaos-31-foraging-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return directory;
    }

    [Fact]
    public void ForagingSourcesRoundTripThroughStrictDemoSaveStore()
    {
        string directory = NewDirectory();
        try
        {
            ForagingSession session = ForagingTestData.Create(seed: 31, startingDay: 4);
            Inventory inventory = ForagingTestData.NewInventory();
            // Arbusto colhido na janela de primavera (dia 5 = índice 4).
            Assert.Equal(ForageActionResult.Collected, session.CollectAt(ForagingTestData.BrambleMapId, 8, 10,
                4, inventory, Items).Result);
            // Árvore plantada persistente.
            WildTreeView planted = ForagingTestData.PlantTree(session, inventory, "sunwillowSeed");
            ForagingAdvanceResult next = session.AdvanceDay(5, WeatherKind.Sunny);
            Assert.True(next.Spawned > 0);
            // Remove uma árvore autorada para garantir que o save não a ressuscita.
            for (int hit = 0; hit < 3; hit++)
                Assert.Equal(ForageActionResult.Damaged, session.ChopWildTree(ForagingTestData.GroveMapId,
                    8, 8, FarmingItemIds.Axe, inventory, Items).Result);
            Assert.Equal(ForageActionResult.Chopped, session.ChopWildTree(ForagingTestData.GroveMapId,
                8, 8, FarmingItemIds.Axe, inventory, Items).Result);
            // Mantém uma fonte de chão ativa e uma fonte de musgo persistente.
            Assert.NotEmpty(session.ActiveItems);
            Point mossTile = ForagingTestData.FreePlantingTile(session);
            ForagingSaveData state = session.CaptureState();
            state = state with
            {
                Trees = state.Trees.Append(ForagingTestData.TreeSave("wild.save.moss", "sunwillow",
                    mossTile.X, mossTile.Y, 4, remainingHits: 4, mossLevel: 2)).ToArray(),
            };
            ForagingSession expected = ForagingTestData.Restore(state);
            expected.ValidateState(Items);
            Assert.DoesNotContain(expected.TreesForMap(ForagingTestData.GroveMapId),
                tree => tree.EntityId == "tree.grove.sunwillow01");
            Assert.Contains(expected.TreesForMap(ForagingTestData.NurseryMapId),
                tree => tree.EntityId == planted.EntityId && tree.Planted);
            Assert.Equal(2, expected.TreesForMap(ForagingTestData.NurseryMapId)
                .Single(tree => tree.EntityId == "wild.save.moss").MossLevel);

            var world = new DayTransitionTestWorld();
            long ticks = CommerceTestData.DayTicks(5, 6);
            var time = new SimulationClockState(ticks, 0, DemoSaveData.SimulationRateNumerator,
                DemoSaveData.SimulationRateDenominator);
            DemoSaveData data = world.CaptureBaseline(time) with
            {
                Foraging = state,
                Weather = ValleyWeather.Create(31, 0),
            };
            JsonSaveStore<DemoSaveData> store = Store(directory);
            Assert.True(store.Save(data).Succeeded);
            SaveLoadResult<DemoSaveData> loaded = store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
            Assert.NotNull(loaded.Value!.Foraging);
            Assert.Equal(CommerceTestData.SaveSnapshot(data),
                CommerceTestData.SaveSnapshot(loaded.Value));
            Assert.Equal(CommerceTestData.SaveSnapshot(data.Foraging),
                CommerceTestData.SaveSnapshot(loaded.Value.Foraging));
            loaded.Value.Foraging!.ValidateStructure();

            ForagingSession restored = ForagingSession.Restore(ForagingTestData.Catalog,
                ForagingTestData.Maps, loaded.Value.Foraging, 31,
                GameCalendar.DayIndex(loaded.Value.WorldTime.WorldTicks), Items);
            Assert.Equal(CommerceTestData.SaveSnapshot(expected.CaptureState()),
                CommerceTestData.SaveSnapshot(restored.CaptureState()));
            // Clone e novo round-trip não duplicam fontes nem alteram o orçamento.
            ForagingSession cloned = restored.Clone();
            Assert.Equal(CommerceTestData.SaveSnapshot(restored.CaptureState()),
                CommerceTestData.SaveSnapshot(cloned.CaptureState()));
            ForagingAdvanceResult replay = restored.AdvanceDay(5, WeatherKind.Sunny);
            Assert.Equal(0, replay.Spawned);
            Assert.Equal(CommerceTestData.SaveSnapshot(expected.CaptureState()),
                CommerceTestData.SaveSnapshot(restored.CaptureState()));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void EventPersistsAcrossSaveLoadAndResumesEndingDeterministically()
    {
        (ulong seed, long startDay) = FindEventStart();
        ForagingSession session = ForagingTestData.Create(seed, 0);
        for (long day = 1; day <= startDay; day++) session.AdvanceDay(day, WeatherKind.Sunny);
        Assert.True(session.IsEventActive(startDay));
        ForagingSaveData midEvent = session.CaptureState();
        Assert.NotNull(midEvent.ActiveEvent);

        string directory = NewDirectory();
        try
        {
            var world = new DayTransitionTestWorld();
            long ticks = CommerceTestData.DayTicks((int)startDay, 6);
            var time = new SimulationClockState(ticks, 0, DemoSaveData.SimulationRateNumerator,
                DemoSaveData.SimulationRateDenominator);
            DemoSaveData data = world.CaptureBaseline(time) with
            {
                Foraging = midEvent,
                Weather = ValleyWeather.Create((uint)seed, 0),
            };
            JsonSaveStore<DemoSaveData> store = Store(directory);
            Assert.True(store.Save(data).Succeeded);
            SaveLoadResult<DemoSaveData> loaded = store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
            ForagingSession restored = ForagingSession.Restore(ForagingTestData.Catalog,
                ForagingTestData.Maps, loaded.Value!.Foraging, seed,
                GameCalendar.DayIndex(loaded.Value.WorldTime.WorldTicks), Items);
            Assert.True(restored.IsEventActive(startDay));
            Assert.Equal(midEvent.ActiveEvent!.EndDay, restored.ActiveEventView!.EndDay);
            Assert.Equal(CommerceTestData.SaveSnapshot(session.CaptureState()),
                CommerceTestData.SaveSnapshot(restored.CaptureState()));

            ForagingSaveData afterLoad = restored.CaptureState();
            ForagingSession originalContinuation = ForagingTestData.Restore(midEvent, seed);
            ForagingSession loadedContinuation = ForagingTestData.Restore(afterLoad, seed);
            for (long day = startDay + 1; day <= midEvent.ActiveEvent.EndDay + 1; day++)
            {
                ForagingAdvanceResult a = originalContinuation.AdvanceDay(day, WeatherKind.Sunny);
                ForagingAdvanceResult b = loadedContinuation.AdvanceDay(day, WeatherKind.Sunny);
                Assert.Equal(a, b);
            }
            Assert.Null(loadedContinuation.ActiveEvent);
            Assert.Equal(CommerceTestData.SaveSnapshot(originalContinuation.CaptureState()),
                CommerceTestData.SaveSnapshot(loadedContinuation.CaptureState()));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void LegacySaveWithoutForagingAndExplicitNullHandling()
    {
        string directory = NewDirectory();
        try
        {
            var world = new DayTransitionTestWorld();
            long ticks = CommerceTestData.DayTicks(2, 6);
            var time = new SimulationClockState(ticks, 0, DemoSaveData.SimulationRateNumerator,
                DemoSaveData.SimulationRateDenominator);
            DemoSaveData legacy = world.CaptureBaseline(time) with
            {
                ContentRevision = "phase29-2",
                Weather = ValleyWeather.Create(31, 1),
            };
            Assert.Null(legacy.Foraging);
            JsonSaveStore<DemoSaveData> store = Store(directory);
            Assert.True(store.Save(legacy).Succeeded);
            string json = File.ReadAllText(store.FilePath);
            Assert.DoesNotContain("\"foraging\"", json);
            SaveLoadResult<DemoSaveData> loaded = store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
            Assert.Null(loaded.Value!.Foraging);
            // Demais sistemas do save anterior permanecem intactos.
            Assert.Equal("phase29-2", loaded.Value.ContentRevision);
            Assert.Equal(CommerceTestData.SaveSnapshot(legacy.Farming),
                CommerceTestData.SaveSnapshot(loaded.Value.Farming));
            Assert.Equal(CommerceTestData.SaveSnapshot(legacy.WorldTime),
                CommerceTestData.SaveSnapshot(loaded.Value.WorldTime));
            ForagingSession migrated = ForagingSession.Restore(ForagingTestData.Catalog,
                ForagingTestData.Maps, loaded.Value.Foraging, loaded.Value.Weather!.Seed,
                GameCalendar.DayIndex(loaded.Value.WorldTime.WorldTicks), Items);
            Assert.Equal(2, migrated.LastProcessedDay);
            Assert.Equal(12, migrated.TreesForMap(ForagingTestData.GroveMapId).Count);
            Assert.Equal(4, migrated.TreesForMap(ForagingTestData.NurseryMapId).Count);
            Assert.Equal(6, migrated.TreesForMap(ForagingTestData.ShadedMapId).Count);
            Assert.Equal(6, migrated.BushesForMap(ForagingTestData.BrambleMapId, 2).Count);
            Assert.Empty(migrated.ActiveItems);
            migrated.ValidateState(Items);
            Assert.True(store.Save(loaded.Value with { Foraging = migrated.CaptureState() }).Succeeded);
            SaveLoadResult<DemoSaveData> upgraded = store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, upgraded.Status);
            Assert.NotNull(upgraded.Value!.Foraging);
            upgraded.Value.Foraging!.ValidateStructure();

            // Nulidade explícita no JSON é rejeitada (suposição de campo ausente).
            File.WriteAllText(store.FilePath,
                json.Insert(json.IndexOf("\"data\":{", StringComparison.Ordinal) + 8,
                    "\"foraging\":null,"));
            Assert.Equal(SaveLoadStatus.Invalid, store.Load().Status);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void DayTransitionRunnerAdvancesForagingOnlyInPreparedCandidateAndPersistsIt()
    {
        string directory = NewDirectory();
        try
        {
            var world = new DayTransitionTestWorld();
            ForagingSession session = ForagingTestData.Create(seed: 31, startingDay: 2);
            long ticks = 2 * GameCalendar.DayLengthTicks + 8 * TimeSpan.TicksPerHour;
            var time = new SimulationClockState(ticks, 0, DemoSaveData.SimulationRateNumerator,
                DemoSaveData.SimulationRateDenominator);
            DayTransitionContext context = world.Context(time) with
            {
                Foraging = session,
                ForagingCatalog = ForagingTestData.Catalog,
            };
            JsonSaveStore<DemoSaveData> store = Store(directory);
            DayTransitionPrepared<WakeScene>? prepared = null;
            int published = 0;
            bool failed = DayTransitionRunner.TryRun(ticks, voluntarySleep: true, context,
                (_, _) => [], (_, _, _, _, _) => new WakeScene(),
                _ => new SaveWriteResult(false, "falha simulada"),
                value => { published++; prepared = value; }, _ => { }, _ => { }, _ => { });
            Assert.False(failed);
            Assert.Equal(0, published);
            Assert.Null(prepared);
            Assert.Equal(2, session.LastProcessedDay);
            Assert.Empty(session.ActiveItems);

            bool success = DayTransitionRunner.TryRun(ticks, voluntarySleep: true, context,
                (_, _) => [], (_, _, _, _, _) => new WakeScene(), store.Save,
                value => { published++; prepared = value; }, _ => { }, _ => { }, _ => { });
            Assert.True(success);
            Assert.Equal(1, published);
            Assert.NotNull(prepared);
            Assert.NotNull(prepared!.Foraging);
            Assert.Equal(3, prepared.Plan.FarmingDay);
            Assert.Equal(3, prepared.Foraging!.LastProcessedDay);
            Assert.NotEmpty(prepared.Foraging.ActiveItems);
            Assert.NotNull(prepared.Candidate.Foraging);
            Assert.Equal(CommerceTestData.SaveSnapshot(prepared.Foraging.CaptureState()),
                CommerceTestData.SaveSnapshot(prepared.Candidate.Foraging));
            Assert.Equal(2, session.LastProcessedDay);

            SaveLoadResult<DemoSaveData> loaded = store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
            Assert.NotNull(loaded.Value!.Foraging);
            Assert.Equal(3, loaded.Value.Foraging!.LastProcessedDay);
            ForagingSession restored = ForagingSession.Restore(ForagingTestData.Catalog,
                ForagingTestData.Maps, loaded.Value.Foraging, 31,
                GameCalendar.DayIndex(loaded.Value.WorldTime.WorldTicks), Items);
            Assert.Equal(CommerceTestData.SaveSnapshot(prepared.Foraging.CaptureState()),
                CommerceTestData.SaveSnapshot(restored.CaptureState()));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static (ulong Seed, long StartDay) FindEventStart()
    {
        for (ulong seed = 1; seed <= 200; seed++)
        {
            ForagingSession session = ForagingTestData.Create(seed, 0);
            for (long day = 1; day <= 27; day++)
                if (session.AdvanceDay(day, WeatherKind.Sunny).EventStarted) return (seed, day);
        }
        throw new InvalidOperationException("Nenhum seed iniciou evento na primavera.");
    }

    private sealed class WakeScene;
}
