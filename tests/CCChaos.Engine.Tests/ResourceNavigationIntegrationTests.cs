using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CCChaos.Engine.Maps;
using CCChaos.Engine.Navigation;
using CCChaos.Game;
using CCChaos.Game.Farming;
using CCChaos.Game.Resources;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>Confirma que o mesmo collider reidratado invalida e refaz a rota de um seguidor existente.</summary>
public sealed class ResourceNavigationIntegrationTests
{
    [Fact]
    public void RemovingResourceOpensGapAndNavigatorReplansThroughInvalidation()
    {
        JsonObject mapData = MapTestData.Create(width: 7, height: 5);
        for (int y = 0; y < 5; y++)
            if (y != 2) MapTestData.SetSolid(mapData, 3, y);
        TileMap map = MapTestData.Read(mapData);
        ResourceCatalog catalog = ReadCatalog();
        var harness = new ResourceGameplayHarness(map, catalog, "test");
        var navigator = new NpcPatrolNavigator(harness.Grid, new Vector2(16, 32),
            new Vector2(16, 16), 64);
        var executor = new ResourceActionExecutor(harness.Session, harness.Farming,
            harness.Hydrator, "test", navigator.Invalidate, () => { });
        ResourceState rock = harness.Session.Get("test.rock");

        navigator.Advance(new Vector2(16, 32), 1f);
        Assert.Equal(GridPathStatus.Unreachable, navigator.LastPathStatus);
        int plans = navigator.PlanCount;

        Assert.True(executor.Execute(rock, FarmingItemIds.Pickaxe).StateChanged);
        Assert.False(harness.Grid.IsSolid(3, 2));
        navigator.Advance(new Vector2(16, 32), 1f);

        Assert.Equal(GridPathStatus.Found, navigator.LastPathStatus);
        Assert.True(navigator.PlanCount > plans);
    }

    private static ResourceCatalog ReadCatalog()
    {
        string json = JsonSerializer.Serialize(new
        {
            version = ResourceCatalog.CurrentVersion,
            types = new[]
            {
                new
                {
                    id = "rock",
                    displayName = "Pedra",
                    intactHits = 1,
                    stumpHits = 0,
                    toolItemId = FarmingItemIds.Pickaxe,
                    intactReward = new { itemId = FarmingItemIds.Stone, quantity = 1 },
                },
            },
            instances = new[]
            {
                new
                {
                    id = "test.rock",
                    areaId = "test",
                    typeId = "rock",
                    visual = new { layerId = "Rock", tileX = 3, tileY = 2, width = 1, height = 1, stumpRows = 0 },
                    blockingCells = new[] { new { x = 3, y = 2 } },
                },
            },
        });
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        return ResourceCatalog.ReadDocument(stream);
    }
}
