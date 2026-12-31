using CCChaos.Engine.Collision;
using CCChaos.Engine.Maps;
using CCChaos.Engine.Rendering;
using CCChaos.Game;
using CCChaos.Game.Farming;
using CCChaos.Game.Resources;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Caracteriza a Fazenda da Fase 25 pelo mesmo leitor usado em runtime:
/// terreno, água, clareiras, objetos autorados, colisão e composições de profundidade.
/// </summary>
public sealed class FarmMapTests
{
    private const int TileSize = 16;

    [Fact]
    public void FarmMapUsesLocalTilesetsAndOneTerrainLayer()
    {
        TileMap map = LoadFarm();

        Assert.Equal(new Point(100, 75), new Point(map.Width, map.Height));
        Assert.Equal(new Point(TileSize, TileSize), map.TileSize);
        Assert.Equal(new Point(1600, 1200), map.PixelSize);
        Assert.Equal("outdoor", PropertyText(map.Properties, "climate"));
        Assert.Equal("phase29-2", PropertyText(map.Properties, "contentRevision"));
        Assert.Equal(3, map.TileSets.Count);

        TileSet terrain = map.TileSets[0];
        Assert.Equal("FarmTerrain", terrain.Name);
        Assert.Equal(1u, terrain.FirstGlobalId);
        Assert.Equal(64, terrain.TileCount);
        Assert.Equal(8, terrain.Sheet.Columns);
        Assert.EndsWith("FarmTerrain.png", terrain.Image, StringComparison.Ordinal);
        Assert.Equal("Tilesheets/FarmTerrain", PropertyText(terrain.Properties, "contentAsset"));

        TileSet props = map.TileSets[1];
        Assert.Equal("FarmProps", props.Name);
        Assert.Equal(65u, props.FirstGlobalId);
        Assert.Equal(128, props.TileCount);
        Assert.Equal(16, props.Sheet.Columns);
        Assert.EndsWith("FarmProps.png", props.Image, StringComparison.Ordinal);
        Assert.Equal("Sprites/Objects/FarmProps", PropertyText(props.Properties, "contentAsset"));

        TileSet greenhouse = map.TileSets[2];
        Assert.Equal("FarmGreenhouse", greenhouse.Name);
        Assert.Equal(193u, greenhouse.FirstGlobalId);
        Assert.Equal(42, greenhouse.TileCount);
        Assert.Equal(7, greenhouse.Sheet.Columns);
        Assert.EndsWith("FarmGreenhouse.png", greenhouse.Image, StringComparison.Ordinal);
        Assert.Equal("Tilesheets/FarmGreenhouse", PropertyText(greenhouse.Properties, "contentAsset"));

        TileLayer ground = TerrainSemantics.RequireTerrainLayer(map);
        Assert.Equal("Ground", ground.Name);
        Assert.Equal(RenderLayer.Background, ground.RenderLayer);
        Assert.False(ground.IsDepthSorted);
        Assert.Equal("terrain", PropertyText(ground.Properties, "layerRole"));
        Assert.Single(map.Layers, layer => layer.Properties.ContainsKey(TerrainSemantics.LayerRoleProperty));
        TerrainSemantics.Validate(map, "Content/Maps/Farm.tmj");

        TileLayer details = Assert.Single(map.Layers, layer => layer.Name == "Details");
        Assert.Equal(RenderLayer.World, details.RenderLayer);
        Assert.False(details.IsDepthSorted);
        Assert.Equal(237, CountTiles(details));

        TileLayer obstacles = Assert.Single(map.Layers, layer => layer.Name == "Obstacles");
        Assert.Equal(RenderLayer.World, obstacles.RenderLayer);
        Assert.False(obstacles.IsDepthSorted);
        Assert.Equal(86, CountTiles(obstacles));
        for (int row = 0; row < obstacles.Height; row++)
            for (int column = 0; column < obstacles.Width; column++)
                if (obstacles.GetTile(column, row) != 0)
                    Assert.Equal(192u, obstacles.GetTile(column, row));

        // A estrutura da estufa ocupa 7x6 tiles a oeste da casa, separada por um campo aberto; o portal em (39,11) e a aproximação abaixo ficam livres.
        Assert.True(map.IsSolid(36, 6));
        Assert.True(map.IsSolid(39, 10));
        Assert.True(map.IsSolid(42, 11));
        Assert.False(map.IsSolid(39, 11));
        for (int row = 12; row <= 15; row++)
            Assert.False(map.IsSolid(39, row));
        for (int column = 43; column <= 79; column++)
            for (int row = 6; row <= 11; row++)
                Assert.False(map.IsSolid(column, row),
                    $"A separação entre estufa e casa deve ficar livre em ({column},{row}).");
        // O local anterior da estufa (73..79,6..11) foi liberado.
        Assert.False(map.IsSolid(73, 6));
        Assert.False(map.IsSolid(76, 11));
        Assert.False(map.IsSolid(79, 11));
        // O local anterior (85..91,13..18) também permanece livre.
        Assert.False(map.IsSolid(85, 13));
        Assert.False(map.IsSolid(88, 18));
        Assert.False(map.IsSolid(91, 18));

        // Cada tronco/rocha tem uma camada própria; a arte nunca adiciona colisão estática.
        Assert.Equal(83, map.Layers.Count(layer => layer.IsDepthSorted));
        Assert.Equal(52, map.Layers.Count(layer => layer.IsDepthSorted
            && layer.Name.StartsWith("FarmTree", StringComparison.Ordinal)));
        Assert.Equal(30, map.Layers.Count(layer => layer.IsDepthSorted
            && layer.Name.StartsWith("FarmRock", StringComparison.Ordinal)));
        TileLayer greenhouseLayer = Assert.Single(map.Layers, layer => layer.Name == "FarmGreenhouse");
        Assert.True(greenhouseLayer.IsDepthSorted);
        Assert.Equal(RenderLayer.World, greenhouseLayer.RenderLayer);
        Assert.Equal(42, CountTiles(greenhouseLayer));
        Assert.Equal(193u, greenhouseLayer.GetTile(36, 6));
        Assert.Equal(234u, greenhouseLayer.GetTile(42, 11));
        Assert.All(map.Layers.Where(layer => layer.IsDepthSorted), layer =>
        {
            Assert.Equal(RenderLayer.World, layer.RenderLayer);
            Assert.True(layer.Visible);
        });

        Assert.Equal(23, map.Objects.Count);
        Assert.Equal(6, map.Objects.Count(obj => obj.Type == "spawn" && obj.IsPoint));
        Assert.Equal(3, map.Objects.Count(obj => obj.Type == "transition"));
        Assert.Equal(3, map.Objects.Count(obj => obj.Type == "npc" && obj.IsPoint));
        Assert.Equal(8, map.Objects.Count(obj => obj.Type == "prop"));
        Assert.Equal(2, map.Objects.Count(obj => obj.Type == "light" && obj.IsPoint));
        Assert.Single(map.Objects, obj => obj.Type == "trainingDummy");
    }

