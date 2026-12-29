using CCChaos.Engine.Randomness;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;

namespace CCChaos.Game.Fishing;

/// <summary>Encontro de pesca resolvido determinísticamente no lançamento.</summary>
internal sealed record FishingEncounter(
    ulong Seed,
    long SessionId,
    string RegionId,
    int TileX,
    int TileY,
    int Depth,
    FishingSpeciesDefinition Species,
    double BiteSeconds,
    double SizeCm,
    long Day,
    int SeasonIndex,
    int MinuteOfDay,
    WeatherKind Weather)
{
    public string ItemId => Species.ItemId;
    public bool IsCatch => Species.IsCatch;
    public FishingInteraction Interaction => Species.Interaction;
    public bool RequiresMinigame => Species.RequiresMinigame;
}

/// <summary>
/// Regras puras e determinísticas de sorteio da pesca. Nenhum estado global ou relógio é
/// consultado aqui: seed persistente + dia + contador + condições produzem o mesmo encontro.
/// </summary>
internal static class FishingEncounterRules
{
    private const ulong SpeciesChannel = 0x51;
    private const ulong BiteChannel = 0x52;
    private const ulong SizeChannel = 0x53;
    private const ulong TreasureChannel = 0x54;
    private const ulong PotChannel = 0x55;
    private const ulong RecurringBiteChannel = 0x56;

    public static ulong CreateSeed(ulong worldSeed, long day, long encounterCounter) =>
        DeterministicRandom.DeriveSeed(
            DeterministicRandom.DeriveSeed(worldSeed, 0x50, unchecked((ulong)Math.Max(0, day))),
            SpeciesChannel, unchecked((ulong)Math.Max(0, encounterCounter)));

    public static ulong CreatePotSeed(ulong worldSeed, long day, string mapId, int x, int y) =>
        CreatePotSeed(worldSeed, day, mapId, x, y, 0, 0);

