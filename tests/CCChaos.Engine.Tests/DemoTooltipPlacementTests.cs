using CCChaos.Engine.Rendering;
using CCChaos.Game;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class DemoTooltipPlacementTests
{
    private static readonly Rectangle Screen = new(0, 0, 480, 270);

    [Fact]
    public void PlacesTheTooltipBelowAndToTheRightWhenItFits()
    {
        Rectangle bounds = DemoTooltipPlacement.Calculate(
            new Point(100, 100), new Point(60, 20), Screen, new Point(8, 8));

        Assert.Equal(new Rectangle(108, 108, 60, 20), bounds);
    }

    [Fact]
    public void FlipsLeftNearTheRightEdge()
    {
        Rectangle bounds = DemoTooltipPlacement.Calculate(
            new Point(450, 100), new Point(60, 20), Screen, new Point(8, 8));

        Assert.Equal(new Rectangle(382, 108, 60, 20), bounds);
    }

    [Fact]
    public void FlipsUpNearTheBottomEdge()
    {
        Rectangle bounds = DemoTooltipPlacement.Calculate(
            new Point(100, 250), new Point(60, 20), Screen, new Point(8, 8));

        Assert.Equal(new Rectangle(108, 222, 60, 20), bounds);
    }

    [Fact]
    public void ClampsToTheScreenMarginWhenBothSidesOverflow()
    {
        Rectangle bounds = DemoTooltipPlacement.Calculate(
            new Point(470, 260), new Point(60, 20), Screen, new Point(8, 8));

        Assert.Equal(new Rectangle(402, 232, 60, 20), bounds);
        Assert.True(bounds.Left >= DemoTooltipPlacement.ScreenMargin);
        Assert.True(bounds.Top >= DemoTooltipPlacement.ScreenMargin);
        Assert.True(bounds.Right <= Screen.Right - DemoTooltipPlacement.ScreenMargin);
        Assert.True(bounds.Bottom <= Screen.Bottom - DemoTooltipPlacement.ScreenMargin);
    }

    [Fact]
    public void ClampsAnOversizedTooltipToTheTopLeftMargin()
    {
        Rectangle bounds = DemoTooltipPlacement.Calculate(
            new Point(470, 260), new Point(500, 300), Screen, new Point(8, 8));

        Assert.Equal(new Rectangle(4, 4, 500, 300), bounds);
    }

    [Fact]
    public void RespectsAnExplicitOffset()
    {
        Rectangle bounds = DemoTooltipPlacement.Calculate(
            new Point(10, 10), new Point(20, 10), Screen, new Point(3, 4));

        Assert.Equal(new Rectangle(13, 14, 20, 10), bounds);
    }

    [Fact]
    public void RejectsNonPositiveDimensions()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            DemoTooltipPlacement.Calculate(new Point(10, 10), new Point(0, 10), Screen, new Point(8, 8)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            DemoTooltipPlacement.Calculate(new Point(10, 10), new Point(10, 0), Screen, new Point(8, 8)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            DemoTooltipPlacement.Calculate(new Point(10, 10), new Point(10, 10), Rectangle.Empty, new Point(8, 8)));
    }

    [Fact]
    public void CalculateAbovePlacesTooltipAboveBarWithMargin()
    {
        DemoHudLayout layout = DemoHudLayout.Create(new Point(480, 270));
        Rectangle slot = layout.HotbarLayout.GetBounds(5);
        var size = new Point(60, 20);

        Rectangle bounds = DemoTooltipPlacement.CalculateAbove(slot, size, layout.HotbarBounds, Screen);

        Assert.Equal(size.X, bounds.Width);
        Assert.Equal(size.Y, bounds.Height);
        Assert.Equal(layout.HotbarBounds.Top - DemoTooltipPlacement.ScreenMargin, bounds.Bottom);
        Assert.False(bounds.Intersects(layout.HotbarBounds));
        Assert.True(bounds.Left >= DemoTooltipPlacement.ScreenMargin);
        Assert.True(bounds.Right <= Screen.Right - DemoTooltipPlacement.ScreenMargin);
        Assert.True(bounds.Top >= DemoTooltipPlacement.ScreenMargin);
    }

    [Fact]
    public void CalculateAboveClampsToScreenMarginsForFirstAndLastSlots()
    {
        DemoHudLayout layout = DemoHudLayout.Create(new Point(480, 270));
        var largeSize = new Point(150, 20);

        Rectangle firstBounds = DemoTooltipPlacement.CalculateAbove(layout.HotbarLayout.GetBounds(0), largeSize, layout.HotbarBounds, Screen);
        Rectangle lastBounds = DemoTooltipPlacement.CalculateAbove(layout.HotbarLayout.GetBounds(11), largeSize, layout.HotbarBounds, Screen);

        Assert.Equal(layout.HotbarBounds.Top - DemoTooltipPlacement.ScreenMargin, firstBounds.Bottom);
        Assert.Equal(layout.HotbarBounds.Top - DemoTooltipPlacement.ScreenMargin, lastBounds.Bottom);
        Assert.True(firstBounds.Left >= DemoTooltipPlacement.ScreenMargin);
        Assert.True(firstBounds.Right <= Screen.Right - DemoTooltipPlacement.ScreenMargin);
        Assert.True(lastBounds.Left >= DemoTooltipPlacement.ScreenMargin);
        Assert.True(lastBounds.Right <= Screen.Right - DemoTooltipPlacement.ScreenMargin);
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

        Rectangle first = DemoTooltipPlacement.CalculateAbove(layout.HotbarLayout.GetBounds(0), size,
            layout.HotbarBounds, screen);
        Rectangle last = DemoTooltipPlacement.CalculateAbove(layout.HotbarLayout.GetBounds(11), size,
            layout.HotbarBounds, screen);

        Assert.Equal(layout.HotbarBounds.Top - DemoTooltipPlacement.ScreenMargin, first.Bottom);
        Assert.Equal(first.Bottom, last.Bottom);
        Assert.True(screen.Contains(first));
        Assert.True(screen.Contains(last));
        Assert.False(first.Intersects(layout.HotbarBounds));
        Assert.False(last.Intersects(layout.HotbarBounds));
    }

    [Fact]
    public void CalculateAboveRejectsNonPositiveDimensions()
    {
        var validAnchor = new Rectangle(100, 240, 22, 22);
        var validBar = new Rectangle(93, 236, 294, 30);
        var validSize = new Point(50, 20);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            DemoTooltipPlacement.CalculateAbove(validAnchor, new Point(0, 20), validBar, Screen));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            DemoTooltipPlacement.CalculateAbove(validAnchor, new Point(50, 0), validBar, Screen));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            DemoTooltipPlacement.CalculateAbove(validAnchor, validSize, Rectangle.Empty, Screen));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            DemoTooltipPlacement.CalculateAbove(validAnchor, validSize, validBar, Rectangle.Empty));
    }
}
