using CCChaos.Engine.Maps;
using Microsoft.Xna.Framework;

namespace CCChaos.Engine.Collision;

/// <summary>Consultas AABB e movimento contra a grade sólida, com contato de bordas permitido.</summary>
public static class TileCollision
{
    public static bool IsBlocked(ICollisionSource collision, Vector2 position, Vector2 size)
    {
        ArgumentNullException.ThrowIfNull(collision);
        ValidateArea(position, size);
        double right = (double)position.X + size.X;
        double bottom = (double)position.Y + size.Y;
        if (position.X < 0 || position.Y < 0 || right > collision.PixelSize.X || bottom > collision.PixelSize.Y) return true;
        int leftColumn = (int)Math.Floor((double)position.X / collision.TileSize.X);
        int rightColumn = (int)Math.Ceiling(right / collision.TileSize.X) - 1;
        int topRow = (int)Math.Floor((double)position.Y / collision.TileSize.Y);
        int bottomRow = (int)Math.Ceiling(bottom / collision.TileSize.Y) - 1;
        for (int row = topRow; row <= bottomRow; row++)
            for (int column = leftColumn; column <= rightColumn; column++)
                if (collision.IsSolid(column, row)) return true;
        return false;
    }

    public static bool IsBlocked(TileMap map, Vector2 position, Vector2 size) => IsBlocked((ICollisionSource)map, position, size);

    /// <summary>
    /// Retorna a nova posição; resolve X antes de Y e desliza pelo eixo livre.
    /// A posição inicial deve estar desobstruída. Varre as células atravessadas para impedir tunneling.
    /// </summary>
    public static Vector2 Move(ICollisionSource collision, Vector2 position, Vector2 size, Vector2 displacement)
    {
        if (IsBlocked(collision, position, size)) throw new ArgumentException("A área inicial está obstruída ou fora do mapa.", nameof(position));
        if (!float.IsFinite(displacement.X) || !float.IsFinite(displacement.Y))
            throw new ArgumentOutOfRangeException(nameof(displacement));
        float x = Sweep(collision, position.X, position.Y, size.X, size.Y, displacement.X, horizontal: true);
        float y = Sweep(collision, position.Y, x, size.Y, size.X, displacement.Y, horizontal: false);
        return new Vector2(x, y);
    }

    public static Vector2 Move(TileMap map, Vector2 position, Vector2 size, Vector2 displacement) =>
        Move((ICollisionSource)map, position, size, displacement);

    /// <summary>
    /// Percorre as células cruzadas pelo segmento, inclusive junto aos cantos, e retorna falso se
    /// alguma célula atravessada for sólida. Com <paramref name="allowSolidTarget"/> verdadeiro, a
    /// célula de destino pode ser sólida (desde que dentro da grade), mas obstáculos intermediários
    /// continuam bloqueando. Os pontos finais e intermediários usam coordenadas em pixels do mundo.
    /// </summary>
    public static bool HasLineOfSight(ICollisionSource collision, Vector2 from, Vector2 to,
        bool allowSolidTarget = false)
    {
        ArgumentNullException.ThrowIfNull(collision);
        if (!float.IsFinite(from.X) || !float.IsFinite(from.Y))
            throw new ArgumentOutOfRangeException(nameof(from));
        if (!float.IsFinite(to.X) || !float.IsFinite(to.Y))
            throw new ArgumentOutOfRangeException(nameof(to));
        Point tile = collision.TileSize;
        if (tile.X <= 0 || tile.Y <= 0 || collision.PixelSize.X <= 0 || collision.PixelSize.Y <= 0)
            throw new InvalidOperationException("A fonte de colisão precisa de dimensões positivas.");
        int x = (int)MathF.Floor(from.X / tile.X);
        int y = (int)MathF.Floor(from.Y / tile.Y);
        int targetX = (int)MathF.Floor(to.X / tile.X);
        int targetY = (int)MathF.Floor(to.Y / tile.Y);
        if (allowSolidTarget && (targetX < 0 || targetY < 0
            || targetX >= collision.PixelSize.X / tile.X || targetY >= collision.PixelSize.Y / tile.Y))
            return false;
        double dx = (double)to.X - from.X;
        double dy = (double)to.Y - from.Y;
        int stepX = Math.Sign(dx);
        int stepY = Math.Sign(dy);
        double strideX = stepX == 0 ? double.PositiveInfinity : tile.X / Math.Abs(dx);
        double strideY = stepY == 0 ? double.PositiveInfinity : tile.Y / Math.Abs(dy);
        double nextX = stepX == 0 ? double.PositiveInfinity : ((x + (stepX > 0 ? 1 : 0)) * tile.X - from.X) / dx;
        double nextY = stepY == 0 ? double.PositiveInfinity : ((y + (stepY > 0 ? 1 : 0)) * tile.Y - from.Y) / dy;
        while (true)
        {
            if (allowSolidTarget && x == targetX && y == targetY) return true;
            if (collision.IsSolid(x, y)) return false;
            if (x == targetX && y == targetY) return true;
            if (x == targetX) nextX = double.PositiveInfinity;
            if (y == targetY) nextY = double.PositiveInfinity;
            bool crossX = nextX <= nextY;
            bool crossY = nextY <= nextX;
            if (crossX) { x += stepX; nextX += strideX; }
            if (crossY) { y += stepY; nextY += strideY; }
        }
    }

    public static bool HasLineOfSight(TileMap map, Vector2 from, Vector2 to, bool allowSolidTarget = false) =>
        HasLineOfSight((ICollisionSource)map, from, to, allowSolidTarget);

    private static float Sweep(ICollisionSource collision, float start, float crossStart, float length, float crossLength, float distance, bool horizontal)
    {
        if (distance == 0) return start;
        int cellSize = horizontal ? collision.TileSize.X : collision.TileSize.Y;
        int crossCellSize = horizontal ? collision.TileSize.Y : collision.TileSize.X;
        int worldLength = horizontal ? collision.PixelSize.X : collision.PixelSize.Y;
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
                bool solid = horizontal ? collision.IsSolid(cell, cross) : collision.IsSolid(cross, cell);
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
