using CCChaos.Engine.Collision;
using CCChaos.Engine.Combat;
using CCChaos.Engine.Navigation;
using Microsoft.Xna.Framework;

namespace CCChaos.Game.Combat;

/// <summary>Resultado de um golpe recebido por um alvo de combate.</summary>
internal readonly record struct CombatHitResult(
    bool Accepted,
    bool Blocked,
    int AppliedDamage,
    int RemainingHealth,
    int MaximumHealth,
    bool DefeatedNow);

/// <summary>
/// Alvo de arma com identidade estável e hurtbox atual. O executor só aplica o golpe depois de
/// testar interseção, linha de visão e deduplicação por ID.
/// </summary>
internal interface ICombatTarget
{
    string Id { get; }
    string DisplayName { get; }
    bool IsDefeated { get; }
    int Defense { get; }
    CombatBox Hurtbox { get; }
    CombatHitResult ApplyAttack(int damage, Vector2 impactOrigin);
}

/// <summary>Estados explícitos do gel verde; não há segundo relógio.</summary>
internal enum GreenGelState
{
    Idle,
    Chase,
    Windup,
    Lunge,
    Recovery,
    HitReaction,
    Defeated,
}

/// <summary>
/// Inimigo original do CCChaos. A IA usa detecção Chebyshev, aproximação lenta com colisão,
/// preparação com direção travada, investida curta e recuperação. Ao ser atingido, cancela a
/// ação, recua e permanece temporariamente invulnerável. Não conhece HUD, save ou XP.
/// </summary>
internal sealed class GreenGel : ICombatTarget
{
    private readonly ICollisionSource _collision;
    private readonly ImpactReceiver _impact;
    private readonly RecoilMotion _recoil = new();
    private readonly EnemyDefinition _type;
    private readonly Vector2 _spawnPosition;
    private readonly Point _facingFallback;
    private GreenGelState _state = GreenGelState.Idle;
    private TimeSpan _stateElapsed;
    private TimeSpan _outsideTime;
    private TimeSpan _hitFlashRemaining;
    private Vector2 _lungeDirection;
    private bool _contactResolved;
    private bool _finishedLungeThisStep;
    private Vector2 _pathTarget;
    private bool _hasPathTarget;
    private float _repathCooldown;
    private Point _lastTargetTile = new(-1, -1);

    public string Id { get; }
    public string DisplayName => _type.DisplayName;
    public EnemyDefinition Definition => _type;
    public GreenGelState State => _state;
    public bool IsDefeated => Health.IsDefeated;
    public bool IsFlashing => _hitFlashRemaining > TimeSpan.Zero;
    internal ArenaEnemyLife Life { get; }
    public Vector2 Position { get => Life.Position; private set => Life.Position = value; }
    public Vector2 FootprintSize => _type.FootprintSize;
    public Vector2 VisualSize => _type.VisualSize;
    public Vector2 VisualOffset => _type.VisualOffset;
    public int Defense => _type.Defense;
    public HealthState Health => Life.Health;
    public CombatBox Hurtbox => CombatBox.FromPosition(Position, _type.FootprintSize);
    public Point Facing { get; private set; }
    public bool IsWindup => _state == GreenGelState.Windup;
    public bool IsLunging => _state == GreenGelState.Lunge;
    /// <summary>Tempo restante do aquecimento; o perfil de combate usa para erguer a guarda no momento real.</summary>
    public TimeSpan WindupRemaining => _state == GreenGelState.Windup
        ? _type.Windup - _stateElapsed
        : TimeSpan.Zero;
    public bool CanDealContact => !IsDefeated && !_contactResolved
        && (_state is GreenGelState.Chase or GreenGelState.Lunge || _finishedLungeThisStep);
    public bool IsRecoiling => _recoil.IsActive;
    public Rectangle VisualBounds => new((int)MathF.Round(Position.X + _type.VisualOffset.X),
        (int)MathF.Round(Position.Y + _type.VisualOffset.Y), (int)_type.VisualSize.X,
        (int)_type.VisualSize.Y);

    public GreenGel(EnemySpawnDefinition spawn, EnemyDefinition type, ICollisionSource collision)
        : this(new ArenaEnemyLife(spawn, type), collision)
    {
    }

    public GreenGel(ArenaEnemyLife life, ICollisionSource collision)
    {
        ArgumentNullException.ThrowIfNull(life);
        EnemySpawnDefinition spawn = life.Spawn;
        EnemyDefinition type = life.Definition;
        Life = life;
        ArgumentNullException.ThrowIfNull(spawn);
        ArgumentNullException.ThrowIfNull(type);
        _collision = collision ?? throw new ArgumentNullException(nameof(collision));
        if (!string.Equals(spawn.TypeId, type.Id, StringComparison.Ordinal))
            throw new ArgumentException("O spawn e a definição precisam ter o mesmo typeId.", nameof(type));
        Id = spawn.Id;
        _type = type;
        _spawnPosition = new Vector2(spawn.X, spawn.Y);
        _state = Health.IsDefeated ? GreenGelState.Defeated : GreenGelState.Idle;
        _facingFallback = new Point(0, 1);
        Facing = _facingFallback;
        _impact = new ImpactReceiver(TimeSpan.FromMilliseconds(type.InvulnerabilityMilliseconds));
    }

