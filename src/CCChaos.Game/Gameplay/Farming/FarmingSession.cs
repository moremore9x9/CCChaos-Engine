namespace CCChaos.Game.Farming;

/// <summary>
/// Coordena o estado persistente de farming com as transações puras. Não depende de cena, input,
/// GraphicsDevice ou UI; a apresentação apenas lê o estado e envia a seleção da hotbar.
/// </summary>
internal sealed class FarmingSession
{
    public FarmingState State { get; }
    public ItemCatalog Items { get; }
    public CropCatalog Crops { get; }
    public FarmlandCatalog Farmland { get; }
    public FarmingMessages Messages { get; }

    public Inventory Inventory => State.Inventory;
    public long LastProcessedDay => State.LastProcessedDay;

    private FarmingSession(FarmingState state, ItemCatalog items, CropCatalog crops,
        FarmlandCatalog farmland, FarmingMessages messages)
    {
        State = state;
        Items = items;
        Crops = crops;
        Farmland = farmland;
        Messages = messages;
    }

    public static FarmingSession CreateStarting(ItemCatalog items, CropCatalog crops,
        FarmlandCatalog farmland, FarmingMessages messages, long lastProcessedDay = 0)
    {
        ArgumentNullException.ThrowIfNull(messages);
        return new FarmingSession(FarmingState.CreateStarting(items, lastProcessedDay), items, crops,
            farmland, messages);
    }

    public static FarmingSession Restore(FarmingStateSaveData data, ItemCatalog items, CropCatalog crops,
        FarmlandCatalog farmland, FarmingMessages messages)
    {
        ArgumentNullException.ThrowIfNull(messages);
        return new FarmingSession(FarmingState.Restore(data, items, crops, farmland), items, crops,
            farmland, messages);
    }

