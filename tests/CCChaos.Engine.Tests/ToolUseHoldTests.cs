using CCChaos.Engine.Combat;
using CCChaos.Game;
using CCChaos.Game.Farming;
using CCChaos.Game.Tools;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class ToolUseHoldTests
{
    [Fact]
    public void ArmedHoldNeedsRepeatableImpactAndAvailableMouseTarget()
    {
        var hold = new ToolUseHold();
        Assert.False(hold.WantsRepeat(toolActive: false, pointerBlocked: false,
            mouseTargetAvailable: true, directionTargetAvailable: true));

        hold.Arm(FarmingItemIds.Axe, usesMouse: true);
        Assert.False(hold.WantsRepeat(false, false, true, true));

        hold.MarkImpact(true);
        Assert.True(hold.WantsRepeat(false, false, true, false));
        Assert.False(hold.WantsRepeat(false, true, true, true));
        Assert.False(hold.WantsRepeat(false, false, false, true));
        Assert.False(hold.WantsRepeat(true, false, true, true));
    }

    [Fact]
    public void KeyboardHoldUsesDirectionalTargetAndIgnoresPointerBlock()
    {
        var hold = new ToolUseHold();
        hold.Arm(FarmingItemIds.Axe, usesMouse: false);
        hold.MarkImpact(true);

        Assert.True(hold.WantsRepeat(false, pointerBlocked: true,
            mouseTargetAvailable: false, directionTargetAvailable: true));
        Assert.False(hold.WantsRepeat(false, true, true, directionTargetAvailable: false));
    }

    [Fact]
    public void ReleaseSelectionChangeAndResetDisarmTheHold()
    {
        var hold = new ToolUseHold();
        hold.Arm(FarmingItemIds.Axe, usesMouse: true);
        hold.MarkImpact(true);
        hold.Observe(held: true, FarmingItemIds.Axe);
        Assert.True(hold.WantsRepeat(false, false, true, true));

        hold.Observe(held: true, FarmingItemIds.Pickaxe);
        Assert.False(hold.IsArmed);
        Assert.False(hold.WantsRepeat(false, false, true, true));

        hold.Arm(FarmingItemIds.Axe, usesMouse: true);
        hold.MarkImpact(true);
        hold.Observe(held: false, FarmingItemIds.Axe);
        Assert.False(hold.IsArmed);
        hold.Observe(held: true, FarmingItemIds.Axe);
        Assert.False(hold.IsArmed);

        hold.Arm(FarmingItemIds.Axe, usesMouse: true);
        hold.MarkImpact(true);
        hold.Reset();
        Assert.False(hold.WantsRepeat(false, false, true, true));
    }

    [Fact]
    public void NewSwingClearsRepeatableUntilItsOwnImpact()
    {
        var hold = new ToolUseHold();
        hold.Arm(FarmingItemIds.Axe, usesMouse: true);
        hold.MarkImpact(true);
        hold.Arm(FarmingItemIds.Axe, usesMouse: true);

        Assert.False(hold.WantsRepeat(false, false, true, true));
        hold.MarkImpact(false);
        Assert.False(hold.WantsRepeat(false, false, true, true));
    }

    [Fact]
    public void HeldInputStartsNextSwingAfterCompletionOnlyWhenImpactWasRepeatable()
    {
        var action = new ToolActionState();
        var hold = new ToolUseHold();
        var facing = new Point(0, 1);
        var target = new Point(4, 5);
        hold.Arm(FarmingItemIds.Axe, usesMouse: false);
        Assert.True(action.Begin(FarmingItemIds.Axe, facing, target, exhausted: false));

        ToolActionAdvance firstImpact = action.Advance(TimeSpan.FromMilliseconds(230));
        Assert.True(firstImpact.Impact);
        hold.MarkImpact(true);
        ToolActionAdvance firstRecovery = action.Advance(TimeSpan.FromMilliseconds(40));
        Assert.Equal(AttackPhase.Recovery, firstRecovery.Phase);
        ToolActionAdvance firstCompleted = action.Advance(TimeSpan.FromMilliseconds(205));
        Assert.True(firstCompleted.Completed);
        Assert.True(hold.WantsRepeat(action.IsActive, false, false, true));

        Assert.True(action.Begin(FarmingItemIds.Axe, facing, target, exhausted: false));
        hold.Arm(FarmingItemIds.Axe, usesMouse: false);
        ToolActionAdvance secondImpact = action.Advance(TimeSpan.FromMilliseconds(230));
        Assert.True(secondImpact.Impact);
        hold.MarkImpact(false);
        ToolActionAdvance secondCompleted = action.Advance(TimeSpan.FromMilliseconds(245));
        Assert.True(secondCompleted.Completed);
        Assert.False(hold.WantsRepeat(action.IsActive, false, false, true));
    }
}
