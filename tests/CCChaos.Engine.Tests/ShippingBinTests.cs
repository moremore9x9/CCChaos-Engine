using System.Text.Json;
using CCChaos.Engine.Containers;
using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Contratos da caixa de remessa: agregação por item e qualidade, preço de venda, crédito
/// atômico na carteira com motivo "shipping", limites e restauração validada.
/// </summary>
public sealed class ShippingBinTests
{
    private static readonly ItemCatalog Catalog = FarmingTestData.Items();
    private static readonly EconomyPricing Pricing = EconomyTestData.ProductionPricing();

    [Fact]
    public void SellAllAggregatesByItemAndQualityAndCreditsShippingReasonOnce()
    {
        ShippingBin bin = ShippingBin.Create(Catalog);
        Wallet wallet = Wallet.Create(Pricing);
        bin.Append(new ItemStack("cropAProduce", 3, InventoryQuality.ToAttributes(CropQuality.Silver)));
        bin.Append(new ItemStack("cropAProduce", 2));
        bin.Append(new ItemStack("cropAProduce", 1, InventoryQuality.ToAttributes(CropQuality.Silver)));
        bin.Append(new ItemStack("wood", 4));

        ShippingSale sale = ShippingBin.SellAll(bin, wallet, Pricing, Catalog, day: 7);

        // 35*2 (normal) + 43*4 (prata) + 10*4 (madeira) = 282.
        Assert.Equal(500, wallet.Gold);
        Assert.Equal(0, wallet.Revision);
        Assert.Equal(782, sale.Wallet.Gold);
        Assert.Equal(1, sale.Wallet.Revision);
        WalletEntrySaveData entry = Assert.Single(sale.Wallet.Entries);
        Assert.Equal(282, entry.Delta);
        Assert.Equal(782, entry.BalanceAfter);
        Assert.Equal("shipping", entry.Reason);
        Assert.Equal(1, entry.Sequence);

        ShippingSummarySaveData summary = Assert.IsType<ShippingSummarySaveData>(sale.Summary);
        Assert.Equal(7, summary.Day);
        Assert.Equal(282, summary.TotalGold);
        Assert.Collection(summary.Items,
            line =>
            {
                Assert.Equal("cropAProduce", line.ItemId);
                Assert.Equal(CropQuality.Normal, line.Quality);
                Assert.Equal(2, line.Quantity);
                Assert.Equal(35, line.UnitPrice);
                Assert.Equal(70, line.TotalPrice);
            },
            line =>
            {
                Assert.Equal("cropAProduce", line.ItemId);
                Assert.Equal(CropQuality.Silver, line.Quality);
                Assert.Equal(4, line.Quantity);
                Assert.Equal(43, line.UnitPrice);
                Assert.Equal(172, line.TotalPrice);
            },
            line =>
            {
                Assert.Equal("wood", line.ItemId);
                Assert.Equal(CropQuality.Normal, line.Quality);
                Assert.Equal(4, line.Quantity);
                Assert.Equal(10, line.UnitPrice);
                Assert.Equal(40, line.TotalPrice);
            });
        summary.Validate(Pricing, Catalog);

        Assert.Empty(sale.ClearedBin.Items!);
        Assert.Equal(0, sale.ClearedBin.RetrievableCount);
        Assert.Equal(4, bin.Items.Count);
        Assert.Equal(3, bin.Items[0].Quantity);
        Assert.Equal(2, bin.Items[1].Quantity);
        Assert.Equal(4, bin.Items[3].Quantity);
        Assert.Equal(CropQuality.Silver, InventoryQuality.FromAttributes(bin.Items[0].Attributes));
    }

