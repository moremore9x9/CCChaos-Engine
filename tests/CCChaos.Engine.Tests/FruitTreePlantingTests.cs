using CCChaos.Engine.Collision;
using CCChaos.Engine.Maps;
using CCChaos.Game.Farming;
using CCChaos.Game.Farming.FruitTrees;
using CCChaos.Game.Farming.Greenhouse;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Regressões do plantio real de árvores frutíferas da Fase 28: gate de UseTool, solo não
/// arado da fazenda, bloqueios 3x3, consumo de muda e regras da estufa. Usa mapa, farming e
/// colisão reais sem GraphicsDevice.
/// </summary>
public sealed class FruitTreePlantingTests
{
    private const string Farm = "farm";
    private const string Greenhouse = GreenhouseDefinition.AreaId;

    private static TileMap LoadMap(string name) =>
        TiledMapReader.Load(Path.Combine(FarmingTestData.ContentRoot(), "Content", "Maps", name));

    private static FarmingSession NewSession(ItemCatalog items, CropCatalog crops,
        FarmlandCatalog farmland, FarmingMessages messages) =>
        FarmingSession.CreateStarting(items, crops, farmland, messages);

    private static List<Point> FindClearFarmSites(TileMap map, DynamicObstacleGrid grid,
        FarmlandCatalog farmland, int count)
    {
        var sites = new List<Point>();
        foreach (FarmRegionDefinition region in farmland.Regions)
        {
            if (!string.Equals(region.AreaId, Farm, StringComparison.Ordinal)) continue;
            for (int y = region.TileY + 1; y < region.TileY + region.Height - 1; y++)
            for (int x = region.TileX + 1; x < region.TileX + region.Width - 1; x++)
            {
                bool clear = true;
                for (int offsetY = -1; offsetY <= 1 && clear; offsetY++)
                for (int offsetX = -1; offsetX <= 1; offsetX++)
                {
                    if (grid.IsSolid(x + offsetX, y + offsetY))
                    {
                        clear = false;
                        break;
                    }
                }
                if (!clear) continue;
                if (sites.Exists(existing => Math.Abs(existing.X - x) <= 2 && Math.Abs(existing.Y - y) <= 2))
                    continue;
                sites.Add(new Point(x, y));
                if (sites.Count == count) return sites;
            }
        }
        throw new InvalidOperationException("Não há 3x3 livres suficientes na Fazenda.");
    }

    [Fact]
    public void ToolActionGateAcceptsSaplingAndFertilizer()
    {
        Assert.True(FarmingActions.AcceptsToolAction(ItemCategory.Tool));
        Assert.True(FarmingActions.AcceptsToolAction(ItemCategory.Seed));
        Assert.True(FarmingActions.AcceptsToolAction(ItemCategory.Fertilizer));
        Assert.True(FarmingActions.AcceptsToolAction(ItemCategory.Sprinkler));
        Assert.True(FarmingActions.AcceptsToolAction(ItemCategory.Sapling));
        Assert.False(FarmingActions.AcceptsToolAction(ItemCategory.Produce));
        Assert.False(FarmingActions.AcceptsToolAction(ItemCategory.Weapon));
    }