    [Fact]
    public void FarmMapBorderIsNaturalGrassWithoutStoneTiles()
    {
        TileMap map = LoadFarm();

        for (int row = 0; row < map.Height; row++)
        {
            for (int column = 0; column < map.Width; column++)
            {
                TerrainCell cell = TerrainSemantics.GetCell(map, column, row);
                Assert.NotEqual("stone", cell.Id);
                if (column >= 3 && row >= 2) continue;
                Assert.Equal("grass", cell.Id);
                Assert.True(cell.IsFarmable, $"A borda ({column}, {row}) deveria ser grama farmável.");
                Assert.True(cell.IsDiggable);
                Assert.True(cell.Passable);
                Assert.False(map.IsSolid(column, row));
            }
        }

        // O limite do mundo continua bloqueando a saída mesmo com a borda transitável.
        var collision = new DynamicObstacleGrid(map);
        Assert.False(collision.IsSolid(0, 0));
        Assert.True(collision.IsSolid(-1, 0));
        Assert.True(collision.IsSolid(0, -1));
        Assert.True(collision.IsSolid(map.Width, map.Height - 1));
        Assert.True(collision.IsSolid(map.Width - 1, map.Height));
    }

    [Fact]
    public void FarmMapBlocksWaterAndKeepsOrganicClearingsFarmable()
    {
        TileMap map = LoadFarm();

        TerrainCell water = TerrainSemantics.GetCell(map, 83, 44);
        Assert.Equal("water", water.Id);
        Assert.False(water.Farmable);
        Assert.False(water.Diggable);
        Assert.False(water.Passable);
        Assert.True(map.IsSolid(83, 44));

        TerrainCell shore = TerrainSemantics.GetCell(map, 82, 43);
        Assert.Equal("shore", shore.Id);
        Assert.True(shore.Passable);
        Assert.False(map.IsSolid(82, 43));

        (string Id, int X, int Y, int Width, int Height)[] clearings =
        [
            ("farm.main", 9, 20, 35, 27),
            ("farm.centralClearing", 44, 20, 16, 27),
            ("farm.eastClearing", 65, 24, 12, 9),
            ("farm.southClearing", 40, 47, 18, 10),
        ];
        foreach ((string id, int x, int y, int width, int height) in clearings)
        {
            for (int row = y; row < y + height; row++)
            {
                for (int column = x; column < x + width; column++)
                {
                    TerrainCell cell = TerrainSemantics.GetCell(map, column, row);
                    Assert.True(cell.IsFarmable, $"'{id}' deveria ser farmável em ({column}, {row}).");
                    Assert.True(cell.IsDiggable);
                    Assert.True(cell.Passable);
                }
            }
        }

        TerrainCell path = TerrainSemantics.GetCell(map, 81, 12);
        Assert.Equal("dirtPath", path.Id);
        Assert.False(path.Farmable);
        Assert.True(path.Diggable);
        // A trilha sul da Fase 31 continua o caminho vertical até a saída inferior.
        for (int row = 59; row <= 74; row++)
        {
            for (int column = 60; column <= 61; column++)
            {
                TerrainCell trail = TerrainSemantics.GetCell(map, column, row);
                Assert.Equal("dirtPath", trail.Id);
                Assert.False(trail.Farmable);
                Assert.True(trail.Passable);
                Assert.False(map.IsSolid(column, row));
            }
        }

        // A borda natural é grama aberta, sem os antigos tiles de pedra: acompanha a
        // referência da fazenda padrão e permanece transitável até o limite do mapa.
        TerrainCell border = TerrainSemantics.GetCell(map, 0, 0);
        Assert.Equal("grass", border.Id);
        Assert.True(border.Passable);
        Assert.True(border.IsFarmable);
        Assert.True(border.IsDiggable);

        // A casa, a caixa de remessa, a caixa de ferramentas e as cercas de expansão são props autorados sólidos.
        Assert.True(map.IsSolid(82, 9));
        Assert.True(map.IsSolid(72, 17));
        Assert.True(map.IsSolid(73, 17));
        Assert.True(map.IsSolid(74, 17));
        Assert.True(map.IsSolid(75, 17));
        Assert.True(map.IsSolid(96, 22));
        Assert.True(map.IsSolid(97, 22));

        // O tronco é dinâmico; a copa 3×4 continua livre.
        ResourceCatalog resources = LoadResources();
        var collision = new DynamicObstacleGrid(map);
        new ResourceCollisionHydrator(collision).Apply(ResourceSession.CreateStarting(resources), "farm");
        Assert.False(map.IsSolid(2, 15));
        Assert.True(resources.BlocksCell("farm", 2, 15));
        Assert.True(collision.IsSolid(2, 15));
        Assert.False(collision.IsSolid(1, 12));
        Assert.False(collision.IsSolid(3, 14));
        Assert.True(collision.IsSolid(82, 9));
        Assert.True(collision.IsSolid(83, 44));
    }

