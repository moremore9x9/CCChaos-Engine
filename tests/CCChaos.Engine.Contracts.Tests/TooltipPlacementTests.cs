using CCChaos.Engine.UI;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Contracts.Tests;

public sealed class TooltipPlacementTests
{
    private static readonly Rectangle Screen = new(0, 0, 480, 270);

    [Fact]
    public void PlacesTheTooltipBelowAndToTheRightWhenItFits()
    {
        Rectangle bounds = TooltipPlacement.Calculate(
            new Point(100, 100), new Point(60, 20), Screen, new Point(8, 8));

        Assert.Equal(new Rectangle(108, 108, 60, 20), bounds);
    }

    [Fact]
    public void FlipsLeftNearTheRightEdge()
    {
        Rectangle bounds = TooltipPlacement.Calculate(
            new Point(450, 100), new Point(60, 20), Screen, new Point(8, 8));

        Assert.Equal(new Rectangle(382, 108, 60, 20), bounds);
    }

    [Fact]
    public void FlipsUpNearTheBottomEdge()
    {
        Rectangle bounds = TooltipPlacement.Calculate(
            new Point(100, 250), new Point(60, 20), Screen, new Point(8, 8));

        Assert.Equal(new Rectangle(108, 222, 60, 20), bounds);
    }

    [Fact]
    public void ClampsToTheScreenMarginWhenBothSidesOverflow()
    {
        Rectangle bounds = TooltipPlacement.Calculate(
            new Point(470, 260), new Point(60, 20), Screen, new Point(8, 8));

        Assert.Equal(new Rectangle(402, 232, 60, 20), bounds);
        Assert.True(bounds.Left >= TooltipPlacement.ScreenMargin);
        Assert.True(bounds.Top >= TooltipPlacement.ScreenMargin);
        Assert.True(bounds.Right <= Screen.Right - TooltipPlacement.ScreenMargin);
        Assert.True(bounds.Bottom <= Screen.Bottom - TooltipPlacement.ScreenMargin);
    }

    [Fact]
    public void ClampsAnOversizedTooltipToTheTopLeftMargin()
    {
        Rectangle bounds = TooltipPlacement.Calculate(
            new Point(470, 260), new Point(500, 300), Screen, new Point(8, 8));

        Assert.Equal(new Rectangle(4, 4, 500, 300), bounds);
    }

    [Fact]
    public void RespectsAnExplicitOffset()
    {
        Rectangle bounds = TooltipPlacement.Calculate(
            new Point(10, 10), new Point(20, 10), Screen, new Point(3, 4));

        Assert.Equal(new Rectangle(13, 14, 20, 10), bounds);
    }

    [Fact]
    public void RejectsNonPositiveDimensions()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            TooltipPlacement.Calculate(new Point(10, 10), new Point(0, 10), Screen, new Point(8, 8)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            TooltipPlacement.Calculate(new Point(10, 10), new Point(10, 0), Screen, new Point(8, 8)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            TooltipPlacement.Calculate(new Point(10, 10), new Point(10, 10), Rectangle.Empty, new Point(8, 8)));
    }

    [Fact]
    public void CalculateAboveCentersOnAnchorAndKeepsBarMargin()
    {
        var screen = new Rectangle(0, 0, 480, 270);
        var anchor = new Rectangle(100, 200, 20, 20);
        var bar = new Rectangle(80, 220, 360, 30);
        var size = new Point(60, 20);

        Rectangle bounds = TooltipPlacement.CalculateAbove(anchor, size, bar, screen);

        Assert.Equal(new Rectangle(80, 196, 60, 20), bounds);
    }

    [Fact]
    public void CalculateAboveClampsHorizontallyAndVerticallyToScreenMargins()
    {
        var screen = new Rectangle(0, 0, 480, 270);
        var anchor = new Rectangle(0, 10, 10, 10);
        var bar = new Rectangle(0, 14, 20, 10);
        var oversized = new Point(600, 60);

        Rectangle bounds = TooltipPlacement.CalculateAbove(anchor, oversized, bar, screen);

        Assert.Equal(TooltipPlacement.ScreenMargin, bounds.Left);
        Assert.Equal(TooltipPlacement.ScreenMargin, bounds.Top);
        Assert.Equal(600, bounds.Width);
        Assert.Equal(60, bounds.Height);
    }

    [Fact]
    public void CalculateAboveRejectsNonPositiveDimensions()
    {
        var validAnchor = new Rectangle(100, 240, 22, 22);
        var validBar = new Rectangle(93, 236, 294, 30);
        var validSize = new Point(50, 20);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            TooltipPlacement.CalculateAbove(validAnchor, new Point(0, 20), validBar, Screen));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            TooltipPlacement.CalculateAbove(validAnchor, new Point(50, 0), validBar, Screen));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            TooltipPlacement.CalculateAbove(validAnchor, validSize, Rectangle.Empty, Screen));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            TooltipPlacement.CalculateAbove(validAnchor, validSize, validBar, Rectangle.Empty));
    }
}
