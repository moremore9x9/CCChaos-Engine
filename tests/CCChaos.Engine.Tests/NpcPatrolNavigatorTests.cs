using System.Text.Json.Nodes;
using CCChaos.Engine.Collision;
using CCChaos.Engine.Navigation;
using CCChaos.Game;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class NpcPatrolNavigatorTests
{
    private static readonly Vector2 Size = new(16, 16);

    private static DynamicObstacleGrid CreateGrid(int width = 8, int height = 6, params Point[] solidCells)
    {
        JsonObject data = MapTestData.Create(width, height);
        foreach (Point cell in solidCells)
            MapTestData.SetSolid(data, cell.X, cell.Y);
        return new DynamicObstacleGrid(MapTestData.Read(data));
    }

    private static Vector2 Pixels(int column, int row) => new(column * 16f, row * 16f);

    private static NpcPatrolNavigator CreateNavigator(DynamicObstacleGrid grid, int column, int row, int patrolTiles) =>
        new(grid, Pixels(column, row), Size, patrolTiles * 16f);

    [Fact]
    public void RejectsNullCollisionSource()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new NpcPatrolNavigator(null!, Pixels(1, 2), Size, 16));
    }

    [Theory]
    [InlineData(32, 16)]
    [InlineData(16, 32)]
    [InlineData(32, 32)]
    [InlineData(8, 16)]
    [InlineData(16, 8)]
    public void RejectsFootprintsThatAreNotExactlyOneTile(int width, int height)
    {
        DynamicObstacleGrid grid = CreateGrid();

        Assert.Throws<NotSupportedException>(() =>
            new NpcPatrolNavigator(grid, Pixels(1, 2), new Vector2(width, height), 16));
    }

    [Theory]
    [InlineData(0, 16)]
    [InlineData(16, 0)]
    [InlineData(-16, 16)]
    [InlineData(16, -16)]
    public void RejectsNonPositiveSize(int width, int height)
    {
        DynamicObstacleGrid grid = CreateGrid();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new NpcPatrolNavigator(grid, Pixels(1, 2), new Vector2(width, height), 16));
    }

    [Fact]
    public void RejectsUnalignedOriginOrPatrolDistance()
    {
        DynamicObstacleGrid grid = CreateGrid();

        Assert.Throws<ArgumentException>(() =>
            new NpcPatrolNavigator(grid, new Vector2(24, 32), Size, 16));
        Assert.Throws<ArgumentException>(() =>
            new NpcPatrolNavigator(grid, new Vector2(16, 40), Size, 16));
        Assert.Throws<ArgumentException>(() =>
            new NpcPatrolNavigator(grid, Pixels(1, 2), Size, 8));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new NpcPatrolNavigator(grid, Pixels(1, 2), Size, -16));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new NpcPatrolNavigator(grid, Pixels(1, 2), Size, float.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new NpcPatrolNavigator(grid, new Vector2(float.NaN, 32), Size, 16));
    }

    [Fact]
    public void FollowsStraightPatrolOneSegmentAtATimeAndReversesAtEndpoints()
    {
        DynamicObstacleGrid grid = CreateGrid();
        var navigator = CreateNavigator(grid, 1, 2, 3);
        Vector2 position = Pixels(1, 2);

        var expected = new[] { Pixels(2, 2), Pixels(3, 2), Pixels(4, 2) };
        for (int i = 0; i < expected.Length; i++)
        {
            NpcPatrolAdvance advance = navigator.Advance(position, 16);

            Assert.Equal(expected[i], advance.Position);
            Assert.Equal(expected[i] - position, advance.Movement);
            Assert.Equal(new Point(1, 0), advance.Facing);
            Assert.True(advance.ReachedWaypoint);
            Assert.Equal(i == expected.Length - 1, advance.Completed);
            position = advance.Position;
        }

        Assert.Equal(0, navigator.RemainingWaypoints);
        Assert.Null(navigator.NextWaypoint);

        NpcPatrolAdvance back = navigator.Advance(position, 3);

        Assert.Equal(Pixels(4, 2) - new Vector2(3, 0), back.Position);
        Assert.Equal(new Vector2(-3, 0), back.Movement);
        Assert.Equal(new Point(-1, 0), back.Facing);
        Assert.False(back.Completed);
    }

    [Fact]
    public void CompletesZeroLengthPatrolWithoutMovement()
    {
        DynamicObstacleGrid grid = CreateGrid();
        var navigator = CreateNavigator(grid, 1, 2, 0);

        NpcPatrolAdvance advance = navigator.Advance(Pixels(1, 2), 16);

        Assert.True(advance.Completed);
        Assert.False(advance.ReachedWaypoint);
        Assert.Equal(Pixels(1, 2), advance.Position);
        Assert.Equal(Vector2.Zero, advance.Movement);
        Assert.Equal(Point.Zero, advance.Facing);
    }

    [Fact]
    public void LargeAdvanceStopsAtFirstWaypointEvenWhenRouteTurns()
    {
        DynamicObstacleGrid grid = CreateGrid(solidCells:
        [
            new Point(2, 0), new Point(2, 1), new Point(2, 2), new Point(2, 3),
        ]);
        var navigator = CreateNavigator(grid, 0, 2, 4);

        NpcPatrolAdvance first = navigator.Advance(Pixels(0, 2), 1000);

        Assert.Equal(Pixels(1, 2), first.Position);
        Assert.Equal(new Vector2(16, 0), first.Movement);
        Assert.False(first.Completed);

        NpcPatrolAdvance second = navigator.Advance(first.Position, 1000);

        Assert.Equal(Pixels(1, 3), second.Position);
        Assert.Equal(new Vector2(0, 16), second.Movement);
        Assert.False(second.Completed);
    }

    [Fact]
    public void FollowsDeterministicBfsDetourAroundWallWithoutDiagonals()
    {
        DynamicObstacleGrid grid = CreateGrid(solidCells:
        [
            new Point(2, 0), new Point(2, 1), new Point(2, 2), new Point(2, 3),
        ]);
        var navigator = CreateNavigator(grid, 0, 2, 4);
        Vector2 position = Pixels(0, 2);
        bool completed = false;
        bool detoured = false;

        for (int step = 0; step < 20 && !completed; step++)
        {
            NpcPatrolAdvance advance = navigator.Advance(position, 16);

            Assert.True(advance.Movement == Vector2.Zero
                || advance.Movement.X == 0 || advance.Movement.Y == 0);
            Assert.False(TileCollision.IsBlocked(grid, advance.Position, Size));
            detoured |= advance.Position.Y != Pixels(0, 2).Y;

            position = advance.Position;
            completed = advance.Completed;
        }

        Assert.True(completed);
        Assert.True(detoured);
        Assert.Equal(Pixels(4, 2), position);
    }

    [Fact]
    public void RejectsBlockedNextWaypointBeforeMovingAndReplansOnFollowingAdvance()
    {
        DynamicObstacleGrid grid = CreateGrid();
        var navigator = CreateNavigator(grid, 0, 2, 4);

        NpcPatrolAdvance planned = navigator.Advance(Pixels(0, 2), 0);
        Assert.Equal(Vector2.Zero, planned.Movement);
        Assert.Equal(new Point(1, 2), navigator.NextWaypoint);

        grid.AddObstacle(1, 2);
        int plansBefore = navigator.PlanCount;

        NpcPatrolAdvance blocked = navigator.Advance(Pixels(0, 2), 16);

        Assert.Equal(Pixels(0, 2), blocked.Position);
        Assert.Equal(Vector2.Zero, blocked.Movement);
        Assert.False(blocked.Completed);
        Assert.False(navigator.IsBlocked);

        NpcPatrolAdvance replanned = navigator.Advance(Pixels(0, 2), 16);

        Assert.True(navigator.PlanCount > plansBefore);
        Assert.NotEqual(Pixels(0, 2), replanned.Position);
        Assert.NotEqual(Pixels(1, 2), replanned.Position);
        Assert.False(TileCollision.IsBlocked(grid, replanned.Position, Size));
    }

    [Fact]
    public void InvalidateReplansAfterObstacleAddedAndRemoved()
    {
        DynamicObstacleGrid grid = CreateGrid();
        var navigator = CreateNavigator(grid, 0, 2, 4);

        navigator.Advance(Pixels(0, 2), 0);
        Assert.Equal(new Point(1, 2), navigator.NextWaypoint);

        grid.AddObstacle(1, 2);
        navigator.Invalidate();
        navigator.Advance(Pixels(0, 2), 0);

        Assert.NotEqual(new Point(1, 2), navigator.NextWaypoint);
        int plansAfterAdd = navigator.PlanCount;

        grid.RemoveObstacle(1, 2);
        navigator.Invalidate();
        navigator.Advance(Pixels(0, 2), 0);

        Assert.Equal(new Point(1, 2), navigator.NextWaypoint);
        Assert.True(navigator.PlanCount > plansAfterAdd);
    }

    [Fact]
    public void StopsWhenDestinationIsUnreachableAndRecoversAfterInvalidation()
    {
        DynamicObstacleGrid grid = CreateGrid();
        grid.AddObstacle(3, 2);
        grid.AddObstacle(4, 1);
        grid.AddObstacle(4, 3);
        grid.AddObstacle(5, 2);
        var navigator = CreateNavigator(grid, 1, 2, 3);

        NpcPatrolAdvance blocked = navigator.Advance(Pixels(1, 2), 16);

        Assert.Equal(Pixels(1, 2), blocked.Position);
        Assert.Equal(Vector2.Zero, blocked.Movement);
        Assert.True(navigator.IsBlocked);
        Assert.Equal(GridPathStatus.Unreachable, navigator.LastPathStatus);
        int plansBefore = navigator.PlanCount;

        grid.RemoveObstacle(3, 2);
        navigator.Invalidate();
        NpcPatrolAdvance recovered = navigator.Advance(Pixels(1, 2), 16);

        Assert.Equal(Pixels(2, 2), recovered.Position);
        Assert.True(navigator.PlanCount > plansBefore);
        Assert.False(navigator.IsBlocked);
    }

    [Fact]
    public void StopsWhenDestinationIsSolid()
    {
        DynamicObstacleGrid grid = CreateGrid(solidCells: [new Point(4, 2)]);
        var navigator = CreateNavigator(grid, 1, 2, 3);

        NpcPatrolAdvance blocked = navigator.Advance(Pixels(1, 2), 16);

        Assert.Equal(Pixels(1, 2), blocked.Position);
        Assert.Equal(Vector2.Zero, blocked.Movement);
        Assert.True(navigator.IsBlocked);
        Assert.Equal(GridPathStatus.InvalidDestination, navigator.LastPathStatus);
    }

    [Fact]
    public void AlignsToCurrentTileBeforeFollowingRouteThatStartsBehind()
    {
        DynamicObstacleGrid grid = CreateGrid();
        var navigator = CreateNavigator(grid, 1, 2, 2);

        NpcPatrolAdvance aligned = navigator.Advance(new Vector2(72, 32), 16);

        Assert.Equal(Pixels(4, 2), aligned.Position);
        Assert.Equal(new Vector2(-8, 0), aligned.Movement);
        Assert.Equal(new Point(-1, 0), aligned.Facing);

        NpcPatrolAdvance followed = navigator.Advance(aligned.Position, 16);

        Assert.Equal(Pixels(3, 2), followed.Position);
        Assert.Equal(new Vector2(-16, 0), followed.Movement);
        Assert.True(followed.Completed);
    }

    [Fact]
    public void InvalidatingMidSegmentKeepsForwardProgressWhenRouteStillStartsAhead()
    {
        DynamicObstacleGrid grid = CreateGrid();
        var navigator = CreateNavigator(grid, 1, 2, 3);

        NpcPatrolAdvance partial = navigator.Advance(Pixels(1, 2), 8);
        Assert.Equal(new Vector2(24, 32), partial.Position);

        navigator.Invalidate();
        NpcPatrolAdvance next = navigator.Advance(partial.Position, 8);

        Assert.Equal(Pixels(2, 2), next.Position);
        Assert.Equal(new Vector2(8, 0), next.Movement);
        Assert.Equal(new Point(1, 0), next.Facing);
    }

    [Fact]
    public void StopsWithoutThrowingWhenCurrentBoundsBecomeBlocked()
    {
        DynamicObstacleGrid grid = CreateGrid();
        var navigator = CreateNavigator(grid, 1, 2, 3);

        NpcPatrolAdvance partial = navigator.Advance(Pixels(1, 2), 8);
        Assert.Equal(new Vector2(24, 32), partial.Position);

        grid.AddObstacle(2, 2);
        NpcPatrolAdvance blocked = navigator.Advance(partial.Position, 8);

        Assert.Equal(partial.Position, blocked.Position);
        Assert.Equal(Vector2.Zero, blocked.Movement);
        Assert.True(navigator.IsBlocked);

        grid.RemoveObstacle(2, 2);
        navigator.Invalidate();
        NpcPatrolAdvance recovered = navigator.Advance(partial.Position, 16);

        Assert.NotEqual(partial.Position, recovered.Position);
        Assert.False(navigator.IsBlocked);
    }

    [Fact]
    public void ResetRestartsEastwardLegAndClearsTransientDiagnostics()
    {
        DynamicObstacleGrid grid = CreateGrid();
        var navigator = CreateNavigator(grid, 1, 2, 3);

        navigator.Advance(Pixels(1, 2), 16);
        navigator.Reset();

        Assert.Null(navigator.LastPathStatus);
        Assert.Equal(0, navigator.PlanCount);
        Assert.Null(navigator.NextWaypoint);

        NpcPatrolAdvance advance = navigator.Advance(Pixels(2, 2), 16);

        Assert.Equal(Pixels(3, 2), advance.Position);
        Assert.False(advance.Completed);
    }

    [Fact]
    public void ProducesDeterministicSequencesForEquivalentInputs()
    {
        DynamicObstacleGrid firstGrid = CreateGrid(solidCells:
        [
            new Point(2, 0), new Point(2, 1), new Point(2, 2), new Point(2, 3),
        ]);
        DynamicObstacleGrid secondGrid = CreateGrid(solidCells:
        [
            new Point(2, 0), new Point(2, 1), new Point(2, 2), new Point(2, 3),
        ]);
        var first = CreateNavigator(firstGrid, 0, 2, 4);
        var second = CreateNavigator(secondGrid, 0, 2, 4);
        Vector2 firstPosition = Pixels(0, 2);
        Vector2 secondPosition = Pixels(0, 2);

        for (int step = 0; step < 12; step++)
        {
            NpcPatrolAdvance firstAdvance = first.Advance(firstPosition, 7);
            NpcPatrolAdvance secondAdvance = second.Advance(secondPosition, 7);

            Assert.Equal(firstAdvance, secondAdvance);
            firstPosition = firstAdvance.Position;
            secondPosition = secondAdvance.Position;
        }
    }

    [Fact]
    public void UsesCollisionTileSizeForWaypointsAndFootprint()
    {
        JsonObject data = MapTestData.Create(width: 6, height: 5, tileWidth: 24, tileHeight: 12);
        var grid = new DynamicObstacleGrid(MapTestData.Read(data));
        var navigator = new NpcPatrolNavigator(grid, new Vector2(24, 24), new Vector2(24, 12), 48);

        NpcPatrolAdvance advance = navigator.Advance(new Vector2(24, 24), 24);

        Assert.Equal(new Vector2(48, 24), advance.Position);
        Assert.Equal(new Vector2(24, 0), advance.Movement);
        Assert.Equal(new Point(1, 0), advance.Facing);
        Assert.False(advance.Completed);
    }

    [Fact]
    public void RejectsInvalidAdvanceArguments()
    {
        DynamicObstacleGrid grid = CreateGrid();
        var navigator = CreateNavigator(grid, 1, 2, 3);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            navigator.Advance(new Vector2(float.NaN, 32), 1));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            navigator.Advance(new Vector2(16, float.PositiveInfinity), 1));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            navigator.Advance(Pixels(1, 2), -1));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            navigator.Advance(Pixels(1, 2), float.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            navigator.Advance(Pixels(1, 2), float.PositiveInfinity));
    }
}
