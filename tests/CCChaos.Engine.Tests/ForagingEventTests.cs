using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;
using CCChaos.Game.Foraging;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>§10.3/§10.5 — evento ecológico original determinístico, duração, reversão e persistência.</summary>
public sealed class ForagingEventTests
{
    [Fact]
    public void EcologicalEventStartsDeterministicallyLastsConfiguredBudgetAndEndsCleanly()
    {
        (ulong seed, long startDay) = FindEventStart();
        Assert.InRange(GameDate.FromDayIndex(startDay).Day, 8, 20);
        ForagingSession session = ForagingTestData.Create(seed, 0);
        ForagingSession twin = ForagingTestData.Create(seed, 0);
        for (long day = 1; day <= startDay; day++)
        {
            ForagingAdvanceResult result = session.AdvanceDay(day, WeatherKind.Sunny);
            twin.AdvanceDay(day, WeatherKind.Sunny);
            if (day < startDay) Assert.False(result.EventStarted);
            else Assert.True(result.EventStarted);
        }
        Assert.Equal(Json(session.CaptureState()), Json(twin.CaptureState()));
        ForagingEventSaveData active = session.ActiveEvent!;
        Assert.Equal("amberBloom", active.EventId);
        Assert.Equal(startDay, active.StartDay);
        Assert.Equal(startDay + 2, active.EndDay);
        ForagingEventView view = session.ActiveEventView!;
        Assert.Equal("Florescimento Âmbar", view.DisplayName);
        Assert.False(string.IsNullOrWhiteSpace(view.Description));
        Assert.True(session.IsEventActive(startDay));
        Assert.True(session.IsEventActive(startDay + 2));
        Assert.False(session.IsEventActive(startDay + 3));
        Assert.False(session.IsEventActive(startDay - 1));

        ForagingAdvanceResult ending = session.AdvanceDay(startDay + 3, WeatherKind.Sunny);
        Assert.True(ending.EventEnded);
        Assert.Null(session.ActiveEvent);
        Assert.Null(session.ActiveEventView);
        Assert.False(session.IsEventActive(startDay + 3));
        for (long day = startDay + 4; day <= 27; day++)
            Assert.False(session.AdvanceDay(day, WeatherKind.Sunny).EventStarted);
        session.ValidateState(ForagingTestData.Items);
    }

    [Fact]
    public void EventNeverStartsInWinter()
    {
        for (ulong seed = 1; seed <= 5; seed++)
        {
            ForagingSession session = ForagingTestData.Create(seed, 84);
            for (long day = 85; day <= 111; day++)
            {
                ForagingAdvanceResult result = session.AdvanceDay(day, WeatherKind.Snow);
                Assert.False(result.EventStarted, $"seed {seed} iniciou evento no inverno (dia {day}).");
                Assert.Null(session.ActiveEvent);
            }
        }
    }

    [Fact]
    public void EventSpawnsRareEventItemsAndEndRemovesOnlyEventSourcesWithoutDestroyingTrees()
    {
        (ulong seed, long activeDay, ForagingSession original) = FindEventWithSpawnedEventItem();
        ForagingEventSaveData active = original.ActiveEvent!;
        var activeItems = original.ActiveForMap(ForagingTestData.AmberMapId);
        ActiveForageView eventItem = activeItems.First(item => item.EventOnly);
        Assert.Contains(eventItem.ItemId, new[] { "galeBloom", "amberMorel" });
        MapAssets.ForageZoneDefinition eventZone = ForagingTestData.Zone("event", ForagingTestData.AmberMapId);
        Assert.True(eventZone.TileBounds.Contains(eventItem.TileX, eventItem.TileY));
        Assert.Equal(2, ForagingTestData.MapConfigFor(ForagingTestData.AmberMapId).PoolList
            .Single(pool => pool.Id == "event_bloom").BudgetCost);

        ForagingSaveData midState = original.CaptureState();
        ForagingSession restored = ForagingSession.Restore(ForagingTestData.Catalog, ForagingTestData.Maps,
            midState, seed, activeDay, ForagingTestData.Items);
        Assert.Equal(Json(midState), Json(restored.CaptureState()));
        Assert.True(restored.IsEventActive(activeDay));
        Assert.Equal(active.StartDay, restored.ActiveEventView!.StartDay);
        Assert.Equal(active.EndDay, restored.ActiveEventView.EndDay);

        ForagingSession collector = ForagingSession.Restore(ForagingTestData.Catalog, ForagingTestData.Maps,
            midState, seed, activeDay, ForagingTestData.Items);
        Inventory collectorInventory = ForagingTestData.NewInventory();
        ForageActionOutcome collectOutcome = collector.CollectAt(ForagingTestData.AmberMapId,
            eventItem.TileX, eventItem.TileY, activeDay, collectorInventory, ForagingTestData.Items);
        Assert.Equal(ForageActionResult.Collected, collectOutcome.Result);
        Assert.Contains("Florescimento Âmbar", collectOutcome.Message);

        ForagingSession a = ForagingSession.Restore(ForagingTestData.Catalog, ForagingTestData.Maps,
            midState, seed, activeDay, ForagingTestData.Items);
        ForagingSession b = restored;
        string[] treeIdsBefore = a.TreesForMap(ForagingTestData.GroveMapId).Select(tree => tree.EntityId).ToArray();
        for (long day = activeDay + 1; day <= active.EndDay + 1; day++)
        {
            ForagingAdvanceResult resultA = a.AdvanceDay(day, WeatherKind.Sunny);
            ForagingAdvanceResult resultB = b.AdvanceDay(day, WeatherKind.Sunny);
            Assert.Equal(resultA, resultB);
            if (day == active.EndDay + 1)
            {
                Assert.True(resultA.EventEnded);
                Assert.True(resultA.RemovedByEvent > 0);
            }
        }
        Assert.Equal(Json(a.CaptureState()), Json(b.CaptureState()));
        Assert.Null(a.ActiveEvent);
        Assert.DoesNotContain(a.ActiveItems, item => item.EventOnly);
        string[] treeIdsAfter = a.TreesForMap(ForagingTestData.GroveMapId).Select(tree => tree.EntityId).ToArray();
        Assert.Equal(treeIdsBefore, treeIdsAfter);
        Assert.Equal(12, treeIdsAfter.Length);
        a.ValidateState(ForagingTestData.Items);
    }

