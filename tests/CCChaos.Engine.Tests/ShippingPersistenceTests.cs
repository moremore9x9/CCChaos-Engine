using CCChaos.Engine.Containers;
using CCChaos.Engine.Persistence;
using CCChaos.Game;
using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Persistência estrita da caixa de remessa e do resumo diário: compatibilidade legada,
/// nulidade explícita rejeitada e validação estrutural antes da restauração.
/// </summary>
public sealed class ShippingPersistenceTests
{
    private const string LegacySaveJson =
        """{"version":1,"data":{"areaId":"farm","player":{"id":"player","x":32,"y":32},"npcs":[],"audio":{"musicVolume":0.1,"effectsVolume":0.35,"muted":false}}}""";

    private static readonly ItemCatalog Catalog = FarmingTestData.Items();
    private static readonly EconomyPricing Pricing = EconomyTestData.ProductionPricing();

    private static string CreateDirectory()
    {
        const string root = "/tmp/opencode";
        Directory.CreateDirectory(root);
        string directory = Path.Combine(root, "ccchaos-shipping-save-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return directory;
    }

    private static JsonSaveStore<DemoSaveData> Store(string directory) =>
        new(new DesktopStorageLocation(directory), "save.json", version: 1);

    [Fact]
    public void LegacySaveWithoutShippingLoadsEmptyBinAndOmitsShippingFieldsOnResave()
    {
        string directory = CreateDirectory();
        try
        {
            JsonSaveStore<DemoSaveData> store = Store(directory);
            File.WriteAllText(store.FilePath, LegacySaveJson);

            SaveLoadResult<DemoSaveData> loaded = store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
            Assert.Null(loaded.Value!.ShippingBin);
            Assert.Null(loaded.Value.ShippingSummary);

            ShippingBin bin = ShippingBin.Restore(loaded.Value.ShippingBin, Catalog, Pricing);
            Assert.True(bin.IsEmpty);
            Assert.True(store.Save(loaded.Value).Succeeded);
            string resaved = File.ReadAllText(store.FilePath);
            Assert.DoesNotContain("\"shippingBin\"", resaved);
            Assert.DoesNotContain("\"shippingSummary\"", resaved);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void ShippingBinAndSummaryRoundTripThroughStrictSaveStore()
    {
        string directory = CreateDirectory();
        try
        {
            JsonSaveStore<DemoSaveData> store = Store(directory);
            File.WriteAllText(store.FilePath, LegacySaveJson);
            DemoSaveData legacy = store.Load().Value!;
            ShippingBin bin = ShippingBin.Create(Catalog);
            bin.Append(new ItemStack("cropAProduce", 4, InventoryQuality.ToAttributes(CropQuality.Silver)));
            bin.Append(new ItemStack("wood", 3));
            Wallet initial = Wallet.Create(Pricing);
            ShippingSale sale = ShippingBin.SellAll(bin, initial, Pricing, Catalog, day: 5);
            WalletSaveData walletState = sale.Wallet.CaptureState();

            DemoSaveData saved = legacy with
            {
                Wallet = walletState,
                ShippingBin = bin.Capture(),
                ShippingSummary = sale.Summary,
            };
            Assert.True(store.Save(saved).Succeeded);
            string json = File.ReadAllText(store.FilePath);
            Assert.Contains("\"shippingBin\"", json);
            Assert.Contains("\"shippingSummary\"", json);
            Assert.Contains("\"retrievableCount\": 1", json);
            Assert.Contains("\"quality\": 1", json);
            Assert.DoesNotContain("\"quality\": \"Silver\"", json);

            SaveLoadResult<DemoSaveData> loaded = store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
            DemoSaveData data = loaded.Value!;
            Assert.NotNull(data.ShippingBin);
            Assert.NotNull(data.ShippingSummary);
            ShippingBin restored = ShippingBin.Restore(data.ShippingBin, Catalog, Pricing);
            Assert.Equal(1, restored.RetrievableCount);
            Assert.Equal(4, restored.Items[0].Quantity);
            Assert.Equal(CropQuality.Silver,
                InventoryQuality.FromAttributes(restored.Items[0].Attributes));
            Assert.Equal(3, restored.Items[1].Quantity);

            data.ShippingSummary!.Validate(Pricing, Catalog);
            Assert.Equal(5, data.ShippingSummary.Day);
            Assert.Equal(202, data.ShippingSummary.TotalGold);
            Assert.Equal(2, data.ShippingSummary.Items.Length);
            ShippingSale restoredSale = ShippingBin.SellAll(restored, initial, Pricing, Catalog, day: 6);
            Assert.Equal(sale.Wallet.Gold, restoredSale.Wallet.Gold);
            Assert.Equal("shipping", restoredSale.Wallet.Entries.Single().Reason);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void RetrievedStatePersistsZeroCountAndExplicitNullCountIsRejected()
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
            bin.Publish(bin.PrepareRemoveLast());

            Assert.Equal(0, bin.Capture().RetrievableCount);
            Assert.True(store.Save(legacy with { ShippingBin = bin.Capture() }).Succeeded);
            string json = File.ReadAllText(store.FilePath);
            Assert.Contains("\"retrievableCount\": 0", json);

            SaveLoadResult<DemoSaveData> loaded = store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
            ShippingBin restored = ShippingBin.Restore(loaded.Value!.ShippingBin, Catalog, Pricing);
            Assert.Equal(0, restored.RetrievableCount);
            Assert.Null(restored.LastItem);
            Assert.True(restored.HasUnretrievableItems);
            Assert.Single(restored.Items);
            Assert.Equal("cropAProduce", restored.Items[0].ItemId);

            File.WriteAllText(store.FilePath, LegacySaveJson.Replace("\"audio\":{",
                "\"shippingBin\":{\"items\":[{\"itemId\":\"wood\",\"quantity\":1}],\"retrievableCount\":null},\"audio\":{"));
            SaveLoadResult<DemoSaveData> malformed = store.Load();
            Assert.Equal(SaveLoadStatus.Invalid, malformed.Status);
            Assert.Contains("remessa", malformed.Error);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Theory]
    [InlineData("shippingBin")]
    [InlineData("shippingSummary")]
    public void ExplicitNullShippingFieldsAreRejectedByStore(string field)
    {
        string directory = CreateDirectory();
        try
        {
            JsonSaveStore<DemoSaveData> store = Store(directory);
            File.WriteAllText(store.FilePath, LegacySaveJson.Replace("\"audio\":{",
                $"\"{field}\":null,\"audio\":{{"));
            SaveLoadResult<DemoSaveData> loaded = store.Load();

            Assert.Equal(SaveLoadStatus.Invalid, loaded.Status);
            Assert.Contains("remessa", loaded.Error);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void MalformedShippingJsonAndUnknownFieldsAreRejectedByStore()
    {
        string directory = CreateDirectory();
        try
        {
            JsonSaveStore<DemoSaveData> store = Store(directory);
            File.WriteAllText(store.FilePath, LegacySaveJson.Replace("\"audio\":{",
                "\"shippingBin\":{\"slots\":\"many\"},\"audio\":{"));
            Assert.Equal(SaveLoadStatus.Invalid, store.Load().Status);

            File.WriteAllText(store.FilePath, LegacySaveJson.Replace("\"audio\":{",
                "\"shippingBin\":{\"slots\":[],\"extra\":1},\"audio\":{"));
            Assert.Equal(SaveLoadStatus.Invalid, store.Load().Status);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void StructurallyMalformedShippingDataIsRejectedByRestoreAndValidation()
    {
        string directory = CreateDirectory();
        try
        {
            JsonSaveStore<DemoSaveData> store = Store(directory);
            File.WriteAllText(store.FilePath, LegacySaveJson);
            DemoSaveData legacy = store.Load().Value!;

            var badBin = new ShippingBinSaveData { Slots = [] };
            Assert.Throws<InvalidDataException>(() =>
                ShippingBin.Restore(badBin, Catalog, Pricing));

            var badSummary = new ShippingSummarySaveData
            {
                Day = -1,
                TotalGold = 0,
                Items = [],
            };
            Assert.Throws<InvalidDataException>(() => badSummary.ValidateStructure());
            Assert.Throws<InvalidDataException>(() => badSummary.Validate(Pricing, Catalog));
            Assert.Throws<InvalidDataException>(() =>
                (legacy with { ShippingBin = badBin }).Validate(
                    [], new Microsoft.Xna.Framework.Vector2(16, 16),
                    (Func<string, PropAssets.PropDefinition>)(_ => throw new InvalidOperationException("sem props")),
                    new CCChaos.Engine.Simulation.SimulationClock(600, 7), null, null));
            Assert.Throws<InvalidDataException>(() =>
                (legacy with { ShippingSummary = badSummary }).Validate(
                    [], new Microsoft.Xna.Framework.Vector2(16, 16),
                    (Func<string, PropAssets.PropDefinition>)(_ => throw new InvalidOperationException("sem props")),
                    new CCChaos.Engine.Simulation.SimulationClock(600, 7), null, null));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
