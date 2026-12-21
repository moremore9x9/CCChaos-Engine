using System.Text.Json.Nodes;
using CCChaos.Engine.Maps;
using CCChaos.Game;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>Contrato do parser para props que declaram shippingBinId.</summary>
public sealed class ShippingMapTests
{
    private static readonly PropAssets.PropDefinition ShippingProp =
        new(new Rectangle(48, 16, 16, 16), new Vector2(16, 16), new Vector2(16, 16), Vector2.Zero);

    [Fact]
    public void ParserReadsShippingBinIdWithoutContainerId()
    {
        JsonObject data = CreateMap();
        MapTestData.SetSolid(data, 2, 2);
        AddProp(data, 1, "shipping.farm", "shippingBin", 2, 2,
            ("entityId", "shipping.farm"),
            ("propId", "shippingBin"),
            ("shippingBinId", "farmhouse.shipping"));

        MapAssets.Definition definition = ReadDefinition(data);

        MapAssets.PropPlacement prop = Assert.Single(definition.Props);
        Assert.Equal("shipping.farm", prop.Id);
        Assert.Null(prop.ContainerId);
        Assert.Equal("farmhouse.shipping", prop.ShippingBinId);
        Assert.Equal(new Vector2(32, 32), prop.Position);
        Assert.Equal("shipping.farm", definition.FindPropAt(new Point(2, 2))?.Id);
    }

    [Fact]
    public void ParserRejectsPropWithContainerAndShippingBinTogether()
    {
        JsonObject data = CreateMap();
        MapTestData.SetSolid(data, 2, 2);
        AddProp(data, 1, "conflict.prop", "shippingBin", 2, 2,
            ("entityId", "conflict.prop"),
            ("propId", "shippingBin"),
            ("containerId", "farmhouse.chest"),
            ("shippingBinId", "farmhouse.shipping"));

        InvalidDataException error = Assert.Throws<InvalidDataException>(() => ReadDefinition(data));
        Assert.Contains("containerId e shippingBinId", error.Message);
    }

    [Fact]
    public void ParserRejectsDuplicateShippingBinIds()
    {
        JsonObject data = CreateMap();
        MapTestData.SetSolid(data, 2, 2);
        MapTestData.SetSolid(data, 3, 2);
        AddProp(data, 1, "shipping.first", "shippingBin", 2, 2,
            ("entityId", "shipping.first"),
            ("propId", "shippingBin"),
            ("shippingBinId", "farmhouse.shipping"));
        AddProp(data, 2, "shipping.second", "shippingBin", 3, 2,
            ("entityId", "shipping.second"),
            ("propId", "shippingBin"),
            ("shippingBinId", "farmhouse.shipping"));

        InvalidDataException error = Assert.Throws<InvalidDataException>(() => ReadDefinition(data));
        Assert.Contains("shippingBinId repetido: 'farmhouse.shipping'", error.Message);
    }

    [Fact]
    public void ParserStillRejectsDuplicateContainerIds()
    {
        JsonObject data = CreateMap();
        MapTestData.SetSolid(data, 2, 2);
        MapTestData.SetSolid(data, 3, 2);
        AddProp(data, 1, "chest.first", "chest", 2, 2,
            ("entityId", "chest.first"),
            ("propId", "shippingBin"),
            ("containerId", "farmhouse.chest"));
        AddProp(data, 2, "chest.second", "chest", 3, 2,
            ("entityId", "chest.second"),
            ("propId", "shippingBin"),
            ("containerId", "farmhouse.chest"));

        InvalidDataException error = Assert.Throws<InvalidDataException>(() => ReadDefinition(data));
        Assert.Contains("containerId repetido: 'farmhouse.chest'", error.Message);
    }

    [Fact]
    public void ParserAcceptsDistinctShippingAndContainerProps()
    {
        JsonObject data = CreateMap();
        MapTestData.SetSolid(data, 2, 2);
        MapTestData.SetSolid(data, 3, 2);
        AddProp(data, 1, "chest.first", "chest", 2, 2,
            ("entityId", "chest.first"),
            ("propId", "shippingBin"),
            ("containerId", "farmhouse.chest"));
        AddProp(data, 2, "shipping.first", "shippingBin", 3, 2,
            ("entityId", "shipping.first"),
            ("propId", "shippingBin"),
            ("shippingBinId", "farmhouse.shipping"));

        MapAssets.Definition definition = ReadDefinition(data);

        Assert.Equal(2, definition.Props.Count);
        Assert.Equal("farmhouse.chest", definition.Props[0].ContainerId);
        Assert.Null(definition.Props[0].ShippingBinId);
        Assert.Null(definition.Props[1].ContainerId);
        Assert.Equal("farmhouse.shipping", definition.Props[1].ShippingBinId);
    }

    private static MapAssets.Definition ReadDefinition(JsonObject data)
    {
        TileMap map = MapTestData.Read(data);
        return MapAssets.Definition.Read(map, "fixture.tmj", 16, new Vector2(16, 16),
            id => id == "shippingBin"
                ? ShippingProp
                : throw new InvalidOperationException($"Prop inesperado: {id}"));
    }

    private static JsonObject CreateMap()
    {
        JsonObject data = MapTestData.Create();
        data["properties"] = JsonNode.Parse(
            """[{"name":"mapId","type":"string","value":"fixture"}]""");
        data["layers"]![0]!["properties"] = JsonNode.Parse("""
            [{"name":"layerRole","type":"string","value":"terrain"},
             {"name":"renderLayer","type":"string","value":"background"}]
            """);
        return data;
    }

    private static void AddProp(JsonObject data, int id, string entityId, string propId,
        int column, int row, params (string Name, string Value)[] properties)
    {
        JsonArray layers = data["layers"]!.AsArray();
        JsonObject? group = layers
            .Select(node => node!.AsObject())
            .SingleOrDefault(layer => layer["type"]?.GetValue<string>() == "objectgroup");
        if (group is null)
        {
            group = new JsonObject
            {
                ["id"] = 2,
                ["name"] = "Locations",
                ["type"] = "objectgroup",
                ["opacity"] = 1,
                ["visible"] = true,
                ["x"] = 0,
                ["y"] = 0,
                ["draworder"] = "topdown",
                ["objects"] = new JsonArray(),
            };
            layers.Add(group);
        }
        var serializedProperties = new JsonArray();
        foreach ((string name, string value) in properties)
        {
            serializedProperties.Add(new JsonObject
            {
                ["name"] = name,
                ["type"] = "string",
                ["value"] = value,
            });
        }
        group["objects"]!.AsArray().Add(new JsonObject
        {
            ["id"] = id,
            ["name"] = entityId,
            ["type"] = "prop",
            ["x"] = column * 16,
            ["y"] = row * 16,
            ["width"] = 16,
            ["height"] = 16,
            ["visible"] = true,
            ["rotation"] = 0,
            ["opacity"] = 1,
            ["properties"] = serializedProperties,
        });
    }
}
