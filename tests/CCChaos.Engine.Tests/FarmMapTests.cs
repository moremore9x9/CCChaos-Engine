using CCChaos.Engine.Collision;
using CCChaos.Engine.Maps;
using CCChaos.Engine.Rendering;
using CCChaos.Game;
using CCChaos.Game.Resources;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Caracteriza o Farm.tmj como área jogável do Lote 6C pelo mesmo leitor usado em
/// runtime: terreno, colisão de tronco, objetos autorados e composições de profundidade.
/// </summary>
public sealed class FarmMapTests
{
    private const int TileSize = 16;

    [Fact]
    public void FarmMapUsesLocalTilesetsAndOneTerrainLayer()
    {
        TileMap map = LoadFarm();

        Assert.Equal(new Point(80, 64), new Point(map.Width, map.Height));
        Assert.Equal(new Point(TileSize, TileSize), map.TileSize);
        Assert.Equal(new Point(1280, 1024), map.PixelSize);
        Assert.Equal(2, map.TileSets.Count);

        TileSet terrain = map.TileSets[0];
        Assert.Equal("FarmTerrain", terrain.Name);
        Assert.Equal(1u, terrain.FirstGlobalId);
        Assert.Equal(64, terrain.TileCount);
        Assert.Equal(8, terrain.Sheet.Columns);
        Assert.Equal(64, terrain.Sheet.FrameCount);
        Assert.EndsWith("FarmTerrain.png", terrain.Image, StringComparison.Ordinal);
        Assert.Equal("Textures/FarmTerrain", PropertyText(terrain.Properties, "contentAsset"));

        TileSet props = map.TileSets[1];
        Assert.Equal("FarmProps", props.Name);
        Assert.Equal(65u, props.FirstGlobalId);
        Assert.Equal(64, props.TileCount);
        Assert.Equal(8, props.Sheet.Columns);
        Assert.Equal(64, props.Sheet.FrameCount);
        Assert.EndsWith("FarmProps.png", props.Image, StringComparison.Ordinal);
        Assert.Equal("Textures/FarmProps", PropertyText(props.Properties, "contentAsset"));

        TileLayer ground = TerrainSemantics.RequireTerrainLayer(map);
        Assert.Equal("Ground", ground.Name);
        Assert.Equal(RenderLayer.Background, ground.RenderLayer);
        Assert.False(ground.IsDepthSorted);
        Assert.Equal("terrain", PropertyText(ground.Properties, "layerRole"));
        Assert.Single(map.Layers, layer => layer.Properties.ContainsKey(TerrainSemantics.LayerRoleProperty));

        // O validador compartilhado percorre todas as 5.120 células de terreno.
        TerrainSemantics.Validate(map, "Data/Maps/Farm.tmj");
        Assert.Equal(4, map.Objects.Count);
        Assert.Single(map.Objects, obj => obj.Type == "spawn");
        Assert.Single(map.Objects, obj => obj.Type == "transition");
        Assert.Equal(2, map.Objects.Count(obj => obj.Type == "light" && obj.IsPoint));

        TileLayer details = Assert.Single(map.Layers, layer => layer.Name == "Details");
        Assert.Equal(RenderLayer.World, details.RenderLayer);
        Assert.False(details.IsDepthSorted);

        TileLayer obstacles = Assert.Single(map.Layers, layer => layer.Name == "Obstacles");
        Assert.Equal(RenderLayer.World, obstacles.RenderLayer);
        Assert.False(obstacles.IsDepthSorted);
        int obstacleCells = 0;
        for (int row = 0; row < map.Height; row++)
            for (int column = 0; column < map.Width; column++)
                if (obstacles.GetTile(column, row) != 0)
                {
                    obstacleCells++;
                    Assert.Equal(128u, obstacles.GetTile(column, row));
                    Assert.True(map.IsSolid(column, row));
                }
        // 18A: os 23 footprints conversíveis (13 troncos + 10 bases de rocha) saíram de
        // Obstacles e passaram a ser reidratados pela sessão de recursos.
        Assert.Equal(120, obstacleCells);

        // A arte de Details não carrega colisão própria: cercas, arbustos e troncos
        // caídos só bloqueiam onde a camada Obstacles autora o footprint.
        int solidDetailCells = 0;
        for (int row = 0; row < map.Height; row++)
        {
            for (int column = 0; column < map.Width; column++)
            {
                if (details.GetTile(column, row) == 0 || !map.IsSolid(column, row)) continue;
                solidDetailCells++;
                Assert.NotEqual(0u, obstacles.GetTile(column, row));
            }
        }
        Assert.Equal(120, solidDetailCells); // Detalhes permanentes (cercas, arbustos, troncos caídos).

        Assert.Equal(18, map.Layers.Count(layer => layer.IsDepthSorted));
        Assert.All(map.Layers.Where(layer => layer.IsDepthSorted), layer =>
        {
            Assert.True(layer.Name.StartsWith("Tree_", StringComparison.Ordinal) || layer.Name.StartsWith("Rock_", StringComparison.Ordinal));
            Assert.Equal(RenderLayer.World, layer.RenderLayer);
            Assert.True(layer.Visible);
            int solidCells = 0;
            for (int row = 0; row < map.Height; row++)
                for (int column = 0; column < map.Width; column++)
                    if (layer.GetTile(column, row) != 0 && map.IsSolid(column, row)) solidCells++;
            // A camada visual nunca adiciona colisão estática; no 18A o footprint é
            // declarado no catálogo e reidratado dinamicamente pela cena.
            Assert.Equal(0, solidCells);
        });
    }

