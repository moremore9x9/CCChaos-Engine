using Microsoft.Xna.Framework;

namespace CCChaos.Game.Resources;

/// <summary>
/// Política de apresentação dos recursos. Pedras comuns usam a composição 2x2 existente em escala
/// inteira menor, apoiada sobre a única célula de colisão; árvores e demais recursos permanecem
/// nativos. Nenhum pixel do atlas é alterado.
/// </summary>
internal static class ResourcePresentation
{
    public const int CompactDivisor = 2;

    /// <summary>Divisor inteiro de desenho; pedras comuns 2x2 usam 2, o restante usa 1.</summary>
    public static int Divisor(ResourceState resource)
    {
        ArgumentNullException.ThrowIfNull(resource);
        ResourceVisual visual = resource.Instance.Visual;
        return string.Equals(resource.Type.Id, "rock", StringComparison.Ordinal)
            && visual.Width == 2 && visual.Height == 2
            ? CompactDivisor
            : 1;
    }

    /// <summary>Converte a linha mínima local (toco) para a linha absoluta da camada Tiled.</summary>
    public static int AbsoluteMinimumRow(ResourceVisual visual, int visibleMinimumRow)
    {
        ArgumentNullException.ThrowIfNull(visual);
        if (visibleMinimumRow < 0 || visibleMinimumRow > visual.Height)
            throw new ArgumentOutOfRangeException(nameof(visibleMinimumRow));
        return visual.TileY + visibleMinimumRow;
    }

    /// <summary>Área visual compacta apoiada na linha inferior da composição e na célula de colisão.</summary>
    public static Rectangle CompactBounds(ResourceVisual visual, int tileSize)
    {
        ArgumentNullException.ThrowIfNull(visual);
        if (tileSize <= 0) throw new ArgumentOutOfRangeException(nameof(tileSize));
        return new Rectangle(visual.TileX * tileSize, (visual.TileY + visual.Height - 1) * tileSize,
            tileSize, tileSize);
    }

    /// <summary>
    /// Destino de uma célula da composição compacta. A imagem inteira ocupa um tile apoiado no
    /// rodapé da composição original; cada célula nativa é reduzida por um divisor inteiro.
    /// </summary>
    public static Rectangle CellDestination(ResourceVisual visual, int column, int row, int tileSize, int divisor)
    {
        ArgumentNullException.ThrowIfNull(visual);
        if (tileSize <= 0) throw new ArgumentOutOfRangeException(nameof(tileSize));
        if (divisor <= 1 || tileSize % divisor != 0)
            throw new ArgumentOutOfRangeException(nameof(divisor));
        if (!visual.Contains(column, row)) throw new ArgumentOutOfRangeException(nameof(column));

        int cellSize = tileSize / divisor;
        int bottom = (visual.TileY + visual.Height) * tileSize;
        return new Rectangle(
            visual.TileX * tileSize + (column - visual.TileX) * cellSize,
            bottom - tileSize + (row - visual.TileY) * cellSize,
            cellSize,
            cellSize);
    }
}
