using CCChaos.Engine.Rendering;
using CCChaos.Game;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class DemoHotbarPlacementTests
{
    private static readonly DemoHudLayout Hud = DemoHudLayout.Create(new Point(480, 270));
    private static readonly Rectangle Base = Hud.HotbarBounds;

    [Fact]
    public void RaisesWhenThePlayerReachesTheBottomBarAndKeepsHysteresis()
    {
        Rectangle below = new(232, 219, 16, 16);
        Assert.Equal(235, below.Bottom);
        Assert.False(DemoHotbarPlacement.ShouldRaise(below, Base, lockToolbar: false, currentlyRaised: false));

        Rectangle touching = new(232, 220, 16, 16);
        Assert.Equal(Base.Top, touching.Bottom);
        Assert.True(DemoHotbarPlacement.ShouldRaise(touching, Base, lockToolbar: false, currentlyRaised: false));

        Rectangle nearBase = new(232, 218, 16, 16);
        Assert.Equal(Base.Top - 2, nearBase.Bottom);
        Assert.True(DemoHotbarPlacement.ShouldRaise(nearBase, Base, lockToolbar: false, currentlyRaised: true));

        Rectangle cleared = new(232, 217, 16, 16);
        Assert.Equal(Base.Top - 3, cleared.Bottom);
        Assert.False(DemoHotbarPlacement.ShouldRaise(cleared, Base, lockToolbar: false, currentlyRaised: true));
    }

    [Fact]
    public void LockToolbarNeverRaises()
    {
        Rectangle overlapping = new(232, 240, 16, 16);
        Assert.False(DemoHotbarPlacement.ShouldRaise(overlapping, Base, lockToolbar: true, currentlyRaised: false));
        Assert.False(DemoHotbarPlacement.ShouldRaise(overlapping, Base, lockToolbar: true, currentlyRaised: true));
    }

    [Fact]
    public void RaisedBoundsSitsAtTheTopOrBelowTheVisibleHeader()
    {
        Assert.Equal(new Rectangle(93, 4, 294, 30),
            DemoHotbarPlacement.RaisedBounds(Hud, hintsVisible: false, diagnosticsVisible: false));
        Assert.Equal(new Rectangle(93, 76, 294, 30),
            DemoHotbarPlacement.RaisedBounds(Hud, hintsVisible: true, diagnosticsVisible: false));
        Assert.Equal(new Rectangle(93, 105, 294, 30),
            DemoHotbarPlacement.RaisedBounds(Hud, hintsVisible: true, diagnosticsVisible: true));
    }

    [Fact]
    public void TopHudMovesBelowTheRaisedToolbarOnlyWhenItOccupiesTheTop()
    {
        Rectangle raised = new(93, 4, 294, 30);
        int offset = DemoHotbarPlacement.TopHudOffsetY(Hud, raised, hotbarRaised: true);
        Assert.Equal(17, offset);
        Rectangle card = Hud.GetHudCardBounds(82, 21, offset);
        Assert.Equal(new Rectangle(328, 38, 148, 48), card);
        Assert.True(raised.Bottom + DemoHudLayout.EdgeMargin <= card.Top);
        Assert.False(raised.Intersects(card));

        Assert.Equal(0, DemoHotbarPlacement.TopHudOffsetY(Hud, raised, hotbarRaised: false));
        Assert.Equal(0, DemoHotbarPlacement.TopHudOffsetY(Hud, new Rectangle(93, 76, 294, 30), hotbarRaised: true));
    }

    [Theory]
    [InlineData(75)]
    [InlineData(100)]
    [InlineData(125)]
    [InlineData(150)]
    public void RaisedBoundsFitsEveryHudStateAndScaleWithoutOverlap(int percent)
    {
        UiScaleTransform scale = UiScaleTransform.FromPercent(percent);
        Point logical = scale.GetLogicalSize(new Point(480, 270));
        DemoHudLayout layout = DemoHudLayout.Create(logical, ["WASD: mover", "E: menu", "F12: diagnósticos"], 12, 7);
        Rectangle card = layout.GetHudCardBounds(82, 21);
        foreach (bool hintsVisible in new[] { false, true })
        {
            foreach (bool diagnosticsVisible in new[] { false, true })
            {
                Rectangle raised = DemoHotbarPlacement.RaisedBounds(layout, hintsVisible, diagnosticsVisible);
                Assert.True(layout.LogicalBounds.Contains(raised));
                Assert.True(raised.Bottom <= layout.HotbarBounds.Top);
                if (hintsVisible)
                {
                    Assert.False(raised.Intersects(layout.HintStripBounds));
                    Assert.False(raised.Intersects(layout.GetHeaderBounds(diagnosticsVisible)));
                    Assert.False(raised.Intersects(card));
                }
                else
                {
                    Assert.Equal(layout.LogicalBounds.Top + DemoHudLayout.EdgeMargin, raised.Top);
                    int offset = DemoHotbarPlacement.TopHudOffsetY(layout, raised, hotbarRaised: true);
                    Rectangle shiftedCard = layout.GetHudCardBounds(82, 21, offset);
                    Assert.True(offset > 0);
                    Assert.True(layout.LogicalBounds.Contains(shiftedCard));
                    Assert.False(raised.Intersects(shiftedCard));
                    Assert.False(shiftedCard.Intersects(layout.PlayerEnergyBounds));
                    Assert.False(shiftedCard.Intersects(layout.PlayerHealthBounds));
                    Assert.True(raised.Bottom + DemoHudLayout.EdgeMargin <= shiftedCard.Top);
                }
                Assert.True(raised.Left == layout.HotbarBounds.Left && raised.Width == layout.HotbarBounds.Width);
            }
        }
    }

    [Fact]
    public void LockedToolbarFadesOnlyWhileBehindThePlayer()
    {
        Rectangle uncovered = new(232, 100, 16, 16);
        Assert.Equal(1f, DemoHotbarPlacement.Opacity(uncovered, Base, lockToolbar: true));

        Rectangle covering = new(232, 240, 16, 16);
        Assert.Equal(DemoHotbarPlacement.LockedMinimumOpacity,
            DemoHotbarPlacement.Opacity(covering, Base, lockToolbar: true), 3);

        Rectangle partial = new(232, 232, 16, 16);
        float partialOpacity = DemoHotbarPlacement.Opacity(partial, Base, lockToolbar: true);
        Assert.InRange(partialOpacity, DemoHotbarPlacement.LockedMinimumOpacity, 1f);
        Assert.True(partialOpacity > DemoHotbarPlacement.LockedMinimumOpacity);

        Rectangle beside = new(0, 240, 16, 16);
        Assert.Equal(1f, DemoHotbarPlacement.Opacity(beside, Base, lockToolbar: true));

        Assert.Equal(1f, DemoHotbarPlacement.Opacity(covering, Base, lockToolbar: false));
    }
}
