using Microsoft.Xna.Framework;

namespace CCChaos.Engine.UI;

/// <summary>
/// Geometria pura de uma grade de slots. Não possui conteúdo, input ou recursos gráficos.
/// As bordas esquerda/topo são inclusivas; direita/baixo são exclusivas.
/// </summary>
public sealed class SlotGridLayout
{
    public Point Origin { get; }

    public Point SlotSize { get; }

    public int Gap { get; }

    public int Columns { get; }

    public int Count { get; }

    public int Rows => Count == 0 ? 0 : ((Count - 1) / Columns) + 1;

    public bool IsEmpty => Count == 0;

    /// <summary>
    /// Retângulo que cobre todos os slots e os gaps entre eles. Uma grade vazia retorna Rectangle.Empty.
    /// O padding externo, quando existir, pertence ao consumidor e não a esta geometria.
    /// </summary>
    public Rectangle Bounds
    {
        get
        {
            if (Count == 0)
            {
                return Rectangle.Empty;
            }

            int width = (Columns - 1) * (SlotSize.X + Gap) + SlotSize.X;
            int height = (Rows - 1) * (SlotSize.Y + Gap) + SlotSize.Y;
            return new Rectangle(Origin.X, Origin.Y, width, height);
        }
    }

    /// <summary>
    /// Cria uma grade com slots quadrados ou retangulares. O gap é aplicado entre colunas e entre linhas.
    /// A contagem zero é permitida; dimensões, colunas, gap e contagem inválidos falham imediatamente.
    /// </summary>
    public SlotGridLayout(Point origin, Point slotSize, int gap, int columns, int count)
    {
        if (slotSize.X <= 0 || slotSize.Y <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(slotSize), "O tamanho do slot deve ser positivo.");
        }

        if (gap < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(gap), "O gap não pode ser negativo.");
        }

        if (columns <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(columns), "A grade precisa de ao menos uma coluna.");
        }

        if (count < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(count), "A contagem de slots não pode ser negativa.");
        }

        long cellWidth = (long)slotSize.X + gap;
        long cellHeight = (long)slotSize.Y + gap;
        if (cellWidth > int.MaxValue || cellHeight > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(gap), "O gap torna a célula maior que o intervalo de int.");
        }

        long rows = count == 0 ? 0 : ((long)count - 1) / columns + 1;
        long width = (long)(columns - 1) * cellWidth + slotSize.X;
        long height = rows == 0 ? 0 : (rows - 1) * cellHeight + slotSize.Y;
        if (width > int.MaxValue || height > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(count), "A grade excede o intervalo de coordenadas de int.");
        }

        long right = (long)origin.X + width;
        long bottom = (long)origin.Y + height;
        if (right > int.MaxValue || right < int.MinValue || bottom > int.MaxValue || bottom < int.MinValue)
        {
            throw new ArgumentOutOfRangeException(nameof(origin), "A origem desloca a grade para fora do intervalo de int.");
        }

        Origin = origin;
        SlotSize = slotSize;
        Gap = gap;
        Columns = columns;
        Count = count;
    }

    /// <summary>Retorna os limites do slot ou lança para um índice fora de [0, Count).</summary>
    public Rectangle GetBounds(int index)
    {
        if (TryGetBounds(index, out Rectangle bounds))
        {
            return bounds;
        }

        throw new ArgumentOutOfRangeException(nameof(index), index, "O índice do slot deve estar entre 0 e Count - 1.");
    }

    /// <summary>Retorna false para índices negativos, iguais ou maiores que Count.</summary>
    public bool TryGetBounds(int index, out Rectangle bounds)
    {
        bounds = default;
        if ((uint)index >= (uint)Count)
        {
            return false;
        }

        int column = index % Columns;
        int row = index / Columns;
        int cellWidth = SlotSize.X + Gap;
        int cellHeight = SlotSize.Y + Gap;
        bounds = new Rectangle(
            Origin.X + column * cellWidth,
            Origin.Y + row * cellHeight,
            SlotSize.X,
            SlotSize.Y);
        return true;
    }

    /// <summary>Retorna o índice do slot ou -1 quando o ponto não atinge nenhum slot.</summary>
    public int HitTest(Point point) => TryHitTest(point, out int index) ? index : -1;

    /// <summary>
    /// Retorna false fora da grade, nos gaps e nas células vazias da última linha.
    /// Nenhum acesso é feito fora dos limites da contagem.
    /// </summary>
    public bool TryHitTest(Point point, out int index)
    {
        index = -1;
        if (Count == 0)
        {
            return false;
        }

        long localX = (long)point.X - Origin.X;
        long localY = (long)point.Y - Origin.Y;
        if (localX < 0 || localY < 0)
        {
            return false;
        }

        long cellWidth = (long)SlotSize.X + Gap;
        long cellHeight = (long)SlotSize.Y + Gap;
        long column = localX / cellWidth;
        long row = localY / cellHeight;
        if (column >= Columns || row >= Rows)
        {
            return false;
        }

        if (localX % cellWidth >= SlotSize.X || localY % cellHeight >= SlotSize.Y)
        {
            return false;
        }

        long candidate = row * Columns + column;
        if (candidate >= Count)
        {
            return false;
        }

        index = (int)candidate;
        return true;
    }
}