    [Fact]
    public void SummaryRecordsBalanceBeforeAfterAndPriorDayDirectSaleSeparately()
    {
        Inventory inventory = Inventory.CreateStarting(Catalog);
        Assert.Equal(2, inventory.Add("cropAProduce", 2, Catalog));
        Wallet wallet = Wallet.Create(Pricing);
        EconomyTradeResult direct = EconomyTrading.TrySell(inventory, wallet, Pricing, Catalog,
            "cropAProduce", 1, out Wallet? afterDirect);
        Assert.True(direct.Succeeded);
        Wallet directWallet = afterDirect!;
        Assert.Equal(535, directWallet.Gold);
        Assert.Equal(0, directWallet.Entries.Single().Day);
        Assert.Equal(WalletTransactionType.DirectSale, directWallet.Entries.Single().Type);

        ShippingBin bin = ShippingBin.Create(Catalog);
        bin.Append(new ItemStack("wood", 2));
        ShippingSale sale = ShippingBin.SellAll(bin, directWallet, Pricing, Catalog, day: 1);

        ShippingSummarySaveData summary = sale.Summary!;
        Assert.Equal(1, summary.Day);
        Assert.Equal(20, summary.TotalGold);
        Assert.Equal(535, summary.BalanceBefore);
        Assert.Equal(555, summary.BalanceAfter);
        Assert.Equal(35, summary.DirectSaleGold);
        Assert.Equal(555, sale.Wallet.Gold);
        summary.Validate(Pricing, Catalog);

        ShippingBin older = ShippingBin.Create(Catalog);
        older.Append(new ItemStack("wood", 1));
        ShippingSale next = ShippingBin.SellAll(older, sale.Wallet, Pricing, Catalog, day: 2);
        Assert.Equal(565, next.Wallet.Gold);
        Assert.Equal(555, next.Summary!.BalanceBefore);
        Assert.Equal(565, next.Summary.BalanceAfter);
        Assert.Equal(0, next.Summary.DirectSaleGold);
        next.Summary.Validate(Pricing, Catalog);
    }

    [Fact]
    public void SellAllUsesSilverGoldAndIridiumQualityPrices()
    {
        ShippingBin bin = ShippingBin.Create(Catalog);
        Wallet wallet = Wallet.Create(Pricing);
        bin.Append(new ItemStack("cropAProduce", 1));
        bin.Append(new ItemStack("cropAProduce", 1, InventoryQuality.ToAttributes(CropQuality.Silver)));
        bin.Append(new ItemStack("cropAProduce", 1, InventoryQuality.ToAttributes(CropQuality.Gold)));
        bin.Append(new ItemStack("cropAProduce", 1, InventoryQuality.ToAttributes(CropQuality.Iridium)));

        ShippingSale sale = ShippingBin.SellAll(bin, wallet, Pricing, Catalog, day: 1);

        Assert.Equal(35 + 43 + 52 + 70, sale.Wallet.Gold - 500);
        Assert.Equal([35L, 43L, 52L, 70L], sale.Summary!.Items.Select(line => line.UnitPrice).ToArray());
        Assert.Equal([CropQuality.Normal, CropQuality.Silver, CropQuality.Gold, CropQuality.Iridium],
            sale.Summary.Items.Select(line => line.Quality).ToArray());
        sale.Summary.Validate(Pricing, Catalog);
    }

    [Fact]
    public void SellAllOnEmptyBinReturnsTheSameWalletAndNoSummary()
    {
        ShippingBin bin = ShippingBin.Create(Catalog);
        Wallet wallet = Wallet.Create(Pricing);

        ShippingSale sale = ShippingBin.SellAll(bin, wallet, Pricing, Catalog, day: 3);

        Assert.Same(wallet, sale.Wallet);
        Assert.Null(sale.Summary);
        Assert.Equal(500, sale.Wallet.Gold);
        Assert.Equal(0, sale.Wallet.Revision);
        Assert.Empty(sale.ClearedBin.Items!);
        Assert.Equal(0, sale.ClearedBin.RetrievableCount);
    }