    public static ulong CreatePotSeed(ulong worldSeed, long day, string mapId, int x, int y,
        long potId, long cycle)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(mapId);
        ulong hash = 14695981039346656037UL;
        foreach (char character in mapId)
        {
            hash ^= character;
            hash *= 1099511628211UL;
        }
        hash ^= unchecked((ulong)(uint)x + 0x9E3779B97F4A7C15UL * unchecked((ulong)(uint)y + 1UL));
        hash ^= DeterministicRandom.Mix(unchecked((ulong)Math.Max(0, potId)) + 0x517CC1B727220A95UL);
        hash ^= DeterministicRandom.Mix(unchecked((ulong)Math.Max(0, cycle)) + 0xD6E8FEB86659FD93UL);
        hash = DeterministicRandom.Mix(hash);
        return DeterministicRandom.DeriveSeed(
            DeterministicRandom.DeriveSeed(worldSeed, PotChannel, unchecked((ulong)Math.Max(0, day))), hash);
    }

    public static FishingSpeciesDefinition SelectSpecies(FishingCatalog catalog, string regionId, int depth,
        int seasonIndex, int minuteOfDay, WeatherKind weather, ulong seed,
        FishingBaitDefinition? bait = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        FishingSpeciesDefinition[] candidates = catalog.Species
            .Where(entry => entry.MatchesRegion(regionId) && entry.MatchesDepth(depth)
                && entry.MatchesSeason(seasonIndex) && entry.MatchesTime(minuteOfDay)
                && entry.MatchesWeather(weather))
            .ToArray();
        if (candidates.Length == 0)
            throw new InvalidOperationException(
                $"A região '{regionId}' não possui espécies elegíveis para profundidade {depth}, " +
                $"estação {seasonIndex}, minuto {minuteOfDay} e clima {weather}.");
        var random = new DeterministicRandom(DeterministicRandom.DeriveSeed(seed, SpeciesChannel));
        double Weight(FishingSpeciesDefinition entry)
        {
            double weight = entry.Weight;
            if (bait is not null && Array.IndexOf(bait.BoostSpecies, entry.ItemId) >= 0)
                weight *= bait.BoostWeightMultiplier;
            return weight;
        }
        double total = 0;
        foreach (FishingSpeciesDefinition candidate in candidates) total += Weight(candidate);
        double roll = random.NextUnitDouble() * total;
        for (int index = 0; index < candidates.Length; index++)
        {
            double current = Weight(candidates[index]);
            if (roll < current) return candidates[index];
            roll -= current;
        }
        return candidates[^1];
    }

    public static double RollBiteSeconds(FishingMinigameRules rules, ulong seed, double multiplier)
    {
        ArgumentNullException.ThrowIfNull(rules);
        var random = new DeterministicRandom(DeterministicRandom.DeriveSeed(seed, BiteChannel));
        double baseSeconds = random.NextDouble(rules.BaseBiteMinSeconds, rules.BaseBiteMaxSeconds);
        return Math.Max(0.5, baseSeconds * Math.Clamp(multiplier, 0.25, 4.0));
    }

    /// <summary>
    /// Sorteio determinístico da próxima espera após uma mordida não fisgada dentro da janela:
    /// o peixe permanece na linha e volta a morder, como no Stardew Valley, sem registrar fuga.
    /// </summary>
    public static ulong DeriveRecurringBiteSeed(ulong encounterSeed, long missedBiteIndex) =>
        DeterministicRandom.DeriveSeed(encounterSeed, RecurringBiteChannel,
            unchecked((ulong)Math.Max(1, missedBiteIndex)));

    public static double RollRecurringBiteSeconds(FishingMinigameRules rules, ulong encounterSeed,
        long missedBiteIndex, double multiplier)
    {
        ArgumentNullException.ThrowIfNull(rules);
        var random = new DeterministicRandom(DeriveRecurringBiteSeed(encounterSeed, missedBiteIndex));
        double baseSeconds = random.NextDouble(rules.BaseBiteMinSeconds, rules.BaseBiteMaxSeconds);
        return Math.Max(0.5, baseSeconds * Math.Clamp(multiplier, 0.25, 4.0));
    }

    public static double RollSize(FishingSpeciesDefinition species, ulong seed)
    {
        ArgumentNullException.ThrowIfNull(species);
        if (!species.IsCatch || species.MaxSizeCm <= species.MinSizeCm) return 0;
        var random = new DeterministicRandom(DeterministicRandom.DeriveSeed(seed, SizeChannel));
        double value = species.MinSizeCm + (species.MaxSizeCm - species.MinSizeCm) * random.NextUnitDouble();
        return Math.Round(value, 1, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Qualidade-base por tamanho: <c>Normal</c> abaixo de 55% da faixa, <c>Prata</c> a partir de
    /// 55% e <c>Ouro</c> a partir de 85%. O bônus de execução (perfect) promove exatamente um
    /// nível, e somente se a base já for Prata/Ouro; Normal nunca salta para superior só por
    /// perfect. A dificuldade e a raridade não inferem qualidade.
    /// </summary>
    public static CropQuality ComputeBaseQuality(double sizeCm, FishingSpeciesDefinition species)
    {
        ArgumentNullException.ThrowIfNull(species);
        if (!species.IsCatch) return CropQuality.Normal;
        double span = species.MaxSizeCm - species.MinSizeCm;
        double ratio = span > 0 ? Math.Clamp((sizeCm - species.MinSizeCm) / span, 0, 1) : 0;
        if (ratio >= 0.85) return CropQuality.Gold;
        if (ratio >= 0.55) return CropQuality.Silver;
        return CropQuality.Normal;
    }

    public static CropQuality ComputeQuality(bool perfect, double sizeCm, FishingSpeciesDefinition species)
    {
        CropQuality baseQuality = ComputeBaseQuality(sizeCm, species);
        if (!perfect || baseQuality == CropQuality.Normal) return baseQuality;
        return baseQuality == CropQuality.Silver ? CropQuality.Gold : CropQuality.Iridium;
    }

    public static string SelectTreasure(FishingCatalog catalog, int seasonIndex, WeatherKind weather, ulong seed)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        FishingLootEntry[] entries = catalog.TreasureLoot
            .Where(entry => entry.Matches(seasonIndex, weather))
            .ToArray();
        if (entries.Length == 0) entries = catalog.TreasureLoot.ToArray();
        if (entries.Length == 0)
            throw new InvalidOperationException("O catálogo de pesca não possui loot de tesouro.");
        var random = new DeterministicRandom(DeterministicRandom.DeriveSeed(seed, TreasureChannel));
        return SelectWeighted(entries, entry => entry.Weight, random.NextInt(0, TotalWeight(entries, entry => entry.Weight))).ItemId;
    }

    public static string SelectCrabPotLoot(FishingCrabPotRules rules, long day, string mapId, int x, int y,
        ulong worldSeed, int seasonIndex, WeatherKind weather, out bool caught) =>
        SelectCrabPotLoot(rules, day, mapId, x, y, worldSeed, seasonIndex, weather, out caught, 0, 0);

    public static string SelectCrabPotLoot(FishingCrabPotRules rules, long day, string mapId, int x, int y,
        ulong worldSeed, int seasonIndex, WeatherKind weather, out bool caught, long potId, long cycle)
    {
        ArgumentNullException.ThrowIfNull(rules);
        var random = new DeterministicRandom(CreatePotSeed(worldSeed, day, mapId, x, y, potId, cycle));
        caught = random.NextUnitDouble() * 100.0 < rules.ChancePercent;
        if (!caught) return string.Empty;
        FishingLootEntry[] entries = rules.Loot
            .Where(entry => entry.Matches(seasonIndex, weather))
            .ToArray();
        if (entries.Length == 0) entries = rules.Loot.ToArray();
        if (entries.Length == 0)
            throw new InvalidOperationException("O catálogo de covos não possui loot.");
        return SelectWeighted(entries, entry => entry.Weight, random.NextInt(0, TotalWeight(entries, entry => entry.Weight))).ItemId;
    }

    private static int TotalWeight<T>(T[] entries, Func<T, int> weight)
    {
        int total = 0;
        foreach (T entry in entries) total = checked(total + weight(entry));
        return total;
    }

    private static T SelectWeighted<T>(T[] entries, Func<T, int> weight, int roll)
    {
        for (int index = 0; index < entries.Length; index++)
        {
            int current = weight(entries[index]);
            if (roll < current) return entries[index];
            roll -= current;
        }
        return entries[^1];
    }
}
