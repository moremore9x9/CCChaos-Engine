using System.Text.Json;
using System.Text.Json.Serialization;
using CCChaos.Game.Farming;

namespace CCChaos.Game.Foraging;

internal sealed record ForageItemDefinition(
    string Id,
    string Subcategory,
    string Origin,
    string[] UsageTags,
    string[] FutureTags);

internal sealed record ForageSpawnEntry(
    string ItemId,
    int Weight,
    int MinQuantity,
    int MaxQuantity,
    int[] Seasons,
    string[]? Weathers,
    bool EventOnly);

internal sealed record ForagePoolDefinition(
    string Id,
    string ZoneKind,
    string SourceKind,
    string[] TerrainTags,
    int[] Seasons,
    int Weight,
    int BudgetCost,
    ForageSpawnEntry[] Entries);

internal sealed record ForageMapDefinition(
    string MapId,
    string SeedSalt,
    int DailyBudget,
    int WeeklyBudget,
    int MaxActive,
    int MinimumSpacing,
    int ExpiresAfterDays,
    int SpawnMinimumDistanceFromPlayer = 0,
    string? UnlockFlag = null,
    ForagePoolDefinition[]? Pools = null)
{
    public ForagePoolDefinition[] PoolList => Pools ?? [];
}

internal sealed record ForageBushWindow(int Season, int FirstDay, int LastDay);

internal sealed record ForageBushSpecies(
    string Id,
    string DisplayName,
    string ItemId,
    int Quantity,
    ForageBushWindow[] Windows);

internal sealed record ForageMossRules(
    int[] Seasons,
    int DailyChancePercent,
    int RainBonusPercent,
    int MaxLevel,
    int EventBonusPercent);

internal sealed record ForageTreeSpecies(
    string Id,
    string DisplayName,
    string SeedItemId,
    string WoodItemId,
    int WoodQuantity,
    string SapItemId,
    int SapQuantity,
    int RequiredHits,
    int[] GrowthDaysPerStage,
    int MatureStage,
    int SeedDropChancePercent,
    string[] ValidTerrains,
    string[] ValidZoneKinds,
    string[] FutureTapperProducts,
    ForageMossRules Moss);

internal sealed record ForageEventDefinition(
    string Id,
    string DisplayName,
    string Description,
    int[] Seasons,
    int StartDayFirst,
    int StartDayLast,
    int ChancePercent,
    int DurationDays,
    int MossBonusPercent);

