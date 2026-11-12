using Microsoft.Xna.Framework;

namespace CCChaos.Engine.Navigation;

/// <summary>
/// Resultado de um avanço ao longo de uma rota em grade. <see cref="Movement"/> é o deslocamento
/// total desde a posição recebida e pode combinar eixos quando mais de um waypoint é consumido.
/// <see cref="Facing"/> registra o último eixo percorrido e é zero quando não houve movimento.
/// </summary>
public readonly record struct GridPathFollowResult(
    Vector2 Position,
    Vector2 Movement,
    Point Facing,
    bool ReachedWaypoint,
    bool Completed);

/// <summary>
/// Consome waypoints em sequência, movendo somente em um eixo por segmento e sem diagonais.
/// As posições são cantos superiores esquerdos de uma pegada de 1×1 tile; cada waypoint é
/// convertido para (tile.X * tileSize.X, tile.Y * tileSize.Y). A validação de colisão pertence
/// ao chamador, que deve consultar a fonte antes de mover.
/// </summary>
public sealed class GridPathFollower
{
    private readonly Point[] _waypoints;
    private readonly Point _tileSize;
    private int _nextIndex;

    public int TotalWaypoints => _waypoints.Length;
    public int RemainingWaypoints => _waypoints.Length - _nextIndex;
    public bool IsComplete => _nextIndex >= _waypoints.Length;
    public Point? CurrentWaypoint => IsComplete ? null : _waypoints[_nextIndex];

    /// <summary>
    /// Copia os waypoints e exige que cada passo consecutivo seja ortogonalmente adjacente.
    /// A rota pode ser vazia, caso em que o seguidor já nasce completo.
    /// </summary>
    public GridPathFollower(IReadOnlyList<Point> waypoints, Point tileSize)
    {
        ArgumentNullException.ThrowIfNull(waypoints);
        if (tileSize.X <= 0 || tileSize.Y <= 0)
            throw new ArgumentOutOfRangeException(nameof(tileSize), "O tamanho do tile deve ser estritamente positivo.");

        _tileSize = tileSize;
        _waypoints = new Point[waypoints.Count];
        for (int i = 0; i < waypoints.Count; i++)
            _waypoints[i] = waypoints[i];

        for (int i = 1; i < _waypoints.Length; i++)
        {
            long deltaX = (long)_waypoints[i].X - _waypoints[i - 1].X;
            long deltaY = (long)_waypoints[i].Y - _waypoints[i - 1].Y;
            if (Math.Abs(deltaX) + Math.Abs(deltaY) != 1)
                throw new ArgumentException(
                    "Os waypoints devem ser ortogonalmente adjacentes, sem diagonais ou saltos.",
                    nameof(waypoints));
        }
    }

    /// <summary>
    /// Avança até <paramref name="maxDistance"/> pixels em direção aos próximos waypoints.
    /// Um waypoint só é consumido ao ser alcançado exatamente; o deslocamento nunca ultrapassa
    /// o destino final. A posição deve estar alinhada e dentro do segmento cardinal atual.
    /// </summary>
    public GridPathFollowResult Advance(Vector2 position, float maxDistance)
    {
        if (!float.IsFinite(position.X) || !float.IsFinite(position.Y))
            throw new ArgumentOutOfRangeException(nameof(position));
        if (!float.IsFinite(maxDistance) || maxDistance < 0)
            throw new ArgumentOutOfRangeException(nameof(maxDistance));

        Vector2 start = position;
        Vector2 current = position;
        Point facing = Point.Zero;
        bool reachedWaypoint = false;
        float remainingDistance = maxDistance;

        while (!IsComplete)
        {
            Point waypoint = _waypoints[_nextIndex];
            float targetX = waypoint.X * (float)_tileSize.X;
            float targetY = waypoint.Y * (float)_tileSize.Y;
            float deltaX = targetX - current.X;
            float deltaY = targetY - current.Y;

            if (deltaX == 0 && deltaY == 0)
            {
                _nextIndex++;
                reachedWaypoint = true;
                continue;
            }

            if (deltaX != 0 && deltaY != 0)
                throw new InvalidOperationException("A posição atual não está alinhada ao segmento cardinal da rota.");
            if ((deltaX != 0 && MathF.Abs(deltaX) > _tileSize.X)
                || (deltaY != 0 && MathF.Abs(deltaY) > _tileSize.Y))
                throw new InvalidOperationException("A posição atual está além do segmento cardinal da rota.");

            if (remainingDistance <= 0)
                break;

            float distance = MathF.Abs(deltaX) + MathF.Abs(deltaY);
            float step = MathF.Min(distance, remainingDistance);
            if (deltaX != 0)
            {
                current.X += MathF.CopySign(step, deltaX);
                facing = new Point(Math.Sign(deltaX), 0);
            }
            else
            {
                current.Y += MathF.CopySign(step, deltaY);
                facing = new Point(0, Math.Sign(deltaY));
            }

            remainingDistance -= step;
            if (step == distance)
            {
                current = new Vector2(targetX, targetY);
                _nextIndex++;
                reachedWaypoint = true;
                continue;
            }

            break;
        }

        return new GridPathFollowResult(current, current - start, facing, reachedWaypoint, IsComplete);
    }
}
