using CCChaos.Engine.Collision;
using CCChaos.Engine.Combat;
using Microsoft.Xna.Framework;

namespace CCChaos.Game.Combat;

/// <summary>Resultado de um contato inimigo com o jogador.</summary>
internal readonly record struct PlayerContactResult(
    bool Accepted,
    bool GuardBlocked,
    bool Invulnerable,
    bool Defeated,
    int AppliedDamage);

/// <summary>
/// A sessão mantém o HP entre áreas. Guarda, recuo e invulnerabilidade são transientes.
/// </summary>
internal sealed class PlayerCombatState
{
    public const int MaximumHealth = 100;
    public const int Defense = 0;
    public const int RescueHealth = 10;
    private const int MinimumCollapseHealth = 50;
    private static readonly TimeSpan ArenaEntryProtection = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan DamageInvulnerability = TimeSpan.FromMilliseconds(900);
    private static readonly TimeSpan RecoilDuration = TimeSpan.FromMilliseconds(150);
    private static readonly TimeSpan GuardDuration = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan GuardCooldown = TimeSpan.FromMilliseconds(1500);
    private static readonly TimeSpan GuardProtection = TimeSpan.FromMilliseconds(250);
    private const float DamageRecoilDistance = 12f;

    private readonly ImpactReceiver _impact = new(DamageInvulnerability);
    private readonly RecoilMotion _recoil = new();
    private TimeSpan _guardRemaining;
    private TimeSpan _guardCooldownRemaining;
    private TimeSpan _guardProtectionRemaining;
    private TimeSpan _hitFlashRemaining;
    private Point _guardDirection;
    private bool _rescueAttempted;

    public HealthState Health { get; } = new(MaximumHealth);
    public bool ShouldShowHealth(bool isArena) => isArena || Health.CurrentHealth < MaximumHealth;
    public bool IsGuarding => _guardRemaining > TimeSpan.Zero;
    public bool IsRecoiling => _recoil.IsActive;
    public bool IsInvulnerable => _impact.IsInvulnerable || _guardProtectionRemaining > TimeSpan.Zero;
    public bool IsHitFlashing => _hitFlashRemaining > TimeSpan.Zero;
    public TimeSpan GuardCooldownRemaining => _guardCooldownRemaining;
    public Point GuardDirection => _guardDirection;

    /// <summary>Inicia a guarda frontal curta. O cooldown começa no início, não no fim.</summary>
    public bool TryStartGuard(Point direction, bool eligible)
    {
        if (Health.IsDefeated || !eligible || CombatGeometry.IsCardinal(direction) is false) return false;
        if (IsGuarding || _guardCooldownRemaining > TimeSpan.Zero) return false;
        _guardDirection = direction;
        _guardRemaining = GuardDuration;
        _guardCooldownRemaining = GuardCooldown;
        return true;
    }

    public void CancelGuard() => _guardRemaining = TimeSpan.Zero;

    /// <summary>Avança somente tempo de simulação; UI/modal não chamam este método.</summary>
    public void Update(TimeSpan elapsed)
    {
        if (elapsed < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(elapsed));
        _impact.Advance(elapsed);
        _guardCooldownRemaining = Subtract(_guardCooldownRemaining, elapsed);
        _guardRemaining = Subtract(_guardRemaining, elapsed);
        _guardProtectionRemaining = Subtract(_guardProtectionRemaining, elapsed);
        _hitFlashRemaining = Subtract(_hitFlashRemaining, elapsed);
    }

