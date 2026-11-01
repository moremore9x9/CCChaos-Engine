using System.Collections.ObjectModel;
using System.Text.Json;
using CCChaos.Engine.Rendering;

namespace CCChaos.Engine.Maps;

/// <summary>Definição de um atlas embutido no mapa; não carrega nem possui a imagem.</summary>
public sealed class TileSet
{
    private readonly IReadOnlyDictionary<int, IReadOnlyDictionary<string, JsonElement>> _tileProperties;
    private readonly IReadOnlyDictionary<string, JsonElement> _empty = new ReadOnlyDictionary<string, JsonElement>(new Dictionary<string, JsonElement>());

    public string Name { get; }
    public string Image { get; }
    public uint FirstGlobalId { get; }
    public int TileCount { get; }
    public SpriteSheet Sheet { get; }
    public IReadOnlyDictionary<string, JsonElement> Properties { get; }

    internal TileSet(string name, string image, uint firstGlobalId, int tileCount, SpriteSheet sheet,
        IReadOnlyDictionary<string, JsonElement> properties,
        IReadOnlyDictionary<int, IReadOnlyDictionary<string, JsonElement>> tileProperties)
    {
        Name = name;
        Image = image;
        FirstGlobalId = firstGlobalId;
        TileCount = tileCount;
        Sheet = sheet;
        Properties = properties;
        _tileProperties = tileProperties;
    }

    /// <summary>Propriedades tipadas do tile local; a coleção vazia indica ausência de propriedades.</summary>
    public IReadOnlyDictionary<string, JsonElement> GetTileProperties(int localId)
    {
        if ((uint)localId >= (uint)TileCount) throw new ArgumentOutOfRangeException(nameof(localId));
        return _tileProperties.TryGetValue(localId, out var properties) ? properties : _empty;
    }

    public bool IsSolid(int localId) => GetTileProperties(localId).TryGetValue("solid", out JsonElement value) && value.GetBoolean();
}
