using CCChaos.Engine.Rendering;
using CCChaos.Engine.UI;
using CCChaos.Game;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class TooltipPlacementLayoutTests
{
    private static readonly Rectangle Screen = new(0, 0, 480, 270);

    [Fact]
    public void CalculateAbovePlacesTooltipAboveBarWithMargin()
    {
        DemoHudLayout layout = DemoHudLayout.Create(new Point(480, 270));
        Rectangle slot = layout.HotbarLayout.GetBounds(5);
        var size = new Point(60, 20);

        Rectangle bounds = TooltipPlacement.CalculateAbove(slot, size, layout.HotbarBounds, Screen);

        Assert.Equal(size.X, bounds.Width);
        Assert.Equal(size.Y, bounds.Height);
        Assert.Equal(layout.HotbarBounds.Top - TooltipPlacement.ScreenMargin, bounds.Bottom);
        Assert.False(bounds.Intersects(layout.HotbarBounds));
        Assert.True(bounds.Left >= TooltipPlacement.ScreenMargin);
        Assert.True(bounds.Right <= Screen.Right - TooltipPlacement.ScreenMargin);
        Assert.True(bounds.Top >= TooltipPlacement.ScreenMargin);
    }

    [Fact]
    public void CalculateAboveClampsToScreenMarginsForFirstAndLastSlots()
    {
        DemoHudLayout layout = DemoHudLayout.Create(new Point(480, 270));
        var largeSize = new Point(150, 20);

        Rectangle firstBounds = TooltipPlacement.CalculateAbove(layout.HotbarLayout.GetBounds(0), largeSize, layout.HotbarBounds, Screen);
        Rectangle lastBounds = TooltipPlacement.CalculateAbove(layout.HotbarLayout.GetBounds(11), largeSize, layout.HotbarBounds, Screen);

        Assert.Equal(layout.HotbarBounds.Top - TooltipPlacement.ScreenMargin, firstBounds.Bottom);
        Assert.Equal(layout.HotbarBounds.Top - TooltipPlacement.ScreenMargin, lastBounds.Bottom);
        Assert.True(firstBounds.Left >= TooltipPlacement.ScreenMargin);
        Assert.True(firstBounds.Right <= Screen.Right - TooltipPlacement.ScreenMargin);
        Assert.True(lastBounds.Left >= TooltipPlacement.ScreenMargin);
        Assert.True(lastBounds.Right <= Screen.Right - TooltipPlacement.ScreenMargin);
        Assert.False(firstBounds.Intersects(layout.HotbarBounds));
        Assert.False(lastBounds.Intersects(layout.HotbarBounds));
    }

    [Fact]
    public void CalculateAboveClampsAtTheHighUiScaleLogicalViewport()
    {
        var screen = new Rectangle(0, 0, 320, 180);
        Point logicalSize = UiScaleTransform.FromPercent(150).GetLogicalSize(new Point(480, 270));
        DemoHudLayout layout = DemoHudLayout.Create(logicalSize,
            new[] { "WASD: mover", "E: menu", "F12: diagnósticos" }, 12, 7);
        var size = new Point(150, 20);

        Rectangle first = TooltipPlacement.CalculateAbove(layout.HotbarLayout.GetBounds(0), size,
            layout.HotbarBounds, screen);
        Rectangle last = TooltipPlacement.CalculateAbove(layout.HotbarLayout.GetBounds(11), size,
            layout.HotbarBounds, screen);

        Assert.Equal(layout.HotbarBounds.Top - TooltipPlacement.ScreenMargin, first.Bottom);
        Assert.Equal(first.Bottom, last.Bottom);
        Assert.True(screen.Contains(first));
        Assert.True(screen.Contains(last));
        Assert.False(first.Intersects(layout.HotbarBounds));
        Assert.False(last.Intersects(layout.HotbarBounds));
    }
}
