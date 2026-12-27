using System.Text.Json.Nodes;
using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;
using CCChaos.Game.Foraging;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>§10.2 — spawn noturno determinístico, orçamento, limites, acessibilidade e ciclo de vida.</summary>
public sealed class ForagingSpawnTests
{
    [Fact]
    public void AdvanceDayIsDeterministicAndIndependentOfVisitOrder()
    {
        ForagingSession single = ForagingTestData.Create();
        ForagingSession incremental = ForagingTestData.Create();
        ForagingSession otherSeed = ForagingTestData.Create(seed: 99);

        ForagingAdvanceResult bulk = single.AdvanceDay(6, WeatherKind.Sunny);
        int spawned = 0;
        for (long day = 1; day <= 6; day++)
            spawned += incremental.AdvanceDay(day, WeatherKind.Sunny).Spawned;
        otherSeed.AdvanceDay(6, WeatherKind.Sunny);

        Assert.Equal(bulk.Spawned, spawned);
        Assert.Equal(6, single.LastProcessedDay);
        Assert.Equal(6, incremental.LastProcessedDay);
        Assert.Equal(Json(single.CaptureState()), Json(incremental.CaptureState()));
        Assert.NotEqual(Json(single.CaptureState()), Json(otherSeed.CaptureState()));
        Assert.Equal(0, single.AdvanceDay(6, WeatherKind.Rain).Spawned);
        Assert.Equal(Json(incremental.CaptureState()), Json(single.CaptureState()));
        Assert.Throws<ArgumentOutOfRangeException>(() => single.AdvanceDay(5, WeatherKind.Sunny));
    }

    [Fact]
    public void SpawnRespectsDailyBudgetWeeklyBudgetLimitsSpacingAndSpawnProtection()
    {
        ForagingSession session = ForagingTestData.Create();
        var map = ForagingTestData.MapConfig;
        var points = ForagingTestData.EcologyMap.Spawns.Values
            .Select(spawn => new Point((int)MathF.Floor(spawn.X / 16f), (int)MathF.Floor(spawn.Y / 16f)))
            .ToArray();
        long weekIndex = -1;
        for (long day = 1; day <= 28; day++)
        {
            WeatherKind weather = day % 5 == 0 ? WeatherKind.Rain : WeatherKind.Sunny;
            ForagingAdvanceResult result = session.AdvanceDay(day, weather);
            Assert.InRange(result.Spawned, 0, map.DailyBudget);
            var state = session.CaptureState();
            Assert.Single(state.Budgets);
            ForagingBudgetSaveData budget = state.Budgets[0];
            if (budget.WeekIndex != weekIndex)
            {
                weekIndex = budget.WeekIndex;
            }
            Assert.Equal(day / 7, budget.WeekIndex);
            Assert.InRange(budget.Spent, 0, map.WeeklyBudget);
            var active = session.ActiveForMap(ForagingTestData.MapId);
            Assert.True(active.Count <= map.MaxActive);
            Assert.Equal(active.Count, active.Select(item => item.Id).Distinct().Count());
            Assert.Equal(active.Count, active.Select(item => (item.TileX, item.TileY)).Distinct().Count());
            foreach (ActiveForageView item in active)
            {
                Assert.True(item.TileX >= 0 && item.TileY >= 0 && item.TileX < 60 && item.TileY < 42);
                Assert.False(ForagingTestData.EcologyMap.Map.IsSolid(item.TileX, item.TileY));
                Assert.False(session.IsTileReserved(ForagingTestData.MapId, item.TileX, item.TileY));
                Assert.DoesNotContain(points, spawn => Math.Max(Math.Abs(spawn.X - item.TileX),
                    Math.Abs(spawn.Y - item.TileY)) <= map.SpawnMinimumDistanceFromPlayer);
                foreach (ActiveForageView peer in active)
                {
                    if (item.Id == peer.Id) continue;
                    bool tooClose = Math.Abs(item.TileX - peer.TileX) < map.MinimumSpacing
                        && Math.Abs(item.TileY - peer.TileY) < map.MinimumSpacing;
                    Assert.False(tooClose, $"{item.Id} e {peer.Id} violam espaçamento mínimo.");
                }
            }
            session.ValidateState(ForagingTestData.Items);
        }
    }

