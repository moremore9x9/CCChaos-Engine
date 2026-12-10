using CCChaos.Engine.Collision;
using CCChaos.Engine.Navigation;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>
/// Resultado de um avanço de patrulha. <see cref="Movement"/> pertence a no máximo um segmento
/// cardinal por chamada, mesmo que a distância recebida seja maior que o restante do segmento.
/// </summary>
internal readonly record struct NpcPatrolAdvance(
    Vector2 Position,
    Vector2 Movement,
    Point Facing,
    bool ReachedWaypoint,
    bool Completed);

internal sealed record NpcPatrolRuntimeState(
    int Version,
    GridPathFollowerState? Follower,
    float AlignmentTargetX,
    float AlignmentTargetY,
    int Mode,
    bool TowardEnd,
    bool ReplanPending,
    NpcPointState? DirectDestination,
    bool Arrived,
    GridPathStatus? LastPathStatus,
    int PlanCount);

/// <summary>
/// Conduz um NPC de 1×1 tile entre dois extremos de patrulha usando BFS e seguimento em grade.
/// A colisão é sempre consultada na fonte recebida; nenhum mapa de colisão paralelo é mantido.
/// O estado de navegação é transitório e não pertence ao save.
/// </summary>
internal sealed class NpcPatrolNavigator
{
    private enum Mode
    {
        Planning,
        Aligning,
        Following,
        Blocked,
        Arrived,
    }

    private ICollisionSource _collision;
    private readonly Vector2 _size;
    private readonly Point _tileSize;
    private readonly Point _startTile;
    private readonly Point _endTile;
    private GridPathFollower? _follower;
    private Vector2 _alignmentTarget;
    private Mode _mode = Mode.Planning;
    private bool _towardEnd = true;
    private bool _replanPending = true;
    private Point? _directDestination;
    private bool _arrived;

    /// <summary>Último status retornado pela busca; nulo antes do primeiro planejamento.</summary>
    public GridPathStatus? LastPathStatus { get; private set; }

    /// <summary>Quantidade de buscas executadas desde a construção ou o último reset.</summary>
    public int PlanCount { get; private set; }

    /// <summary>Indica que o último planejamento não encontrou rota válida.</summary>
    public bool IsBlocked => _mode == Mode.Blocked;

    /// <summary>Destino explícito de agenda; nulo no modo de patrulha autorado.</summary>
    public Point? DirectDestination => _directDestination;

    /// <summary>Verdadeiro após completar o destino explícito.</summary>
    public bool HasArrived => _arrived;

    /// <summary>Próximo waypoint da rota atual, ou nulo quando não há rota ativa.</summary>
    public Point? NextWaypoint => _follower?.CurrentWaypoint;

    public int RemainingWaypoints => _follower?.RemainingWaypoints ?? 0;

    public NpcPatrolRuntimeState CaptureRuntimeState() => new(1, _follower?.CaptureState(),
        _alignmentTarget.X, _alignmentTarget.Y, (int)_mode, _towardEnd, _replanPending,
        _directDestination is Point destination ? NpcPointState.From(destination) : null,
        _arrived, LastPathStatus, PlanCount);

    public void RestoreRuntimeState(NpcPatrolRuntimeState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Version != 1 || !Enum.IsDefined((Mode)state.Mode)
            || !float.IsFinite(state.AlignmentTargetX) || !float.IsFinite(state.AlignmentTargetY)
            || state.PlanCount < 0 || state.LastPathStatus is GridPathStatus status && !Enum.IsDefined(status))
            throw new InvalidDataException("Snapshot de navegação do NPC inválido.");
        if (state.Follower is not null
            && (state.Follower.TileWidth != _tileSize.X || state.Follower.TileHeight != _tileSize.Y))
            throw new InvalidDataException("Snapshot de navegação usa uma grade incompatível.");
        GridPathFollower? follower = state.Follower is null ? null : GridPathFollower.RestoreState(state.Follower);
        Mode mode = (Mode)state.Mode;
        if (mode == Mode.Following && follower is null)
            throw new InvalidDataException("Modo e seguidor da rota do NPC são incoerentes.");

