using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;

namespace CCChaos.Game.Fishing;

internal enum FishingPhase { Idle, Casting, Waiting, BiteWindow, Quick, Minigame }

internal enum GamePauseDomain { Fishing }

internal enum FishingCatchMethod { Rod, CrabPot }

internal enum CrabPotPhase { Empty, Waiting, Ready }

internal sealed record FishingCatchUpdate(bool FirstCatch, bool NewSizeRecord, bool NewQualityRecord);

internal sealed record FishingCatchRecord(
    string ItemId, int CaughtCount, double LargestSizeCm, CropQuality BestQuality,
    long FirstCaughtDay, long LastCaughtDay, string FirstRegionId, string BestRegionId,
    FishingCatchMethod FirstMethod, FishingCatchMethod BestMethod);

internal sealed record FishingPendingCatch(
    string SpeciesItemId, double SizeCm, CropQuality Quality, bool Perfect, string RegionId,
    long Day, FishingCatchMethod Method, string? TreasureItemId);

internal sealed record CrabPotState(
    int Id, string MapId, int X, int Y, string RegionId, int Depth, CrabPotPhase Phase,
    string? BaitItemId, string? PendingItemId, int PendingQuantity, CropQuality PendingQuality,
    double PendingSizeCm, long LastProcessedDay, int Version);

/// <summary>
/// Estado persistente da pesca: coleção com metadados, equipamento acoplado, contador de
/// encontros, capturas pendentes e covos com estados explícitos. Vive no Game como bloco
/// aditivo do save; o catálogo e as regras de conteúdo pertencem ao Game.
/// </summary>
internal sealed class FishingState
{
    public const int MaximumPendingCatches = 8;
    public const int CrabPotDataVersion = 1;

    private readonly Dictionary<string, FishingCatchRecord> _records = new(StringComparer.Ordinal);
    private readonly List<CrabPotState> _crabPots = new();
    private readonly List<FishingPendingCatch> _pendingCatches = new();

    public IReadOnlyDictionary<string, FishingCatchRecord> Records => _records;
    public IReadOnlyList<CrabPotState> CrabPots => _crabPots;
    public IReadOnlyList<FishingPendingCatch> PendingCatches => _pendingCatches;
    public long EncounterCounter { get; private set; }
    public long Attempts { get; private set; }
    public long Escapes { get; private set; }
    public int NextCrabPotId { get; private set; } = 1;
    public string? EquippedRodItemId { get; private set; }
    public string? AttachedBaitItemId { get; private set; }
    public string? AttachedTackleItemId { get; private set; }

    public static FishingState CreateEmpty() => new();

    public long PeekNextEncounterCounter => EncounterCounter + 1;

    public long CommitNextEncounter()
    {
        if (EncounterCounter == long.MaxValue) throw new InvalidOperationException("O contador de encontros atingiu o limite.");
        EncounterCounter++;
        return EncounterCounter;
    }

    public void RecordAttempt()
    {
        if (Attempts == long.MaxValue) throw new InvalidOperationException("O contador de tentativas atingiu o limite.");
        Attempts++;
    }

    public void RecordEscape()
    {
        if (Escapes == long.MaxValue) throw new InvalidOperationException("O contador de fugas atingiu o limite.");
        Escapes++;
    }

    public bool TryEquipRod(string itemId, FishingCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        if (!catalog.TryGetRod(itemId, out FishingRodDefinition? rod) || rod is null) return false;
        EquippedRodItemId = itemId;
        if (AttachedBaitItemId is not null && !RodAllowsBait(rod, catalog, AttachedBaitItemId))
            AttachedBaitItemId = null;
        if (AttachedTackleItemId is not null && !RodAllowsTackle(rod, catalog, AttachedTackleItemId))
            AttachedTackleItemId = null;
        return true;
    }

    public bool TryAttachBait(string itemId, FishingCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        if (EquippedRodItemId is null || !catalog.TryGetRod(EquippedRodItemId, out FishingRodDefinition? rod)
            || rod is null || !catalog.TryGetBait(itemId, out _) || !RodAllowsBait(rod, catalog, itemId))
            return false;
        AttachedBaitItemId = itemId;
        return true;
    }

