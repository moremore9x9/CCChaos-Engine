using CCChaos.Engine.Entities;
using CCChaos.Engine.Targeting;
using CCChaos.Game.Farming;
using CCChaos.Game.Resources;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Prova a tolerância lateral do alvo de ferramenta: o alcance frontal não cresce, mas a
/// célula perpendicular ao facing aceita o recurso quando a ferramenta é a correta.
/// </summary>
public sealed class ResourceTargetingTests
{
    private const string Area = "farm";

    private static ResourceGameplayHarness NewHarness() =>
        new(ResourceGameplayHarness.LoadFarmMap(), ResourceGameplayHarness.LoadCatalog(), Area);

    private static TileTarget Target(ResourceGameplayHarness harness, Entity player, Point facing)
    {
        TileTarget? target = harness.Resolver.GetDirectionalTarget(player, facing);
        Assert.NotNull(target);
        return target.Value;
    }

    [Fact]
    public void TreeFromBelowLeftOrRightUsesTheLateralTrunkCell()
    {
        ResourceGameplayHarness harness = NewHarness();
        ResourceState tree = harness.Session.Get("farm.tree.west_b");
        Entity player = harness.AddPlayer(2, 26);

        TileTarget left = Target(harness, player, new Point(0, -1));
        Assert.Equal(new Point(2, 25), left.TilePosition);
        Assert.False(harness.Session.TryGetAt(Area, 2, 25, out _));
        Assert.True(ResourceTargeting.TryGet(harness.Session, Area, left.TilePosition,
            new Point(0, -1), FarmingItemIds.Axe, out ResourceState? targeted));
        Assert.Same(tree, targeted);

        player.Position = new Vector2(4 * 16, 26 * 16);
        TileTarget right = Target(harness, player, new Point(0, -1));
        Assert.Equal(new Point(4, 25), right.TilePosition);
        Assert.True(ResourceTargeting.TryGet(harness.Session, Area, right.TilePosition,
            new Point(0, -1), FarmingItemIds.Axe, out targeted));
        Assert.Same(tree, targeted);

        player.Position = new Vector2(1 * 16, 26 * 16);
        TileTarget far = Target(harness, player, new Point(0, -1));
        Assert.Equal(new Point(1, 25), far.TilePosition);
        Assert.False(ResourceTargeting.TryGet(harness.Session, Area, far.TilePosition,
            new Point(0, -1), FarmingItemIds.Axe, out _),
            "Duas células laterais continuam fora do alcance.");

        player.Position = new Vector2(2 * 16, 26 * 16);
        Assert.False(ResourceTargeting.TryGet(harness.Session, Area, left.TilePosition,
            new Point(0, -1), FarmingItemIds.Hoe, out _),
            "Ferramenta errada não ganha tolerância lateral.");
    }

    [Fact]
    public void TreeFromSideRowsUsesTheTrunkColumnWithoutForwardReach()
    {
        ResourceGameplayHarness harness = NewHarness();
        ResourceState tree = harness.Session.Get("farm.tree.west_b");
        Entity player = harness.AddPlayer(2, 24);

        TileTarget upperSide = Target(harness, player, new Point(1, 0));
        Assert.Equal(new Point(3, 24), upperSide.TilePosition);
        Assert.False(harness.Session.TryGetAt(Area, 3, 24, out _));
        Assert.True(ResourceTargeting.TryGet(harness.Session, Area, upperSide.TilePosition,
            new Point(1, 0), FarmingItemIds.Axe, out ResourceState? targeted));
        Assert.Same(tree, targeted);

        player.Position = new Vector2(1 * 16, 25 * 16);
        TileTarget forward = Target(harness, player, new Point(1, 0));
        Assert.Equal(new Point(2, 25), forward.TilePosition);
        Assert.False(ResourceTargeting.TryGet(harness.Session, Area, forward.TilePosition,
            new Point(1, 0), FarmingItemIds.Axe, out _),
            "A célula seguinte no facing não é tolerância lateral.");
    }