    [Fact]
    public void PlantingSucceedsOnUntilledFarmMapGroundAndConsumesOneSapling()
    {
        ItemCatalog items = FarmingTestData.Items();
        CropCatalog crops = FarmingTestData.Crops();
        FarmlandCatalog farmland = FarmingTestData.Farmland();
        FarmingMessages messages = FarmingTestData.Messages();
        FarmingSession farming = NewSession(items, crops, farmland, messages);
        FruitTreeCollection collection = FruitTreeCollection.Create();
        FruitTreeDefinition apple = FruitTreeCatalog.Default.Get("apple");
        TileMap map = LoadMap("Farm.tmj");
        var grid = new DynamicObstacleGrid(map);
        List<Point> sites = FindClearFarmSites(map, grid, farmland, 3);
        Point site = sites[0];
        Assert.True(farming.IsFarmland(Farm, site.X, site.Y));
        Assert.False(farming.State.GetTile(Farm, site.X, site.Y).IsTilled);
        Assert.Equal(2, farming.Inventory.Add(apple.SaplingItemId, 2, items));

        bool planted = FruitTreePlanting.TryPlant(farming, collection, apple, Farm, site,
            greenhouse: false, GreenhouseState.Default,
            (x, y) => grid.IsSolid(x, y));

        Assert.True(planted);
        Assert.Equal(1, farming.Inventory.Count(apple.SaplingItemId));
        Assert.Equal(1, collection.Count);
        FruitTreeState tree = Assert.IsType<FruitTreeState>(collection.FindAt(Farm, site.X, site.Y));
        Assert.Equal(0, tree.GrowthProgress);
        Assert.Equal(0, tree.PlantedDay);
        Assert.Equal(CropQuality.Normal, tree.SaplingQuality);

        Assert.True(FruitTreePlanting.TryPlant(farming, collection, apple, Farm,
            sites[1], greenhouse: false, GreenhouseState.Default,
            (x, y) => grid.IsSolid(x, y)));
        Assert.Equal(0, farming.Inventory.Count(apple.SaplingItemId));
        Assert.Equal(2, collection.Count);
        Assert.False(FruitTreePlanting.TryPlant(farming, collection, apple, Farm,
            sites[2], greenhouse: false, GreenhouseState.Default,
            (x, y) => grid.IsSolid(x, y)));
        Assert.Equal(2, collection.Count);
    }

    [Fact]
    public void PlantingRejectsTilledOrBlockedFootprintOrOverlapWithoutConsumingSapling()
    {
        ItemCatalog items = FarmingTestData.Items();
        CropCatalog crops = FarmingTestData.Crops();
        FarmlandCatalog farmland = FarmingTestData.Farmland();
        FarmingMessages messages = FarmingTestData.Messages();
        FarmingSession farming = NewSession(items, crops, farmland, messages);
        FruitTreeCollection collection = FruitTreeCollection.Create();
        FruitTreeDefinition apple = FruitTreeCatalog.Default.Get("apple");
        TileMap map = LoadMap("Farm.tmj");
        var grid = new DynamicObstacleGrid(map);
        List<Point> sites = FindClearFarmSites(map, grid, farmland, 4);
        Point site = sites[0];
        Assert.Equal(2, farming.Inventory.Add(apple.SaplingItemId, 2, items));

        // Solo arado: a Wiki exige plantio direto em solo não arado.
        farming.State.SetTile(Farm, site.X, site.Y, FarmTileState.Untilled.Till(), crops, farmland);
        Assert.True(farming.State.GetTile(Farm, site.X, site.Y).IsTilled);
        Assert.False(FruitTreePlanting.TryPlant(farming, collection, apple, Farm, site,
            greenhouse: false, GreenhouseState.Default, (x, y) => grid.IsSolid(x, y)));
        Assert.Equal(2, farming.Inventory.Count(apple.SaplingItemId));
        Assert.Equal(0, collection.Count);

        // Um tile do 3x3 bloqueado recusa sem consumir.
        Point clear = sites[1];
        Assert.False(FruitTreePlanting.TryPlant(farming, collection, apple, Farm, clear,
            greenhouse: false, GreenhouseState.Default,
            (x, y) => (x == clear.X + 1 && y == clear.Y + 1) || grid.IsSolid(x, y)));
        Assert.Equal(2, farming.Inventory.Count(apple.SaplingItemId));
        Assert.Equal(0, collection.Count);

        // Plantio válido consome uma; tentativa sobreposta recusa a segunda.
        Assert.True(FruitTreePlanting.TryPlant(farming, collection, apple, Farm, clear,
            greenhouse: false, GreenhouseState.Default, (x, y) => grid.IsSolid(x, y)));
        Assert.Equal(1, farming.Inventory.Count(apple.SaplingItemId));
        Assert.False(FruitTreePlanting.TryPlant(farming, collection, apple, Farm,
            new Point(clear.X + 2, clear.Y), greenhouse: false, GreenhouseState.Default,
            (x, y) => grid.IsSolid(x, y)));
        Assert.Equal(1, farming.Inventory.Count(apple.SaplingItemId));
        Assert.Equal(1, collection.Count);

        // Sem muda no inventário, mesmo em solo válido, não planta nem muta.
        FruitTreeDefinition banana = FruitTreeCatalog.Default.Get("banana");
        Point third = sites[2];
        Assert.False(FruitTreePlanting.TryPlant(farming, collection, banana, Farm, third,
            greenhouse: false, GreenhouseState.Default, (x, y) => grid.IsSolid(x, y)));
        Assert.Equal(0, farming.Inventory.Count(banana.SaplingItemId));
        Assert.Equal(1, collection.Count);
        Assert.Equal(1, farming.Inventory.Count(apple.SaplingItemId));
    }

