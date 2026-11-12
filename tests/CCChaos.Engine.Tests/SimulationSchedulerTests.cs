using CCChaos.Engine.Simulation;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class SimulationSchedulerTests
{
    [Fact]
    public void DoesNotDispatchUntilDueAndIncludesExactBoundary()
    {
        var scheduler = new SimulationScheduler();
        long dispatchedAt = -1;
        scheduler.Schedule(10, due => dispatchedAt = due);

        SimulationDispatchResult before = scheduler.ProcessDue(9);
        SimulationDispatchResult exact = scheduler.ProcessDue(10);

        Assert.Equal(0, before.DispatchedCount);
        Assert.False(before.HasMoreDueEvents);
        Assert.Equal(1, exact.DispatchedCount);
        Assert.False(exact.HasMoreDueEvents);
        Assert.Equal(10, dispatchedAt);
    }

    [Fact]
    public void LargeTimeJumpDispatchesEveryDueEventInStableTimeAndRegistrationOrder()
    {
        var scheduler = new SimulationScheduler();
        var dispatched = new List<string>();
        scheduler.Schedule(20, _ => dispatched.Add("first-20"));
        scheduler.Schedule(10, _ => dispatched.Add("10"));
        scheduler.Schedule(20, _ => dispatched.Add("second-20"));
        scheduler.Schedule(30, _ => dispatched.Add("30"));

        SimulationDispatchResult result = scheduler.ProcessDue(100);

        Assert.Equal(4, result.DispatchedCount);
        Assert.False(result.HasMoreDueEvents);
        Assert.Equal(new[] { "10", "first-20", "second-20", "30" }, dispatched);
        Assert.Equal(0, scheduler.PendingCount);
    }

    [Fact]
    public void RepeatingDueQueryDoesNotDispatchOneShotEventTwice()
    {
        var scheduler = new SimulationScheduler();
        int invocationCount = 0;
        scheduler.Schedule(10, _ => invocationCount++);

        scheduler.ProcessDue(10);
        SimulationDispatchResult repeated = scheduler.ProcessDue(10);

        Assert.Equal(1, invocationCount);
        Assert.Equal(0, repeated.DispatchedCount);
        Assert.False(repeated.HasMoreDueEvents);
    }

    [Fact]
    public void DispatchBudgetReportsRemainingDueEventsWithoutDroppingThem()
    {
        var scheduler = new SimulationScheduler();
        int invocationCount = 0;
        for (int i = 1; i <= SimulationScheduler.MaximumCallbacksPerProcess + 1; i++)
            scheduler.Schedule(i, _ => invocationCount++);

        SimulationDispatchResult first = scheduler.ProcessDue(1000);
        SimulationDispatchResult second = scheduler.ProcessDue(1000);

        Assert.Equal(SimulationScheduler.MaximumCallbacksPerProcess, first.DispatchedCount);
        Assert.True(first.HasMoreDueEvents);
        Assert.Equal(1, second.DispatchedCount);
        Assert.False(second.HasMoreDueEvents);
        Assert.Equal(SimulationScheduler.MaximumCallbacksPerProcess + 1, invocationCount);
    }

    [Fact]
    public void RejectsInvalidScheduleTimesCallbacksAndBackwardTime()
    {
        var scheduler = new SimulationScheduler();

        Assert.Throws<ArgumentOutOfRangeException>(() => scheduler.Schedule(0, _ => { }));
        Assert.Throws<ArgumentOutOfRangeException>(() => scheduler.Schedule(-1, _ => { }));
        Assert.Throws<ArgumentNullException>(() => scheduler.Schedule(1, null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => scheduler.ProcessDue(-1));

        scheduler.ProcessDue(10);

        Assert.Throws<ArgumentOutOfRangeException>(() => scheduler.Schedule(10, _ => { }));
        Assert.Throws<ArgumentOutOfRangeException>(() => scheduler.ProcessDue(9));
        Assert.Equal(0, scheduler.PendingCount);
    }

    [Fact]
    public void RejectsSchedulingBeyondPendingCapacity()
    {
        var scheduler = new SimulationScheduler();
        for (int i = 1; i <= SimulationScheduler.MaximumPendingEvents; i++)
            scheduler.Schedule(i, _ => { });

        Assert.Throws<InvalidOperationException>(() =>
            scheduler.Schedule(SimulationScheduler.MaximumPendingEvents + 1L, _ => { }));
        Assert.Equal(SimulationScheduler.MaximumPendingEvents, scheduler.PendingCount);
    }

    [Fact]
    public void ThrowingCallbackIsRemovedAndRemainingEventsCanBeProcessed()
    {
        var scheduler = new SimulationScheduler();
        int laterCallbackCount = 0;
        scheduler.Schedule(10, _ => throw new InvalidOperationException("falha esperada"));
        scheduler.Schedule(10, _ => laterCallbackCount++);

        Assert.Throws<InvalidOperationException>(() => scheduler.ProcessDue(10));
        Assert.Equal(1, scheduler.PendingCount);

        SimulationDispatchResult next = scheduler.ProcessDue(10);

        Assert.Equal(1, next.DispatchedCount);
        Assert.False(next.HasMoreDueEvents);
        Assert.Equal(1, laterCallbackCount);
    }

    [Fact]
    public void CallbackCanScheduleOnlyForFutureAndTheNewEventWaitsForAnotherDispatch()
    {
        var scheduler = new SimulationScheduler();
        var dispatched = new List<long>();
        scheduler.Schedule(10, due =>
        {
            dispatched.Add(due);
            scheduler.Schedule(20, next => dispatched.Add(next));
        });

        SimulationDispatchResult first = scheduler.ProcessDue(10);

        Assert.Equal(1, first.DispatchedCount);
        Assert.False(first.HasMoreDueEvents);
        Assert.Equal(new long[] { 10 }, dispatched);

        SimulationDispatchResult second = scheduler.ProcessDue(20);

        Assert.Equal(1, second.DispatchedCount);
        Assert.Equal(new long[] { 10, 20 }, dispatched);
    }

    [Fact]
    public void PausedClockDoesNotCrossScheduledBoundaryUntilResumed()
    {
        var clock = new SimulationClock();
        var scheduler = new SimulationScheduler();
        int invocationCount = 0;
        scheduler.Schedule(10, _ => invocationCount++);
        clock.Pause();

        clock.Advance(TimeSpan.FromTicks(20));
        SimulationDispatchResult paused = scheduler.ProcessDue(clock.WorldTicks);
        clock.Resume();
        clock.Advance(TimeSpan.FromTicks(10));
        SimulationDispatchResult resumed = scheduler.ProcessDue(clock.WorldTicks);

        Assert.Equal(0, paused.DispatchedCount);
        Assert.Equal(1, resumed.DispatchedCount);
        Assert.Equal(1, invocationCount);
    }
}