    /// <summary>
    /// Resolve um contato real já validado pela cena. A guarda frontal consome um contato e cria
    /// uma proteção curta; dano aceito aplica defesa, inicia invulnerabilidade e recuo contrário.
    /// </summary>
    public PlayerContactResult ResolveContact(int rawDamage, int defense, Vector2 attackerCenter,
        Vector2 playerCenter)
    {
        if (rawDamage <= 0) throw new ArgumentOutOfRangeException(nameof(rawDamage));
        if (defense < 0) throw new ArgumentOutOfRangeException(nameof(defense));

        if (IsGuarding && IsFrontal(attackerCenter - playerCenter))
        {
            _guardRemaining = TimeSpan.Zero;
            _guardProtectionRemaining = GuardProtection;
            return new PlayerContactResult(false, true, false, false, 0);
        }

        if (IsInvulnerable)
            return new PlayerContactResult(false, false, true, false, 0);

        int applied = Math.Max(1, rawDamage - defense);
        ImpactResult result = _impact.Receive(Health, applied);
        if (!result.Accepted)
            return new PlayerContactResult(false, false, true, false, 0);

        if (result.Defeated)
        {
            ClearTransient();
            return new PlayerContactResult(true, false, false, true, result.AppliedDamage);
        }
        _hitFlashRemaining = TimeSpan.FromMilliseconds(200);
        Vector2 push = playerCenter - attackerCenter;
        if (push.LengthSquared() <= 1e-6f) push = new Vector2(0, 1);
        _recoil.Start(push, new Vector2(0, 1), DamageRecoilDistance, RecoilDuration);
        return new PlayerContactResult(true, false, false, result.Defeated, result.AppliedDamage);
    }

    /// <summary>Consome o recuo com o mesmo movimento varrido; retorna a posição final.</summary>
    public Vector2 AdvanceRecoil(Vector2 position, Vector2 size, ICollisionSource collision,
        TimeSpan elapsed)
    {
        if (!_recoil.IsActive) return position;
        return _recoil.Advance(position, size, collision, elapsed).Position;
    }

    /// <summary>Transiente de cena: não altera HP; usado em Exit/F3/retorno seguro.</summary>
    public void ClearTransient()
    {
        _impact.Reset();
        _recoil.Cancel();
        _guardRemaining = TimeSpan.Zero;
        _guardCooldownRemaining = TimeSpan.Zero;
        _guardProtectionRemaining = TimeSpan.Zero;
        _hitFlashRemaining = TimeSpan.Zero;
    }

    public bool CanAttemptRescue(bool retryRequested) =>
        Health.IsDefeated && (!_rescueAttempted || retryRequested);

    public bool TryRescue<TScene>(bool retryRequested, Func<TScene> prepare, Action<TScene> validate,
        Action<TScene> publish, Action<TScene> dispose, Action<string> report) where TScene : class
    {
        if (!CanAttemptRescue(retryRequested)) return false;
        _rescueAttempted = true;
        TScene? candidate = null;
        try
        {
            candidate = prepare();
            validate(candidate);
        }
        catch (Exception exception) when (exception is InvalidOperationException or InvalidDataException
            or ArgumentException)
        {
            if (candidate is not null) dispose(candidate);
            report(exception.Message);
            return false;
        }

        publish(candidate);
        Restore(RescueHealth);
        return true;
    }

    public void RestoreFull() => Restore(MaximumHealth);

    public void Restore(int health)
    {
        ValidateStableHealth(health);
        Health.Restore(health);
        _rescueAttempted = false;
        ClearTransient();
    }

    public void ProtectArenaEntry() => _impact.Protect(ArenaEntryProtection);

    public static int GetWakeHealth(int health, bool voluntarySleep)
    {
        ValidateStableHealth(health);
        return voluntarySleep ? MaximumHealth : Math.Max(health, MinimumCollapseHealth);
    }

    private static void ValidateStableHealth(int health)
    {
        if (health is < 1 or > MaximumHealth)
            throw new InvalidDataException("A vida do jogador está fora do intervalo de um estado estável.");
    }

    private bool IsFrontal(Vector2 delta)
    {
        if (MathF.Abs(delta.X) >= MathF.Abs(delta.Y))
            return _guardDirection.X != 0 && MathF.Sign(delta.X) == _guardDirection.X;
        return _guardDirection.Y != 0 && MathF.Sign(delta.Y) == _guardDirection.Y;
    }

    private static TimeSpan Subtract(TimeSpan value, TimeSpan elapsed) =>
        elapsed >= value ? TimeSpan.Zero : value - elapsed;
}
