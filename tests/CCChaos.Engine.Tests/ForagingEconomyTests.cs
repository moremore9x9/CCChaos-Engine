using CCChaos.Engine.Containers;
using CCChaos.Engine.Persistence;
using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using CCChaos.Game.Foraging;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>§10.4 — coleta não movimenta carteira/ledger; venda direta e remessa aceitam itens novos.</summary>
public sealed class ForagingEconomyTests
{
    private static ItemCatalog Items => ForagingTestData.Items;
    private static EconomyPricing Pricing => EconomyTestData.ProductionPricing();

    [Fact]
    public void CollectingForageNeverChangesWalletLedgerOrInventoryRevisionBeyondDelivery()
    {
        Wallet wallet = Wallet.Create(Pricing);
        WalletSaveData before = wallet.CaptureState();
        var active = new[]
        {
            new ForagingActiveSaveData("forage.test.wallet", ForagingTestData.MapId, 5, 5,
                "amberMorel", 2, "ground", 1, 10, 0, false),
        };
        ForagingSession session = ForagingTestData.Restore(ForagingTestData.SaveWith(1, active: active));
        Inventory inventory = ForagingTestData.NewInventory();
        long revision = inventory.Revision;
        ForageActionOutcome outcome = session.CollectAt(ForagingTestData.MapId, 5, 5, 1, inventory, Items);
        Assert.Equal(ForageActionResult.Collected, outcome.Result);
        Assert.Equal("amberMorel", outcome.ItemId);
        Assert.Equal(2, outcome.Quantity);
        Assert.Equal(2, inventory.Count("amberMorel"));
        Assert.Equal(revision + 1, inventory.Revision);
        Assert.Equal(before.Gold, wallet.CaptureState().Gold);
        Assert.Equal(before.Revision, wallet.CaptureState().Revision);
        Assert.Equal(before.LifetimeEarnings, wallet.CaptureState().LifetimeEarnings);
        Assert.Equal(before.Entries, wallet.CaptureState().Entries);
    }

    [Fact]
    public void DirectSaleAcceptsAndPaysForageItemsThroughWalletLedger()
    {
        CommerceCatalog commerce = CommerceTestData.ProductionCatalog(Pricing, Items);
        Wallet wallet = Wallet.Create(Pricing);
        CommerceState state = CommerceState.Create(commerce, 0);
        Inventory inventory = ForagingTestData.NewInventory();
        Assert.Equal(2, inventory.Add("dawnClover", 2, Items));
        int slot = -1;
        for (int index = 0; index < inventory.Slots.Count; index++)
            if (inventory.Slots[index].ItemId == "dawnClover") slot = index;
        Assert.True(slot >= 0);
        long ticks = CommerceTestData.DayTicks(0, 9);
        CommerceSellSlotQuote quote = CommerceService.QuoteSellSlot(commerce, Items, Pricing,
            "farm.store", slot, ticks, inventory, wallet, state);
        Assert.True(quote.CanSell, quote.Failure.ToString());
        Assert.Equal("dawnClover", quote.ItemId);
        Assert.Equal(18, quote.UnitPrice);
        Assert.Equal(36, quote.TotalPrice);
        CommerceResult result = CommerceService.TrySellSlot(commerce, Items, Pricing, "farm.store",
            slot, ticks, inventory, wallet, state, out Wallet? paid, out CommerceState? afterState);
        Assert.True(result.Succeeded, result.Failure.ToString());
        Assert.NotNull(paid);
        Assert.NotNull(afterState);
        Assert.Same(state, afterState);
        Assert.Equal(536, paid!.Gold);
        Assert.Equal(0, inventory.Count("dawnClover"));
        WalletEntrySaveData entry = Assert.Single(paid.Entries);
        Assert.Equal(WalletTransactionType.DirectSale, entry.Type);
        Assert.Equal(36, entry.Delta);
        Assert.Equal("dawnClover", entry.ItemId);
        Assert.Equal(36, entry.TotalPrice);
    }

    [Fact]
    public void ShippingSettlesForageItemsWithCategoryOtherAndCreditsWalletOnce()
    {
        ShippingBin bin = ShippingBin.Create(Items);
        bin.Append(new ItemStack("dawnClover", 2));
        bin.Append(new ItemStack("sap", 2));
        Wallet wallet = Wallet.Create(Pricing);
        WalletSaveData before = wallet.CaptureState();
        ShippingSale sale = ShippingBin.SellAll(bin, wallet, Pricing, Items, day: 5);
        Assert.Equal(500, before.Gold);
        Assert.Equal(552, sale.Wallet.Gold); // 500 + 2x18 + 2x8
        Assert.Equal(52, sale.Wallet.LifetimeEarnings);
        Assert.True(sale.Wallet.CaptureState().Entries.All(entry =>
            entry.Type == WalletTransactionType.ShippingPayment));
        Assert.NotNull(sale.Summary);
        Assert.Equal(52, sale.Summary!.TotalGold);
        Assert.Contains(sale.Summary.Items, line => line.ItemId == "dawnClover" && line.Quantity == 2);
        Assert.Contains(sale.Summary.Categories!, category =>
            category.CategoryId == ShippingCategoryCatalog.Other && category.TotalGold == 36);
        Assert.Contains(sale.Summary.Categories!, category =>
            category.CategoryId == ShippingCategoryCatalog.Materials && category.TotalGold == 16);
        Assert.True(sale.ClearedBin.Items is null || sale.ClearedBin.Items.Length == 0);
        Assert.Equal(552, sale.Wallet.CaptureState().Gold);
        // Repetir a liquidação de uma caixa já vazia não duplica pagamento.
        ShippingSale empty = ShippingBin.SellAll(bin, sale.Wallet, Pricing, Items, day: 5);
        Assert.Equal(552, empty.Wallet.Gold);
        Assert.Null(empty.Summary);
    }
}
