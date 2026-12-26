using CCChaos.Engine.Input;
using CCChaos.Engine.Maps;
using CCChaos.Engine.Randomness;
using CCChaos.Engine.Simulation;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class EngineSimulationInfrastructureTests
{
    private enum TestAction { Primary, Secondary }
    private enum TestDomain { Modal, Fishing, Transition }

    private sealed class TestSource : IInputSource<TestAction>
    {
        public HashSet<TestAction> Held { get; } = new();
        public void Poll() { }
        public bool IsDown(TestAction action) => Held.Contains(action);
    }

    [Fact]
    public void DeterministicRandomDerivationsAreStableAndIndependent()
    {
        ulong seed = 123456789UL;
        ulong first = DeterministicRandom.DeriveSeed(seed, 10, 1);
        ulong second = DeterministicRandom.DeriveSeed(seed, 10, 1);
        ulong otherChannel = DeterministicRandom.DeriveSeed(seed, 11, 1);
        ulong otherIndex = DeterministicRandom.DeriveSeed(seed, 10, 2);
        Assert.Equal(first, second);
        Assert.NotEqual(first, otherChannel);
        Assert.NotEqual(first, otherIndex);

        var stream = new DeterministicRandom(first);
        int bounded = stream.NextInt(3, 9);
        Assert.InRange(bounded, 3, 8);
        double value = stream.NextDouble(1.5, 2.5);
        Assert.InRange(value, 1.5, 2.5);
        _ = stream.NextBool();

        var derived = new DeterministicRandom(seed).Derive(7);
        var same = new DeterministicRandom(seed).Derive(7);
        var different = new DeterministicRandom(seed).Derive(8);
        Assert.Equal(derived.NextUInt64(), same.NextUInt64());
        Assert.NotEqual(derived.NextUInt64(), different.NextUInt64());
    }

    [Fact]
    public void DeterministicRandomRestoresCapturedStateIncludingZero()
    {
        var random = new DeterministicRandom(42);
        ulong state = random.State;
        ulong expected = random.NextUInt64();
        var restored = DeterministicRandom.Restore(state);
        Assert.Equal(expected, restored.NextUInt64());
        Assert.Equal(0UL, DeterministicRandom.Restore(0).State);
        Assert.Throws<ArgumentOutOfRangeException>(() => new DeterministicRandom(0).NextInt(5, 5));
        Assert.Throws<ArgumentOutOfRangeException>(() => new DeterministicRandom(1).NextDouble(1, 1));
    }

    [Fact]
    public void FixedStepTimelineAccumulatesRemainderAndRoundTripsState()
    {
        long step = TimeSpan.FromMilliseconds(10).Ticks;
        var timeline = new FixedStepTimeline(step);
        Assert.Equal(0, timeline.Advance(TimeSpan.FromTicks(step / 2)));
        Assert.Equal(1, timeline.Advance(TimeSpan.FromTicks(step / 2)));
        Assert.Equal(0, timeline.AccumulatorTicks);
        Assert.Equal(1, timeline.TotalSteps);
        Assert.Equal(1, timeline.Advance(TimeSpan.FromTicks(step + step / 4)));
        Assert.Equal(step / 4, timeline.AccumulatorTicks);
        FixedStepState state = timeline.CaptureState();
        var restored = new FixedStepTimeline(step);
        restored.RestoreState(state);
        Assert.Equal(state, restored.CaptureState());
        Assert.Throws<ArgumentOutOfRangeException>(() => restored.RestoreState(new FixedStepState(step, 0)));
        Assert.Throws<ArgumentOutOfRangeException>(() => restored.RestoreState(new FixedStepState(-1, 0)));
        Assert.Throws<ArgumentOutOfRangeException>(() => restored.RestoreState(new FixedStepState(0, -1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => timeline.Advance(TimeSpan.FromTicks(-1)));
        timeline.Reset();
        Assert.Equal(0, timeline.TotalSteps);
        Assert.Equal(0, timeline.AccumulatorTicks);
    }

    [Fact]
    public void FixedStepTimelineSaturatesLargeElapsedSafely()
    {
        var timeline = new FixedStepTimeline(1);
        Assert.Equal(int.MaxValue, timeline.Advance(TimeSpan.FromTicks(long.MaxValue / 2)));
    }

    [Fact]
    public void SimulationPauseControllerKeepsIndependentDomainReasons()
    {
        var pause = new SimulationPauseController<TestDomain>();
        Assert.False(pause.IsPaused);
        pause.SetPaused(TestDomain.Modal, true);
        pause.SetPaused(TestDomain.Fishing, true);
        pause.SetPaused(TestDomain.Modal, false);
        Assert.True(pause.IsPaused);
        Assert.False(pause.IsPausedFor(TestDomain.Modal));
        Assert.True(pause.IsPausedFor(TestDomain.Fishing));
        Assert.Equal(new[] { TestDomain.Fishing }, pause.ActiveDomains);
        pause.Clear();
        Assert.False(pause.IsPaused);
        Assert.Throws<ArgumentOutOfRangeException>(() => pause.SetPaused((TestDomain)99, true));
    }

    [Fact]
    public void HoldInputTrackerTracksDurationsPressAndRelease()
    {
        var tracker = new HoldInputTracker<TestAction>();
        var source = new TestSource();
        var input = new ActionInput<TestAction>(source);
        source.Held.Add(TestAction.Primary);
        input.Update();
        tracker.Update(TimeSpan.FromMilliseconds(16), input);
        HoldInputSample pressed = tracker.Sample(TestAction.Primary);
        Assert.True(pressed.Pressed);
        Assert.False(pressed.Released);
        Assert.True(pressed.IsHeld);
        Assert.Equal(TimeSpan.FromMilliseconds(32), tracker.Update(TestAction.Primary, TimeSpan.FromMilliseconds(16), true));
        tracker.Update(TimeSpan.FromMilliseconds(16), input);
        Assert.False(tracker.Sample(TestAction.Primary).Pressed);
        Assert.True(tracker.IsHeldFor(TestAction.Primary, TimeSpan.FromMilliseconds(32)));

        source.Held.Clear();
        input.Update();
        tracker.Update(TimeSpan.FromMilliseconds(16), input);
        HoldInputSample released = tracker.Sample(TestAction.Primary);
        Assert.False(released.Pressed);
        Assert.True(released.Released);
        Assert.False(released.IsHeld);
        Assert.Equal(TimeSpan.Zero, tracker.HeldDuration(TestAction.Primary));

        tracker.Update(TestAction.Secondary, TimeSpan.FromMilliseconds(10), true);
        tracker.Reset(TestAction.Secondary);
        Assert.False(tracker.IsHeld(TestAction.Secondary));
        tracker.Reset();
        Assert.False(tracker.IsHeld(TestAction.Primary));
        Assert.Throws<ArgumentOutOfRangeException>(() => tracker.Update(TimeSpan.FromMilliseconds(-1), input));
        Assert.Throws<ArgumentOutOfRangeException>(() => tracker.Sample((TestAction)99));
    }

    [Fact]
    public void TileGridQueryFindsDeterministicRegionsAndDepth()
    {
        bool[,] water = new bool[5, 5];
        for (int y = 0; y < 3; y++) for (int x = 0; x < 3; x++) water[y, x] = true;
        water[4, 4] = true;
        TileGridAnalysis analysis = TileGridQuery.Analyze(5, 5, (x, y) => water[y, x]);
        Assert.Equal(2, analysis.Regions.Count);
        Assert.Equal(1, analysis.RegionId(1, 1));
        Assert.Equal(2, analysis.RegionId(4, 4));
        Assert.Equal(0, analysis.RegionId(4, 0));
        Assert.Equal(0, analysis.RegionId(-1, 0));
        Assert.Equal(1, analysis.Depth(0, 0));
        Assert.Equal(2, analysis.Depth(1, 1));
        Assert.Equal(0, analysis.Depth(4, 0));
        Assert.True(analysis.TryGetRegion(1, out GridRegion? first));
        Assert.Equal(new Rectangle(0, 0, 3, 3), first!.Bounds);
        Assert.Equal(9, first.CellCount);
        Assert.False(analysis.TryGetRegion(0, out _));
        Assert.False(analysis.TryGetRegion(3, out _));
    }

    [Fact]
    public void TileGridQueryCanPlaceHonorsBoundsAllowedAndBlocked()
    {
        Assert.True(TileGridQuery.CanPlace(4, 4, new Point(1, 1), new Point(2, 2)));
        Assert.False(TileGridQuery.CanPlace(4, 4, new Point(3, 3), new Point(2, 2)));
        Assert.False(TileGridQuery.CanPlace(4, 4, new Point(-1, 0), new Point(1, 1)));
        Assert.False(TileGridQuery.CanPlace(4, 4, new Point(0, 0), new Point(0, 2)));
        Assert.True(TileGridQuery.CanPlace(4, 4, new Point(0, 0), new Point(2, 2),
            allowed: (x, y) => x + y <= 2));
        Assert.False(TileGridQuery.CanPlace(4, 4, new Point(0, 0), new Point(2, 2),
            blocked: (x, y) => x == 1 && y == 1));
    }
}
