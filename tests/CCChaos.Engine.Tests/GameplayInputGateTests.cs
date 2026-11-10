using CCChaos.Engine.Input;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class GameplayInputGateTests
{
    [Fact]
    public void NormalGameplayAcceptsHeldActions()
    {
        var gate = new GameplayInputGate();
        Assert.True(gate.Update(modalActive: false, anyGameplayActionHeld: false));
        Assert.True(gate.Update(modalActive: false, anyGameplayActionHeld: true));
    }

    [Fact]
    public void ModalFocusConsumesTheClosingFrameAndWaitsForEveryHeldActionToRelease()
    {
        var gate = new GameplayInputGate();
        Assert.False(gate.Update(modalActive: true, anyGameplayActionHeld: true));
        Assert.False(gate.Update(modalActive: true, anyGameplayActionHeld: false));
        Assert.True(gate.WaitingForRelease);
        Assert.False(gate.Update(modalActive: false, anyGameplayActionHeld: true));
        Assert.False(gate.Update(modalActive: false, anyGameplayActionHeld: true));
        Assert.False(gate.Update(modalActive: false, anyGameplayActionHeld: false));
        Assert.False(gate.WaitingForRelease);
        Assert.True(gate.Update(modalActive: false, anyGameplayActionHeld: true));
    }

    [Fact]
    public void ReopeningWhileWaitingKeepsGameplayBlocked()
    {
        var gate = new GameplayInputGate();
        Assert.False(gate.Update(true, false));
        Assert.False(gate.Update(false, true));
        Assert.False(gate.Update(true, false));
        Assert.False(gate.Update(false, false));
        Assert.True(gate.Update(false, false));
    }

    [Fact]
    public void MouseActionIsConsumedByModalUiUntilTheButtonIsReleased()
    {
        var gate = new GameplayInputGate();

        Assert.False(gate.Update(modalActive: true, anyGameplayActionHeld: true));
        Assert.False(gate.Update(modalActive: false, anyGameplayActionHeld: true));
        Assert.False(gate.Update(modalActive: false, anyGameplayActionHeld: false));
        Assert.True(gate.Update(modalActive: false, anyGameplayActionHeld: false));
    }
}
