using CCChaos.Engine.Maps;
using CCChaos.Engine.Randomness;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;

namespace CCChaos.Game.Foraging;

internal enum ForageLifecycleState
{
    NotSpawned,
    Spawned,
    Collected,
    Expired,
    RemovedBySeason,
    RemovedByEvent,
}

internal enum ForageSourceKind
{
    Ground,
    Bush,
    WildTreeMoss,
    WildTreeSeed,
    WildTreeChop,
    WildSeedPlanting,
}

internal enum ForageActionResult
{
    Unavailable,
    Collected,
    InventoryFull,
    HarvestedAlready,
    Planted,
    ShakeEmpty,
    Shaken,
    Chopped,
    Damaged,
    WrongTool,
}

internal sealed record ForageReward(string ItemId, int Quantity);

internal sealed record ForageActionOutcome(
    ForageActionResult Result,
    string Message,
    string? ItemId = null,
    int Quantity = 0,
    IReadOnlyList<ForageReward>? Rewards = null);

internal sealed record ForagingAdvanceResult(
    int Spawned,
    int Expired,
    int RemovedBySeason,
    int RemovedByEvent,
    int TreesGrown,
    int MossGrown,
    bool EventStarted,
    bool EventEnded)
{
    public int TotalSpawned => Spawned;
}

/// <summary>Snapshot imutável usado pela apresentação e pelos testes.</summary>
internal sealed record ActiveForageView(string Id, string MapId, int TileX, int TileY, string ItemId,
    int Quantity, ForageSourceKind SourceKind, long SpawnedDay, long ExpiresDay, bool EventOnly);

internal sealed record WildTreeView(string EntityId, string MapId, string SpeciesId, int TileX, int TileY,
    int Stage, int GrowthDays, int RemainingHits, int MossLevel, bool Planted, bool Mature);

internal sealed record ForageBushView(string EntityId, string MapId, string SpeciesId, int TileX, int TileY,
    bool HarvestedToday, bool InSeason, int AvailableQuantity);

internal sealed record ForagingEventView(string Id, string DisplayName, string Description, long StartDay, long EndDay);

/// <summary>
/// Sessão da ecologia sazonal. Concentra ciclo de vida explícito, orçamento semanal, spawn
/// noturno determinístico, arbustos, árvores silvestres, musgo e evento climático original.
/// Não substitui ResourceSession (árvores/rochas da fazenda) nem FruitTreeCollection.
/// </summary>
internal sealed class ForagingSession
{
    public const string GroundSource = "ground";
    public const int MaximumActive = 512;
    public const int MaximumTrees = 512;

    private readonly ForagingCatalog _catalog;
    private readonly IReadOnlyList<MapAssets.Definition> _maps;
    private readonly Dictionary<string, MapAssets.Definition> _mapsById;
    private readonly ulong _seed;
    private readonly Dictionary<string, MapAssets.Definition> _allMaps;

    private readonly Dictionary<string, ForagingActiveSaveData> _active = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ForagingBudgetSaveData> _budgets = new(StringComparer.Ordinal);
    private readonly Dictionary<string, BushState> _bushes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, WildTreeState> _trees = new(StringComparer.Ordinal);
    private readonly Dictionary<string, GridReachability> _reachCache = new(StringComparer.Ordinal);
    private readonly Dictionary<string, HashSet<Point>> _reserved = new(StringComparer.Ordinal);
    private int _viewRevision;
    private string? _activeViewMapId;
    private int _activeViewRevision = -1;
    private ActiveForageView[] _activeViewSnapshot = [];
    private string? _treeViewMapId;
    private int _treeViewRevision = -1;
    private WildTreeView[] _treeViewSnapshot = [];
    private string? _bushViewMapId;
    private int _bushViewRevision = -1;
    private long _bushViewDay = -1;
    private ForageBushView[] _bushViewSnapshot = [];

    public ForagingCatalog Catalog => _catalog;
    public long LastProcessedDay { get; private set; }
    public ForagingEventSaveData? ActiveEvent { get; private set; }
    public ulong Seed => _seed;

    private ForagingSession(ForagingCatalog catalog, IReadOnlyList<MapAssets.Definition> maps, ulong seed)
    {
        _catalog = catalog;
        _maps = maps;
        _seed = seed;
        _mapsById = maps.ToDictionary(map => map.Id, StringComparer.Ordinal);
        _allMaps = _mapsById;
    }

