using CCChaos.Engine.Maps;
using Microsoft.Xna.Framework;

namespace CCChaos.Engine.Collision;

/// <summary>Consultas AABB e movimento contra a grade sólida, com contato de bordas permitido.</summary>
public static class TileCollision
{
    public static bool IsBlocked(TileMap map, Vector2 position, Vector2 size)
    {
        ArgumentNullException.ThrowIfNull(map);
        ValidateArea(position, size);
        double right = (double)position.X + size.X;
        double bottom = (double)position.Y + size.Y;
        if (position.X < 0 || position.Y < 0 || right > map.PixelSize.X || bottom > map.PixelSize.Y) return true;
        int leftColumn = (int)Math.Floor((double)position.X / map.TileSize.X);
        int rightColumn = (int)Math.Ceiling(right / map.TileSize.X) - 1;
        int topRow = (int)Math.Floor((double)position.Y / map.TileSize.Y);
        int bottomRow = (int)Math.Ceiling(bottom / map.TileSize.Y) - 1;
        for (int row = topRow; row <= bottomRow; row++)
            for (int column = leftColumn; column <= rightColumn; column++)
                if (map.IsSolid(column, row)) return true;
        return false;
    }

    /// <summary>
    /// Retorna a nova posição; resolve X antes de Y e desliza pelo eixo livre.
    /// A posição inicial deve estar desobstruída. Varre as células atravessadas para impedir tunneling.
    /// </summary>
    public static Vector2 Move(TileMap map, Vector2 position, Vector2 size, Vector2 displacement)
    {
        if (IsBlocked(map, position, size)) throw new ArgumentException("A área inicial está obstruída ou fora do mapa.", nameof(position));
        if (!float.IsFinite(displacement.X) || !float.IsFinite(displacement.Y))
            throw new ArgumentOutOfRangeException(nameof(displacement));
        float x = Sweep(map, position.X, position.Y, size.X, size.Y, displacement.X, horizontal: true);
        float y = Sweep(map, position.Y, x, size.Y, size.X, displacement.Y, horizontal: false);
        return new Vector2(x, y);
    }

    private static float Sweep(TileMap map, float start, float crossStart, float length, float crossLength, float distance, bool horizontal)
    {
        if (distance == 0) return start;
        int cellSize = horizontal ? map.TileSize.X : map.TileSize.Y;
        int crossCellSize = horizontal ? map.TileSize.Y : map.TileSize.X;
        int worldLength = horizontal ? map.PixelSize.X : map.PixelSize.Y;
        double target = Math.Clamp((double)start + distance, 0, worldLength - (double)length);
        int crossFirst = (int)Math.Floor((double)crossStart / crossCellSize);
        int crossLast = (int)Math.Ceiling(((double)crossStart + crossLength) / crossCellSize) - 1;
        int step = distance > 0 ? 1 : -1;
        int first = distance > 0 ? (int)Math.Floor(((double)start + length) / cellSize) : (int)Math.Ceiling((double)start / cellSize) - 1;
        int last = distance > 0 ? (int)Math.Ceiling((target + length) / cellSize) - 1 : (int)Math.Floor(target / cellSize);
        for (int cell = first; step > 0 ? cell <= last : cell >= last; cell += step)
        {
            for (int cross = crossFirst; cross <= crossLast; cross++)
            {
                bool solid = horizontal ? map.IsSolid(cell, cross) : map.IsSolid(cross, cell);
                if (solid)
                    return RoundTowardStart(distance > 0 ? Math.Min(target, (double)cell * cellSize - length)
                        : Math.Max(target, (cell + 1.0) * cellSize), distance > 0);
            }
        }
        return RoundTowardStart(target, distance > 0);
    }

    private static float RoundTowardStart(double value, bool positive)
    {
        // A conversão para float não pode colocar uma AABB fracionária além da parede calculada.
        float rounded = (float)value;
        if (positive && rounded > value) return MathF.BitDecrement(rounded);
        if (!positive && rounded < value) return MathF.BitIncrement(rounded);
        return rounded;
    }

    private static void ValidateArea(Vector2 position, Vector2 size)
    {
        if (!float.IsFinite(position.X) || !float.IsFinite(position.Y)) throw new ArgumentOutOfRangeException(nameof(position));
        if (!float.IsFinite(size.X) || !float.IsFinite(size.Y) || size.X <= 0 || size.Y <= 0)
            throw new ArgumentOutOfRangeException(nameof(size));
        if ((double)position.X + size.X <= position.X || (double)position.Y + size.Y <= position.Y)
            throw new ArgumentOutOfRangeException(nameof(size), "A área é pequena demais para a precisão das coordenadas.");
    }
}
