using CCChaos.Engine.Containers;
using CCChaos.Game;
using CCChaos.Game.Containers;
using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Venda direta de uma pilha real por slot, cursor de compra e proteção de input do comércio.
/// </summary>
public sealed class CommerceDirectSaleTests
{
    private static ItemCatalog Items => FarmingTestData.Items();
    private static EconomyPricing Pricing => EconomyTestData.ProductionPricing();
    private static CommerceCatalog Catalog => CommerceTestData.ProductionCatalog(Pricing, Items);
    private static long Morning => CommerceTestData.DayTicks(0, 9);

    private static Inventory InventoryWithSlots(
        params (int Slot, string ItemId, int Quantity, CropQuality Quality)[] entries)
    {
        Inventory inventory = Inventory.CreateStarting(Items);
        InventorySlot[] slots = inventory.Slots.ToArray();
        foreach ((int slot, string itemId, int quantity, CropQuality quality) in entries)
            slots[slot] = new InventorySlot(itemId, quantity, quality);
        Assert.True(inventory.PublishMenuEdit(inventory.Revision, slots));
        return inventory;
    }

    private static CommerceSellSlotQuote Quote(Inventory inventory, Wallet wallet,
        CommerceState state, int slot, string commerceId = "farm.store", long? ticks = null,
        int? quantity = null) =>
        CommerceService.QuoteSellSlot(Catalog, Items, Pricing, commerceId, slot,
            ticks ?? Morning, inventory, wallet, state, quantity);

    private static CommerceResult SellSlot(Inventory inventory, Wallet wallet,
        CommerceState state, int slot, out Wallet? updatedWallet,
        out CommerceState? updatedState, string? key = null, int? quantity = null) =>
        CommerceService.TrySellSlot(Catalog, Items, Pricing, "farm.store", slot, Morning,
            inventory, wallet, state, out updatedWallet, out updatedState, key, quantity);

    private static void AssertInventoryUnchanged(Inventory inventory, InventorySlot[] expected,
        long revision)
    {
        Assert.Equal(revision, inventory.Revision);
        Assert.Equal(expected, inventory.Slots.ToArray());
    }

    private static void AssertWalletUnchanged(Wallet wallet, WalletSaveData expected)
    {
        WalletSaveData actual = wallet.CaptureState();
        Assert.Equal(expected.Gold, actual.Gold);
        Assert.Equal(expected.Revision, actual.Revision);
        Assert.Equal(expected.LifetimeEarnings, actual.LifetimeEarnings);
        Assert.Equal(expected.Entries, actual.Entries);
    }

