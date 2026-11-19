using System.Collections.ObjectModel;
using System.Text.Json;
using CCChaos.Engine.Collision;
using Microsoft.Xna.Framework;

namespace CCChaos.Engine.Maps;

/// <summary>Mapa finito imutável em pixels, sem recursos gráficos ou comportamento de jogo.</summary>
public sealed class TileMap : ICollisionSource
{
    private static readonly IReadOnlyDictionary<string, JsonElement> EmptyTileProperties =
        new ReadOnlyDictionary<string, JsonElement>(new Dictionary<string, JsonElement>());

    private readonly bool[] _solid;
    public int Width { get; }
    public int Height { get; }
    public Point TileSize { get; }
    public Point PixelSize { get; }
    public IReadOnlyList<TileSet> TileSets { get; }
    public IReadOnlyList<TileLayer> Layers { get; }
    public IReadOnlyList<MapObject> Objects { get; }
    public IReadOnlyDictionary<string, JsonElement> Properties { get; }

    internal TileMap(int width, int height, Point tileSize, TileSet[] tileSets, TileLayer[] layers,
        MapObject[] objects, IReadOnlyDictionary<string, JsonElement> properties)
    {
        Width = width;
        Height = height;
        TileSize = tileSize;
        PixelSize = new Point(checked(width * tileSize.X), checked(height * tileSize.Y));
        TileSets = Array.AsReadOnly(tileSets);
        Layers = Array.AsReadOnly(layers);
        Objects = Array.AsReadOnly(objects);
        Properties = properties;
        _solid = new bool[checked(width * height)];
        // Visibilidade afeta somente o desenho; uma camada oculta ainda pode definir obstáculos.
        foreach (TileLayer layer in layers)
            for (int row = 0; row < height; row++)
                for (int column = 0; column < width; column++)
                {
                    uint gid = layer.GetTile(column, row);
                    int setIndex = GetTileSetIndex(gid);
                    if (setIndex >= 0)
                    {
                        TileSet set = tileSets[setIndex];
                        _solid[row * width + column] |= set.IsSolid((int)(gid - set.FirstGlobalId));
                    }
                }
    }

    /// <summary>O exterior do mapa é sólido, impedindo sair do mundo por uma consulta à grade.</summary>
    public bool IsSolid(int column, int row) => (uint)column >= (uint)Width || (uint)row >= (uint)Height
        || _solid[row * Width + column];

    /// <summary>
    /// Propriedades do tile na camada indicada. Uma célula vazia retorna a coleção vazia;
    /// a camada deve pertencer a este mapa. A interpretação das propriedades pertence ao jogo.
    /// </summary>
    public IReadOnlyDictionary<string, JsonElement> GetTileProperties(TileLayer layer, int column, int row)
    {
        ArgumentNullException.ThrowIfNull(layer);
        bool belongs = false;
        for (int i = 0; i < Layers.Count; i++)
        {
            if (!ReferenceEquals(Layers[i], layer)) continue;
            belongs = true;
            break;
        }
        if (!belongs) throw new ArgumentException("A camada não pertence a este mapa.", nameof(layer));
        uint globalId = layer.GetTile(column, row);
        if (globalId == 0) return EmptyTileProperties;
        int setIndex = GetTileSetIndex(globalId);
        TileSet set = TileSets[setIndex];
        return set.GetTileProperties((int)(globalId - set.FirstGlobalId));
    }

    /// <summary>Retorna -1 para GID zero; rejeita IDs não definidos, incluindo flags de transformação.</summary>
    public int GetTileSetIndex(uint globalId)
    {
        if (globalId == 0) return -1;
        for (int i = TileSets.Count - 1; i >= 0; i--)
        {
            TileSet set = TileSets[i];
            if (globalId >= set.FirstGlobalId && globalId - set.FirstGlobalId < set.TileCount) return i;
        }
        throw new ArgumentOutOfRangeException(nameof(globalId), "GID não definido pelos tilesets do mapa.");
    }

    /// <summary>Faixa de células visíveis, incluindo tiles parciais, sem criar coleções temporárias.</summary>
    public Rectangle GetVisibleTileBounds(Vector2 cameraDrawPosition, Point viewportSize) =>
        GetVisibleTileBounds(cameraDrawPosition, viewportSize.ToVector2());

    /// <summary>Faixa de células visíveis para uma viewport em pixels do mundo, como após zoom da câmera.</summary>
    public Rectangle GetVisibleTileBounds(Vector2 cameraDrawPosition, Vector2 viewportSize)
    {
        if (!float.IsFinite(cameraDrawPosition.X) || !float.IsFinite(cameraDrawPosition.Y))
            throw new ArgumentOutOfRangeException(nameof(cameraDrawPosition));
        if (!float.IsFinite(viewportSize.X) || !float.IsFinite(viewportSize.Y)
            || viewportSize.X <= 0 || viewportSize.Y <= 0)
            throw new ArgumentOutOfRangeException(nameof(viewportSize));
        int left = (int)Math.Clamp(Math.Floor((double)cameraDrawPosition.X / TileSize.X), 0, Width);
        int top = (int)Math.Clamp(Math.Floor((double)cameraDrawPosition.Y / TileSize.Y), 0, Height);
        int right = (int)Math.Clamp(Math.Ceiling(((double)cameraDrawPosition.X + viewportSize.X) / TileSize.X), 0, Width);
        int bottom = (int)Math.Clamp(Math.Ceiling(((double)cameraDrawPosition.Y + viewportSize.Y) / TileSize.Y), 0, Height);
        return new Rectangle(left, top, right - left, bottom - top);
    }
}
