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
    string? SecondaryMessage = null)
{
    public bool Succeeded => Status == FarmingActionStatus.Success;
}

/// <summary>
/// Transações puras de farming. Elas validam o estado antes de mutar o inventário e
/// devolvem a nova célula; nenhuma depende de input, cena ou GraphicsDevice.
/// </summary>
internal static class FarmingActions
{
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
        ItemCatalog items, CropCatalog crops, FarmingMessages messages)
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
        if (!cropState.IsMature(crop))
            return Failure(FarmingActionStatus.NotMature, tile, messages.NotMature);
        if (!items.TryGet(crop.ProduceItemId, out ItemDefinition? produce) || produce is null
            || produce.Category != ItemCategory.Produce)
            throw new InvalidDataException($"O produto '{crop.ProduceItemId}' do cultivo '{crop.Id}' é inválido.");
        if (!inventory.CanAdd(produce.Id, 1, items))
            return Failure(FarmingActionStatus.InventoryFull, tile, messages.InventoryFull);

        int added = inventory.Add(produce.Id, 1, items);
        if (added != 1) throw new InvalidOperationException("O inventário não aceitou a colheita validada.");

        CropState? next = crop.Regrows ? cropState.BeginRegrow(crop) : null;
        FarmTileState harvested = tile with { Crop = next };
        string message = string.Format(CultureInfo.InvariantCulture, messages.Harvested, crop.DisplayName);
        string? secondary = crop.RegrowDays is int regrowDays
            ? string.Format(CultureInfo.InvariantCulture, messages.Regrowing, crop.DisplayName, regrowDays)
            : null;
        return new FarmingActionResult(FarmingActionStatus.Success, harvested, message, produce.Id, 1, secondary);
    }

    private static FarmingActionResult Failure(FarmingActionStatus status, FarmTileState tile, string message) =>
        new(status, tile, message);
}
