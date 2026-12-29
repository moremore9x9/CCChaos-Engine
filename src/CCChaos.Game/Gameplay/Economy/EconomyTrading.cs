using CCChaos.Engine.Containers;
using CCChaos.Game.Containers;
using CCChaos.Game.Farming;

namespace CCChaos.Game.Economy;

internal enum EconomyTradeFailure
{
    None,
    InvalidItem,
    InvalidQuantity,
    NotBuyable,
    NotSellable,
    InvalidQuality,
    AlreadyOwned,
    InsufficientGold,
    InsufficientItems,
    InsufficientSpace,
    GoldLimitExceeded,
    StaleState,
}

internal readonly record struct EconomyTradeResult(
    EconomyTradeFailure Failure, long UnitPrice, long TotalPrice)
{
    public bool Succeeded => Failure == EconomyTradeFailure.None;
}

internal sealed record EconomyTradeAttempt(EconomyTradeResult Result, EconomyTradePlan? Plan);

/// <summary>
/// Plano de troca atômico: prepara a cópia do inventário e a carteira resultante sem tocar
/// no estado vivo. O commit confere a revisão esperada e publica o inventário uma única vez,
/// devolvendo a nova carteira; se a revisão mudou, nada é mutado nem devolvido.
/// </summary>
internal sealed class EconomyTradePlan
{
    private readonly Inventory _inventory;
    private readonly long _expectedRevision;
    private readonly InventorySlot[] _candidate;
    private readonly Wallet _updatedWallet;
    private bool _committed;

    internal EconomyTradePlan(Inventory inventory, long expectedRevision,
        InventorySlot[] candidate, Wallet updatedWallet)
    {
        _inventory = inventory;
        _expectedRevision = expectedRevision;
        _candidate = candidate;
        _updatedWallet = updatedWallet;
    }

    public EconomyTradeFailure Commit(out Wallet? updatedWallet)
    {
        if (_committed || _inventory.Revision != _expectedRevision)
        {
            updatedWallet = null;
            return EconomyTradeFailure.StaleState;
        }
        if (!_inventory.PublishMenuEdit(_expectedRevision, _candidate))
        {
            updatedWallet = null;
            return EconomyTradeFailure.StaleState;
        }
        _committed = true;
        updatedWallet = _updatedWallet;
        return EconomyTradeFailure.None;
    }
}

/// <summary>
/// Compra e venda diretas sobre o inventário do jogo. Usa a transação genérica de contêineres
/// da Engine para planejar as mudanças de pilhas e só publica inventário/carteira depois de
/// todas as validações; falha em qualquer etapa preserva itens e ouro integralmente.
/// </summary>
internal static class EconomyTrading
{
    private const string BuyReason = "buy";
    private const string SellReason = "sell";

    internal static EconomyTradeAttempt PrepareBuy(Inventory inventory, Wallet wallet, EconomyPricing pricing,
        ItemCatalog catalog, string itemId, int quantity, long progressionPercent = EconomyPricing.DefaultProgressionPercent)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(wallet);
        ArgumentNullException.ThrowIfNull(pricing);
        ArgumentNullException.ThrowIfNull(catalog);
        if (string.IsNullOrWhiteSpace(itemId))
            return Failed(EconomyTradeFailure.InvalidItem, 0, 0);
        if (!catalog.TryGet(itemId, out ItemDefinition? item) || item is null)
            return Failed(EconomyTradeFailure.InvalidItem, 0, 0);
        if (!pricing.TryGetItemPrice(itemId, out EconomyItemPrice? price) || price is null)
            return Failed(EconomyTradeFailure.InvalidItem, 0, 0);
        if (quantity <= 0)
            return Failed(EconomyTradeFailure.InvalidQuantity, 0, 0);
        if (item.IsBackpack)
            return Failed(EconomyTradeFailure.InvalidItem, 0, 0);
        if (!price.Buyable)
            return Failed(EconomyTradeFailure.NotBuyable, 0, 0);
        if (item.UsesSingleSlot && quantity != 1)
            return Failed(EconomyTradeFailure.InvalidQuantity, 0, 0);
        if (item.UsesSingleSlot && inventory.Count(itemId) > 0)
            return Failed(EconomyTradeFailure.AlreadyOwned, 0, 0);

