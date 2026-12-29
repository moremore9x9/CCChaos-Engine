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
        (TileMap farm, TileMap farmhouse) = LoadMaps();

        TerrainCell grass = TerrainSemantics.GetCell(farm, 10, 20);
        Assert.Equal("grass", grass.Id);
        Assert.True(grass.IsFarmable);
        Assert.True(grass.IsDiggable);

        TerrainCell floor = TerrainSemantics.GetCell(farmhouse, 1, 1);
        Assert.Equal("woodFloor", floor.Id);
        Assert.False(floor.IsFarmable);
        Assert.False(floor.IsDiggable);

        TerrainCell water = TerrainSemantics.GetCell(farm, 90, 50);
        Assert.Equal("water", water.Id);
        Assert.False(water.Passable);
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
        (TileMap farm, _) = LoadMaps();
        FarmlandCatalog farmland = LoadFarmland();
                foreach (FarmRegionDefinition farmRegion in farmland.Regions.Where(item => item.AreaId == "farm"))
            for (int y = farmRegion.TileY; y < farmRegion.TileY + farmRegion.Height; y++)
                for (int x = farmRegion.TileX; x < farmRegion.TileX + farmRegion.Width; x++)
                    Assert.True(TerrainSemantics.IsFarmable(farm, x, y),
                        $"O tile ({x}, {y}) de '{farmRegion.Id}' deveria ser farmável.");

        TerrainCell path = TerrainSemantics.GetCell(farm, 81, 12);
        Assert.False(path.IsFarmable);
        Assert.True(path.IsDiggable);

        TerrainCell border = TerrainSemantics.GetCell(farm, 0, 0);
        Assert.Equal("grass", border.Id);
        Assert.True(border.IsFarmable);
        Assert.True(border.IsDiggable);
        Assert.True(border.Passable);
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
        string path = Path.Combine(FarmingTestData.ProductionContentRoot(), "Content", "Data", "farmland.json");
        using FileStream stream = File.OpenRead(path);
        return FarmlandCatalog.ReadDocument(stream);
    }

    private static (TileMap Farm, TileMap Farmhouse) LoadMaps()
    {
        string root = Path.Combine(FarmingTestData.ProductionContentRoot(), "Content", "Maps");
        return (TiledMapReader.Load(Path.Combine(root, "Farm.tmj")),
            TiledMapReader.Load(Path.Combine(root, "Farmhouse.tmj")));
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
