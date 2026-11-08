using CCChaos.Engine.Collision;
using CCChaos.Engine.Rendering;
using CCChaos.Engine.World;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class WorldStateTests
{
    private sealed class StubCollisionSource : ICollisionSource
    {
        public int Width { get; }
        public int Height { get; }
        public Point TileSize => new(16, 16);
        public Point PixelSize => new(Width * 16, Height * 16);
        private readonly bool[,] _solid;

        public StubCollisionSource(int width, int height)
        {
            Width = width;
            Height = height;
            _solid = new bool[width, height];
        }

        public void SetSolid(int x, int y, bool solid) => _solid[x, y] = solid;

        public bool IsSolid(int column, int row)
        {
            if ((uint)column >= (uint)Width || (uint)row >= (uint)Height) return true;
            return _solid[column, row];
        }
    }

    [Fact]
    public void AreaWorldState_PlacementInOneArea_CreatesStableSequentialIds()
    {
        var area = new AreaWorldState("courtyard");
        Assert.Equal(0, area.Count);

        bool placed1 = area.TryAdd("tree", new Point(5, 5), out PlacedObjectState? state1);
        bool placed2 = area.TryAdd("tree", new Point(6, 5), out PlacedObjectState? state2);

        Assert.True(placed1);
        Assert.True(placed2);
        Assert.NotNull(state1);
        Assert.NotNull(state2);
        Assert.Equal("placed.courtyard.5.5.1", state1.Id);
        Assert.Equal("placed.courtyard.6.5.2", state2.Id);
        Assert.Equal(2, area.Count);
        Assert.True(area.ContainsAt(new Point(5, 5)));
        Assert.True(area.ContainsAt(new Point(6, 5)));
    }

    [Fact]
    public void WorldState_IndependentPlacementInMultipleAreas()
    {
        var world = new WorldState();
        AreaWorldState courtyard = world.GetOrCreate("courtyard");
        AreaWorldState room = world.GetOrCreate("room");

        courtyard.TryAdd("tree", new Point(10, 10), out PlacedObjectState? tree);
        room.TryAdd("tree", new Point(10, 10), out PlacedObjectState? roomTree);

        Assert.NotNull(tree);
        Assert.NotNull(roomTree);
        Assert.Equal("placed.courtyard.10.10.1", tree.Id);
        Assert.Equal("placed.room.10.10.1", roomTree.Id);

        Assert.Equal(1, courtyard.Count);
        Assert.Equal(1, room.Count);

        // Retornar à primeira área recupera o mesmo estado sem interferência da segunda área
        AreaWorldState revisitedCourtyard = world.GetOrCreate("courtyard");
        Assert.Same(courtyard, revisitedCourtyard);
        Assert.True(revisitedCourtyard.TryGetAt(new Point(10, 10), out PlacedObjectState? found));
        Assert.Equal(tree.Id, found!.Id);
    }

    [Fact]
    public void AreaWorldState_RemovingPlacedObject_ClearsIndexAndReturnsState()
    {
        var area = new AreaWorldState("courtyard");
        area.TryAdd("tree", new Point(3, 4), out PlacedObjectState? created);
        Assert.NotNull(created);
        Assert.Equal(1, area.Count);

        bool removed = area.TryRemoveAt(new Point(3, 4), out PlacedObjectState? removedState);

        Assert.True(removed);
        Assert.Same(created, removedState);
        Assert.Equal(0, area.Count);
        Assert.False(area.ContainsAt(new Point(3, 4)));
        Assert.False(area.TryGetAt(new Point(3, 4), out _));
    }

    [Fact]
    public void AreaWorldState_RepeatedPlacementAndRemoval()
    {
        var area = new AreaWorldState("courtyard");

        // 1ª colocação
        Assert.True(area.TryAdd("tree", new Point(2, 2), out PlacedObjectState? first));
        Assert.Equal("placed.courtyard.2.2.1", first!.Id);

        // Remoção
        Assert.True(area.TryRemoveAt(new Point(2, 2), out _));
        Assert.Equal(0, area.Count);

        // 2ª remoção no mesmo local retorna false sem falhar
        Assert.False(area.TryRemoveAt(new Point(2, 2), out PlacedObjectState? nonExistent));
        Assert.Null(nonExistent);

        // 2ª colocação no mesmo local obtém novo ID sequencial sem colisão
        Assert.True(area.TryAdd("tree", new Point(2, 2), out PlacedObjectState? second));
        Assert.Equal("placed.courtyard.2.2.2", second!.Id);
        Assert.Equal(1, area.Count);
    }

    [Fact]
    public void AreaWorldState_RejectsInvalidPlacements()
    {
        var area = new AreaWorldState("courtyard");
        area.TryAdd("tree", new Point(5, 5), out _);

        // Posição já ocupada
        bool duplicate = area.TryAdd("tree", new Point(5, 5), out PlacedObjectState? dupState);
        Assert.False(duplicate);
        Assert.Null(dupState);

        // Definição vazia ou nula
        Assert.Throws<ArgumentException>(() => area.TryAdd("", new Point(1, 1), out _));
        Assert.Throws<ArgumentException>(() => area.TryAdd("   ", new Point(1, 1), out _));
    }

    [Fact]
    public void AreaWorldState_SceneReconstruction_PopulatesCollisionAndRenderingConsistently()
    {
        var world = new WorldState();
        AreaWorldState areaState = world.GetOrCreate("courtyard");
        areaState.TryAdd("tree", new Point(4, 4), out _);
        areaState.TryAdd("tree", new Point(7, 8), out _);

        // Simula a construção de uma nova cena: inicializa grid de colisão a partir do mapa base + estado persistente
        var baseMap = new StubCollisionSource(16, 16);
        var collisionGrid = new DynamicObstacleGrid(baseMap);

        foreach (PlacedObjectState placed in areaState.GetAll())
        {
            collisionGrid.AddObstacle(new Point(placed.TileX, placed.TileY), new Point(1, 1));
        }

        Assert.True(collisionGrid.IsSolid(4, 4));
        Assert.True(collisionGrid.IsOccupied(4, 4));
        Assert.True(collisionGrid.IsSolid(7, 8));
        Assert.True(collisionGrid.IsOccupied(7, 8));

        // Células vizinhas permanecem livres
        Assert.False(collisionGrid.IsSolid(4, 5));
        Assert.False(collisionGrid.IsOccupied(4, 5));

        // Simula descarte da cena e reconstrução sem duplicar
        var reconstructedGrid = new DynamicObstacleGrid(baseMap);
        foreach (PlacedObjectState placed in areaState.GetAll())
        {
            reconstructedGrid.AddObstacle(new Point(placed.TileX, placed.TileY), new Point(1, 1));
        }

        Assert.Equal(2, areaState.Count);
        Assert.True(reconstructedGrid.IsSolid(4, 4));
        Assert.True(reconstructedGrid.IsSolid(7, 8));
    }

    [Fact]
    public void AreaWorldState_CollisionIntegration_AddAndRemovePreservesPermanentTerrain()
    {
        var baseMap = new StubCollisionSource(10, 10);
        baseMap.SetSolid(5, 5, true); // Terreno permanente bloqueado

        var grid = new DynamicObstacleGrid(baseMap);
        var area = new AreaWorldState("test");

        // CanPlace rejeita terreno permanente
        Assert.False(grid.CanPlace(new Point(5, 5), new Point(1, 1)));
        Assert.True(grid.CanPlace(new Point(4, 5), new Point(1, 1)));

        // Colocar na célula livre
        Assert.True(area.TryAdd("tree", new Point(4, 5), out PlacedObjectState? placed));
        grid.AddObstacle(new Point(4, 5), new Point(1, 1));

        Assert.True(grid.IsSolid(4, 5));
        Assert.True(grid.IsOccupied(4, 5));
        Assert.False(grid.CanPlace(new Point(4, 5), new Point(1, 1))); // Agora está ocupado

        // Remover objeto
        Assert.True(area.TryRemoveAt(new Point(4, 5), out _));
        Assert.True(grid.RemoveObstacle(new Point(4, 5), new Point(1, 1)));

        // Célula volta a ficar livre
        Assert.False(grid.IsSolid(4, 5));
        Assert.False(grid.IsOccupied(4, 5));
        Assert.True(grid.CanPlace(new Point(4, 5), new Point(1, 1)));

        // Terreno permanente NUNCA foi alterado
        Assert.True(grid.IsSolid(5, 5));
        Assert.False(grid.CanPlace(new Point(5, 5), new Point(1, 1)));
    }

    [Fact]
    public void AreaWorldState_Restore_PreservesStateAndPreventsIdCollisions()
    {
        var area = new AreaWorldState("courtyard");
        var restoredItems = new[]
        {
            new PlacedObjectState { Id = "placed.courtyard.1.1.5", DefinitionId = "tree", TileX = 1, TileY = 1 },
            new PlacedObjectState { Id = "placed.courtyard.2.2.12", DefinitionId = "tree", TileX = 2, TileY = 2 },
        };

        area.Restore(restoredItems);

        Assert.Equal(2, area.Count);
        Assert.True(area.TryGetAt(new Point(1, 1), out PlacedObjectState? item1));
        Assert.Equal("placed.courtyard.1.1.5", item1!.Id);
        Assert.True(area.TryGetAt(new Point(2, 2), out PlacedObjectState? item2));
        Assert.Equal("placed.courtyard.2.2.12", item2!.Id);

        // Novo objeto colocado após Restore deve ter sequência superior ao maior ID prévio (12)
        Assert.True(area.TryAdd("tree", new Point(3, 3), out PlacedObjectState? item3));
        Assert.Equal("placed.courtyard.3.3.13", item3!.Id);
    }

    [Fact]
    public void DynamicCapacity_DrawItemSorting_DepthOrderingRemainsConsistent()
    {
        // Verifica ordenação determinística de DrawItems via IComparable
        var key1 = new DepthSortKey(feetY: 100f, id: "prop1", sequence: 0);
        var key2 = new DepthSortKey(feetY: 80f, id: "prop2", sequence: 1);
        var key3 = new DepthSortKey(feetY: 120f, id: "prop3", sequence: 2);

        var keys = new[] { key1, key2, key3 };
        Array.Sort(keys);

        Assert.Equal("prop2", keys[0].Id); // Y=80
        Assert.Equal("prop1", keys[1].Id); // Y=100
        Assert.Equal("prop3", keys[2].Id); // Y=120
    }

    [Fact]
    public void PlacedObjectState_JsonSerialization_RoundtripPreservesData()
    {
        var options = new System.Text.Json.JsonSerializerOptions
        {
            PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase,
            UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
        };

        var original = new PlacedObjectState
        {
            Id = "placed.courtyard.10.12.1",
            DefinitionId = "tree",
            TileX = 10,
            TileY = 12,
        };

        string json = System.Text.Json.JsonSerializer.Serialize(original, options);
        Assert.Contains("\"id\":\"placed.courtyard.10.12.1\"", json);
        Assert.Contains("\"definitionId\":\"tree\"", json);
        Assert.Contains("\"tileX\":10", json);
        Assert.Contains("\"tileY\":12", json);

        PlacedObjectState? deserialized = System.Text.Json.JsonSerializer.Deserialize<PlacedObjectState>(json, options);
        Assert.NotNull(deserialized);
        Assert.Equal(original.Id, deserialized.Id);
        Assert.Equal(original.DefinitionId, deserialized.DefinitionId);
        Assert.Equal(original.TileX, deserialized.TileX);
        Assert.Equal(original.TileY, deserialized.TileY);
    }

    private sealed record TestSaveEnvelope
    {
        public required string AreaId { get; init; }
        public PlacedObjectState[]? PlacedObjects { get; init; } = [];
    }

    [Fact]
    public void SavePayload_BackwardsCompatibility_OmittedCollectionDeserializesGracefully()
    {
        var options = new System.Text.Json.JsonSerializerOptions
        {
            PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase,
            UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
        };

        // Simula save antigo (Fase 10) sem o campo 'placedObjects'
        string oldJson = """{"areaId":"courtyard"}""";
        TestSaveEnvelope? loaded = System.Text.Json.JsonSerializer.Deserialize<TestSaveEnvelope>(oldJson, options);

        Assert.NotNull(loaded);
        Assert.Equal("courtyard", loaded.AreaId);
        Assert.NotNull(loaded.PlacedObjects);
        Assert.Empty(loaded.PlacedObjects);

        // Save novo com 'placedObjects'
        string newJson = """{"areaId":"courtyard","placedObjects":[{"id":"p1","definitionId":"tree","tileX":3,"tileY":4}]}""";
        TestSaveEnvelope? loadedNew = System.Text.Json.JsonSerializer.Deserialize<TestSaveEnvelope>(newJson, options);

        Assert.NotNull(loadedNew);
        Assert.Single(loadedNew.PlacedObjects!);
        Assert.Equal("p1", loadedNew.PlacedObjects![0].Id);
    }

    [Fact]
    public void SavePayload_UnmappedMemberHandling_RejectsCorruptOrUnknownFields()
    {
        var options = new System.Text.Json.JsonSerializerOptions
        {
            PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase,
            UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
        };

        string corruptJson = """{"areaId":"courtyard","unknownProperty":"maliciousPayload"}""";
        Assert.Throws<System.Text.Json.JsonException>(() =>
            System.Text.Json.JsonSerializer.Deserialize<TestSaveEnvelope>(corruptJson, options));
    }

    [Fact]
    public void MultiArea_SaveRestoreSimulation_FullRoundtripIntegration()
    {
        var options = new System.Text.Json.JsonSerializerOptions
        {
            PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase,
            UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
        };

        // 1. Criar mundo ativo e colocar objetos em duas áreas distintas
        var world = new WorldState();
        AreaWorldState courtyard = world.GetOrCreate("courtyard");
        AreaWorldState room = world.GetOrCreate("room");

        Assert.True(courtyard.TryAdd("tree", new Point(5, 5), out PlacedObjectState? treeCourtyard));
        Assert.True(room.TryAdd("tree", new Point(2, 3), out PlacedObjectState? treeRoom));

        // 2. Serializar DTOs das áreas
        var areaSnapshots = new List<AreaSnapshotDto>();
        foreach (AreaWorldState area in world.Areas.Values)
        {
            if (area.Count > 0)
            {
                areaSnapshots.Add(new AreaSnapshotDto
                {
                    AreaId = area.AreaId,
                    PlacedObjects = area.GetAll().ToArray(),
                });
            }
        }

        var saveEnvelope = new MultiAreaSaveDto
        {
            ActiveArea = "courtyard",
            Areas = areaSnapshots.ToArray(),
        };

        string json = System.Text.Json.JsonSerializer.Serialize(saveEnvelope, options);

        // 3. Desserializar como novo estado de save
        MultiAreaSaveDto? loadedEnvelope = System.Text.Json.JsonSerializer.Deserialize<MultiAreaSaveDto>(json, options);
        Assert.NotNull(loadedEnvelope);
        Assert.Equal("courtyard", loadedEnvelope.ActiveArea);
        Assert.Equal(2, loadedEnvelope.Areas.Length);

        // 4. Restaurar em uma nova instância limpa de WorldState
        var newWorld = new WorldState();
        foreach (AreaSnapshotDto areaDto in loadedEnvelope.Areas)
        {
            AreaWorldState restoredArea = newWorld.GetOrCreate(areaDto.AreaId);
            restoredArea.Restore(areaDto.PlacedObjects);
        }

        // 5. Validar que cada área possui seu objeto correspondente
        AreaWorldState restoredCourtyard = newWorld.GetOrCreate("courtyard");
        Assert.Equal(1, restoredCourtyard.Count);
        Assert.True(restoredCourtyard.TryGetAt(new Point(5, 5), out PlacedObjectState? cFound));
        Assert.Equal(treeCourtyard!.Id, cFound!.Id);

        AreaWorldState restoredRoom = newWorld.GetOrCreate("room");
        Assert.Equal(1, restoredRoom.Count);
        Assert.True(restoredRoom.TryGetAt(new Point(2, 3), out PlacedObjectState? rFound));
        Assert.Equal(treeRoom!.Id, rFound!.Id);

        // 6. Validar que novos objetos criados após Restore recebem sequência coerente
        Assert.True(restoredCourtyard.TryAdd("tree", new Point(6, 6), out PlacedObjectState? newPlaced));
        Assert.Equal("placed.courtyard.6.6.2", newPlaced!.Id);
    }

    private sealed record MultiAreaSaveDto
    {
        public required string ActiveArea { get; init; }
        public required AreaSnapshotDto[] Areas { get; init; }
    }

    private sealed record AreaSnapshotDto
    {
        public required string AreaId { get; init; }
        public required PlacedObjectState[] PlacedObjects { get; init; }
    }
}