    [Fact]
    public void FarmMapBlocksWaterAndKeepsTheTestPlotFarmable()
    {
        TileMap map = LoadFarm();

        TerrainCell water = TerrainSemantics.GetCell(map, 60, 40);
        Assert.Equal("water", water.Id);
        Assert.False(water.Farmable);
        Assert.False(water.Diggable);
        Assert.False(water.Passable);
        Assert.True(map.IsSolid(60, 40));

        TerrainCell shore = TerrainSemantics.GetCell(map, 57, 40);
        Assert.Equal("grass", shore.Id);
        Assert.True(shore.Passable);
        Assert.False(map.IsSolid(57, 40));

        for (int row = 23; row <= 28; row++)
        {
            for (int column = 11; column <= 18; column++)
            {
                TerrainCell cell = TerrainSemantics.GetCell(map, column, row);
                Assert.Equal("dirt", cell.Id);
                Assert.True(cell.IsFarmable);
                Assert.True(cell.IsDiggable);
                Assert.False(map.IsSolid(column, row));
            }
        }

        TerrainCell housePad = TerrainSemantics.GetCell(map, 10, 5);
        Assert.Equal("dirtPath", housePad.Id);
        Assert.False(housePad.IsFarmable);
        Assert.True(housePad.IsDiggable);
        Assert.True(housePad.Passable);
        Assert.False(map.IsSolid(10, 5));

        TerrainCell path = TerrainSemantics.GetCell(map, 5, 9);
        Assert.Equal("dirtPath", path.Id);
        Assert.True(path.Passable);
        Assert.False(map.IsSolid(5, 9));

        // 18A: o tronco saiu da colisão estática do mapa; a colisão inicial é reidratada
        // pelo catálogo de recursos. A copa 3×4 continua livre.
        ResourceCatalog resources = LoadResources();
        var collision = new DynamicObstacleGrid(map);
        new ResourceCollisionHydrator(collision).Apply(
            ResourceSession.CreateStarting(resources), "farm");
        Assert.False(map.IsSolid(3, 25));
        Assert.True(resources.BlocksCell("farm", 3, 25));
        Assert.True(collision.IsSolid(3, 25));
        Assert.False(collision.IsSolid(2, 22));
        Assert.False(collision.IsSolid(4, 22));
        Assert.False(collision.IsSolid(3, 24));

        // Cercas bloqueiam as células ocupadas e preservam as aberturas autoradas de 2 tiles (32px).
        Assert.True(map.IsSolid(9, 19));
        Assert.True(map.IsSolid(8, 20));
        Assert.True(map.IsSolid(31, 37));
        Assert.False(map.IsSolid(15, 19));
        Assert.False(map.IsSolid(16, 19));
        Assert.False(map.IsSolid(15, 37));
        Assert.False(map.IsSolid(16, 37));
        Assert.False(map.IsSolid(31, 28));
        Assert.False(map.IsSolid(31, 29));
        Assert.False(map.IsSolid(8, 24));
        Assert.False(map.IsSolid(8, 25));

        // Arbustos e troncos caídos bloqueiam somente a linha inferior 2×1; a base da
        // rocha oeste também é dinâmica e some do mapa estático no 18A.
        Assert.True(map.IsSolid(5, 18));
        Assert.True(map.IsSolid(6, 18));
        Assert.False(map.IsSolid(5, 17));
        Assert.False(map.IsSolid(6, 17));
        Assert.False(map.IsSolid(4, 27));
        Assert.False(map.IsSolid(5, 27));
        Assert.True(collision.IsSolid(4, 27));
        Assert.True(collision.IsSolid(5, 27));
        Assert.False(collision.IsSolid(4, 26));
        Assert.True(map.IsSolid(5, 33));
        Assert.True(map.IsSolid(6, 33));
        Assert.False(map.IsSolid(5, 32));
    }