    public bool TryAttachTackle(string itemId, FishingCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        if (EquippedRodItemId is null || !catalog.TryGetRod(EquippedRodItemId, out FishingRodDefinition? rod)
            || rod is null || !catalog.TryGetTackle(itemId, out _) || !RodAllowsTackle(rod, catalog, itemId))
            return false;
        AttachedTackleItemId = itemId;
        return true;
    }

    public bool DetachBait()
    {
        if (AttachedBaitItemId is null) return false;
        AttachedBaitItemId = null;
        return true;
    }

    public bool DetachTackle()
    {
        if (AttachedTackleItemId is null) return false;
        AttachedTackleItemId = null;
        return true;
    }

    private static bool RodAllowsBait(FishingRodDefinition rod, FishingCatalog catalog, string baitId)
    {
        if (!rod.AllowsBait || !catalog.TryGetBait(baitId, out _)) return false;
        return rod.AllowedBaits.Length == 0 || Array.IndexOf(rod.AllowedBaits, baitId) >= 0;
    }

    private static bool RodAllowsTackle(FishingRodDefinition rod, FishingCatalog catalog, string tackleId) =>
        rod.TackleSlots > 0 && catalog.TryGetTackle(tackleId, out _);

    public FishingCatchUpdate RecordCatch(string itemId, double sizeCm, CropQuality quality) =>
        RecordCatch(itemId, sizeCm, quality, string.Empty, 0, FishingCatchMethod.Rod);

