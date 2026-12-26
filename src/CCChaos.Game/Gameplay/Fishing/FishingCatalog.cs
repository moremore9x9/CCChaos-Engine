using System.Text.Json;
using System.Text.Json.Serialization;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;

namespace CCChaos.Game.Fishing;

internal enum FishingSpeciesKind { Fish, Special, Trash, Algae }

internal enum FishingBehavior { Smooth, Mixed, Dart, Sink, Rise }

internal enum FishingInteraction { Minigame, Quick }

internal readonly record struct FishingTimeWindow(int StartMinute, int EndMinute)
{
    public bool Contains(int minute) => minute >= StartMinute && minute < EndMinute;
}

internal sealed record FishingRegionDefinition(
    string Id, string MapId, string Name, Point Anchor, int MinCells, int MaxCells);

internal sealed record FishingRodDefinition(
    string ItemId, int Reach, double BarSizeBonus, double BiteTimeMultiplier,
    bool AllowsBait, int TackleSlots, string[] AllowedBaits);

internal sealed record FishingBaitDefinition(
    string ItemId, double BiteTimeMultiplier, string[] BoostSpecies,
    double BoostWeightMultiplier, double TreasureChanceBonus);

internal sealed record FishingTackleDefinition(
    string ItemId, double BarSizeBonus, double EscapePenaltyMultiplier,
    double BiteTimeMultiplier, double TreasureChanceBonus);

internal sealed record FishingBehaviorDefinition(
    FishingBehavior Behavior, double SpeedMultiplier, double DecisionIntervalSeconds,
    double Amplitude, double Bias, double Predictability);

internal sealed record FishingSpeciesDefinition(
    string ItemId,
    FishingSpeciesKind Kind,
    string[] Regions,
    int[] SeasonIndexes,
    string[] Weathers,
    FishingTimeWindow? Time,
    int MinDepth,
    int MaxDepth,
    int Weight,
    string Rarity,
    int Difficulty,
    FishingBehavior Behavior,
    FishingInteraction Interaction,
    double MinSizeCm,
    double MaxSizeCm)
{
    public bool IsCatch => Kind is FishingSpeciesKind.Fish or FishingSpeciesKind.Special;
    public bool RequiresMinigame => Interaction == FishingInteraction.Minigame;

    public bool MatchesSeason(int seasonIndex) =>
        SeasonIndexes.Length == 0 || Array.IndexOf(SeasonIndexes, seasonIndex) >= 0;

    public bool MatchesWeather(WeatherKind weather) =>
        Weathers.Length == 0 || Array.IndexOf(Weathers, weather.ToString().ToLowerInvariant()) >= 0;

    public bool MatchesTime(int minuteInclusive) =>
        Time is null || Time.Value.Contains(minuteInclusive);

    public bool MatchesRegion(string regionId) => Array.IndexOf(Regions, regionId) >= 0;

    public bool MatchesDepth(int depth) =>
        depth >= MinDepth && (MaxDepth == 0 || depth <= MaxDepth);
}

internal sealed record FishingLootEntry(
    string ItemId, int Weight, int[] SeasonIndexes, string[] Weathers)
{
    public bool Matches(int seasonIndex, WeatherKind weather) =>
        (SeasonIndexes.Length == 0 || Array.IndexOf(SeasonIndexes, seasonIndex) >= 0)
        && (Weathers.Length == 0 || Array.IndexOf(Weathers, weather.ToString().ToLowerInvariant()) >= 0);
}

internal sealed record FishingMinigameRules(
    int StepMilliseconds,
    double BaseBarSize,
    double BarLift,
    double Gravity,
    double MaxBarSpeed,
    double FishHalfSize,
    double BaseGainPerSecond,
    double BaseLossPerSecond,
    double TimeoutSeconds,
    double TreasureChance,
    double TreasureHoldSeconds,
    double TreasureWindowSeconds,
    double BaseBiteMinSeconds,
    double BaseBiteMaxSeconds,
    double BiteWindowSeconds,
    double CastSeconds);

internal sealed record FishingCrabPotRules(string ItemId, int ChancePercent, FishingLootEntry[] Loot);

internal sealed class FishingCatalog
{
    public const string ContentPath = "Content/Data/fishing.json";
    public const int MaximumSpecies = 128;
    public const int MaximumRegions = 32;
    public const int LatestMinute = 26 * 60;
    public const float RodCastEnergyCost = 8f;

