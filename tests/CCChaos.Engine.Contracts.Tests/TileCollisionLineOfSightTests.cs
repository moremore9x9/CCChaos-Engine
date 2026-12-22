using CCChaos.Engine.Collision;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Contracts.Tests;

public sealed class TileCollisionLineOfSightTests
{
    private sealed class GridSource : ICollisionSource
    {
        private readonly bool[] _solid;

        public GridSource(int width, int height, Point tileSize, params (int X, int Y)[] solidCells)
        {
            Width = width;
            Height = height;
            TileSize = tileSize;
            PixelSize = new Point(width * tileSize.X, height * tileSize.Y);
            _solid = new bool[width * height];
            foreach ((int x, int y) in solidCells) _solid[y * width + x] = true;
        }

        public int Width { get; }
        public int Height { get; }
        public Point TileSize { get; }
        public Point PixelSize { get; }

        public bool IsSolid(int column, int row) => (uint)column >= (uint)Width
            || (uint)row >= (uint)Height || _solid[row * Width + column];
    }

    private static GridSource Grid(params (int X, int Y)[] solid) => new(8, 8, new Point(16, 16), solid);

    [Fact]
    public void ClearSegmentReturnsTrue()
    {
        Assert.True(TileCollision.HasLineOfSight(Grid(), new Vector2(8, 8), new Vector2(104, 24)));
    }

    [Fact]
    public void SolidIntermediateCellBlocksSegment()
    {
        GridSource grid = Grid((2, 1));
        Assert.False(TileCollision.HasLineOfSight(grid, new Vector2(8, 24), new Vector2(104, 24)));
        Assert.False(TileCollision.HasLineOfSight(grid, new Vector2(8, 24), new Vector2(104, 24),
            allowSolidTarget: true));
    }

    [Fact]
    public void SolidTargetBlocksOnlyWhenAllowSolidTargetIsFalse()
    {
        GridSource grid = Grid((3, 1));
        Assert.False(TileCollision.HasLineOfSight(grid, new Vector2(8, 24), new Vector2(56, 24)));
        Assert.True(TileCollision.HasLineOfSight(grid, new Vector2(8, 24), new Vector2(56, 24),
            allowSolidTarget: true));
    }

    [Fact]
    public void SolidOriginBlocksSegmentEvenWhenTargetIsAllowed()
    {
        GridSource grid = Grid((0, 0));
        Assert.False(TileCollision.HasLineOfSight(grid, new Vector2(8, 8), new Vector2(56, 8),
            allowSolidTarget: true));
    }

    [Fact]
    public void AllowSolidTargetDoesNotAcceptOutOfBoundsTarget()
    {
        GridSource grid = Grid();
        Assert.False(TileCollision.HasLineOfSight(grid, new Vector2(104, 104), new Vector2(128, 104),
            allowSolidTarget: true));
        Assert.False(TileCollision.HasLineOfSight(grid, new Vector2(104, 104), new Vector2(144, 104),
            allowSolidTarget: true));
    }

    [Fact]
    public void HorizontalVerticalAndDiagonalSegmentsRespectObstacles()
    {
        GridSource horizontal = Grid((4, 2));
        Assert.True(TileCollision.HasLineOfSight(horizontal, new Vector2(8, 40), new Vector2(56, 40)));
        Assert.False(TileCollision.HasLineOfSight(horizontal, new Vector2(8, 40), new Vector2(104, 40)));

        GridSource vertical = Grid((1, 4));
        Assert.True(TileCollision.HasLineOfSight(vertical, new Vector2(24, 8), new Vector2(24, 56)));
        Assert.False(TileCollision.HasLineOfSight(vertical, new Vector2(24, 8), new Vector2(24, 104)));
    }

    [Fact]
    public void ValidatesArgumentsAndCollisionDimensions()
    {
        Assert.Throws<ArgumentNullException>(() =>
            TileCollision.HasLineOfSight(null!, Vector2.Zero, new Vector2(8, 8)));
        GridSource grid = Grid();
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            TileCollision.HasLineOfSight(grid, new Vector2(float.NaN, 0), new Vector2(8, 8)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            TileCollision.HasLineOfSight(grid, Vector2.Zero, new Vector2(float.PositiveInfinity, 8)));
        var invalid = new GridSource(1, 1, Point.Zero);
        Assert.Throws<InvalidOperationException>(() =>
            TileCollision.HasLineOfSight(invalid, Vector2.Zero, Vector2.Zero));
    }
}