    [Fact]
    public void SellAllRejectsGoldLimitOverflowWithoutChangingInputs()
    {
        EconomyPricing limitedPricing = EconomyTestData.Pricing(root =>
        {
            root["startingGold"] = 500;
            root["maxGold"] = 510;
        });
        Wallet wallet = Wallet.Create(limitedPricing);
        ShippingBin bin = ShippingBin.Create(Catalog);
        bin.Append(new ItemStack("wood", 2));

        Assert.Throws<InvalidDataException>(() =>
            ShippingBin.SellAll(bin, wallet, limitedPricing, Catalog, day: 2));

        Assert.Equal(500, wallet.Gold);
        Assert.Equal(0, wallet.Revision);
        Assert.Empty(wallet.Entries);
        Assert.Equal("wood", bin.Items[0].ItemId);
        Assert.Equal(2, bin.Items[0].Quantity);
    }

    [Theory]
    [InlineData("hoe")]
    [InlineData("wateringCan")]
    [InlineData("axe")]
    public void SellAllRejectsNonSellableItemsWithoutChangingInputs(string itemId)
    {
        ShippingBin bin = ShippingBin.Create(Catalog);
        Wallet wallet = Wallet.Create(Pricing);
        bin.Append(new ItemStack(itemId, 1));

        Assert.Throws<InvalidDataException>(() =>
            ShippingBin.SellAll(bin, wallet, Pricing, Catalog, day: 2));

        Assert.Equal(500, wallet.Gold);
        Assert.Equal(0, wallet.Revision);
        Assert.Equal(itemId, bin.Items[0].ItemId);
    }

