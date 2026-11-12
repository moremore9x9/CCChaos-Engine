using CCChaos.Engine.Navigation;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class GridPathFollowerTests
{
    private static readonly Point TileSize = new(16, 16);

    private static GridPathFollower Create(params Point[] waypoints) => new(waypoints, TileSize);

    [Fact]
    public void RejectsNullWaypointList()
    {
        Assert.Throws<ArgumentNullException>(() => new GridPathFollower(null!, TileSize));
    }

    [Theory]
    [InlineData(0, 16)]
    [InlineData(16, 0)]
    [InlineData(-1, 16)]
    [InlineData(16, -1)]
    public void RejectsNonPositiveTileSize(int width, int height)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new GridPathFollower(Array.Empty<Point>(), new Point(width, height)));
    }

    [Fact]
    public void RejectsDiagonalNonAdjacentAndRepeatedWaypoints()
    {
        Assert.Throws<ArgumentException>(() => Create(new Point(1, 1), new Point(2, 2)));
        Assert.Throws<ArgumentException>(() => Create(new Point(1, 1), new Point(3, 1)));
        Assert.Throws<ArgumentException>(() => Create(new Point(1, 1), new Point(1, 1)));
    }

    [Fact]
    public void EmptyPathIsCompleteWithoutMovement()
    {
        GridPathFollower follower = Create();

        Assert.True(follower.IsComplete);
        Assert.Equal(0, follower.TotalWaypoints);
        Assert.Equal(0, follower.RemainingWaypoints);
        Assert.Null(follower.CurrentWaypoint);

        var position = new Vector2(5, 7);
        GridPathFollowResult result = follower.Advance(position, 100);

        Assert.True(result.Completed);
        Assert.False(result.ReachedWaypoint);
        Assert.Equal(position, result.Position);
        Assert.Equal(Vector2.Zero, result.Movement);
        Assert.Equal(Point.Zero, result.Facing);
    }

    [Fact]
    public void FollowsSingleWaypointWithoutOvershooting()
    {
        GridPathFollower follower = Create(new Point(1, 0));

        GridPathFollowResult partial = follower.Advance(Vector2.Zero, 6);
        Assert.Equal(new Vector2(6, 0), partial.Position);
        Assert.Equal(new Vector2(6, 0), partial.Movement);
        Assert.Equal(new Point(1, 0), partial.Facing);
        Assert.False(partial.ReachedWaypoint);
        Assert.False(partial.Completed);
        Assert.Equal(new Point(1, 0), follower.CurrentWaypoint);

        GridPathFollowResult completed = follower.Advance(partial.Position, 100);
        Assert.Equal(new Vector2(16, 0), completed.Position);
        Assert.Equal(new Vector2(10, 0), completed.Movement);
        Assert.Equal(new Point(1, 0), completed.Facing);
        Assert.True(completed.ReachedWaypoint);
        Assert.True(completed.Completed);
        Assert.Null(follower.CurrentWaypoint);
    }

    [Fact]
    public void ConsumesMultipleWaypointsInOneAdvance()
    {
        GridPathFollower follower = Create(new Point(1, 0), new Point(2, 0), new Point(3, 0));

        GridPathFollowResult result = follower.Advance(Vector2.Zero, 100);

        Assert.Equal(new Vector2(48, 0), result.Position);
        Assert.Equal(new Vector2(48, 0), result.Movement);
        Assert.Equal(new Point(1, 0), result.Facing);
        Assert.True(result.ReachedWaypoint);
        Assert.True(result.Completed);
        Assert.Equal(0, follower.RemainingWaypoints);
    }

    [Fact]
    public void FollowsTurnsWithCardinalFacing()
    {
        GridPathFollower follower = Create(new Point(2, 1), new Point(2, 2), new Point(3, 2));
        var start = new Vector2(16, 16);

        GridPathFollowResult east = follower.Advance(start, 16);
        Assert.Equal(new Vector2(32, 16), east.Position);
        Assert.Equal(new Point(1, 0), east.Facing);
        Assert.True(east.ReachedWaypoint);
        Assert.False(east.Completed);

        GridPathFollowResult south = follower.Advance(east.Position, 16);
        Assert.Equal(new Vector2(32, 32), south.Position);
        Assert.Equal(new Point(0, 1), south.Facing);
        Assert.True(south.ReachedWaypoint);
        Assert.False(south.Completed);

        GridPathFollowResult eastAgain = follower.Advance(south.Position, 16);
        Assert.Equal(new Vector2(48, 32), eastAgain.Position);
        Assert.Equal(new Point(1, 0), eastAgain.Facing);
        Assert.True(eastAgain.ReachedWaypoint);
        Assert.True(eastAgain.Completed);
    }

    [Fact]
    public void UsesConfiguredTileSizeForWaypointTargets()
    {
        var follower = new GridPathFollower(new[] { new Point(1, 0), new Point(1, 1) }, new Point(24, 12));

        GridPathFollowResult result = follower.Advance(Vector2.Zero, 100);

        Assert.Equal(new Vector2(24, 12), result.Position);
        Assert.Equal(new Vector2(24, 12), result.Movement);
        Assert.Equal(new Point(0, 1), result.Facing);
        Assert.True(result.Completed);
    }

    [Fact]
    public void ReportsCombinedMovementWhenCrossingATurn()
    {
        GridPathFollower follower = Create(new Point(1, 0), new Point(1, 1));

        GridPathFollowResult result = follower.Advance(Vector2.Zero, 100);

        Assert.Equal(new Vector2(16, 16), result.Position);
        Assert.Equal(new Vector2(16, 16), result.Movement);
        Assert.Equal(new Point(0, 1), result.Facing);
        Assert.True(result.Completed);
    }

    [Fact]
    public void StopsWhenMaximumDistanceIsZero()
    {
        GridPathFollower follower = Create(new Point(1, 0));
        var position = new Vector2(4, 0);

        GridPathFollowResult result = follower.Advance(position, 0);

        Assert.Equal(position, result.Position);
        Assert.Equal(Vector2.Zero, result.Movement);
        Assert.Equal(Point.Zero, result.Facing);
        Assert.False(result.ReachedWaypoint);
        Assert.False(result.Completed);
    }

    [Fact]
    public void StartingExactlyOnWaypointConsumesItWithoutMovement()
    {
        GridPathFollower follower = Create(new Point(1, 0));

        GridPathFollowResult result = follower.Advance(new Vector2(16, 0), 0);

        Assert.Equal(new Vector2(16, 0), result.Position);
        Assert.Equal(Vector2.Zero, result.Movement);
        Assert.Equal(Point.Zero, result.Facing);
        Assert.True(result.ReachedWaypoint);
        Assert.True(result.Completed);
    }

    [Fact]
    public void RejectsInvalidAdvanceArguments()
    {
        GridPathFollower follower = Create(new Point(1, 0));

        Assert.Throws<ArgumentOutOfRangeException>(() => follower.Advance(new Vector2(float.NaN, 0), 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => follower.Advance(new Vector2(0, float.PositiveInfinity), 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => follower.Advance(Vector2.Zero, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => follower.Advance(Vector2.Zero, float.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => follower.Advance(Vector2.Zero, float.PositiveInfinity));
    }

    [Fact]
    public void ThrowsWhenPositionIsOffTheCurrentSegment()
    {
        GridPathFollower east = Create(new Point(1, 0));
        Assert.Throws<InvalidOperationException>(() => east.Advance(new Vector2(0, 4), 1));

        GridPathFollower south = Create(new Point(0, 1));
        Assert.Throws<InvalidOperationException>(() => south.Advance(new Vector2(4, 0), 1));
    }

    [Fact]
    public void ThrowsWhenPositionSkipsBeyondTheCurrentSegment()
    {
        GridPathFollower follower = Create(new Point(1, 0));

        Assert.Throws<InvalidOperationException>(() => follower.Advance(new Vector2(-1, 0), 1));
        Assert.Throws<InvalidOperationException>(() => follower.Advance(new Vector2(33, 0), 1));
    }

    [Fact]
    public void CopiesInputWaypoints()
    {
        var waypoints = new[] { new Point(1, 0), new Point(2, 0) };
        var follower = new GridPathFollower(waypoints, TileSize);

        waypoints[0] = new Point(0, 1);
        waypoints[1] = new Point(0, 2);

        GridPathFollowResult result = follower.Advance(Vector2.Zero, 100);

        Assert.Equal(new Vector2(32, 0), result.Position);
        Assert.True(result.Completed);
    }

    [Fact]
    public void ExposesRemainingPathState()
    {
        GridPathFollower follower = Create(new Point(1, 0), new Point(1, 1), new Point(2, 1));

        Assert.Equal(3, follower.TotalWaypoints);
        Assert.Equal(3, follower.RemainingWaypoints);
        Assert.Equal(new Point(1, 0), follower.CurrentWaypoint);

        GridPathFollowResult result = follower.Advance(Vector2.Zero, 20);

        Assert.Equal(new Vector2(16, 4), result.Position);
        Assert.False(result.Completed);
        Assert.Equal(2, follower.RemainingWaypoints);
        Assert.Equal(new Point(1, 1), follower.CurrentWaypoint);
    }

    [Theory]
    [InlineData(1, 0, 1, 0)]
    [InlineData(0, 1, 0, 1)]
    [InlineData(-1, 0, -1, 0)]
    [InlineData(0, -1, 0, -1)]
    public void ReportsFacingForAllCardinalDirections(int waypointX, int waypointY, int facingX, int facingY)
    {
        GridPathFollower follower = Create(new Point(waypointX, waypointY));

        GridPathFollowResult result = follower.Advance(Vector2.Zero, 4);

        Assert.Equal(new Point(facingX, facingY), result.Facing);
    }
}
