using CCChaos.Engine.Rendering;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class Camera2DTests
{
    [Theory]
    [InlineData(0.49f, 0)]
    [InlineData(0.5f, 1)]
    [InlineData(-0.49f, 0)]
    [InlineData(-0.5f, -1)]
    [InlineData(12.75f, 13)]
    public void SnapsDrawingWithoutChangingContinuousPosition(float position, float expected)
    {
        var camera = new Camera2D { Position = new Vector2(position, position) };

        Assert.Equal(new Vector2(expected, expected), camera.DrawPosition);
        Assert.Equal(new Vector2(position, position), camera.Position);
        Assert.Equal(Vector2.Zero, Vector2.Transform(camera.DrawPosition, camera.GetViewMatrix()));
    }

    [Fact]
    public void MatrixAndCoordinateConversionUseTheSameOrigin()
    {
        var camera = new Camera2D { Position = new Vector2(10.6f, -20.6f) };
        var worldPosition = new Vector2(30, 40);

        Assert.Equal(new Vector2(19, 61), camera.WorldToInternal(worldPosition));
        Assert.Equal(camera.WorldToInternal(worldPosition), Vector2.Transform(worldPosition, camera.GetViewMatrix()));
        Assert.Equal(worldPosition, camera.InternalToWorld(camera.WorldToInternal(worldPosition)));
    }

    [Fact]
    public void RejectsNonFinitePositionWithoutLosingThePreviousPosition()
    {
        var camera = new Camera2D { Position = new Vector2(10, 20) };

        Assert.Throws<ArgumentOutOfRangeException>(() => camera.Position = new Vector2(float.NaN, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => camera.Position = new Vector2(0, float.PositiveInfinity));
        Assert.Equal(new Vector2(10, 20), camera.Position);
    }

    [Theory]
    [InlineData(0.75f, 1.5f, 1.25f)]
    [InlineData(1f, 2f, 2f)]
    [InlineData(1.25f, 2f, 2f)]
    [InlineData(2f, 1.6f, 1.3f)]
    public void RasterViewMatrixComposesDestinationScaleAfterCamera(float zoom, float scaleX, float scaleY)
    {
        var camera = new Camera2D { Position = new Vector2(10.6f, -20.6f), Zoom = zoom };
        var worldPosition = new Vector2(33.25f, 48.5f);
        var pixelScale = new Vector2(scaleX, scaleY);
        Vector2 internalPosition = camera.WorldToInternal(worldPosition);
        Vector2 transformed = Vector2.Transform(worldPosition, camera.GetRasterViewMatrix(pixelScale));
        Vector2 snappedWorld = camera.SnapWorldPosition(worldPosition);
        Vector2 snappedInternal = camera.WorldToInternal(snappedWorld);
        Vector2 snappedRaster = Vector2.Transform(snappedWorld, camera.GetRasterViewMatrix(pixelScale));

        Assert.Equal(internalPosition.X * scaleX, transformed.X, 3);
        Assert.Equal(internalPosition.Y * scaleY, transformed.Y, 3);
        Assert.Equal(MathF.Round(snappedInternal.X), snappedInternal.X, 3);
        Assert.Equal(MathF.Round(snappedInternal.Y), snappedInternal.Y, 3);
        Assert.Equal(snappedInternal.X * scaleX, snappedRaster.X, 3);
        Assert.Equal(snappedInternal.Y * scaleY, snappedRaster.Y, 3);
    }

    [Fact]
    public void RasterViewMatrixRejectsInvalidPixelScale()
    {
        var camera = new Camera2D();

        Assert.Throws<ArgumentOutOfRangeException>(() => camera.GetRasterViewMatrix(Vector2.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => camera.GetRasterViewMatrix(new Vector2(-1, 1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => camera.GetRasterViewMatrix(new Vector2(1, 0)));
        Assert.Throws<ArgumentOutOfRangeException>(() => camera.GetRasterViewMatrix(new Vector2(float.NaN, 1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => camera.GetRasterViewMatrix(new Vector2(1, float.PositiveInfinity)));
    }

    [Theory]
    [InlineData(0.75f)]
    [InlineData(1f)]
    [InlineData(1.25f)]
    [InlineData(2f)]
    public void ZoomMatrixAndCoordinateConversionUseTheSameTransform(float zoom)
    {
        var camera = new Camera2D { Position = new Vector2(10.6f, -20.6f), Zoom = zoom };
        var worldPosition = new Vector2(33.25f, 48.5f);

        Vector2 converted = camera.WorldToInternal(worldPosition);
        Vector2 transformed = Vector2.Transform(worldPosition, camera.GetViewMatrix());
        Vector2 restored = camera.InternalToWorld(converted);

        Assert.Equal(converted.X, transformed.X, 3);
        Assert.Equal(converted.Y, transformed.Y, 3);
        Assert.Equal(worldPosition.X, restored.X, 3);
        Assert.Equal(worldPosition.Y, restored.Y, 3);
        Assert.Equal(new Vector2(10.6f, -20.6f), camera.Position);
    }

    [Theory]
    [InlineData(0.75f, 640f, 360f)]
    [InlineData(1f, 480f, 270f)]
    [InlineData(1.25f, 384f, 216f)]
    [InlineData(2f, 240f, 135f)]
    public void VisibleWorldSizeDividesInternalViewportByZoom(float zoom, float expectedWidth, float expectedHeight)
    {
        var camera = new Camera2D { Zoom = zoom };

        Vector2 visible = camera.GetVisibleWorldSize(new Point(480, 270));

        Assert.Equal(expectedWidth, visible.X, 4);
        Assert.Equal(expectedHeight, visible.Y, 4);
    }

    [Theory]
    [InlineData(1f, 100f, 50f, 100, 50, 480, 270)]
    [InlineData(1.25f, 100f, 50f, 100, 50, 384, 217)]
    [InlineData(2f, 100f, 50f, 100, 50, 240, 135)]
    [InlineData(1.05f, 100f, 50f, 100, 49, 458, 258)]
    [InlineData(1f, 100.6f, 50.6f, 101, 51, 480, 270)]
    [InlineData(1.25f, 100.6f, 50.6f, 100, 50, 385, 217)]
    public void VisibleWorldBoundsCoverTheEffectiveAreaConservatively(float zoom, float x, float y,
        int left, int top, int width, int height)
    {
        var camera = new Camera2D { Position = new Vector2(x, y), Zoom = zoom };

        Assert.Equal(new Rectangle(left, top, width, height), camera.GetVisibleWorldBounds(new Point(480, 270)));
    }

    [Fact]
    public void VisibleWorldBoundsRejectInvalidViewport()
    {
        var camera = new Camera2D();

        Assert.Throws<ArgumentOutOfRangeException>(() => camera.GetVisibleWorldBounds(Point.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => camera.GetVisibleWorldBounds(new Point(480, 0)));
    }

    [Theory]
    [InlineData(0.75f)]
    [InlineData(1f)]
    [InlineData(2f)]
    public void ClampToWorldKeepsLargerMapsInsideTheirEdges(float zoom)
    {
        var camera = new Camera2D { Position = new Vector2(-50, -50), Zoom = zoom };
        var mapSize = new Vector2(1536, 1024);

        camera.ClampToWorld(mapSize, new Point(480, 270));
        Assert.Equal(Vector2.Zero, camera.Position);

        camera.Position = new Vector2(5000, 5000);
        camera.ClampToWorld(mapSize, new Point(480, 270));
        Assert.Equal(mapSize - camera.GetVisibleWorldSize(new Point(480, 270)), camera.Position);
    }

    [Fact]
    public void ClampToWorldCentersMapsSmallerThanTheVisibleArea()
    {
        var camera = new Camera2D { Position = new Vector2(999, 999), Zoom = 0.75f };

        camera.ClampToWorld(new Vector2(320, 180), new Point(480, 270));

        Assert.Equal(new Vector2(-160, -90), camera.Position);
    }

    [Theory]
    [InlineData(480, 270, 0, 0)]
    [InlineData(320, 180, -80, -45)]
    public void ClampToWorldDoesNotInvertRangesOtherwise(int mapWidth, int mapHeight,
        int expectedX, int expectedY)
    {
        var camera = new Camera2D { Position = new Vector2(-100, -100), Zoom = 1f };

        camera.ClampToWorld(new Vector2(mapWidth, mapHeight), new Point(480, 270));

        Assert.True(float.IsFinite(camera.Position.X) && float.IsFinite(camera.Position.Y));
        Assert.Equal(expectedX, camera.Position.X, 4);
        Assert.Equal(expectedY, camera.Position.Y, 4);
    }

    [Theory]
    [InlineData(0.75f, 640f, 360f)]
    [InlineData(1f, 480f, 270f)]
    [InlineData(2f, 240f, 135f)]
    public void ClampToWorldKeepsExactSizeMapsAtTheOriginWithoutInverting(float zoom,
        float mapWidth, float mapHeight)
    {
        var camera = new Camera2D { Position = new Vector2(123, 456), Zoom = zoom };

        camera.ClampToWorld(new Vector2(mapWidth, mapHeight), new Point(480, 270));

        Assert.Equal(Vector2.Zero, camera.Position);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-0.75f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void RejectsInvalidZoomWithoutLosingThePreviousValue(float zoom)
    {
        var camera = new Camera2D { Zoom = 1.25f };

        Assert.Throws<ArgumentOutOfRangeException>(() => camera.Zoom = zoom);
        Assert.Equal(1.25f, camera.Zoom);
    }

    [Fact]
    public void VisibleWorldSizeAndClampRejectInvalidArguments()
    {
        var camera = new Camera2D();

        Assert.Throws<ArgumentOutOfRangeException>(() => camera.GetVisibleWorldSize(Point.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => camera.GetVisibleWorldSize(new Point(-1, 270)));
        Assert.Throws<ArgumentOutOfRangeException>(() => camera.ClampToWorld(new Vector2(float.NaN, 0), new Point(480, 270)));
        Assert.Throws<ArgumentOutOfRangeException>(() => camera.ClampToWorld(new Vector2(-1, 0), new Point(480, 270)));
    }
}
