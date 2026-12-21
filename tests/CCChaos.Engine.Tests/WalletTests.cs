using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class WalletTests
{
    private static EconomyPricing BoundedPricing(long startingGold, long maxGold) =>
        EconomyTestData.Pricing(root =>
        {
            root["startingGold"] = startingGold;
            root["maxGold"] = maxGold;
        });

    [Fact]
    public void CreationAndLegacyRestoreUseStartingGoldWithoutLedger()
    {
        EconomyPricing pricing = EconomyTestData.ProductionPricing();
        Wallet wallet = Wallet.Create(pricing);

        Assert.Equal(500, wallet.Gold);
        Assert.Equal(0, wallet.Revision);
        Assert.Equal(int.MaxValue, wallet.MaximumGold);
        Assert.Empty(wallet.Entries);
        WalletSaveData state = wallet.CaptureState();
        Assert.Equal(500, state.Gold);
        Assert.Equal(0, state.Revision);
        Assert.Empty(state.Entries);

        Wallet restored = Wallet.Restore(state, pricing);
        Assert.Equal(500, restored.Gold);
        Assert.Equal(0, restored.Revision);
        Assert.Empty(restored.Entries);

        Wallet legacy = Wallet.Restore(null, pricing);
        Assert.Equal(500, legacy.Gold);
        Assert.Equal(0, legacy.Revision);
        Assert.Empty(legacy.Entries);
    }

    [Fact]
    public void TryApplyIsImmutableChainsEntriesAndTrimsOldest()
    {
        EconomyPricing pricing = EconomyTestData.ProductionPricing();
        Wallet wallet = Wallet.Create(pricing);
        Wallet current = wallet;
        for (int index = 1; index <= 70; index++)
        {
            Assert.True(current.TryApply(1, $"inc-{index}", out Wallet? next));
            current = Assert.IsType<Wallet>(next);
        }

        Assert.Equal(500, wallet.Gold);
        Assert.Empty(wallet.Entries);
        Assert.Equal(570, current.Gold);
        Assert.Equal(70, current.Revision);
        Assert.Equal(Wallet.MaxLedgerEntries, current.Entries.Count);
        Assert.Equal(7, current.Entries[0].Sequence);
        Assert.Equal(507, current.Entries[0].BalanceAfter);
        Assert.Equal(70, current.Entries[^1].Sequence);
        Assert.Equal(570, current.Entries[^1].BalanceAfter);
        Assert.Equal("inc-70", current.Entries[^1].Reason);

        Wallet restored = Wallet.Restore(current.CaptureState(), pricing);
        Assert.Equal(570, restored.Gold);
        Assert.Equal(70, restored.Revision);
        Assert.Equal(current.Entries.ToArray(), restored.Entries.ToArray());
    }

    [Fact]
    public void TryApplyRejectsInvalidDeltasReasonsBoundsAndMaxRevision()
    {
        EconomyPricing pricing = BoundedPricing(50, 100);
        Wallet wallet = Wallet.Create(pricing);
        Assert.False(wallet.TryApply(0, "zero", out _));
        Assert.False(wallet.TryApply(1, " ", out _));
        Assert.False(wallet.TryApply(1, null!, out _));
        Assert.False(wallet.TryApply(1, new string('a', Wallet.MaxReasonLength + 1), out _));
        Assert.False(wallet.TryApply(51, "over-max", out _));
        Assert.Equal(50, wallet.Gold);
        Assert.Equal(0, wallet.Revision);
        Assert.Empty(wallet.Entries);

        Assert.True(wallet.TryApply(50, "fill", out Wallet? full));
        Assert.Equal(100, full!.Gold);
        Assert.Equal(1, full.Revision);
        Assert.False(full.TryApply(1, "over-max", out _));
        Assert.True(full.TryApply(-100, "empty", out Wallet? empty));
        Assert.Equal(0, empty!.Gold);
        Assert.Equal(2, empty.Revision);
        Assert.False(empty.TryApply(-1, "negative", out _));

        Assert.True(Wallet.Create(pricing).TryApply(1,
            new string('a', Wallet.MaxReasonLength), out Wallet? boundary));
        Assert.Equal(51, boundary!.Gold);

        var maxRevision = new WalletSaveData
        {
            Gold = 501,
            Revision = long.MaxValue,
            Entries = [EconomyTestData.Entry(long.MaxValue, 1, 501, "last")],
        };
        Wallet saturated = Wallet.Restore(maxRevision, EconomyTestData.ProductionPricing());
        Assert.Equal(long.MaxValue, saturated.Revision);
        Assert.False(saturated.TryApply(1, "revision-overflow", out Wallet? next));
        Assert.Null(next);
    }

    [Fact]
    public void ValidateStructureRejectsMalformedLedger()
    {
        static void Invalid(WalletSaveData data) =>
            Assert.Throws<InvalidDataException>(() => data.Validate());

        Invalid(new WalletSaveData { Gold = -1, Revision = 0, Entries = [] });
        Invalid(new WalletSaveData { Gold = (long)int.MaxValue + 1, Revision = 0, Entries = [] });
        Invalid(new WalletSaveData { Gold = 500, Revision = -1, Entries = [] });
        Invalid(new WalletSaveData { Gold = 500, Revision = 0, Entries = null! });
        Invalid(new WalletSaveData
        {
            Gold = 500,
            Revision = Wallet.MaxLedgerEntries + 1,
            Entries = new WalletEntrySaveData[Wallet.MaxLedgerEntries + 1],
        });
        Invalid(new WalletSaveData
        {
            Gold = 500,
            Revision = 0,
            Entries = [EconomyTestData.Entry(1, 1, 501)],
        });
        Invalid(new WalletSaveData { Gold = 500, Revision = 1, Entries = [] });
        Invalid(new WalletSaveData { Gold = 500, Revision = 1, Entries = [null!] });
        Invalid(new WalletSaveData
        {
            Gold = 500,
            Revision = 1,
            Entries = [EconomyTestData.Entry(0, 1, 501)],
        });
        Invalid(new WalletSaveData
        {
            Gold = 500,
            Revision = 1,
            Entries = [EconomyTestData.Entry(1, 0, 500)],
        });
        Invalid(new WalletSaveData
        {
            Gold = 0,
            Revision = 1,
            Entries = [EconomyTestData.Entry(1, 1, -1)],
        });
        Invalid(new WalletSaveData
        {
            Gold = 500,
            Revision = 1,
            Entries = [EconomyTestData.Entry(1, 1, (long)int.MaxValue + 1)],
        });
        Invalid(new WalletSaveData
        {
            Gold = 500,
            Revision = 1,
            Entries = [EconomyTestData.Entry(1, 1, 501, " ")],
        });
        Invalid(new WalletSaveData
        {
            Gold = 500,
            Revision = 1,
            Entries = [EconomyTestData.Entry(1, 1, 501, new string('a', Wallet.MaxReasonLength + 1))],
        });
        Invalid(new WalletSaveData
        {
            Gold = 500,
            Revision = 1,
            Entries = [EconomyTestData.Entry(2, 1, 501)],
        });
        Invalid(new WalletSaveData
        {
            Gold = 502,
            Revision = 3,
            Entries = [EconomyTestData.Entry(1, 1, 501), EconomyTestData.Entry(3, 1, 502)],
        });
        Invalid(new WalletSaveData
        {
            Gold = 501,
            Revision = 2,
            Entries = [EconomyTestData.Entry(1, 1, 501)],
        });
        Invalid(new WalletSaveData
        {
            Gold = 503,
            Revision = 2,
            Entries = [EconomyTestData.Entry(1, 1, 501), EconomyTestData.Entry(2, 1, 503)],
        });
        Invalid(new WalletSaveData
        {
            Gold = 502,
            Revision = 1,
            Entries = [EconomyTestData.Entry(1, 1, 501)],
        });
        Invalid(new WalletSaveData
        {
            Gold = 0,
            Revision = 2,
            Entries =
            [
                EconomyTestData.Entry(1, 1, 501),
                EconomyTestData.Entry(2, long.MaxValue, 0),
            ],
        });
    }

    [Fact]
    public void RestoreRejectsPricingAndStartingAnchorViolations()
    {
        EconomyPricing bounded = BoundedPricing(50, 100);
        Assert.Throws<InvalidDataException>(() => Wallet.Restore(new WalletSaveData
        {
            Gold = 101,
            Revision = 0,
            Entries = [],
        }, bounded));
        Assert.Throws<InvalidDataException>(() => Wallet.Restore(new WalletSaveData
        {
            Gold = 110,
            Revision = 1,
            Entries = [EconomyTestData.Entry(1, 10, 110)],
        }, bounded));

        EconomyPricing production = EconomyTestData.ProductionPricing();
        Assert.Throws<InvalidDataException>(() => Wallet.Restore(new WalletSaveData
        {
            Gold = 0,
            Revision = 0,
            Entries = [],
        }, production));
        Assert.Throws<InvalidDataException>(() => Wallet.Restore(new WalletSaveData
        {
            Gold = 511,
            Revision = 1,
            Entries = [EconomyTestData.Entry(1, 10, 511)],
        }, production));
        Assert.Throws<ArgumentNullException>(() => Wallet.Restore(null, null!));

        Wallet anchored = Wallet.Restore(new WalletSaveData
        {
            Gold = 400,
            Revision = 1,
            Entries = [EconomyTestData.Entry(1, -100, 400, "buy")],
        }, production);
        Assert.Equal(400, anchored.Gold);
        Assert.Equal(1, anchored.Revision);
        Assert.Single(anchored.Entries);
    }

    [Fact]
    public void MaximumLengthIdempotencyKeyProducesValidPersistedEntryId()
    {
        EconomyPricing pricing = EconomyTestData.ProductionPricing();
        Wallet wallet = Wallet.Create(pricing);
        string key = new('k', Wallet.MaxIdempotencyKeyLength);
        var transaction = new WalletTransaction(key, WalletTransactionType.Purchase, "buy", -10, 0,
            ItemId: "cropASeed", ShopId: "farm.store", Channel: "shop", Quantity: 1,
            Quality: CropQuality.Normal, UnitPrice: 10, TotalPrice: 10);

        Assert.Equal(WalletTransactionOutcome.Applied,
            wallet.TryRecord(transaction, out Wallet? updated, out WalletEntrySaveData? entry));
        Assert.Equal("txn:" + key, entry!.Id);
        Assert.Equal(Wallet.MaxEntryIdLength, entry.Id!.Length);
        WalletSaveData saved = updated!.CaptureState();
        saved.Validate();
        Wallet restored = Wallet.Restore(saved, pricing);
        Assert.Equal(490, restored.Gold);
        Assert.Equal(key, restored.Entries.Single().IdempotencyKey);
    }
}
