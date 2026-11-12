using System.Text.Json.Nodes;
using CCChaos.Engine.Collision;
using CCChaos.Engine.Navigation;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class GridPathfinderTests
{
    private static DynamicObstacleGrid CreateGrid(int width = 8, int height = 6, params Point[] solidCells)
    {
        JsonObject data = MapTestData.Create(width, height);
        foreach (Point cell in solidCells)
            MapTestData.SetSolid(data, cell.X, cell.Y);
        return new DynamicObstacleGrid(MapTestData.Read(data));
    }

    private static bool[] SnapshotSolidity(DynamicObstacleGrid grid)
    {
        var snapshot = new bool[grid.Width * grid.Height];
        for (int row = 0; row < grid.Height; row++)
            for (int column = 0; column < grid.Width; column++)
                snapshot[row * grid.Width + column] = grid.IsSolid(column, row);
        return snapshot;
    }

    private static bool[] SnapshotOccupancy(DynamicObstacleGrid grid)
    {
        var snapshot = new bool[grid.Width * grid.Height];
        for (int row = 0; row < grid.Height; row++)
            for (int column = 0; column < grid.Width; column++)
                snapshot[row * grid.Width + column] = grid.IsOccupied(column, row);
        return snapshot;
    }

    [Fact]
    public void FindsHorizontalPathExcludingStartAndIncludingDestination()
    {
        DynamicObstacleGrid grid = CreateGrid();

        GridPathResult result = GridPathfinder.FindPath(grid, new Point(0, 0), new Point(3, 0));

        Assert.Equal(GridPathStatus.Found, result.Status);
        Assert.Equal(new[] { new Point(1, 0), new Point(2, 0), new Point(3, 0) }, result.Waypoints);
    }

    [Fact]
    public void FindsVerticalPath()
    {
        DynamicObstacleGrid grid = CreateGrid();

        GridPathResult result = GridPathfinder.FindPath(grid, new Point(0, 0), new Point(0, 2));

        Assert.Equal(GridPathStatus.Found, result.Status);
        Assert.Equal(new[] { new Point(0, 1), new Point(0, 2) }, result.Waypoints);
    }

    [Fact]
    public void ReturnsAlreadyAtDestinationWithoutWaypoints()
    {
        DynamicObstacleGrid grid = CreateGrid();

        GridPathResult result = GridPathfinder.FindPath(grid, new Point(2, 2), new Point(2, 2));

        Assert.Equal(GridPathStatus.AlreadyAtDestination, result.Status);
        Assert.Empty(result.Waypoints);
    }

    [Fact]
    public void RoutesAroundWallUsingShortestDetour()
    {
        DynamicObstacleGrid grid = CreateGrid(solidCells: new[]
        {
            new Point(2, 0), new Point(2, 1), new Point(2, 2), new Point(2, 3), new Point(2, 4),
        });

        GridPathResult result = GridPathfinder.FindPath(grid, new Point(0, 2), new Point(4, 2));

        Assert.Equal(GridPathStatus.Found, result.Status);
        Assert.Equal(new[]
        {
            new Point(1, 2), new Point(1, 3), new Point(1, 4), new Point(1, 5),
            new Point(2, 5), new Point(3, 5),
            new Point(3, 4), new Point(3, 3), new Point(3, 2),
            new Point(4, 2),
        }, result.Waypoints);
    }

    [Fact]
    public void UsesFixedNeighborOrderForEquivalentShortestRoutes()
    {
        DynamicObstacleGrid grid = CreateGrid();

        // Leste antes de sul.
        GridPathResult eastFirst = GridPathfinder.FindPath(grid, new Point(1, 1), new Point(2, 2));
        Assert.Equal(new[] { new Point(2, 1), new Point(2, 2) }, eastFirst.Waypoints);

        // Norte antes de oeste.
        GridPathResult northFirst = GridPathfinder.FindPath(grid, new Point(1, 1), new Point(0, 0));
        Assert.Equal(new[] { new Point(1, 0), new Point(0, 0) }, northFirst.Waypoints);
    }

    [Fact]
    public void ReturnsInvalidStartForBlockedOrOutOfBoundsCoordinates()
    {
        DynamicObstacleGrid grid = CreateGrid(solidCells: new[] { new Point(1, 1) });
        var destination = new Point(2, 2);

        foreach (Point start in new[]
        {
            new Point(-1, 0), new Point(8, 0), new Point(0, -1), new Point(0, 6), new Point(1, 1),
        })
        {
            GridPathResult result = GridPathfinder.FindPath(grid, start, destination);
            Assert.Equal(GridPathStatus.InvalidStart, result.Status);
            Assert.Empty(result.Waypoints);
        }
    }

    [Fact]
    public void ReturnsInvalidDestinationForBlockedOrOutOfBoundsCoordinates()
    {
        DynamicObstacleGrid grid = CreateGrid(solidCells: new[] { new Point(1, 1) });
        var start = new Point(0, 0);

        foreach (Point destination in new[]
        {
            new Point(-1, 0), new Point(8, 0), new Point(0, -1), new Point(0, 6), new Point(1, 1),
        })
        {
            GridPathResult result = GridPathfinder.FindPath(grid, start, destination);
            Assert.Equal(GridPathStatus.InvalidDestination, result.Status);
            Assert.Empty(result.Waypoints);
        }
    }

    [Fact]
    public void ReturnsUnreachableWithoutPartialRouteWhenDestinationIsSeparated()
    {
        DynamicObstacleGrid grid = CreateGrid(solidCells: new[]
        {
            new Point(4, 0), new Point(4, 1), new Point(4, 2),
            new Point(4, 3), new Point(4, 4), new Point(4, 5),
        });

        GridPathResult result = GridPathfinder.FindPath(grid, new Point(0, 0), new Point(5, 0));

        Assert.Equal(GridPathStatus.Unreachable, result.Status);
        Assert.Empty(result.Waypoints);
    }

    [Fact]
    public void FindsPathThroughOneTileCorridor()
    {
        var solids = new List<Point>();
        for (int row = 0; row < 5; row++)
            for (int column = 0; column < 7; column++)
                if (row != 2)
                    solids.Add(new Point(column, row));

        DynamicObstacleGrid grid = CreateGrid(7, 5, solids.ToArray());

        GridPathResult result = GridPathfinder.FindPath(grid, new Point(0, 2), new Point(6, 2));

        Assert.Equal(GridPathStatus.Found, result.Status);
        Assert.Equal(new[]
        {
            new Point(1, 2), new Point(2, 2), new Point(3, 2),
            new Point(4, 2), new Point(5, 2), new Point(6, 2),
        }, result.Waypoints);
    }

    [Fact]
    public void ReplansAfterDynamicObstacleInsertionAndRemoval()
    {
        DynamicObstacleGrid grid = CreateGrid();
        var start = new Point(0, 0);
        var destination = new Point(2, 0);

        GridPathResult initial = GridPathfinder.FindPath(grid, start, destination);
        Assert.Equal(new[] { new Point(1, 0), new Point(2, 0) }, initial.Waypoints);

        grid.AddObstacle(1, 0);
        GridPathResult detour = GridPathfinder.FindPath(grid, start, destination);
        Assert.Equal(GridPathStatus.Found, detour.Status);
        Assert.DoesNotContain(new Point(1, 0), detour.Waypoints);
        Assert.Equal(new[]
        {
            new Point(0, 1), new Point(1, 1), new Point(2, 1), new Point(2, 0),
        }, detour.Waypoints);

        grid.RemoveObstacle(1, 0);
        GridPathResult restored = GridPathfinder.FindPath(grid, start, destination);
        Assert.Equal(new[] { new Point(1, 0), new Point(2, 0) }, restored.Waypoints);
    }

    [Fact]
    public void RespectsIndependentDynamicBlockersOnSameCell()
    {
        DynamicObstacleGrid grid = CreateGrid();
        var start = new Point(0, 0);
        var destination = new Point(2, 0);

        grid.AddObstacle(1, 0);
        grid.AddObstacle(1, 0);
        Assert.True(grid.RemoveObstacle(1, 0));

        GridPathResult stillBlocked = GridPathfinder.FindPath(grid, start, destination);
        Assert.Equal(GridPathStatus.Found, stillBlocked.Status);
        Assert.DoesNotContain(new Point(1, 0), stillBlocked.Waypoints);

        Assert.True(grid.RemoveObstacle(1, 0));
        GridPathResult unblocked = GridPathfinder.FindPath(grid, start, destination);
        Assert.Equal(new[] { new Point(1, 0), new Point(2, 0) }, unblocked.Waypoints);
    }

    [Fact]
    public void RejectsUnsupportedFootprints()
    {
        DynamicObstacleGrid grid = CreateGrid();
        var start = new Point(0, 0);
        var destination = new Point(2, 0);

        Assert.Throws<NotSupportedException>(() =>
            GridPathfinder.FindPath(grid, start, destination, new Point(2, 1)));
        Assert.Throws<NotSupportedException>(() =>
            GridPathfinder.FindPath(grid, start, destination, new Point(1, 2)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            GridPathfinder.FindPath(grid, start, destination, new Point(0, 1)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            GridPathfinder.FindPath(grid, start, destination, new Point(1, -1)));

        GridPathResult supported = GridPathfinder.FindPath(grid, start, destination, new Point(1, 1));
        Assert.Equal(GridPathStatus.Found, supported.Status);
    }

    [Fact]
    public void RejectsNullCollisionSource()
    {
        Assert.Throws<ArgumentNullException>(() =>
            GridPathfinder.FindPath(null!, Point.Zero, new Point(1, 0)));
    }

    [Fact]
    public void ProducesDeterministicPathsWithoutChangingCollisionState()
    {
        DynamicObstacleGrid grid = CreateGrid(solidCells: new[]
        {
            new Point(2, 0), new Point(2, 1), new Point(2, 2), new Point(2, 3), new Point(2, 4),
        });
        grid.AddObstacle(4, 4);

        bool[] solidityBefore = SnapshotSolidity(grid);
        bool[] occupancyBefore = SnapshotOccupancy(grid);

        GridPathResult first = GridPathfinder.FindPath(grid, new Point(0, 2), new Point(4, 2));
        Assert.Equal(GridPathStatus.Found, first.Status);

        for (int attempt = 0; attempt < 3; attempt++)
        {
            GridPathResult repeated = GridPathfinder.FindPath(grid, new Point(0, 2), new Point(4, 2));
            Assert.Equal(first.Status, repeated.Status);
            Assert.Equal(first.Waypoints, repeated.Waypoints);
        }

        Assert.Equal(solidityBefore, SnapshotSolidity(grid));
        Assert.Equal(occupancyBefore, SnapshotOccupancy(grid));
    }

    [Fact]
    public void HandlesSingleCellGrid()
    {
        DynamicObstacleGrid grid = CreateGrid(1, 1);

        GridPathResult result = GridPathfinder.FindPath(grid, Point.Zero, Point.Zero);

        Assert.Equal(GridPathStatus.AlreadyAtDestination, result.Status);
        Assert.Empty(result.Waypoints);
    }
}
