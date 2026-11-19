namespace CCChaos.Game.Farming;

/// <summary>
/// Aritmética pura de dias baseada em ticks simulados. O limite de dia é sempre um
/// múltiplo inteiro de dayLengthWorldTicks, começando em zero.
/// </summary>
internal static class FarmingCalendar
{
    public static long DayIndex(long worldTicks, long dayLengthWorldTicks)
    {
        Validate(worldTicks, dayLengthWorldTicks);
        return worldTicks / dayLengthWorldTicks;
    }

    public static long TicksIntoDay(long worldTicks, long dayLengthWorldTicks)
    {
        Validate(worldTicks, dayLengthWorldTicks);
        return worldTicks % dayLengthWorldTicks;
    }

    /// <summary>Próximo múltiplo estritamente maior; rejeita overflow em vez de retroceder.</summary>
    public static long NextDayBoundary(long worldTicks, long dayLengthWorldTicks)
    {
        Validate(worldTicks, dayLengthWorldTicks);
        long nextDay = checked(worldTicks / dayLengthWorldTicks + 1);
        return checked(nextDay * dayLengthWorldTicks);
    }

    public static long DayStart(long dayIndex, long dayLengthWorldTicks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(dayIndex);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(dayLengthWorldTicks);
        return checked(dayIndex * dayLengthWorldTicks);
    }

    private static void Validate(long worldTicks, long dayLengthWorldTicks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(worldTicks);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(dayLengthWorldTicks);
    }
}
