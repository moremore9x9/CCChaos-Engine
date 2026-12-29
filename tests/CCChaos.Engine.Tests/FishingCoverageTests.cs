using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CCChaos.Engine.Containers;
using CCChaos.Engine.Input;
using CCChaos.Engine.Maps;
using CCChaos.Engine.Persistence;
using CCChaos.Engine.Simulation;
using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using CCChaos.Game.Fishing;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Cobertura complementar dos requisitos da Fase 30: janelas/profundidades, perfis e
/// timestep do minijogo, equipamento, qualidade/registros, tesouro, covos, pendências,
/// economia com qualidade e persistência/regressão. Não instancia MonoGame/GraphicsDevice.
/// </summary>
public sealed class FishingCoverageTests
{
    private static readonly ItemCatalog Items = FishingTestData.Items;

    [Fact]
    public void TimeWindowAndDepthBoundariesAreStrict()
    {
        FishingCatalog catalog = FishingTestData.Catalog();
        FishingSpeciesDefinition bass = catalog.Species.Single(entry => entry.ItemId == "bass");
        Assert.False(bass.MatchesTime(359));
        Assert.True(bass.MatchesTime(360));
        Assert.True(bass.MatchesTime(1139));
        Assert.False(bass.MatchesTime(1140));

        var window = new FishingTimeWindow(0, 1560);
        Assert.True(window.Contains(0));
        Assert.True(window.Contains(1559));
        Assert.False(window.Contains(-1));
        Assert.False(window.Contains(1560));

        Assert.Throws<JsonException>(() => FishingTestData.Catalog(doc =>
        {
            JsonNode bassNode = doc["species"]!.AsArray()
                .First(node => (string?)node!["itemId"] == "bass")!;
            bassNode["time"] = new JsonObject { ["startMinute"] = 900, ["endMinute"] = 800 };
        }));
        Assert.Throws<JsonException>(() => FishingTestData.Catalog(doc =>
        {
            JsonNode bassNode = doc["species"]!.AsArray()
                .First(node => (string?)node!["itemId"] == "bass")!;
            bassNode["time"] = new JsonObject { ["startMinute"] = -1, ["endMinute"] = 100 };
        }));
        Assert.Throws<JsonException>(() => FishingTestData.Catalog(doc =>
        {
            JsonNode bassNode = doc["species"]!.AsArray()
                .First(node => (string?)node!["itemId"] == "bass")!;
            bassNode["time"] = new JsonObject { ["startMinute"] = 0, ["endMinute"] = 1561 };
        }));

        FishingSpeciesDefinition sturgeon = catalog.Species.Single(entry => entry.ItemId == "sturgeon");
        Assert.False(sturgeon.MatchesDepth(3));
        Assert.True(sturgeon.MatchesDepth(4));
        Assert.True(sturgeon.MatchesDepth(30)); // maxDepth 0 significa sem limite superior.
        FishingSpeciesDefinition carp = catalog.Species.Single(entry => entry.ItemId == "carp");
        Assert.False(carp.MatchesDepth(0));
        Assert.True(carp.MatchesDepth(1));
        Assert.True(carp.MatchesDepth(50));
    }

    [Fact]
    public void WaterResolverValidatesShallowCrabPotCellsAndBlockers()
    {
        FishingCatalog catalog = FishingTestData.Catalog();
        FishingWaterResolver resolver = FishingTestData.Resolver(catalog);
        Assert.True(resolver.CanPlaceCrabPot("farm", 15, 49));
        Assert.True(resolver.CanPlaceCrabPot("farm", 83, 44));
        Assert.False(resolver.CanPlaceCrabPot("farm", 15, 60)); // profundo demais
        Assert.False(resolver.CanPlaceCrabPot("farm", 83, 49)); // profundo demais
        Assert.False(resolver.CanPlaceCrabPot("farm", 0, 0));
        Assert.False(resolver.CanPlaceCrabPot("farm", -1, 49));
        Assert.False(resolver.CanPlaceCrabPot("farm", 999, 49));
        Assert.False(resolver.CanPlaceCrabPot("unknown", 15, 49));
        Assert.False(resolver.CanPlaceCrabPot("farm", 15, 49, (x, y) => x == 15 && y == 49));
    }