    public static readonly string[] SeasonNames = ["spring", "summer", "fall", "winter"];
    public static readonly string[] WeatherNames = ["sunny", "rain", "wind", "storm", "snow"];
    public static readonly string[] RarityNames = ["common", "uncommon", "rare", "special"];

    private readonly Dictionary<string, FishingRegionDefinition> _regionsById;
    private readonly Dictionary<string, FishingSpeciesDefinition> _speciesByItem;
    private readonly Dictionary<string, FishingRodDefinition> _rodsByItem;
    private readonly Dictionary<string, FishingBaitDefinition> _baitsByItem;
    private readonly Dictionary<string, FishingTackleDefinition> _tacklesByItem;
    private readonly Dictionary<FishingBehavior, FishingBehaviorDefinition> _behaviors;

    public ulong WorldSeed { get; }
    public FishingMinigameRules Minigame { get; }
    public IReadOnlyList<FishingRegionDefinition> Regions { get; }
    public IReadOnlyList<FishingRodDefinition> Rods { get; }
    public IReadOnlyList<FishingBaitDefinition> Baits { get; }
    public IReadOnlyList<FishingTackleDefinition> Tackles { get; }
    public IReadOnlyList<FishingBehaviorDefinition> Behaviors { get; }
    public IReadOnlyList<FishingSpeciesDefinition> Species { get; }
    public IReadOnlyList<FishingLootEntry> TreasureLoot { get; }
    public FishingCrabPotRules CrabPot { get; }

    private FishingCatalog(ulong worldSeed, FishingMinigameRules minigame,
        FishingRegionDefinition[] regions, FishingRodDefinition[] rods, FishingBaitDefinition[] baits,
        FishingTackleDefinition[] tackles, FishingBehaviorDefinition[] behaviors,
        FishingSpeciesDefinition[] species,
        FishingLootEntry[] treasureLoot, FishingCrabPotRules crabPot)
    {
        WorldSeed = worldSeed;
        Minigame = minigame;
        Regions = Array.AsReadOnly(regions);
        Rods = Array.AsReadOnly(rods);
        Baits = Array.AsReadOnly(baits);
        Tackles = Array.AsReadOnly(tackles);
        Behaviors = Array.AsReadOnly(behaviors);
        Species = Array.AsReadOnly(species);
        TreasureLoot = Array.AsReadOnly(treasureLoot);
        CrabPot = crabPot;
        _regionsById = regions.ToDictionary(region => region.Id, StringComparer.Ordinal);
        _speciesByItem = species.ToDictionary(entry => entry.ItemId, StringComparer.Ordinal);
        _rodsByItem = rods.ToDictionary(entry => entry.ItemId, StringComparer.Ordinal);
        _baitsByItem = baits.ToDictionary(entry => entry.ItemId, StringComparer.Ordinal);
        _tacklesByItem = tackles.ToDictionary(entry => entry.ItemId, StringComparer.Ordinal);
        _behaviors = behaviors.ToDictionary(entry => entry.Behavior);
    }

    public FishingBehaviorDefinition GetBehavior(FishingBehavior behavior) =>
        _behaviors.TryGetValue(behavior, out FishingBehaviorDefinition? profile) ? profile
            : throw new InvalidDataException($"Perfil de movimento desconhecido: '{behavior}'.");

    public FishingRegionDefinition GetRegion(string id) =>
        _regionsById.TryGetValue(id, out FishingRegionDefinition? region) ? region
            : throw new InvalidDataException($"Região de pesca desconhecida: '{id}'.");

    public bool TryGetSpecies(string itemId, out FishingSpeciesDefinition? species) =>
        _speciesByItem.TryGetValue(itemId, out species);

    public bool TryGetRod(string itemId, out FishingRodDefinition? rod) =>
        _rodsByItem.TryGetValue(itemId, out rod);

    public bool TryGetBait(string itemId, out FishingBaitDefinition? bait) =>
        _baitsByItem.TryGetValue(itemId, out bait);

    public bool TryGetTackle(string itemId, out FishingTackleDefinition? tackle) =>
        _tacklesByItem.TryGetValue(itemId, out tackle);

    public IReadOnlyList<FishingSpeciesDefinition> CatchSpecies =>
        Species.Where(entry => entry.IsCatch).ToArray();

