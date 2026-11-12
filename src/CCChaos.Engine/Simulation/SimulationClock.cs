namespace CCChaos.Engine.Simulation;

/// <summary>Snapshot serializável do tempo simulado e do resto da conversão racional.</summary>
public readonly record struct SimulationClockState(
    long WorldTicks,
    long RateRemainder,
    long RateNumerator,
    long RateDenominator);

/// <summary>
/// Clock monotônico de sessão. O tempo é medido em ticks de 100 ns; a taxa é uma razão
/// entre ticks simulados e ticks recebidos, preservando o resto entre atualizações.
/// </summary>
public sealed class SimulationClock
{
    private long _rateRemainder;

    public long WorldTicks { get; private set; }
    public long RateNumerator { get; }
    public long RateDenominator { get; }
    public bool IsPaused { get; private set; }

    public SimulationClock(long rateNumerator = 1, long rateDenominator = 1)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rateNumerator);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rateDenominator);
        RateNumerator = rateNumerator;
        RateDenominator = rateDenominator;
    }

    public void Pause() => IsPaused = true;

    public void Resume() => IsPaused = false;

    /// <summary>
    /// Avança pelo elapsed recebido do update. Retorna os ticks simulados adicionados;
    /// entradas negativas e overflow são rejeitados sem alterar o estado.
    /// </summary>
    public long Advance(TimeSpan elapsed)
    {
        if (elapsed < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(elapsed), "O tempo decorrido não pode ser negativo.");
        if (IsPaused || elapsed == TimeSpan.Zero) return 0;

        Int128 scaledTicks = (Int128)elapsed.Ticks * RateNumerator + _rateRemainder;
        Int128 advancedTicks = scaledTicks / RateDenominator;
        Int128 nextWorldTicks = WorldTicks + advancedTicks;
        if (nextWorldTicks > long.MaxValue)
            throw new OverflowException("O tempo simulado excedeu o limite de ticks.");

        WorldTicks = (long)nextWorldTicks;
        _rateRemainder = (long)(scaledTicks % RateDenominator);
        return (long)advancedTicks;
    }

    public SimulationClockState CaptureState() =>
        new(WorldTicks, _rateRemainder, RateNumerator, RateDenominator);

    /// <summary>Valida um snapshot sem alterar o estado atual do clock.</summary>
    public void ValidateState(SimulationClockState state)
    {
        if (state.WorldTicks < 0)
            throw new ArgumentOutOfRangeException(nameof(state), "O tempo simulado salvo não pode ser negativo.");
        if (state.RateNumerator != RateNumerator || state.RateDenominator != RateDenominator)
            throw new ArgumentException("A taxa do snapshot não corresponde à taxa deste clock.", nameof(state));
        if (state.RateRemainder < 0 || state.RateRemainder >= RateDenominator)
            throw new ArgumentOutOfRangeException(nameof(state), "O resto da conversão está fora do intervalo válido.");
    }

    /// <summary>Restaura somente snapshots compatíveis com esta taxa e sem dados temporais inválidos.</summary>
    public void RestoreState(SimulationClockState state)
    {
        ValidateState(state);
        WorldTicks = state.WorldTicks;
        _rateRemainder = state.RateRemainder;
    }
}