        long unitPrice = pricing.GetBuyPrice(itemId, progressionPercent);
        Int128 wideTotal = (Int128)unitPrice * quantity;
        if (wideTotal > long.MaxValue)
            return Failed(EconomyTradeFailure.InsufficientGold, unitPrice, long.MaxValue);
        long totalPrice = (long)wideTotal;
        if (totalPrice > wallet.Gold)
            return Failed(EconomyTradeFailure.InsufficientGold, unitPrice, totalPrice);

        ItemContainer staging = BuildStaging(inventory, catalog);
        ContainerTransaction transaction = ContainerTransaction.Begin();
        ContainerOperationResult add = transaction.Add(staging, new ItemStack(itemId, quantity));
        if (!add.Succeeded)
            return Failed(MapFailure(add.Failure), unitPrice, totalPrice);
        ContainerCommitResult committed = transaction.Commit();
        if (!committed.Succeeded)
            return Failed(MapFailure(committed.Failure), unitPrice, totalPrice);
        if (!wallet.TryApply(-totalPrice, BuyReason, out Wallet? updatedWallet) || updatedWallet is null)
            return Failed(EconomyTradeFailure.InsufficientGold, unitPrice, totalPrice);

        var plan = new EconomyTradePlan(inventory, inventory.Revision, ReadStaging(staging), updatedWallet);
        return new EconomyTradeAttempt(
            new EconomyTradeResult(EconomyTradeFailure.None, unitPrice, totalPrice), plan);
    }

    internal static EconomyTradeAttempt PrepareSell(Inventory inventory, Wallet wallet, EconomyPricing pricing,
        ItemCatalog catalog, string itemId, int quantity, CropQuality quality = CropQuality.Normal,
        long progressionPercent = EconomyPricing.DefaultProgressionPercent)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(wallet);
        ArgumentNullException.ThrowIfNull(pricing);
        ArgumentNullException.ThrowIfNull(catalog);
        if (string.IsNullOrWhiteSpace(itemId))
            return Failed(EconomyTradeFailure.InvalidItem, 0, 0);
        if (!catalog.TryGet(itemId, out ItemDefinition? item) || item is null)
            return Failed(EconomyTradeFailure.InvalidItem, 0, 0);
        if (!pricing.TryGetItemPrice(itemId, out EconomyItemPrice? price) || price is null)
            return Failed(EconomyTradeFailure.InvalidItem, 0, 0);
        if (quantity <= 0)
            return Failed(EconomyTradeFailure.InvalidQuantity, 0, 0);
        if (!price.Sellable)
            return Failed(EconomyTradeFailure.NotSellable, 0, 0);
        if (quality is < CropQuality.Normal or > CropQuality.Iridium)
            return Failed(EconomyTradeFailure.InvalidQuality, 0, 0);
        if (!item.AllowsQuality && quality != CropQuality.Normal)
            return Failed(EconomyTradeFailure.InvalidQuality, 0, 0);

        long unitPrice = pricing.GetSellPrice(item.Category, itemId, quality, progressionPercent);
        Int128 wideTotal = (Int128)unitPrice * quantity;
        if (wideTotal > long.MaxValue)
            return Failed(EconomyTradeFailure.GoldLimitExceeded, unitPrice, long.MaxValue);
        long totalPrice = (long)wideTotal;

        int available = 0;
        foreach (InventorySlot slot in inventory.Slots)
        {
            if (slot.ItemId != itemId || slot.Quality != quality) continue;
            available = checked(available + slot.Quantity);
        }
        if (available < quantity)
            return Failed(EconomyTradeFailure.InsufficientItems, unitPrice, totalPrice);
        if ((Int128)wallet.Gold + totalPrice > wallet.MaximumGold)
            return Failed(EconomyTradeFailure.GoldLimitExceeded, unitPrice, totalPrice);

        ItemContainer staging = BuildStaging(inventory, catalog);
        ContainerTransaction transaction = ContainerTransaction.Begin();
        int remaining = quantity;
        for (int index = 0; index < inventory.Slots.Count && remaining > 0; index++)
        {
            InventorySlot slot = inventory.Slots[index];
            if (slot.IsEmpty || slot.ItemId != itemId || slot.Quality != quality) continue;
            int take = Math.Min(slot.Quantity, remaining);
            ContainerOperationResult remove = transaction.Remove(staging, index, take, out _);
            if (!remove.Succeeded || remove.Quantity != take)
                return Failed(MapFailure(remove.Failure), unitPrice, totalPrice);
            remaining -= take;
        }
        if (remaining != 0)
            return Failed(EconomyTradeFailure.InsufficientItems, unitPrice, totalPrice);
        ContainerCommitResult committed = transaction.Commit();
        if (!committed.Succeeded)
            return Failed(MapFailure(committed.Failure), unitPrice, totalPrice);
        if (!wallet.TryApply(totalPrice, SellReason, out Wallet? updatedWallet) || updatedWallet is null)
            return Failed(EconomyTradeFailure.GoldLimitExceeded, unitPrice, totalPrice);

        var plan = new EconomyTradePlan(inventory, inventory.Revision, ReadStaging(staging), updatedWallet);
        return new EconomyTradeAttempt(
            new EconomyTradeResult(EconomyTradeFailure.None, unitPrice, totalPrice), plan);
    }

    internal static EconomyTradeResult TryBuy(Inventory inventory, Wallet wallet, EconomyPricing pricing,
        ItemCatalog catalog, string itemId, int quantity, out Wallet? updatedWallet,
        long progressionPercent = EconomyPricing.DefaultProgressionPercent)
    {
        EconomyTradeAttempt attempt = PrepareBuy(inventory, wallet, pricing, catalog, itemId, quantity,
            progressionPercent);
        return CommitAttempt(attempt, out updatedWallet);
    }

    internal static EconomyTradeResult TrySell(Inventory inventory, Wallet wallet, EconomyPricing pricing,
        ItemCatalog catalog, string itemId, int quantity, out Wallet? updatedWallet,
        CropQuality quality = CropQuality.Normal,
        long progressionPercent = EconomyPricing.DefaultProgressionPercent)
    {
        EconomyTradeAttempt attempt = PrepareSell(inventory, wallet, pricing, catalog, itemId, quantity,
            quality, progressionPercent);
        return CommitAttempt(attempt, out updatedWallet);
    }

    private static EconomyTradeResult CommitAttempt(EconomyTradeAttempt attempt, out Wallet? updatedWallet)
    {
        if (attempt.Plan is null)
        {
            updatedWallet = null;
            return attempt.Result;
        }
        EconomyTradeFailure failure = attempt.Plan.Commit(out updatedWallet);
        return failure == EconomyTradeFailure.None
            ? attempt.Result
            : new EconomyTradeResult(failure, attempt.Result.UnitPrice, attempt.Result.TotalPrice);
    }

    private static EconomyTradeAttempt Failed(EconomyTradeFailure failure, long unitPrice, long totalPrice) =>
        new(new EconomyTradeResult(failure, unitPrice, totalPrice), null);

    private static EconomyTradeFailure MapFailure(ContainerTransactionFailure failure) => failure switch
    {
        ContainerTransactionFailure.None => EconomyTradeFailure.None,
        ContainerTransactionFailure.InvalidQuantity => EconomyTradeFailure.InvalidQuantity,
        ContainerTransactionFailure.MissingStack => EconomyTradeFailure.InsufficientItems,
        ContainerTransactionFailure.RejectedItem => EconomyTradeFailure.InvalidItem,
        ContainerTransactionFailure.IncompatibleStack => EconomyTradeFailure.InvalidItem,
        ContainerTransactionFailure.InsufficientCapacity => EconomyTradeFailure.InsufficientSpace,
        ContainerTransactionFailure.InsufficientQuantity => EconomyTradeFailure.InsufficientItems,
        ContainerTransactionFailure.StaleState => EconomyTradeFailure.StaleState,
        _ => EconomyTradeFailure.StaleState,
    };

    private static ItemContainer BuildStaging(Inventory inventory, ItemCatalog catalog)
    {
        var stacks = new ItemStack?[inventory.Slots.Count];
        for (int index = 0; index < stacks.Length; index++)
        {
            InventorySlot slot = inventory.Slots[index];
            stacks[index] = slot.IsEmpty
                ? null
                : new ItemStack(slot.ItemId!, slot.Quantity, InventoryQuality.ToAttributes(slot.Quality));
        }
        return new ItemContainer(inventory.Slots.Count, new ItemCatalogContainerPolicy(catalog), stacks);
    }

    private static InventorySlot[] ReadStaging(ItemContainer staging)
    {
        var slots = new InventorySlot[staging.Slots.Count];
        for (int index = 0; index < slots.Length; index++)
        {
            ItemStack? stack = staging.Slots[index];
            slots[index] = stack is null
                ? InventorySlot.Empty
                : new InventorySlot(stack.ItemId, stack.Quantity,
                    InventoryQuality.FromAttributes(stack.Attributes));
        }
        return slots;
    }
}
