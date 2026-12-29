using System.Text.Json.Nodes;
using CCChaos.Engine.Containers;
using CCChaos.Game;
using CCChaos.Game.Containers;
using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Ampliações de mochila no Armazém da Fazenda: Mochila Grande (12→24) e Mochila de Luxo
/// (24→36), com pré-requisito, preço, carteira, estoque, persistência e layouts responsivos.
/// </summary>
public sealed class BackpackUpgradeTests
{
    private static readonly ItemCatalog Items = FarmingTestData.Items();
    private static readonly EconomyPricing Pricing = EconomyTestData.ProductionPricing();
    private static readonly CommerceCatalog Catalog = CommerceTestData.ProductionCatalog(Pricing, Items);
    private static readonly long Morning = CommerceTestData.DayTicks(0, 9);

    private static Wallet FundedWallet(long target)
    {
        Wallet wallet = Wallet.Create(Pricing);
        Assert.True(wallet.TryApply(target - wallet.Gold, "test", out Wallet? funded));
        return funded!;
    }

    private static InventorySlotSaveData[] EmptySlots(int count) =>
        Enumerable.Range(0, count).Select(_ => new InventorySlotSaveData()).ToArray();

    private static Point Center(Rectangle rectangle) =>
        new(rectangle.X + rectangle.Width / 2, rectangle.Y + rectangle.Height / 2);

    [Fact]
    public void ProductionContentDefinesBothBackpacksAndTheirStoreOffers()
    {
        Assert.Equal(92, Items.Items.Count);
        Assert.Equal("Sprites/Farming/Phase28Icons", Items.IconTextureAsset);

        ItemDefinition large = Items.Get("backpackLarge");
        Assert.Equal("Mochila Grande", large.DisplayName);
        Assert.Equal(ItemCategory.Backpack, large.Category);
        Assert.Equal(1, large.MaxStack);
        Assert.Equal(-1, large.AtlasFrame);
        Assert.Equal(BackpackIconAtlas.LargePackFrame, large.IconFrame);
        Assert.Equal(BackpackIconAtlas.TextureAsset, large.IconTextureAsset);
        Assert.True(large.IsBackpack);

        ItemDefinition deluxe = Items.Get("backpackDeluxe");
        Assert.Equal("Mochila de Luxo", deluxe.DisplayName);
        Assert.Equal(ItemCategory.Backpack, deluxe.Category);
        Assert.Equal(1, deluxe.MaxStack);
        Assert.Equal(-1, deluxe.AtlasFrame);
        Assert.Equal(BackpackIconAtlas.DeluxePackFrame, deluxe.IconFrame);
        Assert.Equal(BackpackIconAtlas.TextureAsset, deluxe.IconTextureAsset);
        Assert.True(deluxe.IsBackpack);

        Assert.True(Pricing.TryGetItemPrice("backpackLarge", out EconomyItemPrice? largePrice));
        Assert.NotNull(largePrice);
        Assert.Equal(1000, largePrice!.BasePrice);
        Assert.True(largePrice.Buyable);
        Assert.False(largePrice.Sellable);
        Assert.Equal(2000, Pricing.GetBuyPrice("backpackLarge"));

        Assert.True(Pricing.TryGetItemPrice("backpackDeluxe", out EconomyItemPrice? deluxePrice));
        Assert.NotNull(deluxePrice);
        Assert.Equal(5000, deluxePrice!.BasePrice);
        Assert.True(deluxePrice.Buyable);
        Assert.False(deluxePrice.Sellable);
        Assert.Equal(10000, Pricing.GetBuyPrice("backpackDeluxe"));

        CommerceDefinition store = Catalog.Get("farm.store");
        CommerceOfferDefinition largeOffer = store.Offers!
            .Single(offer => offer.ItemId == "backpackLarge");
        Assert.Equal(1, largeOffer.Stock);
        Assert.Equal("daily", largeOffer.StockRule);
        Assert.Equal(1, largeOffer.MaxPerTransaction);
        Assert.Equal(100, largeOffer.PricePercent);

        CommerceOfferDefinition deluxeOffer = store.Offers!
            .Single(offer => offer.ItemId == "backpackDeluxe");
        Assert.Equal(1, deluxeOffer.Stock);
        Assert.Equal("daily", deluxeOffer.StockRule);
        Assert.Equal(1, deluxeOffer.MaxPerTransaction);
        Assert.Equal(100, deluxeOffer.PricePercent);
    }