    [Fact]
    public void FarmMapKeepsHouseNpcLakeClearingsAndExitsReachable()
    {
        TileMap map = LoadFarm();
        var collision = new DynamicObstacleGrid(map);
        new ResourceCollisionHydrator(collision).Apply(
            ResourceSession.CreateStarting(LoadResources()), "farm");
        var start = new Point(78, 18);
        Assert.False(collision.IsSolid(start.X, start.Y));

        HashSet<Point> reachable = FloodFill(map, start, cell => !collision.IsSolid(cell.X, cell.Y));
        Point[] targets =
        [
            new(82, 15),  // limiar da casa
            new(84, 13),  // frente do baú externo
            new(12, 18),  // canto do NPC
            new(82, 43),  // margem sul do lago
            new(9, 20),   // clareira oeste
            new(34, 23),  // clareira central
            new(65, 24),  // clareira leste
            new(40, 47),  // clareira sul
            new(80, 61),  // área de treino
            new(60, 59),  // início da trilha sul do Bosque Ecológico
            new(60, 72),  // chegada do Bosque Ecológico
            new(60, 74),  // gatilho de contato para o Bosque Ecológico
        ];
        Assert.All(targets, target => Assert.Contains(target, reachable));
        Assert.True(collision.IsSolid(96, 22));
        Assert.DoesNotContain(new Point(2, 15), reachable);
        Assert.Contains(new Point(81, 61), reachable);
        Assert.True(collision.IsSolid(59, 73));
        Assert.DoesNotContain(new Point(59, 73), reachable);

        int passable = 0;
        for (int row = 0; row < map.Height; row++)
            for (int column = 0; column < map.Width; column++)
                if (!collision.IsSolid(column, row)) passable++;
        Assert.Equal(passable, reachable.Count);

        var waterCells = new HashSet<Point>();
        for (int row = 0; row < map.Height; row++)
        {
            for (int column = 0; column < map.Width; column++)
                if (TerrainSemantics.GetCell(map, column, row).Id == "water")
                    waterCells.Add(new Point(column, row));
        }
        Assert.Equal(733, waterCells.Count);
        Assert.Equal(3, waterCells.Min(cell => cell.X));
        Assert.Equal(90, waterCells.Max(cell => cell.X));
        Assert.Equal(44, waterCells.Min(cell => cell.Y));
        Assert.Equal(72, waterCells.Max(cell => cell.Y));

        // O lago principal e a lagoa leste são massas separadas, nunca uma poça única.
        List<int> components = WaterComponents(map, waterCells);
        Assert.Equal(2, components.Count);
        Assert.Equal(618, components.Max());
        Assert.Equal(115, components.Min());
    }

