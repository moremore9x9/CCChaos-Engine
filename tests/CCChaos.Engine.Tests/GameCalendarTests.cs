using CCChaos.Engine.Simulation;
using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class GameCalendarTests
{
    private static readonly string[] Seasons = ["Primavera", "Verão", "Outono", "Inverno"];

    [Fact]
    public void ZeroIsSpringDayOneYearOneAtSix()
    {
        Assert.Equal(0, GameCalendar.DayIndex(0));
        Assert.Equal(0, GameCalendar.TicksIntoDay(0));
        Assert.True(GameCalendar.IsPlayable(0));
        Assert.False(GameCalendar.RequiresCollapse(0));
        Assert.Equal((6, 0), GameCalendar.DisplayTime(0));
        Assert.Equal("06:00", GameCalendar.FormatTime(0));
        Assert.Equal(new GameDate(1, 0, 1), GameDate.FromDayIndex(0));
        Assert.Equal("Primavera 1, Ano 1", GameCalendar.FormatDate(0, Seasons, "{0} {1}, Ano {2}"));
    }

    [Fact]
    public void DisplayQuantizesToTenMinuteBlocksAndStopsAtTwentySix()
    {
        long tenMinutes = 10 * GameCalendar.TicksPerMinute;

        Assert.Equal((6, 0), GameCalendar.DisplayTime(tenMinutes - 1));
        Assert.Equal((6, 10), GameCalendar.DisplayTime(tenMinutes));
        Assert.Equal((6, 50), GameCalendar.DisplayTime(50 * GameCalendar.TicksPerMinute));
        Assert.Equal((6, 50), GameCalendar.DisplayTime(59 * GameCalendar.TicksPerMinute));
        Assert.Equal((7, 0), GameCalendar.DisplayTime(TimeSpan.TicksPerHour));
        Assert.Equal((24, 0), GameCalendar.DisplayTime(18 * TimeSpan.TicksPerHour));
        Assert.Equal((25, 50), GameCalendar.DisplayTime(GameCalendar.PlayableTicks - 1));
        Assert.Equal((26, 0), GameCalendar.DisplayTime(GameCalendar.PlayableTicks));
        Assert.Equal((26, 0), GameCalendar.DisplayTime(GameCalendar.PlayableTicks + TimeSpan.TicksPerHour));
    }

    [Fact]
    public void DisplayBlockIndexChangesOnlyEveryTenMinutes()
    {
        long block = GameCalendar.DisplayBlockIndex(0);
        long tenMinutes = 10 * GameCalendar.TicksPerMinute;

        Assert.Equal(block, GameCalendar.DisplayBlockIndex(tenMinutes - 1));
        Assert.Equal(block + 1, GameCalendar.DisplayBlockIndex(tenMinutes));
        Assert.Equal(119, GameCalendar.DisplayBlockIndex(GameCalendar.PlayableTicks - 1));
        Assert.Equal(120, GameCalendar.DisplayBlockIndex(GameCalendar.PlayableTicks));
        Assert.Equal(GameCalendar.DisplayBlocksPerDay,
            GameCalendar.DisplayBlockIndex(GameCalendar.DayLengthTicks));
        Assert.Equal(GameCalendar.DisplayBlocksPerDay + 1,
            GameCalendar.DisplayBlockIndex(GameCalendar.DayLengthTicks + tenMinutes));
    }

    [Fact]
    public void PlayableWindowEndsAtTwentyHoursAndNextDayStartsAtTwentyFour()
    {
        long dayStart = GameCalendar.DayStart(3 * GameCalendar.DayLengthTicks + TimeSpan.TicksPerHour);

        Assert.Equal(3 * GameCalendar.DayLengthTicks, dayStart);
        Assert.False(GameCalendar.IsPlayable(dayStart + GameCalendar.PlayableTicks));
        Assert.True(GameCalendar.RequiresCollapse(dayStart + GameCalendar.PlayableTicks));
        Assert.Equal(dayStart + GameCalendar.PlayableTicks, GameCalendar.LastPlayableTick(dayStart + 23 * TimeSpan.TicksPerHour) + 1);
        Assert.Equal((dayStart / GameCalendar.DayLengthTicks + 1) * GameCalendar.DayLengthTicks,
            GameCalendar.NextDayStart(dayStart + 23 * TimeSpan.TicksPerHour));
    }

    [Fact]
    public void ClampPreservesTheDayAndIsIdempotent()
    {
        long dayStart = 5 * GameCalendar.DayLengthTicks;
        long late = dayStart + 23 * TimeSpan.TicksPerHour;
        long clamped = GameCalendar.ClampToPlayable(late);

        Assert.Equal(dayStart, GameCalendar.DayStart(clamped));
        Assert.Equal(GameCalendar.LastPlayableTick(late), clamped);
        Assert.Equal(clamped, GameCalendar.ClampToPlayable(clamped));
        Assert.Equal(dayStart + TimeSpan.TicksPerHour, GameCalendar.ClampToPlayable(dayStart + TimeSpan.TicksPerHour));
    }

    [Fact]
    public void FourSeasonsOfTwentyEightDaysWrapFromWinterIntoNextSpring()
    {
        Assert.Equal(new GameDate(1, 1, 1), GameDate.FromDayIndex(28));
        Assert.Equal(new GameDate(1, 3, 28), GameDate.FromDayIndex(111));
        Assert.Equal(new GameDate(2, 0, 1), GameDate.FromDayIndex(112));
        Assert.Equal(111, new GameDate(1, 3, 28).ToDayIndex());
        Assert.Equal(112, new GameDate(2, 0, 1).ToDayIndex());
        Assert.Equal("Inverno 28, Ano 1", GameCalendar.FormatDate(111 * GameCalendar.DayLengthTicks, Seasons, "{0} {1}, Ano {2}"));
    }

    [Fact]
    public void RejectsNegativeClockAndInvalidDateParts()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => GameCalendar.DayIndex(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => GameCalendar.TicksIntoDay(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => GameDate.FromDayIndex(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new GameDate(0, 0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new GameDate(1, 4, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new GameDate(1, 0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new GameDate(1, 0, 29));
        Assert.Throws<OverflowException>(() => GameCalendar.NextDayStart(long.MaxValue));
    }

    [Fact]
    public void PlannerMovesAnySleepOrCollapseToNextDayStartAndKeepsBoundaryEventsDiscardable()
    {
        long day = 2 * GameCalendar.DayLengthTicks;
        DayTransitionPlan sleep = DayTransitionPlanner.PlanSleep(day + 10 * TimeSpan.TicksPerHour);
        DayTransitionPlan collapse = DayTransitionPlanner.PlanCollapse(day + GameCalendar.PlayableTicks);

        Assert.Equal(3 * GameCalendar.DayLengthTicks, sleep.WakeWorldTicks);
        Assert.Equal(sleep.WakeWorldTicks - 1, sleep.DiscardThroughTicks);
        Assert.Equal(3, sleep.FarmingDay);
        Assert.Equal(sleep, collapse);
        Assert.True(DayTransitionPlanner.CanSleep(day + TimeSpan.TicksPerHour));
        Assert.False(DayTransitionPlanner.CanSleep(day + GameCalendar.PlayableTicks));
        Assert.False(DayTransitionPlanner.RequiresCollapse(day + GameCalendar.PlayableTicks - 1));
        Assert.True(DayTransitionPlanner.RequiresCollapse(day + GameCalendar.PlayableTicks));
    }

    [Fact]
    public void SleepAfterMidnightStillWakesAtTheNextSix()
    {
        long day = 2 * GameCalendar.DayLengthTicks;
        long afterMidnight = day + 18 * TimeSpan.TicksPerHour + 30 * TimeSpan.TicksPerMinute;

        DayTransitionPlan plan = DayTransitionPlanner.PlanSleep(afterMidnight);

        Assert.Equal((24, 30), GameCalendar.DisplayTime(afterMidnight));
        Assert.Equal((day / GameCalendar.DayLengthTicks + 1) * GameCalendar.DayLengthTicks,
            plan.WakeWorldTicks);
        Assert.Equal((6, 0), GameCalendar.DisplayTime(plan.WakeWorldTicks));
        Assert.Equal(new GameDate(1, 0, 4), GameDate.FromDayIndex(plan.FarmingDay));
    }

    [Fact]
    public void PlannerRejectsSleepAtCollapseAndCollapseBeforeIt()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            DayTransitionPlanner.PlanSleep(GameCalendar.PlayableTicks));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            DayTransitionPlanner.PlanCollapse(GameCalendar.PlayableTicks - 1));
    }

    [Fact]
    public void PlanCreatesTheWakeClockWithoutCarryingTheEndedDaysRemainder()
    {
        long sleepAt = 2 * GameCalendar.DayLengthTicks + 14 * TimeSpan.TicksPerHour;
        DayTransitionPlan plan = DayTransitionPlanner.PlanSleep(sleepAt);
        var current = new SimulationClockState(sleepAt, 3,
            DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);

        SimulationClockState wake = plan.CreateClockState(current);

        Assert.Equal(3 * GameCalendar.DayLengthTicks, wake.WorldTicks);
        Assert.Equal(0, wake.RateRemainder);
        Assert.Equal(current.RateNumerator, wake.RateNumerator);
        Assert.Equal(current.RateDenominator, wake.RateDenominator);
        Assert.Equal((6, 0), GameCalendar.DisplayTime(wake.WorldTicks));
        Assert.Equal(new GameDate(1, 0, 4), GameDate.FromDayIndex(GameCalendar.DayIndex(wake.WorldTicks)));
    }

    [Fact]
    public void NightlyFarmingAdvancesACandidateWithoutTouchingTheLiveSession()
    {
        FarmingSession live = FarmingSession.CreateStarting(FarmingTestData.Items(), FarmingTestData.Crops(),
            FarmingTestData.Farmland(), FarmingTestData.Messages(), lastProcessedDay: 2);
        const string area = "courtyard";
        const int tileX = 12;
        const int tileY = 20;
        Assert.Equal(FarmingActionStatus.Success, live.UseTool(area, tileX, tileY, FarmingItemIds.Hoe).Status);
        Assert.Equal(FarmingActionStatus.Success,
            live.UseTool(area, tileX, tileY, FarmingItemIds.WateringCan).Status);
        Assert.Equal(FarmingActionStatus.Success,
            live.Plant(area, tileX, tileY, FarmingItemIds.CropASeed).Status);

        DayTransitionPlan plan = DayTransitionPlanner.PlanSleep(
            2 * GameCalendar.DayLengthTicks + 14 * TimeSpan.TicksPerHour);
        FarmingSession candidate = plan.PrepareFarming(live);

        Assert.Equal(3, candidate.LastProcessedDay);
        FarmTileState candidateTile = candidate.State.GetTile(area, tileX, tileY);
        Assert.False(candidateTile.IsWatered);
        Assert.Equal(1, candidateTile.Crop!.Phase);
        Assert.Equal(0, candidateTile.Crop.DaysInPhase);
        Assert.Equal(3, GameCalendar.DayIndex(plan.WakeWorldTicks));

        Assert.Equal(2, live.LastProcessedDay);
        FarmTileState liveTile = live.State.GetTile(area, tileX, tileY);
        Assert.True(liveTile.IsWatered);
        Assert.Equal(0, liveTile.Crop!.Phase);
        Assert.Equal(candidate.Inventory.Count(FarmingItemIds.CropASeed),
            live.Inventory.Count(FarmingItemIds.CropASeed));
    }

    [Fact]
    public void RepeatingTheNightlyCandidateFromTheSameLiveStateDoesNotDuplicateGrowth()
    {
        FarmingSession live = FarmingSession.CreateStarting(FarmingTestData.Items(), FarmingTestData.Crops(),
            FarmingTestData.Farmland(), FarmingTestData.Messages(), lastProcessedDay: 1);
        Assert.Equal(FarmingActionStatus.Success,
            live.UseTool("courtyard", 12, 20, FarmingItemIds.Hoe).Status);
        Assert.Equal(FarmingActionStatus.Success,
            live.UseTool("courtyard", 12, 20, FarmingItemIds.WateringCan).Status);
        Assert.Equal(FarmingActionStatus.Success,
            live.Plant("courtyard", 12, 20, FarmingItemIds.CropASeed).Status);
        DayTransitionPlan plan = DayTransitionPlanner.PlanSleep(
            GameCalendar.DayLengthTicks + TimeSpan.TicksPerHour);

        FarmingSession first = plan.PrepareFarming(live);
        FarmingSession retry = plan.PrepareFarming(live);

        Assert.Equal(first.LastProcessedDay, retry.LastProcessedDay);
        Assert.Equal(first.Inventory.Count(FarmingItemIds.CropASeed), retry.Inventory.Count(FarmingItemIds.CropASeed));
        Assert.Equal(first.State.GetTile("courtyard", 12, 20), retry.State.GetTile("courtyard", 12, 20));
        Assert.Equal(1, first.State.GetTile("courtyard", 12, 20).Crop!.Phase);
        Assert.Equal(1, retry.State.GetTile("courtyard", 12, 20).Crop!.Phase);
        Assert.Equal(0, live.State.GetTile("courtyard", 12, 20).Crop!.Phase);
    }

    [Fact]
    public void EarlySleepDiscardsSameDayEventsAndKeepsTheNextDayOnes()
    {
        long sleepAt = 2 * GameCalendar.DayLengthTicks + 8 * TimeSpan.TicksPerHour;
        DayTransitionPlan plan = DayTransitionPlanner.PlanSleep(sleepAt);
        var scheduler = new SimulationScheduler();
        var executed = new List<long>();
        scheduler.Schedule(17 * TimeSpan.TicksPerHour, due => executed.Add(due));
        scheduler.Schedule(plan.WakeWorldTicks, due => executed.Add(due));
        scheduler.Schedule(plan.WakeWorldTicks + TimeSpan.TicksPerHour, due => executed.Add(due));

        int discarded = scheduler.DiscardDue(plan.DiscardThroughTicks);
        SimulationDispatchResult atWake = scheduler.ProcessDue(plan.WakeWorldTicks);

        Assert.Equal(1, discarded);
        Assert.Equal(1, atWake.DispatchedCount);
        Assert.Equal(new long[] { plan.WakeWorldTicks }, executed);

        _ = scheduler.ProcessDue(plan.WakeWorldTicks + TimeSpan.TicksPerHour);
        Assert.Equal(new long[] { plan.WakeWorldTicks, plan.WakeWorldTicks + TimeSpan.TicksPerHour },
            executed);
    }

    [Fact]
    public void NightlyFarmingDoesNotAdvanceDrySoilOrKillTheCrop()
    {
        FarmingSession live = FarmingSession.CreateStarting(FarmingTestData.Items(), FarmingTestData.Crops(),
            FarmingTestData.Farmland(), FarmingTestData.Messages(), lastProcessedDay: 1);
        Assert.Equal(FarmingActionStatus.Success,
            live.UseTool("courtyard", 12, 20, FarmingItemIds.Hoe).Status);
        Assert.Equal(FarmingActionStatus.Success,
            live.Plant("courtyard", 12, 20, FarmingItemIds.CropASeed).Status);
        DayTransitionPlan plan = DayTransitionPlanner.PlanSleep(
            GameCalendar.DayLengthTicks + 12 * TimeSpan.TicksPerHour);

        FarmingSession candidate = plan.PrepareFarming(live);
        FarmTileState tile = candidate.State.GetTile("courtyard", 12, 20);

        Assert.Equal(2, candidate.LastProcessedDay);
        Assert.NotNull(tile.Crop);
        Assert.Equal(0, tile.Crop!.Phase);
        Assert.Equal(0, tile.Crop.DaysInPhase);
        Assert.False(tile.IsWatered);
    }

    [Fact]
    public void TenGameMinutesAdvanceAfterSevenRealSeconds()
    {
        var clock = new SimulationClock(DemoSaveData.SimulationRateNumerator,
            DemoSaveData.SimulationRateDenominator);

        clock.Advance(TimeSpan.FromSeconds(7));

        Assert.Equal(TimeSpan.FromMinutes(10).Ticks, clock.WorldTicks);
        Assert.Equal((6, 10), GameCalendar.DisplayTime(clock.WorldTicks));
    }

    [Fact]
    public void CalendarFormatCombinesDateAndQuantizedTime()
    {
        long ticks = 87 * GameCalendar.DayLengthTicks + 18 * TimeSpan.TicksPerHour + 54 * GameCalendar.TicksPerMinute;

        Assert.Equal("Inverno 4, Ano 1 — 24:50",
            GameCalendar.Format(ticks, Seasons, "{0} {1}, Ano {2}", "{0} — {1}"));
    }
}
