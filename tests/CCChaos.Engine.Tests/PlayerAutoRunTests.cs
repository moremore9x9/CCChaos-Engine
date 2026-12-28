using CCChaos.Game;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class PlayerAutoRunTests
{
    [Theory]
    [InlineData(true, false, 1.5f)]
    [InlineData(true, true, 1f)]
    [InlineData(false, false, 1f)]
    [InlineData(false, true, 1.5f)]
    public void AutoRunInvertsSprintAndKeepsEnergyScaling(bool autoRun, bool sprintHeld, float multiplier)
    {
        float speed = DemoScene.CalculateMoveSpeed(90f, 1.5f, 0.5f, autoRun, sprintHeld);
        Assert.Equal(90f * multiplier * 0.5f, speed, 3);
    }
}