    [Fact]
    public void GreenhousePlantingRequiresRestoredPeripheralSlotAndIgnoresStaticWalls()
    {
        ItemCatalog items = FarmingTestData.Items();
        CropCatalog crops = FarmingTestData.Crops();
        FarmlandCatalog farmland = FarmingTestData.Farmland();
        FarmingMessages messages = FarmingTestData.Messages();
        FarmingSession farming = NewSession(items, crops, farmland, messages);
        FruitTreeCollection collection = FruitTreeCollection.Create();
        FruitTreeDefinition apple = FruitTreeCatalog.Default.Get("apple");
        TileMap map = LoadMap("Greenhouse.tmj");
        var grid = new DynamicObstacleGrid(map);
        Point origin = new(4, 3);
        Point slot = new(origin.X + 1, origin.Y - 3);
        Assert.True(farming.IsFarmland(Greenhouse, origin.X, origin.Y));
        Assert.Equal(2, farming.Inventory.Add(apple.SaplingItemId, 2, items));
        bool IsBlocked(int x, int y) => x >= 0 && y >= 0 && x < map.Width && y < map.Height
            && grid.IsOccupied(x, y);
        GreenhouseState restored = GreenhouseState.CreateUnrestored().Unlock();

        Assert.False(FruitTreePlanting.TryPlant(farming, collection, apple, Greenhouse, slot,
            greenhouse: true, GreenhouseState.CreateUnrestored(), IsBlocked));
        Assert.Equal(2, farming.Inventory.Count(apple.SaplingItemId));

        Assert.False(FruitTreePlanting.TryPlant(farming, collection, apple, Greenhouse, origin,
            greenhouse: true, restored, IsBlocked));
        Assert.Equal(2, farming.Inventory.Count(apple.SaplingItemId));

        Assert.True(FruitTreePlanting.TryPlant(farming, collection, apple, Greenhouse, slot,
            greenhouse: true, restored, IsBlocked));
        Assert.Equal(1, farming.Inventory.Count(apple.SaplingItemId));
        Assert.NotNull(collection.FindAt(Greenhouse, slot.X, slot.Y));

        Point secondSlot = new(origin.X + 9, origin.Y - 3);
        Assert.True(FruitTreePlanting.TryPlant(farming, collection, apple, Greenhouse, secondSlot,
            greenhouse: true, restored, IsBlocked));
        Assert.Equal(0, farming.Inventory.Count(apple.SaplingItemId));
        Assert.Equal(2, collection.Count);
    }

