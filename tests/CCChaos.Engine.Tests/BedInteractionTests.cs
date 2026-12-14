using CCChaos.Engine.Collision;
using CCChaos.Game;
using CCChaos.Game.Combat;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class BedInteractionTests
{
    private static DayTransitionTestWorld NewWorld() => new();

    private static DynamicObstacleGrid FarmhouseGrid(MapAssets.Definition farmhouse)
    {
        var grid = new DynamicObstacleGrid(farmhouse.Map);
        MapAssets.PropPlacement bed = BedInteraction.FindBed(farmhouse)!;
        int tileSize = farmhouse.Map.TileSize.X;
        grid.AddObstacle(
            new Point((int)MathF.Floor(bed.Position.X / tileSize), (int)MathF.Floor(bed.Position.Y / tileSize)),
            new Point((int)MathF.Ceiling(bed.Definition.FootprintSize.X / tileSize),
                (int)MathF.Ceiling(bed.Definition.FootprintSize.Y / tileSize)));
        return grid;
    }

    [Fact]
    public void FarmhouseBedIsFoundByStableIdAndFarmHasNoBed()
    {
        DayTransitionTestWorld world = NewWorld();

        MapAssets.PropPlacement? bed = BedInteraction.FindBed(world.Maps[1]);
        Assert.NotNull(bed);
        Assert.Equal(BedInteraction.FarmhouseBedId, bed!.Id);
        Assert.Null(BedInteraction.FindBed(world.Maps[0]));
    }

    [Fact]
    public void PlayerAtSleepPointCanReachTheBedWithLineOfSight()
    {
        DayTransitionTestWorld world = NewWorld();
        MapAssets.Definition farmhouse = world.Maps[1];
        Vector2 center = farmhouse.SleepPoint!.Value + new Vector2(8);

        Assert.True(BedInteraction.CanInteract(farmhouse, center, new Vector2(16, 32), 16, 40,
            (_, _) => true));
    }

    [Theory]
    [InlineData(136, 112)]
    [InlineData(104, 112)]
    [InlineData(64, 96)]
    public void RealFarmhouseCollisionAllowsInteractionFromAdjacentSides(int x, int y)
    {
        DayTransitionTestWorld world = NewWorld();
        MapAssets.Definition farmhouse = world.Maps[1];
        DynamicObstacleGrid grid = FarmhouseGrid(farmhouse);

        Assert.True(BedInteraction.CanInteract(farmhouse, new Vector2(x, y), new Vector2(16, 32), 16, 40,
            (from, to) => CombatActionExecutor.HasLineOfSight(grid, from, to)));
    }

    [Fact]
    public void SightTargetStaysOutsideTheSolidBedFootprint()
    {
        DayTransitionTestWorld world = NewWorld();
        MapAssets.Definition farmhouse = world.Maps[1];
        MapAssets.PropPlacement bed = BedInteraction.FindBed(farmhouse)!;
        var bedBounds = new Rectangle((int)bed.Position.X, (int)bed.Position.Y,
            (int)bed.Definition.FootprintSize.X, (int)bed.Definition.FootprintSize.Y);
        Vector2? sightTarget = null;

        Assert.True(BedInteraction.CanInteract(farmhouse, new Vector2(136, 112), new Vector2(16, 32), 16, 40,
            (_, to) =>
            {
                sightTarget = to;
                return true;
            }));
        Assert.NotNull(sightTarget);
        Assert.False(bedBounds.Contains(sightTarget!.Value.ToPoint()));
    }

    [Fact]
    public void FarPlayerOrBlockedSightCannotInteract()
    {
        DayTransitionTestWorld world = NewWorld();
        MapAssets.Definition farmhouse = world.Maps[1];
        Vector2 center = farmhouse.SleepPoint!.Value + new Vector2(8);

        Assert.False(BedInteraction.CanInteract(farmhouse, Vector2.Zero, new Vector2(16, 32), 16, 40,
            (_, _) => true));
        Assert.False(BedInteraction.CanInteract(farmhouse, center, new Vector2(16, 32), 16, 40,
            (_, _) => false));
    }

    [Fact]
    public void SleepPointFallbackKeepsLegacyMapsWorking()
    {
        var sleepPoint = new Vector2(128, 96);
        var playerSize = new Vector2(16, 32);

        Assert.True(BedInteraction.CanInteract(bed: null, sleepPoint, new Vector2(136, 104),
            playerSize, 16, 40, (_, _) => false));
        Assert.False(BedInteraction.CanInteract(bed: null, sleepPoint, Vector2.Zero,
            playerSize, 16, 40, (_, _) => true));
        Assert.False(BedInteraction.CanInteract(bed: null, sleepPoint: null, new Vector2(136, 104),
            playerSize, 16, 40, (_, _) => true));
    }

    [Fact]
    public void InvalidRangeOrTileSizeIsRejected()
    {
        DayTransitionTestWorld world = NewWorld();
        MapAssets.Definition farmhouse = world.Maps[1];
        Vector2 center = farmhouse.SleepPoint!.Value + new Vector2(8);

        Assert.False(BedInteraction.CanInteract(farmhouse, center, new Vector2(16, 32), 0, 40,
            (_, _) => true));
        Assert.False(BedInteraction.CanInteract(farmhouse, center, new Vector2(16, 32), 16, 0,
            (_, _) => true));
    }
}
