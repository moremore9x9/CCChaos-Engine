using CCChaos.Engine.Simulation;
using CCChaos.Game.Farming;

namespace CCChaos.Game.Calendar;

/// <summary>
/// Plano imutável para encerrar o dia corrente. O despertar ocorre sempre no início do dia
/// seguinte (06:00), e eventos devidos antes dele são descartados sem executar callbacks.
/// </summary>
internal readonly record struct DayTransitionPlan(
    long WakeWorldTicks,
    long DiscardThroughTicks,
    long FarmingDay)
{
    public static DayTransitionPlan Create(long worldTicks)
    {
        long wake = GameCalendar.NextDayStart(worldTicks);
        return new DayTransitionPlan(wake, wake - 1, wake / GameCalendar.DayLengthTicks);
    }

    /// <summary>Novo estado do relógio no despertar; o resto racional pertence ao instante encerrado.</summary>
    public SimulationClockState CreateClockState(SimulationClockState current) =>
        current with { WorldTicks = WakeWorldTicks, RateRemainder = 0 };

    /// <summary>
    /// Prepara a agricultura noturna sobre uma cópia restaurada. A sessão ativa permanece intocada
    /// até o save candidato ser publicado; repetir a preparação a partir da mesma origem é idempotente.
    /// </summary>
    public FarmingSession PrepareFarming(FarmingSession live,
        Func<string, AreaClimate>? areaClimate = null)
    {
        ArgumentNullException.ThrowIfNull(live);
        FarmingSession candidate = FarmingSession.Restore(live.State.CaptureState(), live.Items,
            live.Crops, live.Farmland, live.Messages);
        candidate.AdvanceToDay(FarmingDay, areaClimate);
        return candidate;
    }
}

/// <summary>Decide quando uma transição de dia é devida e produz o plano correspondente.</summary>
internal static class DayTransitionPlanner
{
    /// <summary>Sono voluntário é permitido em qualquer instante jogável do dia ativo.</summary>
    public static bool CanSleep(long worldTicks) => GameCalendar.IsPlayable(worldTicks);

    public static bool RequiresCollapse(long worldTicks) => GameCalendar.RequiresCollapse(worldTicks);

    /// <summary>Planeja o despertar; rejeita instantes já não jogáveis para o sono voluntário.</summary>
    public static DayTransitionPlan PlanSleep(long worldTicks)
    {
        if (!CanSleep(worldTicks))
            throw new ArgumentOutOfRangeException(nameof(worldTicks), "O sono voluntário exige um horário jogável.");
        return DayTransitionPlan.Create(worldTicks);
    }

    /// <summary>Planeja o colapso; o horário pode ter ultrapassado 26:00 por um update.</summary>
    public static DayTransitionPlan PlanCollapse(long worldTicks)
    {
        if (!RequiresCollapse(worldTicks))
            throw new ArgumentOutOfRangeException(nameof(worldTicks), "O colapso só é devido a partir de 26:00.");
        return DayTransitionPlan.Create(worldTicks);
    }

    /// <summary>Colapso por exaustão pode encerrar o dia antes do limite de 26:00.</summary>
    public static DayTransitionPlan PlanEnergyCollapse(long worldTicks)
    {
        if (!CanSleep(worldTicks))
            throw new ArgumentOutOfRangeException(nameof(worldTicks), "O colapso por energia exige um dia jogável.");
        return DayTransitionPlan.Create(worldTicks);
    }
}