    [Fact]
    public void MinigameProfilesHoldReleaseAndTimestepStayDeterministic()
    {
        FishingCatalog catalog = FishingTestData.Catalog();
        FishingSpeciesDefinition carp = catalog.Species.Single(entry => entry.ItemId == "carp");

        // O alvo inicial vem da dificuldade e ambos começam no fundo, como no Stardew.
        FishingBehaviorDefinition sink = catalog.GetBehavior(FishingBehavior.Sink);
        FishingBehaviorDefinition rise = catalog.GetBehavior(FishingBehavior.Rise);
        var sinkGame = new FishingMinigame(77, catalog.Minigame, carp, 0, 1, sink);
        var riseGame = new FishingMinigame(77, catalog.Minigame, carp, 0, 1, rise);
        Assert.Equal(0.9, sinkGame.FishTargetY, 6);
        Assert.Equal(1 - sinkGame.BarSize / 2, sinkGame.BarY, 6);
        Assert.Equal(0.95, sinkGame.FishY, 6);
        for (int step = 0; step < 80; step++)
        {
            sinkGame.Step(false);
            riseGame.Step(false);
        }
        Assert.True(sinkGame.FishY > riseGame.FishY,
            "Perfil sink deve favorecer a região inferior (Y maior) e rise a superior (Y menor).");

        // Os cinco perfis data-driven produzem movimentos distintos para a mesma seed.
        var profilePositions = new HashSet<double>();
        foreach (FishingBehavior behavior in Enum.GetValues<FishingBehavior>())
        {
            var game = new FishingMinigame(12345, catalog.Minigame, carp, 0, 1,
                catalog.GetBehavior(behavior));
            for (int step = 0; step < 80; step++) game.Step(false);
            profilePositions.Add(Math.Round(game.FishY, 6));
        }
        Assert.True(profilePositions.Count >= 2,
            "Os perfis devem produzir movimentos distintos; posições idênticas indicam perfil ignorado.");

        // Segurar sobe a barra (Y menor) e soltar desce (Y maior).
        var held = new FishingMinigame(99, catalog.Minigame, carp, 0, 1);
        double start = held.BarY;
        for (int step = 0; step < 12; step++) held.Step(true);
        Assert.True(held.BarY < start);
        double top = held.BarY;
        for (int step = 0; step < 60; step++) held.Step(false);
        Assert.True(held.BarY > top);

        // Mesmo tempo lógico e mesma entrada constante: um update de 48 ms equivale a três de 16 ms.
        var coarseTracker = new HoldInputTracker<DemoAction>();
        var fineTracker = new HoldInputTracker<DemoAction>();
        var coarse = new FishingMinigame(555, catalog.Minigame, carp, 0.02, 0.8);
        var fine = new FishingMinigame(555, catalog.Minigame, carp, 0.02, 0.8);
        coarseTracker.Update(DemoAction.UseTool, TimeSpan.FromMilliseconds(48), true);
        coarse.Update(TimeSpan.FromMilliseconds(48), coarseTracker);
        for (int frame = 0; frame < 3; frame++)
        {
            fineTracker.Update(DemoAction.UseTool, TimeSpan.FromMilliseconds(16), true);
            fine.Update(TimeSpan.FromMilliseconds(16), fineTracker);
        }
        Assert.Equal(3, coarse.Steps);
        Assert.Equal(coarse.Steps, fine.Steps);
        Assert.Equal(coarse.BarY, fine.BarY);
        Assert.Equal(coarse.FishY, fine.FishY);
        Assert.Equal(coarse.FishTargetY, fine.FishTargetY);
        Assert.Equal(coarse.Progress, fine.Progress);
        Assert.Equal(coarse.Result, fine.Result);
    }

    [Fact]
    public void MinigameDiscardsTreasureWhenTimedOutOrEscaped()
    {
        FishingCatalog EscapeCatalog() => FishingTestData.Catalog(doc =>
        {
            JsonObject minigame = doc["minigame"]!.AsObject();
            minigame["timeoutSeconds"] = 10;
            minigame["baseGainPerSecond"] = 0.01;
            minigame["baseLossPerSecond"] = 0.05;
            minigame["treasureChance"] = 0.9;
            minigame["treasureHoldSeconds"] = 0.05;
            minigame["treasureWindowSeconds"] = 9.5;
        });
        FishingCatalog TimeoutCatalog() => FishingTestData.Catalog(doc =>
        {
            JsonObject minigame = doc["minigame"]!.AsObject();
            minigame["timeoutSeconds"] = 10;
            minigame["baseGainPerSecond"] = 0.01;
            minigame["baseLossPerSecond"] = 0.01;
            minigame["treasureChance"] = 0.9;
            minigame["treasureHoldSeconds"] = 0.05;
            minigame["treasureWindowSeconds"] = 9.5;
        });

        FishingMinigame FindTreasureGame(FishingCatalog catalog)
        {
            FishingSpeciesDefinition species = catalog.Species.Single(entry => entry.ItemId == "carp");
            for (ulong seed = 1; seed <= 500; seed++)
            {
                var candidate = new FishingMinigame(seed, catalog.Minigame, species, 0, 1);
                if (candidate.TreasureScheduled) return candidate;
            }
            throw new InvalidOperationException("Nenhuma seed encontrou tesouro no cenário de teste.");
        }

        // Fuga depois de coletar: o item não pode permanecer no resultado de uma captura falha.
        FishingMinigame escaped = FindTreasureGame(EscapeCatalog());
        while (!escaped.TreasureCollected && !escaped.IsFinished)
        {
            double error = escaped.BarY - escaped.TreasureY;
            bool held = error + escaped.BarVelocity * 0.12 > 0;
            escaped.Step(held);
        }
        Assert.True(escaped.TreasureCollected);
        int guard = 0;
        while (!escaped.IsFinished && guard++ < 1000)
        {
            double away = escaped.FishY < 0.5 ? 0.95 : 0.05;
            bool held = escaped.BarY - away + escaped.BarVelocity * 0.12 > 0;
            escaped.Step(held);
        }
        Assert.True(escaped.IsFinished);
        Assert.False(escaped.Captured);
        Assert.False(escaped.Result.Captured);
        Assert.False(escaped.Result.TreasureCollected);
        Assert.False(escaped.TreasurePresent);

        // Timeout com progresso quase parado: depois de coletar, só deixa o tempo expirar.
        FishingMinigame timedOut = FindTreasureGame(TimeoutCatalog());
        while (!timedOut.TreasureCollected && !timedOut.IsFinished)
        {
            double error = timedOut.BarY - timedOut.TreasureY;
            bool held = error + timedOut.BarVelocity * 0.12 > 0;
            timedOut.Step(held);
        }
        Assert.True(timedOut.TreasureCollected);
        guard = 0;
        while (!timedOut.IsFinished && guard++ < 2000) timedOut.Step(false);
        Assert.True(timedOut.IsFinished);
        Assert.True(timedOut.TimedOut);
        Assert.False(timedOut.Captured);
        Assert.False(timedOut.Result.TreasureCollected);
        Assert.False(timedOut.TreasurePresent);
    }

