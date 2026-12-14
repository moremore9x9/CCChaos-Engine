using CCChaos.Game;
using CCChaos.Game.Farming;
using CCChaos.Game.Tools;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class ToolActionStateTests
{
    [Fact]
    public void HeavyToolHasOneImpactAtTheActiveWindowAndEndsAfter475Ms()
    {
        var action = new ToolActionState();
        var facing = new Point(0, 1);

        Assert.True(action.Begin(FarmingItemIds.Axe, facing, new Point(4, 5), exhausted: false));
        Assert.False(action.Begin(FarmingItemIds.Axe, facing, new Point(4, 5), exhausted: false));

        ToolActionAdvance before = action.Advance(TimeSpan.FromMilliseconds(229));
        Assert.False(before.Impact);
        Assert.Equal(CCChaos.Engine.Combat.AttackPhase.Preparation, before.Phase);

        ToolActionAdvance impact = action.Advance(TimeSpan.FromMilliseconds(1));
        Assert.True(impact.Impact);
        Assert.Equal(CCChaos.Engine.Combat.AttackPhase.Active, impact.Phase);

        ToolActionAdvance recovery = action.Advance(TimeSpan.FromMilliseconds(40));
        Assert.False(recovery.Impact);
        Assert.Equal(CCChaos.Engine.Combat.AttackPhase.Recovery, recovery.Phase);

        ToolActionAdvance completed = action.Advance(TimeSpan.FromMilliseconds(205));
        Assert.True(completed.Completed);
        Assert.False(completed.Impact);
        Assert.False(action.IsActive);
    }

    [Fact]
    public void WateringCanUsesTheLongerCadenceAndExhaustionScalesIt()
    {
        var normal = new ToolActionState();
        var exhausted = new ToolActionState();
        var facing = new Point(1, 0);

        Assert.True(normal.Begin(FarmingItemIds.WateringCan, facing, null, exhausted: false));
        Assert.True(exhausted.Begin(FarmingItemIds.WateringCan, facing, null, exhausted: true));

        ToolActionAdvance normalImpact = normal.Advance(TimeSpan.FromMilliseconds(175));
        ToolActionAdvance exhaustedBefore = exhausted.Advance(TimeSpan.FromMilliseconds(262));
        ToolActionAdvance exhaustedImpact = exhausted.Advance(TimeSpan.FromMilliseconds(1));

        Assert.True(normalImpact.Impact);
        Assert.False(exhaustedBefore.Impact);
        Assert.True(exhaustedImpact.Impact);
    }

    [Fact]
    public void ActiveWindowEmitsOnlyOneImpactAcrossMultipleUpdates()
    {
        var action = new ToolActionState();
        Assert.True(action.Begin(FarmingItemIds.Axe, new Point(0, 1), new Point(4, 5), false));

        ToolActionAdvance firstActive = action.Advance(TimeSpan.FromMilliseconds(230));
        ToolActionAdvance secondActive = action.Advance(TimeSpan.FromMilliseconds(10));
        ToolActionAdvance thirdActive = action.Advance(TimeSpan.FromMilliseconds(10));

        Assert.True(firstActive.Impact);
        Assert.False(secondActive.Impact);
        Assert.False(thirdActive.Impact);
    }

    [Fact]
    public void CancellingBeforeImpactDoesNotEmitAnImpact()
    {
        var action = new ToolActionState();
        Assert.True(action.Begin(FarmingItemIds.Hoe, new Point(0, 1), new Point(2, 3), false));

        action.Cancel();
        ToolActionAdvance advance = action.Advance(TimeSpan.FromSeconds(1));

        Assert.False(advance.Impact);
        Assert.False(advance.Completed);
        Assert.False(action.IsActive);
    }

    [Theory]
    [InlineData(FarmingItemIds.Axe, true, 2f)]
    [InlineData(FarmingItemIds.Axe, false, 1f)]
    [InlineData(FarmingItemIds.Pickaxe, true, 2f)]
    [InlineData(FarmingItemIds.Pickaxe, false, 1f)]
    [InlineData(FarmingItemIds.Hoe, true, 2f)]
    [InlineData(FarmingItemIds.Hoe, false, 2f)]
    [InlineData(FarmingItemIds.WateringCan, true, 2f)]
    [InlineData(FarmingItemIds.WateringCan, false, 0f)]
    [InlineData(FarmingItemIds.CropASeed, true, 0f)]
    public void EnergyCostsFollowTheLevelZeroPolicy(string itemId, bool succeeded, float expected)
    {
        Assert.Equal(expected, ToolActionState.EnergyCost(itemId, succeeded));
    }
}
