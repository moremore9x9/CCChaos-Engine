using CCChaos.Engine.Containers;
using CCChaos.Engine.Persistence;
using CCChaos.Engine.Simulation;
using CCChaos.Game;
using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Persistência econômica e comercial: round-trip estrito, compatibilidade legada sem
/// reescrever campos ausentes, nulidade explícita rejeitada e replay idempotente após reload.
/// </summary>
public sealed class CommercePersistenceTests
{
    private const string LegacySaveJson =
        """{"version":1,"data":{"areaId":"farm","player":{"id":"player","x":32,"y":32},"npcs":[],"audio":{"musicVolume":0.1,"effectsVolume":0.35,"muted":false}}}""";

    private static readonly ItemCatalog Items = FarmingTestData.Items();
    private static readonly EconomyPricing Pricing = EconomyTestData.ProductionPricing();
    private static readonly CommerceCatalog Catalog = CommerceTestData.ProductionCatalog(Pricing, Items);

    private static string CreateDirectory()
    {
        const string root = "/tmp/opencode";
        Directory.CreateDirectory(root);
        string directory = Path.Combine(root, "ccchaos-commerce-save-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return directory;
    }

    private static JsonSaveStore<DemoSaveData> Store(string directory) =>
        new(new DesktopStorageLocation(directory), "save.json", version: 1);

    [Fact]
    public void LegacySaveWithoutEconomyFieldsLoadsRuntimeDefaultsWithoutRewritingFile()
    {
        string directory = CreateDirectory();
        try
        {
            JsonSaveStore<DemoSaveData> store = Store(directory);
            File.WriteAllText(store.FilePath, LegacySaveJson);

            SaveLoadResult<DemoSaveData> loaded = store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
            DemoSaveData legacy = loaded.Value!;
            Assert.Null(legacy.Wallet);
            Assert.Null(legacy.ShippingBin);
            Assert.Null(legacy.ShippingSummary);
            Assert.Null(legacy.Commerce);

            Wallet wallet = Wallet.Restore(legacy.Wallet, Pricing);
            Assert.Equal(500, wallet.Gold);
            Assert.Equal(0, wallet.Revision);
            Assert.Empty(wallet.Entries);

            ShippingBin bin = ShippingBin.Restore(legacy.ShippingBin, Items, Pricing);
            Assert.True(bin.IsEmpty);

            CommerceState state = CommerceState.Restore(legacy.Commerce, Catalog, Pricing, Items, currentDay: 3);
            Assert.Equal(12, state.RemainingShopStock(Catalog, "farm.store", "cropASeed"));
            Assert.Equal(8, state.RemainingShopStock(Catalog, "farm.store", "cropBSeed"));
            Assert.Equal(-1, state.RemainingShopStock(Catalog, "farm.store", "wood"));
            Assert.Equal(0, state.Revision);
            Assert.Null(state.Itinerant);

            Assert.True(store.Save(legacy).Succeeded);
            string resaved = File.ReadAllText(store.FilePath);
            Assert.DoesNotContain("\"wallet\"", resaved);
            Assert.DoesNotContain("\"shippingBin\"", resaved);
            Assert.DoesNotContain("\"shippingSummary\"", resaved);
            Assert.DoesNotContain("\"commerce\"", resaved);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void LegacyCalendarMigrationDoesNotFabricateRuntimeEconomyOrCommerceState()
    {
        string directory = CreateDirectory();
        try
        {
            JsonSaveStore<DemoSaveData> store = Store(directory);
            File.WriteAllText(store.FilePath, LegacySaveJson);
            DemoSaveData legacy = store.Load().Value!;

            DemoSaveData migrated = legacy.MigrateCalendar();
            Assert.Null(migrated.Wallet);
            Assert.Null(migrated.ShippingBin);
            Assert.Null(migrated.ShippingSummary);
            Assert.Null(migrated.Commerce);

            // Jogo novo usa Create; legado só recebe defaults em memória via Restore(null),
            // sem gravar os campos econômicos no registro legado.
            CommerceState fresh = CommerceState.Create(Catalog, 0);
            CommerceState restoredLegacy = CommerceState.Restore(null, Catalog, Pricing, Items, 0);
            Assert.Equal(CommerceTestData.SaveSnapshot(fresh.Capture()),
                CommerceTestData.SaveSnapshot(restoredLegacy.Capture()));
            Assert.True(store.Save(migrated).Succeeded);
            Assert.DoesNotContain("\"commerce\"", File.ReadAllText(store.FilePath));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void CommerceStateRoundTripsWithoutRerollingItinerantOfferOrRestockingTwice()
    {
        string directory = CreateDirectory();
        try
        {
            JsonSaveStore<DemoSaveData> store = Store(directory);
            File.WriteAllText(store.FilePath, LegacySaveJson);
            DemoSaveData legacy = store.Load().Value!;
            long friday = CommerceTestData.DayTicks(4, 9);
            CommerceState state = CommerceState.Create(Catalog, 4)
                .Unlock("festival.open")
                .EnsureItinerantOffer(Catalog, Items, Pricing, CommerceTestData.Seed, friday);
            Assert.True(state.TryConsumeOffer(Catalog, "farm.store", "cropASeed", 5, out CommerceState? consumed));
            state = consumed!;
            CommerceItinerantOfferState target = state.Itinerant!.Offers[0];
            Assert.True(state.TryConsumeOffer(Catalog, "farm.itinerant", target.ItemId, 1,
                out CommerceState? consumedItinerant));
            state = consumedItinerant!;
            Assert.Equal(7, state.RemainingShopStock(Catalog, "farm.store", "cropASeed"));
            Assert.Equal(1, state.Itinerant!.Offers[0].RemainingStock);

            Assert.True(store.Save(legacy with { Commerce = state.Capture() }).Succeeded);
            string json = File.ReadAllText(store.FilePath);
            Assert.Contains("\"commerce\"", json);
            Assert.Contains("\"visitDay\": 4", json);
            Assert.Contains("\"unlockedFlags\"", json);

            SaveLoadResult<DemoSaveData> loaded = store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
            CommerceStateSaveData saved = loaded.Value!.Commerce!;
            saved.ValidateStructure();
            CommerceState restored = CommerceState.Restore(saved, Catalog, Pricing, Items, currentDay: 4);
            Assert.Equal(7, restored.RemainingShopStock(Catalog, "farm.store", "cropASeed"));
            Assert.Equal(8, restored.RemainingShopStock(Catalog, "farm.store", "cropBSeed"));
            Assert.Equal(-1, restored.RemainingShopStock(Catalog, "farm.store", "wood"));
            Assert.True(restored.HasFlag("festival.open"));
            Assert.NotNull(restored.Itinerant);
            Assert.Equal(4, restored.Itinerant!.VisitDay);
            Assert.Equal(CommerceTestData.SaveSnapshot(state.Itinerant.Offers),
                CommerceTestData.SaveSnapshot(restored.Itinerant.Offers));
            Assert.Equal(target.UnitPrice, restored.Itinerant.Offers[0].UnitPrice);
            Assert.Equal(1, restored.Itinerant.Offers[0].RemainingStock);
            Assert.Equal(2, restored.Itinerant.Offers[1].RemainingStock);

            Assert.Same(restored, restored.EnsureItinerantOffer(Catalog, Items, Pricing,
                CommerceTestData.Seed + 99, friday));
            Assert.Same(restored, restored.Restock(Catalog, 4));
            Assert.Equal(7, restored.RemainingShopStock(Catalog, "farm.store", "cropASeed"));

            CommerceState nextDay = restored.Restock(Catalog, 5);
            Assert.Equal(12, nextDay.RemainingShopStock(Catalog, "farm.store", "cropASeed"));
            Assert.Equal(-1, nextDay.RemainingShopStock(Catalog, "farm.store", "wood"));
            Assert.Equal(1, nextDay.Itinerant!.Offers[0].RemainingStock);
            Assert.Same(nextDay, nextDay.Restock(Catalog, 5));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void FullEconomyRoundTripsAndBlocksDuplicatePurchaseKeyAfterReload()
    {
        string directory = CreateDirectory();
        try
        {
            JsonSaveStore<DemoSaveData> store = Store(directory);
            File.WriteAllText(store.FilePath, LegacySaveJson);
            DemoSaveData legacy = store.Load().Value!;
            long morning = CommerceTestData.DayTicks(0, 9);

            Inventory inventory = Inventory.CreateStarting(Items);
            Assert.Equal(4, inventory.Add("cropAProduce", 4, Items));
            Wallet wallet = Wallet.Create(Pricing);
            CommerceState state = CommerceState.Create(Catalog, 0);
            Assert.True(CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store", "cropASeed", 5,
                morning, inventory, wallet, state, out Wallet? afterBuy, out CommerceState? afterBuyState,
                "persist-buy-0001").Succeeded);
            Assert.Equal(400, afterBuy!.Gold);
            Assert.True(CommerceService.TrySell(Catalog, Items, Pricing, "farm.buyer", "cropAProduce", 1,
                CropQuality.Normal, morning, inventory, afterBuy, afterBuyState!,
                out Wallet? afterSell, out CommerceState? afterSellState).Succeeded);
            Assert.Equal(435, afterSell!.Gold);
            Assert.Same(afterBuyState, afterSellState);

            ShippingBin bin = ShippingBin.Create(Items);
            bin.Append(new ItemStack("cropAProduce", 2));
            bin.Append(new ItemStack("cropASeed", 1));
            ShippingSale sale = ShippingBin.SellAll(bin, afterSell, Pricing, Items, day: 1);
            Assert.NotNull(sale.Summary);
            Assert.Equal(80, sale.Summary!.TotalGold);
            Assert.Equal(515, sale.Wallet.Gold);
            bin = ShippingBin.Restore(sale.ClearedBin, Items, Pricing);
            bin.Append(new ItemStack("wood", 2));

            DemoSaveData saved = legacy with
            {
                Wallet = sale.Wallet.CaptureState(),
                ShippingBin = bin.Capture(),
                ShippingSummary = sale.Summary,
                Commerce = afterSellState!.Capture(),
            };
            Assert.True(store.Save(saved).Succeeded);
            string json = File.ReadAllText(store.FilePath);
            Assert.Contains("\"wallet\"", json);
            Assert.Contains("\"shippingBin\"", json);
            Assert.Contains("\"shippingSummary\"", json);
            Assert.Contains("\"commerce\"", json);

            SaveLoadResult<DemoSaveData> loaded = store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
            DemoSaveData data = loaded.Value!;
            data.Wallet!.Validate();
            data.ShippingBin!.ValidateStructure();
            data.ShippingSummary!.ValidateStructure();
            data.Commerce!.ValidateStructure();

            Wallet restoredWallet = Wallet.Restore(data.Wallet, Pricing);
            Assert.Equal(515, restoredWallet.Gold);
            Assert.Equal(3, restoredWallet.Revision);
            Assert.Equal(115, restoredWallet.LifetimeEarnings);
            Assert.Equal(["buy", "sell", "shipping"],
                restoredWallet.Entries.Select(entry => entry.Reason).ToArray());
            Assert.Equal([-100L, 35L, 80L],
                restoredWallet.Entries.Select(entry => entry.Delta).ToArray());

            ShippingBin restoredBin = ShippingBin.Restore(data.ShippingBin, Items, Pricing);
            Assert.Single(restoredBin.Items);
            Assert.Equal("wood", restoredBin.Items[0].ItemId);
            Assert.Equal(2, restoredBin.Items[0].Quantity);

            data.ShippingSummary.Validate(Pricing, Items);
            Assert.Equal(1, data.ShippingSummary.Day);
            Assert.Equal(80, data.ShippingSummary.TotalGold);
            Assert.Equal(2, data.ShippingSummary.Items.Length);

            CommerceState restoredState = CommerceState.Restore(data.Commerce, Catalog, Pricing, Items, 0);
            Assert.Equal(7, restoredState.RemainingShopStock(Catalog, "farm.store", "cropASeed"));

            Inventory freshInventory = Inventory.CreateStarting(Items);
            CommerceResult replay = CommerceService.TryBuy(Catalog, Items, Pricing, "farm.store",
                "cropASeed", 5, morning, freshInventory, restoredWallet, restoredState,
                out Wallet? replayWallet, out CommerceState? replayState, "persist-buy-0001");
            Assert.Equal(CommerceFailure.Duplicate, replay.Failure);
            Assert.Null(replayWallet);
            Assert.Null(replayState);
            Assert.Equal(6, freshInventory.Count("cropASeed"));
            Assert.Equal(515, restoredWallet.Gold);
            Assert.Equal(3, restoredWallet.Revision);
            Assert.Equal(7, restoredState.RemainingShopStock(Catalog, "farm.store", "cropASeed"));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void ExplicitNullCommerceIsRejectedByStore()
    {
        string directory = CreateDirectory();
        try
        {
            JsonSaveStore<DemoSaveData> store = Store(directory);
            File.WriteAllText(store.FilePath, LegacySaveJson.Replace("\"audio\":{",
                "\"commerce\":null,\"audio\":{"));
            SaveLoadResult<DemoSaveData> loaded = store.Load();

            Assert.Equal(SaveLoadStatus.Invalid, loaded.Status);
            Assert.Contains("comercial", loaded.Error);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Theory]
    [InlineData("\"commerce\":{\"shops\":\"many\"},")]
    [InlineData("\"commerce\":{\"shops\":[],\"extra\":1},")]
    [InlineData("\"commerce\":{\"shops\":[{\"id\":\"farm.store\",\"lastRestockDay\":\"today\",\"offers\":[]}]},")]
    [InlineData("\"commerce\":{\"shops\":[{\"id\":\"farm.store\",\"lastRestockDay\":0,\"offers\":[{\"itemId\":\"cropASeed\",\"remainingStock\":null}]}]},")]
    public void MalformedCommerceJsonIsRejectedByStore(string commerceFragment)
    {
        string directory = CreateDirectory();
        try
        {
            JsonSaveStore<DemoSaveData> store = Store(directory);
            File.WriteAllText(store.FilePath, LegacySaveJson.Replace("\"audio\":{",
                commerceFragment + "\"audio\":{"));
            Assert.Equal(SaveLoadStatus.Invalid, store.Load().Status);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void StructurallyMalformedCommerceIsRejectedByValidationAndRestore()
    {
        string directory = CreateDirectory();
        try
        {
            JsonSaveStore<DemoSaveData> store = Store(directory);
            File.WriteAllText(store.FilePath, LegacySaveJson);
            DemoSaveData legacy = store.Load().Value!;
            var invalid = new CommerceStateSaveData
            {
                Shops =
                [
                    new CommerceShopStateSaveData
                    {
                        Id = "farm.store",
                        LastRestockDay = 0,
                        Offers = [new CommerceOfferStateSaveData { ItemId = "cropASeed", RemainingStock = -1 }],
                    },
                ],
            };

            Assert.Throws<InvalidDataException>(() => invalid.ValidateStructure());
            Assert.Throws<InvalidDataException>(() => CommerceState.Restore(invalid, Catalog, Pricing, Items, 0));

            Assert.True(store.Save(legacy with { Commerce = invalid }).Succeeded);
            SaveLoadResult<DemoSaveData> loaded = store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
            Assert.NotNull(loaded.Value!.Commerce);
            Assert.Throws<InvalidDataException>(() => loaded.Value.Commerce!.ValidateStructure());
            Assert.Throws<InvalidDataException>(() => loaded.Value.Validate(
                [], new Vector2(16, 16),
                (Func<string, PropAssets.PropDefinition>)(_ => throw new InvalidOperationException("sem props")),
                new SimulationClock(600, 7), null, null));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
