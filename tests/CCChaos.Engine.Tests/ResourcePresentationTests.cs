using CCChaos.Game;
using CCChaos.Game.Farming;
using CCChaos.Game.Resources;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class ResourcePresentationTests
{
    private static ResourceGameplayHarness NewHarness() =>
        new(ResourceGameplayHarness.LoadFarmMap(), ResourceGameplayHarness.LoadCatalog(), "farm");

    [Fact]
    public void CommonRocksUseCompactPresentationOverTheirSingleBlockingCell()
    {
        ResourceGameplayHarness harness = NewHarness();
        ResourceState[] rocks = harness.Session.ForArea("farm")
            .Where(resource => resource.Type.Id == "rock").ToArray();

        Assert.NotEmpty(rocks);
        foreach (ResourceState rock in rocks)
        {
            Assert.Equal(2, ResourcePresentation.Divisor(rock));
            Assert.Equal(2, rock.Instance.Visual.Width);
            Assert.Equal(2, rock.Instance.Visual.Height);
            Assert.Single(rock.Instance.BlockingCells);

            Rectangle bounds = ResourcePresentation.CompactBounds(rock.Instance.Visual, 16);
            ResourceCell blocking = rock.Instance.BlockingCells[0];
            Assert.Equal(blocking.X * 16, bounds.X);
            Assert.Equal(blocking.Y * 16, bounds.Y);
            Assert.Equal(16, bounds.Width);
            Assert.Equal(16, bounds.Height);

            var cells = new List<Rectangle>();
            for (int row = rock.Instance.Visual.TileY;
                 row < rock.Instance.Visual.TileY + rock.Instance.Visual.Height; row++)
            for (int column = rock.Instance.Visual.TileX;
                 column < rock.Instance.Visual.TileX + rock.Instance.Visual.Width; column++)
                cells.Add(ResourcePresentation.CellDestination(rock.Instance.Visual, column, row, 16, 2));

            Assert.Equal(4, cells.Count);
            Assert.All(cells, cell => Assert.Equal(8, cell.Width));
            Assert.Equal(bounds, Rectangle.Union(Rectangle.Union(cells[0], cells[3]), Rectangle.Union(cells[1], cells[2])));
        }
    }

    [Fact]
    public void TreesKeepNativePresentationAndStumpUsesAbsoluteRow()
    {
        ResourceGameplayHarness harness = NewHarness();
        ResourceState tree = harness.Session.Get("farm.tree.west_b");

        Assert.Equal(1, ResourcePresentation.Divisor(tree));
        int intactMinimum = ResourcePresentation.AbsoluteMinimumRow(tree.Instance.Visual,
            tree.VisibleMinimumRow!.Value);
        Assert.Equal(tree.Instance.Visual.TileY, intactMinimum);

        for (int hit = 1; hit < tree.Type.IntactHits; hit++)
            Assert.False(harness.Execute(tree, FarmingItemIds.Axe).StateChanged);
        Assert.True(harness.Execute(tree, FarmingItemIds.Axe).StateChanged);

        Assert.Equal(ResourceStage.Stump, tree.Stage);
        int stumpMinimum = ResourcePresentation.AbsoluteMinimumRow(tree.Instance.Visual,
            tree.VisibleMinimumRow!.Value);
        Assert.Equal(tree.Instance.Visual.TileY + tree.Instance.Visual.StumpMinimumRow, stumpMinimum);
        Assert.False(stumpMinimum - 1 >= stumpMinimum);
        Assert.True(tree.Instance.Visual.TileY + tree.Instance.Visual.Height - 1 >= stumpMinimum);
    }
}