    /// <summary>Reinicia a instância transitória caso o chamador decida recriar o encontro.</summary>
    public void Reset()
    {
        Position = _spawnPosition;
        _state = GreenGelState.Idle;
        _stateElapsed = TimeSpan.Zero;
        _outsideTime = TimeSpan.Zero;
        _hitFlashRemaining = TimeSpan.Zero;
        _contactResolved = false;
        _finishedLungeThisStep = false;
        _hasPathTarget = false;
        _repathCooldown = 0f;
        _lastTargetTile = new Point(-1, -1);
        Health.Restore(Health.MaximumHealth);
        _impact.Reset();
        _recoil.Cancel();
        Facing = _facingFallback;
    }

    /// <summary>Altera o alvo/obstáculo; o próximo update pode recalcular a rota uma vez.</summary>
    public void InvalidateNavigation()
    {
        _hasPathTarget = false;
        _repathCooldown = 0f;
        _lastTargetTile = new Point(-1, -1);
    }

    public CombatHitResult ApplyAttack(int damage, Vector2 impactOrigin)
    {
        if (IsDefeated) return new CombatHitResult(false, true, 0, 0, Health.MaximumHealth, false);
        int mitigated = Math.Max(1, damage - _type.Defense);
        ImpactResult result = _impact.Receive(Health, mitigated);
        if (!result.Accepted)
            return new CombatHitResult(false, true, 0, Health.CurrentHealth, Health.MaximumHealth, false);

        _hitFlashRemaining = _type.HitReaction;
        _contactResolved = true;
        Vector2 push = Position + _type.FootprintSize * 0.5f - impactOrigin;
        if (push.LengthSquared() <= 1e-6f)
            push = new Vector2(-Facing.X, -Facing.Y);
        if (Health.IsDefeated || _type.RecoilDistance == 0f) _recoil.Cancel();
        else _recoil.Start(push, new Vector2(-Facing.X, -Facing.Y), _type.RecoilDistance, _type.HitReaction);
        _state = Health.IsDefeated ? GreenGelState.Defeated : GreenGelState.HitReaction;
        _stateElapsed = TimeSpan.Zero;
        _hasPathTarget = false;
        return new CombatHitResult(true, false, result.AppliedDamage, Health.CurrentHealth,
            Health.MaximumHealth, result.Defeated);
    }

    /// <summary>
    /// Atualiza somente simulação: invulnerabilidade, flash, recuo e IA. O chamador resolve o
    /// contato com o jogador depois de mover o inimigo, impedindo dano póstumo.
    /// </summary>
    public void Update(TimeSpan elapsed, Vector2 playerCenter, bool lineOfSight)
    {
        if (elapsed < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(elapsed));
        _finishedLungeThisStep = false;
        _impact.Advance(elapsed);
        if (_hitFlashRemaining > TimeSpan.Zero)
            _hitFlashRemaining = elapsed >= _hitFlashRemaining ? TimeSpan.Zero : _hitFlashRemaining - elapsed;

        if (IsDefeated) return;
        AdvanceRecoil(elapsed);
        if (_state == GreenGelState.HitReaction)
        {
            _stateElapsed += elapsed;
            if (_stateElapsed >= _type.HitReaction && !_recoil.IsActive)
                EnterDecision(playerCenter, lineOfSight);
            return;
        }

        if (_state == GreenGelState.Recovery)
        {
            _stateElapsed += elapsed;
            if (_stateElapsed >= _type.Recovery) EnterDecision(playerCenter, lineOfSight);
            return;
        }

        float distance = ChebyshevDistance(Center, playerCenter);
        if (_state == GreenGelState.Windup)
        {
            _stateElapsed += elapsed;
            if (_stateElapsed >= _type.Windup)
            {
                _state = GreenGelState.Lunge;
                _stateElapsed = TimeSpan.Zero;
                _contactResolved = false;
            }
            return;
        }

        if (_state == GreenGelState.Lunge)
        {
            TimeSpan remaining = _type.LungeDuration - _stateElapsed;
            TimeSpan step = elapsed < remaining ? elapsed : remaining;
            _stateElapsed += step;
            MoveBy(_lungeDirection * _type.LungeSpeed * (float)step.TotalSeconds, out bool blocked);
            if (blocked || _stateElapsed >= _type.LungeDuration)
            {
                _finishedLungeThisStep = step > TimeSpan.Zero;
                EnterRecovery();
            }
            return;
        }

        if (_state == GreenGelState.Idle)
        {
            _outsideTime = TimeSpan.Zero;
            if (distance <= _type.DetectionDistance && lineOfSight) EnterChase();
            return;
        }

        // Chase: mantém agressão enquanto o jogador estiver perto; perde o alvo após o atraso.
        _stateElapsed += elapsed;
        if (distance > _type.LostDistance)
        {
            _outsideTime += elapsed;
            if (_outsideTime >= _type.LostDelay)
            {
                _state = GreenGelState.Idle;
                _outsideTime = TimeSpan.Zero;
                _hasPathTarget = false;
                return;
            }
        }
        else
        {
            _outsideTime = TimeSpan.Zero;
        }

        if (distance <= _type.LungeRange && lineOfSight)
        {
            EnterWindup(playerCenter);
            return;
        }

        Point targetTile = TileOf(playerCenter);
        if (_hasPathTarget && targetTile != _lastTargetTile)
        {
            _hasPathTarget = false;
            _repathCooldown = 0f;
        }

        Vector2 target = playerCenter;
        if (_hasPathTarget) target = _pathTarget;
        Vector2 move = target - Center;
        if (move.LengthSquared() <= 1e-6f)
        {
            _hasPathTarget = false;
            return;
        }

        _repathCooldown = MathF.Max(0f, _repathCooldown - (float)elapsed.TotalSeconds);
        Vector2 direction = Vector2.Normalize(move);
        MoveBy(direction * _type.MoveSpeed * (float)elapsed.TotalSeconds, out bool blockedByTerrain);
        Facing = ToCardinal(direction);
        if (blockedByTerrain && _repathCooldown <= 0f) TryRepath(playerCenter);
        if (_hasPathTarget && Vector2.DistanceSquared(Center, _pathTarget) < 18f * 18f)
            _hasPathTarget = false;
    }