    [Fact]
    public void WholeStackSlotSaleCreditsImmediatelyAndRecordsSingleDirectSale()
    {
        Inventory inventory = InventoryWithSlots(
            (7, "cropAProduce", 99, CropQuality.Gold));
        Wallet wallet = Wallet.Create(Pricing);
        CommerceState state = CommerceState.Create(Catalog, 0);
        InventorySlot[] before = inventory.Slots.ToArray();
        WalletSaveData walletBefore = wallet.CaptureState();
        string stateBefore = CommerceTestData.SaveSnapshot(state.Capture());
        var bin = ShippingBin.Create(Items);
        string binBefore = CommerceTestData.SaveSnapshot(bin.Capture());

        CommerceSellSlotQuote quote = Quote(inventory, wallet, state, 7);
        Assert.True(quote.CanSell);
        Assert.Equal(CommerceFailure.None, quote.Failure);
        Assert.Equal("cropAProduce", quote.ItemId);
        Assert.Equal(CropQuality.Gold, quote.Quality);
        Assert.Equal(99, quote.Quantity);
        Assert.Equal(52, quote.UnitPrice);
        Assert.Equal(5148, quote.TotalPrice);

        CommerceResult result = SellSlot(inventory, wallet, state, 7,
            out Wallet? paid, out CommerceState? afterState);
        Assert.True(result.Succeeded);
        Assert.Equal(52, result.UnitPrice);
        Assert.Equal(5148, result.TotalPrice);
        Assert.Equal(0, result.RemainingStock);
        Assert.Same(state, afterState);
        Assert.NotNull(paid);
        Assert.Equal(5648, paid!.Gold);
        Assert.Equal(5148, paid.LifetimeEarnings);
        WalletEntrySaveData entry = Assert.Single(paid.Entries);
        Assert.Equal(WalletTransactionType.DirectSale, entry.Type);
        Assert.Equal(WalletTransactionDirection.Credit, entry.Direction);
        Assert.Equal(5148, entry.Delta);
        Assert.Equal(500, entry.BalanceBefore);
        Assert.Equal(5648, entry.BalanceAfter);
        Assert.Equal("sell", entry.Reason);
        Assert.Equal("farm.store", entry.ShopId);
        Assert.Equal("direct", entry.Channel);
        Assert.Equal(99, entry.Quantity);
        Assert.Equal(CropQuality.Gold, entry.Quality);
        Assert.Equal(52, entry.UnitPrice);
        Assert.False(string.IsNullOrWhiteSpace(entry.IdempotencyKey));
        Assert.True(inventory.Slots[7].IsEmpty);
        Assert.Equal(before.Length, inventory.Slots.Count);
        Assert.Equal(0, inventory.Count("cropAProduce"));
        Assert.Equal(binBefore, CommerceTestData.SaveSnapshot(bin.Capture()));
        Assert.Equal(CommerceTestData.SaveSnapshot(walletBefore), CommerceTestData.SaveSnapshot(wallet.CaptureState()));
        Assert.Equal(stateBefore, CommerceTestData.SaveSnapshot(state.Capture()));
    }

    [Fact]
    public void SlotSaleSellsWholeStackIgnoringLegacyPerTransactionLimit()
    {
        System.Text.Json.Nodes.JsonObject document = CommerceTestData.ProductionDocument();
        CommerceTestData.Accept(CommerceTestData.Commerce(document, "farm.store"), 0)["maxPerTransaction"] = 1;
        CommerceCatalog lowLimitCatalog = CommerceTestData.Create(document, Pricing, Items);
        Inventory inventory = InventoryWithSlots((7, "cropAProduce", 2, CropQuality.Normal));
        Wallet wallet = Wallet.Create(Pricing);
        CommerceState state = CommerceState.Create(lowLimitCatalog, 0);

        CommerceSellSlotQuote quote = CommerceService.QuoteSellSlot(lowLimitCatalog, Items, Pricing,
            "farm.store", 7, Morning, inventory, wallet, state);
        Assert.True(quote.CanSell);
        Assert.Equal(2, quote.Quantity);
        Assert.Equal(70, quote.TotalPrice);
        CommerceResult result = CommerceService.TrySellSlot(lowLimitCatalog, Items, Pricing,
            "farm.store", 7, Morning, inventory, wallet, state, out Wallet? paid, out _);
        Assert.True(result.Succeeded);
        Assert.True(inventory.Slots[7].IsEmpty);
        Assert.Equal(570, paid!.Gold);
    }

    [Fact]
    public void SellingOneSlotLeavesOtherSameItemSlotsUntouchedAndPaysQualityPrice()
    {
        Inventory inventory = InventoryWithSlots(
            (7, "cropAProduce", 2, CropQuality.Gold),
            (8, "cropAProduce", 1, CropQuality.Normal));
        Wallet wallet = Wallet.Create(Pricing);
        CommerceState state = CommerceState.Create(Catalog, 0);

        CommerceSellSlotQuote gold = Quote(inventory, wallet, state, 7);
        Assert.Equal(52, gold.UnitPrice);
        Assert.Equal(104, gold.TotalPrice);
        CommerceResult soldGold = SellSlot(inventory, wallet, state, 7,
            out Wallet? paid, out CommerceState? stateAfter);
        Assert.True(soldGold.Succeeded);
        Assert.True(inventory.Slots[7].IsEmpty);
        Assert.Equal("cropAProduce", inventory.Slots[8].ItemId);
        Assert.Equal(1, inventory.Slots[8].Quantity);
        Assert.Equal(CropQuality.Normal, inventory.Slots[8].Quality);
        Assert.Equal(604, paid!.Gold);
        Assert.Equal(104, paid.LifetimeEarnings);

        CommerceSellSlotQuote normal = Quote(inventory, paid, stateAfter!, 8);
        Assert.Equal(35, normal.UnitPrice);
        Assert.Equal(35, normal.TotalPrice);
        CommerceResult soldNormal = SellSlot(inventory, paid, stateAfter!, 8,
            out Wallet? finalWallet, out _);
        Assert.True(soldNormal.Succeeded);
        Assert.True(inventory.Slots[8].IsEmpty);
        Assert.Equal(639, finalWallet!.Gold);
        Assert.Equal(139, finalWallet.LifetimeEarnings);
        Assert.Equal(2, finalWallet.Entries.Count);
        Assert.All(finalWallet.Entries, entry =>
            Assert.Equal(WalletTransactionType.DirectSale, entry.Type));
    }