    [Fact]
    public void MutatedBudgetsCapWeeklySpawnsAndResetNextWeek()
    {
        ForagingCatalog catalog = ForagingTestData.MutateCatalog(root =>
        {
            JsonNode map = root["maps"]![0]!;
            map["dailyBudget"] = 6;
            map["weeklyBudget"] = 8;
            map["maxActive"] = 24;
            map["expiresAfterDays"] = 28;
        });
        var session = ForagingSession.CreateStarting(catalog, ForagingTestData.Maps, 31, 0);
        int firstWeek = 0;
        for (long day = 1; day <= 6; day++)
            firstWeek += session.AdvanceDay(day, WeatherKind.Sunny).Spawned;
        Assert.InRange(firstWeek, 1, 8);
        Assert.InRange(session.CaptureState().Budgets[0].Spent, 1, 8);
        Assert.Equal(0, session.CaptureState().Budgets[0].WeekIndex);

        ForagingAdvanceResult nextWeek = session.AdvanceDay(7, WeatherKind.Sunny);
        Assert.InRange(nextWeek.Spawned, 1, 6);
        Assert.Equal(1, session.CaptureState().Budgets[0].WeekIndex);
        Assert.InRange(session.CaptureState().Budgets[0].Spent, 1, 8);
    }

    [Fact]
    public void CollectingDoesNotRefundOrCorruptBudget()
    {
        ForagingSession session = ForagingTestData.Create();
        session.AdvanceDay(1, WeatherKind.Sunny);
        ForagingBudgetSaveData before = session.CaptureState().Budgets[0];
        ActiveForageView item = session.ActiveForMap(ForagingTestData.MapId)[0];
        Inventory inventory = ForagingTestData.NewInventory();
        ForageActionOutcome outcome = session.CollectAt(ForagingTestData.MapId, item.TileX, item.TileY,
            1, inventory, ForagingTestData.Items);
        Assert.Equal(ForageActionResult.Collected, outcome.Result);
        Assert.Equal(before, session.CaptureState().Budgets[0]);
        Assert.DoesNotContain(session.ActiveForMap(ForagingTestData.MapId), active => active.Id == item.Id);
        Assert.Equal(ForageActionResult.Unavailable, session.CollectAt(ForagingTestData.MapId,
            item.TileX, item.TileY, 1, inventory, ForagingTestData.Items).Result);
    }

    [Fact]
    public void ExpiredItemsAreRemovedAtConfiguredLifecycle()
    {
        ForagingSession session = ForagingTestData.Create();
        ForagingAdvanceResult day1 = session.AdvanceDay(1, WeatherKind.Sunny);
        Assert.Equal(ForagingTestData.MapConfig.DailyBudget, day1.Spawned);
        string[] firstIds = session.ActiveForMap(ForagingTestData.MapId)
            .Where(item => item.SpawnedDay == 1).Select(item => item.Id).ToArray();
        Assert.Equal(day1.Spawned, firstIds.Length);

        session.AdvanceDay(4, WeatherKind.Sunny);
        Assert.All(firstIds, id => Assert.Contains(session.ActiveForMap(ForagingTestData.MapId), item => item.Id == id));
        ForagingAdvanceResult day5 = session.AdvanceDay(5, WeatherKind.Sunny);
        Assert.True(day5.Expired >= firstIds.Length);
        Assert.All(firstIds, id => Assert.DoesNotContain(session.ActiveForMap(ForagingTestData.MapId), item => item.Id == id));
        session.ValidateState(ForagingTestData.Items);
    }