    public static FishingCatalog Load(ItemCatalog items)
    {
        ArgumentNullException.ThrowIfNull(items);
        string path = Path.Combine(AppContext.BaseDirectory, "Content", "Data", "fishing.json");
        if (!File.Exists(path))
            throw new InvalidDataException($"Arquivo de pesca obrigatório ausente: '{path}'.");
        try
        {
            FishingCatalog catalog;
            using (FileStream stream = File.OpenRead(path))
                catalog = ReadDocument(stream);
            IReadOnlyList<FishingContentError> errors = FishingContentValidator.Validate(catalog, items);
            if (errors.Count > 0)
            {
                FishingContentError error = errors[0];
                throw new InvalidDataException($"Pesca inválida ({error.Name}): {error.Message} {error.Requirement}");
            }
            return catalog;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
            or JsonException or InvalidDataException)
        {
            throw new InvalidDataException($"Não foi possível carregar '{path}': {exception.Message}", exception);
        }
    }

    internal static FishingCatalog ReadDocument(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            RespectRequiredConstructorParameters = true,
            AllowDuplicateProperties = false,
        };
        options.Converters.Add(new JsonStringEnumConverter<FishingSpeciesKind>(JsonNamingPolicy.CamelCase,
            allowIntegerValues: false));
        options.Converters.Add(new JsonStringEnumConverter<FishingBehavior>(JsonNamingPolicy.CamelCase,
            allowIntegerValues: false));
        options.Converters.Add(new JsonStringEnumConverter<FishingInteraction>(JsonNamingPolicy.CamelCase,
            allowIntegerValues: false));
        FishingDocument document = JsonSerializer.Deserialize<FishingDocument>(stream, options)
            ?? throw new JsonException("O catálogo de pesca está vazio.");
        if (document.WorldSeed == 0)
            throw new JsonException("worldSeed deve ser diferente de zero.");
        FishingMinigameRules rules = ValidateMinigame(document.Minigame);

        if (document.Regions is null || document.Regions.Length is 0 or > MaximumRegions)
            throw new JsonException($"regions deve conter entre 1 e {MaximumRegions} entradas.");
        var regions = new FishingRegionDefinition[document.Regions.Length];
        var regionIds = new HashSet<string>(StringComparer.Ordinal);
        for (int index = 0; index < document.Regions.Length; index++)
        {
            RegionEntry? entry = document.Regions[index] ?? throw new JsonException($"Região nula em regions[{index}].");
            if (!FarmingIdentifier.IsValid(entry.Id, allowDot: true) || !regionIds.Add(entry.Id))
                throw new JsonException($"regions[{index}].id inválido ou repetido: '{entry.Id}'.");
            if (!FarmingIdentifier.IsValid(entry.MapId))
                throw new JsonException($"regions[{index}].mapId inválido: '{entry.MapId}'.");
            if (string.IsNullOrWhiteSpace(entry.Name) || entry.Name.Length > 60)
                throw new JsonException($"regions[{index}].name deve ser não vazio e ter até 60 caracteres.");
            AnchorEntry? anchor = entry.Anchor ?? throw new JsonException($"regions[{index}].anchor é obrigatório.");
            if (anchor.X < 0 || anchor.Y < 0)
                throw new JsonException($"regions[{index}].anchor não pode ser negativo.");
            if (entry.MinCells < 1 || entry.MaxCells < entry.MinCells)
                throw new JsonException($"regions[{index}] deve ter 1 <= minCells <= maxCells.");
            regions[index] = new FishingRegionDefinition(entry.Id, entry.MapId, entry.Name,
                new Point(anchor.X, anchor.Y), entry.MinCells, entry.MaxCells);
        }

        FishingRodDefinition[] rods = ReadRods(document.Rods);
        FishingBaitDefinition[] baits = ReadBaits(document.Baits);
        FishingTackleDefinition[] tackles = ReadTackles(document.Tackles);
        FishingBehaviorDefinition[] behaviors = ReadBehaviors(document.Behaviors);
        var baitIds = baits.Select(entry => entry.ItemId).ToHashSet(StringComparer.Ordinal);
        foreach (FishingRodDefinition rod in rods)
        {
            foreach (string allowed in rod.AllowedBaits)
                if (!baitIds.Contains(allowed))
                    throw new JsonException($"rods '{rod.ItemId}' referencia isca desconhecida: '{allowed}'.");
        }

