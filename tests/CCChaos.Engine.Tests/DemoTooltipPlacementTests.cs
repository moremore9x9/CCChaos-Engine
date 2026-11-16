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
}
