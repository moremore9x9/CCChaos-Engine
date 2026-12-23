using CCChaos.Engine.Containers;
using CCChaos.Engine.Persistence;
using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Fase 29-B: taxonomia do Game, snapshot categorizado da remessa, projeção imutável do
/// resumo, validação estrutural estrita, compatibilidade legada e dispensa persistida.
/// </summary>
public sealed class ShippingSummaryTests
{
    private const string LegacySaveJson =
        """{"version":1,"data":{"areaId":"farm","player":{"id":"player","x":32,"y":32},"npcs":[],"audio":{"musicVolume":0.1,"effectsVolume":0.35,"muted":false}}}""";

    private static readonly ItemCatalog Catalog = FarmingTestData.Items();
    private static readonly EconomyPricing Pricing = EconomyTestData.ProductionPricing();

    private static string CreateDirectory()
    {
        const string root = "/tmp/opencode";
        Directory.CreateDirectory(root);
        string directory = Path.Combine(root, "ccchaos-shipping-summary-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return directory;
    }

    private static JsonSaveStore<DemoSaveData> Store(string directory) =>
        new(new DesktopStorageLocation(directory), "save.json", version: 1);

    private static ShippingSummaryLineSaveData Line(
        string itemId,
        int quantity,
        CropQuality quality = CropQuality.Normal,
        long unitPrice = 35,
        long? totalPrice = null,
        string? categoryId = null) => new()
        {
            ItemId = itemId,
            Quantity = quantity,
            Quality = quality,
            UnitPrice = unitPrice,
            TotalPrice = totalPrice ?? unitPrice * quantity,
            CategoryId = categoryId,
        };

    private static ShippingSummarySaveData NewSummary(
        long day = 5,
        long totalGold = 86,
        ShippingSummaryLineSaveData[]? items = null,
        ShippingSummaryCategorySaveData[]? categories = null) => new()
        {
            Day = day,
            TotalGold = totalGold,
            Items = items ?? [Line("cropAProduce", 2, CropQuality.Silver, 43, categoryId: "crops")],
            BalanceBefore = 500,
            BalanceAfter = 500 + totalGold,
            DirectSaleGold = 0,
            SummaryId = $"shipping-summary:{day}",
            ShipmentDate = Math.Max(0, day - 1),
            PresentationDate = day,
            SettlementTransactionId = $"shipping-payment:{day}",
            Categories = categories ?? [new ShippingSummaryCategorySaveData { CategoryId = "crops", TotalGold = totalGold }],
            PresentationState = ShippingSummaryPresentationState.Pending,
        };

    [Fact]
    public void CategoryCatalogIsDeterministicAndClassifiesRealItems()
    {
        Assert.Equal(
            ["crops", "seeds", "fertilizers", "sprinklers", "saplings", "materials", "other"],
            ShippingCategoryCatalog.Ordered.Select(definition => definition.Id).ToArray());
        Assert.Equal([0, 1, 2, 3, 4, 5, 6],
            ShippingCategoryCatalog.Ordered.Select(definition => definition.IconFrame).ToArray());
        Assert.Equal(ShippingCategoryCatalog.Ordered.Count,
            ShippingCategoryCatalog.Ordered.Select(definition => definition.LabelKey).Distinct().Count());

        Assert.Equal("crops", ShippingCategoryCatalog.Classify(Catalog.Get("cropAProduce")).Id);
        Assert.Equal("seeds", ShippingCategoryCatalog.Classify(Catalog.Get("cropASeed")).Id);
        Assert.Equal("fertilizers", ShippingCategoryCatalog.Classify(Catalog.Get("fertilizerQualityBasic")).Id);
        Assert.Equal("sprinklers", ShippingCategoryCatalog.Classify(Catalog.Get("sprinklerBasic")).Id);
        Assert.Equal("saplings", ShippingCategoryCatalog.Classify(Catalog.Get("apricotSapling")).Id);
        Assert.Equal("materials", ShippingCategoryCatalog.Classify(Catalog.Get("wood")).Id);
        Assert.Equal("materials", ShippingCategoryCatalog.Classify(Catalog.Get("stone")).Id);
        Assert.Equal("materials", ShippingCategoryCatalog.Classify(Catalog.Get("slime")).Id);
        Assert.Equal("other", ShippingCategoryCatalog.Classify(Catalog.Get("starterSword")).Id);
        Assert.Equal("other", ShippingCategoryCatalog.Classify(null).Id);

        Assert.True(ShippingCategoryCatalog.IsKnown("materials"));
        Assert.False(ShippingCategoryCatalog.IsKnown("fishing"));
        Assert.False(ShippingCategoryCatalog.IsKnown(null));
        Assert.Equal("other", ShippingCategoryCatalog.Resolve("missing").Id);
    }

    [Fact]
    public void SellAllRecordsCategorizedSnapshotAndReconcilesWallet()
    {
        ShippingBin bin = ShippingBin.Create(Catalog);
        bin.Append(new ItemStack("cropAProduce", 2));
        bin.Append(new ItemStack("cropAProduce", 3, InventoryQuality.ToAttributes(CropQuality.Silver)));
        bin.Append(new ItemStack("cropBProduce", 1));
        bin.Append(new ItemStack("cropASeed", 2));
        bin.Append(new ItemStack("fertilizerQualityBasic", 2));
        bin.Append(new ItemStack("sprinklerBasic", 1));
        bin.Append(new ItemStack("apricotSapling", 1));
        bin.Append(new ItemStack("wood", 4));
        Wallet wallet = Wallet.Create(Pricing);

        ShippingSale sale = ShippingBin.SellAll(bin, wallet, Pricing, Catalog, day: 9);

        // crops 70 + 129 + 50 = 249; seeds 20; fertilizers 60; sprinklers 100;
        // saplings 200; materials 40. Total 669.
        ShippingSummarySaveData summary = Assert.IsType<ShippingSummarySaveData>(sale.Summary);
        Assert.Equal(9, summary.Day);
        Assert.Equal(669, summary.TotalGold);
        Assert.Equal(500, summary.BalanceBefore);
        Assert.Equal(1169, summary.BalanceAfter);
        Assert.Equal(0, summary.DirectSaleGold);
        Assert.Equal("shipping-summary:9", summary.SummaryId);
        Assert.Equal(8, summary.ShipmentDate);
        Assert.Equal(9, summary.PresentationDate);
        Assert.Equal("shipping-payment:9", summary.SettlementTransactionId);
        Assert.Equal(ShippingSummaryPresentationState.Pending, summary.PresentationState);
        Assert.True(summary.IsPendingPresentation);
        Assert.Equal("shipping-summary:9", summary.ResolveSummaryId());
        Assert.Equal(8, summary.ResolveShipmentDate());
        Assert.Equal(9, summary.ResolvePresentationDate());
        Assert.Equal("shipping-payment:9", summary.ResolveSettlementTransactionId());
        summary.Validate(Pricing, Catalog);

        Assert.Equal(1169, sale.Wallet.Gold);
        WalletEntrySaveData entry = Assert.Single(sale.Wallet.Entries);
        Assert.Equal("shipping-payment:9", entry.IdempotencyKey);
        Assert.Equal(WalletTransactionType.ShippingPayment, entry.Type);
        Assert.Equal("shipping", entry.Channel);
        Assert.Equal("shipping", entry.Reason);
        Assert.Equal(669, entry.Delta);
        Assert.Equal(500, entry.BalanceBefore);
        Assert.Equal(1169, entry.BalanceAfter);
        Assert.Equal(9, entry.Day);
        Assert.Equal(9L * GameCalendar.DayLengthTicks, entry.WorldTicks);
        Assert.Equal("shipping:9:8", entry.Metadata);
        Assert.Equal(669, entry.UnitPrice);
        Assert.Equal(669, entry.TotalPrice);

        ShippingSummaryCategorySaveData[] summaryCategories = summary.Categories!;
        Assert.Equal(
            ["crops", "seeds", "fertilizers", "sprinklers", "saplings", "materials"],
            summaryCategories.Select(category => category.CategoryId).ToArray());
        Assert.Equal([249L, 20L, 60L, 100L, 200L, 40L],
            summaryCategories.Select(category => category.TotalGold).ToArray());
        Assert.Equal(
            ["saplings", "crops", "crops", "seeds", "crops", "fertilizers", "sprinklers", "materials"],
            summary.Items.Select(line => line.CategoryId!).ToArray());
        Assert.All(summary.Items, line => Assert.NotNull(line.CategoryId));
        Assert.Equal(669, summaryCategories.Sum(category => category.TotalGold));
        Assert.Equal(669, summary.Items.Sum(line => line.TotalPrice));

        ShippingSummaryReport report = ShippingSummaryReport.Create(summary, Catalog);
        Assert.True(report.IsPending);
        Assert.Equal("shipping-summary:9", report.SummaryId);
        Assert.Equal(8, report.ShipmentDate);
        Assert.Equal(9, report.PresentationDate);
        Assert.Equal("shipping-payment:9", report.SettlementTransactionId);
        Assert.Equal(669, report.TotalGold);
        Assert.Equal(500, report.BalanceBefore);
        Assert.Equal(1169, report.BalanceAfter);
        Assert.Equal(0, report.DirectSaleGold);
        Assert.Equal(
            ["crops", "seeds", "fertilizers", "sprinklers", "saplings", "materials"],
            report.Categories.Select(category => category.Definition.Id).ToArray());
        Assert.Equal([249L, 20L, 60L, 100L, 200L, 40L],
            report.Categories.Select(category => category.TotalGold).ToArray());
        ShippingSummaryCategoryReport crops = report.Categories[0];
        Assert.Equal(3, crops.Lines.Count);
        Assert.Equal(6, crops.TotalQuantity);
        Assert.Equal(
            ["cropAProduce", "cropAProduce", "cropBProduce"],
            crops.Lines.Select(line => line.ItemId).ToArray());
        Assert.Equal([CropQuality.Normal, CropQuality.Silver, CropQuality.Normal],
            crops.Lines.Select(line => line.Quality).ToArray());
        Assert.Equal([70L, 129L, 50L], crops.Lines.Select(line => line.TotalPrice).ToArray());
    }

    [Fact]
    public void SellAllDayZeroUsesZeroShipmentDateAndTicks()
    {
        ShippingBin bin = ShippingBin.Create(Catalog);
        bin.Append(new ItemStack("cropASeed", 1));
        ShippingSale sale = ShippingBin.SellAll(bin, Wallet.Create(Pricing), Pricing, Catalog, day: 0);

        ShippingSummarySaveData summary = sale.Summary!;
        Assert.Equal(0, summary.Day);
        Assert.Equal(0, summary.ShipmentDate);
        Assert.Equal(0, summary.PresentationDate);
        Assert.Equal("shipping-summary:0", summary.SummaryId);
        Assert.Equal("shipping-payment:0", summary.SettlementTransactionId);
        Assert.Equal(0, Assert.Single(sale.Wallet.Entries).WorldTicks);

        ShippingSummaryReport report = ShippingSummaryReport.Create(summary, Catalog);
        Assert.Equal(0, report.ShipmentDate);
        Assert.Equal(0, report.PresentationDate);
        Assert.Equal("seeds", Assert.Single(report.Categories).Definition.Id);
    }

    [Fact]
    public void ReportPreservesPersistedPricesAndKeepsDifferentUnitPricesSeparate()
    {
        var summary = new ShippingSummarySaveData
        {
            Day = 4,
            TotalGold = 887,
            Items =
            [
                Line("cropAProduce", 2, unitPrice: 35, totalPrice: 70),
                Line("cropAProduce", 1, unitPrice: 40, totalPrice: 40),
                Line("cropBProduce", 1, quality: CropQuality.Gold, unitPrice: 777, totalPrice: 777),
            ],
        };
        EconomyPricing changedPricing = EconomyTestData.Pricing(root =>
        {
            EconomyTestData.SetItem(root, "cropAProduce", item => item["basePrice"] = 9999);
            EconomyTestData.SetItem(root, "cropBProduce", item => item["basePrice"] = 1);
        });

        ShippingSummaryReport report = ShippingSummaryReport.Create(summary, Catalog);

        ShippingSummaryCategoryReport crops = Assert.Single(report.Categories);
        Assert.Equal("crops", crops.Definition.Id);
        Assert.Equal(3, crops.Lines.Count);
        Assert.Equal(4, crops.TotalQuantity);
        Assert.Equal(887, crops.TotalGold);
        Assert.Equal([35L, 40L, 777L], crops.Lines.Select(line => line.UnitPrice).ToArray());
        Assert.Equal([70L, 40L, 777L], crops.Lines.Select(line => line.TotalPrice).ToArray());
        Assert.Equal([2, 1, 1], crops.Lines.Select(line => line.Quantity).ToArray());
        Assert.Equal([CropQuality.Normal, CropQuality.Normal, CropQuality.Gold],
            crops.Lines.Select(line => line.Quality).ToArray());
        Assert.Equal(9999, changedPricing.GetSellPrice(Catalog, "cropAProduce"));
        Assert.Equal(887, report.TotalGold);
        Assert.Equal(4, report.PresentationDate);
        Assert.Equal(3, report.ShipmentDate);
        Assert.Equal("shipping-summary:4", report.SummaryId);
        Assert.Equal("shipping-payment:4", report.SettlementTransactionId);
        Assert.True(report.IsPending);
    }

    [Fact]
    public void LegacySummaryWithoutMetadataFallsBackToCategoriesAndDefaultIdentity()
    {
        var legacy = new ShippingSummarySaveData
        {
            Day = 3,
            TotalGold = 106,
            Items =
            [
                Line("wood", 2, unitPrice: 10, totalPrice: 20),
                Line("cropAProduce", 2, quality: CropQuality.Silver, unitPrice: 43, totalPrice: 86),
            ],
        };
        legacy.ValidateStructure();
        legacy.Validate(Pricing, Catalog);
        Assert.True(legacy.IsPendingPresentation);
        Assert.Equal(3, legacy.ResolvePresentationDate());
        Assert.Equal(2, legacy.ResolveShipmentDate());
        Assert.Equal("shipping-summary:3", legacy.ResolveSummaryId());
        Assert.Equal("shipping-payment:3", legacy.ResolveSettlementTransactionId());

        ShippingSummaryReport report = ShippingSummaryReport.Create(legacy, Catalog);

        Assert.Equal(3, report.PresentationDate);
        Assert.Equal(2, report.ShipmentDate);
        Assert.Equal("shipping-summary:3", report.SummaryId);
        Assert.Equal("shipping-payment:3", report.SettlementTransactionId);
        Assert.True(report.IsPending);
        Assert.Equal(["crops", "materials"],
            report.Categories.Select(category => category.Definition.Id).ToArray());
        Assert.Equal(86, report.Categories[0].TotalGold);
        Assert.Equal(20, report.Categories[1].TotalGold);
        Assert.Equal(106, report.Categories.Sum(category => category.TotalGold));
        Assert.Equal(0, new ShippingSummarySaveData
        {
            Day = 0,
            TotalGold = 10,
            Items = [Line("wood", 1, unitPrice: 10, totalPrice: 10)],
        }.ResolveShipmentDate());
    }

    [Fact]
    public void SummaryValidationRejectsInvalidMetadataCategoriesAndStates()
    {
        ShippingSummarySaveData valid = NewSummary();
        valid.ValidateStructure();
        valid.Validate(Pricing, Catalog);

        ShippingSummarySaveData[] invalid =
        [
            valid with { PresentationState = (ShippingSummaryPresentationState)9 },
            valid with { SummaryId = "" },
            valid with { SummaryId = "   " },
            valid with { SummaryId = new string('a', 129) },
            valid with { SummaryId = "bad\nid" },
            valid with { SettlementTransactionId = "" },
            valid with { SettlementTransactionId = new string('b', 129) },
            valid with { SettlementTransactionId = "bad\tid" },
            valid with { PresentationDate = 4 },
            valid with { PresentationDate = 6 },
            valid with { ShipmentDate = 5 },
            valid with { ShipmentDate = 3 },
            valid with { Day = 0, PresentationDate = 0, ShipmentDate = -1 },
            valid with { Categories = [] },
            valid with
            {
                Categories = [new ShippingSummaryCategorySaveData
                {
                    CategoryId = "missing",
                    TotalGold = 86,
                }],
            },
            valid with
            {
                Categories = [new ShippingSummaryCategorySaveData { CategoryId = "crops", TotalGold = 0 }],
            },
            valid with
            {
                Categories = [new ShippingSummaryCategorySaveData { CategoryId = "crops", TotalGold = 85 }],
            },
            valid with
            {
                Categories =
                [
                    new ShippingSummaryCategorySaveData { CategoryId = "crops", TotalGold = 86 },
                    new ShippingSummaryCategorySaveData { CategoryId = "crops", TotalGold = 86 },
                ],
            },
            valid with
            {
                Items = [Line("cropAProduce", 2, CropQuality.Silver, 43, categoryId: "missing")],
            },
            valid with
            {
                Items = [Line("cropAProduce", 2, CropQuality.Silver, 43)],
                Categories = [new ShippingSummaryCategorySaveData { CategoryId = "crops", TotalGold = 86 }],
            },
            valid with
            {
                Items =
                [
                    Line("cropAProduce", 2, unitPrice: 35, totalPrice: 70, categoryId: "crops"),
                    Line("wood", 1, unitPrice: 10, totalPrice: 10, categoryId: "materials"),
                ],
                TotalGold = 80,
                Categories = [new ShippingSummaryCategorySaveData { CategoryId = "crops", TotalGold = 70 }],
            },
            valid with
            {
                Items = null!,
            },
            valid with
            {
                Items = [null!],
            },
        ];

        foreach (ShippingSummarySaveData summary in invalid)
            Assert.Throws<InvalidDataException>(() => summary.ValidateStructure());
    }

    [Fact]
    public void SellAllRetryIsIdempotentAndDoesNotDuplicateSummaryOrCredit()
    {
        ShippingBin bin = ShippingBin.Create(Catalog);
        bin.Append(new ItemStack("cropAProduce", 3));
        ShippingSale first = ShippingBin.SellAll(bin, Wallet.Create(Pricing), Pricing, Catalog, day: 7);
        Assert.NotNull(first.Summary);
        Assert.Equal(605, first.Wallet.Gold);

        ShippingSale retry = ShippingBin.SellAll(bin, first.Wallet, Pricing, Catalog, day: 7);

        Assert.Null(retry.Summary);
        Assert.Same(first.Wallet, retry.Wallet);
        Assert.Equal(605, retry.Wallet.Gold);
        WalletEntrySaveData entry = Assert.Single(retry.Wallet.Entries);
        Assert.Equal("shipping-payment:7", entry.IdempotencyKey);
        Assert.Equal(105, entry.Delta);
        Assert.Empty(retry.ClearedBin.Items!);
    }

    [Fact]
    public void OptionalSummaryCaptureSkipsNullAndPreservesPendingSnapshot()
    {
        string directory = CreateDirectory();
        try
        {
            JsonSaveStore<DemoSaveData> store = Store(directory);
            File.WriteAllText(store.FilePath, LegacySaveJson);
            DemoSaveData baseline = store.Load().Value!;
            Assert.Null(baseline.ShippingSummary);

            // Sem remessa pendente o campo deve continuar ausente, sem atravessar o init setter
            // que rejeita null explícito (regressão: bloqueava sono/F5 com DevTools ativo).
            DemoSaveData withoutSummary = DemoGame.AttachOptionalShippingSummary(baseline, null);
            Assert.Same(baseline, withoutSummary);
            Assert.Null(withoutSummary.ShippingSummary);
            Assert.True(store.Save(withoutSummary).Succeeded);
            Assert.DoesNotContain("\"shippingSummary\"", File.ReadAllText(store.FilePath));
            Assert.Null(store.Load().Value!.ShippingSummary);

            ShippingSummarySaveData summary = NewSummary();
            DemoSaveData withSummary = DemoGame.AttachOptionalShippingSummary(baseline, summary);
            Assert.Same(summary, withSummary.ShippingSummary);
            Assert.True(store.Save(withSummary).Succeeded);
            ShippingSummarySaveData reloaded = store.Load().Value!.ShippingSummary!;
            reloaded.Validate(Pricing, Catalog);
            Assert.Equal("shipping-summary:5", reloaded.ResolveSummaryId());
            Assert.True(reloaded.IsPendingPresentation);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void NewSnapshotRoundTripsPendingAndPersistsDismissedWithoutChangingWallet()
    {
        string directory = CreateDirectory();
        try
        {
            JsonSaveStore<DemoSaveData> store = Store(directory);
            File.WriteAllText(store.FilePath, LegacySaveJson);
            DemoSaveData legacy = store.Load().Value!;
            ShippingBin bin = ShippingBin.Create(Catalog);
            bin.Append(new ItemStack("cropAProduce", 2));
            bin.Append(new ItemStack("wood", 1));
            ShippingSale sale = ShippingBin.SellAll(bin, Wallet.Create(Pricing), Pricing, Catalog, day: 6);
            WalletSaveData walletBefore = sale.Wallet.CaptureState();
            ShippingSummarySaveData summary = sale.Summary!;

            DemoSaveData pendingSave = legacy with
            {
                Wallet = walletBefore,
                ShippingSummary = summary,
            };
            Assert.True(store.Save(pendingSave).Succeeded);
            string pendingJson = File.ReadAllText(store.FilePath);
            Assert.Contains("\"summaryId\": \"shipping-summary:6\"", pendingJson);
            Assert.Contains("\"shipmentDate\": 5", pendingJson);
            Assert.Contains("\"presentationDate\": 6", pendingJson);
            Assert.Contains("\"settlementTransactionId\": \"shipping-payment:6\"", pendingJson);
            Assert.Contains("\"categories\"", pendingJson);
            Assert.Contains("\"categoryId\": \"crops\"", pendingJson);
            Assert.DoesNotContain("\"presentationState\"", pendingJson);

            SaveLoadResult<DemoSaveData> pendingLoaded = store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, pendingLoaded.Status);
            ShippingSummarySaveData reloadedPending = pendingLoaded.Value!.ShippingSummary!;
            reloadedPending.Validate(Pricing, Catalog);
            Assert.True(reloadedPending.IsPendingPresentation);
            Assert.Equal("shipping-summary:6", reloadedPending.ResolveSummaryId());
            Assert.Equal(5, reloadedPending.ResolveShipmentDate());
            Assert.Equal(6, reloadedPending.ResolvePresentationDate());
            Assert.Equal("shipping-payment:6", reloadedPending.ResolveSettlementTransactionId());
            Assert.True(ShippingSummaryReport.Create(reloadedPending, Catalog).IsPending);

            ShippingSummarySaveData dismissed = reloadedPending with
            {
                PresentationState = ShippingSummaryPresentationState.Dismissed,
            };
            Assert.True(store.Save(pendingLoaded.Value with { ShippingSummary = dismissed }).Succeeded);
            string dismissedJson = File.ReadAllText(store.FilePath);
            Assert.Contains("\"presentationState\": 1", dismissedJson);

            SaveLoadResult<DemoSaveData> dismissedLoaded = store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, dismissedLoaded.Status);
            DemoSaveData dismissedData = dismissedLoaded.Value!;
            ShippingSummarySaveData reloadedDismissed = dismissedData.ShippingSummary!;
            reloadedDismissed.Validate(Pricing, Catalog);
            Assert.Equal(ShippingSummaryPresentationState.Dismissed,
                reloadedDismissed.PresentationState);
            Assert.False(reloadedDismissed.IsPendingPresentation);
            ShippingSummaryReport dismissedReport =
                ShippingSummaryReport.Create(reloadedDismissed, Catalog);
            Assert.False(dismissedReport.IsPending);
            Assert.Equal(80, dismissedReport.TotalGold);
            Assert.Equal(["crops", "materials"],
                dismissedReport.Categories.Select(category => category.Definition.Id).ToArray());
            Assert.Equal(70, dismissedReport.Categories[0].TotalGold);
            Assert.Equal(10, dismissedReport.Categories[1].TotalGold);
            Assert.Equal(580, dismissedData.Wallet!.Gold);
            Assert.Equal(walletBefore.Gold, dismissedData.Wallet.Gold);
            Assert.Equal(walletBefore.Revision, dismissedData.Wallet.Revision);
            Assert.Equal(walletBefore.Entries.Length, dismissedData.Wallet.Entries.Length);
            Assert.Equal(walletBefore.Entries[0].IdempotencyKey, dismissedData.Wallet.Entries[0].IdempotencyKey);
            Assert.Equal(walletBefore.Entries[0].Delta, dismissedData.Wallet.Entries[0].Delta);

            Assert.True(store.Save(dismissedData).Succeeded);
            SaveLoadResult<DemoSaveData> dismissedReload = store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, dismissedReload.Status);
            Assert.Equal(ShippingSummaryPresentationState.Dismissed,
                dismissedReload.Value!.ShippingSummary!.PresentationState);
            Assert.False(dismissedReload.Value.ShippingSummary.IsPendingPresentation);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