    [Fact]
    public void FarmMapKeepsZonesConnectedAndTheLakeAsOneWaterComponent()
    {
        TileMap map = LoadFarm();
        var collision = new DynamicObstacleGrid(map);
        new ResourceCollisionHydrator(collision).Apply(
            ResourceSession.CreateStarting(LoadResources()), "farm");
        var start = new Point(5, 9);
        Assert.False(collision.IsSolid(start.X, start.Y));

        HashSet<Point> reachable = FloodFill(map, start, cell => !collision.IsSolid(cell.X, cell.Y));
        Point[] targets =
        [
            new(11, 23), // área de teste
            new(20, 28), // canteiro principal
            new(40, 28), // canteiro secundário
            new(57, 40), // margem do lago
            new(3, 27),  // clareira da árvore de oclusão
            new(10, 5),  // reserva da casa
            new(17, 4),  // caixa de entrega
            new(25, 5),  // estufa
            new(35, 5),  // celeiro
        ];
        Assert.All(targets, target => Assert.Contains(target, reachable));
        Assert.Contains(new Point(2, 22), reachable);
        Assert.DoesNotContain(new Point(3, 25), reachable);

        int passable = 0;
        for (int row = 0; row < map.Height; row++)
            for (int column = 0; column < map.Width; column++)
                if (!collision.IsSolid(column, row)) passable++;
        Assert.Equal(passable, reachable.Count);

        var waterCells = new HashSet<Point>();
        for (int row = 0; row < map.Height; row++)
        {
            for (int column = 0; column < map.Width; column++)
            {
                if (TerrainSemantics.GetCell(map, column, row).Id == "water")
                    waterCells.Add(new Point(column, row));
            }
        }
        Assert.Equal(367, waterCells.Count);
        Assert.Equal(58, waterCells.Min(cell => cell.X));
        Assert.Equal(76, waterCells.Max(cell => cell.X));
        Assert.Equal(33, waterCells.Min(cell => cell.Y));
        Assert.Equal(57, waterCells.Max(cell => cell.Y));

        Point firstWater = waterCells.OrderBy(cell => cell.Y).ThenBy(cell => cell.X).First();
        HashSet<Point> lake = FloodFill(map, firstWater, waterCells.Contains);
        Assert.Equal(waterCells.Count, lake.Count);
    }

