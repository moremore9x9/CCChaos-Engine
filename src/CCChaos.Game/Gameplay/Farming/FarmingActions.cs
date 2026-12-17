using System.Globalization;

namespace CCChaos.Game.Farming;

internal enum FarmingActionStatus
{
    Success,
    AlreadyTilled,
    NotTilled,
    AlreadyWatered,
    Occupied,
    SeedMissing,
    InvalidSeed,
    AlreadyFertilized,
    CannotFertilize,
    FertilizerMissing,
    InventoryFull,
    NothingToHarvest,
    NotMature,
    NotFarmland,
    SelectTool,
    SelectSeed,
}

internal readonly record struct FarmingActionResult(
    FarmingActionStatus Status,
    FarmTileState Tile,
    string Message,
    string? ItemId = null,
    int Quantity = 0,
    string? SecondaryMessage = null,
    CropQuality Quality = CropQuality.Normal)
{
    public bool Succeeded => Status == FarmingActionStatus.Success;
}

/// <summary>
/// Transações puras de farming. Elas validam o estado antes de mutar o inventário e
/// devolvem a nova célula; nenhuma depende de input, cena ou GraphicsDevice.
/// </summary>
internal static class FarmingActions
{
    /// <summary>Categorias que a ação contextual UseTool aceita; a resolução do alvo decide o efeito.</summary>
    public static bool AcceptsToolAction(ItemCategory category) =>
        category is ItemCategory.Tool or ItemCategory.Seed or ItemCategory.Fertilizer
            or ItemCategory.Sprinkler or ItemCategory.Sapling;

    public static FarmingActionResult Till(FarmTileState tile, FarmingMessages messages)
    {
        ArgumentNullException.ThrowIfNull(tile);
        ArgumentNullException.ThrowIfNull(messages);
        if (tile.Crop is not null)
            return Failure(FarmingActionStatus.Occupied, tile, messages.Occupied);
        if (tile.IsTilled)
            return Failure(FarmingActionStatus.AlreadyTilled, tile, messages.AlreadyTilled);
        return new FarmingActionResult(FarmingActionStatus.Success, tile.Till(), messages.Tilled);
    }

    public static FarmingActionResult Water(FarmTileState tile, FarmingMessages messages)
    {
        ArgumentNullException.ThrowIfNull(tile);
        ArgumentNullException.ThrowIfNull(messages);
        if (!tile.IsTilled)
            return Failure(FarmingActionStatus.NotTilled, tile, messages.NotTilled);
        if (tile.IsWatered)
            return Failure(FarmingActionStatus.AlreadyWatered, tile, messages.AlreadyWatered);
        return new FarmingActionResult(FarmingActionStatus.Success, tile.Water(), messages.Watered);
    }

    /// <summary>
    /// A picareta remove uma planta morta sem desfazer o solo. Em um tile vazio, desfaz o
    /// solo e remove seu fertilizante; plantas vivas continuam protegidas.
    /// </summary>
    public static FarmingActionResult UsePickaxe(FarmTileState tile, FarmingMessages messages)
    {
        ArgumentNullException.ThrowIfNull(tile);
        ArgumentNullException.ThrowIfNull(messages);
        if (tile.Crop is CropState { IsDead: true })
            return new FarmingActionResult(FarmingActionStatus.Success,
                tile with { Crop = null }, messages.CropRemoved);
        if (tile.Crop is not null)
            return Failure(FarmingActionStatus.Occupied, tile, messages.Occupied);
        if (!tile.IsTilled)
            return Failure(FarmingActionStatus.NotTilled, tile, messages.NotTilled);
        return new FarmingActionResult(FarmingActionStatus.Success, tile.Untill(), messages.SoilReset);
    }

    public static FarmingActionResult Plant(FarmTileState tile, string seedItemId, Inventory inventory,
        ItemCatalog items, CropCatalog crops, FarmingMessages messages)
    {
        ArgumentNullException.ThrowIfNull(tile);
        ArgumentException.ThrowIfNullOrWhiteSpace(seedItemId);
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(crops);
        ArgumentNullException.ThrowIfNull(messages);

        if (tile.Crop is not null)
            return Failure(FarmingActionStatus.Occupied, tile, messages.Occupied);
        if (!tile.IsTilled)
            return Failure(FarmingActionStatus.NotTilled, tile, messages.NotTilled);
        if (!items.TryGet(seedItemId, out ItemDefinition? seed) || seed is null
            || seed.Category != ItemCategory.Seed || seed.CropId is null
            || !crops.TryGet(seed.CropId, out CropDefinition? crop) || crop is null
            || crop.SeedItemId != seedItemId)
            return Failure(FarmingActionStatus.InvalidSeed, tile, messages.InvalidSeed);
        if (inventory.Count(seedItemId) < 1)
            return Failure(FarmingActionStatus.SeedMissing, tile, messages.SeedMissing);
        if (!inventory.Remove(seedItemId, 1, items))
            return Failure(FarmingActionStatus.SeedMissing, tile, messages.SeedMissing);

        string message = string.Format(CultureInfo.InvariantCulture, messages.Planted, crop.DisplayName);
        return new FarmingActionResult(FarmingActionStatus.Success, tile.Plant(crop), message);
    }

