using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CCChaos.Engine.Maps;
using CCChaos.Engine.Rendering;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class TiledMapTests
{
    [Fact]
    public void ResolvesMultipleEmbeddedTileSetsAndTheirLocalProperties()
    {
        JsonObject data = MapTestData.Create();
        JsonNode second = data["tilesets"]![0]!.DeepClone();
        second["firstgid"] = 10;
        data["tilesets"]!.AsArray().Add(second);
        data["layers"]![0]!["data"]![0] = 11;
        TileMap map = MapTestData.Read(data);

        Assert.Equal(-1, map.GetTileSetIndex(0));
        Assert.Equal(0, map.GetTileSetIndex(1));
        Assert.Equal(1, map.GetTileSetIndex(10));
        Assert.True(map.IsSolid(0, 0));
        Assert.True(map.IsSolid(-1, 0));
        Assert.True(map.IsSolid(8, 0));
        Assert.False(map.IsSolid(1, 0));
        Assert.Empty(map.TileSets[0].GetTileProperties(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => map.GetTileSetIndex(3));
        Assert.Throws<ArgumentOutOfRangeException>(() => map.GetTileSetIndex(0x80000001));
        Assert.Throws<ArgumentOutOfRangeException>(() => map.TileSets[0].GetTileProperties(2));
        Assert.Throws<ArgumentOutOfRangeException>(() => map.Layers[0].GetTile(-1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => map.Layers[0].GetTile(0, 6));
    }

    [Fact]
    public void RetainsLayerPropertiesAndResolvesTileMetadataByGid()
    {
        JsonObject data = MapTestData.Create();
        data["layers"]![0]!["properties"] = JsonNode.Parse("""
            [{"name":"layerRole","type":"string","value":"terrain"},
             {"name":"active","type":"bool","value":true}]
            """);
        data["layers"]![0]!["data"]![3 * 8 + 2] = 2;
        JsonNode detail = data["layers"]![0]!.DeepClone();
        detail["name"] = "Detail";
        detail["properties"] = JsonNode.Parse("""[{"name":"layerRole","type":"string","value":"detail"}]""");
        detail["data"]![3 * 8 + 2] = 1;
        data["layers"]!.AsArray().Add(detail);
        TileMap map = MapTestData.Read(data);

        Assert.Equal("terrain", map.Layers[0].Properties["layerRole"].GetString());
        Assert.True(map.Layers[0].Properties["active"].GetBoolean());
        Assert.Equal("detail", map.Layers[1].Properties["layerRole"].GetString());

        IReadOnlyDictionary<string, JsonElement> solid = map.GetTileProperties(map.Layers[0], 2, 3);
        Assert.True(solid["solid"].GetBoolean());
        Assert.Empty(map.GetTileProperties(map.Layers[0], 0, 0));
        Assert.Empty(map.GetTileProperties(map.Layers[1], 2, 3));
        Assert.Throws<ArgumentNullException>(() => map.GetTileProperties(null!, 0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => map.GetTileProperties(map.Layers[0], -1, 0));
        TileMap other = MapTestData.Read(MapTestData.Create());
        Assert.Throws<ArgumentException>(() => map.GetTileProperties(other.Layers[0], 0, 0));
        var properties = Assert.IsAssignableFrom<IDictionary<string, JsonElement>>(map.Layers[0].Properties);
        Assert.Throws<NotSupportedException>(() => properties.Clear());
    }

    [Fact]
    public void KeepsHiddenCollisionAndMapsExplicitLogicalLayers()
    {
        JsonObject data = MapTestData.Create();
        MapTestData.SetSolid(data, 2, 1);
        data["layers"]![0]!["visible"] = false;
        data["layers"]![0]!["opacity"] = 0.5;
        data["layers"]![0]!["properties"] = JsonNode.Parse("""[{"name":"renderLayer","type":"string","value":"foreground"}]""");
        TileMap map = MapTestData.Read(data);

        Assert.True(map.IsSolid(2, 1));
        Assert.False(map.Layers[0].Visible);
        Assert.Equal(0.5f, map.Layers[0].Opacity);
        Assert.Equal(RenderLayer.Foreground, map.Layers[0].RenderLayer);
    }

    [Fact]
    public void ParsesOptionalDepthModeAndKeepsLegacyLayersFlat()
    {
        JsonObject data = MapTestData.Create();
        data["layers"]![0]!["properties"] = JsonNode.Parse(
            """[{"name":"renderLayer","type":"string","value":"background"}]""");
        JsonNode sorted = data["layers"]![0]!.DeepClone();
        sorted["name"] = "Conditional";
        sorted["properties"] = JsonNode.Parse("""
            [{"name":"renderLayer","type":"string","value":"world"},
             {"name":"depthMode","type":"string","value":"feet"}]
            """);
        JsonNode flat = data["layers"]![0]!.DeepClone();
        flat["name"] = "ExplicitFlat";
        flat["properties"] = JsonNode.Parse("""[{"name":"depthMode","type":"string","value":"flat"}]""");
        data["layers"]!.AsArray().Add(sorted);
        data["layers"]!.AsArray().Add(flat);

        TileMap map = MapTestData.Read(data);

        Assert.False(map.Layers[0].IsDepthSorted);
        Assert.True(map.Layers[1].IsDepthSorted);
        Assert.Equal(RenderLayer.World, map.Layers[1].RenderLayer);
        Assert.False(map.Layers[2].IsDepthSorted);
    }

    [Theory]
    [InlineData("\"sorted\"")]
    [InlineData("\"F\"")]
    [InlineData("true")]
    public void RejectsInvalidDepthMode(string jsonValue)
    {
        JsonObject data = MapTestData.Create();
        data["layers"]![0]!["properties"] = JsonNode.Parse(
            $$"""[{"name":"depthMode","value":{{jsonValue}}}]""");

        InvalidDataException exception = Assert.Throws<InvalidDataException>(() => MapTestData.Read(data));

        Assert.Contains("depthMode", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RetainsOwnedPropertiesAndObjectsWithoutClosingCallerStream()
    {
        JsonObject data = MapTestData.Create();
        data["properties"] = JsonNode.Parse("""[{"name":"label","value":"ação"},{"name":"count","type":"int","value":4},{"name":"ratio","type":"float","value":0.5}]""");
        data["layers"]!.AsArray().Add(JsonNode.Parse("""
            {"type":"objectgroup","name":"Locations","objects":[
              {"id":1,"name":"start","type":"spawn","point":true,"x":16.5,"y":32},
              {"id":2,"name":"door","type":"transition","x":64,"y":32,"width":16,"height":24,
               "properties":[{"name":"targetMap","value":"farmhouse"}]}]}
            """));
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(data.ToJsonString()));
        TileMap map = TiledMapReader.Read(stream);

        Assert.True(stream.CanRead);
        Assert.Equal("ação", map.Properties["label"].GetString());
        Assert.Equal(4, map.Properties["count"].GetInt32());
        Assert.Equal(0.5, map.Properties["ratio"].GetDouble());
        Assert.Equal(new Vector2(16.5f, 32), map.Objects[0].Position);
        Assert.False(map.Objects[0].Intersects(Vector2.Zero, new Vector2(100)));
        Assert.False(map.Objects[1].Intersects(new Vector2(48, 32), new Vector2(16)));
        Assert.True(map.Objects[1].Intersects(new Vector2(49, 32), new Vector2(16)));
        Assert.Equal("farmhouse", map.Objects[1].Properties["targetMap"].GetString());
        var properties = Assert.IsAssignableFrom<IDictionary<string, JsonElement>>(map.Properties);
        Assert.Throws<NotSupportedException>(() => properties.Clear());
    }

    [Theory]
    [InlineData(0, 0, 480, 270, 0, 0, 30, 17)]
    [InlineData(8, 9, 480, 270, 0, 0, 31, 18)]
    [InlineData(-8, -9, 32, 32, 0, 0, 2, 2)]
    [InlineData(1536, 1024, 32, 32, 96, 64, 0, 0)]
    [InlineData(-100, -100, 16, 16, 0, 0, 0, 0)]
    public void CullsPartialTilesAndOffMapViews(int x, int y, int width, int height, int left, int top, int columns, int rows)
    {
        TileMap map = MapTestData.Read(MapTestData.Create(96, 64));
        Assert.Equal(new Rectangle(left, top, columns, rows), map.GetVisibleTileBounds(new Vector2(x, y), new Point(width, height)));
    }

    [Theory]
    [InlineData(0, 0, 640, 360, 0, 0, 40, 23)]
    [InlineData(100, 100, 240, 135, 6, 6, 16, 9)]
    public void CullsUsingWorldSpaceViewportForCameraZoom(int x, int y, float width, float height,
        int left, int top, int columns, int rows)
    {
        TileMap map = MapTestData.Read(MapTestData.Create(96, 64));

        Assert.Equal(new Rectangle(left, top, columns, rows),
            map.GetVisibleTileBounds(new Vector2(x, y), new Vector2(width, height)));
    }

    [Theory]
    [InlineData(0f, 270f)]
    [InlineData(480f, 0f)]
    [InlineData(float.NaN, 270f)]
    [InlineData(float.PositiveInfinity, 270f)]
    public void RejectsInvalidWorldSpaceViewport(float width, float height)
    {
        TileMap map = MapTestData.Read(MapTestData.Create(96, 64));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            map.GetVisibleTileBounds(Vector2.Zero, new Vector2(width, height)));
    }

    [Theory]
    [InlineData(2147483649L)]
    [InlineData(1073741825L)]
    [InlineData(536870913L)]
    [InlineData(268435457L)]
    [InlineData(3L)]
    [InlineData(-1L)]
    public void RejectsUndefinedOrTransformedGidsWithCellContext(long gid)
    {
        JsonObject data = MapTestData.Create();
        data["layers"]![0]!["data"]![0] = gid;
        InvalidDataException exception = Assert.Throws<InvalidDataException>(() => MapTestData.Read(data));
        Assert.Contains("fixture.tmj", exception.Message);
        Assert.Contains("layers[0]", exception.Message);
        Assert.Contains("data[0]", exception.Message);
    }

    [Theory]
    [InlineData("orientation", "isometric")]
    [InlineData("renderorder", "left-up")]
    [InlineData("backgroundcolor", "#ffffff")]
    public void RejectsUnsupportedMapFeatures(string field, string value)
    {
        JsonObject data = MapTestData.Create();
        data[field] = value;
        Assert.Throws<InvalidDataException>(() => MapTestData.Read(data));
    }

    [Theory]
    [InlineData("encoding", "base64")]
    [InlineData("compression", "zlib")]
    [InlineData("type", "group")]
    [InlineData("type", "imagelayer")]
    [InlineData("mode", "multiply")]
    [InlineData("tintcolor", "#ff0000")]
    public void RejectsUnsupportedLayerFeatures(string field, string value)
    {
        JsonObject data = MapTestData.Create();
        data["layers"]![0]![field] = value;
        Assert.Throws<InvalidDataException>(() => MapTestData.Read(data));
    }

    [Theory]
    [InlineData("width", 7)]
    [InlineData("offsetx", 1)]
    [InlineData("y", 1)]
    [InlineData("parallaxx", 0.5)]
    [InlineData("opacity", 2)]
    public void RejectsInvalidLayerGeometry(string field, double value)
    {
        JsonObject data = MapTestData.Create();
        data["layers"]![0]![field] = value;
        Assert.Throws<InvalidDataException>(() => MapTestData.Read(data));
    }

    [Fact]
    public void RejectsInfiniteEncodedIncompleteAndOverflowingMaps()
    {
        JsonObject data = MapTestData.Create();
        data["infinite"] = true;
        Assert.Throws<InvalidDataException>(() => MapTestData.Read(data));
        data["infinite"] = false;
        data["layers"]![0]!["data"] = "AAAA";
        Assert.Throws<InvalidDataException>(() => MapTestData.Read(data));
        data["layers"]![0]!["data"] = new JsonArray(1);
        Assert.Throws<InvalidDataException>(() => MapTestData.Read(data));
        data["width"] = int.MaxValue;
        Assert.Throws<InvalidDataException>(() => MapTestData.Read(data));
    }

    [Fact]
    public void RejectsExternalOverlappingOrInvalidTileSetsAndMistypedSolid()
    {
        JsonObject data = MapTestData.Create();
        data["tilesets"]![0]!["source"] = "test.tsj";
        Assert.Throws<InvalidDataException>(() => MapTestData.Read(data));
        data["tilesets"]![0]!.AsObject().Remove("source");
        JsonNode second = data["tilesets"]![0]!.DeepClone();
        second["firstgid"] = 2;
        data["tilesets"]!.AsArray().Add(second);
        Assert.Throws<InvalidDataException>(() => MapTestData.Read(data));
        data["tilesets"]!.AsArray().RemoveAt(1);
        data["tilesets"]![0]!["tiles"]![0]!["properties"]![0]!["type"] = "string";
        data["tilesets"]![0]!["tiles"]![0]!["properties"]![0]!["value"] = "true";
        Assert.Throws<InvalidDataException>(() => MapTestData.Read(data));
        data["tilesets"]![0]!["tilecount"] = 3;
        Assert.Throws<InvalidDataException>(() => MapTestData.Read(data));
    }

    [Theory]
    [InlineData("rotation", "90")]
    [InlineData("gid", "1")]
    [InlineData("template", "\"npc.tx\"")]
    [InlineData("polygon", "[]")]
    [InlineData("ellipse", "true")]
    public void RejectsUnsupportedObjectShapes(string field, string json)
    {
        JsonObject data = MapTestData.Create();
        data["layers"]!.AsArray().Add(JsonNode.Parse("""{"type":"objectgroup","name":"Objects","objects":[{"id":1,"point":true,"x":0,"y":0}]}"""));
        data["layers"]![1]!["objects"]![0]![field] = JsonNode.Parse(json);
        Assert.Throws<InvalidDataException>(() => MapTestData.Read(data));
    }

    [Fact]
    public void RejectsDuplicateObjectIdsAndProperties()
    {
        JsonObject data = MapTestData.Create();
        data["layers"]!.AsArray().Add(JsonNode.Parse("""{"type":"objectgroup","name":"Objects","objects":[{"id":1,"point":true,"x":0,"y":0},{"id":1,"point":true,"x":1,"y":1}]}"""));
        Assert.Throws<InvalidDataException>(() => MapTestData.Read(data));
        data["layers"]!.AsArray().RemoveAt(1);
        data["properties"] = JsonNode.Parse("""[{"name":"tag","value":"a"},{"name":"tag","value":"b"}]""");
        Assert.Throws<InvalidDataException>(() => MapTestData.Read(data));
    }

    [Fact]
    public void RejectsUnknownRuntimeFieldsAndDuplicateJsonFields()
    {
        JsonObject data = MapTestData.Create();
        data["unexpectedFeature"] = true;
        Assert.Throws<InvalidDataException>(() => MapTestData.Read(data));
        data.Remove("unexpectedFeature");
        string json = data.ToJsonString().Replace("\"type\":\"map\"", "\"type\":\"map\",\"type\":\"map\"", StringComparison.Ordinal);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        Assert.Throws<InvalidDataException>(() => TiledMapReader.Read(stream));
    }

    [Fact]
    public void HandlesExtremeCullingAndRejectsInvalidViews()
    {
        TileMap map = MapTestData.Read(MapTestData.Create());
        Assert.Equal(new Rectangle(8, 6, 0, 0), map.GetVisibleTileBounds(new Vector2(float.MaxValue), new Point(480, 270)));
        Assert.Equal(Rectangle.Empty, map.GetVisibleTileBounds(new Vector2(-float.MaxValue), new Point(480, 270)));
        Assert.Throws<ArgumentOutOfRangeException>(() => map.GetVisibleTileBounds(new Vector2(float.NaN, 0), new Point(480, 270)));
        Assert.Throws<ArgumentOutOfRangeException>(() => map.GetVisibleTileBounds(Vector2.Zero, Point.Zero));
    }
}
