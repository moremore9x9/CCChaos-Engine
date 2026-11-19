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

    /// <summary>
    /// Camada condicional: o Game a desenha na lista ordenada por pés em vez do passe fixo.
    /// A Engine não interpreta a âncora; apenas impede a duplicação no desenho plano.
    /// </summary>
    public bool IsDepthSorted { get; }

    /// <summary>Propriedades autoradas da camada, sem interpretação de gameplay.</summary>
    public IReadOnlyDictionary<string, JsonElement> Properties { get; }

    internal TileLayer(string name, int width, int height, RenderLayer renderLayer, bool visible, float opacity,
        bool isDepthSorted, uint[] tiles, IReadOnlyDictionary<string, JsonElement> properties)
    {
        Name = name;
        Width = width;
        Height = height;
        RenderLayer = renderLayer;
        Visible = visible;
        Opacity = opacity;
        IsDepthSorted = isDepthSorted;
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
