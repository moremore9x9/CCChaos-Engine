namespace CCChaos.Engine.Combat;

public enum AttackPhase
{
    Idle,
    Preparation,
    Active,
    Recovery,
}

/// <summary>Resultado de um avanço de tempo; a janela ativa é sinalizada no máximo uma vez por passo.</summary>
public readonly record struct AttackAdvance(AttackPhase Phase, bool ActiveWindowTouched, bool Completed);

/// <summary>
/// Linha de tempo de um golpe: preparação, janela ativa e recuperação. O tempo vem do
/// gameplay, nunca do calendário, do FPS ou de Draw. As janelas são semiabertas.
/// </summary>
public sealed class AttackTimeline
{
    private readonly long _preparationTicks;
    private readonly long _activeTicks;
    private readonly long _totalTicks;
    private long _elapsedTicks;

    public TimeSpan PreparationDuration { get; }
    public TimeSpan ActiveDuration { get; }
    public TimeSpan RecoveryDuration { get; }
    public TimeSpan TotalDuration { get; }
    public AttackPhase Phase { get; private set; } = AttackPhase.Idle;
    public TimeSpan Elapsed => TimeSpan.FromTicks(_elapsedTicks);
    public bool IsAttacking => Phase != AttackPhase.Idle;

    public TimeSpan PhaseDuration => Phase switch
    {
        AttackPhase.Preparation => PreparationDuration,
        AttackPhase.Active => ActiveDuration,
        AttackPhase.Recovery => RecoveryDuration,
        _ => TimeSpan.Zero,
    };

    public TimeSpan PhaseElapsed
    {
        get
        {
            long value = Phase switch
            {
                AttackPhase.Preparation => _elapsedTicks,
                AttackPhase.Active => _elapsedTicks - _preparationTicks,
                AttackPhase.Recovery => _elapsedTicks - _preparationTicks - _activeTicks,
                _ => 0,
            };
            return TimeSpan.FromTicks(Math.Clamp(value, 0, PhaseDuration.Ticks));
        }
    }

    public AttackTimeline(TimeSpan preparation, TimeSpan active, TimeSpan recovery)
    {
        if (preparation <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(preparation));
        if (active <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(active));
        if (recovery <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(recovery));
        _preparationTicks = preparation.Ticks;
        _activeTicks = active.Ticks;
        try
        {
            _totalTicks = checked(_preparationTicks + _activeTicks + recovery.Ticks);
        }
        catch (OverflowException)
        {
            throw new ArgumentOutOfRangeException(nameof(preparation), "A duração total do golpe excede TimeSpan.");
        }

        PreparationDuration = preparation;
        ActiveDuration = active;
        RecoveryDuration = recovery;
        TotalDuration = TimeSpan.FromTicks(_totalTicks);
    }

    /// <summary>Inicia apenas quando ocioso; um golpe em andamento não é reiniciado ou enfileirado.</summary>
    public bool Begin()
    {
        if (IsAttacking) return false;
        _elapsedTicks = 0;
        Phase = AttackPhase.Preparation;
        return true;
    }

    public AttackAdvance Advance(TimeSpan elapsed)
    {
        if (elapsed < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(elapsed));
        if (!IsAttacking) return new AttackAdvance(AttackPhase.Idle, false, false);

        long previous = _elapsedTicks;
        long remaining = _totalTicks - previous;
        long next = elapsed.Ticks >= remaining ? _totalTicks : previous + elapsed.Ticks;
        long activeStart = _preparationTicks;
        long activeEnd = checked(_preparationTicks + _activeTicks);
        bool touched = next >= activeStart && previous < activeEnd && next > previous;
        bool completed = next == _totalTicks && previous < _totalTicks;
        _elapsedTicks = next;
        Phase = PhaseAt(next);
        return new AttackAdvance(Phase, touched, completed);
    }

    public void Cancel()
    {
        _elapsedTicks = 0;
        Phase = AttackPhase.Idle;
    }

    private AttackPhase PhaseAt(long ticks)
    {
        if (ticks >= _totalTicks) return AttackPhase.Idle;
        if (ticks < _preparationTicks) return AttackPhase.Preparation;
        if (ticks < _preparationTicks + _activeTicks) return AttackPhase.Active;
        return AttackPhase.Recovery;
    }
}