    [Fact]
    public void FarmMapReadsSpawnsTransitionNpcPropsAndDepthElements()
    {
        TileMap map = LoadFarm();
        MapAssets.Definition definition = ReadDefinition(map);

        Assert.Equal("farm", definition.Id);
        Assert.Equal(CCChaos.Game.Calendar.AreaClimate.Outdoor, definition.Climate);
        Assert.Equal("phase29-2", definition.ContentRevision);
        Assert.Equal(new Vector2(78 * 16, 18 * 16), definition.GetSpawn("start"));
        Assert.Equal(new Vector2(82 * 16, 15 * 16), definition.GetSpawn("houseDoor"));
        Assert.Equal(new Vector2(80 * 16, 61 * 16), definition.GetSpawn("training"));
        Assert.Equal(new Vector2(14 * 16, 17 * 16), definition.GetSpawn("npcCorner"));
        Assert.Equal(new Vector2(39 * 16, 14 * 16), definition.GetSpawn("greenhouseDoor"));
        Assert.Equal(6, definition.Spawns.Count);
        Assert.Null(definition.SleepPoint);

        Assert.Equal(3, definition.Transitions.Count);
        MapAssets.Transition exit = Assert.Single(definition.Transitions, transition => transition.TargetMap == "farmhouse");
        Assert.Equal("toFarmhouse", exit.Region.Name);
        Assert.Equal("farmhouse", exit.TargetMap);
        Assert.Equal("start", exit.TargetSpawn);
        Assert.Equal(new Vector2(82 * 16, 12 * 16), exit.Region.Position);
        Assert.Equal(new Vector2(32, 16), exit.Region.Size);
        Assert.True(exit.RequiresInteraction);
        MapAssets.Transition greenhousePortal = Assert.Single(definition.Transitions,
            transition => transition.TargetMap == "greenhouse");
        Assert.Equal("toGreenhouse", greenhousePortal.Region.Name);
        Assert.Equal("greenhouse", greenhousePortal.TargetMap);
        Assert.Equal("start", greenhousePortal.TargetSpawn);
        Assert.Equal(new Vector2(39 * 16, 11 * 16), greenhousePortal.Region.Position);
        Assert.Equal(new Vector2(16, 16), greenhousePortal.Region.Size);
        Assert.True(greenhousePortal.RequiresInteraction);
        MapAssets.Transition ecologyPortal = Assert.Single(definition.Transitions,
            transition => transition.TargetMap == "ecologyMeadow");
        Assert.Equal("toEcologyMeadow", ecologyPortal.Region.Name);
        Assert.Equal("fromFarm", ecologyPortal.TargetSpawn);
        Assert.False(ecologyPortal.RequiresInteraction);
        Assert.Equal(new Vector2(60 * 16, 74 * 16), ecologyPortal.Region.Position);
        Assert.Equal(new Vector2(32, 16), ecologyPortal.Region.Size);
        Assert.Equal(new Vector2(60 * 16, 72 * 16), definition.GetSpawn("fromEcologyMeadow"));

        Assert.Equal(3, definition.Npcs.Count);
        MapAssets.NpcDefinition npc = Assert.Single(definition.Npcs, candidate => candidate.Id == "farm.neighbor");
        Assert.Equal(new Vector2(12 * 16, 18 * 16), npc.Position);
        Assert.Equal(32, npc.PatrolDistance);
        Assert.Equal(12, npc.PatrolSpeed);
        Assert.Equal("farm.neighbor", npc.DialogueId);
        Assert.Equal("farm.buyer", npc.CommerceId);

        MapAssets.NpcDefinition traveler = Assert.Single(definition.Npcs, candidate => candidate.Id == "farm.traveler");
        Assert.Equal(new Vector2(88 * 16, 18 * 16), traveler.Position);
        Assert.Equal(32, traveler.PatrolDistance);
        Assert.Equal(12, traveler.PatrolSpeed);
        Assert.Equal("farm.traveler", traveler.DialogueId);
        Assert.Null(traveler.CommerceId);
        Assert.False(string.IsNullOrWhiteSpace(traveler.ResponseText));

        MapAssets.NpcDefinition itinerant = Assert.Single(definition.Npcs, candidate => candidate.Id == "farm.itinerant");
        Assert.Equal(new Vector2(48 * 16, 18 * 16), itinerant.Position);
        Assert.Equal(32, itinerant.PatrolDistance);
        Assert.Equal(12, itinerant.PatrolSpeed);
        Assert.Equal("farm.itinerant", itinerant.DialogueId);
        Assert.Equal("farm.itinerant", itinerant.CommerceId);
        Assert.False(string.IsNullOrWhiteSpace(itinerant.ResponseText));

        Assert.Equal(8, definition.Props.Count);
        MapAssets.PropPlacement house = Assert.Single(definition.Props, prop => prop.Id == "house.farm");
        Assert.Equal(new Vector2(80 * 16, 6 * 16), house.Position);
        MapAssets.PropPlacement chest = Assert.Single(definition.Props, prop => prop.Id == "chest.farmhouse");
        Assert.Equal("farmhouse.chest", chest.ContainerId);
        Assert.Null(chest.ShippingBinId);
        Assert.Equal(new Vector2(84 * 16, 12 * 16), chest.Position);
        Assert.Equal(chest, definition.FindPropAt(new Point(84, 12)));
        Assert.True(map.IsSolid(84, 12));
        MapAssets.PropPlacement shipping = Assert.Single(definition.Props, prop => prop.Id == "shipping.farm");
        Assert.Null(shipping.ContainerId);
        Assert.Equal("farmhouse.shipping", shipping.ShippingBinId);
        Assert.Equal(new Vector2(74 * 16, 17 * 16), shipping.Position);
        Assert.Equal(shipping, definition.FindPropAt(new Point(74, 17)));
        Assert.Equal(shipping, definition.FindPropAt(new Point(75, 17)));
        Assert.True(map.IsSolid(74, 17));
        Assert.True(map.IsSolid(75, 17));
        Assert.False(map.IsSolid(87, 12));
        Assert.False(map.IsSolid(85, 12));
        MapAssets.PropPlacement rack = Assert.Single(definition.Props, prop => prop.Id == "rack.farm");
        Assert.Equal("farm.toolRack", rack.DialogueId);
        Assert.Equal(new Vector2(72 * 16, 17 * 16), rack.Position);
        Assert.Equal(rack, definition.FindPropAt(new Point(72, 17)));
        Assert.Equal(rack, definition.FindPropAt(new Point(73, 17)));
        Assert.True(map.IsSolid(72, 17));
        Assert.True(map.IsSolid(73, 17));
        MapAssets.PropPlacement sign = Assert.Single(definition.Props, prop => prop.Id == "sign.farm");
        Assert.Equal("farm.sign", sign.DialogueId);
        MapAssets.PropPlacement ecologySign = Assert.Single(definition.Props,
            prop => prop.Id == "sign.ecologyTrail");
        Assert.Equal("sign.ecologyTrail", ecologySign.DialogueId);
        Assert.Equal(new Vector2(59 * 16, 73 * 16), ecologySign.Position);
        Assert.Equal(ecologySign, definition.FindPropAt(new Point(59, 73)));
        Assert.True(map.IsSolid(59, 73));
        Assert.Null(definition.FindPropAt(new Point(85, 18)));
        Assert.False(map.IsSolid(85, 18));
        Assert.Equal(2, definition.Props.Count(prop => prop.Id.StartsWith("fence.farm.", StringComparison.Ordinal)));

        Assert.Equal(2, definition.Lights.Length);
        Assert.NotNull(definition.TrainingDummy);
        Assert.Equal(new Vector2(81 * 16, 64 * 16), definition.TrainingDummy!.Value.Position);

        foreach ((string name, Vector2 spawn) in definition.Spawns)
            foreach (MapAssets.Transition transition in definition.Transitions)
                Assert.False(transition.Region.Intersects(spawn, new Vector2(TileSize, TileSize)),
                    $"Spawn '{name}' sobrepõe o portal '{transition.Region.Name}'.");

        Assert.Equal(83, definition.DepthElements.Count);
        Assert.Equal(83, definition.DepthElements.Select(element => element.Id).Distinct().Count());

        MapAssets.DepthElement tree = Assert.Single(
            definition.DepthElements, element => element.Id == "depth:FarmTreeWestB");
        Assert.Equal("FarmTreeWestB", tree.Layer.Name);
        Assert.True(tree.Layer.IsDepthSorted);
        Assert.Equal(RenderLayer.World, tree.Layer.RenderLayer);
        Assert.Equal((22 + 4) * TileSize, tree.FeetY);
        Assert.Equal(new Rectangle(2 * TileSize, 22 * TileSize, 48, 64), tree.VisualBounds);
        Assert.Equal(12, tree.Cells.Count);

        MapAssets.DepthElement rock = Assert.Single(
            definition.DepthElements, element => element.Id == "depth:FarmRockWest");
        Assert.Equal((26 + 2) * TileSize, rock.FeetY);
        Assert.Equal(new Rectangle(4 * TileSize, 26 * TileSize, 32, 32), rock.VisualBounds);
        Assert.Equal(4, rock.Cells.Count);

        MapAssets.DepthElement greenhouse = Assert.Single(
            definition.DepthElements, element => element.Id == "depth:FarmGreenhouse");
        Assert.Equal((11 + 1) * TileSize, greenhouse.FeetY);
        Assert.Equal(new Rectangle(36 * TileSize, 6 * TileSize, 112, 96), greenhouse.VisualBounds);
        Assert.Equal(42, greenhouse.Cells.Count);

        Assert.All(definition.DepthElements, element =>
        {
            Assert.True(element.Layer.IsDepthSorted);
            Assert.Equal(RenderLayer.World, element.Layer.RenderLayer);
            int expectedCells = element.Layer.Name.StartsWith("FarmTree", StringComparison.Ordinal) ? 12
                : element.Layer.Name == "FarmGreenhouse" ? 42 : 4;
            Assert.Equal(expectedCells, element.Cells.Count);
        });
    }