    [Fact]
    public void EquipmentTiersAttachDetachPersistAndConsumeAtomically()
    {
        FishingCatalog catalog = FishingTestData.Catalog();
        Assert.True(catalog.TryGetRod("bambooRod", out FishingRodDefinition? bamboo));
        Assert.True(catalog.TryGetRod("fiberglassRod", out FishingRodDefinition? fiberglass));
        Assert.True(catalog.TryGetRod("carbonRod", out FishingRodDefinition? carbon));
        Assert.False(bamboo!.AllowsBait);
        Assert.Equal(0, bamboo.TackleSlots);
        Assert.True(fiberglass!.AllowsBait);
        Assert.Equal(0, fiberglass.TackleSlots);
        Assert.True(carbon!.AllowsBait);
        Assert.True(carbon.TackleSlots >= 1);
        Assert.True(carbon.Reach > fiberglass.Reach && fiberglass.Reach > bamboo.Reach);

        Assert.True(catalog.TryGetBait("bait", out FishingBaitDefinition? commonBait));
        Assert.True(catalog.TryGetBait("lureBait", out FishingBaitDefinition? lure));
        Assert.True(catalog.TryGetBait("treasureBait", out FishingBaitDefinition? treasureBait));
        Assert.Empty(commonBait!.BoostSpecies);
        Assert.True(lure!.BoostSpecies.Length > 0 && lure.BoostWeightMultiplier > 1);
        Assert.True(treasureBait!.TreasureChanceBonus > 0);

        FishingState state = FishingState.CreateEmpty();
        Assert.False(state.TryAttachBait("bait", catalog));
        Assert.False(state.TryAttachTackle("bobber", catalog));
        Assert.True(state.TryEquipRod("bambooRod", catalog));
        Assert.False(state.TryAttachBait("bait", catalog));
        Assert.False(state.TryAttachTackle("bobber", catalog));
        Assert.True(state.TryEquipRod("fiberglassRod", catalog));
        Assert.True(state.TryAttachBait("lureBait", catalog));
        Assert.False(state.TryAttachTackle("spinnerTackle", catalog));
        Assert.True(state.DetachBait());
        Assert.False(state.DetachBait());
        Assert.True(state.TryEquipRod("carbonRod", catalog));
        Assert.True(state.TryAttachBait("treasureBait", catalog));
        Assert.True(state.TryAttachTackle("bobber", catalog));
        Assert.True(state.TryAttachTackle("spinnerTackle", catalog)); // troca o acessório
        Assert.Equal("spinnerTackle", state.AttachedTackleItemId);

        // Trocar para vara sem suporte desacopla apenas o que é incompatível.
        Assert.True(state.TryEquipRod("fiberglassRod", catalog));
        Assert.Equal("treasureBait", state.AttachedBaitItemId);
        Assert.Null(state.AttachedTackleItemId);
        Assert.True(state.TryEquipRod("bambooRod", catalog));
        Assert.Null(state.AttachedBaitItemId);
        Assert.True(state.TryEquipRod("carbonRod", catalog));
        Assert.True(state.TryAttachBait("lureBait", catalog));
        Assert.True(state.TryAttachTackle("bobber", catalog));

        state.CommitNextEncounter();
        state.RecordAttempt();
        state.RecordEscape();
        FishingSaveData captured = state.Capture();
        FishingState restored = FishingState.Restore(captured, catalog, FishingTestData.Resolver(catalog), Items);
        Assert.Equal("carbonRod", restored.EquippedRodItemId);
        Assert.Equal("lureBait", restored.AttachedBaitItemId);
        Assert.Equal("bobber", restored.AttachedTackleItemId);
        Assert.Equal(state.EncounterCounter, restored.EncounterCounter);
        Assert.Equal(1, restored.Attempts);
        Assert.Equal(1, restored.Escapes);

        FishingSaveData Empty() => new() { Records = [], CrabPots = [] };
        Assert.Throws<InvalidDataException>(() => FishingState.Restore(Empty() with
            { EquippedRodId = "bambooRod", AttachedBaitItemId = "bait" },
            catalog, FishingTestData.Resolver(catalog), Items));
        Assert.Throws<InvalidDataException>(() => FishingState.Restore(Empty() with
            { EquippedRodId = "fiberglassRod", AttachedTackleItemId = "bobber" },
            catalog, FishingTestData.Resolver(catalog), Items));
        Assert.Throws<InvalidDataException>(() => FishingState.Restore(Empty() with
            { AttachedBaitItemId = "bait" },
            catalog, FishingTestData.Resolver(catalog), Items));

        // Consumo exato de uma isca e ausência de mutação em falha.
        var inventory = Inventory.CreateStarting(Items);
        Assert.Equal(2, inventory.Add("bait", 2, Items));
        Assert.True(FishingTransaction.TryConsume(inventory, Items, "bait", 1));
        Assert.Equal(1, inventory.Count("bait"));
        long revision = inventory.Revision;
        Assert.False(FishingTransaction.TryConsume(inventory, Items, "bait", 2));
        Assert.False(FishingTransaction.TryConsume(inventory, Items, "missing", 1));
        Assert.Equal(revision, inventory.Revision);
        Assert.Equal(1, inventory.Count("bait"));

        // As iscas e varas estão acessíveis na loja inicial com 500g, sem DevTools.
        var shopInventory = Inventory.CreateStarting(Items);
        EconomyPricing pricing = EconomyTestData.ProductionPricing();
        CommerceCatalog commerce = CommerceTestData.ProductionCatalog(pricing, Items);
        Wallet wallet = Wallet.Create(pricing);
        CommerceState commerceState = CommerceState.Create(commerce, 0);
        long ticks = CommerceTestData.DayTicks(0, 10);
        CommerceResult rod = CommerceService.TryBuy(commerce, Items, pricing, "farm.store",
            "bambooRod", 1, ticks, shopInventory, wallet, commerceState,
            out Wallet? walletAfterRod, out CommerceState? stateAfterRod);
        Assert.True(rod.Succeeded, rod.Failure.ToString());
        Assert.Equal(pricing.GetBuyPrice("bambooRod"), rod.TotalPrice);
        Assert.Equal(120, rod.TotalPrice); // base 60 com buyPricePercent 200.
        Assert.Equal(380, walletAfterRod!.Gold);
        commerceState = stateAfterRod!;
        wallet = walletAfterRod;
        CommerceResult baitBuy = CommerceService.TryBuy(commerce, Items, pricing, "farm.store",
            "bait", 2, ticks, shopInventory, wallet, commerceState,
            out Wallet? walletAfterBait, out CommerceState? stateAfterBait);
        Assert.True(baitBuy.Succeeded, baitBuy.Failure.ToString());
        Assert.Equal(24, baitBuy.TotalPrice); // 2 x 12
        Assert.Equal(356, walletAfterBait!.Gold);
        Assert.Equal(2, shopInventory.Count("bait"));
        Assert.Equal(1, shopInventory.Count("bambooRod"));
        CommerceResult expensive = CommerceService.TryBuy(commerce, Items, pricing, "farm.store",
            "carbonRod", 1, ticks, shopInventory, walletAfterBait, stateAfterBait!,
            out _, out _);
        Assert.Equal(CommerceFailure.InsufficientGold, expensive.Failure);
        Assert.Equal(356, walletAfterBait.Gold);
    }

