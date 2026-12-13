using CCChaos.Engine.Rendering;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Contracts.Tests;

public sealed class CameraPixelAlignmentTests
{
    [Theory]
    [InlineData(75)]
    [InlineData(80)]
    [InlineData(85)]
    [InlineData(90)]
    [InlineData(95)]
    [InlineData(100)]
    [InlineData(105)]
    [InlineData(110)]
    [InlineData(115)]
    [InlineData(120)]
    [InlineData(125)]
    [InlineData(130)]
    [InlineData(135)]
    [InlineData(140)]
    [InlineData(145)]
    [InlineData(150)]
    [InlineData(155)]
    [InlineData(160)]
    [InlineData(165)]
    [InlineData(170)]
    [InlineData(175)]
    [InlineData(180)]
    [InlineData(185)]
    [InlineData(190)]
    [InlineData(195)]
    [InlineData(200)]
    public void CameraOriginRemainsOnInternalPixelGridAtSupportedZoom(int percent)
    {
        float zoom = percent / 100f;
        var camera = new Camera2D { Position = new Vector2(23.17f, -11.63f), Zoom = zoom };
        Vector2 world = new(101.375f, -14.625f);

        Vector2 origin = Vector2.Transform(Vector2.Zero, camera.GetViewMatrix());
        Vector2 expectedOrigin = new(
            -MathF.Round(camera.Position.X * zoom, MidpointRounding.AwayFromZero),
            -MathF.Round(camera.Position.Y * zoom, MidpointRounding.AwayFromZero));
        Vector2 converted = camera.WorldToInternal(world);

        Assert.Equal(expectedOrigin.X, origin.X, 4);
        Assert.Equal(expectedOrigin.Y, origin.Y, 4);
        Assert.Equal(converted.X, Vector2.Transform(world, camera.GetViewMatrix()).X, 4);
        Assert.Equal(converted.Y, Vector2.Transform(world, camera.GetViewMatrix()).Y, 4);
        Assert.Equal(world.X, camera.InternalToWorld(converted).X, 4);
        Assert.Equal(world.Y, camera.InternalToWorld(converted).Y, 4);

        Vector2 beforeMove = origin;
        camera.Position += new Vector2(.21f, -.17f);
        Vector2 afterMove = Vector2.Transform(Vector2.Zero, camera.GetViewMatrix());
        Assert.Equal(MathF.Round(afterMove.X - beforeMove.X), afterMove.X - beforeMove.X, 4);
        Assert.Equal(MathF.Round(afterMove.Y - beforeMove.Y), afterMove.Y - beforeMove.Y, 4);
    }

    [Theory]
    [InlineData(75)]
    [InlineData(100)]
    [InlineData(125)]
    [InlineData(200)]
    public void SnappedWorldPositionProjectsToAnIntegerInternalPixel(int percent)
    {
        float zoom = percent / 100f;
        var camera = new Camera2D { Position = new Vector2(23.17f, -11.63f), Zoom = zoom };
        Vector2 world = new(101.375f, 47.625f);

        Vector2 snapped = camera.SnapWorldPosition(world);
        Vector2 projected = camera.WorldToInternal(snapped);
        Vector2 matrixProjected = Vector2.Transform(snapped, camera.GetViewMatrix());

        Assert.Equal(projected.X, MathF.Round(projected.X), 4);
        Assert.Equal(projected.Y, MathF.Round(projected.Y), 4);
        Assert.Equal(projected.X, matrixProjected.X, 4);
        Assert.Equal(projected.Y, matrixProjected.Y, 4);
        Assert.Equal(world.X, camera.InternalToWorld(camera.WorldToInternal(world)).X, 4);
    }

    [Theory]
    [InlineData(75)]
    [InlineData(100)]
    [InlineData(125)]
    [InlineData(200)]
    public void FollowedPlayerKeepsAStableProjectedAnchorWhenItsCameraSnaps(int percent)
    {
        float zoom = percent / 100f;
        var viewport = new Point(480, 270);
        var camera = new Camera2D { Zoom = zoom };
        Vector2 player = new(400.3f, 400.7f);
        Vector2 visible = camera.GetVisibleWorldSize(viewport);
        var anchor = new Vector2(visible.X * .5f, visible.Y * .8f);
        Vector2 expected = new(240, 216);

        for (int frame = 0; frame < 120; frame++)
        {
            camera.Position = player - anchor;
            camera.ClampToWorld(new Vector2(4096), viewport);

            Vector2 projected = camera.WorldToInternal(camera.SnapWorldPosition(player));
            Assert.Equal(expected.X, projected.X, 3);
            Assert.Equal(expected.Y, projected.Y, 3);
            player += new Vector2(1.5f, 1.5f);
        }
    }

    [Fact]
    public void SnappedMovingSpriteDoesNotBacktrackWithAFixedCamera()
    {
        var camera = new Camera2D { Position = new Vector2(100.25f, 200.75f), Zoom = .75f };
        var player = new Vector2(320.3f, 270.7f);
        float previous = camera.WorldToInternal(camera.SnapWorldPosition(player)).X;

        for (int frame = 1; frame < 180; frame++)
        {
            player.X += 1.5f;
            Vector2 projected = camera.WorldToInternal(camera.SnapWorldPosition(player));
            Assert.True(projected.X >= previous, $"frame {frame}: {projected.X} < {previous}");
            Assert.True(projected.X - previous <= 2.01f,
                $"frame {frame}: passo {projected.X - previous} (anterior {previous}, atual {projected.X})");
            previous = projected.X;
        }
    }

    [Fact]
    public void ClampingDoesNotSnapTheCameraPastTheWorldEdge()
    {
        var camera = new Camera2D { Position = new Vector2(9999), Zoom = 1.3f };
        var worldSize = new Vector2(1280, 1024);
        var viewport = new Point(480, 270);

        camera.ClampToWorld(worldSize, viewport);

        Vector2 origin = camera.DrawPosition;
        Vector2 visible = camera.GetVisibleWorldSize(viewport);
        Assert.True(origin.X >= 0 && origin.Y >= 0);
        Assert.True(origin.X + visible.X <= worldSize.X + .0001f);
        Assert.True(origin.Y + visible.Y <= worldSize.Y + .0001f);
    }
}
