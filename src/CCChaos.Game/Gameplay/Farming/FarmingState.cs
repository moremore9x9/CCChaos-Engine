namespace CCChaos.Game.Farming;

internal static class FarmingSaveLimits
{
    public const int MaximumAreas = 32;
    public const int MaximumTiles = 4096;
}

internal sealed record CropSaveData
{
    public required string CropId { get; init; }
    public required int Phase { get; init; }
    public required int DaysInPhase { get; init; }
    public bool IsRegrowing { get; init; }
    public int RegrowDaysRemaining { get; init; }
    /// <summary>Ausente em saves anteriores; o valor padrão preserva culturas vivas.</summary>
    public bool IsDead { get; init; }
}

internal sealed record FarmTileSaveData
{
    public required int TileX { get; init; }
    public required int TileY { get; init; }
    public bool IsTilled { get; init; }
    public bool IsWatered { get; init; }
    public string? FertilizerId { get; init; }
    public CropSaveData? Crop { get; init; }
}

internal sealed record FarmAreaSaveData
{
    public required string AreaId { get; init; }
    public required FarmTileSaveData[] Tiles { get; init; }
}

/// <summary>
/// DTO de farming pronto para ser embutido no save principal em etapa posterior. Não é um
/// arquivo de save separado e sua restauração valida tudo antes de devolver uma sessão nova.
/// </summary>
internal sealed record FarmingStateSaveData
{
    public required long LastProcessedDay { get; init; }
    public required InventorySaveData Inventory { get; init; }
    public FarmAreaSaveData[]? Areas { get; init; } = [];
}

internal readonly record struct FarmTileKey(string AreaId, int TileX, int TileY);

/// <summary>
/// Estado persistente de farming: inventário, último dia processado e células alteradas.
/// Não possui textura, câmera, input ou estado de cena.
/// </summary>
internal sealed class FarmingState
{
    private readonly Dictionary<FarmTileKey, FarmTileState> _tiles;

    public Inventory Inventory { get; }
    public long LastProcessedDay { get; private set; }
    public int Count => _tiles.Count;

    private FarmingState(Inventory inventory, long lastProcessedDay, Dictionary<FarmTileKey, FarmTileState> tiles)
    {
        Inventory = inventory;
        LastProcessedDay = lastProcessedDay;
        _tiles = tiles;
    }