    /// <summary>
    /// Cria ou restaura a sessão para o dia corrente do mundo. Saves legados começam no dia
    /// atual; um estado atrasado processa os limites pendentes; um estado à frente é rejeitado.
    /// </summary>
    public static FarmingSession RestoreForWorldDay(FarmingStateSaveData? data, ItemCatalog items,
        CropCatalog crops, FarmlandCatalog farmland, FarmingMessages messages, long currentDay)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(crops);
        ArgumentNullException.ThrowIfNull(farmland);
        ArgumentNullException.ThrowIfNull(messages);
        ArgumentOutOfRangeException.ThrowIfNegative(currentDay);
        FarmingSession session = data is null
            ? new FarmingSession(FarmingState.CreateStarting(items, currentDay, includeSword: false),
                items, crops, farmland, messages)
            : Restore(data, items, crops, farmland, messages);
        if (session.LastProcessedDay > currentDay)
            throw new InvalidDataException(
                $"O save de farming está no dia {session.LastProcessedDay}, à frente do dia do mundo {currentDay}.");
        session.AdvanceToDay(currentDay);
        return session;
    }

    /// <summary>
    /// Tenta devolver machado/picareta ausentes em saves anteriores ao 18B. É uma reconciliação
    /// de compatibilidade: não recria o kit inicial e não altera itens já existentes.
    /// </summary>
    public bool ReconcileLegacyTools() => Inventory.ReconcileLegacyTools(Items);

    /// <summary>
    /// Reconciliação única permitida no carregamento. Se o save já registra uma pendência,
    /// ela não é reinterpretada como nova oportunidade a cada F9/sono; somente um evento real
    /// de capacidade (por exemplo, plantar a última semente) tenta conceder as ferramentas.
    /// </summary>
    public bool ReconcileLegacyToolsOnLoad()
    {
        if (Inventory.ToolReconciliationPending) return true;
        return Inventory.ReconcileLegacyTools(Items);
    }

    public bool IsFarmland(string areaId, int tileX, int tileY) =>
        Farmland.FindRegion(areaId, tileX, tileY) is not null;

    /// <summary>Usado para impedir que props dinâmicos ocupem células farmáveis.</summary>
    public bool OverlapsFarmland(string areaId, int tileX, int tileY, int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        foreach (FarmRegionDefinition region in Farmland.Regions)
        {
            if (!string.Equals(region.AreaId, areaId, StringComparison.Ordinal)) continue;
            if (tileX < region.TileX + region.Width
                && tileX + width > region.TileX
                && tileY < region.TileY + region.Height
                && tileY + height > region.TileY)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Usa a ferramenta selecionada; a enxada prepara e o regador rega.</summary>
    public FarmingActionResult UseTool(string areaId, int tileX, int tileY, string? selectedItemId, bool rainWater = false)
    {
        if (!TryGetFarmTile(areaId, tileX, tileY, out FarmTileState tile))
            return Failure(FarmingActionStatus.NotFarmland, FarmTileState.Untilled, Messages.NotFarmland);

        if (selectedItemId is null || !Items.TryGet(selectedItemId, out ItemDefinition? item)
            || item is null || item.Category != ItemCategory.Tool)
        {
            return Failure(FarmingActionStatus.SelectTool, tile, Messages.SelectTool);
        }

        FarmingActionResult result = selectedItemId switch
        {
            FarmingItemIds.Hoe => FarmingActions.Till(tile, Messages),
            FarmingItemIds.WateringCan => FarmingActions.Water(tile, Messages),
            FarmingItemIds.Pickaxe => FarmingActions.UsePickaxe(tile, Messages),
            _ => Failure(FarmingActionStatus.SelectTool, tile, Messages.SelectTool),
        };
        if (result.Succeeded && rainWater && selectedItemId == FarmingItemIds.Hoe)
            result = result with { Tile = result.Tile.Water() };
        return Commit(areaId, tileX, tileY, result);
    }

    /// <summary>Planta a semente selecionada em uma célula preparada e vazia.</summary>
    public FarmingActionResult Plant(string areaId, int tileX, int tileY, string? selectedItemId)
    {
        if (!TryGetFarmTile(areaId, tileX, tileY, out FarmTileState tile))
            return Failure(FarmingActionStatus.NotFarmland, FarmTileState.Untilled, Messages.NotFarmland);

        if (selectedItemId is null || !Items.TryGet(selectedItemId, out ItemDefinition? item)
            || item is null || item.Category != ItemCategory.Seed)
        {
            return Failure(FarmingActionStatus.SelectSeed, tile, Messages.SelectSeed);
        }

        FarmingActionResult result = FarmingActions.Plant(tile, selectedItemId, Inventory, Items, Crops,
            Messages);
        result = Commit(areaId, tileX, tileY, result);
        // Consumir a última semente pode abrir um slot real; só esse evento de capacidade
        // tenta concluir a pendência legada, nunca um polling por update.
        if (result.Succeeded && Inventory.ToolReconciliationPending) Inventory.ReconcileLegacyTools(Items);
        return result;
    }

    /// <summary>Colhe o cultivo da célula alvo, independente do item selecionado.</summary>
    public FarmingActionResult ApplyFertilizer(string areaId, int tileX, int tileY, string fertilizerItemId)
    {
        ArgumentNullException.ThrowIfNull(areaId);
        ArgumentNullException.ThrowIfNull(fertilizerItemId);
        if (!TryGetFarmTile(areaId, tileX, tileY, out FarmTileState tile))
            return Failure(FarmingActionStatus.NotFarmland, FarmTileState.Untilled, Messages.NotFarmland);
        FarmingActionResult result = FarmingActions.ApplyFertilizer(tile, fertilizerItemId,
            Inventory, Items, Messages);
        return Commit(areaId, tileX, tileY, result);
    }

    public FarmingActionResult Harvest(string areaId, int tileX, int tileY)
    {
        if (!TryGetFarmTile(areaId, tileX, tileY, out FarmTileState tile))
            return Failure(FarmingActionStatus.NotFarmland, FarmTileState.Untilled, Messages.NotFarmland);

        CropQuality quality = CropQuality.Normal;
        if (tile.Crop is CropState crop)
            quality = CropQualityPolicy.Select(FarmingSkill.Level,
                (CropQuality)FertilizerCatalog.QualityLevel(tile.FertilizerId),
                FarmingQualityRandom.CreateRoller(areaId, tileX, tileY, State.LastProcessedDay,
                    crop.Phase));

        FarmingActionResult result = FarmingActions.Harvest(tile, Inventory, Items, Crops, Messages,
            quality);
        return Commit(areaId, tileX, tileY, result);
    }

    /// <summary>
    /// Reconcilia o estado com o dia corrente do SimulationClock. O salto é processado em
    /// lote: cada célula consome no máximo uma rega, portanto dias secos intermediários não
    /// repetem crescimento e um marcador antigo não gera um laço proporcional ao salto.
    /// Todos os tiles persistidos, inclusive de áreas inativas, são considerados.
    /// </summary>
    public int AdvanceToDay(long day, Func<string, Calendar.AreaClimate>? areaClimate = null)
    {
        if (day < LastProcessedDay)
            throw new ArgumentOutOfRangeException(nameof(day), "O dia não pode retroceder.");
        return day == LastProcessedDay ? 0 : State.AdvanceDay(day, Crops, areaClimate);
    }

    private bool TryGetFarmTile(string areaId, int tileX, int tileY, out FarmTileState tile)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(areaId);
        if (!IsFarmland(areaId, tileX, tileY))
        {
            tile = FarmTileState.Untilled;
            return false;
        }

        tile = State.GetTile(areaId, tileX, tileY);
        return true;
    }

    private FarmingActionResult Commit(string areaId, int tileX, int tileY, FarmingActionResult result)
    {
        if (result.Succeeded)
            State.SetTile(areaId, tileX, tileY, result.Tile, Crops, Farmland);
        return result;
    }

    private static FarmingActionResult Failure(FarmingActionStatus status, FarmTileState tile,
        string message) => new(status, tile, message);
}
