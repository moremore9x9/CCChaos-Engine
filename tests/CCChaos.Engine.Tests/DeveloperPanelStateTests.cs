using CCChaos.Engine.Entities;
using CCChaos.Engine.Simulation;
using CCChaos.Game;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class DeveloperPanelStateTests
{
    [Fact]
    public void OpenGateRequiresEnabledPlayableUnmodalSession()
    {
        Assert.True(DeveloperPanelState.CanOpen(true, true, true, false, false, false, false, true));
        Assert.False(DeveloperPanelState.CanOpen(false, true, true, false, false, false, false, true));
        Assert.False(DeveloperPanelState.CanOpen(true, false, true, false, false, false, false, true));
        Assert.False(DeveloperPanelState.CanOpen(true, true, true, true, false, false, false, true));
        Assert.False(DeveloperPanelState.CanOpen(true, true, true, false, true, false, false, true));
        Assert.False(DeveloperPanelState.CanOpen(true, true, true, false, false, true, false, true));
        Assert.False(DeveloperPanelState.CanOpen(true, true, true, false, false, false, true, true));
        Assert.False(DeveloperPanelState.CanOpen(true, true, true, false, false, false, false, false));
    }

    [Fact]
    public void DayBatchAdvancesOneBoundaryAndCanCancelTheRemainder()
    {
        var state = new DeveloperPanelState();
        state.Open();

        Assert.True(state.StartAdvance(3));
        Assert.False(state.StartAdvance(1));
        state.CompleteDay();
        Assert.Equal(2, state.PendingDays);
        Assert.Equal(1, state.CompletedDays);

        state.CancelAdvance();
        Assert.Equal(0, state.PendingDays);
        Assert.Equal(0, state.RequestedDays);
    }

    [Fact]
    public void SnapshotHistoryIsSessionBoundHashedAndLimitedToSeven()
    {
        var history = new DeveloperSnapshotHistory();
        Guid session = Guid.NewGuid();
        for (int index = 0; index < 9; index++) history.Add(CreateSnapshot(session, index));

        Assert.Equal(7, history.Count);
        Assert.True(history.Latest!.Validate(session, "profile-test"));
        Assert.False(history.Latest.Validate(Guid.NewGuid(), "profile-test"));
        Assert.False(history.Latest.Validate(session, "other-profile"));
        Assert.Equal(history.Latest.Hash, history.Latest.ComputeHash());
    }

    [Fact]
    public void FocusRevealsVisibleWindowAndScrollClampsWithinControls()
    {
        var state = new DeveloperPanelState();
        state.Open();

        state.SetFocusedControl(4, 10, 3);
        Assert.Equal(4, state.FocusedControl);
        Assert.Equal(2, state.ScrollOffset);

        state.SetFocusedControl(1, 10, 3);
        Assert.Equal(1, state.ScrollOffset);

        state.MoveFocus(-1, 10, 3);
        Assert.Equal(0, state.FocusedControl);
        Assert.Equal(0, state.ScrollOffset);

        state.MoveScroll(1, 10, 3);
        Assert.Equal(0, state.ScrollOffset);

        state.SetFocusedControl(-1, 10, 3);
        state.MoveScroll(1, 10, 3);
        Assert.Equal(1, state.ScrollOffset);
        for (int step = 0; step < 10; step++) state.MoveScroll(1, 10, 3);
        Assert.Equal(7, state.ScrollOffset);
        state.MoveScroll(-1, 10, 3);
        Assert.Equal(6, state.ScrollOffset);
    }

    [Fact]
    public void SelectingPageResetsFocusAndScrollAndInvalidInputIsRejected()
    {
        var state = new DeveloperPanelState();
        state.Open();
        state.SetFocusedControl(4, 10, 3);
        state.SelectPage(DeveloperPanelPage.Time);

        Assert.Equal(DeveloperPanelPage.Time, state.Page);
        Assert.Equal(-1, state.FocusedControl);
        Assert.Equal(0, state.ScrollOffset);

        Assert.Throws<ArgumentOutOfRangeException>(() => state.SetFocusedControl(10, 10, 3));
        Assert.Throws<ArgumentOutOfRangeException>(() => state.SetFocusedControl(-2, 10, 3));
        Assert.Throws<ArgumentOutOfRangeException>(() => state.SetFocusedControl(0, -1, 3));
        Assert.Throws<ArgumentOutOfRangeException>(() => state.SetFocusedControl(-1, 10, 0));
        state.MoveFocus(1, 0, 3);
        Assert.Equal(-1, state.FocusedControl);
    }

    [Fact]
    public void SnapshotCopiesSerializableNpcNavigationAndScheduleRuntime()
    {
        Guid session = Guid.NewGuid();
        var state = new DemoSaveData
        {
            AreaId = "farm",
            Player = new EntityState("player", 0, 0),
            Npcs = [new DemoNpc.State(new EntityState("neighbor", 16, 32), 2)],
            Audio = new DemoAudioSettings { MusicVolume = .5f, EffectsVolume = .5f, Muted = false },
        };
        var npc = new NpcRuntimeState(1, "neighbor", "farm", new NpcPointState(1, 0), 50,
            new NpcPatrolRuntimeState(1, null, 8, 16, 0, true, true, null, false, null, 0),
            new NpcScheduleRuntimeState(1, 2, 0, 1), null, null, null, null, false);

        NpcRuntimeState[] runtimeStates = [npc];
        DeveloperSnapshot snapshot = DeveloperSnapshot.Create(session, "profile-test", state, runtimeStates,
            new SimulationClockState(10, 0, DemoSaveData.SimulationRateNumerator,
                DemoSaveData.SimulationRateDenominator), 0, 1, false, false, false);

        state.Npcs[0] = new DemoNpc.State(new EntityState("neighbor", 80, 96), 9);
        runtimeStates[0] = npc with { Facing = new NpcPointState(0, 1) };
        DemoSaveData exposedState = snapshot.State;
        exposedState.Npcs[0] = new DemoNpc.State(new EntityState("neighbor", 112, 128), 4);
        NpcRuntimeState[] exposedRuntime = snapshot.NpcRuntimeStates;
        exposedRuntime[0] = npc with { Facing = new NpcPointState(-1, 0) };

        Assert.True(snapshot.Validate(session, "profile-test"));
        Assert.Equal(new NpcPointState(1, 0), snapshot.NpcRuntimeStates[0].Facing);
        Assert.Equal(8, snapshot.NpcRuntimeStates[0].Navigation.AlignmentTargetX);
        Assert.Equal(0, snapshot.NpcRuntimeStates[0].Schedule!.AppliedIndex);
        Assert.Equal(new EntityState("neighbor", 16, 32), snapshot.State.Npcs[0].Entity);
    }

    [Fact]
    public void MissingOptionalTransitionSnapshotDoesNotBlockMandatoryCollapse()
    {
        int captures = 0;
        DeveloperTransitionSnapshotAttempt disabled = DemoGame.CaptureDeveloperTransitionSnapshot(
            enabled: false, () => { captures++; return CreateSnapshot(Guid.NewGuid(), 1); });
        Assert.Equal(0, captures);
        Assert.False(disabled.Captured);
        Assert.Null(disabled.Failure);
        Assert.False(disabled.BlocksTransition(voluntarySleep: false));
        Assert.False(disabled.BlocksTransition(voluntarySleep: true));

        DeveloperTransitionSnapshotAttempt failed = DemoGame.CaptureDeveloperTransitionSnapshot(
            enabled: true, () =>
            {
                captures++;
                throw new InvalidDataException("Energia salva no limiar de colapso ou abaixo dele.");
            });
        Assert.Equal(1, captures);
        Assert.False(failed.Captured);
        Assert.Null(failed.Snapshot);
        Assert.Equal("Energia salva no limiar de colapso ou abaixo dele.", failed.Failure);
        Assert.False(failed.BlocksTransition(voluntarySleep: false));
        Assert.True(failed.BlocksTransition(voluntarySleep: true));
    }

    [Fact]
    public void ValidTransitionSnapshotIsPreservedAndUnexpectedFailuresPropagate()
    {
        DeveloperSnapshot expected = CreateSnapshot(Guid.NewGuid(), 12);
        DeveloperTransitionSnapshotAttempt captured = DemoGame.CaptureDeveloperTransitionSnapshot(
            enabled: true, () => expected);

        Assert.True(captured.Captured);
        Assert.Same(expected, captured.Snapshot);
        Assert.Null(captured.Failure);
        Assert.False(captured.BlocksTransition(voluntarySleep: false));
        Assert.False(captured.BlocksTransition(voluntarySleep: true));

        Assert.Throws<NullReferenceException>(() => DemoGame.CaptureDeveloperTransitionSnapshot(
            enabled: true, () => throw new NullReferenceException("erro inesperado")));
    }

    private static DeveloperSnapshot CreateSnapshot(Guid session, int tick) =>
        DeveloperSnapshot.Create(session, "profile-test", new DemoSaveData
        {
            AreaId = "farm",
            Player = new EntityState("player", 0, 0),
            Npcs = [],
            Audio = new DemoAudioSettings { MusicVolume = .5f, EffectsVolume = .5f, Muted = false },
        }, [],
        new SimulationClockState(tick, 0, DemoSaveData.SimulationRateNumerator,
            DemoSaveData.SimulationRateDenominator), 0, 1, false, false, false);
}
