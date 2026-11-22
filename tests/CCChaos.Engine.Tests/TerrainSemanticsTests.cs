using System.Text.Json.Nodes;
using CCChaos.Engine.Maps;
using CCChaos.Game;
using CCChaos.Game.Farming;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class TerrainSemanticsTests
{
    [Fact]
    public void ReadsAuthoredTerrainFromSharedMaps()
    {
        (TileMap courtyard, TileMap room) = LoadMaps();

        TerrainCell grass = TerrainSemantics.GetCell(courtyard, 10, 20);
        Assert.Equal("grass", grass.Id);
        Assert.True(grass.IsFarmable);
        Assert.True(grass.IsDiggable);

        TerrainCell floor = TerrainSemantics.GetCell(room, 19, 11);
        Assert.Equal("woodFloor", floor.Id);
        Assert.False(floor.IsFarmable);
        Assert.False(floor.IsDiggable);

        TerrainCell water = TerrainSemantics.GetCell(courtyard, 25, 13);
        Assert.Equal("water", water.Id);
        Assert.True(water.Passable);
        Assert.False(water.IsFarmable);
        Assert.False(water.IsDiggable);
    }

    [Fact]
    public void RejectsMissingOrAmbiguousTerrainLayer()
    {
        TileMap noRole = MapTestData.Read(MapTestData.Create());
        InvalidDataException missing = Assert.Throws<InvalidDataException>(() =>
            TerrainSemantics.Validate(noRole, "fixture.tmj"));
        Assert.Contains("layerRole", missing.Message, StringComparison.Ordinal);

        JsonObject data = MapTestData.Create();
        data["layers"]![0]!["properties"] = JsonNode.Parse("""[{"name":"layerRole","value":"terrain"}]""");
        JsonNode clone = data["layers"]![0]!.DeepClone();
        clone["name"] = "Other";
        data["layers"]!.AsArray().Add(clone);
        TileMap ambiguous = MapTestData.Read(data);
        InvalidDataException repeated = Assert.Throws<InvalidDataException>(() =>
            TerrainSemantics.Validate(ambiguous, "fixture.tmj"));
        Assert.Contains("As camadas", repeated.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RejectsFarmableTerrainThatIsNotDiggable()
    {
        JsonObject data = MapTestData.Create();
        data["layers"]![0]!["properties"] = JsonNode.Parse("""[{"name":"layerRole","value":"terrain"}]""");
        data["tilesets"]![0]!["tiles"] = JsonNode.Parse("""
            [{"id":0,"properties":[
              {"name":"terrain","type":"string","value":"grass"},
              {"name":"farmable","type":"bool","value":true},
              {"name":"diggable","type":"bool","value":false}]}]
            """);
        data["layers"]![0]!["data"]![0] = 1;
        TileMap map = MapTestData.Read(data);

        InvalidDataException exception = Assert.Throws<InvalidDataException>(() =>
            TerrainSemantics.Validate(map, "fixture.tmj"));

        Assert.Contains("diggable", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void FarmlandRegionRequiresFarmableTerrainAndKeepsDiggablePathsOut()
    {
        (TileMap courtyard, _) = LoadMaps();
        TileMap farm = TiledMapReader.Load(Path.Combine(
            RepositoryRoot(), "src", "CCChaos.Game", "Data", "Maps", "Farm.tmj"));
        FarmlandCatalog farmland = LoadFarmland();
        FarmRegionDefinition region = Assert.Single(farmland.Regions, item => item.AreaId == "courtyard");
        for (int y = region.TileY; y < region.TileY + region.Height; y++)
            for (int x = region.TileX; x < region.TileX + region.Width; x++)
                Assert.True(TerrainSemantics.IsFarmable(courtyard, x, y),
                    $"O tile ({x}, {y}) da região autorada deveria ser farmável.");

        foreach (FarmRegionDefinition farmRegion in farmland.Regions.Where(item => item.AreaId == "farm"))
            for (int y = farmRegion.TileY; y < farmRegion.TileY + farmRegion.Height; y++)
                for (int x = farmRegion.TileX; x < farmRegion.TileX + farmRegion.Width; x++)
                    Assert.True(TerrainSemantics.IsFarmable(farm, x, y),
                        $"O tile ({x}, {y}) de '{farmRegion.Id}' deveria ser farmável.");

        TerrainCell path = TerrainSemantics.GetCell(courtyard, 14, 18);
        Assert.False(path.IsFarmable);
        Assert.True(path.IsDiggable);

        TerrainCell stone = TerrainSemantics.GetCell(courtyard, 19, 15);
        Assert.False(stone.IsFarmable);
        Assert.False(stone.Passable);
    }

    [Fact]
    public void MissingOptionalCapabilitiesDefaultToNotFarmableAndKeepLegacyMapsValid()
    {
        JsonObject data = MapTestData.Create();
        data["layers"]![0]!["properties"] = JsonNode.Parse("""[{"name":"layerRole","value":"terrain"}]""");
        data["tilesets"]![0]!["tiles"] = JsonNode.Parse("""
            [{"id":0,"properties":[{"name":"terrain","type":"string","value":"grass"}]}]
            """);
        data["layers"]![0]!["data"]![0] = 1;
        TileMap map = MapTestData.Read(data);

        TerrainSemantics.Validate(map, "legacy.tmj");
        TerrainCell cell = TerrainSemantics.GetCell(map, 0, 0);
        Assert.Equal("grass", cell.Id);
        Assert.False(cell.IsFarmable);
        Assert.False(cell.IsDiggable);
    }

    [Fact]
    public void RejectsNonBooleanFarmableProperty()
    {
        JsonObject data = MapTestData.Create();
        data["layers"]![0]!["properties"] = JsonNode.Parse("""[{"name":"layerRole","value":"terrain"}]""");
        data["tilesets"]![0]!["tiles"] = JsonNode.Parse("""
            [{"id":0,"properties":[
              {"name":"terrain","type":"string","value":"grass"},
              {"name":"diggable","type":"bool","value":true},
              {"name":"farmable","type":"string","value":"yes"}]}]
            """);
        data["layers"]![0]!["data"]![0] = 1;
        TileMap map = MapTestData.Read(data);

        InvalidDataException exception = Assert.Throws<InvalidDataException>(() =>
            TerrainSemantics.Validate(map, "fixture.tmj"));
        Assert.Contains("farmable", exception.Message, StringComparison.Ordinal);
    }

    private static FarmlandCatalog LoadFarmland()
    {
        string path = Path.Combine(RepositoryRoot(), "src", "CCChaos.Game", "Data", "farmland.json");
        using FileStream stream = File.OpenRead(path);
        return FarmlandCatalog.ReadDocument(stream);
    }

    private static (TileMap Courtyard, TileMap Room) LoadMaps()
    {
        string root = Path.Combine(RepositoryRoot(), "src", "CCChaos.Game", "Data", "Maps");
        return (TiledMapReader.Load(Path.Combine(root, "Courtyard.tmj")),
            TiledMapReader.Load(Path.Combine(root, "Room.tmj")));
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
