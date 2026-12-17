using System.Text.Json;
using System.Text.Json.Serialization;

namespace CCChaos.Game.Farming;

/// <summary>
/// Definição imutável de um cultivo. DaysInPhase descreve quantos dias regados cada fase
/// exige; a última fase é a fase madura. RegrowDays, quando presente, torna a colheita repetível.
/// </summary>
internal sealed class CropDefinition
{
    private readonly int[] _daysInPhase;
    private readonly int[] _atlasFrames;
    private readonly IReadOnlyList<int> _daysInPhaseView;
    private readonly IReadOnlyList<int> _atlasFramesView;

    public string Id { get; }
    public string DisplayName { get; }
    public string SeedItemId { get; }
    public string ProduceItemId { get; }
    public int? RegrowDays { get; }
    public int? RegrowAtlasFrame { get; }
    public int TotalGrowthDays { get; }
    public int SeasonMask { get; }

    public IReadOnlyList<int> DaysInPhase => _daysInPhaseView;
    public IReadOnlyList<int> AtlasFrames => _atlasFramesView;
    public int MaturePhase => _daysInPhase.Length - 1;
    public bool Regrows => RegrowDays is not null;

    /// <summary>Verdadeiro quando a cultura sobrevive e cresce na estação informada (0..3).</summary>
    public bool GrowsInSeason(int seasonIndex) =>
        seasonIndex is >= 0 and < 4 && (SeasonMask & (1 << seasonIndex)) != 0;

    internal CropDefinition(string id, string displayName, string seedItemId, string produceItemId,
        int[] daysInPhase, int[] atlasFrames, int? regrowDays, int? regrowAtlasFrame, int totalGrowthDays,
        int seasonMask = 0b1111)
    {
        Id = id;
        DisplayName = displayName;
        SeedItemId = seedItemId;
        ProduceItemId = produceItemId;
        _daysInPhase = daysInPhase;
        _atlasFrames = atlasFrames;
        _daysInPhaseView = Array.AsReadOnly(_daysInPhase);
        _atlasFramesView = Array.AsReadOnly(_atlasFrames);
        RegrowDays = regrowDays;
        RegrowAtlasFrame = regrowAtlasFrame;
        TotalGrowthDays = totalGrowthDays;
        SeasonMask = seasonMask;
    }
}

/// <summary>Catálogo de cultivos lido de Data/crops.json.</summary>
internal sealed class CropCatalog
{
    public const int MaximumCrops = 32;
    public const int MaximumPhases = 8;
    public const int MaximumDaysPerPhase = 365;
    public const int MaximumTotalGrowthDays = 3650;
    public const int MaximumDisplayNameLength = 80;

    private readonly Dictionary<string, CropDefinition> _byId;
    private readonly IReadOnlyList<CropDefinition> _crops;

    public IReadOnlyList<CropDefinition> Crops => _crops;

    private CropCatalog(CropDefinition[] crops)
    {
        _crops = Array.AsReadOnly(crops);
        _byId = new Dictionary<string, CropDefinition>(StringComparer.Ordinal);
        foreach (CropDefinition crop in crops) _byId.Add(crop.Id, crop);
    }

    public CropDefinition Get(string id) => _byId.TryGetValue(id, out CropDefinition? crop) ? crop
        : throw new InvalidDataException($"Cultivo não definido: '{id}'.");

    public bool TryGet(string id, out CropDefinition? crop) => _byId.TryGetValue(id, out crop);

    internal static CropCatalog ReadDocument(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        };
        CropDocument document = JsonSerializer.Deserialize<CropDocument>(stream, options)
            ?? throw new JsonException("O catálogo de cultivos está vazio.");
        ArgumentNullException.ThrowIfNull(document.Crops);
        if (document.Crops.Length is 0 or > MaximumCrops)
            throw new JsonException($"O catálogo deve conter entre 1 e {MaximumCrops} cultivos.");

