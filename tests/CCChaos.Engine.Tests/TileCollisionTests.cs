using System.Text.Json.Nodes;
using CCChaos.Engine.Collision;
using CCChaos.Engine.Maps;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class TileCollisionTests
{
    [Theory]
    [InlineData(0, 32, 1000, 0, 32, 32)]
    [InlineData(80, 32, -1000, 0, 64, 32)]
    [InlineData(48, 0, 0, 1000, 48, 16)]
    [InlineData(48, 64, 0, -1000, 48, 48)]
    public void SweepsBothDirectionsWithoutCrossingASolidTile(float x, float y, float dx, float dy, float expectedX, float expectedY)
    {
        JsonObject data = MapTestData.Create();
        MapTestData.SetSolid(data, 3, 2);
        TileMap map = MapTestData.Read(data);

        Vector2 result = TileCollision.Move(map, new Vector2(x, y), new Vector2(16), new Vector2(dx, dy));

        Assert.Equal(new Vector2(expectedX, expectedY), result);
        Assert.False(TileCollision.IsBlocked(map, result, new Vector2(16)));
    }

    [Fact]
    public void AllowsEdgeContactAndSubpixelMovementButRejectsOverlap()
    {
        JsonObject data = MapTestData.Create();
        MapTestData.SetSolid(data, 3, 2);
        TileMap map = MapTestData.Read(data);

        Assert.False(TileCollision.IsBlocked(map, new Vector2(32, 32), new Vector2(16)));
        Assert.True(TileCollision.IsBlocked(map, new Vector2(32.25f, 32), new Vector2(16)));
        Assert.False(TileCollision.IsBlocked(map, new Vector2(48, 16), new Vector2(16)));
        Assert.False(TileCollision.IsBlocked(map, new Vector2(64, 32), new Vector2(16)));
        Assert.Equal(new Vector2(30.75f, 32.5f), TileCollision.Move(map,
            new Vector2(30.25f, 32.5f), new Vector2(16), new Vector2(0.5f, 0)));
        Assert.Equal(new Vector2(32, 32.5f), TileCollision.Move(map,
            new Vector2(30.25f, 32.5f), new Vector2(16), new Vector2(2, 0)));
    }

    [Fact]
    public void ResolvesXBeforeYAndSlidesAlongTheUnblockedAxis()
    {
        JsonObject data = MapTestData.Create();
        MapTestData.SetSolid(data, 3, 2);
        TileMap map = MapTestData.Read(data);

        Assert.Equal(new Vector2(32, 52), TileCollision.Move(map, new Vector2(32), new Vector2(16), new Vector2(20)));
    }

    [Fact]
    public void SupportsNonSquareCellsAndBodiesLargerThanOneTile()
    {
        JsonObject data = MapTestData.Create(tileHeight: 8);
        MapTestData.SetSolid(data, 4, 3);
        TileMap map = MapTestData.Read(data);

        Assert.Equal(new Vector2(32, 16), TileCollision.Move(map, new Vector2(0, 16), new Vector2(32, 16), new Vector2(500, 0)));
        Assert.Equal(new Vector2(64, 8), TileCollision.Move(map, new Vector2(64, 0), new Vector2(32, 16), new Vector2(0, 500)));
    }

    [Fact]
    public void ClampsExtremeDisplacementsToWorldBoundsWithoutOverflow()
    {
        TileMap map = MapTestData.Read(MapTestData.Create());

        Assert.Equal(new Vector2(112, 80), TileCollision.Move(map, new Vector2(16), new Vector2(16), new Vector2(float.MaxValue)));
        Assert.Equal(Vector2.Zero, TileCollision.Move(map, new Vector2(16), new Vector2(16), new Vector2(-float.MaxValue)));
        Assert.True(TileCollision.IsBlocked(map, new Vector2(-0.25f, 0), new Vector2(16)));
        Assert.True(TileCollision.IsBlocked(map, new Vector2(113, 0), new Vector2(16)));
    }

    [Fact]
    public void RoundsFractionalBodiesWithoutEmbeddingThemInWallsOrWorldEdges()
    {
        JsonObject data = MapTestData.Create();
        MapTestData.SetSolid(data, 1, 0);
        TileMap map = MapTestData.Read(data);
        var size = new Vector2(0.2f);

        Vector2 atWall = TileCollision.Move(map, Vector2.Zero, size, new Vector2(50, 0));
        Assert.True((double)atWall.X + size.X <= 16);
        Assert.False(TileCollision.IsBlocked(map, atWall, size));
        Assert.Equal(atWall, TileCollision.Move(map, atWall, size, new Vector2(50, 0)));
        Vector2 atEdge = TileCollision.Move(map, new Vector2(64, 32), size, new Vector2(float.MaxValue));
        Assert.False(TileCollision.IsBlocked(map, atEdge, size));
    }

    [Fact]
    public void RejectsInvalidOrInitiallyEmbeddedBodies()
    {
        JsonObject data = MapTestData.Create();
        MapTestData.SetSolid(data, 3, 2);
        TileMap map = MapTestData.Read(data);

        Assert.Throws<ArgumentException>(() => TileCollision.Move(map, new Vector2(48, 32), new Vector2(16), Vector2.Zero));
        Assert.Throws<ArgumentException>(() => TileCollision.Move(map, new Vector2(-1, 0), new Vector2(16), Vector2.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => TileCollision.IsBlocked(map, Vector2.Zero, Vector2.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => TileCollision.IsBlocked(map, new Vector2(float.NaN, 0), new Vector2(16)));
        Assert.Throws<ArgumentOutOfRangeException>(() => TileCollision.Move(map, Vector2.Zero, new Vector2(16), new Vector2(float.PositiveInfinity, 0)));
    }

    [Fact]
    public void SweepMatchesAnIndependentBruteForceReferenceForDeterministicRandomMaps()
    {
        var random = new Random(1543);
        for (int iteration = 0; iteration < 100; iteration++)
        {
            JsonObject data = MapTestData.Create(8, 8);
            var solid = new bool[64];
            for (int i = 0; i < solid.Length; i++)
            {
                solid[i] = random.Next(5) == 0;
                if (solid[i]) MapTestData.SetSolid(data, i % 8, i / 8);
            }
            int startCell;
            do startCell = random.Next(64); while (solid[startCell]);
            var start = new Vector2(startCell % 8 * 16 + 4, startCell / 8 * 16 + 4);
            var size = new Vector2(8);
            var delta = new Vector2(random.Next(-100, 101), random.Next(-100, 101));
            Vector2 expected = ReferenceMove(solid, start, size, delta);
            TileMap map = MapTestData.Read(data);

            Assert.Equal(expected, TileCollision.Move(map, start, size, delta));
        }
    }

    private static Vector2 ReferenceMove(bool[] solid, Vector2 position, Vector2 size, Vector2 delta)
    {
        // Referência lenta: passos exatos de 0,25 pixel e interseção contra todos os obstáculos.
        for (int axis = 0; axis < 2; axis++)
        {
            float distance = axis == 0 ? delta.X : delta.Y;
            float step = MathF.CopySign(0.25f, distance);
            for (int i = 0; i < Math.Abs(distance) * 4; i++)
            {
                Vector2 candidate = position + (axis == 0 ? new Vector2(step, 0) : new Vector2(0, step));
                if (candidate.X < 0 || candidate.Y < 0 || candidate.X + size.X > 128 || candidate.Y + size.Y > 128) break;
                bool blocked = false;
                for (int cell = 0; cell < solid.Length; cell++)
                {
                    int x = cell % 8 * 16;
                    int y = cell / 8 * 16;
                    if (solid[cell] && candidate.X < x + 16 && candidate.X + size.X > x
                        && candidate.Y < y + 16 && candidate.Y + size.Y > y)
                    {
                        blocked = true;
                        break;
                    }
                }
                if (blocked) break;
                position = candidate;
            }
        }
        return position;
    }
}
