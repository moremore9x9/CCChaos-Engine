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
}