    public FishingCatchUpdate RecordCatch(string itemId, double sizeCm, CropQuality quality,
        string regionId, long day, FishingCatchMethod method)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(itemId);
        ArgumentNullException.ThrowIfNull(regionId);
        if (!double.IsFinite(sizeCm) || sizeCm < 0) throw new ArgumentOutOfRangeException(nameof(sizeCm));
        if (quality is < CropQuality.Normal or > CropQuality.Iridium)
            throw new ArgumentOutOfRangeException(nameof(quality));
        if (day < 0) throw new ArgumentOutOfRangeException(nameof(day));
        if (method is < FishingCatchMethod.Rod or > FishingCatchMethod.CrabPot)
            throw new ArgumentOutOfRangeException(nameof(method));
        if (_records.TryGetValue(itemId, out FishingCatchRecord? existing))
        {
            bool newSize = sizeCm > existing.LargestSizeCm;
            bool newQuality = quality > existing.BestQuality;
            bool better = newSize || newQuality;
            _records[itemId] = existing with
            {
                CaughtCount = checked(existing.CaughtCount + 1),
                LargestSizeCm = Math.Max(existing.LargestSizeCm, sizeCm),
                BestQuality = newQuality ? quality : existing.BestQuality,
                LastCaughtDay = Math.Max(existing.LastCaughtDay, day),
                BestRegionId = better && regionId.Length > 0 ? regionId : existing.BestRegionId,
                BestMethod = better ? method : existing.BestMethod,
            };
            return new FishingCatchUpdate(false, newSize, newQuality);
        }
        _records[itemId] = new FishingCatchRecord(itemId, 1, sizeCm, quality, day, day,
            regionId, regionId, method, method);
        return new FishingCatchUpdate(true, true, true);
    }

    public bool AddPendingCatch(FishingPendingCatch pending)
    {
        ArgumentNullException.ThrowIfNull(pending);
        if (_pendingCatches.Count >= MaximumPendingCatches) return false;
        _pendingCatches.Add(pending);
        return true;
    }

    public bool RemovePendingCatchAt(int index)
    {
        if ((uint)index >= (uint)_pendingCatches.Count) return false;
        _pendingCatches.RemoveAt(index);
        return true;
    }

    public CrabPotState? FindPot(string mapId, int x, int y)
    {
        for (int index = 0; index < _crabPots.Count; index++)
        {
            CrabPotState pot = _crabPots[index];
            if (pot.X == x && pot.Y == y && string.Equals(pot.MapId, mapId, StringComparison.Ordinal))
                return pot;
        }
        return null;
    }

    public bool TryAddCrabPot(string mapId, int x, int y) =>
        TryAddCrabPot(mapId, x, y, string.Empty, 1, out _);

    public bool TryAddCrabPot(string mapId, int x, int y, string regionId, int depth,
        out CrabPotState? pot)
    {
        pot = null;
        ArgumentException.ThrowIfNullOrWhiteSpace(mapId);
        ArgumentNullException.ThrowIfNull(regionId);
        if (_crabPots.Count >= FishingSaveData.MaximumCrabPots) return false;
        if (x < 0 || y < 0 || depth < 1 || FindPot(mapId, x, y) is not null) return false;
        if (NextCrabPotId == int.MaxValue) return false;
        var created = new CrabPotState(NextCrabPotId++, mapId, x, y, regionId, depth,
            CrabPotPhase.Empty, null, null, 0, CropQuality.Normal, 0, -1, CrabPotDataVersion);
        _crabPots.Add(created);
        pot = created;
        return true;
    }

    public bool TryBaitCrabPot(string mapId, int x, int y, string baitItemId, FishingCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        if (!catalog.TryGetBait(baitItemId, out _)) return false;
        for (int index = 0; index < _crabPots.Count; index++)
        {
            CrabPotState pot = _crabPots[index];
            if (pot.X != x || pot.Y != y || !string.Equals(pot.MapId, mapId, StringComparison.Ordinal)) continue;
            if (pot.Phase != CrabPotPhase.Empty) return false;
            _crabPots[index] = pot with
            {
                Phase = CrabPotPhase.Waiting, BaitItemId = baitItemId, LastProcessedDay = -1,
            };
            return true;
        }
        return false;
    }

    public bool ClearPotPending(string mapId, int x, int y)
    {
        for (int index = 0; index < _crabPots.Count; index++)
        {
            CrabPotState pot = _crabPots[index];
            if (pot.X != x || pot.Y != y || !string.Equals(pot.MapId, mapId, StringComparison.Ordinal)) continue;
            if (pot.PendingItemId is null) return false;
            _crabPots[index] = pot with
            {
                Phase = CrabPotPhase.Empty, PendingItemId = null, PendingQuantity = 0,
                PendingQuality = CropQuality.Normal, PendingSizeCm = 0,
            };
            return true;
        }
        return false;
    }

    public bool TryRemoveCrabPot(string mapId, int x, int y, out CrabPotState? pot)
    {
        pot = null;
        for (int index = 0; index < _crabPots.Count; index++)
        {
            CrabPotState candidate = _crabPots[index];
            if (candidate.X != x || candidate.Y != y
                || !string.Equals(candidate.MapId, mapId, StringComparison.Ordinal)) continue;
            pot = candidate;
            _crabPots.RemoveAt(index);
            return true;
        }
        return false;
    }

    public FishingSaveData Capture()
    {
        FishingCatchRecordSaveData[] records = _records.Values
            .OrderBy(record => record.ItemId, StringComparer.Ordinal)
            .Select(record => new FishingCatchRecordSaveData
            {
                ItemId = record.ItemId,
                CaughtCount = record.CaughtCount,
                LargestSizeCm = record.LargestSizeCm,
                BestQuality = record.BestQuality,
                FirstCaughtDay = record.FirstCaughtDay,
                LastCaughtDay = record.LastCaughtDay,
                FirstRegionId = record.FirstRegionId.Length == 0 ? null : record.FirstRegionId,
                BestRegionId = record.BestRegionId.Length == 0 ? null : record.BestRegionId,
                FirstMethod = record.FirstMethod,
                BestMethod = record.BestMethod,
            })
            .ToArray();
        CrabPotSaveData[] pots = _crabPots
            .OrderBy(pot => pot.MapId, StringComparer.Ordinal).ThenBy(pot => pot.Y).ThenBy(pot => pot.X)
            .Select(pot => new CrabPotSaveData
            {
                Id = pot.Id, MapId = pot.MapId, X = pot.X, Y = pot.Y,
                RegionId = pot.RegionId.Length == 0 ? null : pot.RegionId, Depth = pot.Depth,
                Phase = pot.Phase, BaitItemId = pot.BaitItemId, PendingItemId = pot.PendingItemId,
                PendingQuantity = pot.PendingQuantity, PendingQuality = pot.PendingQuality,
                PendingSizeCm = pot.PendingSizeCm, LastProcessedDay = pot.LastProcessedDay,
                Version = pot.Version,
            })
            .ToArray();
        FishingPendingCatchSaveData[] pending = _pendingCatches
            .Select(entry => new FishingPendingCatchSaveData
            {
                SpeciesItemId = entry.SpeciesItemId, SizeCm = entry.SizeCm, Quality = entry.Quality,
                Perfect = entry.Perfect, RegionId = entry.RegionId, Day = entry.Day,
                Method = entry.Method, TreasureItemId = entry.TreasureItemId,
            })
            .ToArray();
        return new FishingSaveData
        {
            Records = records,
            EncounterCounter = EncounterCounter,
            CrabPots = pots,
            PendingCatches = pending,
            EquippedRodId = EquippedRodItemId,
            AttachedBaitItemId = AttachedBaitItemId,
            AttachedTackleItemId = AttachedTackleItemId,
            Attempts = Attempts,
            Escapes = Escapes,
            NextCrabPotId = NextCrabPotId,
        };
    }

    public FishingState Clone()
    {
        FishingState clone = new();
        foreach ((string key, FishingCatchRecord value) in _records) clone._records[key] = value;
        clone._crabPots.AddRange(_crabPots);
        clone._pendingCatches.AddRange(_pendingCatches);
        clone.EncounterCounter = EncounterCounter;
        clone.Attempts = Attempts;
        clone.Escapes = Escapes;
        clone.NextCrabPotId = NextCrabPotId;
        clone.EquippedRodItemId = EquippedRodItemId;
        clone.AttachedBaitItemId = AttachedBaitItemId;
        clone.AttachedTackleItemId = AttachedTackleItemId;
        return clone;
    }

    public static FishingState Restore(FishingSaveData? data, FishingCatalog catalog,
        FishingWaterResolver resolver, ItemCatalog items)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(resolver);
        ArgumentNullException.ThrowIfNull(items);
        var state = new FishingState();
        if (data is null) return state;
        data.ValidateStructure();
        if (data.EquippedRodId is not null)
        {
            if (!catalog.TryGetRod(data.EquippedRodId, out _) || !items.TryGet(data.EquippedRodId, out _))
                throw new InvalidDataException($"A vara equipada '{data.EquippedRodId}' não existe no catálogo.");
            state.EquippedRodItemId = data.EquippedRodId;
        }
        if (data.AttachedBaitItemId is not null)
        {
            if (!catalog.TryGetBait(data.AttachedBaitItemId, out _)
                || !items.TryGet(data.AttachedBaitItemId, out _))
                throw new InvalidDataException($"A isca acoplada '{data.AttachedBaitItemId}' não existe no catálogo.");
            state.AttachedBaitItemId = data.AttachedBaitItemId;
        }
        if (data.AttachedTackleItemId is not null)
        {
            if (!catalog.TryGetTackle(data.AttachedTackleItemId, out _)
                || !items.TryGet(data.AttachedTackleItemId, out _))
                throw new InvalidDataException($"O acessório acoplado '{data.AttachedTackleItemId}' não existe no catálogo.");
            state.AttachedTackleItemId = data.AttachedTackleItemId;
        }
        if (state.EquippedRodItemId is not null)
        {
            if (state.AttachedBaitItemId is not null
                && !state.TryAttachBait(state.AttachedBaitItemId, catalog))
                throw new InvalidDataException("A isca salva é incompatível com a vara equipada.");
            if (state.AttachedTackleItemId is not null
                && !state.TryAttachTackle(state.AttachedTackleItemId, catalog))
                throw new InvalidDataException("O acessório salvo é incompatível com a vara equipada.");
        }
        else if (state.AttachedBaitItemId is not null || state.AttachedTackleItemId is not null)
        {
            throw new InvalidDataException("Há equipamento acoplado sem vara equipada.");
        }

        var regionIds = catalog.Regions.Select(region => region.Id).ToHashSet(StringComparer.Ordinal);
        foreach (FishingCatchRecordSaveData record in data.Records!)
        {
            if (!catalog.TryGetSpecies(record.ItemId!, out FishingSpeciesDefinition? species)
                || species is null || !species.IsCatch)
                throw new InvalidDataException($"O registro de pesca '{record.ItemId}' não é uma espécie pescável do catálogo.");
            if (!items.TryGet(record.ItemId!, out _))
                throw new InvalidDataException($"O registro de pesca '{record.ItemId}' referencia item inexistente.");
            if (record.LargestSizeCm > species.MaxSizeCm + 0.05)
                throw new InvalidDataException($"O tamanho registrado para '{record.ItemId}' excede o máximo da espécie.");
            if (record.FirstRegionId is not null && !regionIds.Contains(record.FirstRegionId))
                throw new InvalidDataException($"O registro '{record.ItemId}' referencia região desconhecida.");
            if (record.BestRegionId is not null && !regionIds.Contains(record.BestRegionId))
                throw new InvalidDataException($"O registro '{record.ItemId}' referencia região desconhecida.");
            if (record.FirstCaughtDay > record.LastCaughtDay)
                throw new InvalidDataException($"O registro '{record.ItemId}' tem datas invertidas.");
            state._records[record.ItemId!] = new FishingCatchRecord(record.ItemId!, record.CaughtCount,
                record.LargestSizeCm, record.BestQuality, record.FirstCaughtDay, record.LastCaughtDay,
                record.FirstRegionId ?? string.Empty, record.BestRegionId ?? string.Empty,
                record.FirstMethod, record.BestMethod);
        }
        foreach (FishingPendingCatchSaveData pending in data.PendingCatches ?? [])
        {
            if (!catalog.TryGetSpecies(pending.SpeciesItemId!, out FishingSpeciesDefinition? species)
                || species is null)
                throw new InvalidDataException($"A captura pendente '{pending.SpeciesItemId}' não pertence ao catálogo de pesca.");
            if (!items.TryGet(pending.SpeciesItemId!, out _))
                throw new InvalidDataException($"A captura pendente '{pending.SpeciesItemId}' referencia item inexistente.");
            if (pending.TreasureItemId is not null
                && (!catalog.TreasureLoot.Any(entry => string.Equals(entry.ItemId, pending.TreasureItemId,
                    StringComparison.Ordinal)) || !items.TryGet(pending.TreasureItemId, out _)))
                throw new InvalidDataException($"A captura pendente contém tesouro inválido: '{pending.TreasureItemId}'.");
            if (!regionIds.Contains(pending.RegionId!))
                throw new InvalidDataException($"A captura pendente referencia região desconhecida: '{pending.RegionId}'.");
            state._pendingCatches.Add(new FishingPendingCatch(pending.SpeciesItemId!, pending.SizeCm,
                pending.Quality, pending.Perfect, pending.RegionId!, pending.Day, pending.Method,
                pending.TreasureItemId));
        }

        var potIds = new HashSet<int>();
        int nextId = data.NextCrabPotId is > 0 ? data.NextCrabPotId.Value : 1;
        foreach (CrabPotSaveData pot in data.CrabPots!)
        {
            if (!resolver.IsWater(pot.MapId!, pot.X, pot.Y)
                || !resolver.TryResolve(pot.MapId!, pot.X, pot.Y, out FishingWaterTarget target)
                || target.Depth > 1)
                throw new InvalidDataException($"O covo salvo em '{pot.MapId}' ({pot.X},{pot.Y}) não está em água rasa válida.");
            string regionId = pot.RegionId ?? string.Empty;
            if (regionId.Length == 0) regionId = target.RegionId;
            else if (!string.Equals(regionId, target.RegionId, StringComparison.Ordinal))
                throw new InvalidDataException($"O covo salvo em '{pot.MapId}' ({pot.X},{pot.Y}) tem região incompatível.");
            CrabPotPhase phase = pot.Phase
                ?? (pot.PendingItemId is not null ? CrabPotPhase.Ready : CrabPotPhase.Empty);
            if (pot.PendingItemId is not null
                && (!items.TryGet(pot.PendingItemId, out ItemDefinition? pendingItem) || pendingItem is null
                    || !pendingItem.IsFishingCatch))
                throw new InvalidDataException($"O covo salvo contém loot inválido: '{pot.PendingItemId}'.");
            if (phase == CrabPotPhase.Ready && pot.PendingItemId is null)
                throw new InvalidDataException("Um covo pronto precisa declarar o item pendente.");
            if (phase == CrabPotPhase.Empty && pot.PendingItemId is not null)
                throw new InvalidDataException("Um covo vazio não pode conter loot pendente.");
            if (phase == CrabPotPhase.Waiting && (pot.BaitItemId is null || !catalog.TryGetBait(pot.BaitItemId, out _)))
                throw new InvalidDataException("Um covo aguardando precisa de isca válida.");
            if (phase == CrabPotPhase.Waiting && pot.PendingItemId is not null)
                throw new InvalidDataException("Um covo aguardando não pode conter loot pendente.");
            if (phase is CrabPotPhase.Empty or CrabPotPhase.Ready && pot.BaitItemId is not null)
                throw new InvalidDataException($"Um covo {phase} não pode manter isca.");
            if (pot.BaitItemId is not null && !catalog.TryGetBait(pot.BaitItemId, out _))
                throw new InvalidDataException($"O covo salvo contém isca inválida: '{pot.BaitItemId}'.");
            double pendingSize = pot.PendingSizeCm;
            CropQuality pendingQuality = pot.PendingQuality;
            if (pot.PendingItemId is not null
                && catalog.TryGetSpecies(pot.PendingItemId, out FishingSpeciesDefinition? lootSpecies)
                && lootSpecies is not null && lootSpecies.IsCatch)
            {
                if (pendingSize > lootSpecies.MaxSizeCm + 0.05)
                    throw new InvalidDataException("O covo salvo tem tamanho de captura acima do máximo.");
            }
            int quantity = pot.PendingQuantity;
            if (pot.PendingItemId is not null && quantity == 0) quantity = 1;
            int id = pot.Id ?? 0;
            if (id <= 0)
            {
                while (potIds.Contains(nextId)) nextId++;
                id = nextId++;
            }
            if (!potIds.Add(id))
                throw new InvalidDataException($"O covo salvo repete o identificador {id}.");
            state._crabPots.Add(new CrabPotState(id, pot.MapId!, pot.X, pot.Y, regionId,
                pot.Depth > 0 ? pot.Depth : target.Depth, phase, pot.BaitItemId,
                pot.PendingItemId, quantity, pendingQuality, pendingSize, pot.LastProcessedDay,
                pot.Version > 0 ? pot.Version : CrabPotDataVersion));
        }
        state.EncounterCounter = data.EncounterCounter;
        state.Attempts = data.Attempts;
        state.Escapes = data.Escapes;
        int maxId = state._crabPots.Count == 0 ? 0 : state._crabPots.Max(pot => pot.Id);
        state.NextCrabPotId = Math.Max(Math.Max(nextId, data.NextCrabPotId ?? 1), maxId + 1);
        return state;
    }

    /// <summary>
    /// Produz o estado do próximo dia sem mutar o atual: apenas covos Waiting com isca válida e
    /// ainda não processados neste dia consomem a isca e rolam loot determinístico. Sem captura o
    /// covo volta a Empty; com captura fica Ready e não é reprocessado até coleta e nova isca.
    /// </summary>
    public FishingState AdvanceDay(FishingCatalog catalog, long day, int seasonIndex, WeatherKind weather,
        ulong? worldSeed = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        FishingState next = Clone();
        ulong seed = worldSeed ?? catalog.WorldSeed;
        for (int index = 0; index < next._crabPots.Count; index++)
        {
            CrabPotState pot = next._crabPots[index];
            if (pot.Phase != CrabPotPhase.Waiting || pot.BaitItemId is null) continue;
            if (pot.LastProcessedDay >= day) continue;
            string loot = FishingEncounterRules.SelectCrabPotLoot(catalog.CrabPot, day, pot.MapId, pot.X,
                pot.Y, seed, seasonIndex, weather, out bool caught, pot.Id, day);
            if (!caught)
            {
                next._crabPots[index] = pot with
                {
                    Phase = CrabPotPhase.Empty, BaitItemId = null, LastProcessedDay = day,
                    PendingItemId = null, PendingQuantity = 0, PendingQuality = CropQuality.Normal,
                    PendingSizeCm = 0,
                };
                continue;
            }
            double sizeCm = 0;
            CropQuality quality = CropQuality.Normal;
            if (catalog.TryGetSpecies(loot, out FishingSpeciesDefinition? species)
                && species is not null && species.IsCatch)
            {
                ulong sizeSeed = FishingEncounterRules.CreatePotSeed(seed, day, pot.MapId, pot.X, pot.Y,
                    pot.Id, day);
                sizeCm = FishingEncounterRules.RollSize(species, sizeSeed);
                quality = FishingEncounterRules.ComputeBaseQuality(sizeCm, species);
            }
            next._crabPots[index] = pot with
            {
                Phase = CrabPotPhase.Ready, BaitItemId = null, PendingItemId = loot,
                PendingQuantity = 1, PendingQuality = quality, PendingSizeCm = sizeCm,
                LastProcessedDay = day,
            };
        }
        return next;
    }
}