        _follower = follower;
        _alignmentTarget = new Vector2(state.AlignmentTargetX, state.AlignmentTargetY);
        _mode = mode;
        _towardEnd = state.TowardEnd;
        _replanPending = state.ReplanPending;
        _directDestination = state.DirectDestination?.ToPoint();
        _arrived = state.Arrived;
        LastPathStatus = state.LastPathStatus;
        PlanCount = state.PlanCount;
    }

    /// <summary>
    /// Cria um navegador ancorado no ponto autorado de patrulha. A origem e a distância
    /// precisam estar alinhadas à grade para que os extremos sejam células exatas.
    /// </summary>
    public NpcPatrolNavigator(ICollisionSource collision, Vector2 origin, Vector2 size, float patrolDistance)
    {
        ArgumentNullException.ThrowIfNull(collision);
        if (!float.IsFinite(origin.X) || !float.IsFinite(origin.Y))
            throw new ArgumentOutOfRangeException(nameof(origin));
        if (!float.IsFinite(size.X) || !float.IsFinite(size.Y) || size.X <= 0 || size.Y <= 0)
            throw new ArgumentOutOfRangeException(nameof(size));

        _tileSize = collision.TileSize;
        if (_tileSize.X <= 0 || _tileSize.Y <= 0)
            throw new ArgumentException("O tamanho do tile da fonte deve ser estritamente positivo.", nameof(collision));
        if (size != new Vector2(_tileSize.X, _tileSize.Y))
            throw new NotSupportedException("A navegação de patrulha suporta somente NPCs de 1×1 tile.");
        if (!float.IsFinite(patrolDistance) || patrolDistance < 0)
            throw new ArgumentOutOfRangeException(nameof(patrolDistance));
        if (!IsTileAligned(origin.X, _tileSize.X) || !IsTileAligned(origin.Y, _tileSize.Y))
            throw new ArgumentException("A origem da patrulha deve estar alinhada à grade de tiles.", nameof(origin));
        if (!IsTileAligned(patrolDistance, _tileSize.X))
            throw new ArgumentException("A distância de patrulha deve ser um múltiplo inteiro do tile.", nameof(patrolDistance));

        _collision = collision;
        _size = size;
        _startTile = ToTile(origin);
        _endTile = new Point(_startTile.X + (int)(patrolDistance / _tileSize.X), _startTile.Y);
    }

    /// <summary>
    /// Avança até <paramref name="maxDistance"/> pixels, mas nunca além do próximo waypoint.
    /// O próximo waypoint é validado na fonte de colisão antes de qualquer movimento.
    /// </summary>
    public NpcPatrolAdvance Advance(Vector2 position, float maxDistance)
    {
        if (!float.IsFinite(position.X) || !float.IsFinite(position.Y))
            throw new ArgumentOutOfRangeException(nameof(position));
        if (!float.IsFinite(maxDistance) || maxDistance < 0)
            throw new ArgumentOutOfRangeException(nameof(maxDistance));

        // Uma colocação P/X pode sobrepor a AABB atual antes do replanejamento. Nesse caso,
        // o NPC espera a remoção em vez de tentar mover-se de dentro de uma célula sólida.
        if (TileCollision.IsBlocked(_collision, position, _size))
        {
            _follower = null;
            _replanPending = false;
            _mode = Mode.Blocked;
            return new NpcPatrolAdvance(position, Vector2.Zero, Point.Zero, ReachedWaypoint: false, Completed: false);
        }

        if (_replanPending || _mode == Mode.Planning)
            Plan(position);

        return _mode switch
        {
            Mode.Aligning => AdvanceAlignment(position, maxDistance),
            Mode.Following => AdvanceFollowing(position, maxDistance),
            _ => new NpcPatrolAdvance(position, Vector2.Zero, Point.Zero, ReachedWaypoint: false, Completed: false),
        };
    }

    /// <summary>
    /// Define um destino explícito de agenda. A patrulha autorada permanece intacta para
    /// <see cref="Reset"/> e para os NPCs que continuarem sem agenda.
    /// </summary>
    public void GoTo(Point destination)
    {
        _directDestination = destination;
        _arrived = false;
        _follower = null;
        _replanPending = true;
        _mode = Mode.Planning;
    }

    /// <summary>Descarta o destino explícito e volta ao comportamento de patrulha.</summary>
    public void ClearDestination()
    {
        _directDestination = null;
        _arrived = false;
        _follower = null;
        _replanPending = true;
        _mode = Mode.Planning;
    }

    /// <summary>
    /// Fixa o NPC no tile informado sem planejar rota. É usado quando a agenda o posiciona
    /// (ou o restaura) fora da patrulha autorada e ele deve permanecer ali até a próxima partida.
    /// </summary>
    public void HoldAt(Point destination)
    {
        _directDestination = destination;
        _arrived = true;
        _follower = null;
        _replanPending = false;
        _mode = Mode.Arrived;
    }

    /// <summary>
    /// Troca a fonte de colisão ao ativar outra cena da mesma área lógica. A rota é descartada,
    /// mas o destino explícito é preservado para ser replanejado na nova grade.
    /// </summary>
    public void Rebind(ICollisionSource collision)
    {
        ArgumentNullException.ThrowIfNull(collision);
        if (collision.TileSize != _tileSize)
            throw new ArgumentException("A nova fonte deve usar o mesmo tamanho de tile.", nameof(collision));
        _collision = collision;
        _follower = null;
        if (_arrived) return;
        _replanPending = true;
        _mode = Mode.Planning;
    }

    /// <summary>
    /// Descarta a rota planejada. A próxima chamada de <see cref="Advance"/> executa uma nova busca,
    /// o que mantém o custo de BFS fora do caminho por frame.
    /// </summary>
    public void Invalidate()
    {
        _follower = null;
        _arrived = false;
        _replanPending = true;
        _mode = Mode.Planning;
    }

    /// <summary>Reinicia a orientação e a rota para o estado transitório inicial.</summary>
    public void Reset()
    {
        _directDestination = null;
        _arrived = false;
        Invalidate();
        _towardEnd = true;
        LastPathStatus = null;
        PlanCount = 0;
    }

    private void Plan(Vector2 position)
    {
        _replanPending = false;
        PlanCount++;

        Point origin = ToTile(position);
        Point destination = _directDestination ?? (_towardEnd ? _endTile : _startTile);
        GridPathResult result = GridPathfinder.FindPath(_collision, origin, destination, new Point(1, 1));
        LastPathStatus = result.Status;

        if (result.Status is not GridPathStatus.Found and not GridPathStatus.AlreadyAtDestination)
        {
            _follower = null;
            _mode = Mode.Blocked;
            return;
        }

        Vector2 originPixels = ToPixels(origin);
        if (position != originPixels
            && !(result.Status == GridPathStatus.Found
                && result.Waypoints.Length > 0
                && IsOnSegment(position, originPixels, ToPixels(result.Waypoints[0]))))
        {
            // A posição veio de um save antigo ou de uma invalidação no meio do tile.
            // Voltar ao canto da célula atual mantém o seguimento estritamente cardinal.
            _follower = null;
            _alignmentTarget = originPixels;
            _mode = Mode.Aligning;
            return;
        }

        _follower = new GridPathFollower(result.Waypoints, _tileSize);
        _mode = Mode.Following;
    }

    private NpcPatrolAdvance AdvanceAlignment(Vector2 position, float maxDistance)
    {
        Vector2 start = position;
        if (maxDistance <= 0) return new NpcPatrolAdvance(position, Vector2.Zero, Point.Zero, false, false);

        if (position.X != _alignmentTarget.X)
        {
            float delta = _alignmentTarget.X - position.X;
            float step = MathF.Min(MathF.Abs(delta), maxDistance);
            Vector2 actual = TileCollision.Move(_collision, position, _size,
                new Vector2(MathF.CopySign(step, delta), 0));
            float moved = actual.X - position.X;
            if (actual.X != _alignmentTarget.X)
            {
                if (MathF.Abs(moved) < step) _mode = Mode.Blocked;
                return CreateAdvance(start, actual, new Point(Math.Sign(moved), 0));
            }

            _replanPending = true;
            _mode = Mode.Planning;
            return CreateAdvance(start, actual, new Point(Math.Sign(moved), 0));
        }

        if (position.Y != _alignmentTarget.Y)
        {
            float delta = _alignmentTarget.Y - position.Y;
            float step = MathF.Min(MathF.Abs(delta), maxDistance);
            Vector2 actual = TileCollision.Move(_collision, position, _size,
                new Vector2(0, MathF.CopySign(step, delta)));
            float moved = actual.Y - position.Y;
            if (actual.Y != _alignmentTarget.Y)
            {
                if (MathF.Abs(moved) < step) _mode = Mode.Blocked;
                return CreateAdvance(start, actual, new Point(0, Math.Sign(moved)));
            }

            _replanPending = true;
            _mode = Mode.Planning;
            return CreateAdvance(start, actual, new Point(0, Math.Sign(moved)));
        }

        _replanPending = true;
        _mode = Mode.Planning;
        return new NpcPatrolAdvance(position, Vector2.Zero, Point.Zero, false, false);
    }

    private NpcPatrolAdvance AdvanceFollowing(Vector2 position, float maxDistance)
    {
        GridPathFollower follower = _follower!;
        if (follower.IsComplete)
        {
            CompleteLeg();
            return new NpcPatrolAdvance(position, Vector2.Zero, Point.Zero, false, true);
        }

        Point waypoint = follower.CurrentWaypoint!.Value;
        Vector2 target = ToPixels(waypoint);
        if (TileCollision.IsBlocked(_collision, target, _size))
        {
            Invalidate();
            return new NpcPatrolAdvance(position, Vector2.Zero, Point.Zero, false, false);
        }

        if (maxDistance <= 0)
            return new NpcPatrolAdvance(position, Vector2.Zero, Point.Zero, false, false);

        Vector2 delta = target - position;
        if (delta.X != 0 && delta.Y != 0)
        {
            // A posição recebida não pertence ao segmento atual; reancora antes de continuar.
            Invalidate();
            return new NpcPatrolAdvance(position, Vector2.Zero, Point.Zero, false, false);
        }

        float distance = MathF.Abs(delta.X) + MathF.Abs(delta.Y);
        if (distance == 0)
        {
            GridPathFollowResult consumed = follower.Advance(position, 0);
            if (consumed.Completed)
            {
                CompleteLeg();
                return new NpcPatrolAdvance(position, Vector2.Zero, Point.Zero, consumed.ReachedWaypoint, true);
            }
            return new NpcPatrolAdvance(position, Vector2.Zero, Point.Zero, consumed.ReachedWaypoint, false);
        }

        float step = MathF.Min(distance, maxDistance);
        GridPathFollowResult planned = follower.Advance(position, step);
        Vector2 actual = TileCollision.Move(_collision, position, _size, planned.Movement);
        Vector2 movement = actual - position;
        if (actual != planned.Position)
        {
            Invalidate();
            return new NpcPatrolAdvance(actual, movement, FacingFromMovement(movement), false, false);
        }

        if (planned.Completed)
        {
            CompleteLeg();
            return new NpcPatrolAdvance(actual, movement, FacingFromMovement(movement), planned.ReachedWaypoint, true);
        }

        return new NpcPatrolAdvance(actual, movement, FacingFromMovement(movement),
            planned.ReachedWaypoint, false);
    }

    private void CompleteLeg()
    {
        if (_directDestination.HasValue)
        {
            _arrived = true;
            _follower = null;
            _replanPending = false;
            _mode = Mode.Arrived;
            return;
        }

        _towardEnd = !_towardEnd;
        _replanPending = true;
        _mode = Mode.Planning;
    }

    private static NpcPatrolAdvance CreateAdvance(Vector2 start, Vector2 end, Point facing) =>
        new(end, end - start, facing, ReachedWaypoint: false, Completed: false);

    private static Point FacingFromMovement(Vector2 movement) => movement.X != 0
        ? new Point(Math.Sign(movement.X), 0)
        : movement.Y != 0 ? new Point(0, Math.Sign(movement.Y)) : Point.Zero;

    private Point ToTile(Vector2 position) => new(
        (int)MathF.Floor(position.X / _tileSize.X),
        (int)MathF.Floor(position.Y / _tileSize.Y));

    private Vector2 ToPixels(Point tile) => new(tile.X * (float)_tileSize.X, tile.Y * (float)_tileSize.Y);

    private static bool IsOnSegment(Vector2 position, Vector2 start, Vector2 end)
    {
        if (start.X == end.X)
            return position.X == start.X
                && position.Y >= MathF.Min(start.Y, end.Y) && position.Y <= MathF.Max(start.Y, end.Y);
        if (start.Y == end.Y)
            return position.Y == start.Y
                && position.X >= MathF.Min(start.X, end.X) && position.X <= MathF.Max(start.X, end.X);
        return false;
    }

    private static bool IsTileAligned(float value, int tileSize) =>
        value == MathF.Floor(value / tileSize) * tileSize;
}