/// <summary>
/// Catálogo declarativo da Fase 31. Não conhece cenas, save ou UI: apenas tabelas autorais
/// validadas de itens, pools, mapas, arbustos, árvores, musgo e evento ecológico.
/// </summary>
internal sealed class ForagingCatalog
{
    public const int CurrentVersion = 1;
    public const int MaximumMaps = 32;
    public const int MaximumPoolsPerMap = 32;
    public const int MaximumEntriesPerPool = 32;
    public const int MaximumSpecies = 32;
    public const string MossItemId = "treeMoss";
    public const string RelativePath = "Data/foraging.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        AllowDuplicateProperties = false,
        ReadCommentHandling = JsonCommentHandling.Disallow,
    };

    private readonly Dictionary<string, ForageItemDefinition> _itemsById;
    private readonly Dictionary<string, ForageMapDefinition> _mapsById;
    private readonly Dictionary<string, ForageBushSpecies> _bushesById;
    private readonly Dictionary<string, ForageTreeSpecies> _treesById;

    public int Version { get; }
    public IReadOnlyList<ForageItemDefinition> Items { get; }
    public IReadOnlyList<ForageMapDefinition> Maps { get; }
    public IReadOnlyList<ForageBushSpecies> BushSpecies { get; }
    public IReadOnlyList<ForageTreeSpecies> TreeSpecies { get; }
    public ForageEventDefinition Event { get; }

    private ForagingCatalog(int version, ForageItemDefinition[] items, ForageMapDefinition[] maps,
        ForageBushSpecies[] bushes, ForageTreeSpecies[] trees, ForageEventDefinition ecologicalEvent)
    {
        Version = version;
        Items = Array.AsReadOnly(items);
        Maps = Array.AsReadOnly(maps);
        BushSpecies = Array.AsReadOnly(bushes);
        TreeSpecies = Array.AsReadOnly(trees);
        Event = ecologicalEvent;
        _itemsById = items.ToDictionary(item => item.Id, StringComparer.Ordinal);
        _mapsById = maps.ToDictionary(map => map.MapId, StringComparer.Ordinal);
        _bushesById = bushes.ToDictionary(bush => bush.Id, StringComparer.Ordinal);
        _treesById = trees.ToDictionary(tree => tree.Id, StringComparer.Ordinal);
    }

    public static ForagingCatalog Load()
    {
        string path = System.IO.Path.Combine(AppContext.BaseDirectory, "Content", "Data", "foraging.json");
        try
        {
            using FileStream stream = File.OpenRead(path);
            return ReadDocument(stream);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
            or JsonException or InvalidDataException)
        {
            throw new InvalidDataException($"Não foi possível carregar '{path}': {exception.Message}", exception);
        }
    }

    internal static ForagingCatalog ReadDocument(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ForagingDocument document = JsonSerializer.Deserialize<ForagingDocument>(stream, JsonOptions)
            ?? throw new JsonException("O catálogo de coleta silvestre está vazio.");
        if (document.Version != CurrentVersion)
            throw new JsonException($"Versão de foraging.json não suportada: {document.Version}.");
        if (document.Items is null || document.Maps is null || document.Bushes is null
            || document.Trees is null || document.Event is null)
            throw new JsonException("foraging.json exige items, maps, bushes, trees e event.");

        var itemIds = new HashSet<string>(StringComparer.Ordinal);
        var items = new ForageItemDefinition[document.Items.Length];
        for (int i = 0; i < document.Items.Length; i++)
        {
            ForageItemDocument? source = document.Items[i]
                ?? throw new JsonException($"items[{i}] nulo em foraging.json.");
            if (!FarmingIdentifier.IsValid(source.Id))
                throw new JsonException($"items[{i}].id inválido: '{source.Id}'.");
            if (!itemIds.Add(source.Id))
                throw new JsonException($"Item de coleta repetido: '{source.Id}'.");
            if (string.IsNullOrWhiteSpace(source.Subcategory) || string.IsNullOrWhiteSpace(source.Origin))
                throw new JsonException($"Item '{source.Id}' exige subcategory e origin.");
            string[] tags = ValidateStrings(source.UsageTags, source.Id, "usageTags", allowEmpty: true);
            string[] future = ValidateStrings(source.FutureTags, source.Id, "futureTags", allowEmpty: true);
            items[i] = new ForageItemDefinition(source.Id, source.Subcategory, source.Origin, tags, future);
        }
        if (items.Length is 0 or > ItemCatalog.MaximumItems)
            throw new JsonException("foraging.json precisa listar itens de coleta.");

        var mapIds = new HashSet<string>(StringComparer.Ordinal);
        var maps = new ForageMapDefinition[document.Maps.Length];
        for (int i = 0; i < document.Maps.Length; i++)
        {
            ForageMapDocument? source = document.Maps[i]
                ?? throw new JsonException($"maps[{i}] nulo em foraging.json.");
            if (string.IsNullOrWhiteSpace(source.MapId) || !mapIds.Add(source.MapId))
                throw new JsonException($"maps[{i}].mapId vazio ou repetido.");
            if (string.IsNullOrWhiteSpace(source.SeedSalt))
                throw new JsonException($"Mapa '{source.MapId}' exige seedSalt.");
            if (source.DailyBudget is < 0 or > 64 || source.WeeklyBudget is < 1 or > 256
                || source.MaxActive is < 1 or > 128 || source.MinimumSpacing is < 1 or > 8
                || source.ExpiresAfterDays is < 1 or > 28 || source.SpawnMinimumDistanceFromPlayer is < 0 or > 16)
                throw new JsonException($"Parâmetros de orçamento/limite inválidos no mapa '{source.MapId}'.");
            ForagePoolDocument[]? poolSource = source.Pools;
            if (poolSource is null || poolSource.Length is 0 or > MaximumPoolsPerMap)
                throw new JsonException($"Mapa '{source.MapId}' precisa de 1..{MaximumPoolsPerMap} pools.");
            var poolIds = new HashSet<string>(StringComparer.Ordinal);
            var pools = new ForagePoolDefinition[poolSource.Length];
            for (int p = 0; p < poolSource.Length; p++)
            {
                ForagePoolDocument? pool = poolSource[p]
                    ?? throw new JsonException($"Pool nulo em '{source.MapId}'.");
                if (string.IsNullOrWhiteSpace(pool.Id) || !poolIds.Add(pool.Id))
                    throw new JsonException($"Pool com id vazio/repetido em '{source.MapId}'.");
                if (string.IsNullOrWhiteSpace(pool.ZoneKind) || string.IsNullOrWhiteSpace(pool.SourceKind))
                    throw new JsonException($"Pool '{pool.Id}' exige zoneKind e sourceKind.");
                string[] terrains = ValidateStrings(pool.TerrainTags, pool.Id, "terrainTags", allowEmpty: false);
                int[] seasons = ValidateSeasons(pool.Seasons, $"pool '{pool.Id}'");
                if (pool.Weight is < 1 or > 10000 || pool.BudgetCost is < 1 or > 8)
                    throw new JsonException($"Peso ou custo inválido no pool '{pool.Id}'.");
                ForageEntryDocument[]? entrySource = pool.Entries;
                if (entrySource is null || entrySource.Length is 0 or > MaximumEntriesPerPool)
                    throw new JsonException($"Pool '{pool.Id}' precisa de 1..{MaximumEntriesPerPool} entradas.");
                var entries = new ForageSpawnEntry[entrySource.Length];
                for (int e = 0; e < entrySource.Length; e++)
                {
                    ForageEntryDocument? entry = entrySource[e]
                        ?? throw new JsonException($"Entrada nula no pool '{pool.Id}'.");
                    if (!itemIds.Contains(entry.ItemId))
                        throw new JsonException($"Pool '{pool.Id}' referencia item desconhecido '{entry.ItemId}'.");
                    if (entry.Weight is < 1 or > 10000
                        || entry.MinQuantity is < 1 or > 99
                        || entry.MaxQuantity is < 1 or > 99
                        || entry.MaxQuantity < entry.MinQuantity)
                        throw new JsonException($"Peso/quantidade inválidos na entrada '{entry.ItemId}' do pool '{pool.Id}'.");
                    int[] entrySeasons = ValidateSeasons(entry.Seasons, $"entrada '{entry.ItemId}'");
                    string[]? weathers = entry.Weathers is null
                        ? null
                        : ValidateWeathers(entry.Weathers, entry.ItemId);
                    entries[e] = new ForageSpawnEntry(entry.ItemId, entry.Weight, entry.MinQuantity,
                        entry.MaxQuantity, entrySeasons, weathers, entry.EventOnly);
                }
                pools[p] = new ForagePoolDefinition(pool.Id, pool.ZoneKind, pool.SourceKind, terrains,
                    seasons, pool.Weight, pool.BudgetCost, entries);
            }
            maps[i] = new ForageMapDefinition(source.MapId, source.SeedSalt, source.DailyBudget,
                source.WeeklyBudget, source.MaxActive, source.MinimumSpacing, source.ExpiresAfterDays,
                source.SpawnMinimumDistanceFromPlayer, source.UnlockFlag, pools);
        }

        var bushIds = new HashSet<string>(StringComparer.Ordinal);
        var bushSource = document.Bushes;
        if (bushSource.Length > MaximumSpecies) throw new JsonException("Excesso de espécies de arbusto.");
        var bushes = new ForageBushSpecies[bushSource.Length];
        for (int i = 0; i < bushSource.Length; i++)
        {
            ForageBushDocument? source = bushSource[i]
                ?? throw new JsonException($"bushes[{i}] nulo.");
            if (!FarmingIdentifier.IsValid(source.Id) || !bushIds.Add(source.Id))
                throw new JsonException($"Espécie de arbusto inválida/repetida: '{source.Id}'.");
            if (string.IsNullOrWhiteSpace(source.DisplayName) || !itemIds.Contains(source.ItemId))
                throw new JsonException($"Arbusto '{source.Id}' exige displayName e itemId de coleta válido.");
            if (source.Quantity is < 1 or > 99)
                throw new JsonException($"Arbusto '{source.Id}' com quantidade inválida.");
            if (source.Windows is null || source.Windows.Length == 0)
                throw new JsonException($"Arbusto '{source.Id}' exige janelas sazonais.");
            var windows = new ForageBushWindow[source.Windows.Length];
            for (int w = 0; w < source.Windows.Length; w++)
            {
                ForageWindowDocument? window = source.Windows[w]
                    ?? throw new JsonException($"Janela nula no arbusto '{source.Id}'.");
                if (window.Season is < 0 or > 3 || window.FirstDay is < 1 or > 28
                    || window.LastDay is < 1 or > 28 || window.FirstDay > window.LastDay)
                    throw new JsonException($"Janela inválida no arbusto '{source.Id}'.");
                for (int prior = 0; prior < w; prior++)
                {
                    if (windows[prior].Season == window.Season
                        && window.FirstDay <= windows[prior].LastDay
                        && window.LastDay >= windows[prior].FirstDay)
                        throw new JsonException($"Janelas sobrepostas no arbusto '{source.Id}'.");
                }
                windows[w] = new ForageBushWindow(window.Season, window.FirstDay, window.LastDay);
            }
            bushes[i] = new ForageBushSpecies(source.Id, source.DisplayName, source.ItemId,
                source.Quantity, windows);
        }

        var treeIds = new HashSet<string>(StringComparer.Ordinal);
        var treeSource = document.Trees;
        if (treeSource.Length > MaximumSpecies) throw new JsonException("Excesso de espécies de árvore silvestre.");
        var trees = new ForageTreeSpecies[treeSource.Length];
        for (int i = 0; i < treeSource.Length; i++)
        {
            ForageTreeDocument? source = treeSource[i]
                ?? throw new JsonException($"trees[{i}] nulo.");
            if (!FarmingIdentifier.IsValid(source.Id) || !treeIds.Add(source.Id))
                throw new JsonException($"Espécie de árvore inválida/repetida: '{source.Id}'.");
            if (string.IsNullOrWhiteSpace(source.DisplayName))
                throw new JsonException($"Árvore '{source.Id}' exige displayName.");
            foreach ((string itemId, string label) in new[]
            {
                (source.SeedItemId, "seedItemId"), (source.WoodItemId, "woodItemId"),
                (source.SapItemId, "sapItemId"),
            })
            {
                if (string.IsNullOrWhiteSpace(itemId))
                    throw new JsonException($"Árvore '{source.Id}' exige {label}.");
            }
            if (itemIds.Contains(source.WoodItemId) || itemIds.Contains(source.SapItemId))
                throw new JsonException($"Árvore '{source.Id}' deve usar itens-base para madeira/seiva, não coletáveis de forragem.");
            if (source.WoodQuantity is < 1 or > 99 || source.SapQuantity is < 1 or > 99
                || source.RequiredHits is < 1 or > 12
                || source.SeedDropChancePercent is < 0 or > 100
                || source.MatureStage is < 1 or > 6)
                throw new JsonException($"Números inválidos na árvore '{source.Id}'.");
            int[] growth = source.GrowthDaysPerStage
                ?? throw new JsonException($"Árvore '{source.Id}' exige growthDaysPerStage.");
            if (growth.Length != source.MatureStage)
                throw new JsonException($"Árvore '{source.Id}' exige {source.MatureStage} estágios de crescimento.");
            if (growth.Any(days => days is < 1 or > 28))
                throw new JsonException($"Dias de crescimento inválidos na árvore '{source.Id}'.");
            string[] validTerrains = ValidateStrings(source.ValidTerrains, source.Id, "validTerrains", false);
            string[] validZones = ValidateStrings(source.ValidZoneKinds, source.Id, "validZoneKinds", false);
            string[] futureProducts = ValidateStrings(source.FutureTapperProducts, source.Id,
                "futureTapperProducts", allowEmpty: true);
            ForageMossDocument? moss = source.Moss
                ?? throw new JsonException($"Árvore '{source.Id}' exige regras de musgo (mesmo que sem estações).");
            int[] mossSeasons = ValidateSeasons(moss.Seasons, $"musgo '{source.Id}'");
            if (moss.DailyChancePercent is < 0 or > 100 || moss.RainBonusPercent is < 0 or > 100
                || moss.EventBonusPercent is < 0 or > 100 || moss.MaxLevel is < 1 or > 3)
                throw new JsonException($"Regras de musgo inválidas em '{source.Id}'.");
            trees[i] = new ForageTreeSpecies(source.Id, source.DisplayName, source.SeedItemId,
                source.WoodItemId, source.WoodQuantity, source.SapItemId, source.SapQuantity,
                source.RequiredHits, growth, source.MatureStage, source.SeedDropChancePercent,
                validTerrains, validZones, futureProducts,
                new ForageMossRules(mossSeasons, moss.DailyChancePercent, moss.RainBonusPercent,
                    moss.MaxLevel, moss.EventBonusPercent));
        }

        ForageEventDocument eventSource = document.Event;
        if (!FarmingIdentifier.IsValid(eventSource.Id) || string.IsNullOrWhiteSpace(eventSource.DisplayName)
            || string.IsNullOrWhiteSpace(eventSource.Description))
            throw new JsonException("Evento ecológico exige id, displayName e description.");
        int[] eventSeasons = ValidateSeasons(eventSource.Seasons, "evento ecológico");
        if (eventSource.StartDayFirst is < 1 or > 28 || eventSource.StartDayLast is < 1 or > 28
            || eventSource.StartDayFirst > eventSource.StartDayLast
            || eventSource.ChancePercent is < 1 or > 100
            || eventSource.DurationDays is < 1 or > 14
            || eventSource.MossBonusPercent is < 0 or > 100)
            throw new JsonException("Parâmetros do evento ecológico inválidos.");
        var ecologicalEvent = new ForageEventDefinition(eventSource.Id, eventSource.DisplayName,
            eventSource.Description, eventSeasons, eventSource.StartDayFirst, eventSource.StartDayLast,
            eventSource.ChancePercent, eventSource.DurationDays, eventSource.MossBonusPercent);

        return new ForagingCatalog(document.Version, items, maps, bushes, trees, ecologicalEvent);
    }

    public bool TryGetItem(string id, out ForageItemDefinition? item) =>
        _itemsById.TryGetValue(id, out item);
    public bool TryGetMap(string mapId, out ForageMapDefinition? map) =>
        _mapsById.TryGetValue(mapId, out map);
    public bool TryGetBush(string id, out ForageBushSpecies? species) =>
        _bushesById.TryGetValue(id, out species);
    public bool TryGetTree(string id, out ForageTreeSpecies? species) =>
        _treesById.TryGetValue(id, out species);
    public ForageTreeSpecies GetTree(string id) => _treesById[id];
    public ForageBushSpecies GetBush(string id) => _bushesById[id];

    public string? FindBushSpeciesForItem(string itemId) =>
        BushSpecies.FirstOrDefault(species => species.ItemId == itemId)?.Id;

    public string? FindTreeSpeciesForSeed(string seedItemId) =>
        TreeSpecies.FirstOrDefault(species => species.SeedItemId == seedItemId)?.Id;

    private static string[] ValidateStrings(string[]? values, string owner, string field, bool allowEmpty)
    {
        if (values is null)
            return allowEmpty ? [] : throw new JsonException($"'{owner}' exige {field}.");
        if (values.Any(string.IsNullOrWhiteSpace))
            throw new JsonException($"'{owner}'.{field} contém valor vazio.");
        if (!allowEmpty && values.Length == 0)
            throw new JsonException($"'{owner}'.{field} não pode ser vazio.");
        if (values.Distinct(StringComparer.Ordinal).Count() != values.Length)
            throw new JsonException($"'{owner}'.{field} contém duplicatas.");
        return values.ToArray();
    }

    private static int[] ValidateSeasons(int[]? seasons, string owner)
    {
        if (seasons is null || seasons.Length == 0 || seasons.Any(s => s is < 0 or > 3)
            || seasons.Distinct().Count() != seasons.Length)
            throw new JsonException($"Estações inválidas em {owner}.");
        return seasons.ToArray();
    }

    private static string[] ValidateWeathers(string[] values, string owner)
    {
        string[] valid = ["Sunny", "Rain", "Wind", "Storm", "Snow"];
        if (values.Length == 0 || values.Any(value => !valid.Contains(value, StringComparer.Ordinal))
            || values.Distinct(StringComparer.Ordinal).Count() != values.Length)
            throw new JsonException($"Climas inválidos em '{owner}'.");
        return values.ToArray();
    }

    private sealed record ForagingDocument(
        int Version, ForageItemDocument[]? Items, ForageMapDocument[]? Maps,
        ForageBushDocument[]? Bushes, ForageTreeDocument[]? Trees, ForageEventDocument? Event);
    private sealed record ForageItemDocument(string Id, string Subcategory, string Origin,
        string[]? UsageTags, string[]? FutureTags);
    private sealed record ForageMapDocument(string MapId, string SeedSalt, int DailyBudget,
        int WeeklyBudget, int MaxActive, int MinimumSpacing, int ExpiresAfterDays,
        int SpawnMinimumDistanceFromPlayer, string? UnlockFlag, ForagePoolDocument[]? Pools);
    private sealed record ForagePoolDocument(string Id, string ZoneKind, string SourceKind,
        string[]? TerrainTags, int[]? Seasons, int Weight, int BudgetCost, ForageEntryDocument[]? Entries);
    private sealed record ForageEntryDocument(string ItemId, int Weight, int MinQuantity, int MaxQuantity,
        int[]? Seasons, string[]? Weathers, bool EventOnly);
    private sealed record ForageBushDocument(string Id, string DisplayName, string ItemId, int Quantity,
        ForageWindowDocument[]? Windows);
    private sealed record ForageWindowDocument(int Season, int FirstDay, int LastDay);
    private sealed record ForageTreeDocument(string Id, string DisplayName, string SeedItemId,
        string WoodItemId, int WoodQuantity, string SapItemId, int SapQuantity, int RequiredHits,
        int[]? GrowthDaysPerStage, int MatureStage, int SeedDropChancePercent,
        string[]? ValidTerrains, string[]? ValidZoneKinds, string[]? FutureTapperProducts,
        ForageMossDocument? Moss);
    private sealed record ForageMossDocument(int[]? Seasons, int DailyChancePercent, int RainBonusPercent,
        int MaxLevel, int EventBonusPercent);
    private sealed record ForageEventDocument(string Id, string DisplayName, string Description,
        int[]? Seasons, int StartDayFirst, int StartDayLast, int ChancePercent, int DurationDays,
        int MossBonusPercent);
}