    [Fact]
    public void BackpackIconAtlasLayoutMatchesTheContract()
    {
        Assert.Equal("Sprites/UI/BackpackIcons", BackpackIconAtlas.TextureAsset);
        Assert.Equal(32, BackpackIconAtlas.TextureWidth);
        Assert.Equal(16, BackpackIconAtlas.TextureHeight);
        Assert.Equal(16, BackpackIconAtlas.CellSize);
        Assert.Equal(2, BackpackIconAtlas.Columns);
        Assert.Equal(1, BackpackIconAtlas.Rows);
        Assert.Equal(2, BackpackIconAtlas.FrameCount);
        Assert.Equal(0, BackpackIconAtlas.LargePackFrame);
        Assert.Equal(1, BackpackIconAtlas.DeluxePackFrame);
        Assert.Equal(new Rectangle(0, 0, 16, 16),
            BackpackIconAtlas.GetCell(BackpackIconAtlas.LargePackFrame));
        Assert.Equal(new Rectangle(16, 0, 16, 16),
            BackpackIconAtlas.GetCell(BackpackIconAtlas.DeluxePackFrame));
        Assert.True(BackpackIconAtlas.IsValidFrame(BackpackIconAtlas.LargePackFrame));
        Assert.True(BackpackIconAtlas.IsValidFrame(BackpackIconAtlas.DeluxePackFrame));
        Assert.False(BackpackIconAtlas.IsValidFrame(-1));
        Assert.False(BackpackIconAtlas.IsValidFrame(BackpackIconAtlas.FrameCount));
        Assert.Throws<ArgumentOutOfRangeException>(() => BackpackIconAtlas.GetCell(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            BackpackIconAtlas.GetCell(BackpackIconAtlas.FrameCount));
    }

    [Fact]
    public void StorePurchaseUpgradesBackpackFromTwelveToTwentyFourToThirtySixSlots()
    {
        Inventory inventory = Inventory.CreateStarting(Items);
        InventorySlot[] originalSlots = inventory.Slots.ToArray();
        Wallet wallet = FundedWallet(20000);
        CommerceState state = CommerceState.Create(Catalog, 0);
        Assert.Equal(12, inventory.Slots.Count);

        string stateBeforePrerequisite = CommerceTestData.SaveSnapshot(state.Capture());
        Wallet walletBeforePrerequisite = wallet;
        long inventoryRevision = inventory.Revision;

        CommerceResult prerequisite = CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store",
            "backpackDeluxe", 1, Morning, inventory, wallet, state,
            out Wallet? prerequisiteWallet, out CommerceState? prerequisiteState);

        Assert.Equal(CommerceFailure.PrerequisiteMissing, prerequisite.Failure);
        Assert.False(prerequisite.Succeeded);
        Assert.Null(prerequisiteWallet);
        Assert.Null(prerequisiteState);
        Assert.Equal(12, inventory.Slots.Count);
        Assert.Equal(inventoryRevision, inventory.Revision);
        Assert.Equal(originalSlots, inventory.Slots.ToArray());
        Assert.Same(walletBeforePrerequisite, wallet);
        Assert.Equal(20000, wallet.Gold);
        Assert.Equal(CommerceTestData.SaveSnapshot(state.Capture()), stateBeforePrerequisite);

        int walletEntries = wallet.Entries.Count;
        long stateRevision = state.Revision;

        CommerceResult large = CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store",
            "backpackLarge", 1, Morning, inventory, wallet, state,
            out Wallet? updatedWallet, out CommerceState? updatedState);