    /// <summary>Marca que o contato deste ciclo já foi avaliado e inicia recuperação.</summary>
    public void ResolveContact()
    {
        _contactResolved = true;
        if (_state is GreenGelState.Chase or GreenGelState.Lunge) EnterRecovery();
    }

    private void AdvanceRecoil(TimeSpan elapsed)
    {
        if (!_recoil.IsActive) return;
        RecoilStepResult result = _recoil.Advance(Position, _type.FootprintSize, _collision, elapsed);
        Position = result.Position;
    }

    private void EnterDecision(Vector2 playerCenter, bool lineOfSight)
    {
        if (ChebyshevDistance(Center, playerCenter) <= _type.LostDistance && lineOfSight)
            EnterChase();
        else
        {
            _state = GreenGelState.Idle;
            _stateElapsed = TimeSpan.Zero;
        }
    }

    private void EnterChase()
    {
        _state = GreenGelState.Chase;
        _stateElapsed = TimeSpan.Zero;
        _outsideTime = TimeSpan.Zero;
    }

    private void EnterWindup(Vector2 playerCenter)
    {
        _state = GreenGelState.Windup;
        _stateElapsed = TimeSpan.Zero;
        Vector2 direction = playerCenter - Center;
        _lungeDirection = direction.LengthSquared() > 1e-6f ? Vector2.Normalize(direction)
            : new Vector2(Facing.X, Facing.Y);
        Facing = ToCardinal(_lungeDirection);
        _hasPathTarget = false;
    }

    private void EnterRecovery()
    {
        _state = GreenGelState.Recovery;
        _stateElapsed = TimeSpan.Zero;
        _hasPathTarget = false;
    }

    private void MoveBy(Vector2 displacement, out bool blocked)
    {
        Vector2 next = TileCollision.Move(_collision, Position, _type.FootprintSize, displacement);
        blocked = Vector2.DistanceSquared(next, Position + displacement) > 0.01f;
        Position = next;
    }

    private void TryRepath(Vector2 playerCenter)
    {
        _repathCooldown = 0.5f;
        Point tileSize = _collision.TileSize;
        if (tileSize.X <= 0 || tileSize.Y <= 0) return;
        Point targetTile = TileOf(playerCenter);
        if (targetTile == _lastTargetTile && _hasPathTarget) return;
        Point startTile = TileOf(Center);
        GridPathResult path = GridPathfinder.FindPath(_collision, startTile, targetTile);
        _lastTargetTile = targetTile;
        if (path.Status is not (GridPathStatus.Found or GridPathStatus.AlreadyAtDestination)
            || path.Waypoints.Length == 0)
        {
            _hasPathTarget = false;
            return;
        }

        Point waypoint = path.Waypoints[0];
        _pathTarget = new Vector2(waypoint.X * tileSize.X + tileSize.X * 0.5f,
            waypoint.Y * tileSize.Y + tileSize.Y * 0.5f);
        _hasPathTarget = true;
    }

    private Vector2 Center => Position + _type.FootprintSize * 0.5f;

    private Point TileOf(Vector2 position)
    {
        Point tile = _collision.TileSize;
        return tile.X <= 0 || tile.Y <= 0
            ? Point.Zero
            : new Point((int)MathF.Floor(position.X / tile.X),
                (int)MathF.Floor(position.Y / tile.Y));
    }

    private static float ChebyshevDistance(Vector2 first, Vector2 second) =>
        MathF.Max(MathF.Abs(first.X - second.X), MathF.Abs(first.Y - second.Y));

    private static Point ToCardinal(Vector2 direction) =>
        MathF.Abs(direction.X) >= MathF.Abs(direction.Y)
            ? new Point(MathF.Sign(direction.X), 0)
            : new Point(0, MathF.Sign(direction.Y));
}
