using System.Text.Json;
using CCChaos.Engine.Rendering;

namespace CCChaos.Engine.Maps;

/// <summary>Camada imutável de GIDs em ordem de linhas; zero representa célula vazia.</summary>
public sealed class TileLayer
{
    private readonly uint[] _tiles;
    public string Name { get; }
    public int Width { get; }
    public int Height { get; }
    public RenderLayer RenderLayer { get; }
    public bool Visible { get; }
    public float Opacity { get; }

    /// <summary>Propriedades autoradas da camada, sem interpretação de gameplay.</summary>
    public IReadOnlyDictionary<string, JsonElement> Properties { get; }

    internal TileLayer(string name, int width, int height, RenderLayer renderLayer, bool visible, float opacity,
        uint[] tiles, IReadOnlyDictionary<string, JsonElement> properties)
    {
        Name = name;
        Width = width;
        Height = height;
        RenderLayer = renderLayer;
        Visible = visible;
        Opacity = opacity;
        _tiles = tiles;
        Properties = properties;
    }

    public uint GetTile(int column, int row)
    {
        if ((uint)column >= (uint)Width) throw new ArgumentOutOfRangeException(nameof(column));
        if ((uint)row >= (uint)Height) throw new ArgumentOutOfRangeException(nameof(row));
        return _tiles[row * Width + column];
    }
}