    [Fact]
    public void PartialSlotSaleLeavesRemainingStackAndPaysOnlySoldQuantity()
    {
        Inventory inventory = InventoryWithSlots((7, "cropAProduce", 5, CropQuality.Gold));
        Wallet wallet = Wallet.Create(Pricing);
        CommerceState state = CommerceState.Create(Catalog, 0);

        CommerceSellSlotQuote partial = Quote(inventory, wallet, state, 7, quantity: 3);
        Assert.True(partial.CanSell);
        Assert.Equal(3, partial.Quantity);
        Assert.Equal(52, partial.UnitPrice);
        Assert.Equal(156, partial.TotalPrice);
        CommerceResult soldPartial = SellSlot(inventory, wallet, state, 7,
            out Wallet? paid, out CommerceState? afterState, quantity: 3);
        Assert.True(soldPartial.Succeeded);
        Assert.Equal(156, soldPartial.TotalPrice);
        Assert.Equal(2, inventory.Slots[7].Quantity);
        Assert.Equal(CropQuality.Gold, inventory.Slots[7].Quality);
        Assert.Equal(656, paid!.Gold);
        Assert.Equal(156, paid.LifetimeEarnings);
        WalletEntrySaveData partialEntry = Assert.Single(paid.Entries);
        Assert.Equal(WalletTransactionType.DirectSale, partialEntry.Type);
        Assert.Equal(3, partialEntry.Quantity);
        Assert.Equal(156, partialEntry.TotalPrice);
        Assert.Same(state, afterState);

        CommerceSellSlotQuote remaining = Quote(inventory, paid, state, 7);
        Assert.True(remaining.CanSell);
        Assert.Equal(2, remaining.Quantity);
        Assert.Equal(104, remaining.TotalPrice);
        CommerceResult soldRemaining = SellSlot(inventory, paid, state, 7,
            out Wallet? finalWallet, out _);
        Assert.True(soldRemaining.Succeeded);
        Assert.Equal(104, soldRemaining.TotalPrice);
        Assert.True(inventory.Slots[7].IsEmpty);
        Assert.Equal(760, finalWallet!.Gold);
        Assert.Equal(260, finalWallet.LifetimeEarnings);
        Assert.Equal(2, finalWallet.Entries.Count);
        Assert.Equal([3, 2], finalWallet.Entries.Select(entry => entry.Quantity).ToArray());
    }