    [Fact]
    public void GreenhouseCoordinateMatrixAcceptsOnlyRestoredPeripheralSlots()
    {
        ItemCatalog items = FarmingTestData.Items();
        CropCatalog crops = FarmingTestData.Crops();
        FarmlandCatalog farmland = FarmingTestData.Farmland();
        FarmingMessages messages = FarmingTestData.Messages();
        FarmingSession farming = NewSession(items, crops, farmland, messages);
        TileMap map = LoadMap("Greenhouse.tmj");
        var origin = new Point(4, 3);
        Assert.Contains(farmland.Regions, region =>
            string.Equals(region.AreaId, Greenhouse, StringComparison.Ordinal)
            && region.TileX == origin.X && region.TileY == origin.Y);
        Assert.True(farming.IsFarmland(Greenhouse, origin.X, origin.Y));
        GreenhouseState unrestored = GreenhouseState.CreateUnrestored();
        GreenhouseState restored = unrestored.Unlock();

        foreach (GreenhouseTile slot in GreenhouseDefinition.FruitTreeSlots)
        {
            var mapTile = new Point(origin.X + slot.X, origin.Y + slot.Y);
            Assert.InRange(mapTile.X, 0, map.Width - 1);
            Assert.InRange(mapTile.Y, 0, map.Height - 1);
            Assert.True(GreenhouseDefinition.IsOuterStrip(slot.X, slot.Y));
            Assert.True(FruitTreePlanting.IsSiteEligible(farming, Greenhouse, mapTile,
                greenhouse: true, restored), $"Slot ({slot.X},{slot.Y}) deveria ser aceito.");
            Assert.False(FruitTreePlanting.IsSiteEligible(farming, Greenhouse, mapTile,
                greenhouse: true, unrestored), $"Slot ({slot.X},{slot.Y}) exige restauração.");
        }

        (string Label, int X, int Y)[] rejected =
        [
            ("centro", 4, 3),
            ("centro-superior-esquerdo", 0, 0),
            ("centro-inferior-direito", 11, 9),
            ("borda-norte", 0, -1),
            ("borda-oeste", -1, 0),
            ("borda-sul", 11, 10),
            ("borda-leste", 12, 9),
            ("canto-externo-superior-esquerdo", -3, -3),
            ("canto-externo-inferior-direito", 14, 12),
            ("faixa-externa-esquerda", -3, 0),
            ("faixa-externa-direita", 14, 0),
            ("faixa-externa-superior", 0, -3),
            ("faixa-externa-inferior", 12, 12),
            ("ponto-de-agua", GreenhouseDefinition.WaterPointX, GreenhouseDefinition.WaterPointY),
        ];
        foreach ((string label, int x, int y) in rejected)
        {
            var mapTile = new Point(origin.X + x, origin.Y + y);
            Assert.InRange(mapTile.X, 0, map.Width - 1);
            Assert.InRange(mapTile.Y, 0, map.Height - 1);
            Assert.False(FruitTreePlanting.IsSiteEligible(farming, Greenhouse, mapTile,
                greenhouse: true, restored), $"Local {label} ({x},{y}) não pode receber árvore.");
        }
    }

    [Fact]
    public void GreenhouseDynamicObstacleBlocksPlantingAndRemovalReleasesTheSlot()
    {
        ItemCatalog items = FarmingTestData.Items();
        CropCatalog crops = FarmingTestData.Crops();
        FarmlandCatalog farmland = FarmingTestData.Farmland();
        FarmingMessages messages = FarmingTestData.Messages();
        FarmingSession farming = NewSession(items, crops, farmland, messages);
        FruitTreeCollection collection = FruitTreeCollection.Create();
        FruitTreeDefinition apple = FruitTreeCatalog.Default.Get("apple");
        TileMap map = LoadMap("Greenhouse.tmj");
        var grid = new DynamicObstacleGrid(map);
        var origin = new Point(4, 3);
        Point slot = new(origin.X + 1, origin.Y - 3);
        GreenhouseState restored = GreenhouseState.CreateUnrestored().Unlock();
        Assert.Equal(2, farming.Inventory.Add(apple.SaplingItemId, 2, items));
        bool IsOccupied(int x, int y) => x >= 0 && y >= 0 && x < map.Width && y < map.Height
            && grid.IsOccupied(x, y);

        grid.AddObstacle(slot.X, slot.Y);
        Assert.False(FruitTreePlanting.TryPlant(farming, collection, apple, Greenhouse, slot,
            greenhouse: true, restored, IsOccupied));
        Assert.Equal(2, farming.Inventory.Count(apple.SaplingItemId));
        Assert.Empty(collection.Trees);

        Assert.True(grid.RemoveObstacle(slot.X, slot.Y));
        Assert.True(FruitTreePlanting.TryPlant(farming, collection, apple, Greenhouse, slot,
            greenhouse: true, restored, IsOccupied));
        Assert.Equal(1, farming.Inventory.Count(apple.SaplingItemId));
        Assert.Single(collection.Trees);
    }
}
