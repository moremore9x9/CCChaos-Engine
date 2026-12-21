using System.Text.Json.Nodes;
using CCChaos.Game.Calendar;
using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Compras em loja/itinerante e vendas diretas: preço, limites, estoque, qualidade, capacidade,
/// idempotência, estado obsoleto e rollback sem mutação parcial.
/// </summary>
public sealed class CommerceServiceTests
{
    private static readonly ItemCatalog Items = FarmingTestData.Items();
    private static readonly EconomyPricing Pricing = EconomyTestData.ProductionPricing();
    private static readonly CommerceCatalog Catalog = CommerceTestData.ProductionCatalog(Pricing, Items);
    private static readonly long Morning = CommerceTestData.DayTicks(0, 9);

    private static InventorySlot[] Snapshot(Inventory inventory) => inventory.Slots.ToArray();

    private static void AssertInventoryUnchanged(Inventory inventory, InventorySlot[] expected, long revision)
    {
        Assert.Equal(revision, inventory.Revision);
        Assert.Equal(expected, inventory.Slots.ToArray());
    }

    private static void AssertWalletUnchanged(Wallet wallet, WalletSaveData expected)
    {
        Assert.Equal(expected.Gold, wallet.Gold);
        Assert.Equal(expected.Revision, wallet.Revision);
        Assert.Equal(expected.LifetimeEarnings, wallet.LifetimeEarnings);
        Assert.Equal(expected.Entries, wallet.Entries.ToArray());
    }

    private static void AssertStateUnchanged(CommerceState state, CommerceStateSaveData expected)
    {
        string actual = CommerceTestData.SaveSnapshot(state.Capture());
        Assert.Equal(CommerceTestData.SaveSnapshot(expected), actual);
    }

    [Fact]
    public void BuyFromStoreChargesPriceConsumesStockAndRecordsLedger()
    {
        Inventory inventory = Inventory.CreateStarting(Items);
        Wallet wallet = Wallet.Create(Pricing);
        CommerceState state = CommerceState.Create(Catalog, 0);
        long inventoryRevision = inventory.Revision;
        long stateRevision = state.Revision;

        CommerceResult result = CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store",
            "cropASeed", 5, Morning, inventory, wallet, state,
            out Wallet? updatedWallet, out CommerceState? updatedState);

        Assert.True(result.Succeeded);
        Assert.Equal(CommerceFailure.None, result.Failure);
        Assert.Equal(20, result.UnitPrice);
        Assert.Equal(100, result.TotalPrice);
        Assert.Equal(7, result.RemainingStock);
        Assert.NotNull(updatedWallet);
        Assert.NotNull(updatedState);
        Assert.Equal(400, updatedWallet!.Gold);
        Assert.Equal(1, updatedWallet.Revision);
        Assert.Equal(0, updatedWallet.LifetimeEarnings);
        WalletEntrySaveData entry = Assert.Single(updatedWallet.Entries);
        Assert.Equal(WalletTransactionType.Purchase, entry.Type);
        Assert.Equal(WalletTransactionDirection.Debit, entry.Direction);
        Assert.Equal(-100, entry.Delta);
        Assert.Equal(500, entry.BalanceBefore);
        Assert.Equal(400, entry.BalanceAfter);
        Assert.Equal("buy", entry.Reason);
        Assert.Equal("cropASeed", entry.ItemId);
        Assert.Equal("farm.store", entry.ShopId);
        Assert.Equal("shop", entry.Channel);
        Assert.Equal(5, entry.Quantity);
        Assert.Equal(CropQuality.Normal, entry.Quality);
        Assert.Equal(20, entry.UnitPrice);
        Assert.Equal(100, entry.TotalPrice);
        Assert.False(string.IsNullOrWhiteSpace(entry.IdempotencyKey));