    public static FarmingState CreateStarting(ItemCatalog items, long lastProcessedDay = 0, bool includeSword = true)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentOutOfRangeException.ThrowIfNegative(lastProcessedDay);
        return new FarmingState(Inventory.CreateStarting(items, includeSword), lastProcessedDay,
            new Dictionary<FarmTileKey, FarmTileState>());
    }

    public FarmTileState GetTile(string areaId, int tileX, int tileY)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(areaId);
        return _tiles.TryGetValue(new FarmTileKey(areaId, tileX, tileY), out FarmTileState? state)
            ? state
            : FarmTileState.Untilled;
    }

    public void SetTile(string areaId, int tileX, int tileY, FarmTileState state, CropCatalog crops,
        FarmlandCatalog farmland)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(areaId);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(crops);
        ArgumentNullException.ThrowIfNull(farmland);
        if (farmland.FindRegion(areaId, tileX, tileY) is null)
            throw new ArgumentOutOfRangeException(nameof(tileX), $"A célula ({tileX}, {tileY}) não pertence a farmland de '{areaId}'.");
        state.Validate(crops);

        var key = new FarmTileKey(areaId, tileX, tileY);
        if (state.IsDefault)
        {
            _tiles.Remove(key);
            return;
        }
        if (!_tiles.ContainsKey(key) && _tiles.Count >= FarmingSaveLimits.MaximumTiles)
            throw new InvalidOperationException($"O estado de farming excede {FarmingSaveLimits.MaximumTiles} células.");
        _tiles[key] = state;
    }

    /// <summary>
    /// Reconcilia o salto até o dia informado em uma única passagem pelas células. A rega é
    /// consumida no primeiro limite, então cada célula avança no máximo um passo; dias secos
    /// intermediários não repetem crescimento. O marcador assume o dia informado.
    /// </summary>
    public int AdvanceDay(long day, CropCatalog crops, Func<string, Calendar.AreaClimate>? areaClimate = null)
    {
        ArgumentNullException.ThrowIfNull(crops);
        if (day < LastProcessedDay)
            throw new ArgumentOutOfRangeException(nameof(day), "O dia não pode retroceder.");
        if (day == LastProcessedDay) return 0;

        long eventDay = LastProcessedDay + 1;
        int previousSeason = Calendar.GameDate.FromDayIndex(eventDay - 1).SeasonIndex;
        int nextSeason = Calendar.GameDate.FromDayIndex(eventDay).SeasonIndex;
        bool seasonChanged = eventDay > 0 && nextSeason != previousSeason;

        var changes = new List<KeyValuePair<FarmTileKey, FarmTileState>>();
        foreach (KeyValuePair<FarmTileKey, FarmTileState> pair in _tiles)
        {
            FarmTileState next = pair.Value.AdvanceDay(crops, pair.Key.AreaId,
                pair.Key.TileX, pair.Key.TileY, eventDay);
            bool seasonBoundaryIsOutdoor = seasonChanged
                && areaClimate is not null
                && areaClimate(pair.Key.AreaId) == Calendar.AreaClimate.Outdoor;
            if (seasonBoundaryIsOutdoor)
            {
                if (next.Crop is not CropState crop)
                {
                    // Fertilizante externo em solo vazio também expira.
                    next = next with { FertilizerId = null };
                }
                else
                {
                    CropDefinition definition = crops.Get(crop.CropId);
                    // Cultura pronta para colher não é preservada só porque a espécie aceita a
                    // estação seguinte: na virada externa ela seca e o fertilizante expira.
                    bool survives = !crop.IsDead
                        && definition.GrowsInSeason(nextSeason)
                        && !crop.IsMature(definition, next.FertilizerId);
                    if (!survives)
                    {
                        // A planta seca permanece removível; fertilizante sazonal não é
                        // confundido com a remoção manual do solo.
                        next = next with
                        {
                            Crop = crop.IsDead ? crop : crop.Wither(),
                            FertilizerId = null,
                        };
                    }
                }
            }
            if (next != pair.Value) changes.Add(new KeyValuePair<FarmTileKey, FarmTileState>(pair.Key, next));
        }
        foreach (KeyValuePair<FarmTileKey, FarmTileState> change in changes)
            if (change.Value.IsDefault) _tiles.Remove(change.Key);
            else _tiles[change.Key] = change.Value;

        LastProcessedDay = day;
        return changes.Count;
    }

    public void WaterOutdoorSoil(IReadOnlyList<MapAssets.Definition> maps)
    {
        var outdoor = new HashSet<string>(StringComparer.Ordinal);
        foreach (MapAssets.Definition map in maps)
            if (map.Climate == Calendar.AreaClimate.Outdoor) outdoor.Add(map.Id);
        var dry = new List<FarmTileKey>();
        foreach (var pair in _tiles)
            if (pair.Value.IsTilled && !pair.Value.IsWatered && outdoor.Contains(pair.Key.AreaId))
                dry.Add(pair.Key);
        foreach (FarmTileKey key in dry) _tiles[key] = _tiles[key].Water();
    }

    public FarmingStateSaveData CaptureState()
    {
        List<FarmAreaSaveData> areas = _tiles
            .GroupBy(pair => pair.Key.AreaId, StringComparer.Ordinal)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => new FarmAreaSaveData
            {
                AreaId = group.Key,
                Tiles = group
                    .OrderBy(pair => pair.Key.TileY)
                    .ThenBy(pair => pair.Key.TileX)
                    .Select(pair => ToSaveData(pair.Key, pair.Value))
                    .ToArray(),
            })
            .ToList();

        return new FarmingStateSaveData
        {
            LastProcessedDay = LastProcessedDay,
            Inventory = Inventory.CaptureState(),
            Areas = areas.ToArray(),
        };
    }

    /// <summary>Valida o DTO completo antes de construir qualquer estado substituto.</summary>
    public static FarmingState Restore(FarmingStateSaveData data, ItemCatalog items, CropCatalog crops,
        FarmlandCatalog farmland)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(crops);
        ArgumentNullException.ThrowIfNull(farmland);
        if (data.LastProcessedDay < 0)
            throw new InvalidDataException("O último dia processado não pode ser negativo.");
        if (data.Inventory is null)
            throw new InvalidDataException("O inventário salvo é obrigatório.");

        Inventory inventory = Inventory.Restore(data.Inventory, items);
        FarmAreaSaveData[] areas = data.Areas ?? [];
        if (areas.Length > FarmingSaveLimits.MaximumAreas)
            throw new InvalidDataException($"O save de farming excede {FarmingSaveLimits.MaximumAreas} áreas.");

        var tiles = new Dictionary<FarmTileKey, FarmTileState>();
        var areaIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (FarmAreaSaveData area in areas)
        {
            if (area is null) throw new InvalidDataException("O save de farming contém uma área nula.");
            if (string.IsNullOrWhiteSpace(area.AreaId))
                throw new InvalidDataException("O save de farming contém uma área sem id.");
            if (!areaIds.Add(area.AreaId))
                throw new InvalidDataException($"Área repetida no save de farming: '{area.AreaId}'.");
            if (!farmland.HasArea(area.AreaId))
                throw new InvalidDataException($"A área '{area.AreaId}' não possui farmland autorado.");
            if (area.Tiles is null)
                throw new InvalidDataException($"A área '{area.AreaId}' não declarou a coleção de células.");

            foreach (FarmTileSaveData tile in area.Tiles)
            {
                if (tile is null) throw new InvalidDataException("O save de farming contém uma célula nula.");
                if (tiles.Count >= FarmingSaveLimits.MaximumTiles)
                    throw new InvalidDataException($"O save de farming excede {FarmingSaveLimits.MaximumTiles} células.");
                var key = new FarmTileKey(area.AreaId, tile.TileX, tile.TileY);
                if (tiles.ContainsKey(key))
                    throw new InvalidDataException($"Célula repetida no save de farming: ({tile.TileX}, {tile.TileY}) em '{area.AreaId}'.");
                if (farmland.FindRegion(area.AreaId, tile.TileX, tile.TileY) is null)
                    throw new InvalidDataException($"A célula ({tile.TileX}, {tile.TileY}) está fora do farmland de '{area.AreaId}'.");

                FarmTileState state = FromSaveData(tile, crops);
                if (state.IsDefault)
                    throw new InvalidDataException($"A célula ({tile.TileX}, {tile.TileY}) não pode ser salva sem estado.");
                state.Validate(crops);
                tiles.Add(key, state);
            }
        }

        return new FarmingState(inventory, data.LastProcessedDay, tiles);
    }

    private static FarmTileState FromSaveData(FarmTileSaveData data, CropCatalog crops)
    {
        CropState? crop = null;
        if (data.Crop is not null)
        {
            if (!crops.TryGet(data.Crop.CropId, out _))
                throw new InvalidDataException($"O save referencia o cultivo desconhecido '{data.Crop.CropId}'.");
            crop = new CropState
            {
                CropId = data.Crop.CropId,
                Phase = data.Crop.Phase,
                DaysInPhase = data.Crop.DaysInPhase,
                IsRegrowing = data.Crop.IsRegrowing,
                RegrowDaysRemaining = data.Crop.RegrowDaysRemaining,
                IsDead = data.Crop.IsDead,
            };
        }
        return new FarmTileState
        {
            IsTilled = data.IsTilled,
            IsWatered = data.IsWatered,
            FertilizerId = data.FertilizerId,
            Crop = crop,
        };
    }

    private static FarmTileSaveData ToSaveData(FarmTileKey key, FarmTileState state) => new()
    {
        TileX = key.TileX,
        TileY = key.TileY,
        IsTilled = state.IsTilled,
        IsWatered = state.IsWatered,
        FertilizerId = state.FertilizerId,
        Crop = state.Crop is null ? null : new CropSaveData
        {
            CropId = state.Crop.CropId,
            Phase = state.Crop.Phase,
            DaysInPhase = state.Crop.DaysInPhase,
            IsRegrowing = state.Crop.IsRegrowing,
            RegrowDaysRemaining = state.Crop.RegrowDaysRemaining,
            IsDead = state.Crop.IsDead,
        },
    };
}