    [Fact]
    public void OccupiedCallbackBlocksSpawnAndCallbackIsNotPersistedAsBlocked()
    {
        ForagingSession session = ForagingTestData.Create();
        ForagingAdvanceResult blocked = session.AdvanceDay(1, WeatherKind.Sunny,
            occupied: (_, _, _) => true);
        Assert.Equal(0, blocked.Spawned);
        Assert.Empty(session.ActiveForMap(ForagingTestData.MapId));
        Assert.Equal(0, session.CaptureState().Budgets[0].Spent);

        ForagingAdvanceResult next = session.AdvanceDay(2, WeatherKind.Sunny);
        Assert.Equal(ForagingTestData.MapConfig.DailyBudget, next.Spawned);
    }

    [Fact]
    public void SeasonalChangeRemovesOnlyItemsWithoutSeasonalRelief()
    {
        const string allowedId = "forage.ecologyGrove.test.allowed";
        const string removedId = "forage.ecologyGrove.test.removed";
        var active = new ForagingActiveSaveData[]
        {
            new(removedId, ForagingTestData.MapId, 5, 5, "amberMorel", 1, "ground", 27, 200, 0, false),
            new(allowedId, ForagingTestData.MapId, 6, 5, "meadowViolet", 1, "ground", 27, 200, 0, false),
        };
        ForagingSession session = ForagingTestData.Restore(ForagingTestData.SaveWith(27, active: active));
        ForagingAdvanceResult summer = session.AdvanceDay(28, WeatherKind.Sunny);
        Assert.True(summer.RemovedBySeason >= 1);
        Assert.DoesNotContain(session.ActiveItems, item => item.Id == removedId);
        Assert.Contains(session.ActiveItems, item => item.Id == allowedId);

        session.AdvanceDay(84, WeatherKind.Sunny);
        Assert.DoesNotContain(session.ActiveItems, item => item.Id == allowedId);
    }

    [Fact]
    public void GroundCollectionMergesStacksAndFullInventoryPreservesSource()
    {
        const string id = "forage.ecologyGrove.test.ground";
        var active = new[] { new ForagingActiveSaveData(id, ForagingTestData.MapId, 5, 5, "dawnClover", 2, "ground", 1, 10, 0, false) };
        ForagingSession session = ForagingTestData.Restore(ForagingTestData.SaveWith(1, active: active));

        Inventory full = ForagingTestData.NewInventory();
        ForagingTestData.FillInventory(full);
        long revision = full.Revision;
        ForageActionOutcome blocked = session.CollectAt(ForagingTestData.MapId, 5, 5, 1, full, ForagingTestData.Items);
        Assert.Equal(ForageActionResult.InventoryFull, blocked.Result);
        Assert.Equal(revision, full.Revision);
        Assert.Contains(session.ActiveItems, item => item.Id == id);

        Inventory inventory = ForagingTestData.NewInventory();
        Assert.Equal(10, inventory.Add("dawnClover", 10, ForagingTestData.Items));
        ForageActionOutcome collected = session.CollectAt(ForagingTestData.MapId, 5, 5, 1, inventory, ForagingTestData.Items);
        Assert.Equal(ForageActionResult.Collected, collected.Result);
        Assert.Equal("dawnClover", collected.ItemId);
        Assert.Equal(2, collected.Quantity);
        Assert.Equal(12, inventory.Count("dawnClover"));
        Assert.DoesNotContain(session.ActiveItems, item => item.Id == id);
        Assert.Equal(0, full.Count("dawnClover")); // slot cheio não recebeu nada
        Assert.All(full.Slots, slot => Assert.False(slot.IsEmpty));
    }

