using CCChaos.Game.Calendar;

namespace CCChaos.Game.Combat;

/// <summary>
/// Energia persistente do jogador. O valor pode ficar negativo durante o dia; a exaustão só é
/// limpa no sono e não se confunde com o valor atual (comer pode restaurar o movimento).
/// </summary>
internal sealed class PlayerEnergyState
{
    public const float StartingMaximumEnergy = 270f;
    public const float CollapseThreshold = -15f;
    public const float LowEnergyThreshold = 20f;
    public const float CriticalEnergyThreshold = 15f;
    public const float ExhaustedMovementMultiplier = 0.5f;
    public const float ExhaustedToolDurationMultiplier = 1.5f;

    private static readonly long MidnightTicks = 18 * TimeSpan.TicksPerHour;
    private static readonly long LatestPenaltyTicks = 20 * TimeSpan.TicksPerHour;
    private static readonly long TenMinutesTicks = 10 * TimeSpan.TicksPerMinute;

    public float CurrentEnergy { get; private set; } = StartingMaximumEnergy;
    public float MaximumEnergy { get; private set; } = StartingMaximumEnergy;
    public bool IsExhausted { get; private set; }

    public PlayerEnergyState()
    {
    }

    public float FillRatio => MaximumEnergy <= 0 ? 0 : Math.Clamp(CurrentEnergy / MaximumEnergy, 0, 1);

    /// <summary>Movimento é restaurado quando a energia volta acima de zero; a exaustão continua.</summary>
    public float MovementSpeedMultiplier => CurrentEnergy <= 0 ? ExhaustedMovementMultiplier : 1f;

    /// <summary>Ferramentas permanecem lentas enquanto a exaustão do dia não for limpa pelo sono.</summary>
    public float ToolDurationMultiplier => IsExhausted ? ExhaustedToolDurationMultiplier : 1f;

    public bool IsCollapsed => CurrentEnergy <= CollapseThreshold;
    public bool IsLow => CurrentEnergy < LowEnergyThreshold;
    public bool IsCritical => CurrentEnergy < CriticalEnergyThreshold;

    /// <summary>Debita uma vez no impacto. O valor pode cruzar zero e chegar ao limiar de colapso.</summary>
    public void Spend(float amount)
    {
        if (!float.IsFinite(amount) || amount < 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "O custo de energia deve ser finito e não negativo.");
        if (amount == 0) return;
        CurrentEnergy -= amount;
        if (CurrentEnergy <= 0) IsExhausted = true;
    }

    /// <summary>Restaura energia sem limpar a exaustão; o excedente é descartado no máximo.</summary>
    public void Restore(float amount)
    {
        if (!float.IsFinite(amount) || amount < 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "A restauração deve ser finita e não negativa.");
        CurrentEnergy = Math.Min(MaximumEnergy, CurrentEnergy + amount);
    }

    /// <summary>Restaura o estado validado de um save; usado somente após validação do candidato.</summary>
    public void RestoreState(float current, float maximum, bool exhausted)
    {
        ValidateState(current, maximum, exhausted);
        CurrentEnergy = current;
        MaximumEnergy = maximum;
        IsExhausted = exhausted;
    }

    /// <summary>Publica o novo dia atomicamente depois da gravação e da publicação da cena.</summary>
    public void ApplyNewDay(float energy)
    {
        if (!float.IsFinite(energy) || energy < 1 || energy > MaximumEnergy)
            throw new InvalidDataException("A energia do novo dia está fora do intervalo válido.");
        CurrentEnergy = energy;
        IsExhausted = false;
    }

    /// <summary>
    /// Calcula a energia do despertar. O horário usa o relógio canônico do dia (06:00–26:00);
    /// a penalidade por exaustão é aditiva à penalidade por dormir tarde.
    /// </summary>
    public static float CalculateWakeEnergy(float current, float maximum, bool exhausted, long worldTicks)
    {
        ValidateState(current, maximum, exhausted);
        long intoDay = GameCalendar.TicksIntoDay(worldTicks);
        double penalty = 0;
        if (intoDay >= LatestPenaltyTicks)
        {
            penalty = 0.5;
        }
        else if (intoDay > MidnightTicks)
        {
            long afterMidnight = intoDay - MidnightTicks;
            long minutes = afterMidnight / TimeSpan.TicksPerMinute;
            if (minutes <= 50)
            {
                long steps = (afterMidnight + TenMinutesTicks - 1) / TenMinutesTicks;
                penalty = steps * 0.025;
            }
            else if (minutes < 60)
            {
                penalty = 0.125;
            }
            else if (minutes == 60)
            {
                penalty = 0.25;
            }
            else
            {
                long steps = (afterMidnight - TimeSpan.TicksPerHour + TenMinutesTicks - 1)
                    / TenMinutesTicks;
                penalty = 0.25 + steps * 0.025;
            }
        }

        if (exhausted) penalty += 0.5;
        double multiplier = Math.Max(0, 1 - penalty);
        float calculated = (float)(maximum * multiplier);
        // Fora da exaustão, Stardew nunca reduz a energia atual ao dormir; a exaustão permite
        // que a penalidade noturna seja aplicada mesmo quando o valor calculado é menor.
        if (!exhausted && calculated < current) calculated = current;
        return Math.Clamp(calculated, 1, maximum);
    }

    public static void ValidateState(float current, float maximum, bool exhausted)
    {
        if (!float.IsFinite(current) || !float.IsFinite(maximum)
            || maximum <= 0 || maximum > 10_000
            || current > maximum
            || (current <= 0 && !exhausted))
        {
            throw new InvalidDataException("Estado de energia do jogador inválido.");
        }
    }
}
