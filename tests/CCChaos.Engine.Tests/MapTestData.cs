using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CCChaos.Engine.Maps;

namespace CCChaos.Engine.Tests;

internal static class MapTestData
{
    public static JsonObject Create(int width = 8, int height = 6, int tileWidth = 16, int tileHeight = 16)
        => JsonSerializer.SerializeToNode(new
        {
            type = "map",
            orientation = "orthogonal",
            renderorder = "right-down",
            infinite = false,
            width,
            height,
            tilewidth = tileWidth,
            tileheight = tileHeight,
            tilesets = new[]
            {
                new
                {
                    firstgid = 1,
                    name = "Test",
                    image = "test.png",
                    imagewidth = tileWidth * 2,
                    imageheight = tileHeight,
                    tilewidth = tileWidth,
                    tileheight = tileHeight,
                    columns = 2,
                    tilecount = 2,
                    tiles = new[] { new { id = 1, properties = new object[] { new { name = "solid", type = "bool", value = true }, new { name = "terrain", type = "string", value = "dirt" } } } },
                },
            },
            layers = new[]
            {
                new { type = "tilelayer", name = "Ground", width, height, data = new uint[width * height] },
            },
        })!.AsObject();

    public static void SetSolid(JsonObject map, int column, int row) => map["layers"]![0]!["data"]![row * map["width"]!.GetValue<int>() + column] = 2;

    public static TileMap Read(JsonObject map)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(map.ToJsonString()));
        return TiledMapReader.Read(stream, "fixture.tmj");
    }
}