    public static ForagingSession CreateStarting(ForagingCatalog catalog,
        IReadOnlyList<MapAssets.Definition> maps, ulong seed, long startingDay)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(maps);
        if (startingDay < 0) throw new ArgumentOutOfRangeException(nameof(startingDay));
        var session = new ForagingSession(catalog, maps, seed);
        session.InitializeAuthoredEntities();
        session.LastProcessedDay = startingDay;
        return session;
    }

    public static ForagingSession Restore(ForagingCatalog catalog,
        IReadOnlyList<MapAssets.Definition> maps, ForagingSaveData? data, ulong seed, long? currentDay = null,
        ItemCatalog? items = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(maps);
        if (data is null)
            return CreateStarting(catalog, maps, seed, currentDay ?? 0);
        ValidateStructure(catalog, maps, data, currentDay, items);
        var session = new ForagingSession(catalog, maps, seed);
        session.InitializeAuthoredEntities(includeAuthoredTrees: false);
        session.LastProcessedDay = data.LastProcessedDay;
        session.ActiveEvent = data.ActiveEvent;
        foreach (ForagingBudgetSaveData budget in data.Budgets) session._budgets[budget.MapId] = budget;
        foreach (ForagingActiveSaveData active in data.Active)
            session._active.Add(active.Id, active);
        foreach (ForagingBushSaveData bush in data.Bushes)
        {
            if (!session._bushes.ContainsKey(bush.EntityId)) continue;
            session._bushes[bush.EntityId] = session._bushes[bush.EntityId] with
            {
                LastHarvestDay = bush.LastHarvestDay,
            };
        }
        foreach (ForagingTreeSaveData tree in data.Trees)
        {
            if (!catalog.TryGetTree(tree.SpeciesId, out ForageTreeSpecies? species) || species is null)
                continue;
            var state = new WildTreeState(tree.EntityId, tree.MapId, tree.SpeciesId, tree.TileX, tree.TileY,
                tree.Stage, tree.GrowthDays, tree.RemainingHits, tree.MossLevel, tree.LastShakeDay, tree.Planted);
            session._trees[tree.EntityId] = state;
        }
        // Árvores autoradas removidas pelo jogador permanecem removidas no save/clone;
        // saves anteriores à Fase 31 não têm bloco de forragem e usam CreateStarting.
        return session;
    }

    public ForagingSession Clone() => Restore(_catalog, _maps, CaptureState(), _seed);

    public IReadOnlyCollection<ForagingActiveSaveData> ActiveItems => _active.Values;

    public IReadOnlyList<ActiveForageView> ActiveForMap(string mapId)
    {
        if (string.Equals(_activeViewMapId, mapId, StringComparison.Ordinal)
            && _activeViewRevision == _viewRevision)
            return _activeViewSnapshot;
        ActiveForageView[] views = BuildActiveForMap(mapId);
        _activeViewMapId = mapId;
        _activeViewRevision = _viewRevision;
        _activeViewSnapshot = views;
        return views;
    }

    private ActiveForageView[] BuildActiveForMap(string mapId)
    {
        var views = new List<ActiveForageView>();
        foreach (ForagingActiveSaveData item in _active.Values)
        {
            if (item.MapId != mapId) continue;
            views.Add(new ActiveForageView(item.Id, item.MapId, item.TileX, item.TileY, item.ItemId,
                item.Quantity, ParseSourceKind(item.SourceKind), item.SpawnedDay, item.ExpiresDay, item.EventOnly));
        }
        views.Sort(static (left, right) =>
        {
            int compare = left.TileY.CompareTo(right.TileY);
            if (compare != 0) return compare;
            compare = left.TileX.CompareTo(right.TileX);
            return compare != 0 ? compare : string.CompareOrdinal(left.Id, right.Id);
        });
        return views.ToArray();
    }

    public IReadOnlyList<WildTreeView> TreesForMap(string mapId)
    {
        if (string.Equals(_treeViewMapId, mapId, StringComparison.Ordinal)
            && _treeViewRevision == _viewRevision)
            return _treeViewSnapshot;
        WildTreeView[] views = BuildTreesForMap(mapId);
        _treeViewMapId = mapId;
        _treeViewRevision = _viewRevision;
        _treeViewSnapshot = views;
        return views;
    }

    private WildTreeView[] BuildTreesForMap(string mapId)
    {
        var views = new List<WildTreeView>();
        foreach (WildTreeState tree in _trees.Values)
            if (tree.MapId == mapId) views.Add(ToView(tree));
        views.Sort(static (left, right) =>
        {
            int compare = left.TileY.CompareTo(right.TileY);
            if (compare != 0) return compare;
            compare = left.TileX.CompareTo(right.TileX);
            return compare != 0 ? compare : string.CompareOrdinal(left.EntityId, right.EntityId);
        });
        return views.ToArray();
    }

    /// <summary>Projeta a árvore que a ação de corte atingiria, antes de a sessão removê-la.</summary>
    public WildTreeView? FindTreeNearView(string mapId, int tileX, int tileY)
    {
        WildTreeState? tree = FindTreeNear(mapId, tileX, tileY);
        return tree is null ? null : ToView(tree);
    }

    private WildTreeView ToView(WildTreeState tree) => new(tree.EntityId, tree.MapId, tree.SpeciesId,
        tree.TileX, tree.TileY, tree.Stage, tree.GrowthDays, tree.RemainingHits, tree.MossLevel, tree.Planted,
        tree.Stage >= _catalog.GetTree(tree.SpeciesId).MatureStage);

    public IReadOnlyList<ForageBushView> BushesForMap(string mapId, long day)
    {
        if (string.Equals(_bushViewMapId, mapId, StringComparison.Ordinal)
            && _bushViewRevision == _viewRevision && _bushViewDay == day)
            return _bushViewSnapshot;
        ForageBushView[] views = BuildBushesForMap(mapId, day);
        _bushViewMapId = mapId;
        _bushViewRevision = _viewRevision;
        _bushViewDay = day;
        _bushViewSnapshot = views;
        return views;
    }

    private ForageBushView[] BuildBushesForMap(string mapId, long day)
    {
        GameDate date = GameDate.FromDayIndex(day);
        var views = new List<ForageBushView>();
        foreach (BushState bush in _bushes.Values)
        {
            if (bush.MapId != mapId) continue;
            ForageBushSpecies species = _catalog.GetBush(bush.SpeciesId);
            bool inSeason = species.Windows.Any(window => window.Season == date.SeasonIndex
                && date.Day >= window.FirstDay && date.Day <= window.LastDay);
            bool harvested = bush.LastHarvestDay == day;
            views.Add(new ForageBushView(bush.EntityId, bush.MapId, bush.SpeciesId, bush.TileX, bush.TileY,
                harvested, inSeason, inSeason && !harvested ? species.Quantity : 0));
        }
        views.Sort(static (left, right) =>
        {
            int compare = left.TileY.CompareTo(right.TileY);
            if (compare != 0) return compare;
            compare = left.TileX.CompareTo(right.TileX);
            return compare != 0 ? compare : string.CompareOrdinal(left.EntityId, right.EntityId);
        });
        return views.ToArray();
    }

    public ForagingEventView? ActiveEventView
    {
        get
        {
            if (ActiveEvent is null) return null;
            ForageEventDefinition definition = _catalog.Event;
            return new ForagingEventView(definition.Id, definition.DisplayName, definition.Description,
                ActiveEvent.StartDay, ActiveEvent.EndDay);
        }
    }

    public bool IsEventActive(long day) => ActiveEvent is not null && day >= ActiveEvent.StartDay && day <= ActiveEvent.EndDay;

    public bool BlocksCell(string mapId, int tileX, int tileY) => _trees.Values.Any(tree =>
        tree.MapId == mapId && tree.TileX == tileX && tree.TileY == tileY && tree.Blocks);

    public bool IsTileReserved(string mapId, int tileX, int tileY) =>
        _reserved.TryGetValue(mapId, out HashSet<Point>? set) && set.Contains(new Point(tileX, tileY));

    public ForagingSaveData CaptureState()
    {
        return new ForagingSaveData
        {
            Version = ForagingSaveData.CurrentVersion,
            LastProcessedDay = LastProcessedDay,
            Budgets = _budgets.Values.OrderBy(budget => budget.MapId, StringComparer.Ordinal).ToArray(),
            Active = _active.Values.OrderBy(item => item.MapId, StringComparer.Ordinal)
                .ThenBy(item => item.Id, StringComparer.Ordinal).ToArray(),
            Bushes = _bushes.Values.OrderBy(bush => bush.EntityId, StringComparer.Ordinal)
                .Select(bush => new ForagingBushSaveData(bush.EntityId, bush.MapId, bush.LastHarvestDay)).ToArray(),
            Trees = _trees.Values.OrderBy(tree => tree.EntityId, StringComparer.Ordinal)
                .Select(tree => new ForagingTreeSaveData(tree.EntityId, tree.MapId, tree.SpeciesId,
                    tree.TileX, tree.TileY, tree.Stage, tree.GrowthDays, tree.RemainingHits,
                    tree.MossLevel, tree.LastShakeDay, tree.Planted)).ToArray(),
            ActiveEvent = ActiveEvent,
        };
    }

    /// <summary>
    /// Avança um ou mais dias com idempotência: repetir o mesmo dia não altera nada; dias
    /// anteriores lançam exceção. O orçamento semanal é consumido apenas pelo spawn real.
    /// </summary>
    public ForagingAdvanceResult AdvanceDay(long newDay, WeatherKind weather, ulong? seedOverride = null,
        Func<string, int, int, bool>? occupied = null)
    {
        _viewRevision++;
        if (newDay < LastProcessedDay)
            throw new ArgumentOutOfRangeException(nameof(newDay),
                "A ecologia não pode retroceder no tempo.");
        if (newDay == LastProcessedDay) return new ForagingAdvanceResult(0, 0, 0, 0, 0, 0, false, false);

        int spawned = 0, expired = 0, removedSeason = 0, removedEvent = 0, grown = 0, moss = 0;
        bool eventStarted = false, eventEnded = false;
        ulong seed = seedOverride ?? _seed;
        for (long day = LastProcessedDay + 1; day <= newDay; day++)
        {
            GameDate date = GameDate.FromDayIndex(day);
            if (ActiveEvent is not null && day > ActiveEvent.EndDay)
            {
                ActiveEvent = null;
                eventEnded = true;
                removedEvent += RemoveActiveWhere(item => item.EventOnly, ForageLifecycleState.RemovedByEvent);
            }
            if (ActiveEvent is null && TrySelectEventStart(day, date, seed))
            {
                ActiveEvent = new ForagingEventSaveData(_catalog.Event.Id, day,
                    day + _catalog.Event.DurationDays - 1);
                eventStarted = true;
            }
            AdvanceTreesAndMoss(day, date.SeasonIndex, weather, seed, occupied, ref grown, ref moss);
            _reachCache.Clear();
            expired += RemoveExpired(day);
            removedSeason += RemoveOffSeason(day, date.SeasonIndex);
            spawned += SpawnForDay(day, date.SeasonIndex, weather, seed, occupied);
            LastProcessedDay = day;
        }
        return new ForagingAdvanceResult(spawned, expired, removedSeason, removedEvent, grown, moss,
            eventStarted, eventEnded);
    }

    public ForageActionOutcome CollectAt(string mapId, int tileX, int tileY, long day,
        Inventory inventory, ItemCatalog items)
    {
        _viewRevision++;
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(items);
        ForagingActiveSaveData? ground = _active.Values.FirstOrDefault(item => item.MapId == mapId
            && item.TileX == tileX && item.TileY == tileY);
        if (ground is not null)
        {
            if (!ForagingTransaction.TryGrant(inventory, items,
                [new ForageReward(ground.ItemId, ground.Quantity)]))
                return new ForageActionOutcome(ForageActionResult.InventoryFull,
                    "Inventário cheio: a fonte foi preservada.");
            _active.Remove(ground.Id);
            ItemDefinition definition = items.Get(ground.ItemId);
            string message = $"Coletado: {definition.DisplayName} x{ground.Quantity}.";
            if (ground.EventOnly) message += $" ({_catalog.Event.DisplayName})";
            return new ForageActionOutcome(ForageActionResult.Collected, message,
                ground.ItemId, ground.Quantity, [new ForageReward(ground.ItemId, ground.Quantity)]);
        }

        BushState? bush = _bushes.Values.FirstOrDefault(candidate => candidate.MapId == mapId
            && candidate.TileX == tileX && candidate.TileY == tileY);
        if (bush is not null)
        {
            ForageBushSpecies species = _catalog.GetBush(bush.SpeciesId);
            GameDate date = GameDate.FromDayIndex(day);
            bool inSeason = species.Windows.Any(window => window.Season == date.SeasonIndex
                && date.Day >= window.FirstDay && date.Day <= window.LastDay);
            if (!inSeason)
                return new ForageActionOutcome(ForageActionResult.Unavailable,
                    $"{species.DisplayName} está fora da janela sazonal.");
            if (bush.LastHarvestDay == day)
                return new ForageActionOutcome(ForageActionResult.HarvestedAlready,
                    $"{species.DisplayName} já foi colhido hoje.");
            if (!ForagingTransaction.TryGrant(inventory, items,
                [new ForageReward(species.ItemId, species.Quantity)]))
                return new ForageActionOutcome(ForageActionResult.InventoryFull,
                    "Inventário cheio: o arbusto foi preservado.");
            _bushes[bush.EntityId] = bush with { LastHarvestDay = day };
            ItemDefinition item = items.Get(species.ItemId);
            return new ForageActionOutcome(ForageActionResult.Collected,
                $"{species.DisplayName}: {item.DisplayName} x{species.Quantity}.",
                species.ItemId, species.Quantity, [new ForageReward(species.ItemId, species.Quantity)]);
        }

        WildTreeState? tree = FindTreeNear(mapId, tileX, tileY);
        if (tree is not null) return HandleTreeCheckAction(tree, day, inventory, items);
        return new ForageActionOutcome(ForageActionResult.Unavailable, "Não há nada para coletar aqui.");
    }

    public ForageActionOutcome PlantWildSeed(string mapId, int tileX, int tileY, string selectedItemId,
        long day, Inventory inventory, ItemCatalog items, Func<string, int, int, bool>? occupied = null)
    {
        _viewRevision++;
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(items);
        string? speciesId = _catalog.FindTreeSpeciesForSeed(selectedItemId);
        if (speciesId is null)
            return new ForageActionOutcome(ForageActionResult.Unavailable, "O item selecionado não é uma semente silvestre.");
        ForageTreeSpecies species = _catalog.GetTree(speciesId);
        if (!_mapsById.TryGetValue(mapId, out MapAssets.Definition? map))
            return new ForageActionOutcome(ForageActionResult.Unavailable, "Mapa desconhecido.");
        if (!InBounds(map, tileX, tileY))
            return new ForageActionOutcome(ForageActionResult.Unavailable, "Fora dos limites do mapa.");
        if (IsTileReserved(mapId, tileX, tileY) || map.Map.IsSolid(tileX, tileY)
            || IsOccupied(mapId, tileX, tileY) || HasTreeNeighbor(mapId, tileX, tileY, null)
            || occupied?.Invoke(mapId, tileX, tileY) == true)
            return new ForageActionOutcome(ForageActionResult.Unavailable, "Este tile está ocupado.");
        string? terrain = TerrainSemantics.GetCell(map.Map, tileX, tileY).Id;
        if (terrain is null || !species.ValidTerrains.Contains(terrain, StringComparer.Ordinal))
            return new ForageActionOutcome(ForageActionResult.Unavailable, "Terreno inadequado para esta espécie.");
        MapAssets.ForageZoneDefinition? zone = map.ForageZones.FirstOrDefault(candidate => candidate.TileBounds.Contains(tileX, tileY));
        if (zone is null || !species.ValidZoneKinds.Contains(zone.ZoneKind, StringComparer.Ordinal))
            return new ForageActionOutcome(ForageActionResult.Unavailable, "Zona inadequada para plantar esta espécie.");
        if (IsBlockedForMovement(mapId, tileX, tileY))
            return new ForageActionOutcome(ForageActionResult.Unavailable, "O tile está inacessível.");
        if (!ForagingTransaction.TryConsume(inventory, items, selectedItemId, 1))
            return new ForageActionOutcome(ForageActionResult.Unavailable, "Semente indisponível.");
        int sequence = _trees.Count + 1;
        string entityId = $"wild.{mapId}.{tileX}.{tileY}.{sequence}";
        while (_trees.ContainsKey(entityId)) entityId = $"wild.{mapId}.{tileX}.{tileY}.{++sequence}";
        _trees.Add(entityId, new WildTreeState(entityId, mapId, speciesId, tileX, tileY,
            Stage: 0, GrowthDays: 0, RemainingHits: species.RequiredHits, MossLevel: 0,
            LastShakeDay: -1, Planted: true));
        _reachCache.Clear();
        ItemDefinition seed = items.Get(selectedItemId);
        return new ForageActionOutcome(ForageActionResult.Planted,
            $"{seed.DisplayName} plantada; a árvore crescerá com os dias (exceto no inverno).",
            selectedItemId, -1);
    }

    public ForageActionOutcome ChopWildTree(string mapId, int tileX, int tileY, string selectedItemId,
        Inventory inventory, ItemCatalog items)
    {
        _viewRevision++;
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(items);
        if (selectedItemId != FarmingItemIds.Axe)
            return new ForageActionOutcome(ForageActionResult.WrongTool, "Use o machado para cortar a árvore silvestre.");
        WildTreeState? tree = FindTreeNear(mapId, tileX, tileY);
        if (tree is null)
            return new ForageActionOutcome(ForageActionResult.Unavailable, "Não há árvore silvestre aqui.");
        ForageTreeSpecies species = _catalog.GetTree(tree.SpeciesId);
        if (tree.RemainingHits > 1)
        {
            WildTreeState damaged = tree with { RemainingHits = tree.RemainingHits - 1 };
            _trees[tree.EntityId] = damaged;
            return new ForageActionOutcome(ForageActionResult.Damaged,
                $"{species.DisplayName} foi atingida ({damaged.RemainingHits} golpe(s) restante(s)).");
        }
        bool mature = tree.Stage >= species.MatureStage;
        var rewards = new List<ForageReward>();
        if (mature)
        {
            rewards.Add(new ForageReward(species.WoodItemId, species.WoodQuantity));
            rewards.Add(new ForageReward(species.SapItemId, species.SapQuantity));
        }
        else
        {
            if (_catalog.FindTreeSpeciesForSeed(species.SeedItemId) is not null)
                rewards.Add(new ForageReward(species.SeedItemId, 1));
        }
        if (!ForagingTransaction.TryGrant(inventory, items, rewards))
            return new ForageActionOutcome(ForageActionResult.InventoryFull,
                "Inventário cheio: a árvore foi preservada.");
        _trees.Remove(tree.EntityId);
        _reachCache.Clear();
        string summary = string.Join(", ", rewards.Select(reward =>
            $"{items.Get(reward.ItemId).DisplayName} x{reward.Quantity}"));
        return new ForageActionOutcome(ForageActionResult.Chopped,
            $"Árvore silvestre derrubada: {summary}.", Rewards: rewards);
    }

    public void ValidateState(ItemCatalog? items = null)
    {
        ValidateStructure(_catalog, _maps, CaptureState(), null, items);
    }

    private ForageActionOutcome HandleTreeCheckAction(WildTreeState tree, long day, Inventory inventory,
        ItemCatalog items)
    {
        ForageTreeSpecies species = _catalog.GetTree(tree.SpeciesId);
        if (tree.MossLevel > 0)
        {
            if (!ForagingTransaction.TryGrant(inventory, items,
                [new ForageReward(ForagingCatalog.MossItemId, tree.MossLevel)]))
                return new ForageActionOutcome(ForageActionResult.InventoryFull,
                    "Inventário cheio: o musgo permaneceu na árvore.");
            _trees[tree.EntityId] = tree with { MossLevel = 0 };
            ItemDefinition item = items.Get(ForagingCatalog.MossItemId);
            return new ForageActionOutcome(ForageActionResult.Collected,
                $"Musgo colhido sem derrubar a árvore: {item.DisplayName} x{tree.MossLevel}.",
                ForagingCatalog.MossItemId, tree.MossLevel,
                [new ForageReward(ForagingCatalog.MossItemId, tree.MossLevel)]);
        }
        if (tree.Stage < species.MatureStage)
            return new ForageActionOutcome(ForageActionResult.Unavailable,
                $"{species.DisplayName} ainda está crescendo.");
        if (tree.LastShakeDay == day)
            return new ForageActionOutcome(ForageActionResult.Unavailable,
                $"{species.DisplayName} já foi sacudida hoje.");
        var rng = new DeterministicRandom(DeterministicRandom.Mix(_seed ^ StableHash(species.Id)
            ^ (ulong)day * 0x9E3779B97F4A7C15UL ^ StableHash(tree.EntityId)));
        if (rng.NextInt(0, 100) >= species.SeedDropChancePercent)
        {
            _trees[tree.EntityId] = tree with { LastShakeDay = day };
            return new ForageActionOutcome(ForageActionResult.ShakeEmpty,
                $"{species.DisplayName} foi sacudida, mas nenhuma semente caiu hoje.");
        }
        if (!ForagingTransaction.TryGrant(inventory, items,
            [new ForageReward(species.SeedItemId, 1)]))
            return new ForageActionOutcome(ForageActionResult.InventoryFull,
                "Inventário cheio: nenhuma semente foi derrubada.");
        _trees[tree.EntityId] = tree with { LastShakeDay = day };
        ItemDefinition seed = items.Get(species.SeedItemId);
        return new ForageActionOutcome(ForageActionResult.Shaken,
            $"Semente derrubada: {seed.DisplayName} x1.", species.SeedItemId, 1,
            [new ForageReward(species.SeedItemId, 1)]);
    }

    private void AdvanceTreesAndMoss(long day, int seasonIndex, WeatherKind weather, ulong seed,
        Func<string, int, int, bool>? occupied, ref int grown, ref int moss)
    {
        bool eventActive = IsEventActive(day);
        foreach (WildTreeState tree in _trees.Values.ToArray())
        {
            ForageTreeSpecies species = _catalog.GetTree(tree.SpeciesId);
            WildTreeState current = tree;
            int stage = current.Stage;
            int growthDays = current.GrowthDays;
            bool crowded = HasTreeNeighbor(current.MapId, current.TileX, current.TileY, current.EntityId)
                || HasObstacleNeighbor(current.MapId, current.TileX, current.TileY, occupied);
            if (stage < species.MatureStage && seasonIndex != 3 && !crowded)
            {
                growthDays++;
                if (growthDays >= species.GrowthDaysPerStage[stage])
                {
                    stage++;
                    growthDays = 0;
                    grown++;
                }
                current = current with { Stage = stage, GrowthDays = growthDays };
                _trees[current.EntityId] = current;
            }
            if (current.Stage < species.MatureStage || current.MossLevel >= species.Moss.MaxLevel) continue;
            if (!species.Moss.Seasons.Contains(seasonIndex)) continue;
            int chance = species.Moss.DailyChancePercent;
            if (weather is WeatherKind.Rain or WeatherKind.Storm) chance += species.Moss.RainBonusPercent;
            if (eventActive) chance += Math.Max(species.Moss.EventBonusPercent,
                _catalog.Event.MossBonusPercent);
            chance = Math.Clamp(chance, 0, 100);
            if (chance <= 0) continue;
            var rng = new DeterministicRandom(DeterministicRandom.Mix(seed ^ StableHash(current.EntityId)
                ^ (ulong)day * 0xD1B54A32D192ED03UL ^ 0x4D4F5353UL));
            if (rng.NextInt(0, 100) < chance)
            {
                _trees[current.EntityId] = current with
                {
                    MossLevel = Math.Min(species.Moss.MaxLevel, current.MossLevel + 1),
                };
                moss++;
            }
        }
    }

    private bool TrySelectEventStart(long day, GameDate date, ulong seed)
    {
        ForageEventDefinition definition = _catalog.Event;
        if (!definition.Seasons.Contains(date.SeasonIndex)) return false;
        if (date.Day < definition.StartDayFirst || date.Day > definition.StartDayLast) return false;
        ulong channel = StableHash(definition.Id) ^ ((ulong)date.Year << 32) ^ ((ulong)date.SeasonIndex << 24);
        int span = definition.StartDayLast - definition.StartDayFirst + 1;
        var rng = new DeterministicRandom(DeterministicRandom.DeriveSeed(seed,
            DeterministicRandom.Mix(channel), 0x31));
        int chosenDay = definition.StartDayFirst + rng.NextInt(0, span);
        if (date.Day != chosenDay) return false;
        return rng.NextInt(0, 100) < definition.ChancePercent;
    }

    private int RemoveExpired(long day)
    {
        var expired = _active.Values.Where(item => day > item.ExpiresDay).ToList();
        foreach (ForagingActiveSaveData item in expired)
        {
            _active.Remove(item.Id);
        }
        return expired.Count;
    }

    private int RemoveOffSeason(long day, int seasonIndex)
    {
        var removed = new List<ForagingActiveSaveData>();
        bool eventActive = IsEventActive(day);
        foreach (ForagingActiveSaveData item in _active.Values)
        {
            if (item.SpawnSeason == seasonIndex) continue;
            if (IsItemAllowedInSeason(item, seasonIndex, eventActive)) continue;
            removed.Add(item);
        }
        foreach (ForagingActiveSaveData item in removed)
        {
            _active.Remove(item.Id);
        }
        return removed.Count;
    }

    private bool IsItemAllowedInSeason(ForagingActiveSaveData item, int seasonIndex, bool eventActive)
    {
        if (!_catalog.TryGetMap(item.MapId, out ForageMapDefinition? map) || map is null) return false;
        return map.PoolList.SelectMany(pool => pool.Entries).Any(entry =>
            entry.ItemId == item.ItemId && entry.Seasons.Contains(seasonIndex)
            && (!entry.EventOnly || eventActive));
    }

    private int RemoveActiveWhere(Func<ForagingActiveSaveData, bool> predicate, ForageLifecycleState target)
    {
        _ = target;
        var removed = _active.Values.Where(predicate).ToList();
        foreach (ForagingActiveSaveData item in removed)
        {
            _active.Remove(item.Id);
        }
        return removed.Count;
    }

    private int SpawnForDay(long day, int seasonIndex, WeatherKind weather, ulong seed,
        Func<string, int, int, bool>? occupied)
    {
        int total = 0;
        bool eventActive = IsEventActive(day);
        foreach (ForageMapDefinition config in _catalog.Maps)
        {
            if (!_mapsById.TryGetValue(config.MapId, out MapAssets.Definition? map)) continue;
            if (map.Climate != AreaClimate.Outdoor) continue;
            if (config.DailyBudget <= 0) continue;
            long week = day / 7;
            ForagingBudgetSaveData budget = _budgets.TryGetValue(config.MapId, out ForagingBudgetSaveData? existing)
                && existing.WeekIndex == week
                ? existing
                : new ForagingBudgetSaveData(config.MapId, week, 0);
            int remainingActive = config.MaxActive - _active.Values.Count(item => item.MapId == config.MapId);
            if (remainingActive <= 0) { _budgets[config.MapId] = budget; continue; }
            int target = Math.Min(config.DailyBudget, Math.Min(remainingActive, config.WeeklyBudget - budget.Spent));
            if (target <= 0) { _budgets[config.MapId] = budget; continue; }
            var rng = new DeterministicRandom(DeterministicRandom.Mix(seed
                ^ StableHash(config.SeedSalt) ^ (ulong)day * 0xA0761D6478BD642FUL));
            int spawnedToday = 0;
            int attempts = 0;
            while (spawnedToday < target && budget.Spent < config.WeeklyBudget && attempts < target * 6 + 12)
            {
                attempts++;
                int remainingBudget = config.WeeklyBudget - budget.Spent;
                ForagePoolDefinition? pool = SelectPool(config, seasonIndex, weather, eventActive,
                    remainingBudget, rng);
                if (pool is null) break;
                int cost = pool.BudgetCost;
                ForageSpawnEntry? entry = SelectEntry(pool, seasonIndex, weather, eventActive, rng);
                if (entry is null) continue;
                IReadOnlyList<Point> candidates = CandidateCells(map, config, pool, day, seasonIndex, weather,
                    eventActive, occupied, rng);
                if (candidates.Count == 0) continue;
                Point chosen = candidates[0];
                int quantity = rng.NextInt(entry.MinQuantity, entry.MaxQuantity + 1);
                string id = $"forage.{config.MapId}.{day}.{total}.{spawnedToday}";
                while (_active.ContainsKey(id)) id += "x";
                var active = new ForagingActiveSaveData(id, config.MapId, chosen.X, chosen.Y, entry.ItemId,
                    quantity, GroundSource, day, day + config.ExpiresAfterDays, seasonIndex, entry.EventOnly);
                _active.Add(id, active);
                budget = budget with { Spent = budget.Spent + cost };
                spawnedToday++;
                total++;
            }
            _budgets[config.MapId] = budget;
        }
        return total;
    }

    private ForagePoolDefinition? SelectPool(ForageMapDefinition config, int seasonIndex, WeatherKind weather,
        bool eventActive, int remainingBudget, DeterministicRandom rng)
    {
        var eligible = config.PoolList.Where(pool => pool.Seasons.Contains(seasonIndex)
            && pool.BudgetCost <= remainingBudget
            && pool.Entries.Any(entry => EntryAllowed(entry, seasonIndex, weather, eventActive))).ToList();
        if (eligible.Count == 0) return null;
        int totalWeight = eligible.Sum(pool => pool.Weight);
        int roll = rng.NextInt(0, totalWeight);
        foreach (ForagePoolDefinition pool in eligible)
        {
            roll -= pool.Weight;
            if (roll < 0) return pool;
        }
        return eligible[^1];
    }

    private static ForageSpawnEntry? SelectEntry(ForagePoolDefinition pool, int seasonIndex, WeatherKind weather,
        bool eventActive, DeterministicRandom rng)
    {
        var eligible = pool.Entries.Where(entry => EntryAllowed(entry, seasonIndex, weather, eventActive)).ToList();
        if (eligible.Count == 0) return null;
        int totalWeight = eligible.Sum(entry => entry.Weight);
        int roll = rng.NextInt(0, totalWeight);
        foreach (ForageSpawnEntry entry in eligible)
        {
            roll -= entry.Weight;
            if (roll < 0) return entry;
        }
        return eligible[^1];
    }

    private static bool EntryAllowed(ForageSpawnEntry entry, int seasonIndex, WeatherKind weather,
        bool eventActive)
    {
        if (!entry.Seasons.Contains(seasonIndex)) return false;
        if (entry.EventOnly && !eventActive) return false;
        if (entry.Weathers is { Length: > 0 }
            && !entry.Weathers.Contains(weather.ToString(), StringComparer.Ordinal)) return false;
        return true;
    }

    private IReadOnlyList<Point> CandidateCells(MapAssets.Definition map, ForageMapDefinition config,
        ForagePoolDefinition pool, long day, int seasonIndex, WeatherKind weather, bool eventActive,
        Func<string, int, int, bool>? occupied, DeterministicRandom rng)
    {
        var cells = new List<Point>();
        foreach (MapAssets.ForageZoneDefinition zone in map.ForageZones)
        {
            if (!string.Equals(zone.ZoneKind, pool.ZoneKind, StringComparison.Ordinal)) continue;
            for (int y = zone.TileBounds.Top; y < zone.TileBounds.Bottom; y++)
            for (int x = zone.TileBounds.Left; x < zone.TileBounds.Right; x++)
                if (!cells.Contains(new Point(x, y))) cells.Add(new Point(x, y));
        }
        if (cells.Count == 0) return [];
        GridReachability reach = GetReachability(map);
        var candidates = new List<Point>();
        foreach (Point cell in cells)
        {
            if (!reach.IsReachable(cell.X, cell.Y)) continue;
            if (map.Map.IsSolid(cell.X, cell.Y)) continue;
            TerrainCell terrain = TerrainSemantics.GetCell(map.Map, cell.X, cell.Y);
            if (terrain.Id is null || !pool.TerrainTags.Contains(terrain.Id, StringComparer.Ordinal)) continue;
            if (IsTileReserved(map.Id, cell.X, cell.Y)) continue;
            if (IsOccupied(map.Id, cell.X, cell.Y)) continue;
            if (occupied is not null && occupied(map.Id, cell.X, cell.Y)) continue;
            if (config.MinimumSpacing > 1 && !HasSpacing(map.Id, cell, config.MinimumSpacing)) continue;
            if (map.Spawns.Values.Any(spawn =>
                    IsSpawnProtected(spawn, cell, config.SpawnMinimumDistanceFromPlayer, map.Map.TileSize)))
                continue;
            candidates.Add(cell);
        }
        if (candidates.Count == 0) return [];
        return TileGridQuery.SelectCandidates(candidates, map.Map.Width, map.Map.Height,
            config.MinimumSpacing, null, 1, rng);
    }

    private bool HasSpacing(string mapId, Point cell, int spacing)
    {
        foreach (ForagingActiveSaveData active in _active.Values)
        {
            if (active.MapId != mapId) continue;
            if (Math.Abs(active.TileX - cell.X) < spacing && Math.Abs(active.TileY - cell.Y) < spacing)
                return false;
        }
        return true;
    }

    private static bool IsSpawnProtected(Vector2 spawn, Point cell, int extra, Point tileSize)
    {
        int sx = (int)(spawn.X / tileSize.X);
        int sy = (int)(spawn.Y / tileSize.Y);
        int radius = Math.Max(0, extra);
        return Math.Abs(cell.X - sx) <= radius && Math.Abs(cell.Y - sy) <= radius;
    }

    private GridReachability GetReachability(MapAssets.Definition map)
    {
        if (_reachCache.TryGetValue(map.Id, out GridReachability? cached)) return cached;
        IEnumerable<Point> origins = map.Spawns.Values.Select(spawn =>
            new Point((int)(spawn.X / map.Map.TileSize.X), (int)(spawn.Y / map.Map.TileSize.Y)));
        GridReachability reach = TileGridQuery.Reachable(map.Map.Width, map.Map.Height, origins,
            (x, y) => !IsBlockedForMovement(map.Id, x, y));
        _reachCache[map.Id] = reach;
        return reach;
    }

    private bool HasTreeNeighbor(string mapId, int tileX, int tileY, string? ignoreEntityId)
    {
        foreach (WildTreeState tree in _trees.Values)
        {
            if (tree.MapId != mapId || tree.EntityId == ignoreEntityId) continue;
            if (Math.Abs(tree.TileX - tileX) <= 1 && Math.Abs(tree.TileY - tileY) <= 1) return true;
        }
        return false;
    }

    private bool HasObstacleNeighbor(string mapId, int tileX, int tileY,
        Func<string, int, int, bool>? occupied)
    {
        if (!_mapsById.TryGetValue(mapId, out MapAssets.Definition? map)) return true;
        for (int dy = -1; dy <= 1; dy++)
        for (int dx = -1; dx <= 1; dx++)
        {
            int x = tileX + dx, y = tileY + dy;
            if (x < 0 || y < 0 || x >= map.Map.Width || y >= map.Map.Height) continue;
            if (IsTileReserved(mapId, x, y)) return true;
            if (occupied is not null && occupied(mapId, x, y)) return true;
        }
        return false;
    }

    private bool IsBlockedForMovement(string mapId, int x, int y)
    {
        if (!_mapsById.TryGetValue(mapId, out MapAssets.Definition? map)) return true;
        if ((uint)x >= (uint)map.Map.Width || (uint)y >= (uint)map.Map.Height) return true;
        // Reservas de spawn/transição/props impedem colocação, mas não são paredes físicas.
        // Tratá-las como bloqueio prendia toda a busca de acessibilidade dentro do ponto de spawn.
        return map.Map.IsSolid(x, y) || BlocksCell(mapId, x, y);
    }

    private bool IsOccupied(string mapId, int x, int y)
    {
        if (_active.Values.Any(item => item.MapId == mapId && item.TileX == x && item.TileY == y)) return true;
        if (_bushes.Values.Any(bush => bush.MapId == mapId && bush.TileX == x && bush.TileY == y)) return true;
        if (_trees.Values.Any(tree => tree.MapId == mapId && tree.TileX == x && tree.TileY == y)) return true;
        return false;
    }

    private WildTreeState? FindTreeNear(string mapId, int x, int y)
    {
        WildTreeState? exact = _trees.Values.FirstOrDefault(tree => tree.MapId == mapId
            && tree.TileX == x && tree.TileY == y);
        if (exact is not null) return exact;
        return _trees.Values.FirstOrDefault(tree => tree.MapId == mapId
            && Math.Abs(tree.TileX - x) + Math.Abs(tree.TileY - y) == 1);
    }

    private void InitializeAuthoredEntities(bool includeAuthoredTrees = true)
    {
        foreach (MapAssets.Definition map in _maps)
        {
            var reserved = new HashSet<Point>();
            foreach (MapAssets.ForageZoneDefinition zone in map.ForageZones)
            {
                if (zone.TileBounds.Left < 0 || zone.TileBounds.Top < 0
                    || zone.TileBounds.Right > map.Map.Width || zone.TileBounds.Bottom > map.Map.Height)
                    throw new InvalidDataException($"Zona de coleta '{zone.Id}' fora dos limites do mapa '{map.Id}'.");
            }
            foreach (Vector2 spawn in map.Spawns.Values)
            {
                Point p = ToTile(map, spawn);
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++) reserved.Add(new Point(p.X + dx, p.Y + dy));
            }
            foreach (MapAssets.Transition transition in map.Transitions)
            {
                foreach (Point p in RegionCells(map, transition.Region.Position.X, transition.Region.Position.Y,
                    transition.Region.Size.X, transition.Region.Size.Y))
                    reserved.Add(p);
            }
            foreach (MapAssets.PropPlacement prop in map.Props)
            {
                foreach (Point p in RegionCells(map, prop.Position.X, prop.Position.Y,
                    prop.Definition.FootprintSize.X, prop.Definition.FootprintSize.Y))
                    reserved.Add(p);
            }
            if (map.TrainingDummy is { } dummy)
            {
                foreach (Point p in RegionCells(map, dummy.Position.X, dummy.Position.Y, dummy.Size.X, dummy.Size.Y))
                    reserved.Add(p);
            }
            foreach (MapAssets.NpcDefinition npc in map.Npcs)
                reserved.Add(ToTile(map, npc.Position));
            if (map.SleepPoint is Vector2 sleep)
                reserved.Add(ToTile(map, sleep));
            _reserved[map.Id] = reserved;
            foreach (MapAssets.ForageBushDefinition definition in map.ForageBushes)
            {
                _bushes.Add(definition.EntityId, new BushState(definition.EntityId, map.Id, definition.SpeciesId,
                    definition.TileX, definition.TileY, LastHarvestDay: -1));
            }
            if (!includeAuthoredTrees) continue;
            foreach (MapAssets.ForageTreeDefinition definition in map.ForageTrees)
            {
                ForageTreeSpecies species = _catalog.GetTree(definition.SpeciesId);
                int stage = definition.InitialStage > species.MatureStage
                    ? species.MatureStage
                    : Math.Max(0, definition.InitialStage);
                _trees.Add(definition.EntityId, new WildTreeState(definition.EntityId, map.Id,
                    definition.SpeciesId, definition.TileX, definition.TileY, stage, 0,
                    species.RequiredHits, 0, -1, Planted: false));
            }
        }
        if (_trees.Count > MaximumTrees)
            throw new InvalidDataException("O mapa excede o limite de árvores silvestres ativas.");
    }

    private static void ValidateStructure(ForagingCatalog catalog, IReadOnlyList<MapAssets.Definition> maps,
        ForagingSaveData data, long? currentDay, ItemCatalog? items = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.Version != ForagingSaveData.CurrentVersion)
            throw new InvalidDataException($"Versão de forragem não suportada: {data.Version}.");
        if (data.LastProcessedDay < 0)
            throw new InvalidDataException("LastProcessedDay de forragem não pode ser negativo.");
        if (currentDay is long today && data.LastProcessedDay > today)
            throw new InvalidDataException("O estado de forragem está à frente do dia do mundo.");
        if (data.Budgets is null || data.Active is null || data.Bushes is null || data.Trees is null)
            throw new InvalidDataException("Listas de forragem não podem ser nulas.");
        var mapById = maps.ToDictionary(map => map.Id, StringComparer.Ordinal);
        if (data.Budgets.Length > ForagingCatalog.MaximumMaps)
            throw new InvalidDataException("Excesso de orçamentos de forragem.");
        var budgetIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (ForagingBudgetSaveData budget in data.Budgets)
        {
            if (!budgetIds.Add(budget.MapId) || !catalog.TryGetMap(budget.MapId, out ForageMapDefinition? config)
                || config is null)
                throw new InvalidDataException($"Orçamento de forragem inválido para '{budget.MapId}'.");
            if (budget.WeekIndex < 0 || budget.Spent < 0 || budget.Spent > config.WeeklyBudget)
                throw new InvalidDataException($"Orçamento semanal inválido em '{budget.MapId}'.");
        }
        if (data.Active.Length > MaximumActive)
            throw new InvalidDataException("Excesso de itens de forragem ativos.");
        var activeIds = new HashSet<string>(StringComparer.Ordinal);
        var activeCells = new HashSet<(string, int, int)>();
        foreach (ForagingActiveSaveData active in data.Active)
        {
            if (string.IsNullOrWhiteSpace(active.Id) || !activeIds.Add(active.Id))
                throw new InvalidDataException("ID de item ativo de forragem vazio ou repetido.");
            if (!catalog.TryGetMap(active.MapId, out _) || !mapById.TryGetValue(active.MapId, out MapAssets.Definition? map)
                || !InBounds(map, active.TileX, active.TileY))
                throw new InvalidDataException($"Item ativo de forragem em posição inválida: '{active.Id}'.");
            if (!catalog.TryGetItem(active.ItemId, out _) || active.Quantity is < 1 or > 99
                || active.SpawnedDay < 0 || active.SpawnedDay > data.LastProcessedDay
                || active.ExpiresDay < active.SpawnedDay || active.SpawnSeason is < 0 or > 3)
                throw new InvalidDataException($"Dados inválidos do item ativo de forragem '{active.Id}'.");
            if (!Enum.TryParse(active.SourceKind, ignoreCase: false, out ForageSourceKind _)
                && active.SourceKind != GroundSource)
                throw new InvalidDataException($"Origem inválida no item de forragem '{active.Id}'.");
            if (!activeCells.Add((active.MapId, active.TileX, active.TileY)))
                throw new InvalidDataException($"Dois itens de forragem ocupam a mesma célula em '{active.MapId}'.");
            if (items is not null && !items.TryGet(active.ItemId, out _))
                throw new InvalidDataException($"Item de forragem ausente do catálogo de itens: '{active.ItemId}'.");
            if (map.Map.IsSolid(active.TileX, active.TileY))
                throw new InvalidDataException($"Item ativo de forragem sobre célula sólida: '{active.Id}'.");
        }
        if (data.ActiveEvent is { } activeEvent)
        {
            if (activeEvent.EventId != catalog.Event.Id || activeEvent.StartDay < 0
                || activeEvent.EndDay < activeEvent.StartDay
                || activeEvent.EndDay - activeEvent.StartDay + 1 != catalog.Event.DurationDays
                || activeEvent.EndDay > data.LastProcessedDay + catalog.Event.DurationDays)
                throw new InvalidDataException("Evento ecológico persistido inválido.");
        }
        if (data.Bushes.Length > 256)
            throw new InvalidDataException("Excesso de arbustos persistidos.");
        var bushIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (ForagingBushSaveData bush in data.Bushes)
        {
            if (!bushIds.Add(bush.EntityId) || bush.LastHarvestDay < -1
                || bush.LastHarvestDay > data.LastProcessedDay
                || !maps.Any(map => string.Equals(map.Id, bush.MapId, StringComparison.Ordinal)
                    && map.ForageBushes.Any(definition =>
                        string.Equals(definition.EntityId, bush.EntityId, StringComparison.Ordinal))))
                throw new InvalidDataException($"Arbusto persistido inválido: '{bush.EntityId}'.");
        }
        if (data.Trees.Length > MaximumTrees)
            throw new InvalidDataException("Excesso de árvores silvestres persistidas.");
        var treeIds = new HashSet<string>(StringComparer.Ordinal);
        var treeCells = new HashSet<(string, int, int)>();
        foreach (ForagingTreeSaveData tree in data.Trees)
        {
            if (string.IsNullOrWhiteSpace(tree.EntityId) || !treeIds.Add(tree.EntityId))
                throw new InvalidDataException("ID de árvore silvestre vazio ou repetido.");
            if (!catalog.TryGetTree(tree.SpeciesId, out ForageTreeSpecies? species) || species is null)
                throw new InvalidDataException($"Espécie de árvore desconhecida: '{tree.SpeciesId}'.");
            if (!mapById.TryGetValue(tree.MapId, out MapAssets.Definition? map)
                || !InBounds(map, tree.TileX, tree.TileY))
                throw new InvalidDataException($"Árvore silvestre fora dos limites: '{tree.EntityId}'.");
            if (tree.Stage is < 0 || tree.Stage > species.MatureStage || tree.GrowthDays < 0
                || tree.RemainingHits is < 1 || tree.RemainingHits > species.RequiredHits
                || tree.MossLevel < 0 || tree.MossLevel > species.Moss.MaxLevel
                || tree.LastShakeDay < -1 || tree.LastShakeDay > data.LastProcessedDay)
                throw new InvalidDataException($"Estado inválido da árvore silvestre '{tree.EntityId}'.");
            if (!treeCells.Add((tree.MapId, tree.TileX, tree.TileY)))
                throw new InvalidDataException("Duas árvores silvestres ocupam a mesma célula.");
        }
    }

    private static bool InBounds(MapAssets.Definition map, int x, int y) =>
        x >= 0 && y >= 0 && x < map.Map.Width && y < map.Map.Height;

    private static Point ToTile(MapAssets.Definition map, Vector2 position) =>
        new((int)(position.X / map.Map.TileSize.X), (int)(position.Y / map.Map.TileSize.Y));

    private static IEnumerable<Point> RegionCells(MapAssets.Definition map, float x, float y, float width, float height)
    {
        int left = (int)MathF.Floor(x / map.Map.TileSize.X);
        int top = (int)MathF.Floor(y / map.Map.TileSize.Y);
        int right = (int)MathF.Floor((x + width - 0.01f) / map.Map.TileSize.X);
        int bottom = (int)MathF.Floor((y + height - 0.01f) / map.Map.TileSize.Y);
        for (int ty = top; ty <= bottom; ty++)
            for (int tx = left; tx <= right; tx++) yield return new Point(tx, ty);
    }

    private static ForageSourceKind ParseSourceKind(string sourceKind) =>
        sourceKind == GroundSource ? ForageSourceKind.Ground
        : Enum.TryParse(sourceKind, out ForageSourceKind parsed) ? parsed : ForageSourceKind.Ground;

    internal static ulong StableHash(string value)
    {
        ulong hash = 14695981039346656037UL;
        foreach (char character in value)
        {
            hash ^= character;
            hash *= 1099511628211UL;
        }
        return hash;
    }

    private sealed record BushState(string EntityId, string MapId, string SpeciesId, int TileX, int TileY,
        long LastHarvestDay);

    private sealed record WildTreeState(string EntityId, string MapId, string SpeciesId, int TileX, int TileY,
        int Stage, int GrowthDays, int RemainingHits, int MossLevel, long LastShakeDay, bool Planted)
    {
        public bool Blocks => Stage >= 1;
    }
}
