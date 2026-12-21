using CCChaos.Engine.Containers;
using CCChaos.Game.Calendar;
using CCChaos.Game.Containers;
using CCChaos.Game.Farming;

namespace CCChaos.Game.Economy;

internal enum CommerceFailure
{
    None,
    UnknownCommerce,
    ClosedDay,
    ClosedSeason,
    ClosedYear,
    ClosedSchedule,
    Locked,
    InvalidItem,
    NotOffered,
    NotAccepted,
    InvalidQuantity,
    InvalidQuality,
    LimitExceeded,
    OutOfStock,
    InsufficientGold,
    InsufficientItems,
    InsufficientSpace,
    GoldLimitExceeded,
    AlreadyOwned,
    Duplicate,
    InvalidState,
    StaleState,
}

internal sealed record CommerceResult(CommerceFailure Failure, long UnitPrice, long TotalPrice,
    int RemainingStock)
{
    public bool Succeeded => Failure == CommerceFailure.None;
}

/// <summary>
/// Transação comercial preparada e ainda não publicada. O commit revalida as identidades
/// imutáveis de carteira, estado e inventário antes de tocar o inventário; qualquer divergência
/// devolve StaleState sem mutação parcial.
/// </summary>
internal sealed class CommercePlan
{
    private readonly Inventory? _inventory;
    private readonly InventorySlot[]? _candidate;
    private readonly Wallet? _sourceWallet;
    private readonly CommerceState? _sourceState;
    private readonly Wallet? _updatedWallet;
    private readonly CommerceState? _updatedState;
    private readonly long _expectedRevision;
    private bool _committed;

    public CommerceResult Result { get; private set; }

    private CommercePlan(CommerceResult result, Inventory? inventory, InventorySlot[]? candidate,
        Wallet? sourceWallet, CommerceState? sourceState, Wallet? updatedWallet,
        CommerceState? updatedState, long expectedRevision)
    {
        Result = result;
        _inventory = inventory;
        _candidate = candidate;
        _sourceWallet = sourceWallet;
        _sourceState = sourceState;
        _updatedWallet = updatedWallet;
        _updatedState = updatedState;
        _expectedRevision = expectedRevision;
    }

    internal static CommercePlan Failed(CommerceResult result) =>
        new(result, null, null, null, null, null, null, 0);

    internal static CommercePlan Ready(CommerceResult result, Inventory inventory,
        InventorySlot[] candidate, Wallet sourceWallet, CommerceState sourceState,
        Wallet updatedWallet, CommerceState updatedState, long expectedRevision) =>
        new(result, inventory, candidate, sourceWallet, sourceState, updatedWallet, updatedState,
            expectedRevision);

    public bool Commit(Wallet currentWallet, CommerceState currentState, out Wallet? updatedWallet,
        out CommerceState? updatedState)
    {
        updatedWallet = null;
        updatedState = null;
        if (_committed || _inventory is null || _candidate is null || !Result.Succeeded) return false;
        if (!ReferenceEquals(currentWallet, _sourceWallet) || !ReferenceEquals(currentState, _sourceState))
        {
            Result = Result with { Failure = CommerceFailure.StaleState };
            return false;
        }
        if (!_inventory.PublishMenuEdit(_expectedRevision, _candidate))
        {
            Result = Result with { Failure = CommerceFailure.StaleState };
            return false;
        }
        _committed = true;
        updatedWallet = _updatedWallet;
        updatedState = _updatedState;
        return true;
    }
}