    [Fact]
    public void EventMossBonusIsAppliedDeterministicallyAndReversible()
    {
        Point tile = ForagingTestData.FreePlantingTile(ForagingTestData.Create());
        ForagingTreeSaveData[] trees =
        [
            ForagingTestData.TreeSave("wild.test.event-moss", "ironoak", tile.X, tile.Y, 4, remainingHits: 5),
        ];
        // Inverno: o evento natural não inicia (estações 0..2), então a única fonte do bônus é o evento persistido.
        ulong foundSeed = 0;
        for (ulong seed = 1; seed <= 50; seed++)
        {
            ForagingSession withEvent = ForagingTestData.Restore(ForagingTestData.SaveWith(84, trees: trees,
                activeEvent: new ForagingEventSaveData("amberBloom", 84, 86)), seed);
            ForagingSession withoutEvent = ForagingTestData.Restore(ForagingTestData.SaveWith(84, trees: trees), seed);
            withEvent.AdvanceDay(86, WeatherKind.Rain);
            withoutEvent.AdvanceDay(86, WeatherKind.Rain);
            int withMoss = FindMoss(withEvent, "wild.test.event-moss");
            int withoutMoss = FindMoss(withoutEvent, "wild.test.event-moss");
            Assert.InRange(withMoss, 0, 3);
            Assert.InRange(withoutMoss, 0, 3);
            if (withMoss > 0 && withoutMoss == 0)
            {
                foundSeed = seed;
                break;
            }
        }
        Assert.NotEqual(0UL, foundSeed);

        ForagingSession deterministicA = ForagingTestData.Restore(ForagingTestData.SaveWith(84, trees: trees,
            activeEvent: new ForagingEventSaveData("amberBloom", 84, 86)), foundSeed);
        ForagingSession deterministicB = ForagingTestData.Restore(ForagingTestData.SaveWith(84, trees: trees,
            activeEvent: new ForagingEventSaveData("amberBloom", 84, 86)), foundSeed);
        deterministicA.AdvanceDay(86, WeatherKind.Rain);
        deterministicB.AdvanceDay(86, WeatherKind.Rain);
        Assert.Equal(Json(deterministicA.CaptureState()), Json(deterministicB.CaptureState()));
        ForagingAdvanceResult ended = deterministicA.AdvanceDay(87, WeatherKind.Sunny);
        Assert.True(ended.EventEnded);
        Assert.Null(deterministicA.ActiveEvent);
    }

    private static int FindMoss(ForagingSession session, string entityId) =>
        session.TreesForMap(ForagingTestData.NurseryMapId).Single(tree => tree.EntityId == entityId).MossLevel;

    private static (ulong Seed, long Day) FindEventStart()
    {
        for (ulong seed = 1; seed <= 200; seed++)
        {
            ForagingSession session = ForagingTestData.Create(seed, 0);
            for (long day = 1; day <= 27; day++)
                if (session.AdvanceDay(day, WeatherKind.Sunny).EventStarted)
                    return (seed, day);
        }
        throw new InvalidOperationException("Nenhum seed produziu evento na primavera.");
    }

    private static (ulong Seed, long ActiveDay, ForagingSession Session) FindEventWithSpawnedEventItem()
    {
        for (ulong seed = 1; seed <= 200; seed++)
        {
            ForagingSession session = ForagingTestData.Create(seed, 0);
            for (long day = 1; day <= 27; day++)
            {
                session.AdvanceDay(day, WeatherKind.Sunny);
                if (!session.IsEventActive(day)) continue;
                if (session.ActiveForMap(ForagingTestData.AmberMapId).Any(item => item.EventOnly))
                    return (seed, day, session);
            }
        }
        throw new InvalidOperationException("Nenhum seed produziu item exclusivo de evento.");
    }

    private static string Json(ForagingSaveData data) => System.Text.Json.JsonSerializer.Serialize(data);
}
