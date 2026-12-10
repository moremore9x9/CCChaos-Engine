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