/// <summary>
/// Serviço transacional de compras em lojas/itinerante e vendas diretas a compradores.
/// Coordena inventário, carteira e estoque sem duplicar transações em replay ou estado obsoleto.
/// </summary>
internal static class CommerceService
{
    public static CommercePlan PrepareBuy(CommerceCatalog catalog, ItemCatalog items,
        EconomyPricing pricing, string commerceId, string itemId, int quantity, long worldTicks,
        Inventory inventory, Wallet wallet, CommerceState state, string? idempotencyKey = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(pricing);
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(wallet);
        ArgumentNullException.ThrowIfNull(state);
        if (!catalog.TryGet(commerceId, out CommerceDefinition? definition) || definition is null)
            return Failed(CommerceFailure.UnknownCommerce);
        CommerceAvailability availability = CommerceCatalog.EvaluateAvailability(definition, state, worldTicks);
        if (availability != CommerceAvailability.Open)
            return Failed(MapAvailability(availability));
        if (!items.TryGet(itemId, out ItemDefinition? item) || item is null
            || !pricing.TryGetItemPrice(itemId, out EconomyItemPrice? price)
            || price is null || !price.Buyable)
            return Failed(CommerceFailure.InvalidItem);
        if (quantity < 1) return Failed(CommerceFailure.InvalidQuantity);
        if (item.UsesSingleSlot && quantity != 1)
            return Failed(CommerceFailure.InvalidQuantity);
        if (item.UsesSingleSlot && inventory.Count(itemId) > 0)
            return Failed(CommerceFailure.AlreadyOwned);

        CommerceKind kind = CommerceCatalog.KindOf(definition);
        long unitPrice;
        int remaining;
        int limit;
        string channel;
        if (kind == CommerceKind.Itinerant)
        {
            long day = GameCalendar.DayIndex(worldTicks);
            if (state.Itinerant is not { } itinerant || itinerant.CommerceId != commerceId
                || itinerant.VisitDay != day)
                return Failed(CommerceFailure.NotOffered);
            CommerceItinerantOfferState? offer = itinerant.Offers.FirstOrDefault(entry =>
                string.Equals(entry.ItemId, itemId, StringComparison.Ordinal));
            if (offer is null) return Failed(CommerceFailure.NotOffered);
            unitPrice = offer.UnitPrice;
            remaining = offer.RemainingStock;
            limit = offer.MaxPerTransaction;
            channel = "itinerant";
        }
        else
        {
            CommerceOfferDefinition? offer = definition.Offers?.FirstOrDefault(entry =>
                string.Equals(entry.ItemId, itemId, StringComparison.Ordinal));
            if (offer is null) return Failed(CommerceFailure.NotOffered);
            unitPrice = pricing.GetBuyPrice(itemId, offer.PricePercent);
            remaining = string.Equals(offer.StockRule, "infinite", StringComparison.Ordinal)
                ? -1
                : state.RemainingShopStock(catalog, commerceId, itemId);
            limit = offer.MaxPerTransaction;
            channel = "shop";
        }
        if (limit > 0 && quantity > limit) return Failed(CommerceFailure.LimitExceeded, unitPrice, 0, remaining);
        if (remaining >= 0 && quantity > remaining)
            return Failed(CommerceFailure.OutOfStock, unitPrice, 0, remaining);
        if (unitPrice < 1) return Failed(CommerceFailure.InvalidState);
        Int128 wideTotal = (Int128)unitPrice * quantity;
        if (wideTotal > EconomyPricing.MaximumGold)
            return Failed(CommerceFailure.GoldLimitExceeded, unitPrice, 0, remaining);
        long total = (long)wideTotal;
        if (total > wallet.Gold)
            return Failed(CommerceFailure.InsufficientGold, unitPrice, total, remaining);

        ItemContainer staging = BuildStaging(inventory, items);
        ContainerTransaction transaction = ContainerTransaction.Begin();
        ContainerOperationResult add = transaction.Add(staging, new ItemStack(itemId, quantity));
        if (!add.Succeeded) return Failed(MapContainer(add.Failure), unitPrice, total, remaining);
        ContainerCommitResult committed = transaction.Commit();
        if (!committed.Succeeded)
            return Failed(MapContainer(committed.Failure), unitPrice, total, remaining);

        string key = idempotencyKey ?? $"commerce-buy:{commerceId}:{itemId}:{worldTicks}:{inventory.Revision}:{state.Revision}";
        if (!IsValidKey(key)) return Failed(CommerceFailure.InvalidState, unitPrice, total, remaining);
        var walletTx = new WalletTransaction(
            key,
            WalletTransactionType.Purchase,
            "buy",
            -total,
            worldTicks,
            ItemId: itemId,
            ShopId: commerceId,
            Channel: channel,
            Quantity: quantity,
            Quality: CropQuality.Normal,
            UnitPrice: unitPrice,
            TotalPrice: total);
        WalletTransactionOutcome walletOutcome = wallet.TryRecord(walletTx, out Wallet? updatedWallet, out _);
        if (walletOutcome == WalletTransactionOutcome.Duplicate)
            return Failed(CommerceFailure.Duplicate, unitPrice, total, remaining);
        if (walletOutcome != WalletTransactionOutcome.Applied || updatedWallet is null)
            return Failed(CommerceFailure.InsufficientGold, unitPrice, total, remaining);
        if (!state.TryConsumeOffer(catalog, commerceId, itemId, quantity, out CommerceState? updatedState)
            || updatedState is null)
            return Failed(CommerceFailure.OutOfStock, unitPrice, total, remaining);
        int after = remaining < 0 ? -1 : remaining - quantity;
        return CommercePlan.Ready(new CommerceResult(CommerceFailure.None, unitPrice, total, after),
            inventory, ReadStaging(staging), wallet, state, updatedWallet, updatedState,
            inventory.Revision);
    }