        Assert.True(large.Succeeded);
        Assert.Equal(CommerceFailure.None, large.Failure);
        Assert.Equal(2000, large.UnitPrice);
        Assert.Equal(2000, large.TotalPrice);
        Assert.Equal(0, large.RemainingStock);
        Assert.NotNull(updatedWallet);
        Assert.NotNull(updatedState);
        Assert.Equal(18000, updatedWallet!.Gold);
        Assert.Equal(walletEntries + 1, updatedWallet.Entries.Count);
        WalletEntrySaveData largeEntry = updatedWallet.Entries.Last();
        Assert.Equal(WalletTransactionType.Purchase, largeEntry.Type);
        Assert.Equal(WalletTransactionDirection.Debit, largeEntry.Direction);
        Assert.Equal(-2000, largeEntry.Delta);
        Assert.Equal(20000, largeEntry.BalanceBefore);
        Assert.Equal(18000, largeEntry.BalanceAfter);
        Assert.Equal("buy", largeEntry.Reason);
        Assert.Equal("backpackLarge", largeEntry.ItemId);
        Assert.Equal("farm.store", largeEntry.ShopId);
        Assert.Equal("shop", largeEntry.Channel);
        Assert.Equal(1, largeEntry.Quantity);
        Assert.Equal(CropQuality.Normal, largeEntry.Quality);
        Assert.Equal(2000, largeEntry.UnitPrice);
        Assert.Equal(2000, largeEntry.TotalPrice);
        Assert.False(string.IsNullOrWhiteSpace(largeEntry.IdempotencyKey));
        Assert.Equal(stateRevision + 1, updatedState!.Revision);
        Assert.Equal(0, updatedState.RemainingShopStock(Catalog, "farm.store", "backpackLarge"));
        Assert.Equal(1, updatedState.RemainingShopStock(Catalog, "farm.store", "backpackDeluxe"));
        Assert.Equal(inventoryRevision + 1, inventory.Revision);
        Assert.Equal(24, inventory.Slots.Count);
        for (int index = 0; index < originalSlots.Length; index++)
            Assert.Equal(originalSlots[index], inventory.Slots[index]);
        for (int index = originalSlots.Length; index < inventory.Slots.Count; index++)
            Assert.True(inventory.Slots[index].IsEmpty);
        Assert.Equal(20000, wallet.Gold);
        Assert.Equal(stateRevision, state.Revision);
        Assert.Equal(1, state.RemainingShopStock(Catalog, "farm.store", "backpackLarge"));

        wallet = updatedWallet;
        state = updatedState;
        InventorySlot[] slotsAt24 = inventory.Slots.ToArray();
        long revisionAt24 = inventory.Revision;