    [Fact]
    public void PartialSlotSaleQuantitiesMakeOneOrHalfStackAndRejectInvalidAmountsAtomically()
    {
        Inventory inventory = InventoryWithSlots((7, "cropAProduce", 5, CropQuality.Gold));
        Wallet wallet = Wallet.Create(Pricing);
        CommerceState state = CommerceState.Create(Catalog, 0);
        InventorySlot[] before = inventory.Slots.ToArray();
        long revision = inventory.Revision;
        WalletSaveData walletBefore = wallet.CaptureState();
        CommerceStateSaveData stateBefore = state.Capture();

        Assert.Equal(1, Quote(inventory, wallet, state, 7, quantity: 1).Quantity);
        Assert.Equal((5 + 1) / 2, Quote(inventory, wallet, state, 7, quantity: (5 + 1) / 2).Quantity);
        foreach (int? invalid in new int?[] { 0, -1, 6, int.MaxValue })
        {
            CommerceSellSlotQuote quote = Quote(inventory, wallet, state, 7, quantity: invalid);
            Assert.Equal(CommerceFailure.InvalidQuantity, quote.Failure);
            Assert.False(quote.CanSell);
            CommerceResult result = SellSlot(inventory, wallet, state, 7,
                out Wallet? noneWallet, out CommerceState? noneState, quantity: invalid);
            Assert.Equal(CommerceFailure.InvalidQuantity, result.Failure);
            Assert.Null(noneWallet);
            Assert.Null(noneState);
        }
        AssertInventoryUnchanged(inventory, before, revision);
        AssertWalletUnchanged(wallet, walletBefore);
        Assert.Equal(CommerceTestData.SaveSnapshot(stateBefore),
            CommerceTestData.SaveSnapshot(state.Capture()));

        Assert.True(SellSlot(inventory, wallet, state, 7, out Wallet? paid,
            out _, quantity: 1).Succeeded);
        Assert.Equal(4, inventory.Slots[7].Quantity);
        Assert.Equal(552, paid!.Gold);
        Assert.True(SellSlot(inventory, paid, state, 7, out Wallet? halfPaid,
            out _, quantity: (4 + 1) / 2).Succeeded);
        Assert.Equal(2, inventory.Slots[7].Quantity);
        Assert.Equal(656, halfPaid!.Gold);
        Assert.Equal([1, 2], halfPaid.Entries.Select(entry => entry.Quantity).ToArray());
    }

    [Fact]
    public void QualityPricesMatchTheEconomyRule()
    {
        var expected = new[]
        {
            (CropQuality.Normal, 35L), (CropQuality.Silver, 43L),
            (CropQuality.Gold, 52L), (CropQuality.Iridium, 70L),
        };
        foreach ((CropQuality quality, long price) in expected)
        {
            Inventory inventory = InventoryWithSlots((7, "cropAProduce", 1, quality));
            Wallet wallet = Wallet.Create(Pricing);
            CommerceState state = CommerceState.Create(Catalog, 0);
            CommerceSellSlotQuote quote = Quote(inventory, wallet, state, 7);
            Assert.True(quote.CanSell);
            Assert.Equal(price, quote.UnitPrice);
            Assert.Equal(price, quote.TotalPrice);
        }
    }

