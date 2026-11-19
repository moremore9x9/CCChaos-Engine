using System.Collections.ObjectModel;
using System.Text.Json;
using CCChaos.Engine.Rendering;
using Microsoft.Xna.Framework;

namespace CCChaos.Engine.Maps;

/// <summary>Lê o subset Tiled JSON documentado; recursos não implementados falham com contexto.</summary>
public static class TiledMapReader
{
    public static TileMap Load(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        try
        {
            using FileStream stream = File.OpenRead(path);
            return Read(stream, path);
        }
        catch (Exception exception) when ((exception is IOException && exception is not InvalidDataException)
            || exception is UnauthorizedAccessException)
        {
            throw new InvalidDataException($"Não foi possível ler o mapa '{path}': {exception.Message}", exception);
        }
    }

    /// <summary>Consome JSON sem fechar o stream do chamador; os dados retornados não dependem do documento.</summary>
    public static TileMap Read(Stream stream, string sourceName = "<stream>")
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceName);
        try
        {
            using JsonDocument document = JsonDocument.Parse(stream);
            JsonElement root = Object(document.RootElement, "map");
            Fields(root, "type", "version", "tiledversion", "orientation", "renderorder", "infinite", "width", "height",
                "tilewidth", "tileheight", "layers", "tilesets", "properties", "nextlayerid", "nextobjectid", "class",
                "compressionlevel", "editorsettings", "parallaxoriginx", "parallaxoriginy");
            Require(Text(root, "type") == "map", "map.type deve ser map.");
            Require(Text(root, "orientation") == "orthogonal", "Somente mapas orthogonal são suportados.");
            Require(Text(root, "renderorder", "right-down") == "right-down", "Somente renderorder right-down é suportado.");
            Require(!Boolean(root, "infinite", false), "Mapas infinitos não são suportados.");
            int width = Positive(root, "width");
            int height = Positive(root, "height");
            var tileSize = new Point(Positive(root, "tilewidth"), Positive(root, "tileheight"));
            int cellCount = checked(width * height);
            _ = checked(width * tileSize.X);
            _ = checked(height * tileSize.Y);
            TileSet[] sets = ReadTileSets(Array(root, "tilesets"), tileSize);
            var layers = new List<TileLayer>();
            var objects = new List<MapObject>();
            var objectIds = new HashSet<int>();
            int layerIndex = 0;
            foreach (JsonElement element in Array(root, "layers").EnumerateArray())
            {
                string context = $"layers[{layerIndex++}]";
                try
                {
                    JsonElement layer = Object(element, context);
                    Fields(layer, "id", "name", "type", "width", "height", "x", "y", "opacity", "visible", "properties",
                        "data", "objects", "draworder", "offsetx", "offsety", "parallaxx", "parallaxy", "mode", "class", "locked", "color");
                    Require(Integer(layer, "x", 0) == 0 && Integer(layer, "y", 0) == 0
                        && Number(layer, "offsetx", 0) == 0 && Number(layer, "offsety", 0) == 0,
                        "Offsets de camada não são suportados.");
                    Require(Number(layer, "parallaxx", 1) == 1 && Number(layer, "parallaxy", 1) == 1,
                        "Parallax não é suportado.");
                    Require(Text(layer, "mode", "normal") == "normal", "Blend mode não suportado.");
                    string name = Text(layer, "name");
                    bool visible = Boolean(layer, "visible", true);
                    float opacity = Number(layer, "opacity", 1);
                    Require(opacity is >= 0 and <= 1, "Opacity deve estar entre zero e um.");
                    string type = Text(layer, "type");
                    if (type == "tilelayer")
                    {
                        Reject(layer, "objects");
                        Require(Positive(layer, "width") == width && Positive(layer, "height") == height,
                            "A camada deve ter as dimensões do mapa finito.");
                        JsonElement data = Array(layer, "data");
                        Require(data.GetArrayLength() == cellCount, "Quantidade de GIDs diferente das dimensões da camada.");
                        var tiles = new uint[cellCount];
                        int index = 0;
                        foreach (JsonElement value in data.EnumerateArray())
                        {
                            if (value.ValueKind != JsonValueKind.Number || !value.TryGetUInt32(out _))
                                throw new InvalidDataException($"data[{index}] não é um GID uint.");
                            uint gid = value.GetUInt32();
                            if ((gid & 0xF0000000) != 0) throw new InvalidDataException($"data[{index}] usa transformação de GID não suportada.");
                            if (!IsDefined(sets, gid)) throw new InvalidDataException($"data[{index}] contém GID {gid} não definido.");
                            tiles[index++] = gid;
                        }
                        var properties = Properties(layer);
                        RenderLayer renderLayer = RenderLayer.Background;
                        if (properties.TryGetValue("renderLayer", out JsonElement renderValue))
                        {
                            Require(renderValue.ValueKind == JsonValueKind.String, "renderLayer deve ser string.");
                            renderLayer = renderValue.GetString() switch
                            {
                                "background" => RenderLayer.Background,
                                "world" => RenderLayer.World,
                                "foreground" => RenderLayer.Foreground,
                                _ => throw new InvalidDataException("renderLayer deve ser background, world ou foreground."),
                            };
                        }
                        bool isDepthSorted = false;
                        if (properties.TryGetValue("depthMode", out JsonElement depthValue))
                        {
                            Require(depthValue.ValueKind == JsonValueKind.String, "depthMode deve ser string.");
                            isDepthSorted = depthValue.GetString() switch
                            {
                                "flat" => false,
                                "feet" => true,
                                _ => throw new InvalidDataException("depthMode deve ser flat ou feet."),
                            };
                        }
                        layers.Add(new TileLayer(name, width, height, renderLayer, visible, opacity, isDepthSorted,
                            tiles, properties));
                    }
                    else if (type == "objectgroup")
                    {
                        Reject(layer, "data");
                        foreach (JsonElement value in Array(layer, "objects").EnumerateArray())
                        {
                            MapObject item = ReadObject(value, visible);
                            Require(objectIds.Add(item.Id), $"ID de objeto repetido: {item.Id}.");
                            objects.Add(item);
                        }
                    }
                    else throw new InvalidDataException($"Tipo de camada não suportado: '{type}'.");
                }
                catch (InvalidDataException exception)
                {
                    throw new InvalidDataException($"{context}: {exception.Message}", exception);
                }
            }
            return new TileMap(width, height, tileSize, sets, layers.ToArray(), objects.ToArray(), Properties(root));
        }
        catch (Exception exception) when (exception is JsonException or InvalidDataException or ArgumentException or OverflowException)
        {
            throw new InvalidDataException($"Mapa inválido '{sourceName}': {exception.Message}", exception);
        }
    }

    private static TileSet[] ReadTileSets(JsonElement array, Point tileSize)
    {
        var sets = new List<TileSet>();
        foreach (JsonElement element in array.EnumerateArray())
        {
            JsonElement set = Object(element, "tileset");
            Fields(set, "firstgid", "name", "image", "imagewidth", "imageheight", "tilewidth", "tileheight", "columns",
                "tilecount", "margin", "spacing", "properties", "tiles", "tileoffset", "type", "version", "tiledversion",
                "class", "objectalignment", "tilerendersize", "fillmode", "grid", "terrains", "wangsets", "transformations");
            Require(Integer(set, "tilewidth") == tileSize.X && Integer(set, "tileheight") == tileSize.Y,
                "Tileset deve usar o mesmo tamanho de tile do mapa.");
            if (set.TryGetProperty("tileoffset", out JsonElement offset))
                Require(Number(Object(offset, "tileoffset"), "x", 0) == 0 && Number(offset, "y", 0) == 0,
                    "Tileoffset não é suportado.");
            var sheet = new SpriteSheet(new Point(Positive(set, "imagewidth"), Positive(set, "imageheight")),
                tileSize, Integer(set, "margin", 0), Integer(set, "spacing", 0));
            Require(Integer(set, "columns") == sheet.Columns, "Columns não corresponde à geometria do atlas.");
            int tileCount = Positive(set, "tilecount");
            Require(tileCount <= sheet.FrameCount, "Tilecount excede a capacidade do atlas.");
            int firstId = Positive(set, "firstgid");
            Require((long)firstId + tileCount <= 0x10000000, "Faixa de GIDs invade os bits de transformação.");
            var tiles = new Dictionary<int, IReadOnlyDictionary<string, JsonElement>>();
            if (set.TryGetProperty("tiles", out _))
                foreach (JsonElement value in Array(set, "tiles").EnumerateArray())
                {
                    JsonElement tile = Object(value, "tile");
                    Fields(tile, "id", "properties", "type", "class", "probability", "terrain");
                    int id = Integer(tile, "id");
                    Require(id >= 0 && id < tileCount, "ID local de tile fora do tileset.");
                    var properties = Properties(tile);
                    if (properties.TryGetValue("solid", out JsonElement solid))
                        Require(solid.ValueKind is JsonValueKind.True or JsonValueKind.False, "solid deve ser bool.");
                    Require(tiles.TryAdd(id, properties), $"ID local de tile repetido: {id}.");
                }
            sets.Add(new TileSet(Text(set, "name"), Text(set, "image"), (uint)firstId, tileCount, sheet,
                Properties(set), new ReadOnlyDictionary<int, IReadOnlyDictionary<string, JsonElement>>(tiles)));
        }
        TileSet[] result = sets.OrderBy(set => set.FirstGlobalId).ToArray();
        if (result.Length > 0) Require(result[0].FirstGlobalId == 1, "O primeiro tileset deve começar no GID 1.");
        for (int i = 1; i < result.Length; i++)
            Require(result[i].FirstGlobalId >= result[i - 1].FirstGlobalId + result[i - 1].TileCount,
                "Faixas de GIDs de tilesets sobrepostas.");
        return result;
    }

    private static MapObject ReadObject(JsonElement value, bool layerVisible)
    {
        JsonElement item = Object(value, "object");
        Fields(item, "id", "name", "type", "class", "point", "width", "height", "x", "y", "rotation", "visible", "opacity", "properties");
        Require(Number(item, "rotation", 0) == 0 && Number(item, "opacity", 1) == 1,
            "Rotação/opacity de objeto não suportada.");
        bool point = Boolean(item, "point", false);
        var size = new Vector2(Number(item, "width", 0), Number(item, "height", 0));
        Require(point ? size == Vector2.Zero : size.X > 0 && size.Y > 0, "Objeto deve ser ponto ou retângulo de área positiva.");
        return new MapObject(Positive(item, "id"), Text(item, "name", ""), Text(item, "type", Text(item, "class", "")),
            new Vector2(Number(item, "x"), Number(item, "y")), size, point,
            layerVisible && Boolean(item, "visible", true), Properties(item));
    }

    private static IReadOnlyDictionary<string, JsonElement> Properties(JsonElement owner)
    {
        var result = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        if (owner.TryGetProperty("properties", out _))
            foreach (JsonElement value in Array(owner, "properties").EnumerateArray())
            {
                JsonElement property = Object(value, "property");
                Fields(property, "name", "type", "propertytype", "value");
                string name = Text(property, "name");
                string type = Text(property, "type", "string");
                Require(Text(property, "propertytype", "") == "", "Custom property types não são suportados.");
                Require(property.TryGetProperty("value", out JsonElement data), $"Propriedade '{name}' sem value.");
                bool valid = type switch
                {
                    "string" => data.ValueKind == JsonValueKind.String,
                    "bool" => data.ValueKind is JsonValueKind.True or JsonValueKind.False,
                    "int" => data.ValueKind == JsonValueKind.Number && data.TryGetInt64(out _),
                    "float" => data.ValueKind == JsonValueKind.Number && data.TryGetDouble(out double number) && double.IsFinite(number),
                    _ => false,
                };
                Require(valid, $"Tipo/valor não suportado na propriedade '{name}' ({type}).");
                Require(result.TryAdd(name, data.Clone()), $"Propriedade repetida: '{name}'.");
            }
        return new ReadOnlyDictionary<string, JsonElement>(result);
    }

    private static bool IsDefined(TileSet[] sets, uint gid)
    {
        if (gid == 0) return true;
        foreach (TileSet set in sets)
            if (gid >= set.FirstGlobalId && gid - set.FirstGlobalId < set.TileCount) return true;
        return false;
    }

    private static JsonElement Object(JsonElement value, string name)
    {
        Require(value.ValueKind == JsonValueKind.Object, $"{name} deve ser objeto JSON.");
        return value;
    }

    private static JsonElement Array(JsonElement owner, string name)
    {
        Require(owner.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.Array,
            $"{name} deve ser array JSON.");
        return value;
    }

    private static string Text(JsonElement owner, string name, string? fallback = null)
    {
        if (!owner.TryGetProperty(name, out JsonElement value) && fallback is not null) return fallback;
        Require(value.ValueKind == JsonValueKind.String, $"{name} deve ser string.");
        string text = value.GetString()!;
        Require(fallback is not null || !string.IsNullOrWhiteSpace(text), $"{name} não pode ser vazio.");
        return text;
    }

    private static int Integer(JsonElement owner, string name, int? fallback = null)
    {
        if (!owner.TryGetProperty(name, out JsonElement value) && fallback.HasValue) return fallback.Value;
        Require(value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out _), $"{name} deve ser int32.");
        return value.GetInt32();
    }

    private static int Positive(JsonElement owner, string name)
    {
        int value = Integer(owner, name);
        Require(value > 0, $"{name} deve ser positivo.");
        return value;
    }

    private static float Number(JsonElement owner, string name, float? fallback = null)
    {
        if (!owner.TryGetProperty(name, out JsonElement value) && fallback.HasValue) return fallback.Value;
        Require(value.ValueKind == JsonValueKind.Number && value.TryGetSingle(out float number) && float.IsFinite(number),
            $"{name} deve ser número finito representável em float.");
        return value.GetSingle();
    }

    private static bool Boolean(JsonElement owner, string name, bool fallback)
    {
        if (!owner.TryGetProperty(name, out JsonElement value)) return fallback;
        Require(value.ValueKind is JsonValueKind.True or JsonValueKind.False, $"{name} deve ser bool.");
        return value.GetBoolean();
    }

    private static void Reject(JsonElement owner, params string[] names)
    {
        foreach (string name in names)
            Require(!owner.TryGetProperty(name, out _), $"Recurso não suportado: {name}.");
    }

    private static void Fields(JsonElement owner, params string[] allowed)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (JsonProperty property in owner.EnumerateObject())
        {
            Require(seen.Add(property.Name), $"Campo JSON repetido: '{property.Name}'.");
            Require(System.Array.IndexOf(allowed, property.Name) >= 0, $"Campo/recurso não suportado: '{property.Name}'.");
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}
