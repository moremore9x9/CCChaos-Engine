using CCChaos.Engine.Collision;
using Microsoft.Xna.Framework;

namespace CCChaos.Engine.Navigation;

/// <summary>Status explícito de uma busca de caminho em grade.</summary>
public enum GridPathStatus
{
    /// <summary>Um caminho foi encontrado; <see cref="GridPathResult.Waypoints"/> contém os passos.</summary>
    Found,

    /// <summary>A origem e o destino são a mesma célula livre; não há passos.</summary>
    AlreadyAtDestination,

    /// <summary>O destino está livre, mas não existe rota a partir da origem.</summary>
    Unreachable,

    /// <summary>A origem está fora dos limites da grade ou é sólida.</summary>
    InvalidStart,

    /// <summary>O destino está fora dos limites da grade ou é sólido.</summary>
    InvalidDestination,
}

/// <summary>
/// Resultado de uma busca de caminho. <see cref="Waypoints"/> é sempre não nulo e fica vazio
/// quando <see cref="Status"/> não é <see cref="GridPathStatus.Found"/>; em
/// <see cref="GridPathStatus.Found"/>, começa no primeiro passo após a origem e termina no destino.
/// </summary>
public readonly record struct GridPathResult(GridPathStatus Status, Point[] Waypoints);

/// <summary>
/// Busca de caminho determinística em grade com quatro direções e sem diagonais.
/// Consulta <see cref="ICollisionSource"/> a cada busca, sem manter cache de traversabilidade.
/// Somente a pegada de 1×1 tile é suportada nesta etapa.
/// </summary>
public static class GridPathfinder
{
    private static readonly Point[] NoWaypoints = Array.Empty<Point>();
    private static readonly Point[] NeighborOffsets =
    {
        new Point(0, -1), // norte
        new Point(1, 0),  // leste
        new Point(0, 1),  // sul
        new Point(-1, 0), // oeste
    };

    /// <summary>Busca um caminho para uma pegada de 1×1 tile.</summary>
    public static GridPathResult FindPath(ICollisionSource collision, Point start, Point destination) =>
        FindPath(collision, start, destination, new Point(1, 1));

    /// <summary>
    /// Busca em largura com ordem fixa de vizinhos (norte, leste, sul, oeste).
    /// A expansão é limitada pelo número de células da grade e a rota encontrada é mínima em passos.
    /// Obstruções são consultadas na fonte no momento da busca; nenhum estado é alterado.
    /// </summary>
    /// <exception cref="NotSupportedException">A pegada não é 1×1 tile.</exception>
    public static GridPathResult FindPath(
        ICollisionSource collision,
        Point start,
        Point destination,
        Point footprintInTiles)
    {
        ArgumentNullException.ThrowIfNull(collision);
        ValidateSource(collision);
        ValidateFootprint(footprintInTiles);

        int width = collision.PixelSize.X / collision.TileSize.X;
        int height = collision.PixelSize.Y / collision.TileSize.Y;
        int cellCount = checked(width * height);

        if (!IsInside(start, width, height) || collision.IsSolid(start.X, start.Y))
            return new GridPathResult(GridPathStatus.InvalidStart, NoWaypoints);
        if (!IsInside(destination, width, height) || collision.IsSolid(destination.X, destination.Y))
            return new GridPathResult(GridPathStatus.InvalidDestination, NoWaypoints);
        if (start == destination)
            return new GridPathResult(GridPathStatus.AlreadyAtDestination, NoWaypoints);

        int startIndex = start.Y * width + start.X;
        int destinationIndex = destination.Y * width + destination.X;

        // Arrays transitórios limitados à grade; não há cache de traversabilidade entre buscas.
        var visited = new bool[cellCount];
        int[] parents = new int[cellCount];
        Array.Fill(parents, -1);
        // Cada célula é enfileirada no máximo uma vez; a fila tem capacidade para a grade inteira.
        int[] queue = new int[cellCount];

        int head = 0;
        int tail = 0;
        queue[tail++] = startIndex;
        visited[startIndex] = true;

        while (head < tail)
        {
            int current = queue[head++];
            int currentColumn = current % width;
            int currentRow = current / width;

            for (int i = 0; i < NeighborOffsets.Length; i++)
            {
                Point offset = NeighborOffsets[i];
                int column = currentColumn + offset.X;
                int row = currentRow + offset.Y;
                if (!IsInside(column, row, width, height))
                    continue;

                int index = row * width + column;
                if (visited[index] || collision.IsSolid(column, row))
                    continue;

                visited[index] = true;
                parents[index] = current;
                if (index == destinationIndex)
                    return CreateFoundResult(destinationIndex, startIndex, parents, width);

                queue[tail++] = index;
            }
        }

        return new GridPathResult(GridPathStatus.Unreachable, NoWaypoints);
    }

    private static GridPathResult CreateFoundResult(int destinationIndex, int startIndex, int[] parents, int width)
    {
        int stepCount = 0;
        for (int index = destinationIndex; index != startIndex; index = parents[index])
        {
            if (index < 0)
                throw new InvalidOperationException("A reconstrução do caminho encontrou um estado inconsistente.");
            stepCount++;
        }

        var waypoints = new Point[stepCount];
        int cursor = destinationIndex;
        for (int i = stepCount - 1; i >= 0; i--)
        {
            waypoints[i] = new Point(cursor % width, cursor / width);
            cursor = parents[cursor];
        }

        return new GridPathResult(GridPathStatus.Found, waypoints);
    }

    private static bool IsInside(Point point, int width, int height) =>
        (uint)point.X < (uint)width && (uint)point.Y < (uint)height;

    private static bool IsInside(int column, int row, int width, int height) =>
        (uint)column < (uint)width && (uint)row < (uint)height;

    private static void ValidateSource(ICollisionSource collision)
    {
        if (collision.TileSize.X <= 0 || collision.TileSize.Y <= 0)
            throw new ArgumentException("O tamanho do tile da fonte deve ser estritamente positivo.", nameof(collision));
        if (collision.PixelSize.X < collision.TileSize.X || collision.PixelSize.Y < collision.TileSize.Y)
            throw new ArgumentException("A fonte deve conter ao menos uma célula.", nameof(collision));
    }

    private static void ValidateFootprint(Point footprintInTiles)
    {
        if (footprintInTiles.X <= 0 || footprintInTiles.Y <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(footprintInTiles),
                "As dimensões da pegada devem ser estritamente positivas.");
        if (footprintInTiles != new Point(1, 1))
            throw new NotSupportedException("Somente a pegada de 1×1 tile é suportada pela navegação atual.");
    }
}