    [Fact]
    public void RockFromPerpendicularSidesUsesTheSingleBlockingCell()
    {
        ResourceGameplayHarness harness = NewHarness();
        ResourceState rock = harness.Session.Get("farm.rock.west");
        Entity player = harness.AddPlayer(5, 26);

        TileTarget upper = Target(harness, player, new Point(-1, 0));
        Assert.Equal(new Point(4, 26), upper.TilePosition);
        Assert.False(harness.Session.TryGetAt(Area, 4, 26, out _));
        Assert.True(ResourceTargeting.TryGet(harness.Session, Area, upper.TilePosition,
            new Point(-1, 0), FarmingItemIds.Pickaxe, out ResourceState? targeted));
        Assert.Same(rock, targeted);

        player.Position = new Vector2(5 * 16, 28 * 16);
        TileTarget lower = Target(harness, player, new Point(-1, 0));
        Assert.Equal(new Point(4, 28), lower.TilePosition);
        Assert.True(ResourceTargeting.TryGet(harness.Session, Area, lower.TilePosition,
            new Point(-1, 0), FarmingItemIds.Pickaxe, out targeted));
        Assert.Same(rock, targeted);

        Assert.False(ResourceTargeting.TryGet(harness.Session, Area, upper.TilePosition,
            new Point(-1, 0), FarmingItemIds.Axe, out _),
            "Machado não ganha a tolerância da picareta.");

        player.Position = new Vector2(2 * 16, 27 * 16);
        TileTarget forward = Target(harness, player, new Point(1, 0));
        Assert.Equal(new Point(3, 27), forward.TilePosition);
        Assert.False(ResourceTargeting.TryGet(harness.Session, Area, forward.TilePosition,
            new Point(1, 0), FarmingItemIds.Pickaxe, out _),
            "A pedra continua a duas células no eixo frontal.");
    }

    [Fact]
    public void ExactTargetKeepsWrongToolFeedbackAndDiagonalFacingDoesNotExpand()
    {
        ResourceGameplayHarness harness = NewHarness();
        Entity player = harness.AddPlayer(2, 25);
        TileTarget exact = Target(harness, player, new Point(1, 0));

        Assert.True(ResourceTargeting.TryGet(harness.Session, Area, exact.TilePosition,
            new Point(1, 0), FarmingItemIds.Hoe, out ResourceState? targeted),
            "O alvo exato continua chegando ao executor para reportar ferramenta errada.");
        Assert.Equal("farm.tree.west_b", targeted!.Instance.Id);

        Assert.False(ResourceTargeting.TryGet(harness.Session, Area, new Point(2, 25),
            new Point(1, 1), FarmingItemIds.Axe, out _));
        Assert.False(ResourceTargeting.TryGet(harness.Session, Area, new Point(2, 25),
            Point.Zero, FarmingItemIds.Axe, out _));
    }

    [Fact]
    public void LateralRockTargetReachesTheProductionExecutorAndClearsOnlyItsCell()
    {
        ResourceGameplayHarness harness = NewHarness();
        ResourceState rock = harness.Session.Get("farm.rock.west");
        Entity player = harness.AddPlayer(5, 28);
        TileTarget lateral = Target(harness, player, new Point(-1, 0));

        Assert.True(ResourceTargeting.TryGet(harness.Session, Area, lateral.TilePosition,
            new Point(-1, 0), FarmingItemIds.Pickaxe, out ResourceState? targeted));
        Assert.Same(rock, targeted);

        ResourceActionResult result = harness.Execute(targeted!, FarmingItemIds.Pickaxe);
        Assert.True(result.StateChanged);
        Assert.Equal(ResourceStage.Removed, rock.Stage);
        Assert.Equal(1, harness.Farming.Inventory.Count(FarmingItemIds.Stone));
        Assert.False(harness.Grid.IsSolid(4, 27));
        Assert.Equal(1, harness.Invalidations);
        Assert.Equal(1, harness.Rebuilds);
    }

    [Fact]
    public void RemovedResourcesAreNoLongerLateralTargets()
    {
        ResourceGameplayHarness harness = NewHarness();
        ResourceState rock = harness.Session.Get("farm.rock.west");
        Assert.True(harness.Execute(rock, FarmingItemIds.Pickaxe).StateChanged);

        Assert.False(ResourceTargeting.TryGet(harness.Session, Area, new Point(4, 26),
            new Point(-1, 0), FarmingItemIds.Pickaxe, out _));
    }
}