    [Fact]
    public void CatchRecordsTrackMetadataAndSurviveSaleOrDiscard()
    {
        FishingCatalog catalog = FishingTestData.Catalog();
        FishingState state = FishingState.CreateEmpty();
        FishingCatchUpdate first = state.RecordCatch("carp", 28, CropQuality.Normal,
            "farm.lake", 3, FishingCatchMethod.Rod);
        Assert.True(first.FirstCatch && first.NewSizeRecord && first.NewQualityRecord);
        FishingCatchUpdate second = state.RecordCatch("carp", 40, CropQuality.Silver,
            "farm.eastPond", 5, FishingCatchMethod.CrabPot);
        Assert.False(second.FirstCatch);
        Assert.True(second.NewSizeRecord);
        Assert.True(second.NewQualityRecord);
        FishingCatchRecord record = state.Records["carp"];
        Assert.Equal(2, record.CaughtCount);
        Assert.Equal(3, record.FirstCaughtDay);
        Assert.Equal(5, record.LastCaughtDay);
        Assert.Equal("farm.lake", record.FirstRegionId);
        Assert.Equal("farm.eastPond", record.BestRegionId);
        Assert.Equal(FishingCatchMethod.Rod, record.FirstMethod);
        Assert.Equal(FishingCatchMethod.CrabPot, record.BestMethod);

        // Tamanho menor com qualidade melhor atualiza o "melhor" registro e seus metadados.
        FishingCatchUpdate qualityRecord = state.RecordCatch("carp", 30, CropQuality.Gold,
            "farm.lake", 6, FishingCatchMethod.Rod);
        Assert.False(qualityRecord.NewSizeRecord);
        Assert.True(qualityRecord.NewQualityRecord);
        record = state.Records["carp"];
        Assert.Equal(40, record.LargestSizeCm);
        Assert.Equal(CropQuality.Gold, record.BestQuality);
        Assert.Equal("farm.lake", record.BestRegionId);
        Assert.Equal(FishingCatchMethod.Rod, record.BestMethod);
        Assert.Equal(3, record.CaughtCount);
        Assert.True(state.RecordCatch("carp", 41.1, CropQuality.Normal,
            "farm.eastPond", 8, FishingCatchMethod.CrabPot).NewSizeRecord);
        Assert.Equal(41.1, state.Records["carp"].LargestSizeCm);
        Assert.ThrowsAny<ArgumentException>(() => state.RecordCatch("", 10, CropQuality.Normal));
        Assert.Throws<ArgumentOutOfRangeException>(() => state.RecordCatch("carp", -1, CropQuality.Normal));
        Assert.Throws<ArgumentOutOfRangeException>(() => state.RecordCatch("carp", 10,
            CropQuality.Normal, "farm.lake", -1, FishingCatchMethod.Rod));
        Assert.Throws<ArgumentOutOfRangeException>(() => state.RecordCatch("carp", 10,
            CropQuality.Normal, "farm.lake", 0, (FishingCatchMethod)99));

        // Vender/descartar o item não apaga a coleção; o registro é separado do inventário.
        var inventory = Inventory.CreateStarting(Items);
        Assert.True(FishingTransaction.TryGrant(inventory, Items,
            [new FishingGrant("carp", 1, CropQuality.Gold)]));
        EconomyPricing pricing = EconomyTestData.ProductionPricing();
        CommerceCatalog commerce = CommerceTestData.ProductionCatalog(pricing, Items);
        Wallet wallet = Wallet.Create(pricing);
        CommerceState commerceState = CommerceState.Create(commerce, 0);
        CommerceResult sale = CommerceService.TrySell(commerce, Items, pricing, "farm.buyer",
            "carp", 1, CropQuality.Gold, CommerceTestData.DayTicks(0, 12), inventory, wallet,
            commerceState, out _, out _);
        Assert.True(sale.Succeeded, sale.Failure.ToString());
        Assert.Equal(0, inventory.Count("carp"));
        Assert.Equal(4, state.Records["carp"].CaughtCount);
        Assert.True(state.Records.ContainsKey("carp"));
        Assert.False(inventory.Remove("carp", 1, Items)); // já vendido: descarte não recria nem apaga o registro.
    }