    public static CommercePlan PrepareSell(CommerceCatalog catalog, ItemCatalog items,
        EconomyPricing pricing, string commerceId, string itemId, int quantity, CropQuality quality,
        long worldTicks, Inventory inventory, Wallet wallet, CommerceState state,
        string? idempotencyKey = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(pricing);
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(wallet);
        ArgumentNullException.ThrowIfNull(state);
        if (!catalog.TryGet(commerceId, out CommerceDefinition? definition) || definition is null)
            return Failed(CommerceFailure.UnknownCommerce);
        CommerceAvailability availability = CommerceCatalog.EvaluateAvailability(definition, state, worldTicks);
        if (availability != CommerceAvailability.Open)
            return Failed(MapAvailability(availability));
        if (!items.TryGet(itemId, out ItemDefinition? item) || item is null
            || !pricing.TryGetItemPrice(itemId, out EconomyItemPrice? price)
            || price is null || !price.Sellable)
            return Failed(CommerceFailure.InvalidItem);
        if (quantity < 1) return Failed(CommerceFailure.InvalidQuantity);
        if (quality is < CropQuality.Normal or > CropQuality.Iridium)
            return Failed(CommerceFailure.InvalidQuality);
        if (quality != CropQuality.Normal && item.Category != ItemCategory.Produce)
            return Failed(CommerceFailure.InvalidQuality);
        CommerceAcceptDefinition? accept = FindAccept(definition, item);
        if (accept is null) return Failed(CommerceFailure.NotAccepted);
        if (accept.MaxPerTransaction > 0 && quantity > accept.MaxPerTransaction)
            return Failed(CommerceFailure.LimitExceeded);
        long unitPrice = pricing.GetSellPrice(item.Category, itemId, quality, accept.PricePercent);
        if (unitPrice < 1) return Failed(CommerceFailure.InvalidState);
        Int128 wideTotal = (Int128)unitPrice * quantity;
        if (wideTotal > EconomyPricing.MaximumGold)
            return Failed(CommerceFailure.GoldLimitExceeded, unitPrice, 0);
        long total = (long)wideTotal;
        if ((Int128)wallet.Gold + total > wallet.MaximumGold)
            return Failed(CommerceFailure.GoldLimitExceeded, unitPrice, total);

        int available = inventory.Slots
            .Where(slot => !slot.IsEmpty && slot.ItemId == itemId && slot.Quality == quality)
            .Sum(slot => slot.Quantity);
        if (available < quantity)
            return Failed(CommerceFailure.InsufficientItems, unitPrice, total);

        ItemContainer staging = BuildStaging(inventory, items);
        ContainerTransaction transaction = ContainerTransaction.Begin();
        int remainingToRemove = quantity;
        for (int index = 0; index < inventory.Slots.Count && remainingToRemove > 0; index++)
        {
            InventorySlot slot = inventory.Slots[index];
            if (slot.IsEmpty || slot.ItemId != itemId || slot.Quality != quality) continue;
            int take = Math.Min(slot.Quantity, remainingToRemove);
            ContainerOperationResult remove = transaction.Remove(staging, index, take, out _);
            if (!remove.Succeeded || remove.Quantity != take)
                return Failed(MapContainer(remove.Failure), unitPrice, total);
            remainingToRemove -= take;
        }
        if (remainingToRemove != 0)
            return Failed(CommerceFailure.InsufficientItems, unitPrice, total);
        ContainerCommitResult committed = transaction.Commit();
        if (!committed.Succeeded)
            return Failed(MapContainer(committed.Failure), unitPrice, total);

        string key = idempotencyKey ?? $"commerce-sell:{commerceId}:{itemId}:{quality}:{worldTicks}:{inventory.Revision}:{state.Revision}";
        if (!IsValidKey(key)) return Failed(CommerceFailure.InvalidState, unitPrice, total);
        var walletTx = new WalletTransaction(
            key,
            WalletTransactionType.DirectSale,
            "sell",
            total,
            worldTicks,
            ItemId: itemId,
            ShopId: commerceId,
            Channel: "direct",
            Quantity: quantity,
            Quality: quality,
            UnitPrice: unitPrice,
            TotalPrice: total);
        WalletTransactionOutcome walletOutcome = wallet.TryRecord(walletTx, out Wallet? updatedWallet, out _);
        if (walletOutcome == WalletTransactionOutcome.Duplicate)
            return Failed(CommerceFailure.Duplicate, unitPrice, total);
        if (walletOutcome != WalletTransactionOutcome.Applied || updatedWallet is null)
            return Failed(CommerceFailure.GoldLimitExceeded, unitPrice, total);
        return CommercePlan.Ready(new CommerceResult(CommerceFailure.None, unitPrice, total, 0),
            inventory, ReadStaging(staging), wallet, state, updatedWallet, state,
            inventory.Revision);
    }

