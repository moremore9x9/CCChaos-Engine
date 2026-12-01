using CCChaos.Engine.Entities;
using CCChaos.Engine.Simulation;
using CCChaos.Engine.World;
using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class DemoSaveDataCalendarTests
{
    private static DemoSaveData CreateData(long worldTicks, long? farmingDay, int calendarVersion = 0) => new()
    {
        AreaId = "courtyard",
        Player = new EntityState("player", 32, 32),
        Npcs = [],
        Audio = new DemoAudioSettings { MusicVolume = 0.1f, EffectsVolume = 0.35f, Muted = false },
        Areas = [],
        WorldTime = new SimulationClockState(worldTicks, 0,
            DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator),
        CalendarVersion = calendarVersion,
        Farming = farmingDay is long day
            ? new FarmingStateSaveData
            {
                LastProcessedDay = day,
                Inventory = Inventory.CreateStarting(FarmingTestData.Items()).CaptureState(),
                Areas = [],
            }
            : null,
    };

    [Fact]
    public void LegacyContinuousTimeIsClampedOncePreservingDayAndFarmingDay()
    {
        long legacy = 4 * GameCalendar.DayLengthTicks + 23 * TimeSpan.TicksPerHour;
        DemoSaveData migrated = CreateData(legacy, farmingDay: 4).MigrateCalendar();

        Assert.Equal(DemoSaveData.CurrentCalendarVersion, migrated.CalendarVersion);
        Assert.Equal(4, GameCalendar.DayIndex(migrated.WorldTime.WorldTicks));
        Assert.Equal(GameCalendar.LastPlayableTick(legacy), migrated.WorldTime.WorldTicks);
        Assert.Equal(4, migrated.Farming!.LastProcessedDay);
        migrated.ValidateCalendarState();

        DemoSaveData repeated = migrated.MigrateCalendar();

        Assert.Equal(migrated.CalendarVersion, repeated.CalendarVersion);
        Assert.Equal(migrated.WorldTime, repeated.WorldTime);
    }

    [Fact]
    public void LegacyMigrationClampsAreaCursorsToThePlayableInstant()
    {
        long legacy = 3 * GameCalendar.DayLengthTicks + 23 * TimeSpan.TicksPerHour;
        DemoSaveData data = CreateData(legacy, farmingDay: 3) with
        {
            Areas =
            [
                new AreaSaveData
                {
                    AreaId = "courtyard",
                    PlacedObjects = [],
                    LastProcessedWorldTicks = 3 * GameCalendar.DayLengthTicks + 22 * TimeSpan.TicksPerHour,
                },
            ],
        };

        DemoSaveData migrated = data.MigrateCalendar();

        Assert.Equal(GameCalendar.LastPlayableTick(legacy), migrated.Areas![0].LastProcessedWorldTicks);
        migrated.ValidateTemporalState(new SimulationClock(
            DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator));
        Assert.Equal(migrated.WorldTime, migrated.MigrateCalendar().WorldTime);
        Assert.Equal(migrated.Areas, migrated.MigrateCalendar().Areas);
    }

    [Fact]
    public void LegacySaveWithoutFarmingRemainsTolerantButStillClampsTime()
    {
        long legacy = 2 * GameCalendar.DayLengthTicks + 22 * TimeSpan.TicksPerHour;
        DemoSaveData migrated = CreateData(legacy, farmingDay: null).MigrateCalendar();

        Assert.Equal(0, migrated.CalendarVersion);
        Assert.Equal(2, GameCalendar.DayIndex(migrated.WorldTime.WorldTicks));
        Assert.True(GameCalendar.IsPlayable(migrated.WorldTime.WorldTicks));
        migrated.ValidateCalendarState();
    }

    [Fact]
    public void CurrentCalendarRequiresPlayableTimeFarmingAndNoFarmingDayAhead()
    {
        Assert.Throws<InvalidDataException>(() =>
            CreateData(GameCalendar.PlayableTicks, farmingDay: 0, DemoSaveData.CurrentCalendarVersion)
                .ValidateCalendarState());
        Assert.Throws<InvalidDataException>(() =>
            CreateData(TimeSpan.TicksPerHour, farmingDay: null, DemoSaveData.CurrentCalendarVersion)
                .ValidateCalendarState());
        Assert.Throws<InvalidDataException>(() =>
            CreateData(TimeSpan.TicksPerHour, farmingDay: 1, DemoSaveData.CurrentCalendarVersion)
                .ValidateCalendarState());
        Assert.Throws<InvalidDataException>(() =>
            CreateData(TimeSpan.TicksPerHour, farmingDay: -1, DemoSaveData.CurrentCalendarVersion)
                .ValidateCalendarState());
        Assert.Throws<InvalidDataException>(() =>
            CreateData(TimeSpan.TicksPerHour, farmingDay: 0, DemoSaveData.CurrentCalendarVersion + 1)
                .ValidateCalendarState());
    }

    [Fact]
    public void CurrentCalendarAcceptsTheWholePlayableWindowAndBehindFarming()
    {
        CreateData(0, farmingDay: 0, DemoSaveData.CurrentCalendarVersion).ValidateCalendarState();
        CreateData(GameCalendar.PlayableTicks - 1, farmingDay: 0, DemoSaveData.CurrentCalendarVersion)
            .ValidateCalendarState();
        CreateData(3 * GameCalendar.DayLengthTicks + TimeSpan.TicksPerHour, farmingDay: 2,
            DemoSaveData.CurrentCalendarVersion).ValidateCalendarState();
    }

    [Fact]
    public void CaptureCopiesWorldAreasAndCalendarVersion()
    {
        var world = new WorldState();
        AreaWorldState courtyard = world.GetOrCreate("courtyard");
        Assert.True(courtyard.TryAdd("tree", new Point(4, 5), out PlacedObjectState? tree));
        courtyard.RecordTemporalProgress(TimeSpan.TicksPerHour);
        world.GetOrCreate("room");

        DemoSaveData data = DemoSaveData.Capture("courtyard", new EntityState("player", 32, 32), [],
            new DemoAudioSettings { MusicVolume = 0.1f, EffectsVolume = 0.35f, Muted = false },
            world, new SimulationClockState(TimeSpan.TicksPerHour, 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator),
            null, null, DemoSaveData.CurrentCalendarVersion);

        AreaSaveData area = Assert.Single(data.Areas!);
        Assert.Equal("courtyard", area.AreaId);
        PlacedObjectState placed = Assert.Single(area.PlacedObjects);
        Assert.Equal("tree", placed.DefinitionId);
        Assert.Equal(tree!.Id, placed.Id);
        Assert.Equal(TimeSpan.TicksPerHour, area.LastProcessedWorldTicks);
        Assert.Equal(DemoSaveData.CurrentCalendarVersion, data.CalendarVersion);
        Assert.Null(data.Farming);
    }
}
