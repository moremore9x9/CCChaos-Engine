using System.Text.Json;
using CCChaos.Engine.Simulation;
using CCChaos.Engine.Scenes;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class SimulationClockTests
{
    [Fact]
    public void InitializesAtZeroWithConfiguredRate()
    {
        var clock = new SimulationClock(600, 7);

        Assert.Equal(0, clock.WorldTicks);
        Assert.Equal(600, clock.RateNumerator);
        Assert.Equal(7, clock.RateDenominator);
        Assert.False(clock.IsPaused);
    }

    [Fact]
    public void ConvertsTenMinutesPerSevenElapsedSeconds()
    {
        var clock = new SimulationClock(600, 7);

        long advanced = clock.Advance(TimeSpan.FromSeconds(7));

        Assert.Equal(TimeSpan.FromMinutes(10).Ticks, advanced);
        Assert.Equal(TimeSpan.FromMinutes(10).Ticks, clock.WorldTicks);
        Assert.Equal(0, clock.CaptureState().RateRemainder);
    }

    [Fact]
    public void PreservesFractionalConversionRemainder()
    {
        var clock = new SimulationClock(600, 7);

        for (int i = 0; i < 7; i++)
            clock.Advance(TimeSpan.FromTicks(1));

        Assert.Equal(600, clock.WorldTicks);
        Assert.Equal(0, clock.CaptureState().RateRemainder);
    }

    [Fact]
    public void EquivalentElapsedTimePartitionsProduceIdenticalState()
    {
        var singleUpdate = new SimulationClock(600, 7);
        var fixedUpdates = new SimulationClock(600, 7);
        long totalTicks = TimeSpan.FromSeconds(7).Ticks;
        const int updateCount = 420;
        long baseTicks = totalTicks / updateCount;
        int extraTicks = (int)(totalTicks % updateCount);

        singleUpdate.Advance(TimeSpan.FromTicks(totalTicks));
        for (int i = 0; i < updateCount; i++)
            fixedUpdates.Advance(TimeSpan.FromTicks(baseTicks + (i < extraTicks ? 1 : 0)));

        Assert.Equal(singleUpdate.CaptureState(), fixedUpdates.CaptureState());
    }

    [Fact]
    public void PausingFreezesTimeAndResumeContinuesFromTheSameRemainder()
    {
        var clock = new SimulationClock(600, 7);
        clock.Advance(TimeSpan.FromTicks(1));
        SimulationClockState beforePause = clock.CaptureState();

        clock.Pause();

        Assert.Equal(0, clock.Advance(TimeSpan.FromSeconds(7)));
        Assert.Equal(beforePause, clock.CaptureState());

        clock.Resume();
        clock.Advance(TimeSpan.FromTicks(6));

        Assert.Equal(600, clock.WorldTicks);
        Assert.Equal(0, clock.CaptureState().RateRemainder);
    }

    [Fact]
    public void ZeroElapsedDoesNotChangeClockState()
    {
        var clock = new SimulationClock(600, 7);
        clock.Advance(TimeSpan.FromTicks(1));
        SimulationClockState before = clock.CaptureState();

        Assert.Equal(0, clock.Advance(TimeSpan.Zero));
        Assert.Equal(before, clock.CaptureState());
    }

    [Fact]
    public void RejectsNegativeElapsedEvenWhenPaused()
    {
        var clock = new SimulationClock();
        clock.Pause();

        Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(TimeSpan.FromTicks(-1)));
        Assert.Equal(0, clock.WorldTicks);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(-1, 1)]
    [InlineData(1, -1)]
    public void RejectsInvalidRate(long numerator, long denominator) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new SimulationClock(numerator, denominator));

    [Fact]
    public void OverflowDoesNotPartiallyAdvanceOrLoseRemainder()
    {
        var clock = new SimulationClock(long.MaxValue, 1);
        SimulationClockState before = clock.CaptureState();

        Assert.Throws<OverflowException>(() => clock.Advance(TimeSpan.FromTicks(2)));
        Assert.Equal(before, clock.CaptureState());
    }

    [Fact]
    public void RejectsAdvancementPastMaximumWorldTimeWithoutChangingState()
    {
        var clock = new SimulationClock();
        clock.RestoreState(new SimulationClockState(long.MaxValue, 0, 1, 1));

        Assert.Throws<OverflowException>(() => clock.Advance(TimeSpan.FromTicks(1)));
        Assert.Equal(long.MaxValue, clock.WorldTicks);
    }

    [Fact]
    public void StateRoundTripPreservesTicksRateAndRemainder()
    {
        var original = new SimulationClock(600, 7);
        original.Advance(TimeSpan.FromTicks(1));
        string json = JsonSerializer.Serialize(original.CaptureState());
        SimulationClockState state = JsonSerializer.Deserialize<SimulationClockState>(json);
        var restored = new SimulationClock(600, 7);

        restored.RestoreState(state);

        Assert.Equal(original.CaptureState(), restored.CaptureState());
        Assert.False(restored.IsPaused);
    }

    [Fact]
    public void RestoreRejectsInvalidOrIncompatibleStateWithoutChangingClock()
    {
        var clock = new SimulationClock(600, 7);
        clock.Advance(TimeSpan.FromTicks(1));
        SimulationClockState before = clock.CaptureState();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            clock.RestoreState(new SimulationClockState(-1, 0, 600, 7)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            clock.RestoreState(new SimulationClockState(0, 7, 600, 7)));
        Assert.Throws<ArgumentException>(() =>
            clock.RestoreState(new SimulationClockState(0, 0, 1, 1)));

        Assert.Equal(before, clock.CaptureState());
    }

    [Fact]
    public void RenderingFrequencyDoesNotChangeTimeForEquivalentUpdates()
    {
        var clockWithManyDraws = new SimulationClock(600, 7);
        var clockWithFewDraws = new SimulationClock(600, 7);
        TimeSpan updateElapsed = TimeSpan.FromMilliseconds(10);
        int manyDraws = 0;
        int fewDraws = 0;

        for (int update = 0; update < 100; update++)
        {
            clockWithManyDraws.Advance(updateElapsed);
            manyDraws += 3;
        }

        for (int update = 0; update < 100; update++)
        {
            clockWithFewDraws.Advance(updateElapsed);
            if (update % 3 == 0) fewDraws++;
        }

        Assert.NotEqual(manyDraws, fewDraws);
        Assert.Equal(clockWithManyDraws.CaptureState(), clockWithFewDraws.CaptureState());
    }

    [Fact]
    public void ClockStateSurvivesSceneTransitions()
    {
        var clock = new SimulationClock();
        using var scenes = new SceneManager();

        clock.Advance(TimeSpan.FromSeconds(1));
        scenes.RequestChange(new TestScene());
        scenes.Update(TimeSpan.Zero);
        clock.Advance(TimeSpan.FromSeconds(1));
        scenes.RequestChange(new TestScene());
        scenes.Update(TimeSpan.Zero);

        Assert.Equal(2 * TimeSpan.TicksPerSecond, clock.WorldTicks);
        Assert.Equal(2, scenes.TransitionCount);
    }

    private sealed class TestScene : IScene
    {
        public void Enter() { }
        public void Exit() { }
        public void Update(TimeSpan elapsed) { }
        public void Draw() { }
        public void Dispose() { }
    }
}
