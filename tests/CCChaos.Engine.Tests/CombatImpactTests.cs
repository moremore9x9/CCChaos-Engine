using CCChaos.Engine.Collision;
using CCChaos.Engine.Combat;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class CombatImpactTests
{
    private static readonly Vector2 ActorSize = new(16, 16);

    [Fact]
    public void ExplicitProtectionIsBoundedAndKeepsTheLongerWindow()
    {
        var receiver = new ImpactReceiver(TimeSpan.FromMilliseconds(900));
        var health = new HealthState(100);
        Assert.Throws<ArgumentOutOfRangeException>(() => receiver.Protect(TimeSpan.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => receiver.Protect(TimeSpan.FromMilliseconds(901)));
        receiver.Protect(TimeSpan.FromMilliseconds(500));
        Assert.True(receiver.Receive(health, 5).Blocked);
        Assert.Equal(100, health.CurrentHealth);
        receiver.Advance(TimeSpan.FromMilliseconds(500));
        Assert.True(receiver.Receive(health, 5).Accepted);
        receiver.Protect(TimeSpan.FromMilliseconds(500));
        Assert.Equal(TimeSpan.FromMilliseconds(900), receiver.RemainingInvulnerability);
    }

    [Fact]
    public void ImpactWindowStartsOnlyAfterAcceptedDamageAndBlocksDuringItsDuration()
    {
        var health = new HealthState(100);
        var receiver = new ImpactReceiver(TimeSpan.FromMilliseconds(900));

        ImpactResult first = receiver.Receive(health, 5);
        Assert.True(first.Accepted);
        Assert.Equal(5, first.AppliedDamage);
        Assert.Equal(95, health.CurrentHealth);
        Assert.True(receiver.IsInvulnerable);

        ImpactResult blocked = receiver.Receive(health, 50);
        Assert.True(blocked.Blocked);
        Assert.Equal(0, blocked.AppliedDamage);
        Assert.Equal(95, health.CurrentHealth);
        Assert.Equal(TimeSpan.FromMilliseconds(900), receiver.RemainingInvulnerability);

        receiver.Advance(TimeSpan.FromMilliseconds(899));
        Assert.True(receiver.IsInvulnerable);
        receiver.Advance(TimeSpan.FromMilliseconds(10));
        Assert.False(receiver.IsInvulnerable);
        Assert.Equal(TimeSpan.Zero, receiver.RemainingInvulnerability);

        ImpactResult second = receiver.Receive(health, 5);
        Assert.True(second.Accepted);
        Assert.Equal(90, health.CurrentHealth);
    }

    [Fact]
    public void BlockedOrAlreadyDefeatedHitsDoNotStartOrRestartWindow()
    {
        var health = new HealthState(2);
        var receiver = new ImpactReceiver(TimeSpan.FromMilliseconds(100));
        ImpactResult lethal = receiver.Receive(health, 10);
        Assert.True(lethal.Defeated);
        Assert.True(health.IsDefeated);
        Assert.Equal(0, health.CurrentHealth);

        receiver.Advance(TimeSpan.FromMilliseconds(100));
        ImpactResult afterDeath = receiver.Receive(health, 1);
        Assert.Equal(ImpactStatus.AlreadyDefeated, afterDeath.Status);
        Assert.False(afterDeath.Accepted);
        Assert.Equal(0, health.CurrentHealth);

        receiver.Reset();
        Assert.False(receiver.IsInvulnerable);
        Assert.Throws<ArgumentOutOfRangeException>(() => new ImpactReceiver(TimeSpan.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => receiver.Advance(TimeSpan.FromMilliseconds(-1)));
    }

    [Fact]
    public void RecoilConsumesDistanceOverTimeAndStopsAtImpulseEnd()
    {
        var world = new TestCollision(20, 20);
        var recoil = new RecoilMotion();
        recoil.Start(new Vector2(1, 0), new Vector2(0, 1), 12f, TimeSpan.FromMilliseconds(150));
        var start = new Vector2(32, 32);

        RecoilStepResult first = recoil.Advance(start, ActorSize, world, TimeSpan.FromMilliseconds(75));
        Assert.False(first.Completed);
        Assert.Equal(6f, first.DistanceMoved, precision: 3);
        Assert.Equal(38f, first.Position.X, precision: 3);

        RecoilStepResult second = recoil.Advance(first.Position, ActorSize, world, TimeSpan.FromMilliseconds(75));
        Assert.True(second.Completed);
        Assert.Equal(6f, second.DistanceMoved, precision: 3);
        Assert.Equal(44f, second.Position.X, precision: 3);
        Assert.False(recoil.IsActive);

        RecoilStepResult after = recoil.Advance(second.Position, ActorSize, world, TimeSpan.FromSeconds(10));
        Assert.True(after.Completed);
        Assert.Equal(second.Position, after.Position);
    }

    [Fact]
    public void RecoilCannotCrossWallEvenWithLargeElapsedAndRevertsBlockedStep()
    {
        var world = new TestCollision(20, 20);
        world.SetSolid(new Point(3, 2));
        var recoil = new RecoilMotion();
        recoil.Start(new Vector2(1, 0), new Vector2(0, 1), 32f, TimeSpan.FromMilliseconds(100));
        RecoilStepResult result = recoil.Advance(new Vector2(8, 32), ActorSize, world, TimeSpan.FromSeconds(5));

        Assert.True(result.Completed);
        Assert.True(result.Blocked);
        Assert.Equal(32f, result.Position.X, precision: 3);
        Assert.True(result.Position.X + ActorSize.X <= 48f);
        Assert.False(recoil.IsActive);
    }

    [Fact]
    public void RecoilInstancesAreIsolatedAndZeroDirectionUsesDeterministicFallback()
    {
        var world = new TestCollision(20, 20);
        var left = new RecoilMotion();
        var right = new RecoilMotion();
        left.Start(new Vector2(-1, 0), new Vector2(0, 1), 4f, TimeSpan.FromMilliseconds(100));
        right.Start(new Vector2(0, 0), new Vector2(0, 1), 4f, TimeSpan.FromMilliseconds(100));

        RecoilStepResult leftResult = left.Advance(new Vector2(64, 64), ActorSize, world, TimeSpan.FromMilliseconds(100));
        RecoilStepResult rightResult = right.Advance(new Vector2(64, 64), ActorSize, world, TimeSpan.FromMilliseconds(100));
        Assert.Equal(60f, leftResult.Position.X, precision: 3);
        Assert.Equal(64f, leftResult.Position.Y, precision: 3);
        Assert.Equal(64f, rightResult.Position.X, precision: 3);
        Assert.Equal(68f, rightResult.Position.Y, precision: 3);
    }

    [Fact]
    public void StartingAnotherImpulseReplacesInsteadOfAccumulatingVelocity()
    {
        var world = new TestCollision(20, 20);
        var recoil = new RecoilMotion();
        recoil.Start(new Vector2(1, 0), new Vector2(0, 1), 20f, TimeSpan.FromMilliseconds(100));
        recoil.Start(new Vector2(1, 0), new Vector2(0, 1), 4f, TimeSpan.FromMilliseconds(100));
        RecoilStepResult result = recoil.Advance(new Vector2(32, 32), ActorSize, world, TimeSpan.FromMilliseconds(100));
        Assert.True(result.Completed);
        Assert.Equal(36f, result.Position.X, precision: 3);
    }

    private sealed class TestCollision : ICollisionSource
    {
        private readonly HashSet<Point> _solid = [];

        public TestCollision(int width, int height)
        {
            PixelSize = new Point(width * 16, height * 16);
        }

        public Point TileSize => new(16, 16);
        public Point PixelSize { get; }

        public void SetSolid(Point tile) => _solid.Add(tile);
        public bool IsSolid(int column, int row) => _solid.Contains(new Point(column, row));
    }
}
