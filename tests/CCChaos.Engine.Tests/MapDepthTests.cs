using System.Text.Json.Nodes;
using CCChaos.Engine.Maps;
using CCChaos.Engine.Rendering;
using CCChaos.Game;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class MapDepthTests
{
    [Fact]
    public void ReadsConditionalLayerAsOneStableVisualUnit()
    {
        JsonObject data = CreateMap();
        JsonNode layer = AddDepthLayer(data);
        SetCells(layer, (2, 2), (3, 2), (4, 2), (2, 3), (3, 3), (4, 3));

        MapAssets.Definition definition = ReadDefinition(data);
        MapAssets.DepthElement element = Assert.Single(definition.DepthElements);

        Assert.Equal("depth:GardenHedge", element.Id);
        Assert.Equal(4 * 16, element.FeetY);
        Assert.Equal(new Rectangle(32, 32, 48, 32), element.VisualBounds);
        Assert.Equal(6, element.Cells.Count);
        Assert.Equal((2, 2), (element.Cells[0].Column, element.Cells[0].Row));
        Assert.Equal((4, 3), (element.Cells[5].Column, element.Cells[5].Row));
        Assert.False(definition.Map.IsSolid(2, 2));
        Assert.False(definition.Map.IsSolid(4, 3));
    }

    [Fact]
    public void CullsByVisualBoundsInsteadOfOnlyTheSupportRow()
    {
        JsonObject data = CreateMap();
        JsonNode layer = AddDepthLayer(data);
        SetCells(layer, (2, 2), (3, 2), (4, 2), (2, 3), (3, 3), (4, 3));
        MapAssets.DepthElement element = Assert.Single(ReadDefinition(data).DepthElements);

        // A linha de apoio fica fora da viewport, mas a parte superior continua visível.
        Assert.True(element.IsVisible(new Rectangle(32, 32, 48, 16)));
        Assert.True(element.IsVisible(new Rectangle(32, 32, 1, 1)));
        Assert.False(element.IsVisible(new Rectangle(32, 64, 48, 16)));
        Assert.False(element.IsVisible(new Rectangle(0, 0, 32, 32)));
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.25f)]
    [InlineData(2f)]
    public void ConditionalLayerSortsAfterNorthActorAndBeforeSouthActorAtEveryZoom(float zoom)
    {
        JsonObject data = CreateMap();
        JsonNode layer = AddDepthLayer(data);
        SetCells(layer, (2, 2), (3, 2), (2, 3), (3, 3));
        MapAssets.DepthElement element = Assert.Single(ReadDefinition(data).DepthElements);

        var camera = new Camera2D { Position = new Vector2(32, 32), Zoom = zoom };
        Rectangle view = camera.GetVisibleWorldBounds(new Point(480, 270));
        Assert.True(element.IsVisible(view));

        var elementKey = new DepthSortKey(element.FeetY, element.Id);
        var north = new DepthSortKey(element.FeetY - 1, "player");
        var south = new DepthSortKey(element.FeetY + 1, "player");
        var tie = new DepthSortKey(element.FeetY, "player");

        // Norte: o ator é desenhado antes, então a camada condicional o cobre.
        Assert.True(DepthSort.Compare(north, elementKey) < 0);
        // Sul: a camada é desenhada antes, então o ator cobre a camada.
        Assert.True(DepthSort.Compare(elementKey, south) < 0);
        // Empate: ID estável decide, sem depender de ordem de inserção.
        Assert.True(DepthSort.Compare(elementKey, tie) < 0);
    }

    [Fact]
    public void EmptyOrHiddenConditionalLayersRemainCompatible()
    {
        JsonObject empty = CreateMap();
        AddDepthLayer(empty);
        InvalidDataException emptyError = Assert.Throws<InvalidDataException>(() => ReadDefinition(empty));
        Assert.Contains("sem células", emptyError.Message, StringComparison.Ordinal);

        JsonObject hidden = CreateMap();
        AddDepthLayer(hidden, visible: false);
        Assert.Empty(ReadDefinition(hidden).DepthElements);

        Assert.Empty(ReadDefinition(CreateMap()).DepthElements);
    }

    [Fact]
    public void RejectsTerrainOrNonWorldConditionalLayers()
    {
        JsonObject terrain = CreateMap();
        terrain["layers"]![0]!["properties"] = JsonNode.Parse("""
            [{"name":"layerRole","type":"string","value":"terrain"},
             {"name":"renderLayer","type":"string","value":"world"},
             {"name":"depthMode","type":"string","value":"feet"}]
            """);
        InvalidDataException terrainError = Assert.Throws<InvalidDataException>(() => ReadDefinition(terrain));
        Assert.Contains("terreno", terrainError.Message, StringComparison.Ordinal);

        JsonObject background = CreateMap();
        AddDepthLayer(background, renderLayer: "background");
        InvalidDataException backgroundError = Assert.Throws<InvalidDataException>(() => ReadDefinition(background));
        Assert.Contains("renderLayer=world", backgroundError.Message, StringComparison.Ordinal);
    }

    private static MapAssets.Definition ReadDefinition(JsonObject data)
    {
        TileMap map = MapTestData.Read(data);
        return MapAssets.Definition.Read(map, "fixture.tmj", 16, new Vector2(16, 16),
            _ => throw new InvalidOperationException("O fixture não referencia props."));
    }

    private static JsonObject CreateMap()
    {
        JsonObject data = MapTestData.Create();
        data["properties"] = JsonNode.Parse("""[{"name":"mapId","type":"string","value":"fixture"}]""");
        data["layers"]![0]!["properties"] = JsonNode.Parse("""
            [{"name":"layerRole","type":"string","value":"terrain"},
             {"name":"renderLayer","type":"string","value":"background"}]
            """);
        return data;
    }

    private static JsonNode AddDepthLayer(JsonObject data, string name = "GardenHedge",
        string renderLayer = "world", bool visible = true)
    {
        JsonNode layer = data["layers"]![0]!.DeepClone();
        layer["name"] = name;
        layer["visible"] = visible;
        layer["properties"] = JsonNode.Parse($$"""
            [{"name":"renderLayer","type":"string","value":"{{renderLayer}}"},
             {"name":"depthMode","type":"string","value":"feet"}]
            """);
        data["layers"]!.AsArray().Add(layer);
        return layer;
    }

    private static void SetCells(JsonNode layer, params (int Column, int Row)[] cells)
    {
        int width = layer["width"]!.GetValue<int>();
        JsonArray data = layer["data"]!.AsArray();
        foreach ((int column, int row) in cells)
            data[row * width + column] = 1;
    }
}