        var crops = new CropDefinition[document.Crops.Length];
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (int index = 0; index < document.Crops.Length; index++)
        {
            CropEntry entry = document.Crops[index] ?? throw new JsonException($"Cultivo nulo no índice {index}.");
            string location = $"crops[{index}]";
            if (!FarmingIdentifier.IsValid(entry.Id))
                throw new JsonException($"{location}: id inválido ou repetido: '{entry.Id}'.");
            if (!ids.Add(entry.Id!))
                throw new JsonException($"ID de cultivo repetido: '{entry.Id}'.");
            if (string.IsNullOrWhiteSpace(entry.DisplayName) || entry.DisplayName.Length > MaximumDisplayNameLength)
                throw new JsonException($"O cultivo '{entry.Id}' precisa de displayName não vazio e com no máximo {MaximumDisplayNameLength} caracteres.");
            if (!FarmingIdentifier.IsValid(entry.SeedItemId) || !FarmingIdentifier.IsValid(entry.ProduceItemId))
                throw new JsonException($"O cultivo '{entry.Id}' precisa de seedItemId e produceItemId válidos.");
            if (entry.SeedItemId == entry.ProduceItemId)
                throw new JsonException($"O cultivo '{entry.Id}' não pode usar o mesmo item como semente e produto.");

            ArgumentNullException.ThrowIfNull(entry.DaysInPhase);
            if (entry.DaysInPhase.Length is 0 or > MaximumPhases)
                throw new JsonException($"O cultivo '{entry.Id}' deve ter entre 1 e {MaximumPhases} fases.");
            ArgumentNullException.ThrowIfNull(entry.AtlasFrames);
            if (entry.AtlasFrames.Length != entry.DaysInPhase.Length)
                throw new JsonException($"O cultivo '{entry.Id}' precisa de um atlasFrame por fase.");

            int totalGrowthDays = 0;
            var daysInPhase = new int[entry.DaysInPhase.Length];
            var atlasFrames = new int[entry.AtlasFrames.Length];
            var frames = new HashSet<int>();
            for (int phase = 0; phase < entry.DaysInPhase.Length; phase++)
            {
                int days = entry.DaysInPhase[phase];
                if (days is < 1 or > MaximumDaysPerPhase)
                    throw new JsonException($"O cultivo '{entry.Id}' tem daysInPhase fora de 1..{MaximumDaysPerPhase} na fase {phase}.");
                totalGrowthDays = checked(totalGrowthDays + days);
                if (totalGrowthDays > MaximumTotalGrowthDays)
                    throw new JsonException($"O cultivo '{entry.Id}' excede {MaximumTotalGrowthDays} dias totais de crescimento.");
                daysInPhase[phase] = days;

                int frame = entry.AtlasFrames[phase];
                if (!FarmingAtlas.IsValidFrame(frame))
                    throw new JsonException($"O cultivo '{entry.Id}' referencia atlasFrame fora de 0..{FarmingAtlas.FrameCount - 1}.");
                if (!frames.Add(frame))
                    throw new JsonException($"O cultivo '{entry.Id}' repete o atlasFrame {frame} entre fases.");
                atlasFrames[phase] = frame;
            }

            int? regrowDays = entry.RegrowDays;
            int? regrowAtlasFrame = entry.RegrowAtlasFrame;
            if (regrowDays is int daysValue)
            {
                if (daysValue is < 1 or > MaximumTotalGrowthDays)
                    throw new JsonException($"O cultivo '{entry.Id}' deve ter regrowDays entre 1 e {MaximumTotalGrowthDays}.");
                if (regrowAtlasFrame is not int frameValue || !FarmingAtlas.IsValidFrame(frameValue))
                    throw new JsonException($"O cultivo '{entry.Id}' com regrowDays precisa de regrowAtlasFrame válido.");
                if (!frames.Add(frameValue))
                    throw new JsonException($"O cultivo '{entry.Id}' repete o regrowAtlasFrame {frameValue}.");
            }
            else if (regrowAtlasFrame is not null)
            {
                throw new JsonException($"O cultivo '{entry.Id}' declara regrowAtlasFrame sem regrowDays.");
            }

            int seasonMask = ParseSeasons(entry.Id!, entry.Seasons);
            crops[index] = new CropDefinition(entry.Id!, entry.DisplayName, entry.SeedItemId, entry.ProduceItemId,
                daysInPhase, atlasFrames, regrowDays, regrowAtlasFrame, totalGrowthDays, seasonMask);
        }

        return new CropCatalog(crops);
    }

    private static int ParseSeasons(string cropId, string[]? seasons)
    {
        if (seasons is null || seasons.Length == 0) return 0b1111;
        int mask = 0;
        foreach (string season in seasons)
        {
            int index = season switch
            {
                "spring" => 0,
                "summer" => 1,
                "fall" => 2,
                "winter" => 3,
                _ => throw new JsonException($"O cultivo '{cropId}' declara estação inválida: '{season}'."),
            };
            int bit = 1 << index;
            if ((mask & bit) != 0)
                throw new JsonException($"O cultivo '{cropId}' repete a estação '{season}'.");
            mask |= bit;
        }
        return mask;
    }

    internal sealed class CropDocument
    {
        public required CropEntry[] Crops { get; init; }
    }

    internal sealed class CropEntry
    {
        public required string Id { get; init; }
        public required string DisplayName { get; init; }
        public required string SeedItemId { get; init; }
        public required string ProduceItemId { get; init; }
        public required int[] DaysInPhase { get; init; }
        public required int[] AtlasFrames { get; init; }
        public int? RegrowDays { get; init; }
        public int? RegrowAtlasFrame { get; init; }
        public string[]? Seasons { get; init; }
    }
}