        if (document.Species is null || document.Species.Length is 0 or > MaximumSpecies)
            throw new JsonException($"species deve conter entre 1 e {MaximumSpecies} entradas.");
        var species = new FishingSpeciesDefinition[document.Species.Length];
        var speciesIds = new HashSet<string>(StringComparer.Ordinal);
        for (int index = 0; index < document.Species.Length; index++)
        {
            SpeciesEntry? entry = document.Species[index]
                ?? throw new JsonException($"Espécie nula em species[{index}].");
            string location = $"species[{index}]";
            if (!FarmingIdentifier.IsValid(entry.ItemId) || !speciesIds.Add(entry.ItemId))
                throw new JsonException($"{location}: itemId inválido ou repetido: '{entry.ItemId}'.");
            string[] regionList = entry.Regions ?? throw new JsonException($"{location}.regions é obrigatório.");
            if (regionList.Length == 0)
                throw new JsonException($"{location}.regions precisa de ao menos uma região.");
            foreach (string regionId in regionList)
            {
                if (!regionIds.Contains(regionId))
                    throw new JsonException($"{location}.regions referencia região desconhecida: '{regionId}'.");
            }
            if (regionList.Distinct(StringComparer.Ordinal).Count() != regionList.Length)
                throw new JsonException($"{location}.regions contém região repetida.");
            int[] seasons = ParseSeasons(entry.Seasons, $"{location}.seasons");
            string[] weathers = ParseWeathers(entry.Weathers, $"{location}.weathers");
            FishingTimeWindow? time = null;
            if (entry.Time is TimeEntry window)
            {
                if (window.StartMinute < 0 || window.EndMinute > LatestMinute
                    || window.StartMinute >= window.EndMinute)
                    throw new JsonException($"{location}.time deve ter 0 <= startMinute < endMinute <= {LatestMinute}.");
                time = new FishingTimeWindow(window.StartMinute, window.EndMinute);
            }
            if (entry.MinDepth < 1)
                throw new JsonException($"{location}.minDepth deve ser >= 1.");
            int maxDepth = entry.MaxDepth ?? 0;
            if (maxDepth < 0 || (maxDepth > 0 && maxDepth < entry.MinDepth))
                throw new JsonException($"{location}.maxDepth deve ser 0 (sem limite) ou >= minDepth.");
            if (entry.Weight is < 1 or > 10_000)
                throw new JsonException($"{location}.weight deve estar entre 1 e 10000.");
            if (Array.IndexOf(RarityNames, entry.Rarity) < 0)
                throw new JsonException($"{location}.rarity inválida: '{entry.Rarity}'.");
            if (entry.Difficulty is < 1 or > 10)
                throw new JsonException($"{location}.difficulty deve estar entre 1 e 10.");
            if (entry.Kind is FishingSpeciesKind.Fish or FishingSpeciesKind.Special)
            {
                if (entry.MinSizeCm is null or <= 0 || entry.MaxSizeCm is null
                    || entry.MaxSizeCm <= entry.MinSizeCm)
                    throw new JsonException($"{location} precisa de 0 < minSizeCm < maxSizeCm.");
            }
            else if (entry.MinSizeCm is < 0 || entry.MaxSizeCm is < 0)
            {
                throw new JsonException($"{location} não pode ter tamanho negativo.");
            }
            FishingInteraction interaction;
            if (entry.Kind is FishingSpeciesKind.Special)
            {
                interaction = entry.Interaction
                    ?? throw new JsonException($"{location}: espécie especial deve declarar interaction.");
            }
            else
            {
                interaction = entry.Kind is FishingSpeciesKind.Fish
                    ? FishingInteraction.Minigame : FishingInteraction.Quick;
                if (entry.Interaction is FishingInteraction declared && declared != interaction)
                    throw new JsonException($"{location}: interaction incompatível com kind {entry.Kind}.");
            }
            species[index] = new FishingSpeciesDefinition(entry.ItemId, entry.Kind, regionList, seasons,
                weathers, time, entry.MinDepth, maxDepth, entry.Weight, entry.Rarity, entry.Difficulty,
                entry.Behavior, interaction, entry.MinSizeCm ?? 0, entry.MaxSizeCm ?? 0);
        }
        foreach (FishingRegionDefinition region in regions)
        {
            if (!species.Any(entry => entry.MatchesRegion(region.Id)))
                throw new JsonException($"A região '{region.Id}' não possui nenhuma espécie.");
        }
        foreach (FishingBaitDefinition bait in baits)
        {
            foreach (string boost in bait.BoostSpecies)
            {
                if (!speciesIds.Contains(boost))
                    throw new JsonException($"baits '{bait.ItemId}' referencia espécie desconhecida: '{boost}'.");
                if (!species.Any(entry => entry.ItemId == boost && entry.IsCatch))
                    throw new JsonException($"baits '{bait.ItemId}' só pode reforçar espécies pescáveis: '{boost}'.");
            }
        }

