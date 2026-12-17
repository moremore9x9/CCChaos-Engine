using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using CCChaos.Game.Calendar;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>Compromisso declarado por uma entrada de agenda; a área de destino define o deslocamento real.</summary>
internal enum NpcCommitment
{
    Stay,
    Visit,
    Travel,
}

/// <summary>Entrada imutável de agenda. O horário é a partida, não a chegada.</summary>
internal sealed class NpcScheduleEntry
{
    public int MinutesFromDayStart { get; }
    public NpcCommitment Commitment { get; }
    public string AreaId { get; }
    public Point Tile { get; }
    public Point Facing { get; }

    public int Hour => GameCalendar.StartHour + MinutesFromDayStart / 60;
    public int Minute => MinutesFromDayStart % 60;
    public long DepartureTicks => MinutesFromDayStart * GameCalendar.TicksPerMinute;
    public string TimeLabel => string.Create(CultureInfo.InvariantCulture, $"{Hour:00}:{Minute:00}");

    internal NpcScheduleEntry(int minutesFromDayStart, NpcCommitment commitment, string areaId, Point tile,
        Point facing)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(minutesFromDayStart);
        if (minutesFromDayStart > GameCalendar.PlayableHours * 60)
            throw new ArgumentOutOfRangeException(nameof(minutesFromDayStart));
        ArgumentException.ThrowIfNullOrWhiteSpace(areaId);
        MinutesFromDayStart = minutesFromDayStart;
        Commitment = commitment;
        AreaId = areaId;
        Tile = tile;
        Facing = facing;
    }
}

/// <summary>Agenda resolvida para um dia: variante exata ou o default documentado.</summary>
internal sealed class NpcScheduleDay
{
    public string NpcId { get; }
    public string Key { get; }
    public bool IsVariant { get; }
    public IReadOnlyList<NpcScheduleEntry> Entries { get; }

    internal NpcScheduleDay(string npcId, string key, bool isVariant, NpcScheduleEntry[] entries)
    {
        NpcId = npcId;
        Key = key;
        IsVariant = isVariant;
        Entries = Array.AsReadOnly(entries);
    }
}

/// <summary>Seleção de agenda de um NPC para uma data; <see cref="UsedDefaultFallback"/> registra o fallback.</summary>
internal readonly record struct NpcScheduleSelection(NpcScheduleDay Day, bool UsedDefaultFallback);

/// <summary>Definições de agenda de um NPC: default obrigatório e variantes exatas de estação/dia.</summary>
internal sealed class NpcScheduleDefinition
{
    private readonly Dictionary<string, NpcScheduleDay> _variants;
    public string NpcId { get; }
    public NpcScheduleDay Default { get; }
    public IReadOnlyCollection<NpcScheduleDay> Variants => _variants.Values;

    internal NpcScheduleDefinition(string npcId, NpcScheduleDay defaultSchedule,
        Dictionary<string, NpcScheduleDay> variants)
    {
        NpcId = npcId;
        Default = defaultSchedule;
        _variants = variants;
    }

    /// <summary>
    /// Uma variante exata de estação/dia prevalece; sem ela, o default é usado sem erro.
    /// A seleção ignora o ano para manter a agenda recorrente.
    /// </summary>
    public NpcScheduleSelection Select(GameDate date)
    {
        string key = NpcScheduleCatalog.VariantKey(date.SeasonIndex, date.Day);
        return _variants.TryGetValue(key, out NpcScheduleDay? variant)
            ? new NpcScheduleSelection(variant, UsedDefaultFallback: false)
            : new NpcScheduleSelection(Default, UsedDefaultFallback: true);
    }
}