    public static FarmingActionResult Harvest(FarmTileState tile, Inventory inventory,
        ItemCatalog items, CropCatalog crops, FarmingMessages messages,
        CropQuality quality = CropQuality.Normal)
    {
        ArgumentNullException.ThrowIfNull(tile);
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(crops);
        ArgumentNullException.ThrowIfNull(messages);

        CropState? cropState = tile.Crop;
        if (cropState is null)
            return Failure(FarmingActionStatus.NothingToHarvest, tile, messages.NothingToHarvest);
        if (!crops.TryGet(cropState.CropId, out CropDefinition? crop) || crop is null)
            throw new InvalidDataException($"O cultivo salvo '{cropState.CropId}' não existe.");
        if (!tile.IsMature(crops))
            return Failure(FarmingActionStatus.NotMature, tile, messages.NotMature);
        if (!items.TryGet(crop.ProduceItemId, out ItemDefinition? produce) || produce is null
            || produce.Category != ItemCategory.Produce)
            throw new InvalidDataException($"O produto '{crop.ProduceItemId}' do cultivo '{crop.Id}' é inválido.");
        if (quality is < CropQuality.Normal or > CropQuality.Iridium)
            throw new ArgumentOutOfRangeException(nameof(quality));
        if (!inventory.CanAdd(produce.Id, 1, items, quality))
            return Failure(FarmingActionStatus.InventoryFull, tile, messages.InventoryFull);

        int added = inventory.Add(produce.Id, 1, items, quality);
        if (added != 1) throw new InvalidOperationException("O inventário não aceitou a colheita validada.");

        CropState? next = crop.Regrows ? cropState.BeginRegrow(crop, tile.FertilizerId) : null;
        FarmTileState harvested = tile with { Crop = next };
        string message = string.Format(CultureInfo.InvariantCulture, messages.Harvested, crop.DisplayName);
        string? secondary = crop.RegrowDays is int regrowDays
            ? string.Format(CultureInfo.InvariantCulture, messages.Regrowing, crop.DisplayName, regrowDays)
            : null;
        return new FarmingActionResult(FarmingActionStatus.Success, harvested, message, produce.Id, 1,
            secondary, quality);
    }

    /// <summary>
    /// Aplica um fertilizante ao solo preparado. A validação ocorre antes do consumo: uma
    /// tentativa inválida não gasta o item e um segundo fertilizante é rejeitado.
    /// </summary>
    public static FarmingActionResult ApplyFertilizer(FarmTileState tile, string fertilizerItemId,
        Inventory inventory, ItemCatalog items, FarmingMessages messages)
    {
        ArgumentNullException.ThrowIfNull(tile);
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(messages);
        if (string.IsNullOrWhiteSpace(fertilizerItemId)
            || !FertilizerCatalog.TryGet(fertilizerItemId, out FertilizerDefinition? fertilizer)
            || fertilizer is null
            || !items.TryGet(fertilizerItemId, out ItemDefinition? item)
            || item is null
            || item.Category != ItemCategory.Fertilizer)
            return Failure(FarmingActionStatus.FertilizerMissing, tile, messages.FertilizerMissing);
        if (!tile.IsTilled) return Failure(FarmingActionStatus.NotTilled, tile, messages.NotTilled);
        if (tile.FertilizerId is not null)
            return Failure(FarmingActionStatus.AlreadyFertilized, tile, messages.AlreadyFertilized);
        if (FertilizerCatalog.RequiresPreEmergence(fertilizer.Id)
            && tile.Crop is CropState crop
            && (crop.Phase != 0 || crop.DaysInPhase != 0))
            return Failure(FarmingActionStatus.CannotFertilize, tile, messages.CannotFertilize);
        if (inventory.Count(fertilizerItemId) < 1 || !inventory.Remove(fertilizerItemId, 1, items))
            return Failure(FarmingActionStatus.FertilizerMissing, tile, messages.FertilizerMissing);

        string message = string.Format(CultureInfo.InvariantCulture, messages.Fertilized, fertilizer.DisplayName);
        return new FarmingActionResult(FarmingActionStatus.Success, tile.WithFertilizer(fertilizerItemId), message);
    }

    private static FarmingActionResult Failure(FarmingActionStatus status, FarmTileState tile, string message) =>
        new(status, tile, message);
}