    [Fact]
    public void SlotSaleRejectsPolicyEmptySlotsInvalidItemsQualityAndClosedScheduleWithoutMutation()
    {
        Inventory inventory = InventoryWithSlots(
            (0, "hoe", 1, CropQuality.Normal),
            (7, "cropAProduce", 1, CropQuality.Normal),
            (8, "greenAlgae", 1, CropQuality.Gold));
        Wallet wallet = Wallet.Create(Pricing);
        CommerceState state = CommerceState.Create(Catalog, 0);
        InventorySlot[] slots = inventory.Slots.ToArray();
        long revision = inventory.Revision;
        WalletSaveData walletState = wallet.CaptureState();
        CommerceStateSaveData stateState = state.Capture();

        Assert.Null(CommerceService.FindAccept(Catalog.Get("farm.itinerant"), Items.Get("cropAProduce")));
        Assert.NotNull(CommerceService.FindAccept(Catalog.Get("farm.buyer"), Items.Get("cropAProduce")));
        Assert.NotNull(CommerceService.FindAccept(Catalog.Get("farm.store"), Items.Get("wood")));

        long friday = CommerceTestData.DayTicks(4, 9);
        CommerceSellSlotQuote itinerant = Quote(inventory, wallet, state, 7, "farm.itinerant", friday);
        Assert.Equal(CommerceFailure.NotAccepted, itinerant.Failure);
        Assert.False(itinerant.CanSell);
        Assert.Equal(CommerceFailure.NotAccepted,
            CommerceService.TrySellSlot(Catalog, Items, Pricing, "farm.itinerant", 7, friday,
                inventory, wallet, state, out Wallet? noneW, out CommerceState? noneS).Failure);
        Assert.Null(noneW);
        Assert.Null(noneS);

        Assert.Equal(CommerceFailure.None, Quote(inventory, wallet, state, 7, "farm.buyer").Failure);
        Assert.Equal(CommerceFailure.InvalidSlot, Quote(inventory, wallet, state, 9).Failure);
        Assert.Equal(CommerceFailure.InvalidSlot, Quote(inventory, wallet, state, -1).Failure);
        Assert.Equal(CommerceFailure.InvalidSlot, Quote(inventory, wallet, state, 12).Failure);
        Assert.Equal(CommerceFailure.InvalidSlot,
            SellSlot(inventory, wallet, state, 9, out _, out _).Failure);
        Assert.Equal(CommerceFailure.InvalidSlot,
            SellSlot(inventory, wallet, state, -1, out _, out _).Failure);
        Assert.Equal(CommerceFailure.InvalidItem, Quote(inventory, wallet, state, 0).Failure);
        Assert.Equal(CommerceFailure.InvalidQuality, Quote(inventory, wallet, state, 8).Failure);
        Assert.Equal(CommerceFailure.ClosedSchedule,
            Quote(inventory, wallet, state, 7, ticks: CommerceTestData.DayTicks(0, 20)).Failure);
        Assert.Equal(CommerceFailure.InvalidState,
            SellSlot(inventory, wallet, state, 7, out _, out _, " ").Failure);
        Assert.Equal(CommerceFailure.InvalidState,
            SellSlot(inventory, wallet, state, 7, out _, out _, new string('x', 129)).Failure);

        AssertInventoryUnchanged(inventory, slots, revision);
        AssertWalletUnchanged(wallet, walletState);
        Assert.Equal(CommerceTestData.SaveSnapshot(stateState), CommerceTestData.SaveSnapshot(state.Capture()));
    }

    [Fact]
    public void SlotSaleRejectsGoldOverflowWithoutMutation()
    {
        EconomyPricing capped = EconomyTestData.Pricing(root =>
        {
            root["startingGold"] = 2_147_483_640;
            root["maxGold"] = 2_147_483_647;
        });
        CommerceCatalog cappedCatalog = CommerceTestData.ProductionCatalog(capped, Items);
        Inventory inventory = Inventory.CreateStarting(Items);
        InventorySlot[] slots = inventory.Slots.ToArray();
        slots[7] = new InventorySlot("cropAProduce", 1, CropQuality.Normal);
        Assert.True(inventory.PublishMenuEdit(inventory.Revision, slots));
        Wallet wallet = Wallet.Create(capped);
        CommerceState state = CommerceState.Create(cappedCatalog, 0);
        InventorySlot[] before = inventory.Slots.ToArray();
        long revision = inventory.Revision;

        CommerceSellSlotQuote quote = CommerceService.QuoteSellSlot(cappedCatalog, Items, capped,
            "farm.buyer", 7, Morning, inventory, wallet, state);
        Assert.Equal(CommerceFailure.GoldLimitExceeded, quote.Failure);
        Assert.Equal(35, quote.UnitPrice);
        Assert.Equal(35, quote.TotalPrice);
        CommerceResult result = CommerceService.TrySellSlot(cappedCatalog, Items, capped,
            "farm.buyer", 7, Morning, inventory, wallet, state, out Wallet? noneW, out CommerceState? noneS);
        Assert.Equal(CommerceFailure.GoldLimitExceeded, result.Failure);
        Assert.Null(noneW);
        Assert.Null(noneS);
        AssertInventoryUnchanged(inventory, before, revision);
        Assert.Equal(2_147_483_640, wallet.Gold);
    }

