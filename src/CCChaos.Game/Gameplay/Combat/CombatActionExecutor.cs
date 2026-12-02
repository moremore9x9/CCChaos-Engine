using CCChaos.Engine.Collision;
using CCChaos.Engine.Combat;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;

namespace CCChaos.Game.Combat;

/// <summary>Resultado de um update de golpe; mensagens só são criadas quando há impacto.</summary>
internal readonly record struct CombatUpdateResult(
    bool Hit,
    int AppliedDamage,
    bool Defeated,
    bool Completed,
    bool ActiveWindowTouched,
    string? Message,
    int HitCount);

/// <summary>
/// Executor de produção do golpe de espada. Itera alvos determinísticos, usa a mesma hitbox e
/// linha de visão do 19A e deduplica por ID em cada golpe. Não conhece cena, HUD ou save.
/// </summary>
internal sealed class CombatActionExecutor
{
    private readonly IReadOnlyList<ICombatTarget> _targets;
    private readonly ICollisionSource _collision;
    private readonly Action<GreenGel>? _onEnemyDefeated;
    private readonly Action<Vector2, CombatHitResult>? _onHit;
    private readonly HitQuery _hits = new();
    private AttackTimeline? _timeline;
    private WeaponDefinition? _weapon;
    private Vector2 _origin;
    private Vector2 _size;
    private Point _direction;
    private string? _itemId;

    public bool IsAttacking => _timeline?.IsAttacking == true;
    public AttackPhase Phase => _timeline?.Phase ?? AttackPhase.Idle;
    public Point Direction => IsAttacking ? _direction : Point.Zero;
    public WeaponDefinition? ActiveWeapon => _weapon;
    public CombatBox? Hitbox => _weapon is null || _timeline is null || !_timeline.IsAttacking
        ? null
        : CombatGeometry.FrontalBox(_origin, _size, _direction, _weapon.Reach, _weapon.LateralExtension);

    public CombatActionExecutor(TrainingDummy? dummy, ICollisionSource collision)
        : this(collision, dummy is null ? Array.Empty<ICombatTarget>() : [dummy])
    {
    }

    public CombatActionExecutor(ICollisionSource collision, IReadOnlyList<ICombatTarget> targets,
        Action<GreenGel>? onEnemyDefeated = null, Action<Vector2, CombatHitResult>? onHit = null)
    {
        _collision = collision ?? throw new ArgumentNullException(nameof(collision));
        _targets = targets ?? throw new ArgumentNullException(nameof(targets));
        _onEnemyDefeated = onEnemyDefeated;
        _onHit = onHit;
    }

    /// <summary>
    /// Inicia um golpe somente a partir de um item de arma e quando ocioso. A direção é
    /// resolvida uma única vez e permanece travada até o fim ou cancelamento.
    /// </summary>
    public bool TryBegin(ItemDefinition? item, Vector2 origin, Vector2 size, Point facing,
        Vector2? pointerWorld)
    {
        if (IsAttacking || item is not { IsWeapon: true, Weapon: WeaponDefinition weapon }) return false;
        if (!float.IsFinite(origin.X) || !float.IsFinite(origin.Y) || size.X <= 0 || size.Y <= 0)
            throw new ArgumentOutOfRangeException(nameof(origin));

        _direction = ResolveDirection(origin, size, facing, pointerWorld);
        _weapon = weapon;
        _origin = origin;
        _size = size;
        _itemId = item.Id;
        _timeline = new AttackTimeline(weapon.Preparation, weapon.Active, weapon.Recovery);
        _timeline.Begin();
        _hits.BeginAttack();
        return true;
    }

    /// <summary>Resolve o snapshot do update; a deduplicação impede mais de um dano por alvo/golpe.</summary>
    public CombatUpdateResult Advance(TimeSpan elapsed)
    {
        if (_timeline is null) return default;

        AttackAdvance advance = _timeline.Advance(elapsed);
        int hitCount = 0;
        int appliedDamage = 0;
        bool defeated = false;
        string? message = null;

        if (advance.ActiveWindowTouched && _weapon is WeaponDefinition weapon)
        {
            CombatBox hitbox = CombatGeometry.FrontalBox(_origin, _size, _direction, weapon.Reach,
                weapon.LateralExtension);
            Vector2 attackerCenter = _origin + _size * 0.5f;
            for (int index = 0; index < _targets.Count; index++)
            {
                ICombatTarget target = _targets[index];
                if (target.IsDefeated) continue;
                CombatBox hurtbox = target.Hurtbox;
                if (!hitbox.Intersects(hurtbox)
                    || !HasLineOfSight(_collision, attackerCenter, hurtbox.Center)
                    || !_hits.TryRegisterHit(target.Id)) continue;

                CombatHitResult result = target.ApplyAttack(weapon.Damage, attackerCenter);
                if (!result.Accepted) continue;
                hitCount++;
                _onHit?.Invoke(hurtbox.Center, result);
                appliedDamage = checked(appliedDamage + result.AppliedDamage);
                defeated |= result.DefeatedNow;
                if (result.DefeatedNow && target is GreenGel enemy) _onEnemyDefeated?.Invoke(enemy);
                message = hitCount == 1
                    ? $"Espada: {result.AppliedDamage} de dano ({result.RemainingHealth}/{result.MaximumHealth})."
                    : $"Espada: {appliedDamage} de dano em {hitCount} alvos.";
            }
        }

        bool completed = advance.Completed;
        if (completed)
        {
            _timeline = null;
            _weapon = null;
            _itemId = null;
            _hits.Reset();
        }

        return new CombatUpdateResult(hitCount > 0, appliedDamage, defeated, completed,
            advance.ActiveWindowTouched, message, hitCount);
    }

    /// <summary>Cancela o golpe quando o item selecionado deixa de ser o item que o iniciou.</summary>
    public bool CancelIfSelectionChanged(ItemDefinition? selectedItem)
    {
        if (!IsAttacking || string.Equals(_itemId, selectedItem?.Id, StringComparison.Ordinal)) return false;
        Cancel();
        return true;
    }

    public void Cancel()
    {
        _timeline = null;
        _weapon = null;
        _itemId = null;
        _hits.Reset();
    }

    private Point ResolveDirection(Vector2 origin, Vector2 size, Point facing, Vector2? pointerWorld)
    {
        if (pointerWorld is Vector2 pointer && float.IsFinite(pointer.X) && float.IsFinite(pointer.Y))
        {
            Vector2 center = origin + size * 0.5f;
            Vector2 delta = pointer - center;
            if (delta.LengthSquared() > 0.0001f)
            {
                if (MathF.Abs(delta.X) >= MathF.Abs(delta.Y))
                    return new Point(MathF.Sign(delta.X), 0);
                return new Point(0, MathF.Sign(delta.Y));
            }
        }

        return CombatGeometry.IsCardinal(facing) ? facing : new Point(0, 1);
    }

    /// <summary>Percorre as células cruzadas pelo segmento, inclusive junto aos cantos.</summary>
    internal static bool HasLineOfSight(ICollisionSource collision, Vector2 from, Vector2 to)
    {
        Point tile = collision.TileSize;
        int x = (int)MathF.Floor(from.X / tile.X);
        int y = (int)MathF.Floor(from.Y / tile.Y);
        int targetX = (int)MathF.Floor(to.X / tile.X);
        int targetY = (int)MathF.Floor(to.Y / tile.Y);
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
}
