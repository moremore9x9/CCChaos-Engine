using CCChaos.Engine.Persistence;
using CCChaos.Engine.Simulation;
using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;
using CCChaos.Game.Foraging;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>§10.5 — ciclos de 28/112 dias, limites, expiração, acúmulo e idempotência diária.</summary>
public sealed class ForagingCycleTests
{
    private static readonly ItemCatalog Items = ForagingTestData.Items;

    [Theory]
    [InlineData(31)]
    [InlineData(77)]
    public void FullYearIsDeterministicBoundedAndSurvivesSeasonalSaveLoad(ulong seed)
    {
        string directory = Path.Combine("/tmp/opencode", "ccchaos-31-cycle-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var store = new JsonSaveStore<DemoSaveData>(new DesktopStorageLocation(directory), "save.json", 1);
            ForagingSession continuous = ForagingTestData.Create(seed, 0);
            ForagingSession reloaded = ForagingTestData.Create(seed, 0);
            long[] checkpoints = [28, 56, 84, 112];
            int[] spawnedPerSeason = new int[4];
            int eventDays = 0;
            for (long day = 1; day <= 112; day++)
            {
                WeatherKind weather = ValleyWeather.Forecast((uint)seed, day);
                ForagingAdvanceResult expected = continuous.AdvanceDay(day, weather);
                ForagingAdvanceResult actual = reloaded.AdvanceDay(day, weather);
                Assert.Equal(expected, actual);
                spawnedPerSeason[GameDate.FromDayIndex(day).SeasonIndex] += actual.Spawned;
                if (reloaded.IsEventActive(day)) eventDays++;

                if (day <= 112)
                {
                    Assert.InRange(actual.Spawned, 0, 6);
                    Assert.True(actual.TotalSpawned <= 6);
                }
                ForagingSaveData snapshot = reloaded.CaptureState();
                Assert.Equal(ForagingTestData.MapId, Assert.Single(snapshot.Budgets).MapId);
                Assert.All(snapshot.Budgets, budget => Assert.InRange(budget.Spent, 0, 24));
                Assert.True(snapshot.Active.Length <= 24);
                Assert.Equal(snapshot.Active.Length, snapshot.Active.Select(item => item.Id).Distinct().Count());
                Assert.Equal(snapshot.Active.Length,
                    snapshot.Active.Select(item => (item.TileX, item.TileY)).Distinct().Count());
                foreach (ForagingActiveSaveData item in snapshot.Active)
                {
                    Assert.InRange(item.SpawnedDay, day - 3, day);
                    Assert.True(item.ExpiresDay >= day);
                }
                if (reloaded.ActiveEvent is { } activeEvent)
                {
                    Assert.InRange(GameDate.FromDayIndex(day).SeasonIndex, 0, 2);
                    Assert.Equal(3, activeEvent.EndDay - activeEvent.StartDay + 1);
                    Assert.True(day <= activeEvent.EndDay);
                }
                if (actual.EventEnded) Assert.Null(reloaded.ActiveEvent);
                if (actual.EventStarted) Assert.NotNull(reloaded.ActiveEvent);

                if (checkpoints.Contains(day))
                {
                    reloaded.ValidateState(Items);
                    Assert.Equal(CommerceTestData.SaveSnapshot(continuous.CaptureState()),
                        CommerceTestData.SaveSnapshot(reloaded.CaptureState()));
                    var world = new DayTransitionTestWorld();
                    long ticks = day * GameCalendar.DayLengthTicks + 6 * TimeSpan.TicksPerHour;
                    var time = new SimulationClockState(ticks, 0, DemoSaveData.SimulationRateNumerator,
                        DemoSaveData.SimulationRateDenominator);
                    DemoSaveData save = world.CaptureBaseline(time) with
                    {
                        Foraging = reloaded.CaptureState(),
                        Weather = ValleyWeather.Create((uint)seed, day),
                    };
                    Assert.True(store.Save(save).Succeeded);
                    SaveLoadResult<DemoSaveData> loaded = store.Load();
                    Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
                    Assert.NotNull(loaded.Value!.Foraging);
                    Assert.Equal(CommerceTestData.SaveSnapshot(save.Foraging),
                        CommerceTestData.SaveSnapshot(loaded.Value.Foraging));
                    reloaded = ForagingSession.Restore(ForagingTestData.Catalog, ForagingTestData.Maps,
                        loaded.Value.Foraging, seed, day, Items);
                    Assert.Equal(CommerceTestData.SaveSnapshot(continuous.CaptureState()),
                        CommerceTestData.SaveSnapshot(reloaded.CaptureState()));
                }
            }
            Assert.All(spawnedPerSeason, count => Assert.True(count > 0));
            Assert.Equal(CommerceTestData.SaveSnapshot(continuous.CaptureState()),
                CommerceTestData.SaveSnapshot(reloaded.CaptureState()));
            // Repetir o último dia é idempotente e não gera spawn, gasto ou duplicação.
            ForagingSaveData final = continuous.CaptureState();
            ForagingAdvanceResult replay = continuous.AdvanceDay(112, ValleyWeather.Forecast((uint)seed, 112));
            Assert.Equal(0, replay.Spawned);
            Assert.False(replay.EventStarted);
            Assert.Equal(CommerceTestData.SaveSnapshot(final),
                CommerceTestData.SaveSnapshot(continuous.CaptureState()));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void SeasonBoundaryRemovesOffSeasonSourceAndWeeklyBudgetResetsOnDaySeven()
    {
        // Fonte sintética de verão (fireCaps) ainda não expirada é removida na virada para o inverno.
        var active = new[]
        {
            new ForagingActiveSaveData("forage.test.season", ForagingTestData.MapId, 7, 5,
                "fireCaps", 1, "ground", 82, 90, 2, false),
        };
        ForagingSession seasonSession = ForagingTestData.Restore(ForagingTestData.SaveWith(83, active: active));
        ForagingAdvanceResult boundary = seasonSession.AdvanceDay(84, WeatherKind.Sunny);
        Assert.Equal(1, boundary.RemovedBySeason);
        Assert.Equal(0, boundary.Expired);
        Assert.DoesNotContain(seasonSession.ActiveForMap(ForagingTestData.MapId),
            item => item.Id == "forage.test.season");
        Assert.DoesNotContain(seasonSession.ActiveForMap(ForagingTestData.MapId), item => item.ItemId == "fireCaps");

        // Orçamento semanal: gasta o máximo de 6 na primeira semana, zera no dia 6 e volta a spawnar no dia 7.
        ForagingCatalog small = ForagingTestData.MutateCatalog(root =>
        {
            var map = root["maps"]![0]!;
            map["dailyBudget"] = 6;
            map["weeklyBudget"] = 6;
            map["maxActive"] = 24;
        });
        ForagingSession weekly = ForagingSession.CreateStarting(small, ForagingTestData.Maps, 31, 0);
        // No dia 0 não há spawn até a primeira transição diária. Avança dias 1..6 coletando tudo.
        for (long day = 1; day <= 6; day++)
        {
            ForagingAdvanceResult result = weekly.AdvanceDay(day, WeatherKind.Sunny);
            if (day == 1) Assert.True(result.Spawned > 0, $"dia {day}");
            else Assert.Equal(0, result.Spawned);
            foreach (ActiveForageView item in weekly.ActiveForMap(ForagingTestData.MapId).ToArray())
            {
                Inventory inventory = ForagingTestData.NewInventory();
                Assert.Equal(ForageActionResult.Collected,
                    weekly.CollectAt(item.MapId, item.TileX, item.TileY, day, inventory, Items).Result);
            }
            Assert.Empty(weekly.ActiveForMap(ForagingTestData.MapId));
        }
        Assert.Equal(6, Assert.Single(weekly.CaptureState().Budgets, budget => budget.WeekIndex == 0).Spent);
        ForagingAdvanceResult newWeek = weekly.AdvanceDay(7, WeatherKind.Sunny);
        Assert.True(newWeek.Spawned > 0);
        ForagingBudgetSaveData[] budgets = weekly.CaptureState().Budgets;
        Assert.Contains(budgets, budget => budget.WeekIndex == 1 && budget.Spent > 0);
    }

    [Fact]
    public void IgnoringRegionRespectsMaxActiveExpiryAndCollectionDoesNotRefundBudget()
    {
        ForagingCatalog capped = ForagingTestData.MutateCatalog(root =>
        {
            var map = root["maps"]![0]!;
            map["dailyBudget"] = 6;
            map["weeklyBudget"] = 24;
            map["maxActive"] = 3;
        });
        ForagingSession session = ForagingSession.CreateStarting(capped, ForagingTestData.Maps, 31, 0);
        ForagingAdvanceResult first = session.AdvanceDay(1, WeatherKind.Sunny);
        Assert.Equal(3, first.Spawned);
        Assert.Equal(3, session.ActiveForMap(ForagingTestData.MapId).Count);
        ForagingAdvanceResult blocked = session.AdvanceDay(2, WeatherKind.Sunny);
        Assert.Equal(0, blocked.Spawned);
        int spentBefore = Assert.Single(session.CaptureState().Budgets).Spent;
        Assert.Equal(3, spentBefore);

        ActiveForageView target = session.ActiveForMap(ForagingTestData.MapId)[0];
        Inventory inventory = ForagingTestData.NewInventory();
        Assert.Equal(ForageActionResult.Collected,
            session.CollectAt(target.MapId, target.TileX, target.TileY, 2, inventory, Items).Result);
        Assert.Equal(2, session.ActiveForMap(ForagingTestData.MapId).Count);
        Assert.Equal(spentBefore, Assert.Single(session.CaptureState().Budgets).Spent);
        ForagingAdvanceResult resumed = session.AdvanceDay(3, WeatherKind.Sunny);
        Assert.Equal(1, resumed.Spawned);
        Assert.Equal(3, session.ActiveForMap(ForagingTestData.MapId).Count);

        // Sem coleta e sem teto artificial, o acúmulo é limitado pela expiração e pelo weeklyBudget.
        ForagingSession full = ForagingTestData.Create(seed: 31, startingDay: 0);
        int maxSeen = 0;
        int expired = 0;
        for (long day = 1; day <= 14; day++)
        {
            ForagingAdvanceResult result = full.AdvanceDay(day, WeatherKind.Sunny);
            expired += result.Expired;
            int activeNow = full.ActiveForMap(ForagingTestData.MapId).Count;
            maxSeen = Math.Max(maxSeen, activeNow);
            Assert.True(activeNow <= 24);
            Assert.All(full.ActiveForMap(ForagingTestData.MapId), item => Assert.True(item.ExpiresDay >= day));
        }
        Assert.True(maxSeen > 3);
        Assert.True(expired > 0);
        Assert.All(full.CaptureState().Budgets, budget => Assert.InRange(budget.Spent, 0, 24));
    }
}