    [Fact]
    public void ResourceCanopyOccludesActorButOnlyTrunkFootprintCollides()
    {
        TileMap map = LoadFarm();
        MapAssets.Definition definition = ReadDefinition(map);
        MapAssets.DepthElement tree = Assert.Single(
            definition.DepthElements, element => element.Id == "depth:FarmTreeWestB");
        Assert.Equal(416, tree.FeetY);

        var behind = new DepthSortKey(400, "actor:player");
        var canopy = new DepthSortKey(tree.FeetY, tree.Id);
        Assert.True(behind < canopy);
        var front = new DepthSortKey(432, "actor:player");
        Assert.True(front > canopy);

        var collision = new DynamicObstacleGrid(map);
        ResourceSession session = ResourceSession.CreateStarting(LoadResources());
        new ResourceCollisionHydrator(collision).Apply(session, "farm");
        Assert.True(collision.IsSolid(3, 25));
        Assert.False(collision.IsSolid(2, 22));
        Assert.False(collision.IsSolid(3, 21));

        Assert.True(session.ApplyHit("farm.tree.west_a", FarmingItemIds.Axe, _ => true)
            .Result is ResourceHitResult.Damaged);
        Assert.True(collision.IsSolid(2, 15));
    }

    private static List<int> WaterComponents(TileMap map, HashSet<Point> water)
    {
        var pending = new HashSet<Point>(water);
        var sizes = new List<int>();
        while (pending.Count > 0)
        {
            Point seed = pending.First();
            pending.Remove(seed);
            int size = 1;
            var queue = new Queue<Point>();
            queue.Enqueue(seed);
            while (queue.Count > 0)
            {
                Point current = queue.Dequeue();
                foreach (Point next in new[] { new Point(current.X + 1, current.Y),
                             new Point(current.X - 1, current.Y), new Point(current.X, current.Y + 1),
                             new Point(current.X, current.Y - 1) })
                {
                    if (next.X < 0 || next.Y < 0 || next.X >= map.Width || next.Y >= map.Height) continue;
                    if (!pending.Remove(next)) continue;
                    size++;
                    queue.Enqueue(next);
                }
            }
            sizes.Add(size);
        }
        return sizes;
    }