    [Fact]
    public void PendingCatchesAreBoundedAndProtectFullInventoryTransactions()
    {
        FishingCatalog catalog = FishingTestData.Catalog();
        FishingState state = FishingState.CreateEmpty();
        state.RecordCatch("carp", 30, CropQuality.Gold, "farm.lake", 1, FishingCatchMethod.Rod);
        for (int index = 0; index < FishingState.MaximumPendingCatches; index++)
        {
            Assert.True(state.AddPendingCatch(new FishingPendingCatch(
                index % 2 == 0 ? "carp" : "bass", 30 + index, CropQuality.Silver,
                index % 2 == 0, "farm.lake", index, FishingCatchMethod.Rod,
                index == 0 ? "sunkenChest" : null)));
        }
        Assert.False(state.AddPendingCatch(new FishingPendingCatch(
            "salmon", 50, CropQuality.Normal, false, "farm.lake", 9, FishingCatchMethod.Rod, null)));
        Assert.False(state.RemovePendingCatchAt(-1));
        Assert.False(state.RemovePendingCatchAt(FishingState.MaximumPendingCatches));
        Assert.True(state.RemovePendingCatchAt(0));
        Assert.True(state.AddPendingCatch(new FishingPendingCatch(
            "salmon", 50, CropQuality.Normal, true, "farm.lake", 9, FishingCatchMethod.Rod, "ancientCoin")));
        Assert.Equal(FishingState.MaximumPendingCatches, state.PendingCatches.Count);

        FishingSaveData captured = state.Capture();
        FishingState restored = FishingState.Restore(captured, catalog,
            FishingTestData.Resolver(catalog), Items);
        Assert.Equal(FishingState.MaximumPendingCatches, restored.PendingCatches.Count);
        Assert.Equal(captured.PendingCatches!.Length, restored.Capture().PendingCatches!.Length);
        Assert.Equal(captured.PendingCatches[^1].SpeciesItemId, restored.PendingCatches[^1].SpeciesItemId);
        Assert.Equal(captured.PendingCatches[^1].TreasureItemId, restored.PendingCatches[^1].TreasureItemId);
        Assert.Single(restored.Records);
        Assert.Equal(1, restored.Records["carp"].CaughtCount);

        // Inventário cheio: CanGrant/TryGrant negam sem mutar; o covo/pendência continuam prontos.
        var slots = new InventorySlotSaveData[Inventory.SlotCount];
        ItemDefinition wood = Items.Items.First(item => !item.UsesSingleSlot);
        for (int index = 0; index < slots.Length; index++)
            slots[index] = new InventorySlotSaveData { ItemId = wood.Id, Quantity = wood.MaxStack };
        Inventory full = Inventory.Restore(new InventorySaveData { Slots = slots }, Items);
        long revision = full.Revision;
        Assert.False(FishingTransaction.CanGrant(full, Items,
            [new FishingGrant("salmon", 1, CropQuality.Normal), new FishingGrant("ancientCoin", 1)]));
        Assert.False(FishingTransaction.TryGrant(full, Items,
            [new FishingGrant("salmon", 1, CropQuality.Normal), new FishingGrant("ancientCoin", 1)]));
        Assert.Equal(revision, full.Revision);
        Assert.Equal(0, full.Count("salmon"));
        Assert.Equal(FishingState.MaximumPendingCatches, restored.PendingCatches.Count);

        // Liberar um slot permite a entrega atômica dos dois itens pendentes.
        Assert.True(FishingTransaction.TryConsume(full, Items, wood.Id, wood.MaxStack * 2));
        Assert.True(FishingTransaction.TryGrant(full, Items,
            [new FishingGrant("salmon", 1, CropQuality.Normal), new FishingGrant("ancientCoin", 1)]));
        Assert.Equal(1, full.Count("salmon"));
        Assert.Equal(1, full.Count("ancientCoin"));
    }