        FishingLootEntry[] treasure = ReadLoot(document.TreasureLoot, "treasureLoot");
        if (treasure.Length == 0)
            throw new JsonException("treasureLoot precisa de ao menos uma entrada.");
        CrabPotEntry? pot = document.CrabPot ?? throw new JsonException("crabPot é obrigatório.");
        if (!FarmingIdentifier.IsValid(pot.ItemId))
            throw new JsonException("crabPot.itemId inválido.");
        if (pot.ChancePercent is < 1 or > 100)
            throw new JsonException("crabPot.chancePercent deve estar entre 1 e 100.");
        FishingLootEntry[] potLoot = ReadLoot(pot.Loot, "crabPot.loot");
        if (potLoot.Length == 0)
            throw new JsonException("crabPot.loot precisa de ao menos uma entrada.");

        return new FishingCatalog(document.WorldSeed, rules, regions, rods, baits, tackles, behaviors, species,
            treasure, new FishingCrabPotRules(pot.ItemId!, pot.ChancePercent, potLoot));
    }

    private static FishingMinigameRules ValidateMinigame(MinigameEntry? entry)
    {
        if (entry is null) throw new JsonException("minigame é obrigatório.");
        if (entry.StepMilliseconds is < 4 or > 100)
            throw new JsonException("minigame.stepMilliseconds deve estar entre 4 e 100.");
        if (entry.BaseBarSize is < 0.1 or > 0.6)
            throw new JsonException("minigame.baseBarSize deve estar entre 0.1 e 0.6.");
        if (entry.BarLift is < 0.5 or > 10 || entry.Gravity is < 0.5 or > 10
            || entry.MaxBarSpeed is < 0.2 or > 5)
            throw new JsonException("minigame: lift, gravity e maxBarSpeed fora do intervalo.");
        if (entry.FishHalfSize is < 0.01 or > 0.2)
            throw new JsonException("minigame.fishHalfSize deve estar entre 0.01 e 0.2.");
        if (entry.BaseGainPerSecond is < 0.01 or > 2 || entry.BaseLossPerSecond is < 0.01 or > 2)
            throw new JsonException("minigame: ganho e perda devem estar entre 0.01 e 2.");
        if (entry.TimeoutSeconds is < 5 or > 600)
            throw new JsonException("minigame.timeoutSeconds deve estar entre 5 e 600.");
        if (entry.TreasureChance is < 0 or > 0.9)
            throw new JsonException("minigame.treasureChance deve estar entre 0 e 0.9.");
        if (entry.TreasureHoldSeconds is < 0.05 or > 5 || entry.TreasureWindowSeconds is < 0.5 or > 30)
            throw new JsonException("minigame: tempos de tesouro fora do intervalo.");
        if (entry.BaseBiteMinSeconds is < 0.2 or > 60 || entry.BaseBiteMaxSeconds <= entry.BaseBiteMinSeconds
            || entry.BaseBiteMaxSeconds > 120)
            throw new JsonException("minigame: intervalo de mordida inválido.");
        if (entry.BiteWindowSeconds is < 0.1 or > 5)
            throw new JsonException("minigame.biteWindowSeconds deve estar entre 0.1 e 5.");
        if (entry.CastSeconds is < 0 or > 5)
            throw new JsonException("minigame.castSeconds deve estar entre 0 e 5.");
        return new FishingMinigameRules(entry.StepMilliseconds, entry.BaseBarSize, entry.BarLift,
            entry.Gravity, entry.MaxBarSpeed, entry.FishHalfSize, entry.BaseGainPerSecond,
            entry.BaseLossPerSecond, entry.TimeoutSeconds, entry.TreasureChance, entry.TreasureHoldSeconds,
            entry.TreasureWindowSeconds, entry.BaseBiteMinSeconds, entry.BaseBiteMaxSeconds,
            entry.BiteWindowSeconds, entry.CastSeconds);
    }

    private static FishingRodDefinition[] ReadRods(RodEntry[]? entries)
    {
        entries ??= [];
        if (entries.Length > 16) throw new JsonException("rods suporta no máximo 16 entradas.");
        var rods = new FishingRodDefinition[entries.Length];
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (int index = 0; index < entries.Length; index++)
        {
            RodEntry entry = entries[index] ?? throw new JsonException($"Vara nula em rods[{index}].");
            if (!FarmingIdentifier.IsValid(entry.ItemId) || !ids.Add(entry.ItemId))
                throw new JsonException($"rods[{index}].itemId inválido ou repetido: '{entry.ItemId}'.");
            if (entry.Reach is < 1 or > 10)
                throw new JsonException($"rods[{index}].reach deve estar entre 1 e 10.");
            if (entry.BarSizeBonus is < 0 or > 0.4 || entry.BiteTimeMultiplier is < 0.1 or > 2)
                throw new JsonException($"rods[{index}] tem bônus inválido.");
            string[] allowedBaits = entry.AllowedBaits ?? [];
            if (allowedBaits.Distinct(StringComparer.Ordinal).Count() != allowedBaits.Length)
                throw new JsonException($"rods[{index}].allowedBaits contém isca repetida.");
            if (entry.TackleSlots is < 0 or > 2)
                throw new JsonException($"rods[{index}].tackleSlots deve estar entre 0 e 2.");
            if (!entry.AllowsBait && entry.TackleSlots > 0)
                throw new JsonException($"rods[{index}] não pode aceitar acessórios sem aceitar isca.");
            rods[index] = new FishingRodDefinition(entry.ItemId, entry.Reach, entry.BarSizeBonus,
                entry.BiteTimeMultiplier, entry.AllowsBait, entry.TackleSlots, allowedBaits);
        }
        return rods;
    }

    private static FishingBaitDefinition[] ReadBaits(BaitEntry[]? entries)
    {
        entries ??= [];
        if (entries.Length > 16) throw new JsonException("baits suporta no máximo 16 entradas.");
        var baits = new FishingBaitDefinition[entries.Length];
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (int index = 0; index < entries.Length; index++)
        {
            BaitEntry entry = entries[index] ?? throw new JsonException($"Isca nula em baits[{index}].");
            if (!FarmingIdentifier.IsValid(entry.ItemId) || !ids.Add(entry.ItemId))
                throw new JsonException($"baits[{index}].itemId inválido ou repetido: '{entry.ItemId}'.");
            if (entry.BiteTimeMultiplier is < 0.1 or > 2)
                throw new JsonException($"baits[{index}].biteTimeMultiplier inválido.");
            string[] boostSpecies = entry.BoostSpecies ?? [];
            if (boostSpecies.Distinct(StringComparer.Ordinal).Count() != boostSpecies.Length)
                throw new JsonException($"baits[{index}].boostSpecies contém espécie repetida.");
            double boostWeight = entry.BoostWeightMultiplier ?? 1.0;
            if (boostWeight is < 1 or > 5)
                throw new JsonException($"baits[{index}].boostWeightMultiplier deve estar entre 1 e 5.");
            if (boostSpecies.Length > 0 && boostWeight <= 1)
                throw new JsonException($"baits[{index}] direcionada precisa de boostWeightMultiplier > 1.");
            double treasureBonus = entry.TreasureChanceBonus ?? 0;
            if (treasureBonus is < 0 or > 0.5)
                throw new JsonException($"baits[{index}].treasureChanceBonus deve estar entre 0 e 0.5.");
            baits[index] = new FishingBaitDefinition(entry.ItemId, entry.BiteTimeMultiplier,
                boostSpecies, boostWeight, treasureBonus);
        }
        return baits;
    }

    private static FishingTackleDefinition[] ReadTackles(TackleEntry[]? entries)
    {
        entries ??= [];
        if (entries.Length > 16) throw new JsonException("tackles suporta no máximo 16 entradas.");
        var tackles = new FishingTackleDefinition[entries.Length];
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (int index = 0; index < entries.Length; index++)
        {
            TackleEntry entry = entries[index] ?? throw new JsonException($"Acessório nulo em tackles[{index}].");
            if (!FarmingIdentifier.IsValid(entry.ItemId) || !ids.Add(entry.ItemId))
                throw new JsonException($"tackles[{index}].itemId inválido ou repetido: '{entry.ItemId}'.");
            double treasureBonus = entry.TreasureChanceBonus ?? 0;
            if (entry.BarSizeBonus is < 0 or > 0.4 || entry.EscapePenaltyMultiplier is < 0.1 or > 1
                || entry.BiteTimeMultiplier is < 0.1 or > 2 || treasureBonus is < 0 or > 0.5)
                throw new JsonException($"tackles[{index}] tem bônus inválido.");
            tackles[index] = new FishingTackleDefinition(entry.ItemId, entry.BarSizeBonus,
                entry.EscapePenaltyMultiplier, entry.BiteTimeMultiplier, treasureBonus);
        }
        return tackles;
    }

    private static FishingBehaviorDefinition[] ReadBehaviors(BehaviorProfileEntry[]? entries)
    {
        entries ??=
        [
            new BehaviorProfileEntry { Behavior = FishingBehavior.Smooth, SpeedMultiplier = 0.8, DecisionIntervalSeconds = 1.6, Amplitude = 0.65, Bias = 0, Predictability = 0.35 },
            new BehaviorProfileEntry { Behavior = FishingBehavior.Mixed, SpeedMultiplier = 1.0, DecisionIntervalSeconds = 1.1, Amplitude = 0.8, Bias = 0, Predictability = 0.1 },
            new BehaviorProfileEntry { Behavior = FishingBehavior.Dart, SpeedMultiplier = 1.35, DecisionIntervalSeconds = 0.5, Amplitude = 0.88, Bias = 0, Predictability = 0 },
            new BehaviorProfileEntry { Behavior = FishingBehavior.Sink, SpeedMultiplier = 0.95, DecisionIntervalSeconds = 1.0, Amplitude = 0.45, Bias = 0.28, Predictability = 0.15 },
            new BehaviorProfileEntry { Behavior = FishingBehavior.Rise, SpeedMultiplier = 0.95, DecisionIntervalSeconds = 1.0, Amplitude = 0.45, Bias = -0.28, Predictability = 0.15 },
        ];
        if (entries.Length != Enum.GetValues<FishingBehavior>().Length)
            throw new JsonException("behaviors deve declarar exatamente os 5 perfis de movimento.");
        var profiles = new FishingBehaviorDefinition[entries.Length];
        var seen = new HashSet<FishingBehavior>();
        for (int index = 0; index < entries.Length; index++)
        {
            BehaviorProfileEntry entry = entries[index] ?? throw new JsonException($"Perfil nulo em behaviors[{index}].");
            if (!Enum.IsDefined(entry.Behavior) || !seen.Add(entry.Behavior))
                throw new JsonException($"behaviors[{index}].behavior inválido ou repetido.");
            if (entry.SpeedMultiplier is < 0.1 or > 3 || entry.DecisionIntervalSeconds is < 0.1 or > 5
                || entry.Amplitude is < 0.05 or > 1 || entry.Bias is < -0.5 or > 0.5
                || entry.Predictability is < 0 or > 1)
                throw new JsonException($"behaviors[{index}] tem parâmetros fora do intervalo.");
            profiles[index] = new FishingBehaviorDefinition(entry.Behavior, entry.SpeedMultiplier,
                entry.DecisionIntervalSeconds, entry.Amplitude, entry.Bias, entry.Predictability);
        }
        return profiles;
    }

    private static FishingLootEntry[] ReadLoot(LootEntry[]? entries, string location)
    {
        entries ??= [];
        if (entries.Length > 32) throw new JsonException($"{location} suporta no máximo 32 entradas.");
        var loot = new FishingLootEntry[entries.Length];
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (int index = 0; index < entries.Length; index++)
        {
            LootEntry entry = entries[index] ?? throw new JsonException($"{location}[{index}] nulo.");
            if (!FarmingIdentifier.IsValid(entry.ItemId) || !ids.Add(entry.ItemId))
                throw new JsonException($"{location}[{index}].itemId inválido ou repetido: '{entry.ItemId}'.");
            if (entry.Weight is < 1 or > 10_000)
                throw new JsonException($"{location}[{index}].weight deve estar entre 1 e 10000.");
            loot[index] = new FishingLootEntry(entry.ItemId, entry.Weight,
                ParseSeasons(entry.Seasons, $"{location}[{index}].seasons"),
                ParseWeathers(entry.Weathers, $"{location}[{index}].weathers"));
        }
        return loot;
    }

    private static int[] ParseSeasons(string[]? values, string location)
    {
        if (values is null || values.Length == 0) return [];
        var seasons = new List<int>(values.Length);
        foreach (string value in values)
        {
            int index = Array.IndexOf(SeasonNames, value);
            if (index < 0) throw new JsonException($"{location}: estação inválida '{value}'.");
            if (seasons.Contains(index)) throw new JsonException($"{location}: estação repetida '{value}'.");
            seasons.Add(index);
        }
        return seasons.ToArray();
    }

    private static string[] ParseWeathers(string[]? values, string location)
    {
        if (values is null || values.Length == 0) return [];
        var weathers = new List<string>(values.Length);
        foreach (string value in values)
        {
            if (Array.IndexOf(WeatherNames, value) < 0)
                throw new JsonException($"{location}: clima inválido '{value}'.");
            if (weathers.Contains(value)) throw new JsonException($"{location}: clima repetido '{value}'.");
            weathers.Add(value);
        }
        return weathers.ToArray();
    }

    private sealed record FishingDocument
    {
        public required ulong WorldSeed { get; init; }
        public required MinigameEntry Minigame { get; init; }
        public required RegionEntry[] Regions { get; init; }
        public RodEntry[]? Rods { get; init; }
        public BaitEntry[]? Baits { get; init; }
        public TackleEntry[]? Tackles { get; init; }
        public BehaviorProfileEntry[]? Behaviors { get; init; }
        public required SpeciesEntry[] Species { get; init; }
        public required LootEntry[] TreasureLoot { get; init; }
        public required CrabPotEntry CrabPot { get; init; }
    }

    private sealed record MinigameEntry
    {
        public required int StepMilliseconds { get; init; }
        public required double BaseBarSize { get; init; }
        public required double BarLift { get; init; }
        public required double Gravity { get; init; }
        public required double MaxBarSpeed { get; init; }
        public required double FishHalfSize { get; init; }
        public required double BaseGainPerSecond { get; init; }
        public required double BaseLossPerSecond { get; init; }
        public required double TimeoutSeconds { get; init; }
        public required double TreasureChance { get; init; }
        public required double TreasureHoldSeconds { get; init; }
        public required double TreasureWindowSeconds { get; init; }
        public required double BaseBiteMinSeconds { get; init; }
        public required double BaseBiteMaxSeconds { get; init; }
        public required double BiteWindowSeconds { get; init; }
        public required double CastSeconds { get; init; }
    }

    private sealed record RegionEntry
    {
        public required string Id { get; init; }
        public required string MapId { get; init; }
        public required string Name { get; init; }
        public required AnchorEntry Anchor { get; init; }
        public required int MinCells { get; init; }
        public required int MaxCells { get; init; }
    }

    private sealed record AnchorEntry
    {
        public required int X { get; init; }
        public required int Y { get; init; }
    }

    private sealed record RodEntry
    {
        public required string ItemId { get; init; }
        public required int Reach { get; init; }
        public required double BarSizeBonus { get; init; }
        public required double BiteTimeMultiplier { get; init; }
        public bool AllowsBait { get; init; }
        public int TackleSlots { get; init; }
        public string[]? AllowedBaits { get; init; }
    }

    private sealed record BaitEntry
    {
        public required string ItemId { get; init; }
        public required double BiteTimeMultiplier { get; init; }
        public string[]? BoostSpecies { get; init; }
        public double? BoostWeightMultiplier { get; init; }
        public double? TreasureChanceBonus { get; init; }
    }

    private sealed record TackleEntry
    {
        public required string ItemId { get; init; }
        public required double BarSizeBonus { get; init; }
        public required double EscapePenaltyMultiplier { get; init; }
        public required double BiteTimeMultiplier { get; init; }
        public double? TreasureChanceBonus { get; init; }
    }

    private sealed record BehaviorProfileEntry
    {
        public required FishingBehavior Behavior { get; init; }
        public required double SpeedMultiplier { get; init; }
        public required double DecisionIntervalSeconds { get; init; }
        public required double Amplitude { get; init; }
        public required double Bias { get; init; }
        public required double Predictability { get; init; }
    }

    private sealed record TimeEntry
    {
        public required int StartMinute { get; init; }
        public required int EndMinute { get; init; }
    }

    private sealed record SpeciesEntry
    {
        public required string ItemId { get; init; }
        public required FishingSpeciesKind Kind { get; init; }
        public required string[] Regions { get; init; }
        public string[]? Seasons { get; init; }
        public string[]? Weathers { get; init; }
        public TimeEntry? Time { get; init; }
        public required int MinDepth { get; init; }
        public int? MaxDepth { get; init; }
        public required int Weight { get; init; }
        public required string Rarity { get; init; }
        public required int Difficulty { get; init; }
        public FishingBehavior Behavior { get; init; } = FishingBehavior.Mixed;
        public FishingInteraction? Interaction { get; init; }
        public double? MinSizeCm { get; init; }
        public double? MaxSizeCm { get; init; }
    }

    private sealed record LootEntry
    {
        public required string ItemId { get; init; }
        public required int Weight { get; init; }
        public string[]? Seasons { get; init; }
        public string[]? Weathers { get; init; }
    }

    private sealed record CrabPotEntry
    {
        public required string ItemId { get; init; }
        public required int ChancePercent { get; init; }
        public required LootEntry[] Loot { get; init; }
    }
}
