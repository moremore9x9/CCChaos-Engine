using CCChaos.Engine.Entities;
using CCChaos.Engine.Targeting;
using CCChaos.Game.Farming;
using CCChaos.Game.Resources;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Prova o caminho usado por <c>DemoScene</c>: catálogo/mapa autorados, alvo cardinal real,
/// inventário, pré-validação da recompensa e reidratação da colisão após a mutação.
/// </summary>
public sealed class ResourceGameplayIntegrationTests
{
    private const string Area = "farm";

    [Fact]
    public void ProductionPathCutsTreeAndStumpWithExactLootAndCollision()
    {
        var harness = new ResourceGameplayHarness(ResourceGameplayHarness.LoadFarmMap(),
            ResourceGameplayHarness.LoadCatalog(), Area);
        ResourceState tree = harness.Session.Get("farm.tree.west_b");
        Assert.Equal(0, tree.VisibleMinimumRow);
        Entity player = harness.AddPlayer(2, 25);
        TileTarget? target = harness.Resolver.GetDirectionalTarget(player, new Point(1, 0));
        Assert.NotNull(target);
        Assert.Equal(new Point(3, 25), target.Value.TilePosition);
        Assert.True(harness.Session.TryGetAt(Area, 3, 25, out ResourceState? targeted));
        Assert.Same(tree, targeted);

        for (int hit = 1; hit <= 9; hit++)
        {
            ResourceActionResult result = harness.Execute(tree, FarmingItemIds.Axe);
            Assert.False(result.StateChanged);
            Assert.Equal(10 - hit, tree.RemainingHits);
            Assert.Equal(0, harness.Farming.Inventory.Count(FarmingItemIds.Wood));
        }
        Assert.Equal(9, harness.Session.Version);

        ResourceActionResult stump = harness.Execute(tree, FarmingItemIds.Axe);
        Assert.True(stump.StateChanged);
        Assert.Equal(ResourceStage.Stump, tree.Stage);
        Assert.Equal(5, tree.RemainingHits);
        Assert.Equal(12, harness.Farming.Inventory.Count(FarmingItemIds.Wood));
        Assert.Equal(tree.Instance.Visual.StumpMinimumRow, tree.VisibleMinimumRow);
        Assert.True(harness.Grid.IsSolid(3, 25));
        Assert.Equal(1, harness.Invalidations);
        Assert.Equal(1, harness.Rebuilds);

        Assert.Equal(ResourceHitResult.WrongTool,
            harness.Session.ApplyHit("farm.tree.west_b", FarmingItemIds.Pickaxe).Result);
        Assert.Equal(10, harness.Session.Version);
        Assert.Equal(12, harness.Farming.Inventory.Count(FarmingItemIds.Wood));

        for (int hit = 1; hit <= 4; hit++)
        {
            ResourceActionResult result = harness.Execute(tree, FarmingItemIds.Axe);
            Assert.False(result.StateChanged);
            Assert.Equal(5 - hit, tree.RemainingHits);
            Assert.Equal(12, harness.Farming.Inventory.Count(FarmingItemIds.Wood));
        }

        ResourceActionResult removed = harness.Execute(tree, FarmingItemIds.Axe);
        Assert.True(removed.StateChanged);
        Assert.Equal(ResourceStage.Removed, tree.Stage);
        Assert.Null(tree.VisibleMinimumRow);
        Assert.Equal(17, harness.Farming.Inventory.Count(FarmingItemIds.Wood));
        Assert.False(harness.Grid.IsSolid(3, 25));
        Assert.True(harness.Grid.IsSolid(9, 19), "A cerca estática permanece intacta.");
        Assert.Equal(2, harness.Invalidations);
        Assert.Equal(2, harness.Rebuilds);

        int version = harness.Session.Version;
        ResourceActionResult again = harness.Execute(tree, FarmingItemIds.Axe);
        Assert.False(again.StateChanged);
        Assert.Equal(version, harness.Session.Version);
    }

    [Fact]
    public void ProductionPathBreaksRockAndRejectsWrongToolAndOutOfRangeTarget()
    {
        var harness = new ResourceGameplayHarness(ResourceGameplayHarness.LoadFarmMap(),
            ResourceGameplayHarness.LoadCatalog(), Area);
        ResourceState rock = harness.Session.Get("farm.rock.west");
        Entity far = harness.AddPlayer(2, 27);
        TileTarget? nearTarget = harness.Resolver.GetDirectionalTarget(far, new Point(1, 0));
        Assert.NotNull(nearTarget);
        Assert.Equal(new Point(3, 27), nearTarget.Value.TilePosition);
        Assert.False(harness.Session.TryGetAt(Area, 3, 27, out _),
            "A pedra está a duas células, fora do alcance direcional padrão.");
        Assert.Equal(0, harness.Session.Version);

        Entity adjacent = harness.AddPlayer(3, 27);
        TileTarget? rockTarget = harness.Resolver.GetDirectionalTarget(adjacent, new Point(1, 0));
        Assert.NotNull(rockTarget);
        Assert.Equal(new Point(4, 27), rockTarget.Value.TilePosition);
        Assert.True(harness.Session.TryGetAt(Area, 4, 27, out ResourceState? targeted));
        Assert.Same(rock, targeted);
        Assert.True(harness.Grid.IsSolid(4, 27));
        Assert.True(harness.Grid.IsSolid(5, 27));

        Assert.Equal(ResourceHitResult.WrongTool,
            harness.Session.ApplyHit("farm.rock.west", FarmingItemIds.Axe).Result);
        Assert.Equal(0, harness.Session.Version);
        Assert.Equal(0, harness.Farming.Inventory.Count(FarmingItemIds.Stone));

        ResourceActionResult result = harness.Execute(rock, FarmingItemIds.Pickaxe);
        Assert.True(result.StateChanged);
        Assert.Equal(ResourceStage.Removed, rock.Stage);
        Assert.Equal(1, harness.Farming.Inventory.Count(FarmingItemIds.Stone));
        Assert.False(harness.Grid.IsSolid(4, 27));
        Assert.False(harness.Grid.IsSolid(5, 27));
        Assert.Equal(1, harness.Invalidations);
        Assert.Equal(1, harness.Rebuilds);

        ResourceActionResult again = harness.Execute(rock, FarmingItemIds.Pickaxe);
        Assert.False(again.StateChanged);
        Assert.Equal(1, harness.Session.Version);
    }
}
