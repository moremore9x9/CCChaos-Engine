using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Economy;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Cheat de ouro da Developer Tools: cada concessão deve passar pelo ledger real da Wallet,
/// preservar a carteira anterior e respeitar teto, revisão e instante canônico.
/// </summary>
public sealed class DeveloperGoldCheatTests
{
    [Fact]
    public void GrantRecordsAuditableAdministrativeCreditAndRoundTrips()
    {
        EconomyPricing pricing = EconomyTestData.ProductionPricing();
        Wallet wallet = Wallet.Create(pricing);
        const long ticks = 123_456;

        Wallet? granted = DemoGame.TryCreateDeveloperGoldGrant(wallet, 10_000, ticks, out string error);

        Assert.Empty(error);
        Wallet next = Assert.IsType<Wallet>(granted);
        Assert.Equal(500, wallet.Gold);
        Assert.Equal(0, wallet.Revision);
        Assert.Empty(wallet.Entries);
        Assert.Equal(10_500, next.Gold);
        Assert.Equal(1, next.Revision);
        Assert.Equal(0, next.LifetimeEarnings);
        WalletEntrySaveData entry = Assert.Single(next.Entries);
        Assert.Equal(1, entry.Sequence);
        Assert.Equal(10_000, entry.Delta);
        Assert.Equal(500, entry.BalanceBefore);
        Assert.Equal(10_500, entry.BalanceAfter);
        Assert.Equal(WalletTransactionType.AdministrativeAdjustment, entry.Type);
        Assert.Equal(WalletTransactionDirection.Credit, entry.Direction);
        Assert.Equal("devtools-gold", entry.Reason);
        Assert.Equal("developer-tools", entry.Channel);
        Assert.Equal("cheat=add-gold", entry.Metadata);
        Assert.Equal(ticks, entry.WorldTicks);
        Assert.Equal(GameCalendar.DayIndex(ticks), entry.Day);
        Assert.Equal("developer-gold:1", entry.IdempotencyKey);
        Assert.Equal("txn:developer-gold:1", entry.Id);
        Assert.Equal(["developer-gold:1"], next.ProcessedKeys);

        Wallet restored = Wallet.Restore(next.CaptureState(), pricing);
        Assert.Equal(next.Gold, restored.Gold);
        Assert.Equal(next.Revision, restored.Revision);
        Assert.Equal(next.LifetimeEarnings, restored.LifetimeEarnings);
        Assert.Equal(next.Entries.ToArray(), restored.Entries.ToArray());
        Assert.Equal(next.ProcessedKeys.ToArray(), restored.ProcessedKeys.ToArray());
    }

    [Fact]
    public void SequentialGrantsChainEntriesWithUniqueIdempotencyKeys()
    {
        EconomyPricing pricing = EconomyTestData.ProductionPricing();
        Wallet wallet = Wallet.Create(pricing);

        Wallet first = Assert.IsType<Wallet>(
            DemoGame.TryCreateDeveloperGoldGrant(wallet, 100, 0, out _));
        Wallet second = Assert.IsType<Wallet>(
            DemoGame.TryCreateDeveloperGoldGrant(first, 1_000, 10, out _));

        Assert.Equal(500, wallet.Gold);
        Assert.Equal(600, first.Gold);
        Assert.Equal(1_600, second.Gold);
        Assert.Equal(2, second.Revision);
        Assert.Equal(2, second.Entries.Count);
        Assert.Equal("developer-gold:1", second.Entries[0].IdempotencyKey);
        Assert.Equal("developer-gold:2", second.Entries[1].IdempotencyKey);
        Assert.Equal(600, second.Entries[1].BalanceBefore);
        Assert.Equal(1_600, second.Entries[1].BalanceAfter);
        Assert.Equal(2, second.ProcessedKeys.Count);
        Assert.Equal(0, second.LifetimeEarnings);
        Wallet restored = Wallet.Restore(second.CaptureState(), pricing);
        Assert.Equal(1_600, restored.Gold);
        Assert.Equal(2, restored.Revision);
    }

    [Fact]
    public void GrantRejectsInvalidAmountsTimingBoundsAndSaturatedRevision()
    {
        EconomyPricing boundedPricing = EconomyTestData.Pricing(root =>
        {
            root["startingGold"] = 50;
            root["maxGold"] = 100;
        });
        Wallet bounded = Wallet.Create(boundedPricing);

        Assert.Null(DemoGame.TryCreateDeveloperGoldGrant(bounded, 0, 0, out string zero));
        Assert.NotEmpty(zero);
        Assert.Null(DemoGame.TryCreateDeveloperGoldGrant(bounded, -1, 0, out string negative));
        Assert.NotEmpty(negative);
        Assert.Null(DemoGame.TryCreateDeveloperGoldGrant(bounded, 1, -1, out string ticks));
        Assert.NotEmpty(ticks);
        Assert.Null(DemoGame.TryCreateDeveloperGoldGrant(bounded, 51, 0, out string overMax));
        Assert.Contains("100", overMax);
        Assert.Equal(50, bounded.Gold);
        Assert.Empty(bounded.Entries);

        Wallet full = Assert.IsType<Wallet>(
            DemoGame.TryCreateDeveloperGoldGrant(bounded, 50, 0, out string fillError));
        Assert.Empty(fillError);
        Assert.Equal(100, full.Gold);
        Assert.Null(DemoGame.TryCreateDeveloperGoldGrant(full, 1, 0, out string fullError));
        Assert.NotEmpty(fullError);
        Assert.Equal(100, full.Gold);
        Assert.Equal(1, full.Revision);

        var maxRevision = new WalletSaveData
        {
            Gold = 501,
            Revision = long.MaxValue,
            Entries = [EconomyTestData.Entry(long.MaxValue, 1, 501, "last")],
        };
        Wallet saturated = Wallet.Restore(maxRevision, EconomyTestData.ProductionPricing());
        Assert.Null(DemoGame.TryCreateDeveloperGoldGrant(saturated, 100, 0, out string revision));
        Assert.NotEmpty(revision);
        Assert.Equal(long.MaxValue, saturated.Revision);
        Assert.Equal(501, saturated.Gold);
    }

    [Fact]
    public void PanelStateSelectsGoldCheatPage()
    {
        var state = new DeveloperPanelState();
        state.Open();
        state.SelectPage(DeveloperPanelPage.Gold);

        Assert.True(state.IsOpen);
        Assert.Equal(DeveloperPanelPage.Gold, state.Page);
        Assert.Equal(-1, state.FocusedControl);
        Assert.Equal(0, state.ScrollOffset);
    }
}