    private static int CountTiles(TileLayer layer)
    {
        int count = 0;
        for (int row = 0; row < layer.Height; row++)
            for (int column = 0; column < layer.Width; column++)
                if (layer.GetTile(column, row) != 0) count++;
        return count;
    }

    private static TileMap LoadFarm() =>
        TiledMapReader.Load(Path.Combine(FarmingTestData.ContentRoot(), "Content", "Maps", "Farm.tmj"));

    private static MapAssets.Definition ReadDefinition(TileMap map)
    {
        PropAssets.Definition document;
        using (FileStream stream = File.OpenRead(Path.Combine(
            FarmingTestData.ContentRoot(), "Content", "Data", "props.json")))
            document = PropAssets.ReadDocument(stream);
        Dictionary<string, PropAssets.PropDefinition> props =
            PropAssets.BuildDefinitions(document, textureSize: null);
        return MapAssets.Definition.Read(map, "Content/Maps/Farm.tmj", TileSize,
            new Vector2(TileSize, TileSize), id => props[id]);
    }

    private static ResourceCatalog LoadResources()
    {
        string path = Path.Combine(FarmingTestData.ContentRoot(), "Content", "Data", "resources.json");
        using FileStream stream = File.OpenRead(path);
        return ResourceCatalog.ReadDocument(stream);
    }

    private static HashSet<Point> FloodFill(TileMap map, Point start, Func<Point, bool> canEnter)
    {
        var visited = new HashSet<Point> { start };
        var queue = new Queue<Point>();
        queue.Enqueue(start);
        ReadOnlySpan<Point> directions = [new(1, 0), new(-1, 0), new(0, 1), new(0, -1)];
        while (queue.Count > 0)
        {
            Point current = queue.Dequeue();
            foreach (Point direction in directions)
            {
                var next = new Point(current.X + direction.X, current.Y + direction.Y);
                if ((uint)next.X >= (uint)map.Width || (uint)next.Y >= (uint)map.Height) continue;
                if (!canEnter(next) || !visited.Add(next)) continue;
                queue.Enqueue(next);
            }
        }
        return visited;
    }

    private static string PropertyText(
        IReadOnlyDictionary<string, System.Text.Json.JsonElement> properties, string name)
    {
        Assert.True(properties.TryGetValue(name, out System.Text.Json.JsonElement value),
            $"Propriedade ausente: {name}");
        Assert.Equal(System.Text.Json.JsonValueKind.String, value.ValueKind);
        return value.GetString()!;
    }
}