/// <summary>
/// Catálogo imutável de agendas autoradas em <c>Data/schedules.json</c>. O parser valida a forma
/// e os horários; referências de área, alvo e rota pertencem a <see cref="NpcScheduleValidator"/>.
/// </summary>
internal sealed class NpcScheduleCatalog
{
    private static readonly string[] SeasonNames = ["spring", "summer", "fall", "winter"];
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
    };

    private readonly Dictionary<string, NpcScheduleDefinition> _byNpcId;

    public IReadOnlyCollection<NpcScheduleDefinition> Definitions => _byNpcId.Values;

    private NpcScheduleCatalog(Dictionary<string, NpcScheduleDefinition> byNpcId)
    {
        _byNpcId = byNpcId;
    }

    public NpcScheduleDefinition Get(string npcId) => _byNpcId.TryGetValue(npcId, out NpcScheduleDefinition? definition)
        ? definition
        : throw new InvalidDataException($"Agenda do NPC '{npcId}' não definida em 'Data/schedules.json'.");

    public bool TryGet(string npcId, out NpcScheduleDefinition? definition) =>
        _byNpcId.TryGetValue(npcId, out definition);

    public static NpcScheduleCatalog Load()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Content", "Data", "schedules.json");
        try
        {
            using FileStream stream = File.OpenRead(path);
            return ReadDocument(stream);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new InvalidDataException($"Não foi possível ler as agendas em '{path}': {exception.Message}", exception);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"Agenda inválida em '{path}': {exception.Message}", exception);
        }
    }

    /// <summary>Lê e valida a forma do documento sem conhecer mapas ou assets.</summary>
    internal static NpcScheduleCatalog ReadDocument(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        Document document = JsonSerializer.Deserialize<Document>(stream, JsonOptions)
            ?? throw new JsonException("O documento de agendas está vazio.");
        ArgumentNullException.ThrowIfNull(document.Npcs);
        if (document.Npcs.Length == 0) throw new JsonException("O catálogo de agendas não pode ser vazio.");

        var definitions = new Dictionary<string, NpcScheduleDefinition>(StringComparer.Ordinal);
        for (int index = 0; index < document.Npcs.Length; index++)
        {
            NpcShape shape = document.Npcs[index] ?? throw new JsonException($"npcs[{index}] está nulo.");
            ArgumentException.ThrowIfNullOrWhiteSpace(shape.NpcId);
            if (!definitions.TryAdd(shape.NpcId, BuildDefinition(shape, index)))
                throw new JsonException($"Agenda repetida para o NPC '{shape.NpcId}'.");
        }

        return new NpcScheduleCatalog(definitions);
    }

    public static string VariantKey(int seasonIndex, int day)
    {
        if (seasonIndex < 0 || seasonIndex >= SeasonNames.Length)
            throw new ArgumentOutOfRangeException(nameof(seasonIndex));
        ArgumentOutOfRangeException.ThrowIfLessThan(day, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(day, GameCalendar.DaysPerSeason);
        return string.Create(CultureInfo.InvariantCulture, $"{SeasonNames[seasonIndex]}:{day}");
    }

    private static NpcScheduleDefinition BuildDefinition(NpcShape shape, int npcIndex)
    {
        if (shape.Default is null || shape.Default.Length == 0)
            throw new JsonException($"npcs[{npcIndex}].default deve conter ao menos uma entrada.");
        NpcScheduleDay defaultSchedule = BuildDay(shape.NpcId, "default", isVariant: false,
            shape.Default, $"npcs[{npcIndex}].default");

        var variants = new Dictionary<string, NpcScheduleDay>(StringComparer.Ordinal);
        if (shape.Variants is not null)
        {
            for (int index = 0; index < shape.Variants.Length; index++)
            {
                VariantShape variant = shape.Variants[index]
                    ?? throw new JsonException($"npcs[{npcIndex}].variants[{index}] está nulo.");
                int seasonIndex = Array.IndexOf(SeasonNames, variant.Season);
                if (seasonIndex < 0)
                    throw new JsonException(
                        $"npcs[{npcIndex}].variants[{index}].season deve ser spring, summer, fall ou winter.");
                if (variant.Day is < 1 or > GameCalendar.DaysPerSeason)
                    throw new JsonException(
                        $"npcs[{npcIndex}].variants[{index}].day deve estar entre 1 e {GameCalendar.DaysPerSeason}.");
                if (variant.Entries is null || variant.Entries.Length == 0)
                    throw new JsonException($"npcs[{npcIndex}].variants[{index}].entries não pode ser vazio.");
                string key = VariantKey(seasonIndex, variant.Day);
                string context = $"npcs[{npcIndex}].variants[{index}].entries";
                NpcScheduleDay day = BuildDay(shape.NpcId, key, isVariant: true, variant.Entries, context);
                if (!variants.TryAdd(key, day))
                    throw new JsonException($"Variante de agenda repetida: '{key}'.");
            }
        }

        return new NpcScheduleDefinition(shape.NpcId, defaultSchedule, variants);
    }

    private static NpcScheduleDay BuildDay(string npcId, string key, bool isVariant,
        EntryShape[] entries, string context)
    {
        var parsed = new NpcScheduleEntry[entries.Length];
        int previousMinutes = -1;
        for (int index = 0; index < entries.Length; index++)
        {
            EntryShape entry = entries[index] ?? throw new JsonException($"{context}[{index}] está nulo.");
            int minutes = ParseDeparture(entry.Time, $"{context}[{index}].time");
            if (minutes <= previousMinutes)
                throw new JsonException($"{context}[{index}].time deve ser estritamente crescente.");
            if (index == 0 && minutes != 0)
                throw new JsonException($"{context}[0].time deve ser 06:00 para definir a presença inicial.");
            if (minutes % GameCalendar.DisplayBlockMinutes != 0)
                throw new JsonException($"{context}[{index}].time deve avançar em blocos de 10 minutos.");
            NpcCommitment commitment = ParseCommitment(entry.Commitment, $"{context}[{index}].commitment");
            if (string.IsNullOrWhiteSpace(entry.AreaId))
                throw new JsonException($"{context}[{index}].areaId é obrigatório.");
            if (entry.TileX < 0 || entry.TileY < 0)
                throw new JsonException($"{context}[{index}] deve usar coordenadas de tile não negativas.");
            Point facing = ParseFacing(entry.Facing, $"{context}[{index}].facing");
            parsed[index] = new NpcScheduleEntry(minutes, commitment, entry.AreaId,
                new Point(entry.TileX, entry.TileY), facing);
            previousMinutes = minutes;
        }

        return new NpcScheduleDay(npcId, key, isVariant, parsed);
    }

    private static int ParseDeparture(string? text, string name)
    {
        if (text is null || text.Length != 5 || text[2] != ':'
            || !int.TryParse(text.AsSpan(0, 2), NumberStyles.None, CultureInfo.InvariantCulture, out int hour)
            || !int.TryParse(text.AsSpan(3, 2), NumberStyles.None, CultureInfo.InvariantCulture, out int minute))
        {
            throw new JsonException($"{name} deve usar o formato HH:MM.");
        }
        if (hour < GameCalendar.StartHour || hour > GameCalendar.CollapseHour
            || minute < 0 || minute >= 60 || (hour == GameCalendar.CollapseHour && minute != 0))
        {
            throw new JsonException($"{name} deve estar entre 06:00 e 26:00.");
        }
        return (hour - GameCalendar.StartHour) * 60 + minute;
    }

    private static NpcCommitment ParseCommitment(string? text, string name) => text switch
    {
        "stay" => NpcCommitment.Stay,
        "visit" => NpcCommitment.Visit,
        "travel" => NpcCommitment.Travel,
        _ => throw new JsonException($"{name} deve ser stay, visit ou travel."),
    };

    private static Point ParseFacing(string? text, string name) => text switch
    {
        "up" => new Point(0, -1),
        "down" => new Point(0, 1),
        "left" => new Point(-1, 0),
        "right" => new Point(1, 0),
        _ => throw new JsonException($"{name} deve ser up, down, left ou right."),
    };

    private sealed class Document
    {
        public required NpcShape[] Npcs { get; init; }
    }

    private sealed class NpcShape
    {
        public required string NpcId { get; init; }
        public required EntryShape[] Default { get; init; }
        public VariantShape[]? Variants { get; init; }
    }

    private sealed class VariantShape
    {
        public required string Season { get; init; }
        public required int Day { get; init; }
        public required EntryShape[] Entries { get; init; }
    }

    private sealed class EntryShape
    {
        public required string Time { get; init; }
        public required string Commitment { get; init; }
        public required string AreaId { get; init; }
        public required int TileX { get; init; }
        public required int TileY { get; init; }
        public required string Facing { get; init; }
    }
}
