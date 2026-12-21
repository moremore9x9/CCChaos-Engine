using CCChaos.Engine.Persistence;
using CCChaos.Game;
using CCChaos.Game.Economy;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class EconomyPersistenceTests
{
    private const string LegacySaveJson =
        """{"version":1,"data":{"areaId":"farm","player":{"id":"player","x":32,"y":32},"npcs":[],"audio":{"musicVolume":0.1,"effectsVolume":0.35,"muted":false}}}""";

    private static string CreateDirectory()
    {
        const string root = "/tmp/opencode";
        Directory.CreateDirectory(root);
        string directory = Path.Combine(root, "ccchaos-economy-save-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return directory;
    }

    private static JsonSaveStore<DemoSaveData> Store(string directory) =>
        new(new DesktopStorageLocation(directory), "save.json", version: 1);

    [Fact]
    public void LegacySaveWithoutWalletLoadsAndResavesWithoutWalletField()
    {
        string directory = CreateDirectory();
        try
        {
            JsonSaveStore<DemoSaveData> store = Store(directory);
            File.WriteAllText(store.FilePath, LegacySaveJson);

            SaveLoadResult<DemoSaveData> loaded = store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
            Assert.NotNull(loaded.Value);
            Assert.Null(loaded.Value!.Wallet);

            Wallet legacy = Wallet.Restore(loaded.Value.Wallet, EconomyTestData.ProductionPricing());
            Assert.Equal(500, legacy.Gold);
            Assert.Equal(0, legacy.Revision);
            Assert.Empty(legacy.Entries);

            Assert.True(store.Save(loaded.Value).Succeeded);
            string resaved = File.ReadAllText(store.FilePath);
            Assert.DoesNotContain("\"wallet\"", resaved);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void WalletAndLedgerRoundTripThroughSaveStore()
    {
        string directory = CreateDirectory();
        try
        {
            JsonSaveStore<DemoSaveData> store = Store(directory);
            File.WriteAllText(store.FilePath, LegacySaveJson);
            DemoSaveData legacy = store.Load().Value!;
            EconomyPricing pricing = EconomyTestData.ProductionPricing();
            Wallet wallet = Wallet.Create(pricing);
            Assert.True(wallet.TryApply(-80, "buy", out Wallet? afterBuy));
            Assert.True(afterBuy!.TryApply(20, "sell", out Wallet? afterSell));
            WalletSaveData state = afterSell!.CaptureState();

            Assert.True(store.Save(legacy with { Wallet = state }).Succeeded);
            string saved = File.ReadAllText(store.FilePath);
            Assert.Contains("\"wallet\"", saved);

            SaveLoadResult<DemoSaveData> loaded = store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
            Assert.NotNull(loaded.Value!.Wallet);
            Wallet restored = Wallet.Restore(loaded.Value.Wallet, pricing);
            Assert.Equal(afterSell.Gold, restored.Gold);
            Assert.Equal(afterSell.Revision, restored.Revision);
            Assert.Equal(afterSell.Entries.ToArray(), restored.Entries.ToArray());
            Assert.Equal(440, restored.Gold);
            Assert.Equal(2, restored.Revision);
            Assert.Equal("sell", restored.Entries[^1].Reason);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void ExplicitNullWalletAndMalformedWalletJsonAreRejectedByStore()
    {
        string directory = CreateDirectory();
        try
        {
            JsonSaveStore<DemoSaveData> store = Store(directory);
            File.WriteAllText(store.FilePath, LegacySaveJson.Replace("\"audio\":{",
                "\"wallet\":null,\"audio\":{"));
            SaveLoadResult<DemoSaveData> nullWallet = store.Load();
            Assert.Equal(SaveLoadStatus.Invalid, nullWallet.Status);
            Assert.Contains("carteira", nullWallet.Error);

            string malformedWallet = LegacySaveJson.Replace("\"audio\":{",
                "\"wallet\":{\"gold\":\"many\",\"revision\":0,\"entries\":[]},\"audio\":{");
            File.WriteAllText(store.FilePath, malformedWallet);
            SaveLoadResult<DemoSaveData> malformed = store.Load();
            Assert.Equal(SaveLoadStatus.Invalid, malformed.Status);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void StructurallyMalformedWalletIsRejectedByValidationAndRestore()
    {
        string directory = CreateDirectory();
        try
        {
            JsonSaveStore<DemoSaveData> store = Store(directory);
            File.WriteAllText(store.FilePath, LegacySaveJson);
            DemoSaveData legacy = store.Load().Value!;
            EconomyPricing pricing = EconomyTestData.ProductionPricing();
            var invalid = new WalletSaveData
            {
                Gold = 511,
                Revision = 1,
                Entries =
                [
                    new WalletEntrySaveData
                    {
                        Sequence = 1,
                        Delta = 10,
                        BalanceAfter = 510,
                        Reason = "bad",
                    },
                ],
            };

            Assert.True(store.Save(legacy with { Wallet = invalid }).Succeeded);
            SaveLoadResult<DemoSaveData> loaded = store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
            Assert.NotNull(loaded.Value!.Wallet);
            Assert.Throws<InvalidDataException>(() => loaded.Value.Wallet!.Validate());
            Assert.Throws<InvalidDataException>(() => Wallet.Restore(loaded.Value.Wallet, pricing));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
