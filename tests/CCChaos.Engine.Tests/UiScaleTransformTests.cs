using CCChaos.Engine.Rendering;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class UiScaleTransformTests
{
    public static IEnumerable<object[]> ValidPercents()
    {
        for (int percent = 75; percent <= 150; percent += 5)
        {
            yield return [percent];
        }
    }

    [Theory]
    [MemberData(nameof(ValidPercents))]
    public void ValidPercentProducesTheExpectedLogicalViewport(int percent)
    {
        UiScaleTransform transform = UiScaleTransform.FromPercent(percent);
        float scale = percent / 100f;

        Assert.Equal(scale, transform.Scale, 6);
        Assert.Equal(new Point((int)MathF.Floor(480f / scale), (int)MathF.Floor(270f / scale)),
            transform.GetLogicalSize(new Point(480, 270)));
    }

    [Theory]
    [InlineData(75, 640, 360)]
    [InlineData(100, 480, 270)]
    [InlineData(125, 384, 216)]
    [InlineData(150, 320, 180)]
    public void HighlightedScalesUseTheDocumentedLogicalViewport(int percent, int width, int height)
    {
        Assert.Equal(new Point(width, height),
            UiScaleTransform.FromPercent(percent).GetLogicalSize(new Point(480, 270)));
    }

    [Theory]
    [MemberData(nameof(ValidPercents))]
    public void LogicalAndInternalCoordinatesRoundTripWithoutDrift(int percent)
    {
        UiScaleTransform transform = UiScaleTransform.FromPercent(percent);
        Vector2 logical = new(17.25f, 203.75f);

        Vector2 internalPosition = transform.ToInternal(logical);
        Vector2 restored = transform.ToLogical(internalPosition);

        Assert.Equal(logical.X, restored.X, 4);
        Assert.Equal(logical.Y, restored.Y, 4);
        Assert.Equal(logical.X * transform.Scale, internalPosition.X, 4);
        Assert.Equal(logical.Y * transform.Scale, internalPosition.Y, 4);
    }

    [Theory]
    [InlineData(ScalingMode.Integer)]
    [InlineData(ScalingMode.Fit)]
    public void WindowToLogicalAppliesPresentationBeforeUiScale(ScalingMode mode)
    {
        PresentationLayout layout = PresentationLayout.Calculate(new Point(480, 270),
            new DisplayMetrics(803, 487), mode);
        UiScaleTransform transform = UiScaleTransform.FromPercent(150);
        Vector2 internalPosition = new(100.25f, 50.75f);
        Vector2 windowPosition = layout.InternalToScreen(internalPosition);

        Assert.True(transform.TryWindowToLogical(layout, windowPosition, new Point(803, 487),
            out Vector2 logicalPosition));

        Assert.Equal(internalPosition.X / 1.5f, logicalPosition.X, 4);
        Assert.Equal(internalPosition.Y / 1.5f, logicalPosition.Y, 4);
    }

    [Fact]
    public void LetterboxAndHalfOpenEdgesAreRejectedBeforeUiScaling()
    {
        PresentationLayout layout = PresentationLayout.Calculate(new Point(480, 270),
            new DisplayMetrics(803, 487), ScalingMode.Integer);
        UiScaleTransform transform = UiScaleTransform.FromPercent(150);

        Assert.False(transform.TryWindowToLogical(layout, new Vector2(5, 5), new Point(803, 487), out _));
        Assert.True(transform.TryWindowToLogical(layout, new Vector2(161, 108), new Point(803, 487), out _));
        Assert.True(transform.TryWindowToLogical(layout, new Vector2(640, 377), new Point(803, 487), out _));
        Assert.False(transform.TryWindowToLogical(layout, new Vector2(641, 108), new Point(803, 487), out _));
        Assert.False(transform.TryWindowToLogical(layout, new Vector2(5, 378), new Point(803, 487), out _));
    }

    [Fact]
    public void LastInternalPixelMapsInsideTheLogicalViewport()
    {
        PresentationLayout layout = PresentationLayout.Calculate(new Point(480, 270),
            new DisplayMetrics(960, 540), ScalingMode.Integer);
        UiScaleTransform transform = UiScaleTransform.FromPercent(150);
        Vector2 windowPosition = layout.InternalToScreen(new Vector2(479.999f, 269.999f));

        Assert.True(transform.TryWindowToLogical(layout, windowPosition, new Point(960, 540),
            out Vector2 logicalPosition));

        var logicalCursor = new Point((int)MathF.Floor(logicalPosition.X), (int)MathF.Floor(logicalPosition.Y));
        Assert.True(new Rectangle(0, 0, 320, 180).Contains(logicalCursor));
    }

    [Fact]
    public void RepeatedConversionsDoNotAccumulateScaleDrift()
    {
        UiScaleTransform transform = UiScaleTransform.FromPercent(125);
        Vector2 internalPosition = new(123.45f, 67.89f);

        for (int i = 0; i < 100; i++)
        {
            internalPosition = transform.ToInternal(transform.ToLogical(internalPosition));
        }

        Assert.Equal(123.45f, internalPosition.X, 3);
        Assert.Equal(67.89f, internalPosition.Y, 3);
    }

    [Fact]
    public void UiScaleDoesNotChangeCameraZoomOrVisibleWorldSize()
    {
        var camera = new Camera2D { Position = new Vector2(12.5f, -8.5f), Zoom = 2f };
        Vector2 visibleBefore = camera.GetVisibleWorldSize(new Point(480, 270));
        Matrix matrixBefore = camera.GetViewMatrix();
        UiScaleTransform transform = UiScaleTransform.FromPercent(75);

        _ = transform.GetLogicalSize(new Point(480, 270));
        _ = transform.ToInternal(new Vector2(100, 100));

        Assert.Equal(2f, camera.Zoom);
        Assert.Equal(visibleBefore, camera.GetVisibleWorldSize(new Point(480, 270)));
        Assert.Equal(matrixBefore, camera.GetViewMatrix());
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-0.75f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void InvalidScaleIsRejected(float scale)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new UiScaleTransform(scale));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void InvalidPercentIsRejected(int percent)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UiScaleTransform.FromPercent(percent));
    }

    [Fact]
    public void InvalidInternalViewportIsRejected()
    {
        UiScaleTransform transform = UiScaleTransform.FromPercent(100);

        Assert.Throws<ArgumentOutOfRangeException>(() => transform.GetLogicalSize(Point.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => transform.GetLogicalSize(new Point(-1, 270)));
    }
}