    [Fact]
    public void SlotSaleDuplicateKeyAndStaleRevisionHaveNoPartialEffects()
    {
        Inventory first = InventoryWithSlots((7, "cropAProduce", 2, CropQuality.Normal));
        Wallet wallet = Wallet.Create(Pricing);
        CommerceState state = CommerceState.Create(Catalog, 0);
        CommerceResult sold = SellSlot(first, wallet, state, 7, out Wallet? paid,
            out CommerceState? afterState, "slot-direct-key");
        Assert.True(sold.Succeeded);
        Assert.Equal(570, paid!.Gold);
        InventorySlot[] remaining = first.Slots.ToArray();
        long remainingRevision = first.Revision;

        Inventory duplicateInventory = InventoryWithSlots((7, "cropAProduce", 2, CropQuality.Normal));
        InventorySlot[] duplicateBefore = duplicateInventory.Slots.ToArray();
        long duplicateRevision = duplicateInventory.Revision;
        WalletSaveData paidBefore = paid.CaptureState();
        CommerceResult duplicate = SellSlot(duplicateInventory, paid, afterState!, 7,
            out Wallet? duplicateWallet, out CommerceState? duplicateState, "slot-direct-key");
        Assert.Equal(CommerceFailure.Duplicate, duplicate.Failure);
        Assert.Null(duplicateWallet);
        Assert.Null(duplicateState);
        AssertInventoryUnchanged(duplicateInventory, duplicateBefore, duplicateRevision);
        AssertWalletUnchanged(paid, paidBefore);
        AssertInventoryUnchanged(first, remaining, remainingRevision);

        Inventory staleInventory = InventoryWithSlots((7, "cropAProduce", 2, CropQuality.Normal));
        Wallet freshWallet = Wallet.Create(Pricing);
        CommerceState freshState = CommerceState.Create(Catalog, 0);
        CommercePlan plan = CommerceService.PrepareSellSlot(Catalog, Items, Pricing, "farm.store",
            7, Morning, staleInventory, freshWallet, freshState, "stale-slot-key");
        Assert.True(plan.Result.Succeeded);
        Assert.Equal(1, staleInventory.Add("wood", 1, Items));
        InventorySlot[] afterEdit = staleInventory.Slots.ToArray();
        long afterEditRevision = staleInventory.Revision;
        Assert.False(plan.Commit(freshWallet, freshState, out Wallet? staleWallet, out CommerceState? staleState));
        Assert.Equal(CommerceFailure.StaleState, plan.Result.Failure);
        Assert.Null(staleWallet);
        Assert.Null(staleState);
        AssertInventoryUnchanged(staleInventory, afterEdit, afterEditRevision);
        Assert.Equal(500, freshWallet.Gold);
        Assert.False(plan.Commit(freshWallet, freshState, out _, out _));
    }

    [Fact]
    public void PurchaseMovesToCursorAndPlacesOnlyIntoCompatibleSlotsWithoutSelling()
    {
        Inventory inventory = Inventory.CreateStarting(Items);
        Wallet wallet = Wallet.Create(Pricing);
        CommerceState state = CommerceState.Create(Catalog, 0);
        var session = new CommerceSession(inventory, Items);
        Assert.False(session.IsHolding);
        Assert.True(session.CanReceivePurchase(Items.Get("cropASeed"), 2));

        CommerceResult bought = CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store",
            "cropASeed", 2, Morning, inventory, wallet, state, out Wallet? paid,
            out CommerceState? afterState);
        Assert.True(bought.Succeeded);
        Assert.Equal(8, inventory.Count("cropASeed"));
        Assert.True(session.TakePurchased("cropASeed", 2));
        Assert.True(session.IsHolding);
        Assert.Equal("cropASeed", session.Held!.ItemId);
        Assert.Equal(2, session.Held.Quantity);
        Assert.Equal(6, inventory.Count("cropASeed"));
        Assert.False(session.CanPlaceHeld(0));
        Assert.True(session.CanPlaceHeld(4));
        Assert.True(session.PlaceHeld(4));
        Assert.False(session.IsHolding);
        Assert.Equal(8, inventory.Count("cropASeed"));
        Assert.Equal(460, paid!.Gold);
        Assert.Equal(1, afterState!.Revision);

