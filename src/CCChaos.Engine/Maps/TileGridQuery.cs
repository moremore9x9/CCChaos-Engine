using Microsoft.Xna.Framework;

namespace CCChaos.Engine.Maps;

/// <summary>Componente conexo (4 vizinhanças) encontrado por uma consulta de grade.</summary>
public sealed record GridRegion(int Id, Rectangle Bounds, int CellCount);

/// <summary>
/// Consultas genéricas sobre uma grade de células. Não conhece água, farming ou tiles do jogo:
/// recebe um predicado e devolve componentes, distância até a borda e validação de retângulos.
/// </summary>
public sealed class TileGridAnalysis
{
    private readonly int _width;
    private readonly int _height;
    private readonly int[] _region;
    private readonly int[] _depth;
    private readonly GridRegion[] _regions;

    internal TileGridAnalysis(int width, int height, int[] region, int[] depth, GridRegion[] regions)
    {
        _width = width;
        _height = height;
        _region = region;
        _depth = depth;
        _regions = regions;
    }

    public int Width => _width;
    public int Height => _height;
    public IReadOnlyList<GridRegion> Regions => _regions;

    public int RegionId(int column, int row) => InBounds(column, row) ? _region[row * _width + column] : 0;

    /// <summary>Distância de uma célula até a primeira não-célula do componente (borda = 1).</summary>
    public int Depth(int column, int row) => InBounds(column, row) ? _depth[row * _width + column] : 0;

    public bool TryGetRegion(int id, out GridRegion? region)
    {
        if (id >= 1 && id <= _regions.Length)
        {
            region = _regions[id - 1];
            return true;
        }
        region = null;
        return false;
    }

    private bool InBounds(int column, int row) =>
        (uint)column < (uint)_width && (uint)row < (uint)_height;
}

public static class TileGridQuery
{
    /// <summary>
    /// Encontra componentes conexos por 4 vizinhanças. A varredura é determinística (linha a
    /// linha, esquerda para direita) e o ID 0 é reservado para células fora do predicado.
    /// </summary>
    public static TileGridAnalysis Analyze(int width, int height, Func<int, int, bool> qualifies)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentNullException.ThrowIfNull(qualifies);
        var region = new int[width * height];
        var depth = new int[width * height];
        var regions = new List<GridRegion>();
        var stack = new Stack<(int X, int Y)>();
        var cells = new List<(int X, int Y)>();
        int nextId = 0;
        for (int row = 0; row < height; row++)
        {
            for (int column = 0; column < width; column++)
            {
                int index = row * width + column;
                if (region[index] != 0 || !qualifies(column, row)) continue;
                nextId++;
                int left = column, top = row, right = column, bottom = row;
                cells.Clear();
                region[index] = nextId;
                stack.Push((column, row));
                while (stack.Count > 0)
                {
                    var (x, y) = stack.Pop();
                    cells.Add((x, y));
                    if (x < left) left = x;
                    if (x > right) right = x;
                    if (y < top) top = y;
                    if (y > bottom) bottom = y;
                    if (x > 0 && region[y * width + x - 1] == 0 && qualifies(x - 1, y))
                    {
                        region[y * width + x - 1] = nextId;
                        stack.Push((x - 1, y));
                    }
                    if (x + 1 < width && region[y * width + x + 1] == 0 && qualifies(x + 1, y))
                    {
                        region[y * width + x + 1] = nextId;
                        stack.Push((x + 1, y));
                    }
                    if (y > 0 && region[(y - 1) * width + x] == 0 && qualifies(x, y - 1))
                    {
                        region[(y - 1) * width + x] = nextId;
                        stack.Push((x, y - 1));
                    }
                    if (y + 1 < height && region[(y + 1) * width + x] == 0 && qualifies(x, y + 1))
                    {
                        region[(y + 1) * width + x] = nextId;
                        stack.Push((x, y + 1));
                    }
                }
                regions.Add(new GridRegion(nextId, new Rectangle(left, top, right - left + 1, bottom - top + 1),
                    cells.Count));
            }
        }

        // BFS multi-fonte a partir das células de borda (vizinhança de 4) para profundidade.
        var queue = new Queue<(int X, int Y)>();
        for (int row = 0; row < height; row++)
        {
            for (int column = 0; column < width; column++)
            {
                int index = row * width + column;
                if (region[index] == 0) continue;
                bool edge = column == 0 || row == 0 || column == width - 1 || row == height - 1
                    || region[index - 1] != region[index] || region[index + 1] != region[index]
                    || region[index - width] != region[index] || region[index + width] != region[index];
                if (!edge) continue;
                depth[index] = 1;
                queue.Enqueue((column, row));
            }
        }
        while (queue.Count > 0)
        {
            var (x, y) = queue.Dequeue();
            int currentDepth = depth[y * width + x];
            Visit(x - 1, y);
            Visit(x + 1, y);
            Visit(x, y - 1);
            Visit(x, y + 1);

            void Visit(int nx, int ny)
            {
                if ((uint)nx >= (uint)width || (uint)ny >= (uint)height) return;
                int index = ny * width + nx;
                if (region[index] == 0 || depth[index] != 0) return;
                depth[index] = currentDepth + 1;
                queue.Enqueue((nx, ny));
            }
        }

        return new TileGridAnalysis(width, height, region, depth, regions.ToArray());
    }

    /// <summary>Valida um retângulo de células dentro dos limites, permitido e livre.</summary>
    public static bool CanPlace(int width, int height, Point origin, Point size,
        Func<int, int, bool>? allowed = null, Func<int, int, bool>? blocked = null)
    {
        if (size.X <= 0 || size.Y <= 0 || origin.X < 0 || origin.Y < 0
            || origin.X + size.X > width || origin.Y + size.Y > height) return false;
        for (int y = origin.Y; y < origin.Y + size.Y; y++)
        {
            for (int x = origin.X; x < origin.X + size.X; x++)
            {
                if (allowed is not null && !allowed(x, y)) return false;
                if (blocked is not null && blocked(x, y)) return false;
            }
        }
        return true;
    }
}
