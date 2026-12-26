namespace CCChaos.Engine.Simulation;

/// <summary>Estado serializável de um acumulador de passos fixos.</summary>
public readonly record struct FixedStepState(long AccumulatorTicks, long TotalSteps);

/// <summary>
/// Acumulador determinístico de passos fixos. O tempo real entra por <see cref="Advance"/> e
/// produz uma quantidade inteira de passos; o resto é preservado para o próximo update, de modo
/// que a simulação não depende da taxa de quadros nem de arredondamentos flutuantes.
/// </summary>
public sealed class FixedStepTimeline
{
    public long StepTicks { get; }
    public long AccumulatorTicks { get; private set; }
    public long TotalSteps { get; private set; }

    public FixedStepTimeline(long stepTicks)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stepTicks);
        StepTicks = stepTicks;
    }

    /// <summary>Avança o tempo e devolve quantos passos fixos completos devem ser simulados.</summary>
    public int Advance(TimeSpan elapsed)
    {
        if (elapsed < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(elapsed), "O tempo decorrido não pode ser negativo.");
        Int128 total = (Int128)AccumulatorTicks + elapsed.Ticks;
        long steps = (long)(total / StepTicks);
        AccumulatorTicks = (long)(total % StepTicks);
        TotalSteps = checked(TotalSteps + steps);
        return checked((int)Math.Min(steps, int.MaxValue));
    }

    public FixedStepState CaptureState() => new(AccumulatorTicks, TotalSteps);

    public void RestoreState(FixedStepState state)
    {
        if (state.AccumulatorTicks < 0 || state.AccumulatorTicks >= StepTicks)
            throw new ArgumentOutOfRangeException(nameof(state), "O acumulador está fora do intervalo válido.");
        if (state.TotalSteps < 0)
            throw new ArgumentOutOfRangeException(nameof(state), "O total de passos não pode ser negativo.");
        AccumulatorTicks = state.AccumulatorTicks;
        TotalSteps = state.TotalSteps;
    }

    public void Reset()
    {
        AccumulatorTicks = 0;
        TotalSteps = 0;
    }
}
