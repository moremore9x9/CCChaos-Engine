namespace CCChaos.Engine.Combat;

public enum ImpactStatus
{
    /// <summary>O dano foi aceito e consumiu HP.</summary>
    Accepted,

    /// <summary>O alvo estava na janela de invulnerabilidade; nada foi alterado.</summary>
    BlockedByInvulnerability,

    /// <summary>O alvo já estava derrotado; nada foi alterado.</summary>
    AlreadyDefeated,
}

public readonly record struct ImpactResult(ImpactStatus Status, DamageResult Damage)
{
    public bool Accepted => Status == ImpactStatus.Accepted;
    public bool Blocked => Status == ImpactStatus.BlockedByInvulnerability;
    public bool Defeated => Accepted && Damage.DefeatedNow;
    public int AppliedDamage => Damage.AppliedDamage;
    public int RemainingHealth => Damage.RemainingHealth;
}

/// <summary>
/// Recepção genérica de impacto: aplica dano em um <see cref="HealthState"/> e mantém uma janela
/// de invulnerabilidade após acerto aceito ou proteção explícita. Não conhece jogador, inimigo,
/// item ou política de defesa; esses valores pertencem à camada de jogo.
/// </summary>
public sealed class ImpactReceiver
{
    private TimeSpan _remaining;

    public TimeSpan InvulnerabilityDuration { get; }
    public TimeSpan RemainingInvulnerability => _remaining;
    public bool IsInvulnerable => _remaining > TimeSpan.Zero;

    public ImpactReceiver(TimeSpan invulnerabilityDuration)
    {
        if (invulnerabilityDuration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(invulnerabilityDuration),
                "A duração da invulnerabilidade deve ser positiva.");
        }

        InvulnerabilityDuration = invulnerabilityDuration;
    }

    /// <summary>
    /// Aplica dano quando o alvo está vivo e fora da janela. A janela começa apenas após um dano
    /// aceito; um golpe bloqueado ou um alvo já derrotado não reinicia a contagem.
    /// </summary>
    public ImpactResult Receive(HealthState health, int damage)
    {
        ArgumentNullException.ThrowIfNull(health);
        if (health.IsDefeated)
        {
            return new ImpactResult(ImpactStatus.AlreadyDefeated,
                new DamageResult(false, 0, health.CurrentHealth, false));
        }

        if (IsInvulnerable)
        {
            return new ImpactResult(ImpactStatus.BlockedByInvulnerability,
                new DamageResult(false, 0, health.CurrentHealth, false));
        }

        DamageResult damageResult = health.ApplyDamage(damage);
        if (damageResult.Accepted)
        {
            _remaining = InvulnerabilityDuration;
        }

        return new ImpactResult(ImpactStatus.Accepted, damageResult);
    }

    /// <summary>Avança o tempo de simulação e satura a janela em zero.</summary>
    public void Advance(TimeSpan elapsed)
    {
        if (elapsed < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(elapsed), "O tempo de simulação não pode ser negativo.");
        }

        if (elapsed >= _remaining)
        {
            _remaining = TimeSpan.Zero;
        }
        else
        {
            _remaining -= elapsed;
        }
    }

    /// <summary>Concede proteção explícita e limitada sem aplicar dano ou encurtar uma janela ativa.</summary>
    public void Protect(TimeSpan duration)
    {
        if (duration <= TimeSpan.Zero || duration > InvulnerabilityDuration)
            throw new ArgumentOutOfRangeException(nameof(duration));
        if (duration > _remaining) _remaining = duration;
    }

    /// <summary>Encerra imediatamente a janela atual sem alterar o HP.</summary>
    public void Reset() => _remaining = TimeSpan.Zero;
}
