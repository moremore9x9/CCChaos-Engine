using System.Text.Json.Serialization;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;

namespace CCChaos.Game.Calendar;

[JsonConverter(typeof(JsonStringEnumConverter<WeatherKind>))]
internal enum WeatherKind { Sunny, Rain, Wind, Storm, Snow }

internal enum AreaClimate { Indoor, Outdoor, Protected }

/// <summary>Snapshot canônico com sequência estável e exceção explícita para o dia de migração.</summary>
internal sealed record ValleyWeather
{
    public const int PreviousVersion = 1;
    public const int CurrentVersion = 2;
    private const uint LegacySeed = 0x556AEDC1;
    public required int Version { get; init; }
    public required uint Seed { get; init; }
    public required long Day { get; init; }
    public required WeatherKind Today { get; init; }
    public required WeatherKind Tomorrow { get; init; }
    public bool LegacyToday { get; init; }
    /// <summary>Indica que o valor foi escolhido pelo Developer Tools, não pelo forecast determinístico.</summary>
    public bool TodayOverridden { get; init; }
    public bool TomorrowOverridden { get; init; }
    /// <summary>Falso somente para um override do clima de hoje, cujos efeitos não são retroativos.</summary>
    public bool TodayEffectsApplied { get; init; } = true;
    [JsonIgnore] public bool IsRainy => Today is WeatherKind.Rain or WeatherKind.Storm;

    public static ValleyWeather Create(uint seed, long day = 0) => new()
    {
        Version = CurrentVersion, Seed = seed, Day = day,
        Today = Forecast(seed, day), Tomorrow = Forecast(seed, day + 1),
    };

    public static ValleyWeather FromLegacy(long day) =>
        Create(LegacySeed, day) with { Today = WeatherKind.Sunny, LegacyToday = true };

    public ValleyWeather NextDay(long nextDay)
    {
        if (nextDay != Day + 1) throw new InvalidDataException("O clima precisa avançar um dia por vez.");
        return Create(Seed, nextDay) with
        {
            Today = Tomorrow,
            TodayOverridden = TomorrowOverridden,
            TodayEffectsApplied = true,
        };
    }

    public ValleyWeather OverrideToday(WeatherKind weather) => this with
    {
        Version = CurrentVersion,
        Today = weather,
        LegacyToday = false,
        TodayOverridden = true,
        TodayEffectsApplied = false,
    };

    public ValleyWeather OverrideTomorrow(WeatherKind weather) => this with
    {
        Version = CurrentVersion,
        Tomorrow = weather,
        TomorrowOverridden = true,
    };

    public void Validate(long day)
    {
        if (Version is not (PreviousVersion or CurrentVersion) || Day != day || Day < 0 || Seed == 0
            || (Version == PreviousVersion && (TodayOverridden || TomorrowOverridden || !TodayEffectsApplied))
            || !Enum.IsDefined(Today) || !Enum.IsDefined(Tomorrow)
            || (!TomorrowOverridden && Tomorrow != Forecast(Seed, Day + 1))
            || (LegacyToday && (TodayOverridden || Seed != LegacySeed || Today != WeatherKind.Sunny))
            || (!LegacyToday && !TodayOverridden && Today != Forecast(Seed, Day))
            || (!TodayEffectsApplied && !TodayOverridden))
            throw new InvalidDataException("O dia, seed ou previsão do clima salvo é incoerente.");
    }

    public static WeatherKind Forecast(uint seed, long day)
    {
        // Mistura inteira SplitMix64 com domínio próprio, independente do RNG cosmético.
        ulong bits = unchecked(((ulong)seed << 32) ^ (ulong)day ^ 0xC42237DFC5F11389UL);
        bits = unchecked((bits ^ (bits >> 30)) * 0xBF58476D1CE4E5B9UL);
        bits = unchecked((bits ^ (bits >> 27)) * 0x94D049BB133111EBUL);
        bits ^= bits >> 31;
        return Resolve(GameDate.FromDayIndex(day), (bits >> 11) * (1.0 / (1UL << 53)));
    }