        Assert.True(CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store",
            "cropASeed", 1, Morning, inventory, paid, afterState!, out Wallet? secondWallet,
            out CommerceState? secondState).Succeeded);
        Assert.True(session.TakePurchased("cropASeed", 1));
        Assert.False(session.CanReceivePurchase(Items.Get("cropAProduce"), 1));
        Assert.True(session.CanReceivePurchase(Items.Get("cropASeed"), 1));
        Assert.False(session.PlaceHeld(0));
        Assert.True(session.IsHolding);
        Assert.Equal(440, secondWallet!.Gold);
        Assert.Equal(2, secondState!.Revision);
    }

    [Fact]
    public void PartialPlaceMergesAndResolveReturnsHeldRemainderToValidCapacity()
    {
        Inventory inventory = Inventory.CreateStarting(Items);
        Wallet wallet = Wallet.Create(Pricing);
        CommerceState state = CommerceState.Create(Catalog, 0);
        var session = new CommerceSession(inventory, Items);
        Assert.True(CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store",
            "cropASeed", 5, Morning, inventory, wallet, state, out Wallet? paid,
            out CommerceState? afterState).Succeeded);
        Assert.True(session.TakePurchased("cropASeed", 5));
        Assert.Equal(5, session.Held!.Quantity);
        Assert.Equal(6, inventory.Count("cropASeed"));
        Assert.Equal(400, paid!.Gold);

        InventorySlot[] slots = inventory.Slots.ToArray();
        slots[8] = new InventorySlot("cropASeed", 97, CropQuality.Normal);
        Assert.True(inventory.PublishMenuEdit(inventory.Revision, slots));
        Assert.True(session.CanPlaceHeld(8));
        Assert.True(session.PlaceHeld(8));
        Assert.True(session.IsHolding);
        Assert.Equal(3, session.Held!.Quantity);
        Assert.Equal(99, inventory.Slots[8].Quantity);
        Assert.Equal(6, inventory.Slots[4].Quantity);
        Assert.Equal(108, inventory.Count("cropASeed") + session.Held.Quantity);

        Assert.True(session.PlaceHeld(9));
        Assert.False(session.IsHolding);
        Assert.Equal(3, inventory.Slots[9].Quantity);
        Assert.Equal(108, inventory.Count("cropASeed"));
        Assert.Equal(1, afterState!.Revision);
    }

    [Fact]
    public void ResolveSuccessAndImpossibleResolveAreAtomic()
    {
        Inventory inventory = Inventory.CreateStarting(Items);
        Wallet wallet = Wallet.Create(Pricing);
        CommerceState state = CommerceState.Create(Catalog, 0);
        var session = new CommerceSession(inventory, Items);
        Assert.True(session.Resolve());
        Assert.True(CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store",
            "wood", 1, Morning, inventory, wallet, state, out _, out _).Succeeded);
        Assert.True(session.TakePurchased("wood", 1));
        Assert.True(session.IsHolding);
        long revision = inventory.Revision;
        Assert.True(session.Resolve());
        Assert.False(session.IsHolding);
        Assert.Equal(1, inventory.Count("wood"));
        Assert.True(inventory.Revision > revision);

        Inventory full = Inventory.CreateStarting(Items);
        var blocked = new CommerceSession(full, Items);
        Assert.True(CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store",
            "wood", 1, Morning, full, Wallet.Create(Pricing), CommerceState.Create(Catalog, 0),
            out _, out _).Succeeded);
        Assert.True(blocked.TakePurchased("wood", 1));
        InventorySlot[] fullSlots = Enumerable.Repeat(new InventorySlot("stone", 99, CropQuality.Normal), 12).ToArray();
        Assert.True(full.PublishMenuEdit(full.Revision, fullSlots));
        InventorySlot[] before = full.Slots.ToArray();
        long fullRevision = full.Revision;
        ItemStack? heldBefore = blocked.Held;
        Assert.False(blocked.Resolve());
        Assert.True(blocked.IsHolding);
        Assert.Equal(heldBefore, blocked.Held);
        AssertInventoryUnchanged(full, before, fullRevision);
        Assert.False(blocked.PlaceHeld(0));

        var fullSession = new CommerceSession(full, Items);
        Assert.False(fullSession.CanReceivePurchase(Items.Get("wood"), 1));
    }

    [Fact]
    public void RepeatedSingleUnitPurchasesAccumulateOnCursorAtPausedTime()
    {
        Inventory inventory = Inventory.CreateStarting(Items);
        Wallet wallet = Wallet.Create(Pricing);
        CommerceState state = CommerceState.Create(Catalog, 0);
        var session = new CommerceSession(inventory, Items);
        Assert.Equal(6, inventory.Count("cropASeed"));

        for (int unit = 1; unit <= 12; unit++)
        {
            Assert.True(session.CanReceivePurchase(Items.Get("cropASeed"), 1));
            CommerceResult bought = CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store",
                "cropASeed", 1, Morning, inventory, wallet, state,
                out Wallet? paid, out CommerceState? afterState);
            Assert.True(bought.Succeeded);
            Assert.Equal(20, bought.TotalPrice);
            Assert.True(session.TakePurchased("cropASeed", 1));
            wallet = paid!;
            state = afterState!;
            Assert.Equal(unit, session.Held!.Quantity);
            Assert.Equal(12 - unit,
                state.RemainingShopStock(Catalog, "farm.store", "cropASeed"));
            Assert.Equal(500 - unit * 20, wallet.Gold);
            Assert.Equal(6, inventory.Count("cropASeed"));
        }

        Assert.Equal(0, state.RemainingShopStock(Catalog, "farm.store", "cropASeed"));
        long exhaustedRevision = inventory.Revision;
        CommerceResult exhausted = CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store",
            "cropASeed", 1, Morning, inventory, wallet, state,
            out Wallet? unpaid, out CommerceState? afterExhausted);
        Assert.Equal(CommerceFailure.OutOfStock, exhausted.Failure);
        Assert.Null(unpaid);
        Assert.Null(afterExhausted);
        Assert.Equal(260, wallet.Gold);
        Assert.Equal(exhaustedRevision, inventory.Revision);
        Assert.Equal(12, session.Held!.Quantity);
        Assert.True(session.Resolve());
        Assert.Equal(18, inventory.Count("cropASeed"));
    }

    [Fact]
    public void InputGuardCooldownIsConfigurableBlocksImmediateRepeatAndResets()
    {
        var guard = new CommerceInputGuard();
        Assert.Equal(TimeSpan.FromMilliseconds(180), CommerceInputGuard.DefaultCooldown);
        Assert.Equal(CommerceInputGuard.DefaultCooldown, guard.Cooldown);
        Assert.False(guard.IsCoolingDown);
        Assert.True(guard.TryBeginTransaction());
        Assert.True(guard.IsCoolingDown);
        Assert.False(guard.TryBeginTransaction());
        guard.Advance(TimeSpan.FromMilliseconds(100));
        Assert.True(guard.IsCoolingDown);
        Assert.False(guard.TryBeginTransaction());
        guard.Advance(TimeSpan.FromMilliseconds(80));
        Assert.False(guard.IsCoolingDown);
        Assert.True(guard.TryBeginTransaction());
        guard.Reset();
        Assert.False(guard.IsCoolingDown);
        Assert.True(guard.TryBeginTransaction());

        var custom = new CommerceInputGuard(TimeSpan.FromMilliseconds(50));
        Assert.True(custom.TryBeginTransaction());
        custom.Advance(TimeSpan.FromMilliseconds(49));
        Assert.False(custom.TryBeginTransaction());
        custom.Advance(TimeSpan.FromMilliseconds(1));
        Assert.True(custom.TryBeginTransaction());

        var zero = new CommerceInputGuard(TimeSpan.Zero);
        Assert.True(zero.TryBeginTransaction());
        Assert.False(zero.IsCoolingDown);
        Assert.True(zero.TryBeginTransaction());
        Assert.True(zero.Cooldown >= TimeSpan.Zero);
        Assert.True(new CommerceInputGuard(TimeSpan.FromMilliseconds(-5)).Cooldown >= TimeSpan.Zero);
    }
}