        CommerceState freshState = CommerceState.Create(Catalog, 0);
        string freshStateBefore = CommerceTestData.SaveSnapshot(freshState.Capture());
        int walletCountBeforeOwned = wallet.Entries.Count;
        CommerceResult repurchase = CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store",
            "backpackLarge", 1, Morning, inventory, wallet, freshState,
            out Wallet? repurchaseWallet, out CommerceState? repurchaseState);

        Assert.Equal(CommerceFailure.AlreadyOwned, repurchase.Failure);
        Assert.Null(repurchaseWallet);
        Assert.Null(repurchaseState);
        Assert.Equal(24, inventory.Slots.Count);
        Assert.Equal(revisionAt24, inventory.Revision);
        Assert.Equal(slotsAt24, inventory.Slots.ToArray());
        Assert.Equal(walletCountBeforeOwned, wallet.Entries.Count);
        Assert.Equal(CommerceTestData.SaveSnapshot(freshState.Capture()), freshStateBefore);
        Assert.Equal(1, freshState.RemainingShopStock(Catalog, "farm.store", "backpackLarge"));

        string stateBeforeDeluxe = CommerceTestData.SaveSnapshot(state.Capture());
        int entriesBeforeDeluxe = wallet.Entries.Count;
        long revisionBeforeDeluxe = inventory.Revision;

        CommerceResult deluxe = CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store",
            "backpackDeluxe", 1, Morning, inventory, wallet, state,
            out Wallet? deluxeWallet, out CommerceState? deluxeState);

        Assert.True(deluxe.Succeeded);
        Assert.Equal(CommerceFailure.None, deluxe.Failure);
        Assert.Equal(10000, deluxe.UnitPrice);
        Assert.Equal(10000, deluxe.TotalPrice);
        Assert.Equal(0, deluxe.RemainingStock);
        Assert.NotNull(deluxeWallet);
        Assert.NotNull(deluxeState);
        Assert.Equal(8000, deluxeWallet!.Gold);
        Assert.Equal(entriesBeforeDeluxe + 1, deluxeWallet.Entries.Count);
        WalletEntrySaveData deluxeEntry = deluxeWallet.Entries.Last();
        Assert.Equal(WalletTransactionType.Purchase, deluxeEntry.Type);
        Assert.Equal(-10000, deluxeEntry.Delta);
        Assert.Equal("backpackDeluxe", deluxeEntry.ItemId);
        Assert.Equal(10000, deluxeEntry.TotalPrice);
        Assert.Equal(0, deluxeState!.RemainingShopStock(Catalog, "farm.store", "backpackDeluxe"));
        Assert.Equal(revisionBeforeDeluxe + 1, inventory.Revision);
        Assert.Equal(36, inventory.Slots.Count);
        for (int index = 0; index < slotsAt24.Length; index++)
            Assert.Equal(slotsAt24[index], inventory.Slots[index]);
        for (int index = slotsAt24.Length; index < inventory.Slots.Count; index++)
            Assert.True(inventory.Slots[index].IsEmpty);
        Assert.Equal(stateBeforeDeluxe, CommerceTestData.SaveSnapshot(state.Capture()));

        InventorySlot[] slotsAt36 = inventory.Slots.ToArray();
        CommerceState anotherFreshState = CommerceState.Create(Catalog, 0);
        string anotherFreshStateBefore = CommerceTestData.SaveSnapshot(anotherFreshState.Capture());
        Wallet maxWalletSource = FundedWallet(20000);
        int maxWalletEntries = maxWalletSource.Entries.Count;
        CommerceResult maxRepurchase = CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store",
            "backpackDeluxe", 1, Morning, inventory, maxWalletSource, anotherFreshState,
            out Wallet? maxWallet, out CommerceState? maxState);

        Assert.Equal(CommerceFailure.AlreadyOwned, maxRepurchase.Failure);
        Assert.Null(maxWallet);
        Assert.Null(maxState);
        Assert.Equal(36, inventory.Slots.Count);
        Assert.Equal(slotsAt36, inventory.Slots.ToArray());
        Assert.Equal(20000, maxWalletSource.Gold);
        Assert.Equal(maxWalletEntries, maxWalletSource.Entries.Count);
        Assert.Equal(CommerceTestData.SaveSnapshot(anotherFreshState.Capture()), anotherFreshStateBefore);
        Assert.Equal(8000, deluxeWallet.Gold);
    }

    [Fact]
    public void BackpackOwnershipTracksPurchasedCapacity()
    {
        Inventory inventory = Inventory.CreateStarting(Items);
        Assert.False(CommerceService.IsBackpackOwned(inventory, "backpackLarge"));
        Assert.False(CommerceService.IsBackpackOwned(inventory, "backpackDeluxe"));
        Assert.False(CommerceService.IsBackpackOwned(inventory, FarmingItemIds.CropASeed));

        Wallet wallet = FundedWallet(20000);
        CommerceState state = CommerceState.Create(Catalog, 0);
        CommerceResult large = CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store",
            "backpackLarge", 1, Morning, inventory, wallet, state,
            out Wallet? walletAt24, out CommerceState? stateAt24);
        Assert.True(large.Succeeded);
        Assert.True(CommerceService.IsBackpackOwned(inventory, "backpackLarge"));
        Assert.False(CommerceService.IsBackpackOwned(inventory, "backpackDeluxe"));

        CommerceResult deluxe = CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store",
            "backpackDeluxe", 1, Morning, inventory, walletAt24!, stateAt24!,
            out Wallet? walletAt36, out CommerceState? stateAt36);
        Assert.True(deluxe.Succeeded);
        Assert.NotNull(walletAt36);
        Assert.NotNull(stateAt36);
        Assert.True(CommerceService.IsBackpackOwned(inventory, "backpackLarge"));
        Assert.True(CommerceService.IsBackpackOwned(inventory, "backpackDeluxe"));
        Assert.False(CommerceService.IsBackpackOwned(inventory, FarmingItemIds.CropASeed));
    }

    [Fact]
    public void InvalidBackpackPurchasesFailWithoutMutatingState()
    {
        Inventory inventory = Inventory.CreateStarting(Items);
        InventorySlot[] slots = inventory.Slots.ToArray();
        Wallet poorWallet = Wallet.Create(Pricing);
        CommerceState state = CommerceState.Create(Catalog, 0);
        string stateBefore = CommerceTestData.SaveSnapshot(state.Capture());

        CommerceResult poor = CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store",
            "backpackLarge", 1, Morning, inventory, poorWallet, state,
            out Wallet? poorUpdatedWallet, out CommerceState? poorUpdatedState);

        Assert.Equal(CommerceFailure.InsufficientGold, poor.Failure);
        Assert.Null(poorUpdatedWallet);
        Assert.Null(poorUpdatedState);
        Assert.Equal(12, inventory.Slots.Count);
        Assert.Equal(slots, inventory.Slots.ToArray());
        Assert.Equal(500, poorWallet.Gold);
        Assert.Equal(CommerceTestData.SaveSnapshot(state.Capture()), stateBefore);

        JsonObject document = CommerceTestData.ProductionDocument();
        JsonObject offer = CommerceTestData.Offer(CommerceTestData.Commerce(document, "farm.store"),
            "backpackLarge");
        offer["maxPerTransaction"] = 0;
        offer["stock"] = 5;
        CommerceCatalog customCatalog = CommerceTestData.Create(document, Pricing, Items);
        Wallet wallet = FundedWallet(20000);
        int walletEntries = wallet.Entries.Count;
        CommerceState customState = CommerceState.Create(customCatalog, 0);
        string customStateBefore = CommerceTestData.SaveSnapshot(customState.Capture());

        CommerceResult quantity = CommerceService.TryBuy(customCatalog, Items, Pricing, "farm.store",
            "backpackLarge", 2, Morning, inventory, wallet, customState,
            out Wallet? quantityWallet, out CommerceState? quantityState);

        Assert.Equal(CommerceFailure.InvalidQuantity, quantity.Failure);
        Assert.Null(quantityWallet);
        Assert.Null(quantityState);
        Assert.Equal(12, inventory.Slots.Count);
        Assert.Equal(slots, inventory.Slots.ToArray());
        Assert.Equal(20000, wallet.Gold);
        Assert.Equal(walletEntries, wallet.Entries.Count);
        Assert.Equal(CommerceTestData.SaveSnapshot(customState.Capture()), customStateBefore);
    }

    [Fact]
    public void BackpacksCannotBeStoredHeldOrTradedAsOrdinaryItems()
    {
        Inventory inventory = Inventory.CreateStarting(Items);
        InventorySlot[] originalSlots = inventory.Slots.ToArray();

        Assert.False(inventory.CanAdd("backpackLarge", 1, Items));
        Assert.Equal(0, inventory.Add("backpackLarge", 1, Items));
        Assert.False(inventory.CanAdd("backpackDeluxe", 1, Items));
        Assert.Equal(0, inventory.Add("backpackDeluxe", 1, Items));
        Assert.Equal(originalSlots, inventory.Slots.ToArray());
        Assert.Equal(12, inventory.Slots.Count);

        var session = new CommerceSession(inventory, Items);
        Assert.Equal(0, session.InventoryCapacityFor("backpackLarge", CropQuality.Normal));
        Assert.Equal(0, session.InventoryCapacityFor("backpackDeluxe", CropQuality.Normal));
        Assert.False(session.CanReceivePurchase(Items.Get("backpackLarge"), 1));
        Assert.False(session.CanReceivePurchase(Items.Get("backpackDeluxe"), 1));
        Assert.False(session.TakePurchased("backpackLarge", 1));
        Assert.False(session.TakePurchased("backpackDeluxe", 1));
        Assert.Null(session.Held);

        var policy = new ItemCatalogContainerPolicy(Items);
        Assert.False(policy.Accepts("backpackLarge"));
        Assert.False(policy.Accepts("backpackDeluxe"));
        Assert.Equal(1, policy.MaxStack("backpackLarge"));
        Assert.False(policy.CanStack(new ItemStack("backpackLarge", 1), new ItemStack("backpackLarge", 1)));

        Wallet wallet = FundedWallet(20000);
        int walletEntries = wallet.Entries.Count;
        EconomyTradeResult trade = EconomyTrading.TryBuy(inventory, wallet, Pricing, Items,
            "backpackLarge", 1, out Wallet? tradeWallet);

        Assert.Equal(EconomyTradeFailure.InvalidItem, trade.Failure);
        Assert.Null(tradeWallet);
        Assert.Equal(20000, wallet.Gold);
        Assert.Equal(walletEntries, wallet.Entries.Count);
        Assert.Equal(12, inventory.Slots.Count);
        Assert.Equal(originalSlots, inventory.Slots.ToArray());
    }

    [Fact]
    public void ExpandedInventoryPersistsRoundTripsAndValidatesSlotCounts()
    {
        foreach (int count in new[] { 12, 24, 36 })
        {
            InventorySlotSaveData[] slots = EmptySlots(count);
            slots[0] = new InventorySlotSaveData
            {
                ItemId = FarmingItemIds.CropASeed,
                Quantity = 6,
                Quality = CropQuality.Normal,
            };
            slots[count - 1] = new InventorySlotSaveData
            {
                ItemId = FarmingItemIds.CropBSeed,
                Quantity = 2,
                Quality = CropQuality.Normal,
            };

            Inventory inventory = Inventory.Restore(new InventorySaveData { Slots = slots }, Items);
            Assert.Equal(count, inventory.Slots.Count);
            Assert.Equal(count, inventory.Capacity);
            Assert.Equal(FarmingItemIds.CropASeed, inventory.Slots[0].ItemId);
            Assert.Equal(6, inventory.Slots[0].Quantity);
            Assert.Equal(CropQuality.Normal, inventory.Slots[0].Quality);
            Assert.Equal(FarmingItemIds.CropBSeed, inventory.Slots[count - 1].ItemId);

            InventorySaveData captured = inventory.CaptureState();
            Assert.Equal(count, captured.Slots.Length);
            Assert.Equal(inventory.Slots.Count, captured.Slots.Length);

            Inventory restored = Inventory.Restore(captured, Items);
            Assert.Equal(count, restored.Slots.Count);
            Assert.Equal(inventory.Slots.ToArray(), restored.Slots.ToArray());
        }

        foreach (int invalidCount in new[] { 0, 1, 11, 13, 23, 25, 35, 37, 48 })
        {
            Assert.Throws<InvalidDataException>(() =>
                Inventory.Restore(new InventorySaveData { Slots = EmptySlots(invalidCount) }, Items));
        }

        InventorySlotSaveData[] backpackSlot = EmptySlots(12);
        backpackSlot[0] = new InventorySlotSaveData { ItemId = "backpackLarge", Quantity = 1 };
        Assert.Throws<InvalidDataException>(() =>
            Inventory.Restore(new InventorySaveData { Slots = backpackSlot }, Items));

        InventorySlotSaveData[] expandedBackpackSlot = EmptySlots(24);
        expandedBackpackSlot[23] = new InventorySlotSaveData { ItemId = "backpackDeluxe", Quantity = 1 };
        Assert.Throws<InvalidDataException>(() =>
            Inventory.Restore(new InventorySaveData { Slots = expandedBackpackSlot }, Items));
    }

    [Fact]
    public void InventoryEditingWorksAcrossExpandedCapacity()
    {
        InventorySlotSaveData[] slots24 = EmptySlots(24);
        slots24[0] = new InventorySlotSaveData
        {
            ItemId = FarmingItemIds.CropASeed,
            Quantity = 6,
        };
        Inventory inventory24 = Inventory.Restore(new InventorySaveData { Slots = slots24 }, Items);
        var edit24 = new InventoryEdit();

        Assert.True(edit24.Transfer(inventory24, Items, 0, single: false));
        Assert.False(edit24.Held.IsEmpty);
        Assert.True(edit24.Transfer(inventory24, Items, 23, single: false));
        Assert.True(edit24.Held.IsEmpty);
        Assert.Equal(24, inventory24.Slots.Count);
        Assert.True(inventory24.Slots[0].IsEmpty);
        Assert.Equal(FarmingItemIds.CropASeed, inventory24.Slots[23].ItemId);
        Assert.Equal(6, inventory24.Slots[23].Quantity);

        InventorySlotSaveData[] slots36 = EmptySlots(36);
        slots36[33] = new InventorySlotSaveData { ItemId = FarmingItemIds.CropASeed, Quantity = 2 };
        slots36[34] = new InventorySlotSaveData { ItemId = FarmingItemIds.CropBSeed, Quantity = 3 };
        slots36[35] = new InventorySlotSaveData { ItemId = FarmingItemIds.CropASeed, Quantity = 4 };
        Inventory inventory36 = Inventory.Restore(new InventorySaveData { Slots = slots36 }, Items);
        var edit36 = new InventoryEdit();

        Assert.True(edit36.Organize(inventory36, Items));
        Assert.Equal(36, inventory36.Slots.Count);
        Assert.Equal(6, inventory36.Count(FarmingItemIds.CropASeed));
        Assert.Equal(3, inventory36.Count(FarmingItemIds.CropBSeed));
        Assert.Equal(2, inventory36.Slots.Count(slot => !slot.IsEmpty));
        Assert.True(inventory36.Slots[33].IsEmpty);
        Assert.True(inventory36.Slots[34].IsEmpty);
        Assert.True(inventory36.Slots[35].IsEmpty);
    }

    public static TheoryData<int, int> Viewports() => new()
    {
        { 480, 270 },
        { 320, 200 },
        { 800, 600 },
    };

    public static TheoryData<int, int> CommerceViewports() => new()
    {
        { 480, 270 },
        { 320, 200 },
        { 320, 180 },
        { 800, 600 },
    };

    [Theory]
    [MemberData(nameof(CommerceViewports))]
    public void ExpandedCommerceInventoryFitsAndHitTestsAtEveryCapacity(int width, int height)
    {
        foreach (int count in new[] { 12, 24, 36 })
        {
            var layout = new CommerceMenuLayout(new Point(width, height), EntryCount: 5,
                SelectedIndex: 0, ScrollOffset: 0, InventoryCount: count);
            Assert.Equal(count / 12, layout.InventoryRows);
            Assert.Equal(count, layout.InventorySlotCount);

            var slots = Enumerable.Range(0, count).Select(layout.InventorySlot).ToArray();
            for (int index = 0; index < slots.Length; index++)
            {
                Rectangle slot = slots[index];
                Assert.True(layout.InventoryPanel.Contains(slot), $"slot {index} fora do painel");
                Assert.Equal(index, layout.InventorySlotAt(Center(slot)));
                Assert.False(slot.Intersects(layout.Panel));
                Assert.False(slot.Intersects(layout.Close));
                Assert.False(slot.Intersects(layout.GoldBox));
                for (int earlier = 0; earlier < index; earlier++)
                    Assert.False(slots[earlier].Intersects(slot));
            }
            Assert.Equal(layout.InventoryPanel.X + CommerceMenuLayout.InventoryPanelPadding,
                slots[0].X);
            Assert.Equal(-1, layout.InventorySlotAt(new Point(layout.Panel.X, layout.Panel.Y)));
            Assert.Throws<ArgumentOutOfRangeException>(() => layout.InventorySlot(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => layout.InventorySlot(count));
        }
    }

    [Theory]
    [MemberData(nameof(Viewports))]
    public void ExpandedChestInventoryFitsAndSeparatesChestFromBackpackSlots(int width, int height)
    {
        foreach (int count in new[] { 12, 24, 36 })
        {
            var layout = new ChestMenuLayout(new Point(width, height), count);
            Assert.Equal(count / 12, layout.InventoryRows);
            Assert.Equal(count, layout.InventorySlotCount);

            var chestSlots = Enumerable.Range(0, ChestMenuLayout.ChestSlots)
                .Select(layout.ChestSlot).ToArray();
            var inventorySlots = Enumerable.Range(0, count).Select(layout.InventorySlot).ToArray();
            for (int index = 0; index < chestSlots.Length; index++)
            {
                Rectangle slot = chestSlots[index];
                Assert.True(layout.Panel.Contains(slot), $"baú {index} fora do painel");
                Assert.Equal(index, layout.ChestSlotAt(Center(slot)));
                Assert.False(layout.InventorySlotAt(Center(slot)) >= 0);
            }
            for (int index = 0; index < inventorySlots.Length; index++)
            {
                Rectangle slot = inventorySlots[index];
                Assert.True(layout.Panel.Contains(slot), $"inventário {index} fora do painel");
                Assert.Equal(index, layout.InventorySlotAt(Center(slot)));
                Assert.False(slot.Intersects(layout.Close));
                foreach (Rectangle chestSlot in chestSlots)
                    Assert.False(slot.Intersects(chestSlot));
                for (int earlier = 0; earlier < index; earlier++)
                    Assert.False(inventorySlots[earlier].Intersects(slot));
            }
            int chestBottom = chestSlots.Max(slot => slot.Bottom);
            int inventoryTop = inventorySlots.Min(slot => slot.Top);
            Assert.True(layout.InventoryLabel.Y > chestBottom,
                $"rótulo {layout.InventoryLabel.Y} sobrepõe baú até {chestBottom}");
            Assert.True(layout.InventoryLabel.Y < inventoryTop,
                $"rótulo {layout.InventoryLabel.Y} sobrepõe inventário em {inventoryTop}");
            Assert.Equal(layout.Body.X, layout.InventoryLabel.X);
            Assert.Equal(-1, layout.InventorySlotAt(new Point(layout.Panel.X, layout.Panel.Y)));
            Assert.Throws<ArgumentOutOfRangeException>(() => layout.InventorySlot(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => layout.InventorySlot(count));
        }
    }

    [Theory]
    [MemberData(nameof(Viewports))]
    public void ExpandedShippingInventoryFitsAndHitTestsAtEveryCapacity(int width, int height)
    {
        foreach (int count in new[] { 12, 24, 36 })
        {
            var layout = new ShippingMenuLayout(new Point(width, height), count);
            Assert.Equal(count / 12, layout.InventoryRows);
            Assert.Equal(count, layout.InventorySlotCount);

            var slots = Enumerable.Range(0, count).Select(layout.InventorySlot).ToArray();
            for (int index = 0; index < slots.Length; index++)
            {
                Rectangle slot = slots[index];
                Assert.True(layout.Panel.Contains(slot), $"slot {index} fora do painel");
                Assert.Equal(index, layout.InventorySlotAt(Center(slot)));
                Assert.True(slot.Top > layout.InventoryLabel.Y);
                Assert.False(slot.Intersects(layout.Close));
                Assert.False(slot.Intersects(layout.LastItemSlot));
                for (int earlier = 0; earlier < index; earlier++)
                    Assert.False(slots[earlier].Intersects(slot));
            }
            Assert.Equal(-1, layout.InventorySlotAt(new Point(layout.Panel.X, layout.Panel.Y)));
            Assert.Throws<ArgumentOutOfRangeException>(() => layout.InventorySlot(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => layout.InventorySlot(count));
        }
    }
}
