using CCChaos.Engine.Rendering;
using CCChaos.Engine.UI;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class SlotGridLayoutTests
{
    private static SlotGridLayout MultiRowLayout() => new(
        origin: new Point(10, 20),
        slotSize: new Point(10, 8),
        gap: 2,
        columns: 2,
        count: 3);

    [Fact]
    public void EmptyLayoutHasNoRowsOrSlots()
    {
        var layout = new SlotGridLayout(Point.Zero, new Point(10, 10), gap: 2, columns: 3, count: 0);

        Assert.True(layout.IsEmpty);
        Assert.Equal(0, layout.Rows);
        Assert.False(layout.TryGetBounds(0, out Rectangle bounds));
        Assert.Equal(Rectangle.Empty, bounds);
        Assert.False(layout.TryHitTest(Point.Zero, out int index));
        Assert.Equal(-1, index);
        Assert.Throws<ArgumentOutOfRangeException>(() => layout.GetBounds(0));
    }

    [Fact]
    public void EmptyLayoutHasEmptyBounds()
    {
        var layout = new SlotGridLayout(new Point(7, 9), new Point(10, 10), gap: 2, columns: 3, count: 0);

        Assert.Equal(Rectangle.Empty, layout.Bounds);
    }

    [Fact]
    public void BoundsCoverEverySlotAndTheGapsBetweenThem()
    {
        SlotGridLayout layout = MultiRowLayout();

        Assert.Equal(new Rectangle(10, 20, 22, 18), layout.Bounds);
        for (int index = 0; index < layout.Count; index++)
        {
            Assert.True(layout.Bounds.Contains(layout.GetBounds(index)));
        }
    }

    [Fact]
    public void SingleSlotBoundsEqualTheSlotRectangle()
    {
        var layout = new SlotGridLayout(new Point(4, 5), new Point(10, 8), gap: 0, columns: 1, count: 1);

        Assert.Equal(layout.GetBounds(0), layout.Bounds);
    }

    [Fact]
    public void SingleSlotUsesInclusiveLeftTopAndExclusiveRightBottom()
    {
        var layout = new SlotGridLayout(new Point(4, 5), new Point(10, 8), gap: 0, columns: 1, count: 1);

        Assert.Equal(1, layout.Rows);
        Assert.Equal(new Rectangle(4, 5, 10, 8), layout.GetBounds(0));
        Assert.True(layout.TryGetBounds(0, out Rectangle bounds));
        Assert.Equal(new Rectangle(4, 5, 10, 8), bounds);

        Assert.True(layout.TryHitTest(new Point(4, 5), out int index));
        Assert.Equal(0, index);
        Assert.True(layout.TryHitTest(new Point(13, 12), out index));
        Assert.Equal(0, index);
        Assert.False(layout.TryHitTest(new Point(14, 12), out index));
        Assert.False(layout.TryHitTest(new Point(13, 13), out index));
        Assert.False(layout.TryHitTest(new Point(3, 5), out index));
        Assert.False(layout.TryHitTest(new Point(4, 4), out index));

        Assert.False(layout.TryGetBounds(-1, out _));
        Assert.False(layout.TryGetBounds(1, out _));
        Assert.Throws<ArgumentOutOfRangeException>(() => layout.GetBounds(1));
    }

    [Fact]
    public void MultiRowBoundsAndHitTestingRespectGapsAndPartialLastRow()
    {
        SlotGridLayout layout = MultiRowLayout();

        Assert.Equal(2, layout.Rows);
        Assert.Equal(new Rectangle(10, 20, 10, 8), layout.GetBounds(0));
        Assert.Equal(new Rectangle(22, 20, 10, 8), layout.GetBounds(1));
        Assert.Equal(new Rectangle(10, 30, 10, 8), layout.GetBounds(2));
        Assert.False(layout.TryGetBounds(3, out _));

        Assert.True(layout.TryHitTest(new Point(10, 20), out int index));
        Assert.Equal(0, index);
        Assert.True(layout.TryHitTest(new Point(19, 27), out index));
        Assert.Equal(0, index);
        Assert.False(layout.TryHitTest(new Point(20, 20), out index));
        Assert.False(layout.TryHitTest(new Point(21, 20), out index));
        Assert.True(layout.TryHitTest(new Point(22, 20), out index));
        Assert.Equal(1, index);
        Assert.False(layout.TryHitTest(new Point(32, 20), out index));
        Assert.False(layout.TryHitTest(new Point(10, 28), out index));
        Assert.True(layout.TryHitTest(new Point(10, 30), out index));
        Assert.Equal(2, index);
        Assert.False(layout.TryHitTest(new Point(10, 38), out index));
        Assert.False(layout.TryHitTest(new Point(22, 30), out index));
        Assert.False(layout.TryHitTest(new Point(9, 20), out index));
        Assert.False(layout.TryHitTest(new Point(10, 19), out index));
    }

    [Fact]
    public void HitTestReturnsNegativeOneWhenNoSlotIsHit()
    {
        SlotGridLayout layout = MultiRowLayout();

        Assert.Equal(0, layout.HitTest(new Point(10, 20)));
        Assert.Equal(-1, layout.HitTest(new Point(20, 20)));
        Assert.Equal(-1, layout.HitTest(new Point(22, 30)));
        Assert.Equal(-1, layout.HitTest(new Point(9, 20)));
    }

    [Fact]
    public void ZeroGapMakesAdjacentBoundaryBelongToNextSlot()
    {
        var layout = new SlotGridLayout(Point.Zero, new Point(10, 10), gap: 0, columns: 2, count: 4);

        Assert.True(layout.TryHitTest(new Point(10, 5), out int index));
        Assert.Equal(1, index);
        Assert.False(layout.TryHitTest(new Point(20, 5), out index));
        Assert.True(layout.TryHitTest(new Point(5, 10), out index));
        Assert.Equal(2, index);
        Assert.True(layout.TryHitTest(new Point(10, 10), out index));
        Assert.Equal(3, index);
        Assert.False(layout.TryHitTest(new Point(20, 20), out index));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-1, 1)]
    [InlineData(1, 0)]
    [InlineData(1, -1)]
    public void RejectsNonPositiveSlotDimensions(int width, int height)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SlotGridLayout(
            Point.Zero, new Point(width, height), gap: 0, columns: 1, count: 1));
    }

    [Fact]
    public void RejectsNegativeGapZeroColumnsAndNegativeCount()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SlotGridLayout(
            Point.Zero, new Point(1, 1), gap: -1, columns: 1, count: 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SlotGridLayout(
            Point.Zero, new Point(1, 1), gap: 0, columns: 0, count: 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SlotGridLayout(
            Point.Zero, new Point(1, 1), gap: 0, columns: 1, count: -1));
    }

    [Fact]
    public void RejectsLayoutsThatExceedRectangleCoordinates()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SlotGridLayout(
            Point.Zero, new Point(int.MaxValue, 1), gap: 1, columns: 1, count: 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SlotGridLayout(
            new Point(int.MaxValue, 0), new Point(1, 1), gap: 0, columns: 1, count: 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SlotGridLayout(
            Point.Zero, new Point(int.MaxValue, 1), gap: 0, columns: 2, count: 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SlotGridLayout(
            Point.Zero, new Point(1, int.MaxValue), gap: 0, columns: 1, count: 2));
    }

    [Fact]
    public void NegativeOriginIsAllowedWhenTheGridFits()
    {
        var layout = new SlotGridLayout(new Point(-5, -3), new Point(2, 2), gap: 0, columns: 1, count: 1);

        Assert.Equal(new Rectangle(-5, -3, 2, 2), layout.GetBounds(0));
        Assert.True(layout.TryHitTest(new Point(-5, -3), out int index));
        Assert.Equal(0, index);
    }

    [Fact]
    public void IntegerPresentationConvertsPointerBeforeHitTestingAndRejectsLetterbox()
    {
        var slots = new SlotGridLayout(new Point(10, 20), new Point(20, 20), gap: 2, columns: 2, count: 3);
        PresentationLayout presentation = PresentationLayout.Calculate(
            new Point(480, 270), new DisplayMetrics(960, 600), ScalingMode.Integer);

        Assert.Equal(new Rectangle(0, 30, 960, 540), presentation.Destination);
        Assert.True(TryHitFromWindow(slots, presentation, new Vector2(40, 90), new Point(960, 600), out int index));
        Assert.Equal(0, index);
        Assert.False(TryHitFromWindow(slots, presentation, new Vector2(40, 29), new Point(960, 600), out _));
    }

    [Fact]
    public void FitPresentationConvertsPointerBeforeHitTestingAndRejectsLetterbox()
    {
        var slots = new SlotGridLayout(new Point(10, 20), new Point(20, 20), gap: 2, columns: 2, count: 3);
        PresentationLayout presentation = PresentationLayout.Calculate(
            new Point(480, 270), new DisplayMetrics(960, 700), ScalingMode.Fit);

        Assert.Equal(new Rectangle(0, 80, 960, 540), presentation.Destination);
        Assert.True(TryHitFromWindow(slots, presentation, new Vector2(40, 140), new Point(960, 700), out int index));
        Assert.Equal(0, index);
        Assert.False(TryHitFromWindow(slots, presentation, new Vector2(40, 79), new Point(960, 700), out _));
    }

    [Fact]
    public void StaleLayoutCanResolveADifferentSlotAfterTheGridMoves()
    {
        // Documenta o atraso de um frame: o layout anterior ainda aponta para o slot antigo.
        var previous = new SlotGridLayout(new Point(0, 0), new Point(20, 20), gap: 0, columns: 2, count: 2);
        var current = new SlotGridLayout(new Point(10, 0), new Point(20, 20), gap: 0, columns: 2, count: 2);

        Assert.True(previous.TryHitTest(new Point(25, 5), out int staleIndex));
        Assert.True(current.TryHitTest(new Point(25, 5), out int currentIndex));
        Assert.Equal(1, staleIndex);
        Assert.Equal(0, currentIndex);
    }

    private static bool TryHitFromWindow(
        SlotGridLayout layout,
        PresentationLayout presentation,
        Vector2 windowPosition,
        Point windowSize,
        out int index)
    {
        index = -1;
        if (!presentation.TryWindowToInternal(windowPosition, windowSize, out Vector2 internalPosition))
        {
            return false;
        }

        var point = new Point((int)MathF.Floor(internalPosition.X), (int)MathF.Floor(internalPosition.Y));
        return layout.TryHitTest(point, out index);
    }
}