    public static CommerceResult TryBuy(CommerceCatalog catalog, ItemCatalog items,
        EconomyPricing pricing, string commerceId, string itemId, int quantity, long worldTicks,
        Inventory inventory, Wallet wallet, CommerceState state, out Wallet? updatedWallet,
        out CommerceState? updatedState, string? idempotencyKey = null)
    {
        CommercePlan plan = PrepareBuy(catalog, items, pricing, commerceId, itemId, quantity,
            worldTicks, inventory, wallet, state, idempotencyKey);
        updatedWallet = null;
        updatedState = null;
        if (!plan.Result.Succeeded) return plan.Result;
        if (plan.Commit(wallet, state, out updatedWallet, out updatedState)) return plan.Result;
        return plan.Result with { Failure = CommerceFailure.StaleState };
    }

    public static CommerceResult TrySell(CommerceCatalog catalog, ItemCatalog items,
        EconomyPricing pricing, string commerceId, string itemId, int quantity, CropQuality quality,
        long worldTicks, Inventory inventory, Wallet wallet, CommerceState state,
        out Wallet? updatedWallet, out CommerceState? updatedState, string? idempotencyKey = null)
    {
        CommercePlan plan = PrepareSell(catalog, items, pricing, commerceId, itemId, quantity, quality,
            worldTicks, inventory, wallet, state, idempotencyKey);
        updatedWallet = null;
        updatedState = null;
        if (!plan.Result.Succeeded) return plan.Result;
        if (plan.Commit(wallet, state, out updatedWallet, out updatedState)) return plan.Result;
        return plan.Result with { Failure = CommerceFailure.StaleState };
    }

    internal static CommerceAcceptDefinition? FindAccept(CommerceDefinition definition, ItemDefinition item)
    {
        foreach (CommerceAcceptDefinition accept in definition.Accepts ?? [])
        {
            if (accept.Items?.Any(entry => string.Equals(entry, item.Id, StringComparison.Ordinal)) == true)
                return accept;
            if (accept.Categories?.Any(entry =>
                    string.Equals(entry, item.Category.ToString(), StringComparison.OrdinalIgnoreCase)) == true)
                return accept;
        }
        return null;
    }

    private static CommercePlan Failed(CommerceFailure failure, long unit = 0, long total = 0,
        int remaining = 0) => CommercePlan.Failed(new CommerceResult(failure, unit, total, remaining));

    private static CommerceFailure MapAvailability(CommerceAvailability availability) => availability switch
    {
        CommerceAvailability.Open => CommerceFailure.None,
        CommerceAvailability.Locked => CommerceFailure.Locked,
        CommerceAvailability.ClosedDay => CommerceFailure.ClosedDay,
        CommerceAvailability.ClosedSeason => CommerceFailure.ClosedSeason,
        CommerceAvailability.ClosedYear => CommerceFailure.ClosedYear,
        _ => CommerceFailure.ClosedSchedule,
    };

    private static CommerceFailure MapContainer(ContainerTransactionFailure failure) => failure switch
    {
        ContainerTransactionFailure.None => CommerceFailure.None,
        ContainerTransactionFailure.InvalidQuantity => CommerceFailure.InvalidQuantity,
        ContainerTransactionFailure.MissingStack => CommerceFailure.InsufficientItems,
        ContainerTransactionFailure.RejectedItem => CommerceFailure.InvalidItem,
        ContainerTransactionFailure.IncompatibleStack => CommerceFailure.InvalidItem,
        ContainerTransactionFailure.InsufficientCapacity => CommerceFailure.InsufficientSpace,
        ContainerTransactionFailure.InsufficientQuantity => CommerceFailure.InsufficientItems,
        ContainerTransactionFailure.StaleState => CommerceFailure.StaleState,
        _ => CommerceFailure.InvalidState,
    };

    private static bool IsValidKey(string key) =>
        !string.IsNullOrWhiteSpace(key) && key.Length <= Wallet.MaxIdempotencyKeyLength
        && key.All(character => !char.IsControl(character));

    private static ItemContainer BuildStaging(Inventory inventory, ItemCatalog catalog)
    {
        var stacks = new ItemStack?[Inventory.SlotCount];
        for (int index = 0; index < stacks.Length; index++)
        {
            InventorySlot slot = inventory.Slots[index];
            stacks[index] = slot.IsEmpty
                ? null
                : new ItemStack(slot.ItemId!, slot.Quantity, InventoryQuality.ToAttributes(slot.Quality));
        }
        return new ItemContainer(Inventory.SlotCount, new ItemCatalogContainerPolicy(catalog), stacks);
    }

    private static InventorySlot[] ReadStaging(ItemContainer staging)
    {
        var slots = new InventorySlot[Inventory.SlotCount];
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
