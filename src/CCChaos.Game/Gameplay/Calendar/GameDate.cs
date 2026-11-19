namespace CCChaos.Game.Calendar;

/// <summary>
/// Data de jogo derivada de um índice de dia absoluto iniciado em zero. Não conhece relógio,
/// cena ou assets; a conversão usa exclusivamente a aritmética de <see cref="GameCalendar"/>.
/// </summary>
internal readonly record struct GameDate
{
    public int Year { get; }
    public int SeasonIndex { get; }
    public int Day { get; }

    public GameDate(int year, int seasonIndex, int day)
    {
        if (year < 1) throw new ArgumentOutOfRangeException(nameof(year));
        if (seasonIndex < 0 || seasonIndex >= GameCalendar.SeasonsPerYear)
            throw new ArgumentOutOfRangeException(nameof(seasonIndex));
        if (day < 1 || day > GameCalendar.DaysPerSeason)
            throw new ArgumentOutOfRangeException(nameof(day));
        Year = year;
        SeasonIndex = seasonIndex;
        Day = day;
    }

    public static GameDate FromDayIndex(long dayIndex)
    {
        if (dayIndex < 0) throw new ArgumentOutOfRangeException(nameof(dayIndex));
        long absolute = dayIndex % GameCalendar.DaysPerYear;
        return new GameDate(
            checked((int)(dayIndex / GameCalendar.DaysPerYear) + 1),
            (int)(absolute / GameCalendar.DaysPerSeason),
            (int)(absolute % GameCalendar.DaysPerSeason) + 1);
    }

    public long ToDayIndex() => checked(
        ((long)Year - 1) * GameCalendar.DaysPerYear
        + SeasonIndex * GameCalendar.DaysPerSeason
        + Day - 1);

    /// <summary>Formata usando os nomes de estação autorados; o formato não pode conter linhas.</summary>
    public string Format(string[] seasonNames, string format)
    {
        ArgumentNullException.ThrowIfNull(seasonNames);
        ArgumentException.ThrowIfNullOrWhiteSpace(format);
        if (seasonNames.Length != GameCalendar.SeasonsPerYear
            || Array.Exists(seasonNames, string.IsNullOrWhiteSpace))
            throw new ArgumentException("São necessários quatro nomes de estação válidos.", nameof(seasonNames));
        return string.Format(System.Globalization.CultureInfo.InvariantCulture, format,
            seasonNames[SeasonIndex], Day, Year);
    }
}