    [Fact]
    public void FarmMapReadsSpawnsTransitionsAndDepthElementsWithoutGameplayObjects()
    {
        TileMap map = LoadFarm();
        MapAssets.Definition definition = MapAssets.Definition.Read(
            map, "Data/Maps/Farm.tmj", TileSize, new Vector2(TileSize, TileSize),
            _ => throw new InvalidOperationException("Farm.tmj não deve referenciar props.json."));

        Assert.Equal("farm", definition.Id);
        Assert.Equal(new Vector2(80, 144), definition.GetSpawn("start"));
        Assert.Single(definition.Spawns);
        Assert.Single(definition.Transitions);
        Assert.Empty(definition.Npcs);
        Assert.Empty(definition.Props);
        Assert.Null(definition.SleepPoint);
        Assert.Equal(18, definition.DepthElements.Count);
        Assert.Equal(18, definition.DepthElements.Select(element => element.Id).Distinct().Count());

        MapAssets.Transition toCourtyard = Assert.Single(
            definition.Transitions, transition => transition.Region.Name == "toCourtyard");
        Assert.Equal("courtyard", toCourtyard.TargetMap);
        Assert.Equal("start", toCourtyard.TargetSpawn);
        Assert.Equal(new Vector2(32, 144), toCourtyard.Region.Position);
        Assert.Equal(new Vector2(16, 16), toCourtyard.Region.Size);

        // O antigo gatilho Farm→Room foi removido; nenhuma célula superior teleporta.
        Assert.DoesNotContain(definition.Transitions, transition => transition.TargetMap == "room");
        Assert.False(definition.Spawns.ContainsKey("room"));

        // O spawn de chegada não pode nascer dentro do gatilho de retorno.
        foreach (MapAssets.Transition transition in definition.Transitions)
            foreach ((string name, Vector2 spawn) in definition.Spawns)
                Assert.False(transition.Region.Intersects(spawn, new Vector2(TileSize, TileSize)),
                    $"Spawn '{name}' sobrepõe o portal '{transition.Region.Name}'.");

        MapAssets.DepthElement tree = Assert.Single(
            definition.DepthElements, element => element.Id == "depth:Tree_West_B");
        Assert.Equal("Tree_West_B", tree.Layer.Name);
        Assert.True(tree.Layer.IsDepthSorted);
        Assert.Equal(RenderLayer.World, tree.Layer.RenderLayer);
        Assert.Equal((22 + 4) * TileSize, tree.FeetY);
        Assert.Equal(new Rectangle(2 * TileSize, 22 * TileSize, 48, 64), tree.VisualBounds);
        Assert.Equal(12, tree.Cells.Count);
        Assert.Equal(12, tree.Cells.Select(cell => (cell.Column, cell.Row)).Distinct().Count());
        Assert.All(tree.Cells, cell =>
        {
            Assert.InRange(cell.Column, 2, 4);
            Assert.InRange(cell.Row, 22, 25);
            Assert.Equal(new Rectangle(cell.Column * TileSize, cell.Row * TileSize, TileSize, TileSize), cell.Bounds);
        });
        Assert.Equal(65u, tree.Layer.GetTile(2, 22));
        Assert.Equal(91u, tree.Layer.GetTile(4, 25));
        Assert.Single(map.Layers, layer => layer.Name == "Tree_West_B");

        MapAssets.DepthElement rock = Assert.Single(
            definition.DepthElements, element => element.Id == "depth:Rock_West");
        Assert.Equal("Rock_West", rock.Layer.Name);
        Assert.True(rock.Layer.IsDepthSorted);
        Assert.Equal(RenderLayer.World, rock.Layer.RenderLayer);
        Assert.Equal((26 + 2) * TileSize, rock.FeetY);
        Assert.Equal(new Rectangle(4 * TileSize, 26 * TileSize, 32, 32), rock.VisualBounds);
        Assert.Equal(4, rock.Cells.Count);
        Assert.Equal(4, rock.Cells.Select(cell => (cell.Column, cell.Row)).Distinct().Count());
        Assert.All(rock.Cells, cell =>
        {
            Assert.InRange(cell.Column, 4, 5);
            Assert.InRange(cell.Row, 26, 27);
            Assert.Equal(new Rectangle(cell.Column * TileSize, cell.Row * TileSize, TileSize, TileSize), cell.Bounds);
        });

        Assert.All(definition.DepthElements, element =>
        {
            if (element.Layer.Name.StartsWith("Tree_", StringComparison.Ordinal))
            {
                Assert.Equal(12, element.Cells.Count);
            }
            else
            {
                Assert.Equal(4, element.Cells.Count);
            }
            Assert.Equal(RenderLayer.World, element.Layer.RenderLayer);
            Assert.True(element.Layer.IsDepthSorted);
        });
    }

