using System.Globalization;

namespace CCChaos.Game.Calendar;

/// <summary>
/// Calendário autoritativo da demo. O tempo absoluto continua sendo <c>SimulationClock.WorldTicks</c>:
/// zero representa a Primavera, dia 1, ano 1, às 06:00. O dia ativo dura 20 horas simuladas
/// (06:00–26:00); o limite seguinte ocorre 24 horas depois do início do dia.
/// </summary>
internal static class GameCalendar
{
    public const int DaysPerSeason = 28;
    public const int SeasonsPerYear = 4;
    public const int DaysPerYear = DaysPerSeason * SeasonsPerYear;
    public const int StartHour = 6;
    public const int PlayableHours = 20;
    public const int CollapseHour = StartHour + PlayableHours;
    public const int DisplayBlockMinutes = 10;
    public const int DisplayBlocksPerDay = PlayableHours * 60 / DisplayBlockMinutes + 1;

    public const long TicksPerMinute = TimeSpan.TicksPerMinute;
    public const long PlayableTicks = PlayableHours * TimeSpan.TicksPerHour;
    public const long DayLengthTicks = 24 * TimeSpan.TicksPerHour;

    private static readonly string[] BlockTexts = CreateBlockTexts();

    public static string DisplayBlockText(int index) => BlockTexts[index];

    private static string[] CreateBlockTexts()
    {
        var texts = new string[DisplayBlocksPerDay];
        for (int index = 0; index < texts.Length; index++)
            texts[index] = FormatTime(index * DisplayBlockMinutes * TicksPerMinute);
        return texts;
    }

    public static long DayIndex(long worldTicks)
    {
        if (worldTicks < 0) throw new ArgumentOutOfRangeException(nameof(worldTicks));
        return worldTicks / DayLengthTicks;
    }

    public static long TicksIntoDay(long worldTicks)
    {
        if (worldTicks < 0) throw new ArgumentOutOfRangeException(nameof(worldTicks));
        return worldTicks % DayLengthTicks;
    }

    public static long DayStart(long worldTicks) => checked(DayIndex(worldTicks) * DayLengthTicks);

    /// <summary>Próximo início de dia; sempre estritamente maior que o tick informado.</summary>
    public static long NextDayStart(long worldTicks) => checked(DayStart(worldTicks) + DayLengthTicks);

    public static bool IsPlayable(long worldTicks) => TicksIntoDay(worldTicks) < PlayableTicks;

    /// <summary>Verdadeiro no instante 26:00 e em qualquer instante posterior dentro do mesmo dia.</summary>
    public static bool RequiresCollapse(long worldTicks) => TicksIntoDay(worldTicks) >= PlayableTicks;

    /// <summary>Último instante jogável antes do colapso, usado na migração de saves legados.</summary>
    public static long LastPlayableTick(long worldTicks) => checked(DayStart(worldTicks) + PlayableTicks - 1);

    /// <summary>Preserva o dia e limita o horário ao último instante jogável; idempotente.</summary>
    public static long ClampToPlayable(long worldTicks) =>
        IsPlayable(worldTicks) ? worldTicks : LastPlayableTick(worldTicks);

    /// <summary>Hora e minuto exibidos, quantizados em blocos de dez minutos e limitados a 26:00.</summary>
    public static (int Hour, int Minute) DisplayTime(long worldTicks)
    {
        long intraday = Math.Min(TicksIntoDay(worldTicks), PlayableTicks);
        long block = intraday / TicksPerMinute / DisplayBlockMinutes;
        long minutes = block * DisplayBlockMinutes;
        return ((int)(StartHour + minutes / 60), (int)(minutes % 60));
    }

    /// <summary>Índice estável do bloco exibido; muda no máximo uma vez a cada dez minutos de jogo.</summary>
    public static long DisplayBlockIndex(long worldTicks)
    {
        long intraday = Math.Min(TicksIntoDay(worldTicks), PlayableTicks);
        return DayIndex(worldTicks) * DisplayBlocksPerDay
            + intraday / TicksPerMinute / DisplayBlockMinutes;
    }

    public static string FormatTime(long worldTicks)
    {
        (int hour, int minute) = DisplayTime(worldTicks);
        return FormattableString.Invariant($"{hour:00}:{minute:00}");
    }

    public static string FormatDate(long worldTicks, string[] seasonNames, string format) =>
        GameDate.FromDayIndex(DayIndex(worldTicks)).Format(seasonNames, format);

    /// <summary>Formata a data e o horário exibidos para o cabeçalho.</summary>
    public static string Format(long worldTicks, string[] seasonNames, string dateFormat, string calendarFormat)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(calendarFormat);
        string date = FormatDate(worldTicks, seasonNames, dateFormat);
        return string.Format(CultureInfo.InvariantCulture, calendarFormat, date, FormatTime(worldTicks));
    }
}
