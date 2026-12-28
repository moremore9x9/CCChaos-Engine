using CCChaos.Engine.Containers;
using CCChaos.Engine.Entities;
using CCChaos.Engine.Persistence;
using CCChaos.Engine.Simulation;
using CCChaos.Engine.Scenes;
using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Combat;
using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using CCChaos.Game.Resources;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Fecha a lacuna do 18C no caminho compartilhado por sono e colapso: falha de gravação não
/// publica candidato, o save antigo permanece, e a repetição avança exatamente um dia.
/// </summary>
public sealed class DayTransitionTransactionTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FailedWriteDoesNotPublishAndRetryAdvancesExactlyOneDay(bool voluntarySleep)
    {
        var world = new DayTransitionTestWorld();
        string directory = Path.Combine(Path.GetTempPath(), $"ccchaos-18d-day-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            var store = new JsonSaveStore<DemoSaveData>(new TestLocation(directory), "save.json", 1);
            long ticks = 2 * GameCalendar.DayLengthTicks
                + (voluntarySleep ? 8 : 20) * TimeSpan.TicksPerHour;
            var time = new SimulationClockState(ticks, 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
            Assert.True(store.Save(world.CaptureBaseline(time)).Succeeded);
            string savePath = Path.Combine(directory, "save.json");
            byte[] oldSave = File.ReadAllBytes(savePath);

            world.PrepareDirtyLiveState();
            int wood = world.Farming.Inventory.Count(FarmingItemIds.Wood);
            int stone = world.Farming.Inventory.Count(FarmingItemIds.Stone);
            DayTransitionPrepared<WakeScene>? prepared = null;
            int published = 0;
            int disposed = 0;
            string? invalid = null;
            SaveWriteResult? writeFailure = null;

            bool first = DayTransitionRunner.TryRun(ticks, voluntarySleep,
                world.Context(time) with { PlayerHealth = 17, PlayerEnergy = 120f, PlayerExhausted = true },
                AuthoredNpcStates, (_, _, _, _, _) => new WakeScene(),
                _ => new SaveWriteResult(false, "falha simulada"),
                value => { published++; prepared = value; },
                _ => disposed++, message => invalid = message, result => writeFailure = result);

            Assert.False(first);
            Assert.Equal(0, published);
            Assert.True(invalid is null, invalid);
            Assert.Equal(1, disposed);
            Assert.Equal("falha simulada", writeFailure?.Error);
            Assert.Null(prepared);
            Assert.True(oldSave.SequenceEqual(File.ReadAllBytes(savePath)));
            Assert.Equal(2, world.Farming.LastProcessedDay);
            Assert.Equal(0, world.Farming.State.GetTile("farm", 12, 20).Crop!.Phase);
            Assert.Equal(ResourceStage.Stump, world.Resources.Get("farm.tree.west_b").Stage);
            Assert.Equal(5, world.Resources.Get("farm.tree.west_b").RemainingHits);
            Assert.Equal(wood, world.Farming.Inventory.Count(FarmingItemIds.Wood));
            Assert.Equal(stone, world.Farming.Inventory.Count(FarmingItemIds.Stone));

            writeFailure = null;
            bool retry = DayTransitionRunner.TryRun(ticks, voluntarySleep,
                world.Context(time) with { PlayerHealth = 17, PlayerEnergy = 120f, PlayerExhausted = true },
                AuthoredNpcStates, (_, _, _, _, _) => new WakeScene(), store.Save,
                value => { published++; prepared = value; },
                _ => disposed++, message => invalid = message, result => writeFailure = result);

            Assert.True(retry);
            Assert.Equal(1, published);
            Assert.Equal(1, disposed);
            Assert.Null(invalid);
            Assert.Null(writeFailure);
            DayTransitionPrepared<WakeScene> result = prepared!;
            Assert.Equal(voluntarySleep ? 100 : 50, result.Candidate.SavedPlayerHealth);
            Assert.Equal(voluntarySleep ? 135f : 1f, result.Candidate.SavedPlayerEnergy, 3);
            Assert.False(result.Candidate.SavedPlayerExhausted);
            Assert.Null(result.Candidate.Combat!.Arena);
            Assert.Equal(3, result.Plan.FarmingDay);
            Assert.Equal(3, result.Farming.LastProcessedDay);
            Assert.Equal(3, result.Candidate.WorldTime.WorldTicks / GameCalendar.DayLengthTicks);
            Assert.Equal(1, result.Farming.State.GetTile("farm", 12, 20).Crop!.Phase);
            Assert.False(result.Farming.State.GetTile("farm", 12, 20).IsWatered);
            Assert.Equal(wood, result.Farming.Inventory.Count(FarmingItemIds.Wood));
            Assert.Equal(stone, result.Farming.Inventory.Count(FarmingItemIds.Stone));
            Assert.Empty(result.Candidate.Npcs);

            var restored = ResourceSession.Restore(world.Catalog, result.Candidate.Resources);
            Assert.Equal(ResourceStage.Stump, restored.Get("farm.tree.west_b").Stage);
            Assert.Equal(5, restored.Get("farm.tree.west_b").RemainingHits);
            Assert.True(restored.BlocksCell("farm", 3, 25));
            Assert.Equal(ResourceStage.Removed, restored.Get("farm.rock.west").Stage);
            Assert.False(restored.BlocksCell("farm", 4, 27));
            Assert.Equal(2, world.Farming.LastProcessedDay);

            SaveLoadResult<DemoSaveData> loaded = store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
            Assert.Equal(3, loaded.Value!.WorldTime.WorldTicks / GameCalendar.DayLengthTicks);
            Assert.Equal(voluntarySleep ? 100 : 50, loaded.Value.SavedPlayerHealth);
            Assert.Equal(voluntarySleep ? 135f : 1f, loaded.Value.SavedPlayerEnergy, 3);
            Assert.False(loaded.Value.SavedPlayerExhausted);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void ValidationFailureDoesNotCreateWriteOrPublishCandidate()
    {
        var world = new DayTransitionTestWorld();
        string directory = Path.Combine(Path.GetTempPath(), $"ccchaos-18d-invalid-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            var store = new JsonSaveStore<DemoSaveData>(new TestLocation(directory), "save.json", 1);
            long ticks = 2 * GameCalendar.DayLengthTicks + 8 * TimeSpan.TicksPerHour;
            var time = new SimulationClockState(ticks, 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
            Assert.True(store.Save(world.CaptureBaseline(time)).Succeeded);
            string savePath = Path.Combine(directory, "save.json");
            byte[] oldSave = File.ReadAllBytes(savePath);

            world.PrepareDirtyLiveState();
            int wood = world.Farming.Inventory.Count(FarmingItemIds.Wood);
            int stone = world.Farming.Inventory.Count(FarmingItemIds.Stone);
            int created = 0;
            int written = 0;
            int published = 0;
            int disposed = 0;
            string? invalid = null;

            // O roster vazio viola a exigência de todos os NPCs da área ativa antes de criar a cena.
            bool result = DayTransitionRunner.TryRun(ticks, voluntarySleep: true, world.Context(time),
                (_, _) => [new DemoNpc.State(new EntityState("farm.neighbor", 12 * 16, 18 * 16), 0)
                {
                    AreaId = "missing",
                }],
                (_, _, _, _, _) => { created++; return new WakeScene(); },
                _ => { written++; return new SaveWriteResult(true); },
                _ => published++, _ => disposed++, message => invalid = message, _ => { });

            Assert.False(result);
            Assert.Equal(0, created);
            Assert.Equal(0, written);
            Assert.Equal(0, published);
            Assert.Equal(0, disposed);
            Assert.Contains("Área do NPC salvo não existe", invalid);
            Assert.True(oldSave.SequenceEqual(File.ReadAllBytes(savePath)));
            Assert.Equal(2, world.Farming.LastProcessedDay);
            Assert.Equal(ResourceStage.Stump, world.Resources.Get("farm.tree.west_b").Stage);
            Assert.Equal(5, world.Resources.Get("farm.tree.west_b").RemainingHits);
            Assert.Equal(wood, world.Farming.Inventory.Count(FarmingItemIds.Wood));
            Assert.Equal(stone, world.Farming.Inventory.Count(FarmingItemIds.Stone));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void CreationFailurePreservesCropsAndRetryPublishesOnlyOnce()
    {
        var world = new DayTransitionTestWorld();
        world.PrepareDirtyLiveState();
        long ticks = 2 * GameCalendar.DayLengthTicks + 8 * TimeSpan.TicksPerHour;
        var time = new SimulationClockState(ticks, 0,
            DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
        DayTransitionContext context = world.Context(time) with { PlayerHealth = 39 };
        var writes = new List<DemoSaveData>();
        var publications = new List<DemoSaveData>();
        var errors = new List<string>();

        bool Attempt(bool fail) => DayTransitionRunner.TryRun(ticks, true, context, AuthoredNpcStates,
            (_, _, _, _, _) => fail ? throw new InvalidOperationException("cena indisponível") : new WakeScene(),
            candidate => { writes.Add(candidate); return new SaveWriteResult(true); },
            prepared => publications.Add(prepared.Candidate),
            _ => throw new InvalidOperationException(), errors.Add, _ => throw new InvalidOperationException());

        Assert.False(Attempt(true));
        Assert.Empty(writes);
        Assert.Empty(publications);
        Assert.Equal("cena indisponível", Assert.Single(errors));
        Assert.Equal(2, world.Farming.LastProcessedDay);
        Assert.Equal(39, context.PlayerHealth);

        Assert.True(Attempt(false));
        Assert.Same(Assert.Single(writes), Assert.Single(publications));
        Assert.Equal(100, publications[0].SavedPlayerHealth);
        Assert.Equal(3, publications[0].WorldTime.WorldTicks / GameCalendar.DayLengthTicks);
        Assert.Equal(2, world.Farming.LastProcessedDay);
    }

    [Fact]
    public void CombatRecoveryPrecedesACollapseDueAtTheSameBoundary()
    {
        var world = new DayTransitionTestWorld();
        long ticks = 2 * GameCalendar.DayLengthTicks + 20 * TimeSpan.TicksPerHour;
        var time = new SimulationClockState(ticks, 0,
            DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
        var player = new PlayerCombatState();
        Assert.True(player.ResolveContact(100, 0, new(10, 0), new(0, 0)).Defeated);
        int returned = 0;
        int nights = 0;
        int writes = 0;
        int errors = 0;

        bool Collapse() => DayTransitionRunner.TryRun(ticks, false,
            world.Context(time) with { PlayerHealth = player.Health.CurrentHealth }, AuthoredNpcStates,
            (_, _, _, _, _) => new WakeScene(), _ => { writes++; return new SaveWriteResult(true); },
            prepared => { player.Restore(prepared.Candidate.SavedPlayerHealth); nights++; },
            _ => throw new InvalidOperationException(), _ => errors++, _ => throw new InvalidOperationException());

        Assert.False(Collapse());
        Assert.Equal(1, errors);
        Assert.Equal(0, writes);
        Assert.True(player.TryRescue(false, () => new WakeScene(), _ => { },
            _ => returned++, _ => throw new InvalidOperationException(), _ => throw new InvalidOperationException()));
        Assert.Equal(10, player.Health.CurrentHealth);
        Assert.Equal(2, world.Farming.LastProcessedDay);
        Assert.Equal(0, nights);
        Assert.True(Collapse());
        Assert.Equal(50, player.Health.CurrentHealth);
        Assert.Equal(1, returned);
        Assert.Equal(1, nights);
        Assert.Equal(1, writes);
    }

    [Fact]
    public void FailedActivationAndThrownWriterLeaveTheOldSceneAndSlotOwned()
    {
        var world = new DayTransitionTestWorld();
        string directory = Directory.CreateTempSubdirectory("ccchaos-21-day-").FullName;
        try
        {
            var store = new JsonSaveStore<DemoSaveData>(new TestLocation(directory), "save.json", 1);
            long ticks = 2 * GameCalendar.DayLengthTicks + 8 * TimeSpan.TicksPerHour;
            var time = new SimulationClockState(ticks, 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
            Assert.True(store.Save(world.CaptureBaseline(time)).Succeeded);
            byte[] previous = File.ReadAllBytes(store.FilePath);
            using var scenes = new SceneManager();
            var live = new ActivatedScene(false);
            scenes.RequestChange(live);
            scenes.Update(TimeSpan.Zero);
            int writes = 0;
            int rejected = 0;
            ActivatedScene? candidate = null;

            bool Run(bool failActivation, bool throwWrite) => DayTransitionRunner.TryRun(ticks, true,
                world.Context(time), AuthoredNpcStates,
                (_, _, _, _, _) => candidate = new ActivatedScene(failActivation),
                snapshot =>
                {
                    writes++;
                    if (throwWrite) throw new IOException("gravação interrompida");
                    return store.Save(snapshot);
                },
                _ => scenes.CommitPreparedChange(),
                scene => { if (!scenes.DiscardPendingChange()) scene.Dispose(); },
                _ => rejected++, result => throw new InvalidOperationException(result.Error),
                scenes.PrepareChange);

            Assert.False(Run(failActivation: true, throwWrite: false));
            Assert.Equal(1, candidate!.Disposals);
            Assert.Equal(0, writes);
            Assert.Equal(1, rejected);
            Assert.Throws<IOException>(() => Run(failActivation: false, throwWrite: true));
            Assert.Equal(1, candidate!.Disposals);
            Assert.Equal(1, candidate.Exits);
            Assert.Equal(previous, File.ReadAllBytes(store.FilePath));
            Assert.Same(live, scenes.Current);
            Assert.Equal(2, world.Farming.LastProcessedDay);

            Assert.True(Run(failActivation: false, throwWrite: false));
            Assert.Same(candidate, scenes.Current);
            Assert.Equal(1, live.Disposals);
            Assert.Equal(2, scenes.TransitionCount);
            Assert.Equal(3, GameCalendar.DayIndex(store.Load().Value!.WorldTime.WorldTicks));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void DayTransitionCarriesWalletLedgerIntoPublishedCandidateAndSave()
    {
        var world = new DayTransitionTestWorld();
        string directory = Path.Combine("/tmp/opencode", $"ccchaos-29c-day-wallet-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            var store = new JsonSaveStore<DemoSaveData>(new TestLocation(directory), "save.json", 1);
            long ticks = 2 * GameCalendar.DayLengthTicks + 8 * TimeSpan.TicksPerHour;
            var time = new SimulationClockState(ticks, 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
            Assert.True(store.Save(world.CaptureBaseline(time)).Succeeded);
            EconomyPricing pricing = EconomyTestData.ProductionPricing();
            Wallet wallet = Wallet.Create(pricing);
            Assert.True(wallet.TryApply(-80, "buy", out Wallet? afterBuy));
            Assert.True(afterBuy!.TryApply(25, "sell", out Wallet? afterSell));
            WalletSaveData expected = afterSell!.CaptureState();
            DayTransitionPrepared<WakeScene>? prepared = null;
            string? invalid = null;
            SaveWriteResult? writeFailure = null;

            bool result = DayTransitionRunner.TryRun(ticks, voluntarySleep: true,
                world.Context(time) with { Wallet = expected },
                AuthoredNpcStates, (_, _, _, _, _) => new WakeScene(), store.Save,
                value => prepared = value, _ => { },
                message => invalid = message, value => writeFailure = value);

            Assert.True(result);
            Assert.Null(invalid);
            Assert.Null(writeFailure);
            WalletSaveData candidateWallet = prepared!.Candidate.Wallet!;
            Assert.Equal(expected.Gold, candidateWallet.Gold);
            Assert.Equal(expected.Revision, candidateWallet.Revision);
            Assert.Equal(expected.Entries, candidateWallet.Entries);
            Assert.Equal(445, candidateWallet.Gold);
            Assert.Equal(2, candidateWallet.Revision);

            SaveLoadResult<DemoSaveData> loaded = store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
            Wallet restored = Wallet.Restore(loaded.Value!.Wallet, pricing);
            Assert.Equal(445, restored.Gold);
            Assert.Equal(2, restored.Revision);
            Assert.Equal("buy", restored.Entries[0].Reason);
            Assert.Equal("sell", restored.Entries[1].Reason);
            Assert.Equal(25, restored.Entries[1].Delta);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void DayTransitionSellsShippingBinAndCreditsPaymentExactlyOnceDespiteFailedWrite()
    {
        var world = new DayTransitionTestWorld();
        string directory = Path.Combine("/tmp/opencode", $"ccchaos-29d-shipping-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            var store = new JsonSaveStore<DemoSaveData>(new TestLocation(directory), "save.json", 1);
            long ticks = 2 * GameCalendar.DayLengthTicks + 8 * TimeSpan.TicksPerHour;
            var time = new SimulationClockState(ticks, 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
            Assert.True(store.Save(world.CaptureBaseline(time)).Succeeded);
            string savePath = Path.Combine(directory, "save.json");
            byte[] oldSave = File.ReadAllBytes(savePath);

            EconomyPricing pricing = EconomyTestData.ProductionPricing();
            ItemCatalog catalog = world.Farming.Items;
            Wallet wallet = Wallet.Create(pricing);
            Assert.True(wallet.TryApply(-80, "buy", out Wallet? afterBuy));
            ShippingBin bin = ShippingBin.Create(catalog);
            bin.Append(new ItemStack("cropAProduce", 2, InventoryQuality.ToAttributes(CropQuality.Silver)));
            bin.Append(new ItemStack("wood", 3));
            bin.Append(new ItemStack("cropASeed", 1));
            ShippingBinSaveData binState = bin.Capture();
            WalletSaveData walletState = afterBuy!.CaptureState();
            DayTransitionContext context = world.Context(time) with
            {
                ShippingBin = binState,
                Wallet = walletState,
                Pricing = pricing,
            };

            DayTransitionPrepared<WakeScene>? prepared = null;
            int published = 0;
            int invalid = 0;
            SaveWriteResult? writeFailure = null;
            bool first = DayTransitionRunner.TryRun(ticks, voluntarySleep: true, context,
                AuthoredNpcStates, (_, _, _, _, _) => new WakeScene(),
                _ => new SaveWriteResult(false, "falha simulada de remessa"),
                value => { published++; prepared = value; }, _ => { },
                _ => invalid++, result => writeFailure = result);

            Assert.False(first);
            Assert.Equal(0, published);
            Assert.Equal(0, invalid);
            Assert.Null(prepared);
            Assert.Equal("falha simulada de remessa", writeFailure?.Error);
            Assert.True(oldSave.SequenceEqual(File.ReadAllBytes(savePath)));
            Assert.Equal(420, walletState.Gold);
            Assert.Equal(1, walletState.Revision);
            Assert.Equal(2, binState.Items![0].Quantity);
            Assert.Equal(3, binState.Items![1].Quantity);
            Assert.Equal(1, binState.Items![2].Quantity);
            Assert.Equal(2, bin.Items[0].Quantity);
            Assert.Equal(3, bin.Items[1].Quantity);
            Assert.Equal(1, bin.Items[2].Quantity);

            writeFailure = null;
            bool retry = DayTransitionRunner.TryRun(ticks, voluntarySleep: true, context,
                AuthoredNpcStates, (_, _, _, _, _) => new WakeScene(), store.Save,
                value => { published++; prepared = value; }, _ => { },
                _ => invalid++, result => writeFailure = result);

            Assert.True(retry);
            Assert.Equal(1, published);
            Assert.Equal(0, invalid);
            Assert.Null(writeFailure);
            DemoSaveData candidate = prepared!.Candidate;
            // 420 + 43*2 (prata) + 10*3 (madeira) + 10*1 (semente) = 546.
            Assert.NotNull(candidate.Wallet);
            Assert.Equal(546, candidate.Wallet!.Gold);
            Assert.Equal(2, candidate.Wallet.Revision);
            Assert.Equal("shipping", candidate.Wallet.Entries[^1].Reason);
            Assert.Equal(126, candidate.Wallet.Entries[^1].Delta);
            Assert.Equal(546, candidate.Wallet.Entries[^1].BalanceAfter);
            Assert.NotNull(candidate.ShippingSummary);
            Assert.Equal(3, candidate.ShippingSummary!.Day);
            Assert.Equal(126, candidate.ShippingSummary.TotalGold);
            Assert.Equal(3, candidate.ShippingSummary.Items.Length);
            candidate.ShippingSummary.Validate(pricing, catalog);
            Assert.NotNull(candidate.ShippingBin);
            Assert.Empty(candidate.ShippingBin!.Items!);

            SaveLoadResult<DemoSaveData> loaded = store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
            Wallet restored = Wallet.Restore(loaded.Value!.Wallet, pricing);
            Assert.Equal(546, restored.Gold);
            Assert.Equal(2, restored.Revision);
            Assert.Equal("shipping", restored.Entries[^1].Reason);
            Assert.NotNull(loaded.Value.ShippingSummary);
            loaded.Value.ShippingSummary!.Validate(pricing, catalog);
            ShippingBin restoredBin = ShippingBin.Restore(loaded.Value.ShippingBin, catalog, pricing);
            Assert.True(restoredBin.IsEmpty);

            // A manhã seguinte com a caixa já esvaziada e a carteira paga não credita de novo.
            var nextWorld = new DayTransitionTestWorld();
            Assert.True(store.Save(nextWorld.CaptureBaseline(time)).Succeeded);
            DayTransitionPrepared<WakeScene>? nextPrepared = null;
            DayTransitionContext nextContext = nextWorld.Context(time) with
            {
                ShippingBin = candidate.ShippingBin,
                Wallet = candidate.Wallet,
                Pricing = pricing,
            };
            bool next = DayTransitionRunner.TryRun(ticks, voluntarySleep: true, nextContext,
                AuthoredNpcStates, (_, _, _, _, _) => new WakeScene(), store.Save,
                value => nextPrepared = value, _ => { }, _ => { }, _ => { });

            Assert.True(next);
            Assert.Equal(546, nextPrepared!.Candidate.Wallet!.Gold);
            Assert.Equal(2, nextPrepared.Candidate.Wallet.Revision);
            Assert.Equal(candidate.Wallet.Entries, nextPrepared.Candidate.Wallet.Entries);
            Assert.Null(nextPrepared.Candidate.ShippingSummary);
            Assert.Empty(nextPrepared.Candidate.ShippingBin!.Items!);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void ShippingBinTransitionWithoutPricingIsRejectedBeforeWriteOrPublish()
    {
        var world = new DayTransitionTestWorld();
        string directory = Path.Combine("/tmp/opencode", $"ccchaos-29d-shipping-invalid-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            var store = new JsonSaveStore<DemoSaveData>(new TestLocation(directory), "save.json", 1);
            long ticks = 2 * GameCalendar.DayLengthTicks + 8 * TimeSpan.TicksPerHour;
            var time = new SimulationClockState(ticks, 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
            Assert.True(store.Save(world.CaptureBaseline(time)).Succeeded);
            string savePath = Path.Combine(directory, "save.json");
            byte[] oldSave = File.ReadAllBytes(savePath);
            ShippingBin bin = ShippingBin.Create(world.Farming.Items);
            bin.Append(new ItemStack("wood", 2));
            int writes = 0;
            int published = 0;
            int invalid = 0;

            bool result = DayTransitionRunner.TryRun(ticks, voluntarySleep: true,
                world.Context(time) with { ShippingBin = bin.Capture() },
                AuthoredNpcStates, (_, _, _, _, _) => new WakeScene(),
                _ => { writes++; return new SaveWriteResult(true); },
                _ => published++, _ => { }, _ => invalid++, _ => { });

            Assert.False(result);
            Assert.Equal(0, writes);
            Assert.Equal(0, published);
            Assert.Equal(1, invalid);
            Assert.True(oldSave.SequenceEqual(File.ReadAllBytes(savePath)));
            Assert.Equal(2, bin.Items[0].Quantity);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private sealed class ActivatedScene(bool failActivation) : IScene
    {
        public int Exits { get; private set; }
        public int Disposals { get; private set; }
        public void Enter()
        {
            if (failActivation) throw new InvalidOperationException("ativação interrompida");
        }
        public void Update(TimeSpan elapsed) { }
        public void Draw() { }
        public void Exit() => Exits++;
        public void Dispose() => Disposals++;
    }

    [Fact]
    public void EnergyCollapseBeforeTwoAmUsesTheCanonicalTransitionAndClearsExhaustion()
    {
        var world = new DayTransitionTestWorld();
        long ticks = 2 * GameCalendar.DayLengthTicks + 10 * TimeSpan.TicksPerHour;
        var time = new SimulationClockState(ticks, 0,
            DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
        DayTransitionPrepared<WakeScene>? prepared = null;
        int published = 0;

        bool result = DayTransitionRunner.TryRun(ticks, voluntarySleep: false,
            world.Context(time) with
            {
                PlayerEnergy = 200f,
                PlayerMaximumEnergy = 270f,
                PlayerExhausted = true,
            },
            AuthoredNpcStates, (_, _, _, _, _) => new WakeScene(),
            _ => new SaveWriteResult(true),
            value => { published++; prepared = value; }, _ => { }, _ => { }, _ => { },
            prepareActivation: null, energyCollapse: true);

        Assert.True(result);
        Assert.Equal(1, published);
        Assert.Equal(135f, prepared!.Candidate.SavedPlayerEnergy, 3);
        Assert.False(prepared.Candidate.SavedPlayerExhausted);
        Assert.Equal(3, prepared.Candidate.WorldTime.WorldTicks / GameCalendar.DayLengthTicks);
    }

    [Fact]
    public void EnergyCollapseAtTwoAmUsesTheTimeCollapseAndStillWakesNextMorning()
    {
        var world = new DayTransitionTestWorld();
        long ticks = 2 * GameCalendar.DayLengthTicks + GameCalendar.PlayableTicks;
        var time = new SimulationClockState(ticks, 0,
            DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
        DayTransitionPrepared<WakeScene>? prepared = null;
        int published = 0;
        const float collapsedEnergy = -15f;

        bool result = DayTransitionRunner.TryRun(ticks, voluntarySleep: false,
            world.Context(time) with
            {
                PlayerEnergy = collapsedEnergy,
                PlayerMaximumEnergy = 270f,
                PlayerExhausted = true,
            },
            AuthoredNpcStates, (_, _, _, _, _) => new WakeScene(),
            _ => new SaveWriteResult(true),
            value => { published++; prepared = value; }, _ => { }, _ => { }, _ => { },
            prepareActivation: null, energyCollapse: true);

        Assert.True(result);
        Assert.Equal(1, published);
        Assert.Equal(3 * GameCalendar.DayLengthTicks, prepared!.Candidate.WorldTime.WorldTicks);
        (int hour, int minute) = GameCalendar.DisplayTime(prepared.Candidate.WorldTime.WorldTicks);
        Assert.Equal(6, hour);
        Assert.Equal(0, minute);
        Assert.Equal(PlayerEnergyState.CalculateWakeEnergy(collapsedEnergy, 270f, true, ticks),
            prepared.Candidate.SavedPlayerEnergy, 3);
        Assert.True(prepared.Candidate.SavedPlayerEnergy > 0);
        Assert.False(prepared.Candidate.SavedPlayerExhausted);
    }

    [Theory]
    [InlineData(-15f)]
    [InlineData(-16.5f)]
    public void EnergyCollapseAtOrBelowThresholdPublishesWakeAndPendingShippingSummary(float collapsedEnergy)
    {
        var world = new DayTransitionTestWorld();
        long ticks = 2 * GameCalendar.DayLengthTicks + 10 * TimeSpan.TicksPerHour;
        var time = new SimulationClockState(ticks, 0,
            DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
        EconomyPricing pricing = EconomyTestData.ProductionPricing();
        ItemCatalog catalog = world.Farming.Items;
        Wallet wallet = Wallet.Create(pricing);
        ShippingBin bin = ShippingBin.Create(catalog);
        bin.Append(new ItemStack("cropAProduce", 2, InventoryQuality.ToAttributes(CropQuality.Silver)));
        bin.Append(new ItemStack("wood", 3));
        bin.Append(new ItemStack("cropASeed", 1));
        DayTransitionPrepared<WakeScene>? prepared = null;
        int published = 0;
        int invalid = 0;

        bool result = DayTransitionRunner.TryRun(ticks, voluntarySleep: false,
            world.Context(time) with
            {
                PlayerEnergy = collapsedEnergy,
                PlayerMaximumEnergy = 270f,
                PlayerExhausted = true,
                ShippingBin = bin.Capture(),
                Wallet = wallet.CaptureState(),
                Pricing = pricing,
            },
            AuthoredNpcStates, (_, _, _, _, _) => new WakeScene(),
            _ => new SaveWriteResult(true),
            value => { published++; prepared = value; }, _ => { },
            _ => invalid++, _ => { }, prepareActivation: null, energyCollapse: true);

        Assert.True(result);
        Assert.Equal(1, published);
        Assert.Equal(0, invalid);
        DemoSaveData candidate = prepared!.Candidate;
        Assert.Equal(3 * GameCalendar.DayLengthTicks, candidate.WorldTime.WorldTicks);
        Assert.Equal(PlayerEnergyState.CalculateWakeEnergy(collapsedEnergy, 270f, true, ticks),
            candidate.SavedPlayerEnergy, 3);
        Assert.True(candidate.SavedPlayerEnergy > 0);
        Assert.False(candidate.SavedPlayerExhausted);
        Assert.NotNull(candidate.Wallet);
        Assert.Equal(626, candidate.Wallet!.Gold);
        Assert.Equal(1, candidate.Wallet.Revision);
        Assert.Equal("shipping", candidate.Wallet.Entries[^1].Reason);
        Assert.Equal(126, candidate.Wallet.Entries[^1].Delta);
        Assert.NotNull(candidate.ShippingBin);
        Assert.Empty(candidate.ShippingBin!.Items!);
        Assert.NotNull(candidate.ShippingSummary);
        Assert.Equal(prepared.Plan.FarmingDay, candidate.ShippingSummary!.Day);
        Assert.Equal(126, candidate.ShippingSummary.TotalGold);
        Assert.True(candidate.ShippingSummary.IsPendingPresentation);
        candidate.ShippingSummary.Validate(pricing, catalog);
    }

    /// <summary>Roster mínimo válido: cada NPC da área de despertar na posição autoral.</summary>
    private static DemoNpc.State[] AuthoredNpcStates(MapAssets.Definition wakeMap, long _) =>
        wakeMap.Npcs.Select(npc => new DemoNpc.State(
            new EntityState(npc.Id, npc.Position.X, npc.Position.Y), 0)
        {
            AreaId = wakeMap.Id,
        }).ToArray();

    private sealed class WakeScene;

    private sealed record TestLocation(string DirectoryPath) : IStorageLocation;
}
