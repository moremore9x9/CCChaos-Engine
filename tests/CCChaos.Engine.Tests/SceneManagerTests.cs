using CCChaos.Engine.Scenes;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class SceneManagerTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DefersCallbackTransitionsAndPreservesLifecycleOrder(bool requestDuringDraw)
    {
        var log = new List<string>();
        using var manager = new SceneManager();
        var first = new FakeScene("first", log);
        var second = new FakeScene("second", log);
        if (requestDuringDraw) first.OnDraw = () => manager.RequestChange(second);
        else first.OnUpdate = () => manager.RequestChange(second);
        manager.RequestChange(first);
        Assert.Null(manager.Current);
        manager.Update(TimeSpan.Zero);
        manager.Draw();
        Assert.Same(first, manager.Current);
        manager.Update(TimeSpan.Zero);
        manager.Draw();

        Assert.Equal(new[] { "first.Enter", "first.Update", "first.Draw", "first.Exit", "first.Dispose",
            "second.Enter", "second.Update", "second.Draw" }, log);
        Assert.Same(second, manager.Current);
        Assert.Equal(2, manager.TransitionCount);
    }

    [Fact]
    public void DisposesActiveAndUnenteredPendingScenesExactlyOnce()
    {
        var manager = new SceneManager();
        var active = new FakeScene("active");
        var pending = new FakeScene("pending");
        manager.RequestChange(active);
        manager.Update(TimeSpan.Zero);
        manager.RequestChange(pending);
        manager.Dispose();
        manager.Dispose();

        Assert.Equal(1, active.ExitCount);
        Assert.Equal(1, active.DisposeCount);
        Assert.Equal(0, pending.EnterCount);
        Assert.Equal(0, pending.ExitCount);
        Assert.Equal(1, pending.DisposeCount);
        Assert.Null(manager.Current);
        Assert.Throws<ObjectDisposedException>(() => manager.Update(TimeSpan.Zero));
    }

    [Fact]
    public void DiscardPendingChangeReleasesOnlyTheUnenteredPendingScene()
    {
        using var manager = new SceneManager();
        var active = new FakeScene("active");
        var pending = new FakeScene("pending");
        manager.RequestChange(active);
        manager.Update(TimeSpan.Zero);
        manager.RequestChange(pending);
        int activeUpdates = active.UpdateCount;

        Assert.True(manager.DiscardPendingChange());
        Assert.False(manager.DiscardPendingChange());
        Assert.Same(active, manager.Current);
        Assert.Equal(activeUpdates, active.UpdateCount);
        Assert.Equal(0, pending.EnterCount);
        Assert.Equal(0, pending.UpdateCount);
        Assert.Equal(0, pending.ExitCount);
        Assert.Equal(1, pending.DisposeCount);
        Assert.Equal(0, active.ExitCount);

        var replacement = new FakeScene("replacement");
        manager.RequestChange(replacement);
        manager.Update(TimeSpan.Zero);
        Assert.Same(replacement, manager.Current);
        Assert.Equal(1, active.ExitCount);
        Assert.Equal(1, active.DisposeCount);
    }

    [Fact]
    public void DiscardPendingChangeRejectsReentryAndDoesNotKeepTheOldPendingScene()
    {
        using var manager = new SceneManager();
        var active = new FakeScene("active");
        var pending = new FakeScene("pending");
        manager.RequestChange(active);
        manager.Update(TimeSpan.Zero);
        active.OnUpdate = () => Assert.Throws<InvalidOperationException>(() => manager.DiscardPendingChange());
        manager.Update(TimeSpan.Zero);
        manager.RequestChange(pending);

        Assert.True(manager.DiscardPendingChange());
        active.OnUpdate = null;
        manager.Update(TimeSpan.Zero);

        Assert.Same(active, manager.Current);
        Assert.Equal(0, pending.EnterCount);
        Assert.Equal(1, pending.DisposeCount);
    }

    [Fact]
    public void CleansUpFailedActivationWithoutCallingExitOnUnenteredScene()
    {
        using var manager = new SceneManager();
        var first = new FakeScene("first");
        var failed = new FakeScene("failed") { FailEnter = true };
        manager.RequestChange(first);
        manager.Update(TimeSpan.Zero);
        manager.RequestChange(failed);
        Assert.Throws<InvalidOperationException>(() => manager.Update(TimeSpan.Zero));

        Assert.Equal(1, first.ExitCount);
        Assert.Equal(1, first.DisposeCount);
        Assert.Equal(1, failed.EnterCount);
        Assert.Equal(0, failed.ExitCount);
        Assert.Equal(1, failed.DisposeCount);
        Assert.Null(manager.Current);
        Assert.Equal(1, manager.TransitionCount);
    }

    [Fact]
    public void CleansUpBothScenesWhenExitFails()
    {
        using var manager = new SceneManager();
        var first = new FakeScene("first") { FailExit = true };
        var pending = new FakeScene("pending");
        manager.RequestChange(first);
        manager.Update(TimeSpan.Zero);
        manager.RequestChange(pending);
        Assert.Throws<InvalidOperationException>(() => manager.Update(TimeSpan.Zero));
        Assert.Equal(1, first.DisposeCount);
        Assert.Equal(0, pending.EnterCount);
        Assert.Equal(1, pending.DisposeCount);
        Assert.Null(manager.Current);
    }

    [Fact]
    public void RejectsOverlappingRequestsAndKeepsRejectedOwnershipWithCaller()
    {
        using var manager = new SceneManager();
        var first = new FakeScene("first");
        var rejected = new FakeScene("rejected");
        manager.RequestChange(first);
        Assert.Throws<InvalidOperationException>(() => manager.RequestChange(rejected));
        Assert.Equal(0, rejected.DisposeCount);
        manager.Update(TimeSpan.Zero);
        Assert.Throws<InvalidOperationException>(() => manager.RequestChange(first));
        rejected.Dispose();
    }

    [Fact]
    public void RejectsRequestingTheSameSceneDuringItsEnter()
    {
        using var manager = new SceneManager();
        var scene = new FakeScene("scene");
        scene.OnEnter = () => Assert.Throws<InvalidOperationException>(() => manager.RequestChange(scene));
        manager.RequestChange(scene);
        manager.Update(TimeSpan.Zero);
        manager.Update(TimeSpan.Zero);
        Assert.Same(scene, manager.Current);
        Assert.Equal(1, scene.EnterCount);
        Assert.Equal(0, scene.DisposeCount);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RejectsRequestingAReleasingSceneOrTheReservedTransitionTarget(bool requestFromDispose)
    {
        using var manager = new SceneManager();
        var previous = new FakeScene("previous");
        var next = new FakeScene("next");
        Action callback = () =>
        {
            Assert.Throws<InvalidOperationException>(() => manager.RequestChange(previous));
            Assert.Throws<InvalidOperationException>(() => manager.RequestChange(next));
        };
        if (requestFromDispose) previous.OnDispose = callback;
        else previous.OnExit = callback;
        manager.RequestChange(previous);
        manager.Update(TimeSpan.Zero);
        manager.RequestChange(next);
        manager.Update(TimeSpan.Zero);
        manager.Update(TimeSpan.Zero);
        Assert.Same(next, manager.Current);
        Assert.Equal(1, previous.DisposeCount);
        Assert.Equal(1, next.EnterCount);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DefersRequestsForAnotherSceneFromLifecycleCallbacks(bool requestFromExit)
    {
        using var manager = new SceneManager();
        var first = new FakeScene("first");
        var second = new FakeScene("second");
        var third = new FakeScene("third");
        if (requestFromExit) first.OnExit = () => manager.RequestChange(third);
        else second.OnEnter = () => manager.RequestChange(third);
        manager.RequestChange(first);
        manager.Update(TimeSpan.Zero);
        manager.RequestChange(second);
        manager.Update(TimeSpan.Zero);
        Assert.Same(second, manager.Current);
        manager.Update(TimeSpan.Zero);
        Assert.Same(third, manager.Current);
        Assert.Equal(1, first.DisposeCount);
        Assert.Equal(1, second.DisposeCount);
    }

    [Fact]
    public void RejectsReentryAndNegativeTimeWithoutLosingPendingScene()
    {
        using var manager = new SceneManager();
        var scene = new FakeScene("scene");
        manager.RequestChange(scene);
        Assert.Throws<ArgumentOutOfRangeException>(() => manager.Update(TimeSpan.FromTicks(-1)));
        Assert.Equal(0, scene.EnterCount);
        manager.Update(TimeSpan.Zero);
        scene.OnUpdate = () => manager.Draw();
        Assert.Throws<InvalidOperationException>(() => manager.Update(TimeSpan.Zero));
        scene.OnUpdate = null;
        manager.Update(TimeSpan.Zero);
        Assert.Same(scene, manager.Current);
    }

    [Fact]
    public void RepeatedTransitionsReleaseEveryPreviousScene()
    {
        var manager = new SceneManager();
        FakeScene? previous = null;
        for (int index = 0; index < 10000; index++)
        {
            var next = new FakeScene("scene");
            manager.RequestChange(next);
            manager.Update(TimeSpan.Zero);
            manager.Draw();
            if (previous is not null)
            {
                Assert.Equal(1, previous.ExitCount);
                Assert.Equal(1, previous.DisposeCount);
            }
            Assert.Equal(0, next.DisposeCount);
            previous = next;
        }

        manager.Dispose();
        Assert.Equal(1, previous!.DisposeCount);
        Assert.Equal(10000, manager.TransitionCount);
    }

    [Fact]
    public void PreparedSceneDoesNotRunOrReplaceCurrentUntilExplicitPublication()
    {
        using var manager = new SceneManager();
        var live = new FakeScene("live");
        manager.RequestChange(live);
        manager.Update(TimeSpan.Zero);

        var failed = new FakeScene("failed") { FailEnter = true };
        Assert.Throws<InvalidOperationException>(() => manager.PrepareChange(failed));
        Assert.Same(live, manager.Current);
        Assert.Equal(0, failed.DisposeCount);
        Assert.False(manager.DiscardPendingChange());
        failed.Dispose();

        var discarded = new FakeScene("discarded");
        manager.PrepareChange(discarded);
        manager.Update(TimeSpan.FromMilliseconds(16));
        manager.Draw();
        Assert.Same(live, manager.Current);
        Assert.Equal(0, discarded.UpdateCount);
        Assert.True(manager.DiscardPendingChange());
        Assert.Equal(1, discarded.ExitCount);
        Assert.Equal(1, discarded.DisposeCount);
        Assert.Equal(1, manager.TransitionCount);

        var next = new FakeScene("next");
        manager.PrepareChange(next);
        manager.CommitPreparedChange();
        Assert.Same(next, manager.Current);
        Assert.Equal(1, live.DisposeCount);
        Assert.Equal(1, next.EnterCount);
        Assert.Equal(0, next.UpdateCount);
        Assert.Equal(2, manager.TransitionCount);
        Assert.Throws<InvalidOperationException>(manager.CommitPreparedChange);
    }

    [Fact]
    public void FailureInPreviousTeardownAfterCommitKeepsNewSceneOwned()
    {
        using var manager = new SceneManager();
        var live = new FakeScene("live") { FailExit = true };
        manager.RequestChange(live);
        manager.Update(TimeSpan.Zero);
        var next = new FakeScene("next");
        manager.PrepareChange(next);
        Assert.Throws<InvalidOperationException>(manager.CommitPreparedChange);
        Assert.Same(next, manager.Current);
        Assert.Equal(2, manager.TransitionCount);
        Assert.Equal(1, live.DisposeCount);
        Assert.False(manager.DiscardPendingChange());
    }

    private sealed class FakeScene(string name, List<string>? log = null) : IScene
    {
        public int EnterCount { get; private set; }
        public int ExitCount { get; private set; }
        public int DisposeCount { get; private set; }
        public int UpdateCount { get; private set; }
        public bool FailEnter { get; init; }
        public bool FailExit { get; init; }
        public Action? OnUpdate { get; set; }
        public Action? OnDraw { get; set; }
        public Action? OnEnter { get; set; }
        public Action? OnExit { get; set; }
        public Action? OnDispose { get; set; }
        public void Enter()
        {
            EnterCount++;
            log?.Add(name + ".Enter");
            OnEnter?.Invoke();
            if (FailEnter) throw new InvalidOperationException("Falha simulada de ativação.");
        }
        public void Exit()
        {
            ExitCount++;
            log?.Add(name + ".Exit");
            OnExit?.Invoke();
            if (FailExit) throw new InvalidOperationException("Falha simulada de saída.");
        }
        public void Update(TimeSpan elapsed) { UpdateCount++; log?.Add(name + ".Update"); OnUpdate?.Invoke(); }
        public void Draw() { log?.Add(name + ".Draw"); OnDraw?.Invoke(); }
        public void Dispose() { DisposeCount++; log?.Add(name + ".Dispose"); OnDispose?.Invoke(); }
    }
}