    [Fact]
    public void SellAllRejectsQualityOnNonProduceAndNegativeDay()
    {
        ShippingBin bin = ShippingBin.Create(Catalog);
        Wallet wallet = Wallet.Create(Pricing);
        bin.Append(new ItemStack("cropASeed", 1, InventoryQuality.ToAttributes(CropQuality.Silver)));

        Assert.Throws<InvalidDataException>(() =>
            ShippingBin.SellAll(bin, wallet, Pricing, Catalog, day: 2));
        Assert.Equal(500, wallet.Gold);

        ShippingBin normal = ShippingBin.Create(Catalog);
        normal.Append(new ItemStack("wood", 1));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ShippingBin.SellAll(normal, wallet, Pricing, Catalog, day: -1));
        Assert.Equal(500, wallet.Gold);
    }

    [Fact]
    public void RestoreNullCreatesAnEmptyCanonicalBin()
    {
        ShippingBin bin = ShippingBin.Restore(null, Catalog, Pricing);

        ShippingBinSaveData captured = bin.Capture();
        Assert.Empty(captured.Items!);
        Assert.Equal(0, captured.RetrievableCount);
        captured.ValidateStructure();
    }

    [Fact]
    public void CaptureAndRestoreRoundTripQuantitiesAndCopiedAttributes()
    {
        ShippingBin bin = ShippingBin.Create(Catalog);
        bin.Append(new ItemStack("cropAProduce", 4, InventoryQuality.ToAttributes(CropQuality.Gold)));
        bin.Append(new ItemStack("wood", 9));

        ShippingBinSaveData captured = bin.Capture();
        Assert.Equal(1, captured.RetrievableCount);
        ShippingBin restored = ShippingBin.Restore(captured, Catalog, Pricing);
        Assert.Equal(1, restored.RetrievableCount);
        Assert.Equal("wood", restored.LastItem!.ItemId);
        Assert.Equal(9, restored.LastItem.Quantity);
        ShippingBinSaveData again = restored.Capture();
        Assert.Equal(1, again.RetrievableCount);
        ShippingItemSaveData[] againItems = again.Items!;

        Assert.Equal("cropAProduce", againItems[0].ItemId);
        Assert.Equal(4, againItems[0].Quantity);
        Assert.Equal(CropQuality.Gold, InventoryQuality.FromAttributes(againItems[0].Attributes));
        Assert.Equal("wood", againItems[1].ItemId);
        Assert.Equal(9, againItems[1].Quantity);
        Assert.Null(againItems[1].Attributes);

        Dictionary<string, string> sourceAttributes = captured.Items![0].Attributes!;
        sourceAttributes["quality"] = "silver";
        Assert.Equal("gold", againItems[0].Attributes!["quality"]);
    }

    [Fact]
    public void RestoreOlderItemsWithoutRetrievableCountInfersFinalSameTypeGroup()
    {
        var legacyCurrent = new ShippingBinSaveData
        {
            Items =
            [
                new ShippingItemSaveData { ItemId = "cropAProduce", Quantity = 2 },
                new ShippingItemSaveData { ItemId = "wood", Quantity = 1 },
                new ShippingItemSaveData { ItemId = "wood", Quantity = 4 },
            ],
        };

        ShippingBin restored = ShippingBin.Restore(legacyCurrent, Catalog, Pricing);

        Assert.Equal(2, restored.RetrievableCount);
        Assert.Equal("wood", restored.LastItem!.ItemId);
        Assert.Equal(5, restored.LastItem.Quantity);
        Assert.True(restored.HasUnretrievableItems);
        Assert.Equal(2, restored.Capture().RetrievableCount);
    }

    [Fact]
    public void ExplicitNullRetrievableCountIsRejectedOnConstruction()
    {
        Assert.Throws<JsonException>(() => new ShippingBinSaveData
        {
            Items = [new ShippingItemSaveData { ItemId = "wood", Quantity = 1 }],
            RetrievableCount = null,
        });
    }

    [Theory]
    [InlineData("null-slots")]
    [InlineData("count")]
    [InlineData("null-slot")]
    [InlineData("empty-quantity")]
    [InlineData("empty-attributes")]
    [InlineData("unknown")]
    [InlineData("not-sellable")]
    [InlineData("zero-quantity")]
    [InlineData("over-stack")]
    [InlineData("blank-id")]
    [InlineData("seed-quality")]
    [InlineData("bad-quality")]
    [InlineData("blank-attribute")]
    [InlineData("legacy-retrievable")]
    [InlineData("items-negative-retrievable")]
    [InlineData("items-over-retrievable")]
    [InlineData("items-mixed-retrievable")]
    [InlineData("items-quality-retrievable")]
    public void RestoreRejectsMalformedOrUnsupportedBinData(string defect)
    {
        ShippingBinSaveData broken = defect switch
        {
            "null-slots" => new ShippingBinSaveData { Slots = null! },
            "count" => new ShippingBinSaveData { Slots = EmptySlots()[..^1] },
            "null-slot" => WithSlot(null!),
            "empty-quantity" => WithSlot(new ShippingSlotSaveData { Quantity = 1 }),
            "empty-attributes" => WithSlot(new ShippingSlotSaveData
            {
                Attributes = new Dictionary<string, string> { ["quality"] = "silver" },
            }),
            "unknown" => WithSlot(new ShippingSlotSaveData { ItemId = "notAnItem", Quantity = 1 }),
            "not-sellable" => WithSlot(new ShippingSlotSaveData { ItemId = "hoe", Quantity = 1 }),
            "zero-quantity" => WithSlot(new ShippingSlotSaveData { ItemId = "cropAProduce", Quantity = 0 }),
            "over-stack" => WithSlot(new ShippingSlotSaveData { ItemId = "cropAProduce", Quantity = 100 }),
            "blank-id" => WithSlot(new ShippingSlotSaveData { ItemId = " ", Quantity = 1 }),
            "seed-quality" => WithSlot(new ShippingSlotSaveData
            {
                ItemId = "cropASeed",
                Quantity = 1,
                Attributes = new Dictionary<string, string>(
                    InventoryQuality.ToAttributes(CropQuality.Silver)!),
            }),
            "bad-quality" => WithSlot(new ShippingSlotSaveData
            {
                ItemId = "cropAProduce",
                Quantity = 1,
                Attributes = new Dictionary<string, string> { ["quality"] = "mythic" },
            }),
            "blank-attribute" => WithSlot(new ShippingSlotSaveData
            {
                ItemId = "cropAProduce",
                Quantity = 1,
                Attributes = new Dictionary<string, string>
                {
                    ["quality"] = "silver",
                    [" "] = "x",
                },
            }),
            "legacy-retrievable" => new ShippingBinSaveData
            {
                Slots = EmptySlots(),
                RetrievableCount = 0,
            },
            "items-negative-retrievable" => new ShippingBinSaveData
            {
                Items = [new ShippingItemSaveData { ItemId = "wood", Quantity = 1 }],
                RetrievableCount = -1,
            },
            "items-over-retrievable" => new ShippingBinSaveData
            {
                Items = [new ShippingItemSaveData { ItemId = "wood", Quantity = 1 }],
                RetrievableCount = 2,
            },
            "items-mixed-retrievable" => new ShippingBinSaveData
            {
                Items =
                [
                    new ShippingItemSaveData { ItemId = "cropAProduce", Quantity = 1 },
                    new ShippingItemSaveData { ItemId = "wood", Quantity = 1 },
                ],
                RetrievableCount = 2,
            },
            "items-quality-retrievable" => new ShippingBinSaveData
            {
                Items =
                [
                    new ShippingItemSaveData { ItemId = "cropAProduce", Quantity = 1 },
                    new ShippingItemSaveData
                    {
                        ItemId = "cropAProduce",
                        Quantity = 1,
                        Attributes = new Dictionary<string, string>(
                            InventoryQuality.ToAttributes(CropQuality.Silver)!),
                    },
                ],
                RetrievableCount = 2,
            },
            _ => throw new ArgumentOutOfRangeException(nameof(defect)),
        };

        Assert.Throws<InvalidDataException>(() => ShippingBin.Restore(broken, Catalog, Pricing));
    }

    [Fact]
    public void SummaryValidationRejectsMalformedAndInconsistentLines()
    {
        static ShippingSummaryLineSaveData Line(
            string itemId = "cropAProduce", int quantity = 2,
            CropQuality quality = CropQuality.Silver, long unitPrice = 43, long totalPrice = 86) =>
            new()
            {
                ItemId = itemId,
                Quantity = quantity,
                Quality = quality,
                UnitPrice = unitPrice,
                TotalPrice = totalPrice,
            };
        static ShippingSummarySaveData Summary(
            IReadOnlyList<ShippingSummaryLineSaveData>? items = null, long day = 3, long total = 86) =>
            new()
            {
                Day = day,
                TotalGold = total,
                Items = items?.ToArray() ?? [Line()],
            };

        Summary().Validate(Pricing, Catalog);

        ShippingSummarySaveData[] invalid =
        [
            Summary(day: -1),
            Summary(items: [], total: 86),
            Summary(total: 85),
            Summary(items: [Line(quantity: 0)], total: 86),
            Summary(items: [Line(quality: (CropQuality)9)], total: 86),
            Summary(items: [Line(unitPrice: 0, totalPrice: 0)], total: 1),
            Summary(items: [Line(totalPrice: 85)], total: 86),
            Summary(items: [Line(), Line()], total: 172),
            Summary(items: [Line(itemId: "notAnItem", unitPrice: 1, totalPrice: 2)], total: 2),
            Summary(items: [Line(itemId: "hoe", unitPrice: 1, totalPrice: 2)], total: 2),
            Summary(items: [Line(itemId: "cropASeed", unitPrice: 1, totalPrice: 2)], total: 2),
            new ShippingSummarySaveData { Day = 3, TotalGold = 1, Items = null! },
        ];
        foreach (ShippingSummarySaveData summary in invalid)
            Assert.Throws<InvalidDataException>(() => summary.Validate(Pricing, Catalog));
    }

    private static ShippingSlotSaveData[] EmptySlots()
    {
        var slots = new ShippingSlotSaveData[ShippingBin.SlotCount];
        for (int index = 0; index < slots.Length; index++) slots[index] = new ShippingSlotSaveData();
        return slots;
    }

    private static ShippingBinSaveData WithSlot(ShippingSlotSaveData slot)
    {
        ShippingSlotSaveData[] slots = EmptySlots();
        slots[0] = slot;
        return new ShippingBinSaveData { Slots = slots };
    }
}