    [Fact]
    public void RockDepthSortingOccludesActorWhenBehindAndShowsActorInFrontWhenBelow()
    {
        TileMap map = LoadFarm();
        MapAssets.Definition definition = MapAssets.Definition.Read(
            map, "Data/Maps/Farm.tmj", TileSize, new Vector2(TileSize, TileSize),
            _ => throw new InvalidOperationException());

        MapAssets.DepthElement rock = Assert.Single(
            definition.DepthElements, element => element.Id == "depth:Rock_West");
        // A rocha tem FeetY na base da sua caixa visual: row (26+2) = 28 * 16 = 448.
        Assert.Equal(448, rock.FeetY);

        // Um ator no norte da rocha (ex.: row 25, pés em 26 * 16 = 416) tem FeetY menor
        // que o FeetY da rocha (448). No DepthSort, o ator tem chave menor e é desenhado
        // antes da rocha; a rocha é desenhada por cima, ocluindo suas pernas perfeitamente.
        int actorBehindFeetY = 416;
        var actorBehindKey = new DepthSortKey(actorBehindFeetY, "actor:player");
        var rockKey = new DepthSortKey(rock.FeetY, rock.Id);
        Assert.True(actorBehindKey < rockKey, "Ator atrás da rocha deve ser desenhado antes (ocluído pela rocha).");

        // Um ator no sul da rocha (ex.: row 28, pés em 29 * 16 = 464) tem FeetY maior
        // que o FeetY da rocha (448). O ator é desenhado após a rocha, aparecendo na frente.
        int actorInFrontFeetY = 464;
        var actorInFrontKey = new DepthSortKey(actorInFrontFeetY, "actor:player");
        Assert.True(actorInFrontKey > rockKey, "Ator na frente da rocha deve ser desenhado depois (na frente da rocha).");
    }

    [Fact]
    public void FenceOpeningsAllowContinuousAccessFromSpawnToFarmPlots()
    {
        TileMap map = LoadFarm();
        // Abertura oeste para canteiro de teste: x=8, y=24 e y=25 não são sólidas
        Assert.False(map.IsSolid(8, 24));
        Assert.False(map.IsSolid(8, 25));

        // Abertura norte para farm.main: x=15 e x=16, y=19 não são sólidas
        Assert.False(map.IsSolid(15, 19));
        Assert.False(map.IsSolid(16, 19));

        // Abertura sul para farm.main: x=15 e x=16, y=37 não são sólidas
        Assert.False(map.IsSolid(15, 37));
        Assert.False(map.IsSolid(16, 37));

        // Abertura leste para farm.secondary: x=31, y=28 e y=29 não são sólidas
        Assert.False(map.IsSolid(31, 28));
        Assert.False(map.IsSolid(31, 29));

        // Verifica que o caminho do spawn (5, 9) até o canteiro de teste (11, 23) cruza pela abertura oeste sem bloqueios
        HashSet<Point> reachable = FloodFill(map, new Point(5, 9), cell => !map.IsSolid(cell.X, cell.Y));
        Assert.Contains(new Point(8, 24), reachable);
        Assert.Contains(new Point(8, 25), reachable);
        Assert.Contains(new Point(11, 23), reachable);
        Assert.Contains(new Point(15, 19), reachable);
        Assert.Contains(new Point(16, 19), reachable);
        Assert.Contains(new Point(20, 28), reachable);
        Assert.Contains(new Point(31, 28), reachable);
        Assert.Contains(new Point(31, 29), reachable);
        Assert.Contains(new Point(40, 28), reachable);
    }

    private static TileMap LoadFarm() =>
        TiledMapReader.Load(Path.Combine(RepositoryRoot(), "src", "CCChaos.Game", "Data", "Maps", "Farm.tmj"));

    private static ResourceCatalog LoadResources()
    {
        string path = Path.Combine(RepositoryRoot(), "src", "CCChaos.Game", "Data", "resources.json");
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

    private static string PropertyText(IReadOnlyDictionary<string, System.Text.Json.JsonElement> properties, string name)
    {
        Assert.True(properties.TryGetValue(name, out System.Text.Json.JsonElement value), $"Propriedade ausente: {name}");
        Assert.Equal(System.Text.Json.JsonValueKind.String, value.ValueKind);
        return value.GetString()!;
    }

    private static string RepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "CCChaos.sln")))
            directory = directory.Parent;
        return directory?.FullName
            ?? throw new InvalidOperationException("Raiz do repositório não encontrada a partir do diretório de testes.");
    }
}
