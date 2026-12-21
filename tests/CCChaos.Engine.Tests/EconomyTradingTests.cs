using System.Text.Json.Nodes;
using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class EconomyTradingTests
{
    private static InventorySlot[] Snapshot(Inventory inventory) => inventory.Slots.ToArray();

    private static void AssertInventoryUnchanged(Inventory inventory, InventorySlot[] expected, long revision)
    {
        Assert.Equal(revision, inventory.Revision);
        Assert.Equal(expected.Length, inventory.Slots.Count);
        for (int index = 0; index < expected.Length; index++)
            Assert.Equal(expected[index], inventory.Slots[index]);
    }

    private static void AssertWalletUnchanged(Wallet wallet, WalletSaveData expected)
    {
        Assert.Equal(expected.Gold, wallet.Gold);
        Assert.Equal(expected.Revision, wallet.Revision);
        Assert.Equal(expected.Entries, wallet.Entries.ToArray());
    }

    private static int FindSlot(Inventory inventory, string itemId)
    {
        for (int index = 0; index < inventory.Slots.Count; index++)
            if (inventory.Slots[index].ItemId == itemId) return index;
        return -1;
    }

    [Fact]
    public void BuyMergesIntoExistingStackAndUpdatesWalletWithoutMutatingOriginal()
    {
        ItemCatalog catalog = FarmingTestData.Items();
        EconomyPricing pricing = EconomyTestData.ProductionPricing();
        Inventory inventory = Inventory.CreateStarting(catalog);
        Wallet wallet = Wallet.Create(pricing);
        int seedSlot = FindSlot(inventory, "cropASeed");
        Assert.InRange(seedSlot, 0, Inventory.SlotCount - 1);
        int occupied = inventory.Slots.Count(slot => !slot.IsEmpty);

        EconomyTradeResult result = EconomyTrading.TryBuy(inventory, wallet, pricing, catalog,
            "cropASeed", 4, out Wallet? updated);

        Assert.True(result.Succeeded);
        Assert.Equal(EconomyTradeFailure.None, result.Failure);
        Assert.Equal(20, result.UnitPrice);
        Assert.Equal(80, result.TotalPrice);
        Assert.NotNull(updated);
        Assert.Equal(420, updated!.Gold);
        Assert.Equal(1, updated.Revision);
        WalletEntrySaveData entry = Assert.Single(updated.Entries);
        Assert.Equal(1, entry.Sequence);
        Assert.Equal(-80, entry.Delta);
        Assert.Equal(420, entry.BalanceAfter);
        Assert.Equal("buy", entry.Reason);

        Assert.Equal(10, inventory.Count("cropASeed"));
        Assert.Equal(10, inventory.Slots[seedSlot].Quantity);
        Assert.Equal(occupied, inventory.Slots.Count(slot => !slot.IsEmpty));
        Assert.Equal(500, wallet.Gold);
        Assert.Equal(0, wallet.Revision);
        Assert.Empty(wallet.Entries);
    }

    [Fact]
    public void BuySingleSlotItemOnceAndRejectsDuplicateWithoutMutation()
    {
        ItemCatalog catalog = FarmingTestData.Items();
        EconomyPricing pricing = EconomyTestData.Pricing(root =>
            EconomyTestData.SetItem(root, "starterSword", item => item["buyable"] = true));
        Wallet wallet = Wallet.Create(pricing);
        Inventory inventory = Inventory.CreateStarting(catalog, includeSword: false);

        EconomyTradeResult first = EconomyTrading.TryBuy(inventory, wallet, pricing, catalog,
            "starterSword", 1, out Wallet? updated);

        Assert.True(first.Succeeded);
        Assert.Equal(2, first.UnitPrice);
        Assert.Equal(2, first.TotalPrice);
        Assert.NotNull(updated);
        Assert.Equal(498, updated!.Gold);
        Assert.Equal(1, inventory.Count("starterSword"));

        InventorySlot[] slots = Snapshot(inventory);
        long revision = inventory.Revision;
        WalletSaveData walletState = updated.CaptureState();
        EconomyTradeResult duplicate = EconomyTrading.TryBuy(inventory, updated, pricing, catalog,
            "starterSword", 1, out Wallet? none);

        Assert.Equal(EconomyTradeFailure.AlreadyOwned, duplicate.Failure);
        Assert.Null(none);
        AssertInventoryUnchanged(inventory, slots, revision);
        AssertWalletUnchanged(updated, walletState);

        Inventory fresh = Inventory.CreateStarting(catalog, includeSword: false);
        InventorySlot[] freshSlots = Snapshot(fresh);
        long freshRevision = fresh.Revision;
        EconomyTradeResult tooMany = EconomyTrading.TryBuy(fresh, wallet, pricing, catalog,
            "starterSword", 2, out Wallet? none2);
        Assert.Equal(EconomyTradeFailure.InvalidQuantity, tooMany.Failure);
        Assert.Null(none2);
        AssertInventoryUnchanged(fresh, freshSlots, freshRevision);
    }

    [Fact]
    public void BuyRejectsInvalidRequestsWithoutMutating()
    {
        ItemCatalog catalog = FarmingTestData.Items();
        EconomyPricing pricing = EconomyTestData.ProductionPricing();
        Inventory inventory = Inventory.CreateStarting(catalog);
        Wallet wallet = Wallet.Create(pricing);
        InventorySlot[] slots = Snapshot(inventory);
        long revision = inventory.Revision;
        WalletSaveData walletState = wallet.CaptureState();
        Wallet? updated = null;

        EconomyTradeResult unknown = EconomyTrading.TryBuy(inventory, wallet, pricing, catalog,
            "doesNotExist", 1, out updated);
        Assert.Equal(EconomyTradeFailure.InvalidItem, unknown.Failure);
        Assert.Null(updated);
        Assert.Equal(0, unknown.UnitPrice);
        Assert.Equal(0, unknown.TotalPrice);

        EconomyTradeResult blank = EconomyTrading.TryBuy(inventory, wallet, pricing, catalog,
            " ", 1, out updated);
        Assert.Equal(EconomyTradeFailure.InvalidItem, blank.Failure);
        Assert.Null(updated);

        EconomyTradeResult zero = EconomyTrading.TryBuy(inventory, wallet, pricing, catalog,
            "cropASeed", 0, out updated);
        Assert.Equal(EconomyTradeFailure.InvalidQuantity, zero.Failure);
        Assert.Null(updated);

        EconomyTradeResult negative = EconomyTrading.TryBuy(inventory, wallet, pricing, catalog,
            "cropASeed", -2, out updated);
        Assert.Equal(EconomyTradeFailure.InvalidQuantity, negative.Failure);
        Assert.Null(updated);

        EconomyTradeResult notBuyable = EconomyTrading.TryBuy(inventory, wallet, pricing, catalog,
            "cropAProduce", 1, out updated);
        Assert.Equal(EconomyTradeFailure.NotBuyable, notBuyable.Failure);
        Assert.Null(updated);

        EconomyTradeResult poor = EconomyTrading.TryBuy(inventory, wallet, pricing, catalog,
            "wood", 26, out updated);
        Assert.Equal(EconomyTradeFailure.InsufficientGold, poor.Failure);
        Assert.Null(updated);
        Assert.Equal(20, poor.UnitPrice);
        Assert.Equal(520, poor.TotalPrice);

        EconomyTradeAttempt prepared = EconomyTrading.PrepareBuy(inventory, wallet, pricing, catalog,
            "wood", 26);
        Assert.Equal(EconomyTradeFailure.InsufficientGold, prepared.Result.Failure);
        Assert.Null(prepared.Plan);

        AssertInventoryUnchanged(inventory, slots, revision);
        AssertWalletUnchanged(wallet, walletState);
    }

    [Fact]
    public void TradingRejectsItemMissingFromPricing()
    {
        ItemCatalog catalog = FarmingTestData.Items();
        EconomyPricing pricing = EconomyTestData.Pricing(root =>
        {
            JsonArray items = root["items"]!.AsArray();
            items.Remove(EconomyTestData.Item(root, "wood"));
        });
        Inventory inventory = Inventory.CreateStarting(catalog);
        Wallet wallet = Wallet.Create(pricing);
        InventorySlot[] slots = Snapshot(inventory);
        long revision = inventory.Revision;
        WalletSaveData walletState = wallet.CaptureState();

        EconomyTradeResult buy = EconomyTrading.TryBuy(inventory, wallet, pricing, catalog,
            "wood", 1, out Wallet? buyWallet);
        Assert.Equal(EconomyTradeFailure.InvalidItem, buy.Failure);
        Assert.Null(buyWallet);

        EconomyTradeResult sell = EconomyTrading.TrySell(inventory, wallet, pricing, catalog,
            "wood", 1, out Wallet? sellWallet);
        Assert.Equal(EconomyTradeFailure.InvalidItem, sell.Failure);
        Assert.Null(sellWallet);

        AssertInventoryUnchanged(inventory, slots, revision);
        AssertWalletUnchanged(wallet, walletState);
    }

    [Fact]
    public void BuyRejectsInsufficientSpaceAtCapacityBoundaryWithoutMutation()
    {
        ItemCatalog catalog = FarmingTestData.Items();
        EconomyPricing pricing = EconomyTestData.Pricing(root =>
        {
            root["startingGold"] = 1_000_000;
            root["buyPricePercent"] = 100;
            EconomyTestData.SetItem(root, "wood", item => item["basePrice"] = 1);
        });
        Inventory inventory = Inventory.CreateStarting(catalog);
        Wallet wallet = Wallet.Create(pricing);
        Assert.Equal(1_000_000, wallet.Gold);
        int empty = inventory.Slots.Count(slot => slot.IsEmpty);
        int capacity = checked(empty * catalog.Get("wood").MaxStack);
        Assert.True(capacity > 0);
        InventorySlot[] slots = Snapshot(inventory);
        long revision = inventory.Revision;
        WalletSaveData walletState = wallet.CaptureState();

        EconomyTradeResult overflow = EconomyTrading.TryBuy(inventory, wallet, pricing, catalog,
            "wood", capacity + 1, out Wallet? rejected);

        Assert.Equal(EconomyTradeFailure.InsufficientSpace, overflow.Failure);
        Assert.Equal(1, overflow.UnitPrice);
        Assert.Equal(capacity + 1, overflow.TotalPrice);
        Assert.Null(rejected);
        AssertInventoryUnchanged(inventory, slots, revision);
        AssertWalletUnchanged(wallet, walletState);

        EconomyTradeResult exact = EconomyTrading.TryBuy(inventory, wallet, pricing, catalog,
            "wood", capacity, out Wallet? updated);
        Assert.True(exact.Succeeded);
        Assert.Equal(capacity, exact.TotalPrice);
        Assert.NotNull(updated);
        Assert.Equal(1_000_000 - capacity, updated!.Gold);
        Assert.Equal(capacity, inventory.Count("wood"));
    }

    [Fact]
    public void BuyRejectsTotalPriceOverflowBeforeMutating()
    {
        ItemCatalog catalog = FarmingTestData.Items();
        EconomyPricing pricing = EconomyTestData.Pricing(root =>
        {
            root["buyPricePercent"] = 1000;
            EconomyTestData.SetItem(root, "wood", item => item["basePrice"] = 1_000_000_000);
        });
        Inventory inventory = Inventory.CreateStarting(catalog);
        Wallet wallet = Wallet.Create(pricing);
        InventorySlot[] slots = Snapshot(inventory);
        long revision = inventory.Revision;
        WalletSaveData walletState = wallet.CaptureState();

        EconomyTradeResult result = EconomyTrading.TryBuy(inventory, wallet, pricing, catalog,
            "wood", int.MaxValue, out Wallet? updated);

        Assert.Equal(EconomyTradeFailure.InsufficientGold, result.Failure);
        Assert.Equal(10_000_000_000, result.UnitPrice);
        Assert.Equal(long.MaxValue, result.TotalPrice);
        Assert.Null(updated);
        AssertInventoryUnchanged(inventory, slots, revision);
        AssertWalletUnchanged(wallet, walletState);
    }

    [Fact]
    public void SellQualityItemAppliesMultiplierAndPreservesRemainingStack()
    {
        ItemCatalog catalog = FarmingTestData.Items();
        EconomyPricing pricing = EconomyTestData.ProductionPricing();
        Inventory inventory = Inventory.CreateStarting(catalog);
        Assert.Equal(3, inventory.Add("cropAProduce", 3, catalog, CropQuality.Silver));
        Wallet wallet = Wallet.Create(pricing);
        long revision = inventory.Revision;
        int slotIndex = FindSlot(inventory, "cropAProduce");
        Assert.InRange(slotIndex, 0, Inventory.SlotCount - 1);

        EconomyTradeResult result = EconomyTrading.TrySell(inventory, wallet, pricing, catalog,
            "cropAProduce", 2, out Wallet? updated, quality: CropQuality.Silver);

        Assert.True(result.Succeeded);
        Assert.Equal(43, result.UnitPrice);
        Assert.Equal(86, result.TotalPrice);
        Assert.NotNull(updated);
        Assert.Equal(586, updated!.Gold);
        Assert.Equal(1, updated.Revision);
        WalletEntrySaveData entry = Assert.Single(updated.Entries);
        Assert.Equal(1, entry.Sequence);
        Assert.Equal(86, entry.Delta);
        Assert.Equal(586, entry.BalanceAfter);
        Assert.Equal("sell", entry.Reason);
        Assert.Equal(revision + 1, inventory.Revision);
        Assert.Equal(1, inventory.Count("cropAProduce"));
        Assert.Equal(CropQuality.Silver, inventory.Slots[slotIndex].Quality);
        Assert.Equal(1, inventory.Slots[slotIndex].Quantity);

        Assert.Equal(500, wallet.Gold);
        InventorySlot[] slots = Snapshot(inventory);
        long afterRevision = inventory.Revision;
        WalletSaveData walletState = updated.CaptureState();
        EconomyTradeResult wrongQuality = EconomyTrading.TrySell(inventory, updated, pricing, catalog,
            "cropAProduce", 1, out Wallet? none);
        Assert.Equal(EconomyTradeFailure.InsufficientItems, wrongQuality.Failure);
        Assert.Null(none);
        AssertInventoryUnchanged(inventory, slots, afterRevision);
        AssertWalletUnchanged(updated, walletState);
    }

    [Fact]
    public void SellSpansMultipleStacksWithoutCreatingOrLosingItems()
    {
        ItemCatalog catalog = FarmingTestData.Items();
        EconomyPricing pricing = EconomyTestData.ProductionPricing();
        Inventory inventory = Inventory.CreateStarting(catalog);
        int quantity = catalog.Get("wood").MaxStack + 1;
        Assert.Equal(quantity, inventory.Add("wood", quantity, catalog));
        Assert.True(inventory.Slots.Count(slot => slot.ItemId == "wood") >= 2);
        long revision = inventory.Revision;
        Wallet wallet = Wallet.Create(pricing);
        WalletSaveData walletState = wallet.CaptureState();

        EconomyTradeResult result = EconomyTrading.TrySell(inventory, wallet, pricing, catalog,
            "wood", quantity, out Wallet? updated);

        Assert.True(result.Succeeded);
        Assert.Equal(10, result.UnitPrice);
        Assert.Equal((long)quantity * 10, result.TotalPrice);
        Assert.NotNull(updated);
        Assert.Equal(500L + quantity * 10, updated!.Gold);
        Assert.Equal(1, updated.Revision);
        Assert.Equal(0, inventory.Count("wood"));
        Assert.Equal(0, inventory.Slots.Count(slot => slot.ItemId == "wood"));
        Assert.Equal(revision + 1, inventory.Revision);
        AssertWalletUnchanged(wallet, walletState);
    }

    [Fact]
    public void SellRejectsInvalidRequestsWithoutMutating()
    {
        ItemCatalog catalog = FarmingTestData.Items();
        EconomyPricing pricing = EconomyTestData.ProductionPricing();
        Inventory inventory = Inventory.CreateStarting(catalog);
        Wallet wallet = Wallet.Create(pricing);
        InventorySlot[] slots = Snapshot(inventory);
        long revision = inventory.Revision;
        WalletSaveData walletState = wallet.CaptureState();
        Wallet? updated = null;

        EconomyTradeResult unknown = EconomyTrading.TrySell(inventory, wallet, pricing, catalog,
            "doesNotExist", 1, out updated);
        Assert.Equal(EconomyTradeFailure.InvalidItem, unknown.Failure);
        Assert.Null(updated);

        EconomyTradeResult zero = EconomyTrading.TrySell(inventory, wallet, pricing, catalog,
            "cropASeed", 0, out updated);
        Assert.Equal(EconomyTradeFailure.InvalidQuantity, zero.Failure);
        Assert.Null(updated);

        EconomyTradeResult negative = EconomyTrading.TrySell(inventory, wallet, pricing, catalog,
            "cropASeed", -1, out updated);
        Assert.Equal(EconomyTradeFailure.InvalidQuantity, negative.Failure);
        Assert.Null(updated);

        EconomyTradeResult notSellable = EconomyTrading.TrySell(inventory, wallet, pricing, catalog,
            "hoe", 1, out updated);
        Assert.Equal(EconomyTradeFailure.NotSellable, notSellable.Failure);
        Assert.Null(updated);

        EconomyTradeResult nonProduceQuality = EconomyTrading.TrySell(inventory, wallet, pricing, catalog,
            "cropASeed", 1, out updated, quality: CropQuality.Silver);
        Assert.Equal(EconomyTradeFailure.InvalidQuality, nonProduceQuality.Failure);
        Assert.Null(updated);

        EconomyTradeResult invalidQuality = EconomyTrading.TrySell(inventory, wallet, pricing, catalog,
            "cropAProduce", 1, out updated, quality: (CropQuality)99);
        Assert.Equal(EconomyTradeFailure.InvalidQuality, invalidQuality.Failure);
        Assert.Null(updated);

        EconomyTradeResult missingItems = EconomyTrading.TrySell(inventory, wallet, pricing, catalog,
            "cropASeed", 7, out updated);
        Assert.Equal(EconomyTradeFailure.InsufficientItems, missingItems.Failure);
        Assert.Equal(10, missingItems.UnitPrice);
        Assert.Equal(70, missingItems.TotalPrice);
        Assert.Null(updated);

        AssertInventoryUnchanged(inventory, slots, revision);
        AssertWalletUnchanged(wallet, walletState);
    }

    [Fact]
    public void SellRejectsGoldLimitAtBoundaryWithoutMutation()
    {
        ItemCatalog catalog = FarmingTestData.Items();
        EconomyPricing pricing = EconomyTestData.Pricing(root =>
        {
            root["startingGold"] = 500;
            root["maxGold"] = 600;
            EconomyTestData.SetItem(root, "cropASeed", item => item["basePrice"] = 100);
        });
        Inventory inventory = Inventory.CreateStarting(catalog);
        Wallet wallet = Wallet.Create(pricing);

        EconomyTradeResult reachLimit = EconomyTrading.TrySell(inventory, wallet, pricing, catalog,
            "cropASeed", 1, out Wallet? updated);
        Assert.True(reachLimit.Succeeded);
        Assert.Equal(100, reachLimit.UnitPrice);
        Assert.Equal(100, reachLimit.TotalPrice);
        Assert.NotNull(updated);
        Assert.Equal(600, updated!.Gold);
        Assert.Equal(600, updated.MaximumGold);

        InventorySlot[] slots = Snapshot(inventory);
        long revision = inventory.Revision;
        WalletSaveData walletState = updated.CaptureState();
        EconomyTradeResult overLimit = EconomyTrading.TrySell(inventory, updated, pricing, catalog,
            "cropASeed", 1, out Wallet? rejected);
        Assert.Equal(EconomyTradeFailure.GoldLimitExceeded, overLimit.Failure);
        Assert.Equal(100, overLimit.UnitPrice);
        Assert.Equal(100, overLimit.TotalPrice);
        Assert.Null(rejected);
        AssertInventoryUnchanged(inventory, slots, revision);
        AssertWalletUnchanged(updated, walletState);
    }

    [Fact]
    public void SellRejectsTotalPriceOverflowBeforeAvailabilityOrMutation()
    {
        ItemCatalog catalog = FarmingTestData.Items();
        EconomyPricing pricing = EconomyTestData.Pricing(root =>
        {
            root["sellPricePercent"] = 1000;
            EconomyTestData.SetItem(root, "cropASeed", item => item["basePrice"] = 1_000_000_000);
        });
        Inventory inventory = Inventory.CreateStarting(catalog);
        Wallet wallet = Wallet.Create(pricing);
        InventorySlot[] slots = Snapshot(inventory);
        long revision = inventory.Revision;
        WalletSaveData walletState = wallet.CaptureState();

        EconomyTradeResult result = EconomyTrading.TrySell(inventory, wallet, pricing, catalog,
            "cropASeed", int.MaxValue, out Wallet? updated);

        Assert.Equal(EconomyTradeFailure.GoldLimitExceeded, result.Failure);
        Assert.Equal(10_000_000_000, result.UnitPrice);
        Assert.Equal(long.MaxValue, result.TotalPrice);
        Assert.Null(updated);
        AssertInventoryUnchanged(inventory, slots, revision);
        AssertWalletUnchanged(wallet, walletState);
    }

    [Fact]
    public void TradePlansRefuseStaleRevisionAndCannotCommitTwice()
    {
        ItemCatalog catalog = FarmingTestData.Items();
        EconomyPricing pricing = EconomyTestData.ProductionPricing();
        Inventory inventory = Inventory.CreateStarting(catalog);
        Wallet wallet = Wallet.Create(pricing);

        EconomyTradeAttempt staleAttempt = EconomyTrading.PrepareBuy(inventory, wallet, pricing, catalog,
            "wood", 2);
        Assert.True(staleAttempt.Result.Succeeded);
        Assert.NotNull(staleAttempt.Plan);
        Assert.Equal(20, staleAttempt.Result.UnitPrice);
        Assert.Equal(40, staleAttempt.Result.TotalPrice);
        Assert.Equal(1, inventory.Add("stone", 1, catalog));
        InventorySlot[] staleSlots = Snapshot(inventory);
        long staleRevision = inventory.Revision;
        WalletSaveData staleWallet = wallet.CaptureState();

        Assert.Equal(EconomyTradeFailure.StaleState, staleAttempt.Plan!.Commit(out Wallet? staleResult));
        Assert.Null(staleResult);
        AssertInventoryUnchanged(inventory, staleSlots, staleRevision);
        AssertWalletUnchanged(wallet, staleWallet);

        EconomyTradeAttempt sellAttempt = EconomyTrading.PrepareSell(inventory, wallet, pricing, catalog,
            "cropASeed", 2);
        Assert.True(sellAttempt.Result.Succeeded);
        Assert.NotNull(sellAttempt.Plan);
        EconomyTradePlan plan = sellAttempt.Plan!;
        Assert.Equal(EconomyTradeFailure.None, plan.Commit(out Wallet? committed));
        Assert.NotNull(committed);
        Assert.Equal(520, committed!.Gold);
        Assert.Equal(4, inventory.Count("cropASeed"));
        InventorySlot[] committedSlots = Snapshot(inventory);
        long committedRevision = inventory.Revision;
        WalletSaveData committedWallet = committed.CaptureState();

        Assert.Equal(EconomyTradeFailure.StaleState, plan.Commit(out Wallet? duplicate));
        Assert.Null(duplicate);
        AssertInventoryUnchanged(inventory, committedSlots, committedRevision);
        AssertWalletUnchanged(committed, committedWallet);
        AssertWalletUnchanged(wallet, staleWallet);
    }
}