        Assert.Equal(stateRevision + 1, updatedState!.Revision);
        Assert.Equal(7, updatedState.RemainingShopStock(Catalog, "farm.store", "cropASeed"));
        Assert.Equal(inventoryRevision + 1, inventory.Revision);
        Assert.Equal(11, inventory.Count("cropASeed"));
        Assert.Equal(500, wallet.Gold);
        Assert.Equal(stateRevision, state.Revision);
        Assert.Equal(12, state.RemainingShopStock(Catalog, "farm.store", "cropASeed"));
    }

    [Fact]
    public void BuyEnforcesPerTransactionLimitAndFiniteStockWithoutMutation()
    {
        Inventory inventory = Inventory.CreateStarting(Items);
        Wallet wallet = Wallet.Create(Pricing);
        CommerceState state = CommerceState.Create(Catalog, 0);
        InventorySlot[] slots = Snapshot(inventory);
        long inventoryRevision = inventory.Revision;
        WalletSaveData walletState = wallet.CaptureState();
        CommerceStateSaveData commerceState = state.Capture();

        CommerceResult limit = CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store",
            "cropASeed", 6, Morning, inventory, wallet, state,
            out Wallet? noneWallet, out CommerceState? noneState);
        Assert.Equal(CommerceFailure.LimitExceeded, limit.Failure);
        Assert.Equal(20, limit.UnitPrice);
        Assert.Equal(0, limit.TotalPrice);
        Assert.Equal(12, limit.RemainingStock);
        Assert.Null(noneWallet);
        Assert.Null(noneState);
        AssertInventoryUnchanged(inventory, slots, inventoryRevision);
        AssertWalletUnchanged(wallet, walletState);
        AssertStateUnchanged(state, commerceState);

        Assert.True(CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store", "cropASeed", 5,
            Morning, inventory, wallet, state, out Wallet? walletAfterBuy1, out CommerceState? stateAfterBuy1).Succeeded);
        wallet = walletAfterBuy1!;
        state = stateAfterBuy1!;
        Assert.True(CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store", "cropASeed", 5,
            Morning, inventory, wallet, state, out Wallet? walletAfterBuy2, out CommerceState? stateAfterBuy2).Succeeded);
        wallet = walletAfterBuy2!;
        state = stateAfterBuy2!;
        Assert.Equal(2, state.RemainingShopStock(Catalog, "farm.store", "cropASeed"));

        slots = Snapshot(inventory);
        inventoryRevision = inventory.Revision;
        walletState = wallet.CaptureState();
        commerceState = state.Capture();
        CommerceResult outOfStock = CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store",
            "cropASeed", 3, Morning, inventory, wallet, state,
            out noneWallet, out noneState);
        Assert.Equal(CommerceFailure.OutOfStock, outOfStock.Failure);
        Assert.Equal(20, outOfStock.UnitPrice);
        Assert.Equal(2, outOfStock.RemainingStock);
        Assert.Null(noneWallet);
        Assert.Null(noneState);
        AssertInventoryUnchanged(inventory, slots, inventoryRevision);
        AssertWalletUnchanged(wallet, walletState);
        AssertStateUnchanged(state, commerceState);

        CommerceResult final = CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store",
            "cropASeed", 2, Morning, inventory, wallet, state,
            out Wallet? finalWallet, out CommerceState? finalState);
        Assert.True(final.Succeeded);
        Assert.Equal(0, final.RemainingStock);
        Assert.Equal(260, finalWallet!.Gold);
        Assert.Equal(0, finalState!.RemainingShopStock(Catalog, "farm.store", "cropASeed"));
        Assert.Equal(18, inventory.Count("cropASeed"));

        CommerceResult exhausted = CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store",
            "cropASeed", 1, Morning, inventory, finalWallet, finalState,
            out _, out _);
        Assert.Equal(CommerceFailure.OutOfStock, exhausted.Failure);
        Assert.Equal(0, exhausted.RemainingStock);
    }

    [Fact]
    public void InfiniteOfferNeverRunsOutAndKeepsInfiniteMarker()
    {
        Inventory inventory = Inventory.CreateStarting(Items);
        Wallet wallet = Wallet.Create(Pricing);
        CommerceState state = CommerceState.Create(Catalog, 0);

        for (int purchase = 0; purchase < 2; purchase++)
        {
            int before = inventory.Count("wood");
            CommerceResult result = CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store",
                "wood", 10, Morning, inventory, wallet, state,
                out Wallet? nextWallet, out CommerceState? nextState);
            Assert.True(result.Succeeded);
            Assert.Equal(200, result.TotalPrice);
            Assert.Equal(-1, result.RemainingStock);
            Assert.Same(state, nextState);
            Assert.Equal(before + 10, inventory.Count("wood"));
            wallet = nextWallet!;
        }
        Assert.Equal(100, wallet.Gold);

        WalletSaveData walletState = wallet.CaptureState();
        InventorySlot[] slots = Snapshot(inventory);
        long revision = inventory.Revision;
        CommerceResult insufficient = CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store",
            "wood", 10, Morning, inventory, wallet, state,
            out Wallet? noneWallet, out CommerceState? noneState);
        Assert.Equal(CommerceFailure.InsufficientGold, insufficient.Failure);
        Assert.Equal(20, insufficient.UnitPrice);
        Assert.Equal(200, insufficient.TotalPrice);
        Assert.Equal(-1, insufficient.RemainingStock);
        Assert.Null(noneWallet);
        Assert.Null(noneState);
        Assert.Equal(100, wallet.Gold);
        AssertWalletUnchanged(wallet, walletState);
        AssertInventoryUnchanged(inventory, slots, revision);
    }

    [Fact]
    public void BuyRejectsInvalidItemsQuantitiesAndNonOpenStates()
    {
        Inventory inventory = Inventory.CreateStarting(Items);
        Wallet wallet = Wallet.Create(Pricing);
        CommerceState state = CommerceState.Create(Catalog, 0);
        InventorySlot[] slots = Snapshot(inventory);
        long revision = inventory.Revision;
        WalletSaveData walletState = wallet.CaptureState();
        CommerceStateSaveData commerceState = state.Capture();

        Assert.Equal(CommerceFailure.UnknownCommerce,
            CommerceService.TryBuy(Catalog, Items, Pricing, "farm.missing", "cropASeed", 1, Morning,
                inventory, wallet, state, out _, out _).Failure);
        Assert.Equal(CommerceFailure.InvalidItem,
            CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store", "cropAProduce", 1, Morning,
                inventory, wallet, state, out _, out _).Failure);
        Assert.Equal(CommerceFailure.InvalidItem,
            CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store", "noSuchItem", 1, Morning,
                inventory, wallet, state, out _, out _).Failure);
        Assert.Equal(CommerceFailure.InvalidQuantity,
            CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store", "cropASeed", 0, Morning,
                inventory, wallet, state, out _, out _).Failure);
        Assert.Equal(CommerceFailure.InvalidQuantity,
            CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store", "cropASeed", -1, Morning,
                inventory, wallet, state, out _, out _).Failure);
        Assert.Equal(CommerceFailure.NotOffered,
            CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store", "fertilizerQualityQuality", 1,
                Morning, inventory, wallet, state, out _, out _).Failure);

        Assert.Equal(CommerceFailure.ClosedDay,
            CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store", "cropASeed", 1,
                CommerceTestData.DayTicks(6, 9), inventory, wallet, state, out _, out _).Failure);
        Assert.Equal(CommerceFailure.ClosedSchedule,
            CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store", "cropASeed", 1,
                CommerceTestData.DayTicks(0, 18), inventory, wallet, state, out _, out _).Failure);
        Assert.Equal(CommerceFailure.ClosedDay,
            CommerceService.TryBuy(Catalog, Items, Pricing, "farm.itinerant", "cropASeed", 1,
                Morning, inventory, wallet, state, out _, out _).Failure);
        Assert.Equal(CommerceFailure.NotOffered,
            CommerceService.TryBuy(Catalog, Items, Pricing, "farm.itinerant", "cropASeed", 1,
                CommerceTestData.DayTicks(4, 9), inventory, wallet, state, out _, out _).Failure);

        AssertInventoryUnchanged(inventory, slots, revision);
        AssertWalletUnchanged(wallet, walletState);
        AssertStateUnchanged(state, commerceState);

        EconomyPricing poor = EconomyTestData.Pricing(root => root["startingGold"] = 15);
        Inventory freshInventory = Inventory.CreateStarting(Items);
        Wallet poorWallet = Wallet.Create(poor);
        CommerceState freshState = CommerceState.Create(Catalog, 0);
        InventorySlot[] freshSlots = Snapshot(freshInventory);
        long freshRevision = freshInventory.Revision;
        CommerceResult insufficient = CommerceService.TryBuy(Catalog, Items, poor, "farm.store", "wood", 1,
            Morning, freshInventory, poorWallet, freshState, out Wallet? noneWallet, out CommerceState? noneState);
        Assert.Equal(CommerceFailure.InsufficientGold, insufficient.Failure);
        Assert.Equal(20, insufficient.TotalPrice);
        Assert.Null(noneWallet);
        Assert.Null(noneState);
        AssertInventoryUnchanged(freshInventory, freshSlots, freshRevision);
        Assert.Equal(15, poorWallet.Gold);
    }

    [Fact]
    public void CustomAvailabilityLockedSeasonYearAndOverflowAreHonored()
    {
        var locked = CommerceTestData.ProductionDocument();
        CommerceTestData.Commerce(locked, "farm.store")["requiresFlag"] = "festival.open";
        CommerceCatalog lockedCatalog = CommerceTestData.Create(locked, Pricing, Items);
        Inventory inventory = Inventory.CreateStarting(Items);
        Wallet wallet = Wallet.Create(Pricing);
        CommerceState state = CommerceState.Create(lockedCatalog, 0);
        Assert.Equal(CommerceFailure.Locked, CommerceService.TryBuy(lockedCatalog, Items, Pricing,
            "farm.store", "cropASeed", 1, Morning, inventory, wallet, state, out _, out _).Failure);
        CommerceState unlocked = state.Unlock("festival.open");
        Assert.True(CommerceService.TryBuy(lockedCatalog, Items, Pricing, "farm.store", "cropASeed", 1,
            Morning, inventory, wallet, unlocked, out Wallet? paid, out CommerceState? stocked).Succeeded);
        Assert.Equal(480, paid!.Gold);
        Assert.Equal(11, stocked!.RemainingShopStock(lockedCatalog, "farm.store", "cropASeed"));

        var seasonalDocument = CommerceTestData.ProductionDocument();
        CommerceTestData.Commerce(seasonalDocument, "farm.store")["closedSeasons"] = new JsonArray(0);
        CommerceCatalog seasonal = CommerceTestData.Create(seasonalDocument, Pricing, Items);
        Assert.Equal(CommerceFailure.ClosedSeason, CommerceService.TryBuy(seasonal, Items, Pricing,
            "farm.store", "cropASeed", 1, Morning, inventory, wallet, state, out _, out _).Failure);

        var yearlyDocument = CommerceTestData.ProductionDocument();
        CommerceTestData.Commerce(yearlyDocument, "farm.store")["closedYears"] = new JsonArray(1);
        CommerceCatalog yearly = CommerceTestData.Create(yearlyDocument, Pricing, Items);
        Assert.Equal(CommerceFailure.ClosedYear, CommerceService.TryBuy(yearly, Items, Pricing,
            "farm.store", "cropASeed", 1, Morning, inventory, wallet, state, out _, out _).Failure);

        EconomyPricing overflowPricing = EconomyTestData.Pricing(root =>
        {
            root["buyPricePercent"] = 1000;
            EconomyTestData.SetItem(root, "wood", item => item["basePrice"] = 1_000_000_000);
        });
        CommerceCatalog overflowCatalog = CommerceTestData.ProductionCatalog(overflowPricing, Items);
        Wallet rich = Wallet.Create(overflowPricing);
        Inventory richInventory = Inventory.CreateStarting(Items);
        CommerceState richState = CommerceState.Create(overflowCatalog, 0);
        InventorySlot[] richSlots = Snapshot(richInventory);
        long richRevision = richInventory.Revision;
        WalletSaveData richWallet = rich.CaptureState();
        CommerceResult overflow = CommerceService.TryBuy(overflowCatalog, Items, overflowPricing,
            "farm.store", "wood", 1, Morning, richInventory, rich, richState,
            out Wallet? noneWallet, out CommerceState? noneState);
        Assert.Equal(CommerceFailure.GoldLimitExceeded, overflow.Failure);
        Assert.Null(noneWallet);
        Assert.Null(noneState);
        AssertInventoryUnchanged(richInventory, richSlots, richRevision);
        AssertWalletUnchanged(rich, richWallet);
        Assert.Equal(0, richState.Revision);
    }

    [Fact]
    public void BuySingleSlotItemRejectsDuplicateQuantityAndAlreadyOwned()
    {
        EconomyPricing pricing = EconomyTestData.Pricing(root =>
            EconomyTestData.SetItem(root, "starterSword", item =>
            {
                item["buyable"] = true;
                item["sellable"] = true;
                item["basePrice"] = 5;
            }));
        var document = CommerceTestData.ProductionDocument();
        System.Text.Json.Nodes.JsonArray offers = CommerceTestData.Commerce(document, "farm.store")["offers"]!.AsArray();
        offers.Clear();
        offers.Add(System.Text.Json.Nodes.JsonNode.Parse(
            """{"itemId":"starterSword","stock":2,"stockRule":"daily","maxPerTransaction":0,"pricePercent":100}"""));
        CommerceCatalog catalog = CommerceTestData.Create(document, pricing, Items);
        Inventory inventory = Inventory.CreateStarting(Items, includeSword: false);
        Wallet wallet = Wallet.Create(pricing);
        CommerceState state = CommerceState.Create(catalog, 0);
        InventorySlot[] slots = Snapshot(inventory);
        long revision = inventory.Revision;
        WalletSaveData walletState = wallet.CaptureState();

        CommerceResult tooMany = CommerceService.TryBuy(catalog, Items, pricing, "farm.store",
            "starterSword", 2, Morning, inventory, wallet, state, out _, out _);
        Assert.Equal(CommerceFailure.InvalidQuantity, tooMany.Failure);
        AssertInventoryUnchanged(inventory, slots, revision);
        AssertWalletUnchanged(wallet, walletState);
        Assert.Equal(0, state.Revision);

        CommerceResult first = CommerceService.TryBuy(catalog, Items, pricing, "farm.store",
            "starterSword", 1, Morning, inventory, wallet, state,
            out Wallet? paid, out CommerceState? stocked);
        Assert.True(first.Succeeded);
        Assert.Equal(10, first.UnitPrice);
        Assert.Equal(10, first.TotalPrice);
        Assert.Equal(1, first.RemainingStock);
        Assert.Equal(490, paid!.Gold);
        Assert.Equal(1, inventory.Count("starterSword"));

        slots = Snapshot(inventory);
        revision = inventory.Revision;
        WalletSaveData paidState = paid.CaptureState();
        CommerceResult owned = CommerceService.TryBuy(catalog, Items, pricing, "farm.store",
            "starterSword", 1, Morning, inventory, paid, stocked!,
            out Wallet? noneWallet, out CommerceState? noneState);
        Assert.Equal(CommerceFailure.AlreadyOwned, owned.Failure);
        Assert.Null(noneWallet);
        Assert.Null(noneState);
        AssertInventoryUnchanged(inventory, slots, revision);
        AssertWalletUnchanged(paid, paidState);
        Assert.Equal(1, stocked!.RemainingShopStock(catalog, "farm.store", "starterSword"));
    }

    [Fact]
    public void BuyWithFullInventoryFailsWithoutDebitOrStockConsumption()
    {
        Inventory inventory = Inventory.CreateStarting(Items);
        for (int slot = 0; slot < 5; slot++)
            Assert.Equal(99, inventory.Add("wood", 99, Items));
        Assert.All(inventory.Slots, slot => Assert.False(slot.IsEmpty));
        InventorySlot[] slots = Snapshot(inventory);
        long revision = inventory.Revision;
        Wallet wallet = Wallet.Create(Pricing);
        WalletSaveData walletState = wallet.CaptureState();
        CommerceState state = CommerceState.Create(Catalog, 0);

        CommerceResult result = CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store",
            "sprinklerBasic", 1, Morning, inventory, wallet, state,
            out Wallet? noneWallet, out CommerceState? noneState);

        Assert.Equal(CommerceFailure.InsufficientSpace, result.Failure);
        Assert.Equal(200, result.UnitPrice);
        Assert.Equal(200, result.TotalPrice);
        Assert.Null(noneWallet);
        Assert.Null(noneState);
        AssertInventoryUnchanged(inventory, slots, revision);
        AssertWalletUnchanged(wallet, walletState);
        Assert.Equal(2, state.RemainingShopStock(Catalog, "farm.store", "sprinklerBasic"));
        Assert.Equal(0, state.Revision);
    }

    [Fact]
    public void BuyFertilizerAndItinerantSaplingUseAuthoredOffersAndStock()
    {
        Inventory inventory = Inventory.CreateStarting(Items);
        Wallet wallet = Wallet.Create(Pricing);
        CommerceState state = CommerceState.Create(Catalog, 0);
        CommerceResult fertilizer = CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store",
            "fertilizerQualityBasic", 2, Morning, inventory, wallet, state,
            out Wallet? afterFertilizer, out CommerceState? afterState);
        Assert.True(fertilizer.Succeeded);
        Assert.Equal(60, fertilizer.UnitPrice);
        Assert.Equal(120, fertilizer.TotalPrice);
        Assert.Equal(4, fertilizer.RemainingStock);
        Assert.Equal(380, afterFertilizer!.Gold);
        Assert.Equal(2, inventory.Count("fertilizerQualityBasic"));

        long friday = CommerceTestData.DayTicks(4, 9);
        EconomyPricing visitPricing = EconomyTestData.Pricing(root => root["startingGold"] = 10_000);
        bool foundSeed = false;
        for (uint seed = 1; seed < 200 && !foundSeed; seed++)
        {
            CommerceState visit = CommerceState.Create(Catalog, 4)
                .EnsureItinerantOffer(Catalog, Items, visitPricing, seed, friday);
            CommerceItinerantOfferState? sapling = visit.Itinerant!.Offers.FirstOrDefault(offer =>
                Items.Get(offer.ItemId).Category == ItemCategory.Sapling);
            if (sapling is null) continue;
            foundSeed = true;
            Inventory visitInventory = Inventory.CreateStarting(Items);
            Wallet visitWallet = Wallet.Create(visitPricing);
            CommerceResult bought = CommerceService.TryBuy(Catalog, Items, visitPricing, "farm.itinerant",
                sapling.ItemId, 1, friday, visitInventory, visitWallet, visit,
                out Wallet? visitPaid, out CommerceState? visitAfter);
            Assert.True(bought.Succeeded);
            Assert.Equal(sapling.UnitPrice, bought.UnitPrice);
            Assert.Equal(sapling.UnitPrice, bought.TotalPrice);
            Assert.Equal(1, bought.RemainingStock);
            Assert.Equal(10_000 - sapling.UnitPrice, visitPaid!.Gold);
            Assert.Equal(1, visitInventory.Count(sapling.ItemId));
            Assert.Equal(1, visitAfter!.Itinerant!.Offers.Single(offer => offer.ItemId == sapling.ItemId).RemainingStock);

            CommerceResult limited = CommerceService.TryBuy(Catalog, Items, visitPricing, "farm.itinerant",
                sapling.ItemId, 2, friday, visitInventory, visitPaid, visitAfter, out _, out _);
            Assert.Equal(CommerceFailure.LimitExceeded, limited.Failure);
            Assert.Equal(sapling.UnitPrice, limited.UnitPrice);
        }
        Assert.True(foundSeed, "Nenhuma seed de teste gerou muda na oferta itinerante.");
    }

    [Fact]
    public void SellDirectPaysQualityPriceAndRecordsSeparateDirectSale()
    {
        Inventory inventory = Inventory.CreateStarting(Items);
        Assert.Equal(3, inventory.Add("cropAProduce", 3, Items, CropQuality.Normal));
        Assert.Equal(2, inventory.Add("cropAProduce", 2, Items, CropQuality.Silver));
        Assert.Equal(1, inventory.Add("cropAProduce", 1, Items, CropQuality.Gold));
        Assert.Equal(1, inventory.Add("cropAProduce", 1, Items, CropQuality.Iridium));
        Wallet wallet = Wallet.Create(Pricing);
        CommerceState state = CommerceState.Create(Catalog, 0);

        CommerceResult normal = CommerceService.TrySell(Catalog, Items, Pricing, "farm.buyer",
            "cropAProduce", 2, CropQuality.Normal, Morning, inventory, wallet, state,
            out Wallet? paid, out CommerceState? afterState);
        Assert.True(normal.Succeeded);
        Assert.Equal(35, normal.UnitPrice);
        Assert.Equal(70, normal.TotalPrice);
        Assert.Equal(0, normal.RemainingStock);
        Assert.Same(state, afterState);
        Assert.Equal(570, paid!.Gold);
        Assert.Equal(1, paid.Revision);
        Assert.Equal(70, paid.LifetimeEarnings);
        WalletEntrySaveData entry = Assert.Single(paid.Entries);
        Assert.Equal(WalletTransactionType.DirectSale, entry.Type);
        Assert.Equal(WalletTransactionDirection.Credit, entry.Direction);
        Assert.Equal(70, entry.Delta);
        Assert.Equal(500, entry.BalanceBefore);
        Assert.Equal(570, entry.BalanceAfter);
        Assert.Equal("sell", entry.Reason);
        Assert.Equal("farm.buyer", entry.ShopId);
        Assert.Equal("direct", entry.Channel);
        Assert.Equal(2, entry.Quantity);
        Assert.Equal(CropQuality.Normal, entry.Quality);
        Assert.Equal(35, entry.UnitPrice);
        Assert.Equal(5, inventory.Count("cropAProduce"));

        var qualities = new (CropQuality Quality, long Price)[]
        {
            (CropQuality.Silver, 43), (CropQuality.Gold, 52), (CropQuality.Iridium, 70),
        };
        foreach ((CropQuality quality, long price) in qualities)
        {
            long beforeGold = paid!.Gold;
            CommerceResult sold = CommerceService.TrySell(Catalog, Items, Pricing, "farm.buyer",
                "cropAProduce", 1, quality, Morning, inventory, paid, state,
                out Wallet? nextPaid, out CommerceState? nextState);
            Assert.True(sold.Succeeded);
            Assert.Equal(price, sold.UnitPrice);
            Assert.Equal(price, sold.TotalPrice);
            Assert.Equal(beforeGold + price, nextPaid!.Gold);
            Assert.Equal(quality, nextPaid.Entries[^1].Quality);
            Assert.Equal(price, nextPaid.LifetimeEarnings - paid.LifetimeEarnings);
            Assert.Same(state, nextState);
            paid = nextPaid;
        }
        Assert.Equal(2, inventory.Count("cropAProduce"));
        Assert.Equal(570 + 43 + 52 + 70, paid!.Gold);
        Assert.Equal(70 + 43 + 52 + 70, paid.LifetimeEarnings);
    }

    [Fact]
    public void SellRejectsInvalidItemQualityAcceptanceLimitAndQuantityWithoutMutation()
    {
        Inventory inventory = Inventory.CreateStarting(Items);
        Assert.Equal(3, inventory.Add("cropAProduce", 3, Items));
        Assert.Equal(1, inventory.Add("wood", 1, Items));
        Assert.Equal(2, inventory.Add("cropASeed", 2, Items));
        Assert.Equal(1, inventory.Add("fertilizerQualityBasic", 1, Items));
        Wallet wallet = Wallet.Create(Pricing);
        CommerceState state = CommerceState.Create(Catalog, 0);
        InventorySlot[] slots = Snapshot(inventory);
        long revision = inventory.Revision;
        WalletSaveData walletState = wallet.CaptureState();

        Assert.Equal(CommerceFailure.UnknownCommerce, CommerceService.TrySell(Catalog, Items, Pricing,
            "farm.missing", "cropAProduce", 1, CropQuality.Normal, Morning, inventory, wallet, state,
            out _, out _).Failure);
        Assert.Equal(CommerceFailure.InvalidItem, CommerceService.TrySell(Catalog, Items, Pricing,
            "farm.buyer", "noSuchItem", 1, CropQuality.Normal, Morning, inventory, wallet, state,
            out _, out _).Failure);
        Assert.Equal(CommerceFailure.InvalidItem, CommerceService.TrySell(Catalog, Items, Pricing,
            "farm.buyer", "hoe", 1, CropQuality.Normal, Morning, inventory, wallet, state,
            out _, out _).Failure);
        Assert.Equal(CommerceFailure.InvalidQuantity, CommerceService.TrySell(Catalog, Items, Pricing,
            "farm.buyer", "cropAProduce", 0, CropQuality.Normal, Morning, inventory, wallet, state,
            out _, out _).Failure);
        Assert.Equal(CommerceFailure.InvalidQuality, CommerceService.TrySell(Catalog, Items, Pricing,
            "farm.buyer", "fertilizerQualityBasic", 1, CropQuality.Silver, Morning, inventory, wallet, state,
            out _, out _).Failure);
        Assert.Equal(CommerceFailure.InvalidQuality, CommerceService.TrySell(Catalog, Items, Pricing,
            "farm.buyer", "cropAProduce", 1, (CropQuality)99, Morning, inventory, wallet, state,
            out _, out _).Failure);
        Assert.Equal(CommerceFailure.NotAccepted, CommerceService.TrySell(Catalog, Items, Pricing,
            "farm.store", "cropASeed", 1, CropQuality.Normal, Morning, inventory, wallet, state,
            out _, out _).Failure);
        Assert.Equal(CommerceFailure.LimitExceeded, CommerceService.TrySell(Catalog, Items, Pricing,
            "farm.buyer", "cropAProduce", 100, CropQuality.Normal, Morning, inventory, wallet, state,
            out _, out _).Failure);
        Assert.Equal(CommerceFailure.InsufficientItems, CommerceService.TrySell(Catalog, Items, Pricing,
            "farm.buyer", "cropAProduce", 4, CropQuality.Normal, Morning, inventory, wallet, state,
            out _, out _).Failure);
        Assert.Equal(CommerceFailure.InsufficientItems, CommerceService.TrySell(Catalog, Items, Pricing,
            "farm.buyer", "cropAProduce", 1, CropQuality.Silver, Morning, inventory, wallet, state,
            out _, out _).Failure);
        Assert.Equal(CommerceFailure.ClosedSchedule, CommerceService.TrySell(Catalog, Items, Pricing,
            "farm.buyer", "cropAProduce", 1, CropQuality.Normal, CommerceTestData.DayTicks(0, 20),
            inventory, wallet, state, out _, out _).Failure);
        Assert.Equal(CommerceFailure.InvalidState,
            CommerceService.TrySell(Catalog, Items, Pricing, "farm.buyer", "cropAProduce", 1,
                CropQuality.Normal, Morning, inventory, wallet, state, out _, out _, " ").Failure);

        AssertInventoryUnchanged(inventory, slots, revision);
        AssertWalletUnchanged(wallet, walletState);
        Assert.Equal(3, inventory.Count("cropAProduce"));

        EconomyPricing capped = EconomyTestData.Pricing(root =>
        {
            root["startingGold"] = 2_147_483_640;
            root["maxGold"] = 2_147_483_647;
        });
        Inventory cappedInventory = Inventory.CreateStarting(Items);
        Assert.Equal(1, cappedInventory.Add("cropAProduce", 1, Items));
        Wallet cappedWallet = Wallet.Create(capped);
        CommerceState cappedState = CommerceState.Create(Catalog, 0);
        InventorySlot[] cappedSlots = Snapshot(cappedInventory);
        long cappedRevision = cappedInventory.Revision;
        CommerceResult cappedResult = CommerceService.TrySell(Catalog, Items, Pricing, "farm.buyer",
            "cropAProduce", 1, CropQuality.Normal, Morning, cappedInventory, cappedWallet, cappedState,
            out Wallet? noneWallet, out CommerceState? noneState);
        Assert.Equal(CommerceFailure.GoldLimitExceeded, cappedResult.Failure);
        Assert.Equal(35, cappedResult.UnitPrice);
        Assert.Null(noneWallet);
        Assert.Null(noneState);
        AssertInventoryUnchanged(cappedInventory, cappedSlots, cappedRevision);
        Assert.Equal(2_147_483_640, cappedWallet.Gold);
    }

    [Fact]
    public void BuyAndSellIdempotencyKeysPreventDoubleChargeOrDuplicateSaleEvenAfterReload()
    {
        Inventory inventory = Inventory.CreateStarting(Items);
        Wallet wallet = Wallet.Create(Pricing);
        CommerceState state = CommerceState.Create(Catalog, 0);
        long inventoryRevision = inventory.Revision;

        CommerceResult bought = CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store",
            "cropASeed", 5, Morning, inventory, wallet, state,
            out Wallet? afterBuy, out CommerceState? afterBuyState, "buy-key-1");
        Assert.True(bought.Succeeded);
        Assert.Equal(400, afterBuy!.Gold);
        Assert.Equal(7, afterBuyState!.RemainingShopStock(Catalog, "farm.store", "cropASeed"));
        InventorySlot[] buySlots = Snapshot(inventory);
        long buyRevision = inventory.Revision;
        Assert.Equal(inventoryRevision + 1, buyRevision);
        WalletSaveData buyWallet = afterBuy.CaptureState();
        CommerceStateSaveData buyCommerce = afterBuyState.Capture();

        CommerceResult duplicateBuy = CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store",
            "cropASeed", 5, Morning, inventory, afterBuy, afterBuyState,
            out Wallet? noneWallet, out CommerceState? noneState, "buy-key-1");
        Assert.Equal(CommerceFailure.Duplicate, duplicateBuy.Failure);
        Assert.Equal(100, duplicateBuy.TotalPrice);
        Assert.Null(noneWallet);
        Assert.Null(noneState);
        AssertInventoryUnchanged(inventory, buySlots, buyRevision);
        AssertWalletUnchanged(afterBuy, buyWallet);
        AssertStateUnchanged(afterBuyState, buyCommerce);
        Assert.Equal(11, inventory.Count("cropASeed"));

        Wallet reloadedWallet = Wallet.Restore(buyWallet, Pricing);
        CommerceState reloadedState = CommerceState.Restore(buyCommerce, Catalog, Pricing, Items, 0);
        CommerceResult reloadDuplicate = CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store",
            "cropASeed", 5, Morning, inventory, reloadedWallet, reloadedState,
            out Wallet? noneReloadWallet, out CommerceState? noneReloadState, "buy-key-1");
        Assert.Equal(CommerceFailure.Duplicate, reloadDuplicate.Failure);
        Assert.Null(noneReloadWallet);
        Assert.Null(noneReloadState);
        AssertInventoryUnchanged(inventory, buySlots, buyRevision);

        Assert.Equal(2, inventory.Add("cropAProduce", 2, Items));
        CommerceResult sold = CommerceService.TrySell(Catalog, Items, Pricing, "farm.buyer",
            "cropAProduce", 1, CropQuality.Normal, Morning, inventory, reloadedWallet, reloadedState,
            out Wallet? afterSell, out CommerceState? afterSellState, "sell-key-1");
        Assert.True(sold.Succeeded);
        Assert.Equal(435, afterSell!.Gold);
        Assert.Same(reloadedState, afterSellState);
        InventorySlot[] sellSlots = Snapshot(inventory);
        long sellRevision = inventory.Revision;
        WalletSaveData sellWallet = afterSell.CaptureState();
        Assert.Equal(1, inventory.Count("cropAProduce"));

        CommerceResult duplicateSell = CommerceService.TrySell(Catalog, Items, Pricing, "farm.buyer",
            "cropAProduce", 1, CropQuality.Normal, Morning, inventory, afterSell, afterSellState!,
            out Wallet? noneSellWallet, out CommerceState? noneSellState, "sell-key-1");
        Assert.Equal(CommerceFailure.Duplicate, duplicateSell.Failure);
        Assert.Null(noneSellWallet);
        Assert.Null(noneSellState);
        AssertInventoryUnchanged(inventory, sellSlots, sellRevision);
        AssertWalletUnchanged(afterSell, sellWallet);
        Assert.Equal(1, inventory.Count("cropAProduce"));

        foreach (string invalidKey in new[] { "", " ", new string('k', 129), "bad\tkey" })
        {
            CommerceResult invalid = CommerceService.TrySell(Catalog, Items, Pricing, "farm.buyer",
                "cropAProduce", 1, CropQuality.Normal, Morning, inventory, afterSell, afterSellState!,
                out _, out _, invalidKey);
            Assert.Equal(CommerceFailure.InvalidState, invalid.Failure);
            AssertInventoryUnchanged(inventory, sellSlots, sellRevision);
        }
    }

    [Fact]
    public void StaleWalletStateOrInventoryRejectsCommitWithoutPartialMutation()
    {
        Inventory inventory = Inventory.CreateStarting(Items);
        Wallet wallet = Wallet.Create(Pricing);
        CommerceState state = CommerceState.Create(Catalog, 0);
        InventorySlot[] slots = Snapshot(inventory);
        long revision = inventory.Revision;

        CommercePlan plan = CommerceService.PrepareBuy(Catalog, Items, Pricing, "farm.store",
            "cropASeed", 1, Morning, inventory, wallet, state, "plan-key");
        Assert.True(plan.Result.Succeeded);
        Wallet otherWallet = Wallet.Create(Pricing);
        Assert.False(plan.Commit(otherWallet, state, out Wallet? staleWallet, out CommerceState? staleState));
        Assert.Equal(CommerceFailure.StaleState, plan.Result.Failure);
        Assert.Null(staleWallet);
        Assert.Null(staleState);
        AssertInventoryUnchanged(inventory, slots, revision);

        CommerceState unlocked = state.Unlock("some.flag");
        Assert.False(plan.Commit(wallet, unlocked, out staleWallet, out staleState));
        Assert.Equal(CommerceFailure.StaleState, plan.Result.Failure);
        Assert.Null(staleWallet);
        Assert.Null(staleState);
        AssertInventoryUnchanged(inventory, slots, revision);
        Assert.Equal(500, wallet.Gold);
        Assert.Equal(12, state.RemainingShopStock(Catalog, "farm.store", "cropASeed"));

        CommercePlan freshPlan = CommerceService.PrepareBuy(Catalog, Items, Pricing, "farm.store",
            "cropASeed", 1, Morning, inventory, wallet, state, "plan-key-2");
        Assert.True(freshPlan.Result.Succeeded);
        Assert.Equal(1, inventory.Add("wood", 1, Items));
        InventorySlot[] afterExternalEdit = Snapshot(inventory);
        long afterExternalRevision = inventory.Revision;
        Assert.False(freshPlan.Commit(wallet, state, out staleWallet, out staleState));
        Assert.Equal(CommerceFailure.StaleState, freshPlan.Result.Failure);
        Assert.Null(staleWallet);
        Assert.Null(staleState);
        AssertInventoryUnchanged(inventory, afterExternalEdit, afterExternalRevision);
        Assert.Equal(6, inventory.Count("cropASeed"));
        Assert.Equal(500, wallet.Gold);
        Assert.Equal(12, state.RemainingShopStock(Catalog, "farm.store", "cropASeed"));

        CommercePlan direct = CommerceService.PrepareBuy(Catalog, Items, Pricing, "farm.store",
            "cropASeed", 1, Morning, inventory, wallet, state, "plan-key-3");
        Assert.True(direct.Commit(wallet, state, out Wallet? paid, out CommerceState? stocked));
        Assert.Equal(480, paid!.Gold);
        Assert.Equal(7, inventory.Count("cropASeed"));
        Assert.Equal(11, stocked!.RemainingShopStock(Catalog, "farm.store", "cropASeed"));
        InventorySlot[] committedSlots = Snapshot(inventory);
        long committedRevision = inventory.Revision;
        Assert.False(direct.Commit(wallet, state, out Wallet? replays, out CommerceState? replayState));
        Assert.Null(replays);
        Assert.Null(replayState);
        AssertInventoryUnchanged(inventory, committedSlots, committedRevision);
    }

    [Fact]
    public void TryBuyReturnsStaleStateWhenInventoryChangesBetweenPrepareAndCommit()
    {
        Inventory inventory = Inventory.CreateStarting(Items);
        Wallet wallet = Wallet.Create(Pricing);
        CommerceState state = CommerceState.Create(Catalog, 0);
        CommercePlan plan = CommerceService.PrepareBuy(Catalog, Items, Pricing, "farm.store",
            "cropASeed", 1, Morning, inventory, wallet, state, "stale-buy-key");
        Assert.True(plan.Result.Succeeded);
        Assert.Equal(1, inventory.Add("wood", 1, Items));
        InventorySlot[] expected = Snapshot(inventory);
        long revision = inventory.Revision;

        Assert.False(plan.Commit(wallet, state, out Wallet? updatedWallet, out CommerceState? updatedState));
        Assert.Equal(CommerceFailure.StaleState, plan.Result.Failure);
        Assert.Null(updatedWallet);
        Assert.Null(updatedState);
        AssertInventoryUnchanged(inventory, expected, revision);
        Assert.Equal(500, wallet.Gold);
        Assert.Equal(12, state.RemainingShopStock(Catalog, "farm.store", "cropASeed"));
    }

    [Fact]
    public void FindAcceptMatchesExplicitItemsAndCategoriesIgnoringCase()
    {
        CommerceDefinition definition = new("test.accept", "Teste", "npc", "farm", "farm.neighbor",
            [new CommerceScheduleWindow(360, 1200)],
            Accepts: [new CommerceAcceptDefinition(Categories: ["PRODUCE"], Items: ["wood"], PricePercent: 75)]);
        Assert.NotNull(CommerceService.FindAccept(definition, Items.Get("wood")));
        Assert.NotNull(CommerceService.FindAccept(definition, Items.Get("cropAProduce")));
        Assert.NotNull(CommerceService.FindAccept(definition, Items.Get("stone")));
        Assert.Null(CommerceService.FindAccept(definition, Items.Get("cropASeed")));
        Assert.Equal(75, CommerceService.FindAccept(definition, Items.Get("wood"))!.PricePercent);

        CommerceDefinition explicitOnly = new("test.items", "Itens", "npc", "farm", "farm.neighbor",
            [new CommerceScheduleWindow(360, 1200)],
            Accepts: [new CommerceAcceptDefinition(Items: ["wood"], PricePercent: 80)]);
        Assert.NotNull(CommerceService.FindAccept(explicitOnly, Items.Get("wood")));
        Assert.Null(CommerceService.FindAccept(explicitOnly, Items.Get("cropAProduce")));
    }
}
