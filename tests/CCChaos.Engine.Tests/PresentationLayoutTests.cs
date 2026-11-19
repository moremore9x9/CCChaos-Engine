using CCChaos.Engine.Rendering;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class PresentationLayoutTests
{
    [Theory]
    [InlineData(480, 270, 0, 0, 480, 270)]
    [InlineData(960, 540, 0, 0, 960, 540)]
    [InlineData(1920, 1080, 0, 0, 1920, 1080)]
    [InlineData(1280, 720, 160, 90, 960, 540)]
    [InlineData(803, 487, 161, 108, 480, 270)]
    public void IntegerModeCentersWholePixels(int width, int height, int x, int y, int targetWidth, int targetHeight)
    {
        PresentationLayout layout = PresentationLayout.Calculate(new Point(480, 270),
            new DisplayMetrics(width, height), ScalingMode.Integer);

        Assert.Equal(new Rectangle(x, y, targetWidth, targetHeight), layout.Destination);
        Assert.Equal(0, layout.Destination.Width % 480);
        Assert.Equal(0, layout.Destination.Height % 270);
    }

    [Theory]
    [InlineData(803, 487, 0, 18, 803, 451)]
    [InlineData(960, 700, 0, 80, 960, 540)]
    [InlineData(479, 269, 0, 0, 478, 269)]
    public void FitModeUsesTheLimitingDimension(int width, int height, int x, int y, int targetWidth, int targetHeight)
    {
        PresentationLayout layout = PresentationLayout.Calculate(new Point(480, 270),
            new DisplayMetrics(width, height), ScalingMode.Fit);

        Assert.Equal(new Rectangle(x, y, targetWidth, targetHeight), layout.Destination);
        Assert.True(layout.Destination.Right <= width);
        Assert.True(layout.Destination.Bottom <= height);
    }

    [Theory]
    [InlineData(0, 540)]
    [InlineData(960, 0)]
    [InlineData(479, 270)]
    [InlineData(480, 269)]
    public void IntegerModeSuspendsPresentationWhenItCannotFit(int width, int height)
    {
        PresentationLayout layout = PresentationLayout.Calculate(new Point(480, 270),
            new DisplayMetrics(width, height), ScalingMode.Integer);

        Assert.False(layout.IsDrawable);
        Assert.False(layout.TryScreenToInternal(Vector2.Zero, out _));
        Assert.Throws<InvalidOperationException>(() => layout.InternalToScreen(Vector2.Zero));
    }

    [Theory]
    [InlineData(ScalingMode.Integer)]
    [InlineData(ScalingMode.Fit)]
    public void CoordinateRoundTripIncludesLetterboxingAndCamera(ScalingMode mode)
    {
        PresentationLayout layout = PresentationLayout.Calculate(new Point(480, 270), new DisplayMetrics(803, 487), mode);
        var camera = new Camera2D { Position = new Vector2(12.6f, -5.4f) };
        var worldPosition = new Vector2(200.25f, 100.75f);

        Vector2 screenPosition = layout.InternalToScreen(camera.WorldToInternal(worldPosition));
        Assert.True(layout.TryScreenToInternal(screenPosition, out Vector2 internalPosition));
        Vector2 restoredWorldPosition = camera.InternalToWorld(internalPosition);

        Assert.Equal(worldPosition.X, restoredWorldPosition.X, 3);
        Assert.Equal(worldPosition.Y, restoredWorldPosition.Y, 3);
    }

    [Theory]
    [InlineData(ScalingMode.Integer, 0.75f)]
    [InlineData(ScalingMode.Integer, 1.25f)]
    [InlineData(ScalingMode.Integer, 2f)]
    [InlineData(ScalingMode.Fit, 0.75f)]
    [InlineData(ScalingMode.Fit, 1.25f)]
    [InlineData(ScalingMode.Fit, 2f)]
    public void CoordinateRoundTripPreservesWorldTargetAtAnyZoom(ScalingMode mode, float zoom)
    {
        PresentationLayout layout = PresentationLayout.Calculate(new Point(480, 270),
            new DisplayMetrics(803, 487), mode);
        var camera = new Camera2D { Position = new Vector2(12.6f, -5.4f), Zoom = zoom };
        Vector2 visible = camera.GetVisibleWorldSize(new Point(480, 270));

        foreach (Vector2 fraction in new[] { new Vector2(0.01f, 0.01f), new Vector2(0.5f, 0.5f),
                     new Vector2(0.99f, 0.99f) })
        {
            Vector2 worldPosition = camera.DrawPosition + visible * fraction;
            Vector2 screenPosition = layout.InternalToScreen(camera.WorldToInternal(worldPosition));
            Assert.True(layout.TryScreenToInternal(screenPosition, out Vector2 internalPosition));

            Vector2 restoredWorldPosition = camera.InternalToWorld(internalPosition);
            Assert.Equal(worldPosition.X, restoredWorldPosition.X, 2);
            Assert.Equal(worldPosition.Y, restoredWorldPosition.Y, 2);
        }
    }

    [Fact]
    public void ScreenConversionExcludesBarsAndOuterEdges()
    {
        PresentationLayout layout = PresentationLayout.Calculate(new Point(480, 270),
            new DisplayMetrics(803, 487), ScalingMode.Integer);

        Assert.True(layout.TryScreenToInternal(new Vector2(161, 108), out Vector2 firstPixel));
        Assert.Equal(Vector2.Zero, firstPixel);
        Assert.True(layout.TryScreenToInternal(new Vector2(640, 377), out Vector2 lastPixel));
        Assert.Equal(new Vector2(479, 269), lastPixel);
        Assert.False(layout.TryScreenToInternal(new Vector2(160, 108), out _));
        Assert.False(layout.TryScreenToInternal(new Vector2(161, 107), out _));
        Assert.False(layout.TryScreenToInternal(new Vector2(641, 108), out _));
        Assert.False(layout.TryScreenToInternal(new Vector2(161, 378), out _));
        Assert.False(layout.TryScreenToInternal(new Vector2(float.NaN, 108), out _));
    }

    [Fact]
    public void RejectsInvalidSizesAndScalingModes()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PresentationLayout.Calculate(
            Point.Zero, new DisplayMetrics(960, 540), ScalingMode.Integer));
        Assert.Throws<ArgumentOutOfRangeException>(() => PresentationLayout.Calculate(
            new Point(480, 270), new DisplayMetrics(-1, 540), ScalingMode.Integer));
        Assert.Throws<ArgumentOutOfRangeException>(() => PresentationLayout.Calculate(
            new Point(480, 270), new DisplayMetrics(960, 540), (ScalingMode)99));
    }
}
