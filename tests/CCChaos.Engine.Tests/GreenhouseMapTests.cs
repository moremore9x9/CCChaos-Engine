using System.Text.Json;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Contratos estruturais da área de estufa e do manifesto temático de conteúdo.
/// </summary>
public sealed class GreenhouseMapTests
{
    private static string ContentRoot() => Path.Combine(FarmingTestData.ProductionContentRoot(), "Content");

    private static JsonDocument Read(string relative) =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine(ContentRoot(), relative)));

    [Fact]
    public void GreenhouseMapDeclaresProtectedTwelveByTenInteriorAndReturnPortal()
    {
        using JsonDocument map = Read("Maps/Greenhouse.tmj");
        JsonElement root = map.RootElement;
        Assert.Equal(20, root.GetProperty("width").GetInt32());
        Assert.Equal(16, root.GetProperty("height").GetInt32());
        Assert.Contains(root.GetProperty("properties").EnumerateArray(),
            property => property.GetProperty("name").GetString() == "climate"
                && property.GetProperty("value").GetString() == "protected");

        JsonElement ground = root.GetProperty("layers").EnumerateArray()
            .Single(layer => layer.GetProperty("name").GetString() == "Ground");
        Assert.Equal(320, ground.GetProperty("data").GetArrayLength());

        JsonElement locations = root.GetProperty("layers").EnumerateArray()
            .Single(layer => layer.GetProperty("name").GetString() == "Locations");
        JsonElement start = locations.GetProperty("objects").EnumerateArray()
            .Single(item => item.GetProperty("name").GetString() == "start");
        Assert.Equal(160, start.GetProperty("x").GetInt32());
        Assert.Equal(208, start.GetProperty("y").GetInt32());

        JsonElement exit = locations.GetProperty("objects").EnumerateArray()
            .Single(item => item.GetProperty("name").GetString() == "toFarm");
        Assert.Equal("farm", Property(exit, "targetMap"));
        Assert.Equal("greenhouseDoor", Property(exit, "targetSpawn"));
        Assert.False(exit.GetProperty("properties").EnumerateArray()
            .Single(property => property.GetProperty("name").GetString() == "requiresInteraction")
            .GetProperty("value").GetBoolean());

        JsonElement obstacles = root.GetProperty("layers").EnumerateArray()
            .Single(layer => layer.GetProperty("name").GetString() == "Obstacles");
        int[] walls = obstacles.GetProperty("data").EnumerateArray().Select(tile => tile.GetInt32()).ToArray();
        int WallAt(int x, int y) => walls[y * 20 + x];
        Assert.Equal(80, WallAt(3, 2));
        Assert.Equal(80, WallAt(16, 13));
        Assert.Equal(0, WallAt(9, 13));
        Assert.Equal(0, WallAt(10, 13));

        int[] groundTiles = ground.GetProperty("data").EnumerateArray().Select(tile => tile.GetInt32()).ToArray();
        int GroundAt(int x, int y) => groundTiles[y * 20 + x];
        Assert.Equal(1, GroundAt(4, 3));
        Assert.Equal(1, GroundAt(15, 12));
        Assert.Equal(65, GroundAt(3, 2));
    }

    [Fact]
    public void GreenhouseOuterBorderHasNoStoneTilesAndLeavesEmptySpace()
    {
        using JsonDocument map = Read("Maps/Greenhouse.tmj");
        JsonElement root = map.RootElement;
        int[] ground = root.GetProperty("layers").EnumerateArray()
            .Single(layer => layer.GetProperty("name").GetString() == "Ground")
            .GetProperty("data").EnumerateArray().Select(tile => tile.GetInt32()).ToArray();
        int[] obstacles = root.GetProperty("layers").EnumerateArray()
            .Single(layer => layer.GetProperty("name").GetString() == "Obstacles")
            .GetProperty("data").EnumerateArray().Select(tile => tile.GetInt32()).ToArray();

        // Apenas grama (1) e piso de madeira (65) permanecem no Ground; o antigo
        // contorno de terra/pedra (13) virou espaço vazio (0).
        Assert.Equal(320, ground.Length);
        Assert.Equal(120, ground.Count(tile => tile == 1));
        Assert.Equal(46, ground.Count(tile => tile == 65));
        Assert.Equal(154, ground.Count(tile => tile == 0));
        Assert.DoesNotContain(13, ground);

        // Apenas as paredes de madeira (80) permanecem nos Obstacles; o anel de
        // pedra externo (33) virou espaço vazio (0).
        Assert.Equal(320, obstacles.Length);
        Assert.Equal(46, obstacles.Count(tile => tile == 80));
        Assert.Equal(274, obstacles.Count(tile => tile == 0));
        Assert.DoesNotContain(33, obstacles);

        int GroundAt(int x, int y) => ground[y * 20 + x];
        int ObstacleAt(int x, int y) => obstacles[y * 20 + x];
        Assert.Equal(0, GroundAt(0, 0));
        Assert.Equal(0, GroundAt(10, 14));
        Assert.Equal(0, GroundAt(1, 14));
        Assert.Equal(0, ObstacleAt(0, 0));
        Assert.Equal(0, ObstacleAt(10, 15));
        Assert.Equal(0, ObstacleAt(1, 14));
        // A moldura de madeira e o vão da porta continuam intactos.
        Assert.Equal(65, GroundAt(3, 2));
        Assert.Equal(80, ObstacleAt(3, 2));
        Assert.Equal(80, ObstacleAt(16, 13));
        Assert.Equal(0, ObstacleAt(9, 13));
        Assert.Equal(0, ObstacleAt(10, 13));
    }

    [Fact]
    public void GreenhouseFarmlandIsExactlyTwelveByTenAndInsideTheMap()
    {
        using JsonDocument farmland = Read("Data/farmland.json");
        JsonElement region = farmland.RootElement.GetProperty("regions").EnumerateArray()
            .Single(item => item.GetProperty("id").GetString() == "greenhouse.main");
        Assert.Equal("greenhouse", region.GetProperty("areaId").GetString());
        Assert.Equal((4, 3, 12, 10),
            (region.GetProperty("tileX").GetInt32(), region.GetProperty("tileY").GetInt32(),
             region.GetProperty("width").GetInt32(), region.GetProperty("height").GetInt32()));
    }

    [Fact]
    public void SettingsLoadsGreenhouseAndFarmLinksBothDirections()
    {
        using JsonDocument settings = Read("Data/settings.json");
        string[] maps = settings.RootElement.GetProperty("mapFiles").EnumerateArray()
            .Select(item => item.GetString()!).ToArray();
        Assert.Contains("Maps/Greenhouse.tmj", maps);

        using JsonDocument farm = Read("Maps/Farm.tmj");
        JsonElement farmLocations = farm.RootElement.GetProperty("layers").EnumerateArray()
            .Single(layer => layer.GetProperty("name").GetString() == "Locations");
        JsonElement portal = farmLocations.GetProperty("objects").EnumerateArray()
            .Single(item => item.GetProperty("name").GetString() == "toGreenhouse");
        Assert.Equal("greenhouse", Property(portal, "targetMap"));
        Assert.Equal("start", Property(portal, "targetSpawn"));
        Assert.True(portal.GetProperty("properties").EnumerateArray()
            .Single(property => property.GetProperty("name").GetString() == "requiresInteraction")
            .GetProperty("value").GetBoolean());
    }

    [Fact]
    public void ContentManifestHasUniqueIdsAndExistingThemePaths()
    {
        using JsonDocument manifest = Read("Manifests/assets.json");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (JsonElement entry in manifest.RootElement.GetProperty("entries").EnumerateArray())
        {
            string id = entry.GetProperty("id").GetString()!;
            string path = entry.GetProperty("path").GetString()!;
            string state = entry.GetProperty("state").GetString()!;
            Assert.True(ids.Add(id), $"ID duplicado no manifesto: {id}");
            Assert.True(File.Exists(Path.Combine(ContentRoot(), path)), $"Asset ausente: {path}");
            Assert.True(state is "owner-authored" or "provisional", $"Estado inválido: {state}");
        }

        Assert.Contains(manifest.RootElement.GetProperty("entries").EnumerateArray(),
            entry => entry.GetProperty("path").GetString() == "Maps/Greenhouse.tmj"
                && entry.GetProperty("state").GetString() == "provisional");
        Assert.Contains(manifest.RootElement.GetProperty("entries").EnumerateArray(),
            entry => entry.GetProperty("path").GetString() == "Tilesheets/FarmGreenhouse.png"
                && entry.GetProperty("state").GetString() == "provisional");
    }

    private static string? Property(JsonElement item, string name) =>
        item.GetProperty("properties").EnumerateArray()
            .Single(property => property.GetProperty("name").GetString() == name)
            .GetProperty("value").GetString();
}