    [Fact]
    public void CrabPotStatesRoundTripRemoveAndKeepPendingUntilGrantSucceeds()
    {
        FishingCatalog catalog = FishingTestData.Catalog();
        FishingWaterResolver resolver = FishingTestData.Resolver(catalog);
        TileMap farm = FishingTestData.FarmMap();
        var shallow = new List<(int X, int Y, string Region, int Depth)>();
        for (int y = 0; y < farm.Height && shallow.Count < 3; y++)
        for (int x = 0; x < farm.Width && shallow.Count < 3; x++)
        {
            if (!resolver.IsWater("farm", x, y) || resolver.Depth("farm", x, y) != 1) continue;
            if (!resolver.TryResolve("farm", x, y, out FishingWaterTarget target)) continue;
            shallow.Add((x, y, target.RegionId, target.Depth));
        }
        Assert.Equal(3, shallow.Count);

        FishingState state = FishingState.CreateEmpty();
        Assert.True(state.TryAddCrabPot("farm", shallow[0].X, shallow[0].Y,
            shallow[0].Region, shallow[0].Depth, out CrabPotState? emptyPot));
        int emptyId = emptyPot!.Id;
        Assert.True(state.TryAddCrabPot("farm", shallow[1].X, shallow[1].Y,
            shallow[1].Region, shallow[1].Depth, out _));
        Assert.True(state.TryAddCrabPot("farm", shallow[2].X, shallow[2].Y,
            shallow[2].Region, shallow[2].Depth, out _));
        FishingState? readyState = null;
        string readyLoot = string.Empty;
        CropQuality readyQuality = CropQuality.Normal;
        double readySize = 0;
        long readyDay = 0;
        for (long day = 1; day <= 200 && readyState is null; day++)
        {
            if (state.FindPot("farm", shallow[2].X, shallow[2].Y)!.Phase == CrabPotPhase.Empty)
                Assert.True(state.TryBaitCrabPot("farm", shallow[2].X, shallow[2].Y, "treasureBait", catalog));
            FishingState next = state.AdvanceDay(catalog, day, 0, WeatherKind.Sunny);
            CrabPotState candidate = next.FindPot("farm", shallow[2].X, shallow[2].Y)!;
            if (candidate.Phase == CrabPotPhase.Ready)
            {
                readyState = next;
                readyLoot = candidate.PendingItemId!;
                readyQuality = candidate.PendingQuality;
                readySize = candidate.PendingSizeCm;
                readyDay = day;
                break;
            }
            state = next;
        }
        Assert.NotNull(readyState);
        Assert.True(readyQuality is >= CropQuality.Normal and <= CropQuality.Iridium);
        if (catalog.TryGetSpecies(readyLoot, out FishingSpeciesDefinition? lootSpecies)
            && lootSpecies is not null && lootSpecies.IsCatch)
        {
            Assert.InRange(readySize, 0, lootSpecies.MaxSizeCm + 0.05);
        }
        // O covo Waiting restante continua aguardando (não foi processado se ainda era Empty
        // antes de nova isca); pronto não reprocessa no dia seguinte.
        FishingState cloned = readyState!;
        FishingState nextDay = cloned.AdvanceDay(catalog, readyDay + 1, 0, WeatherKind.Sunny);
        Assert.Equal(readyLoot, nextDay.FindPot("farm", shallow[2].X, shallow[2].Y)!.PendingItemId);
        Assert.Equal(readyDay, nextDay.FindPot("farm", shallow[2].X, shallow[2].Y)!.LastProcessedDay);

        FishingSaveData captured = readyState.Capture();
        FishingState restored = FishingState.Restore(captured, catalog, resolver, Items);
        Assert.Equal(captured.CrabPots!.Length, restored.CrabPots.Count);
        CrabPotState restoredReady = restored.FindPot("farm", shallow[2].X, shallow[2].Y)!;
        Assert.Equal(CrabPotPhase.Ready, restoredReady.Phase);
        Assert.Equal(readyLoot, restoredReady.PendingItemId);
        Assert.Equal(readyQuality, restoredReady.PendingQuality);
        Assert.Equal(readySize, restoredReady.PendingSizeCm);
        Assert.Equal(readyDay, restoredReady.LastProcessedDay);
        Assert.Equal(emptyId, restored.FindPot("farm", shallow[0].X, shallow[0].Y)!.Id);
        Assert.Contains(restored.CrabPots, pot => pot.Phase == CrabPotPhase.Empty);

        // Estados persistentes inválidos são rejeitados.
        FishingSaveData Base() => new() { Records = [], CrabPots = [] };
        Assert.Throws<InvalidDataException>(() => FishingState.Restore(Base() with
        {
            CrabPots = [new CrabPotSaveData
            {
                MapId = "farm", X = shallow[0].X, Y = shallow[0].Y,
                Phase = CrabPotPhase.Waiting, BaitItemId = "bait", PendingItemId = "carp",
            }],
        }, catalog, resolver, Items));
        Assert.Throws<InvalidDataException>(() => FishingState.Restore(Base() with
        {
            CrabPots = [new CrabPotSaveData
            {
                MapId = "farm", X = shallow[0].X, Y = shallow[0].Y,
                Phase = CrabPotPhase.Ready, BaitItemId = "bait", PendingItemId = "carp",
            }],
        }, catalog, resolver, Items));
        Assert.Throws<InvalidDataException>(() => FishingState.Restore(Base() with
        {
            CrabPots = [new CrabPotSaveData
            {
                MapId = "farm", X = shallow[0].X, Y = shallow[0].Y,
                Phase = CrabPotPhase.Empty, BaitItemId = "bait",
            }],
        }, catalog, resolver, Items));

        // Inventário cheio mantém o covo Ready até a entrega; só então ClearPotPending.
        var slots = new InventorySlotSaveData[Inventory.SlotCount];
        ItemDefinition wood = Items.Items.First(item => !item.UsesSingleSlot);
        for (int index = 0; index < slots.Length; index++)
            slots[index] = new InventorySlotSaveData { ItemId = wood.Id, Quantity = wood.MaxStack };
        Inventory full = Inventory.Restore(new InventorySaveData { Slots = slots }, Items);
        var grant = new FishingGrant(readyLoot, 1, readyQuality);
        Assert.False(FishingTransaction.CanGrant(full, Items, [grant]));
        Assert.Equal(CrabPotPhase.Ready, restoredReady.Phase);
        Assert.NotNull(restoredReady.PendingItemId);
        Assert.True(FishingTransaction.TryConsume(full, Items, wood.Id, wood.MaxStack));
        Assert.True(FishingTransaction.TryGrant(full, Items, [grant]));
        Assert.True(restored.ClearPotPending("farm", shallow[2].X, shallow[2].Y));
        Assert.Equal(CrabPotPhase.Empty, restored.FindPot("farm", shallow[2].X, shallow[2].Y)!.Phase);
        Assert.Null(restored.FindPot("farm", shallow[2].X, shallow[2].Y)!.PendingItemId);
        Assert.Equal(1, full.Count(readyLoot));

        // Remoção devolve o covo, libera a célula e permite recolocação; CanPlace respeita bloqueio.
        Assert.False(resolver.CanPlaceCrabPot("farm", shallow[0].X, shallow[0].Y,
            (x, y) => x == shallow[0].X && y == shallow[0].Y));
        Assert.True(restored.TryRemoveCrabPot("farm", shallow[0].X, shallow[0].Y, out CrabPotState? removed));
        Assert.NotNull(removed);
        Assert.Null(restored.FindPot("farm", shallow[0].X, shallow[0].Y));
        Assert.False(restored.TryRemoveCrabPot("farm", shallow[0].X, shallow[0].Y, out _));
        Assert.True(restored.TryAddCrabPot("farm", shallow[0].X, shallow[0].Y,
            shallow[0].Region, shallow[0].Depth, out _));
    }