    public static WeatherKind Resolve(GameDate date, double sample)
    {
        if (!(sample >= 0 && sample < 1)) throw new ArgumentOutOfRangeException(nameof(sample));
        if (date.Day == 1) return WeatherKind.Sunny;
        if (date.Year == 1 && date.SeasonIndex == 0)
        {
            if (date.Day == 3) return WeatherKind.Rain;
            if (date.Day is 2 or 4 or 5) return WeatherKind.Sunny;
        }
        if (date.SeasonIndex == 1 && date.Day is 13 or 26) return WeatherKind.Storm;
        if (date.SeasonIndex == 3) return sample < 0.63 ? WeatherKind.Snow : WeatherKind.Sunny;

        double precipitation = date.SeasonIndex == 1 ? (120 + 3 * date.Day) / 1000.0 : 0.183;
        double storm = date.SeasonIndex == 1 ? .85 : date.SeasonIndex == 0 && date.Year == 1 ? 0 : .25;
        if (sample < precipitation)
            return sample < precipitation * storm ? WeatherKind.Storm : WeatherKind.Rain;
        double wind = date.SeasonIndex switch { 0 => .2, 2 => .6, _ => 0 };
        return sample < precipitation + (1 - precipitation) * wind ? WeatherKind.Wind : WeatherKind.Sunny;
    }

    public static string Label(WeatherKind kind) => kind switch
    {
        WeatherKind.Rain => "Chuva",
        WeatherKind.Wind => "Vento",
        WeatherKind.Storm => "Tempestade",
        WeatherKind.Snow => "Neve",
        _ => "Sol",
    };

    public void ValidateSoil(FarmingStateSaveData? farming, IReadOnlyList<MapAssets.Definition> maps)
    {
        if (farming is null) return;
        if (farming.LastProcessedDay != Day)
            throw new InvalidDataException("O solo e o clima precisam estar no mesmo dia.");
        if (!IsRainy || (TodayOverridden && !TodayEffectsApplied)) return;
        FarmAreaSaveData[] areas = farming.Areas ?? [];
        if (areas.Length > FarmingSaveLimits.MaximumAreas)
            throw new InvalidDataException("O save chuvoso excede o limite de áreas agrícolas.");
        int tiles = 0;
        foreach (FarmAreaSaveData? area in areas)
        {
            if (area?.Tiles is null || area.Tiles.Length > FarmingSaveLimits.MaximumTiles - tiles)
                throw new InvalidDataException("O save chuvoso contém área agrícola inválida ou excede o limite de solos.");
            tiles += area.Tiles.Length;
            bool outdoor = false;
            foreach (MapAssets.Definition map in maps)
                if (map.Id == area.AreaId) { outdoor = map.Climate == AreaClimate.Outdoor; break; }
            if (outdoor && area.Tiles.Any(tile => tile is null || tile.IsTilled && !tile.IsWatered))
                throw new InvalidDataException("Um save chuvoso contém solo arado externo sem umidade.");
        }
    }

    public static Color Ambient(AreaClimate area, long worldTicks, WeatherKind weather, out float lights,
        int? seasonOverride = null)
    {
        if (area != AreaClimate.Outdoor)
        {
            lights = area == AreaClimate.Indoor ? .48f : .30f;
            return area == AreaClimate.Indoor ? new Color(217, 198, 186) : new Color(192, 205, 231);
        }
        float hour = 6 + (float)(GameCalendar.TicksIntoDay(worldTicks) / (double)TimeSpan.TicksPerHour);
        int season = seasonOverride ?? GameDate.FromDayIndex(GameCalendar.DayIndex(worldTicks)).SeasonIndex;
        if (season is < 0 or >= GameCalendar.SeasonsPerYear)
            throw new ArgumentOutOfRangeException(nameof(seasonOverride));
        float night = season switch { 2 => 19, 3 => 18, _ => 20 };
        Color daylight = new(255, 251, 235);
        Color dusk = new(225, 165, 143);
        Color nightColor = new(84, 107, 164);
        Color color;
        if (hour < 8)
        {
            lights = 1 - MathHelper.SmoothStep(0, 1, (hour - 6) / 2);
            color = Color.Lerp(daylight, new Color(161, 143, 168), lights);
        }
        else if (hour >= night - 2)
        {
            float progress = Math.Clamp((hour - (night - 2)) / 2, 0, 1);
            lights = MathHelper.SmoothStep(0, 1, progress);
            color = progress < .45f
                ? Color.Lerp(daylight, dusk, MathHelper.SmoothStep(0, 1, progress / .45f))
                : Color.Lerp(dusk, nightColor, MathHelper.SmoothStep(0, 1, (progress - .45f) / .55f));
        }
        else { lights = 0; color = daylight; }
        return weather is WeatherKind.Rain or WeatherKind.Storm
            ? new Color(color.R * 78 / 100, color.G * 83 / 100, color.B * 91 / 100)
            : color;
    }
}