    [Fact]
    public void BushHarvestHonorsWindowQuantityCooldownAndFullInventory()
    {
        const int spring = 4; // Ano 1, primavera, dia 5.
        ForagingSession before = ForagingTestData.Create(startingDay: 3);
        Inventory inventory = ForagingTestData.NewInventory();
        ForageActionOutcome early = before.CollectAt(ForagingTestData.MapId, 25, 20, 3, inventory, ForagingTestData.Items);
        Assert.Equal(ForageActionResult.Unavailable, early.Result);
        Assert.Equal(0, inventory.Count("springberry"));

        ForagingSession springSession = ForagingTestData.Create(startingDay: spring);
        ForageBushView springBush = springSession.BushesForMap(ForagingTestData.MapId, spring)
            .Single(bush => bush.EntityId == "bush.ecology.spring");
        Assert.True(springBush.InSeason);
        Assert.Equal(2, springBush.AvailableQuantity);
        Assert.False(springBush.HarvestedToday);

        ForageActionOutcome first = springSession.CollectAt(ForagingTestData.MapId, 25, 20, spring,
            inventory, ForagingTestData.Items);
        Assert.Equal(ForageActionResult.Collected, first.Result);
        Assert.Equal("springberry", first.ItemId);
        Assert.Equal(2, first.Quantity);
        Assert.Equal(2, inventory.Count("springberry"));
        ForageBushView harvested = springSession.BushesForMap(ForagingTestData.MapId, spring)[0];
        Assert.True(harvested.HarvestedToday);
        Assert.Equal(0, harvested.AvailableQuantity);
        ForageActionOutcome again = springSession.CollectAt(ForagingTestData.MapId, 25, 20, spring,
            inventory, ForagingTestData.Items);
        Assert.Equal(ForageActionResult.HarvestedAlready, again.Result);
        Assert.Equal(2, inventory.Count("springberry"));

        ForageActionOutcome nextDay = springSession.CollectAt(ForagingTestData.MapId, 25, 20, spring + 1,
            inventory, ForagingTestData.Items);
        Assert.Equal(ForageActionResult.Collected, nextDay.Result);
        Assert.Equal(4, inventory.Count("springberry"));

        ForagingSession fullSession = ForagingTestData.Create(startingDay: spring);
        Inventory full = ForagingTestData.NewInventory();
        ForagingTestData.FillInventory(full);
        ForageActionOutcome blocked = fullSession.CollectAt(ForagingTestData.MapId, 25, 20, spring,
            full, ForagingTestData.Items);
        Assert.Equal(ForageActionResult.InventoryFull, blocked.Result);
        ForageBushView preserved = fullSession.BushesForMap(ForagingTestData.MapId, spring)[0];
        Assert.False(preserved.HarvestedToday);
        Assert.Equal(2, preserved.AvailableQuantity);

        // Outono e inverno usam as mesmas regras declaradas de janela/quantidade.
        ForagingSession autumn = ForagingTestData.Create(startingDay: 56);
        ForageActionOutcome autumnOutcome = autumn.CollectAt(ForagingTestData.MapId, 30, 22, 56,
            inventory, ForagingTestData.Items);
        Assert.Equal(ForageActionResult.Collected, autumnOutcome.Result);
        Assert.Equal("autumnberry", autumnOutcome.ItemId);
        Assert.Equal(2, autumnOutcome.Quantity);
        Assert.Equal(2, inventory.Count("autumnberry"));
        ForagingSession outOfWindow = ForagingTestData.Create(startingDay: 56);
        Assert.Equal(ForageActionResult.Unavailable, outOfWindow.CollectAt(ForagingTestData.MapId, 34, 24, 56,
            inventory, ForagingTestData.Items).Result);

        int winterDay = 84 + 9; // inverno, dia 10.
        ForagingSession winter = ForagingTestData.Create(startingDay: winterDay - 1);
        Assert.Equal(ForageActionResult.Unavailable, winter.CollectAt(ForagingTestData.MapId, 34, 24,
            winterDay - 1, inventory, ForagingTestData.Items).Result);
        ForageActionOutcome winterOutcome = winter.CollectAt(ForagingTestData.MapId, 34, 24, winterDay,
            inventory, ForagingTestData.Items);
        Assert.Equal(ForageActionResult.Collected, winterOutcome.Result);
        Assert.Equal("winterberry", winterOutcome.ItemId);
        Assert.Equal(1, winterOutcome.Quantity);

        // Fora da janela o arbusto continua persistente, apenas indisponível.
        ForagingSession lateSpring = ForagingTestData.Create(startingDay: 18);
        Assert.False(lateSpring.BushesForMap(ForagingTestData.MapId, 18)[0].InSeason);
    }

    private static string Json(ForagingSaveData data) => System.Text.Json.JsonSerializer.Serialize(data);
}