    [Fact]
    public void FishQualityIsAcceptedByDirectSaleShippingAndIdempotentSettlement()
    {
        EconomyPricing pricing = EconomyTestData.ProductionPricing();
        CommerceCatalog commerce = CommerceTestData.ProductionCatalog(pricing, Items);
        var inventory = Inventory.CreateStarting(Items);
        Assert.True(FishingTransaction.TryGrant(inventory, Items,
        [
            new FishingGrant("carp", 2, CropQuality.Gold),
            new FishingGrant("sunfish", 1, CropQuality.Silver),
            new FishingGrant("greenAlgae", 1),
            new FishingGrant("sunkenChest", 1),
        ]));
        Wallet wallet = Wallet.Create(pricing);
        CommerceState commerceState = CommerceState.Create(commerce, 0);
        long ticks = CommerceTestData.DayTicks(0, 12);
        long expected = 0;
        foreach ((string itemId, CropQuality quality) in new[]
                 {
                     ("carp", CropQuality.Gold),
                     ("sunfish", CropQuality.Silver),
                     ("greenAlgae", CropQuality.Normal),
                     ("sunkenChest", CropQuality.Normal),
                 })
        {
            long unit = pricing.GetSellPrice(Items, itemId, quality);
            expected += unit;
            CommerceResult result = CommerceService.TrySell(commerce, Items, pricing, "farm.buyer",
                itemId, 1, quality, ticks, inventory, wallet, commerceState,
                out Wallet? nextWallet, out CommerceState? nextState);
            Assert.True(result.Succeeded, $"{itemId}: {result.Failure}");
            Assert.Equal(unit, result.UnitPrice);
            Assert.Equal(unit, result.TotalPrice);
            wallet = nextWallet!;
            commerceState = nextState!;
        }
        Assert.Equal(500 + expected, wallet.Gold);
        Assert.Equal(1, inventory.Count("carp")); // qualidade separada preservada no slot restante

        // Remessa: peixe com qualidade é aceito, pago no SellAll e o resumo reconcilia em Other.
        var shippedInventory = Inventory.CreateStarting(Items);
        Assert.True(FishingTransaction.TryGrant(shippedInventory, Items,
        [
            new FishingGrant("bass", 3, CropQuality.Gold),
            new FishingGrant("greenAlgae", 2),
        ]));
        ShippingBin bin = ShippingBin.Create(Items);
        Wallet shipWallet = Wallet.Create(pricing);
        var session = new ShippingSession(bin, shippedInventory, Items, pricing, 0, ticks, shipWallet);
        int slot = FindSlot(shippedInventory, "bass");
        Assert.True(slot >= 0);
        Assert.True(session.Ship(slot, single: false));
        shipWallet = session.Wallet!;
        slot = FindSlot(shippedInventory, "greenAlgae");
        Assert.True(slot >= 0);
        Assert.True(session.Ship(slot, single: false));
        shipWallet = session.Wallet!;
        Assert.Equal(0, shippedInventory.Count("bass"));
        Assert.Equal(0, shippedInventory.Count("greenAlgae"));
        long expectedShipping = 3 * pricing.GetSellPrice(Items, "bass", CropQuality.Gold)
            + 2 * pricing.GetSellPrice(Items, "greenAlgae", CropQuality.Normal);
        ShippingSale sale = ShippingBin.SellAll(bin, shipWallet, pricing, Items, 1);
        Assert.NotNull(sale.Summary);
        Assert.Equal(expectedShipping, sale.Summary!.TotalGold);
        Assert.Equal(500 + expectedShipping, sale.Wallet.Gold);
        Assert.Equal(expectedShipping, sale.Wallet.LifetimeEarnings);
        sale.Summary.Validate(pricing, Items);
        Assert.Contains(sale.Summary.Items, line => line.ItemId == "bass"
            && line.Quality == CropQuality.Gold && line.Quantity == 3);
        Assert.Contains(sale.Summary.Items, line => line.ItemId == "greenAlgae"
            && line.Quality == CropQuality.Normal && line.Quantity == 2);
        Assert.All(sale.Summary.Items, line =>
            Assert.Equal(ShippingCategoryCatalog.Other, line.CategoryId));
        Assert.Equal(expectedShipping, sale.Summary.Categories!.Sum(category => category.TotalGold));
        Assert.True(ShippingBin.Restore(sale.ClearedBin, Items, pricing).IsEmpty);

        // Repetir a liquidação não paga de novo nem duplica o ledger.
        Wallet paidWallet = sale.Wallet;
        var cleared = ShippingBin.Restore(sale.ClearedBin, Items, pricing);
        ShippingSale duplicate = ShippingBin.SellAll(cleared, paidWallet, pricing, Items, 1);
        Assert.Null(duplicate.Summary);
        Assert.Equal(paidWallet.Gold, duplicate.Wallet.Gold);
        Assert.Equal(paidWallet.LifetimeEarnings, duplicate.Wallet.LifetimeEarnings);
        Assert.Equal(paidWallet.ProcessedKeys.Count, duplicate.Wallet.ProcessedKeys.Count);
    }

    [Fact]
    public void FullFishingSaveRoundTripsAndPreservesLegacyPhaseEconomyState()
    {
        FishingCatalog catalog = FishingTestData.Catalog();
        FishingWaterResolver resolver = FishingTestData.Resolver(catalog);
        FishingState fishing = FishingState.CreateEmpty();
        Assert.True(fishing.TryEquipRod("carbonRod", catalog));
        Assert.True(fishing.TryAttachBait("treasureBait", catalog));
        Assert.True(fishing.TryAttachTackle("bobber", catalog));
        fishing.CommitNextEncounter();
        fishing.CommitNextEncounter();
        fishing.RecordAttempt();
        fishing.RecordAttempt();
        fishing.RecordEscape();
        fishing.RecordCatch("carp", 41.2, CropQuality.Gold, "farm.lake", 7, FishingCatchMethod.CrabPot);
        Assert.True(fishing.AddPendingCatch(new FishingPendingCatch(
            "salmon", 60.5, CropQuality.Silver, true, "farm.lake", 8,
            FishingCatchMethod.Rod, "sunkenChest")));
        Assert.True(fishing.TryAddCrabPot("farm", 15, 49, "farm.lake", 1, out _));
        Assert.True(fishing.TryBaitCrabPot("farm", 15, 49, "bait", catalog));

        string directory = Path.Combine("/tmp/opencode",
            "ccchaos-30-fishing-full-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var store = new JsonSaveStore<DemoSaveData>(new TestLocation(directory), "save.json", 1);
            EconomyPricing pricing = EconomyTestData.ProductionPricing();
            CommerceCatalog commerceCatalog = CommerceTestData.ProductionCatalog(pricing, Items);
            Wallet wallet = Wallet.Create(pricing);
            ShippingBin bin = ShippingBin.Create(Items);
            CommerceState commerce = CommerceState.Create(commerceCatalog, 0);
            var world = new DayTransitionTestWorld();
            var time = new SimulationClockState(CommerceTestData.DayTicks(0, 6), 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
            DemoSaveData data = world.CaptureBaseline(time) with
            {
                Wallet = wallet.CaptureState(),
                ShippingBin = bin.Capture(),
                Commerce = commerce.Capture(),
                Weather = ValleyWeather.Create(CommerceTestData.Seed, 0),
                Farming = world.Farming.State.CaptureState(),
                Fishing = fishing.Capture(),
            };
            Assert.True(store.Save(data).Succeeded);
            SaveLoadResult<DemoSaveData> loaded = store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
            DemoSaveData restoredData = loaded.Value!;
            Assert.Equal(CommerceTestData.SaveSnapshot(data),
                CommerceTestData.SaveSnapshot(restoredData));
            Assert.Equal(CommerceTestData.SaveSnapshot(data.Fishing),
                CommerceTestData.SaveSnapshot(restoredData.Fishing));
            Assert.Equal(CommerceTestData.SaveSnapshot(data.Wallet),
                CommerceTestData.SaveSnapshot(restoredData.Wallet));
            Assert.Equal(CommerceTestData.SaveSnapshot(data.ShippingBin),
                CommerceTestData.SaveSnapshot(restoredData.ShippingBin));
            Assert.Equal(CommerceTestData.SaveSnapshot(data.Commerce),
                CommerceTestData.SaveSnapshot(restoredData.Commerce));
            Assert.Equal(CommerceTestData.SaveSnapshot(data.Farming),
                CommerceTestData.SaveSnapshot(restoredData.Farming));
            Assert.NotNull(restoredData.Fishing);
            restoredData.Fishing!.ValidateStructure();

            FishingState restored = FishingState.Restore(restoredData.Fishing, catalog, resolver, Items);
            Assert.Equal("carbonRod", restored.EquippedRodItemId);
            Assert.Equal("treasureBait", restored.AttachedBaitItemId);
            Assert.Equal("bobber", restored.AttachedTackleItemId);
            Assert.Equal(2, restored.EncounterCounter);
            Assert.Equal(2, restored.Attempts);
            Assert.Equal(1, restored.Escapes);
            Assert.Equal(1, restored.FindPot("farm", 15, 49)!.Id);
            Assert.Equal(CrabPotPhase.Waiting, restored.FindPot("farm", 15, 49)!.Phase);
            Assert.Equal(FishingCatchMethod.CrabPot, restored.Records["carp"].FirstMethod);
            Assert.Equal("sunkenChest", restored.PendingCatches[0].TreasureItemId);

            // Save legado sem o bloco de pesca continua carregando e restaura vazio.
            DemoSaveData legacy = world.CaptureBaseline(time) with
            {
                Wallet = data.Wallet,
                ShippingBin = data.ShippingBin,
                Commerce = data.Commerce,
                Weather = data.Weather,
                Farming = data.Farming,
            };
            Assert.True(store.Save(legacy).Succeeded);
            SaveLoadResult<DemoSaveData> legacyLoaded = store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, legacyLoaded.Status);
            Assert.Null(legacyLoaded.Value!.Fishing);
            Assert.Empty(FishingState.Restore(null, catalog, resolver, Items).Records);
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }

    private static int FindSlot(Inventory inventory, string itemId)
    {
        IReadOnlyList<InventorySlot> slots = inventory.Slots;
        for (int index = 0; index < slots.Count; index++)
            if (!slots[index].IsEmpty && slots[index].ItemId == itemId) return index;
        return -1;
    }

    private sealed record TestLocation(string DirectoryPath) : IStorageLocation;
}
