using CCChaos.Engine.Randomness;
using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using CCChaos.Game.Fishing;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Medições determinísticas de balanceamento da pesca (§17): curvas do minijogo por perfil e
/// dificuldade, distribuição de espécies por ambiente, efeito de iscas, loot de covos, preços e
/// acesso inicial. Não representa habilidade humana real; registra o controlador determinístico.
/// </summary>
public sealed class FishingBalanceTests
{
    private readonly ITestOutputHelper _output;

    public FishingBalanceTests(ITestOutputHelper output) => _output = output;

    [Fact]
    public void MinigameCurvesMeasureDifficultyProfilesAndReactionDelay()
    {
        FishingCatalog catalog = FishingTestData.Catalog();
        FishingSpeciesDefinition template = catalog.Species.First(species => species.RequiresMinigame);
        int[] difficulties = [1, 3, 5, 7, 10];
        const int seeds = 32;
        int directCaptures = 0;
        int delayedCaptures = 0;
        int runsPerController = seeds * difficulties.Length * Enum.GetValues<FishingBehavior>().Length;
        var difficultyDirect = new Dictionary<int, int>();
        var difficultyDelayed = new Dictionary<int, int>();
        var difficultyDirectSeconds = new Dictionary<int, double>();

        foreach (FishingBehavior behavior in Enum.GetValues<FishingBehavior>())
        {
            foreach (int difficulty in difficulties)
            {
                var direct = RunCurve(catalog, template, behavior, difficulty, seeds, delaySteps: 0, _output);
                var delayed = RunCurve(catalog, template, behavior, difficulty, seeds, delaySteps: 3, _output);
                directCaptures += direct.Captures;
                delayedCaptures += delayed.Captures;
                difficultyDirect[difficulty] = difficultyDirect.GetValueOrDefault(difficulty) + direct.Captures;
                difficultyDelayed[difficulty] = difficultyDelayed.GetValueOrDefault(difficulty) + delayed.Captures;
                difficultyDirectSeconds[difficulty] =
                    difficultyDirectSeconds.GetValueOrDefault(difficulty) + direct.TotalSeconds;
                Assert.True(direct.AllFinished);
                Assert.True(delayed.AllFinished);
            }
        }

        Assert.True(difficultyDirect[1] > 0 && difficultyDirect[10] > 0);
        Assert.True(directCaptures > delayedCaptures,
            $"Controlador direto ({directCaptures}) deve superar o atrasado ({delayedCaptures}) em {runsPerController} execuções cada.");
        Assert.True(delayedCaptures >= runsPerController / 3,
            "O controlador com atraso de 48 ms deve manter taxa de sucesso utilizável.");
        Assert.True(difficultyDelayed[10] <= difficultyDelayed[1],
            "A dificuldade 10 não deve ser mais fácil que a dificuldade 1 para o controlador atrasado.");
        double averageDifficulty1 = difficultyDirectSeconds[1] / difficultyDirect[1];
        double averageDifficulty10 = difficultyDirectSeconds[10] / difficultyDirect[10];
        Assert.True(averageDifficulty10 >= averageDifficulty1,
            $"Tempo médio na dificuldade 10 ({averageDifficulty10:0.00}s) deve superar a dificuldade 1 ({averageDifficulty1:0.00}s).");
        _output.WriteLine($"Resumo minijogo: direto={directCaptures}/{runsPerController}, " +
            $"atraso48ms={delayedCaptures}/{runsPerController}, " +
            $"porDificuldade direto=[{string.Join(",", difficultyDirect.OrderBy(p => p.Key).Select(p => $"{p.Key}:{p.Value}/{seeds * 5}"))}], " +
            $"atrasado=[{string.Join(",", difficultyDelayed.OrderBy(p => p.Key).Select(p => $"{p.Key}:{p.Value}/{seeds * 5}"))}], " +
            $"tempoMedioDireto diff1={averageDifficulty1:0.00}s diff10={averageDifficulty10:0.00}s");
    }

    [Fact]
    public void SpeciesSelectionReflectsRegionSeasonWeatherDepthAndBaitBias()
    {
        FishingCatalog catalog = FishingTestData.Catalog();
        const int samples = 2000;

        var scenarios = new (string Name, string Region, int Depth, int Season, int Minute,
            WeatherKind Weather, string? Bait)[]
        {
            ("lakeD2Spring10", "farm.lake", 2, 0, 600, WeatherKind.Sunny, null),
            ("lakeD2Spring20Rain", "farm.lake", 2, 0, 1200, WeatherKind.Rain, null),
            ("lakeD4Summer10", "farm.lake", 4, 1, 600, WeatherKind.Sunny, null),
            ("lakeD4Fall10", "farm.lake", 4, 2, 600, WeatherKind.Sunny, null),
            ("lakeD4Fall20", "farm.lake", 4, 2, 1200, WeatherKind.Sunny, null),
            ("lakeD4Winter10", "farm.lake", 4, 3, 600, WeatherKind.Snow, null),
            ("pondSpring12", "farm.eastPond", 2, 0, 720, WeatherKind.Sunny, null),
            ("pondSpring12Lure", "farm.eastPond", 2, 0, 720, WeatherKind.Sunny, "lureBait"),
            ("pondWinter12Snow", "farm.eastPond", 2, 3, 720, WeatherKind.Snow, null),
        };

        var results = new Dictionary<string, Dictionary<string, int>>(StringComparer.Ordinal);
        int totalTrashAlgae = 0;
        int totalSamples = 0;
        foreach (var scenario in scenarios)
        {
            Dictionary<string, int> counts = SampleSpecies(catalog, scenario.Region, scenario.Depth,
                scenario.Season, scenario.Minute, scenario.Weather, scenario.Bait, samples, out int trashAlgae);
            results[scenario.Name] = counts;
            totalTrashAlgae += trashAlgae;
            totalSamples += samples;
            FishingSpeciesDefinition[] selected = catalog.Species
                .Where(species => counts.ContainsKey(species.ItemId)).ToArray();
            Assert.NotEmpty(selected);
            foreach (FishingSpeciesDefinition species in selected)
            {
                Assert.True(species.MatchesRegion(scenario.Region), $"{scenario.Name}: região inválida {species.ItemId}");
                Assert.True(species.MatchesDepth(scenario.Depth), $"{scenario.Name}: profundidade inválida {species.ItemId}");
                Assert.True(species.MatchesSeason(scenario.Season), $"{scenario.Name}: estação inválida {species.ItemId}");
                Assert.True(species.MatchesTime(scenario.Minute), $"{scenario.Name}: horário inválido {species.ItemId}");
                Assert.True(species.MatchesWeather(scenario.Weather), $"{scenario.Name}: clima inválido {species.ItemId}");
            }
            _output.WriteLine($"Selecao {scenario.Name}: " +
                string.Join(", ", counts.OrderByDescending(pair => pair.Value)
                    .Select(pair => $"{pair.Key}={pair.Value}")));
        }

        // Profundidade e região restringem o catálogo.
        Dictionary<string, int> lakeShallow = results["lakeD2Spring10"];
        Assert.True(lakeShallow.GetValueOrDefault("carp") > 0);
        Assert.False(lakeShallow.ContainsKey("sturgeon"));
        Assert.False(lakeShallow.ContainsKey("moonfish"));
        Assert.False(lakeShallow.ContainsKey("goldenKoi"));
        Assert.False(lakeShallow.ContainsKey("sunfish"));
        Dictionary<string, int> lakeSummer = results["lakeD4Summer10"];
        Assert.True(lakeSummer.GetValueOrDefault("goldenKoi") > 0);
        Assert.True(lakeSummer.GetValueOrDefault("sturgeon") > 0);
        Assert.False(lakeSummer.ContainsKey("sunfish"));
        Dictionary<string, int> fallEvening = results["lakeD4Fall20"];
        Assert.True(fallEvening.GetValueOrDefault("moonfish") > 0);
        Assert.False(fallEvening.ContainsKey("salmon"));
        Dictionary<string, int> fallMorning = results["lakeD4Fall10"];
        Assert.True(fallMorning.GetValueOrDefault("salmon") > 0);
        Assert.False(fallMorning.ContainsKey("moonfish"));
        Dictionary<string, int> pondWinter = results["pondWinter12Snow"];
        Assert.True(pondWinter.GetValueOrDefault("perch") > 0);
        Assert.False(pondWinter.ContainsKey("bass"));
        Assert.False(pondWinter.ContainsKey("sturgeon"));

        // Isca direcionada aumenta a participação das espécies-alvo sem alterar a elegibilidade.
        Dictionary<string, int> pondBase = results["pondSpring12"];
        Dictionary<string, int> pondLure = results["pondSpring12Lure"];
        Assert.True(catalog.TryGetBait("lureBait", out FishingBaitDefinition? lureBait));
        string[] boosted = lureBait!.BoostSpecies;
        int baseBoosted = boosted.Sum(id => pondBase.GetValueOrDefault(id));
        int lureBoosted = boosted.Sum(id => pondLure.GetValueOrDefault(id));
        Assert.True(lureBoosted > baseBoosted + samples / 10,
            $"lureBait deve aumentar o grupo-alvo ({baseBoosted} -> {lureBoosted}).");
        Assert.Equal(pondBase.Keys.Order(), pondLure.Keys.Order());

        double junkShare = (double)totalTrashAlgae / totalSamples;
        Assert.InRange(junkShare, 0.12, 0.45);
        _output.WriteLine($"Proporcao lixo+algas={junkShare:P1} ({totalTrashAlgae}/{totalSamples})");
    }

    [Fact]
    public void TreasureBaitTackleAndCrabPotEconomicsSupportBalanceTargets()
    {
        FishingCatalog catalog = FishingTestData.Catalog();
        ItemCatalog items = FarmingTestData.Items();
        EconomyPricing pricing = EconomyTestData.ProductionPricing();
        const int samples = 3000;

        // Tesouro: isca e acessórios somam chance ao minijogo sem alterar o loot base.
        FleetCount(catalog, 0, samples, out double normalTreasure);
        FishingBaitDefinition treasureBait = catalog.Baits.Single(bait => bait.ItemId == "treasureBait");
        double treasureBaitBonus = treasureBait.TreasureChanceBonus;
        FleetCount(catalog, treasureBaitBonus, samples, out double baitTreasure);
        double combinedBonus = treasureBait.TreasureChanceBonus
            + catalog.Tackles.Max(tackle => tackle.TreasureChanceBonus);
        FleetCount(catalog, combinedBonus, samples, out double combinedTreasure);
        Assert.InRange(normalTreasure, 0.23, 0.33);
        Assert.True(baitTreasure > normalTreasure + 0.06,
            $"treasureBait deve elevar tesouro ({normalTreasure:P1} -> {baitTreasure:P1}).");
        Assert.True(combinedTreasure >= baitTreasure - 0.02);
        _output.WriteLine($"Tesouro: normal={normalTreasure:P1}, treasureBait={baitTreasure:P1}, " +
            $"combinado={combinedTreasure:P1}");

        // Preços de compra/venda e acesso inicial.
        Assert.Equal(500, pricing.StartingGold);
        Assert.Equal(120, pricing.GetBuyPrice("bambooRod"));
        Assert.Equal(840, pricing.GetBuyPrice("fiberglassRod"));
        Assert.Equal(1900, pricing.GetBuyPrice("carbonRod"));
        Assert.Equal(12, pricing.GetBuyPrice("bait"));
        Assert.Equal(24, pricing.GetBuyPrice("lureBait"));
        Assert.Equal(50, pricing.GetBuyPrice("treasureBait"));
        Assert.Equal(180, pricing.GetBuyPrice("bobber"));
        Assert.Equal(280, pricing.GetBuyPrice("spinnerTackle"));
        Assert.Equal(240, pricing.GetBuyPrice("crabPot"));
        Assert.True(pricing.GetBuyPrice("bambooRod") < pricing.StartingGold);
        Assert.True(pricing.GetBuyPrice("fiberglassRod") > pricing.StartingGold);
        Assert.True(pricing.GetBuyPrice("carbonRod") > pricing.StartingGold);
        Assert.True(pricing.GetBuyPrice("bambooRod") + 4 * pricing.GetBuyPrice("bait")
            < pricing.StartingGold);
        Assert.Equal(15, SellPrice(pricing, items, "carp"));
        Assert.Equal(130, SellPrice(pricing, items, "salmon"));
        Assert.Equal(220, SellPrice(pricing, items, "sturgeon"));
        Assert.Equal(400, SellPrice(pricing, items, "moonfish"));
        Assert.Equal(500, SellPrice(pricing, items, "goldenKoi"));
        Assert.Equal(0, SellPrice(pricing, items, "oldBoot"));

        // Valor esperado por lançamento em cenários representativos (qualidade Normal, sem minijogo).
        double baitCost = pricing.GetBuyPrice("bait");
        double[] castValues =
        [
            ExpectedCastValue(catalog, pricing, items, "farm.lake", 4, 0, 600, WeatherKind.Sunny, null),
            ExpectedCastValue(catalog, pricing, items, "farm.lake", 4, 1, 600, WeatherKind.Sunny, null),
            ExpectedCastValue(catalog, pricing, items, "farm.lake", 4, 3, 600, WeatherKind.Snow, null),
            ExpectedCastValue(catalog, pricing, items, "farm.eastPond", 2, 0, 720, WeatherKind.Sunny, null),
        ];
        foreach (double value in castValues)
        {
            Assert.True(value > baitCost, $"Valor médio por lançamento ({value:0.0}) deve superar a isca ({baitCost}).");
            Assert.True(value < 150, $"Valor médio por lançamento ({value:0.0}) não deve explodir a economia.");
        }
        _output.WriteLine("Valor esperado por lancamento (Normal): " +
            $"lago/primavera={castValues[0]:0.00}, lago/verao={castValues[1]:0.00}, " +
            $"lago/inverno={castValues[2]:0.00}, lagoa/primavera={castValues[3]:0.00}; isca={baitCost:0.00}");

        // Covos: renda passiva positiva após isca, sem superar a pesca ativa.
        double potBuy = pricing.GetBuyPrice("crabPot");
        for (int season = 0; season < 4; season++)
        {
            WeatherKind weather = season == 3 ? WeatherKind.Snow : WeatherKind.Sunny;
            FishingLootEntry[] entries = catalog.CrabPot.Loot
                .Where(entry => entry.Matches(season, weather)).ToArray();
            Assert.NotEmpty(entries);
            int totalWeight = entries.Sum(entry => entry.Weight);
            double averageLoot = entries.Sum(entry => entry.Weight * (double)SellPrice(pricing, items, entry.ItemId))
                / totalWeight;
            double gross = averageLoot * catalog.CrabPot.ChancePercent / 100.0;
            double net = gross - baitCost;
            double paybackDays = net > 0 ? potBuy / net : double.PositiveInfinity;
            _output.WriteLine($"Covo estacao={season}: chance={catalog.CrabPot.ChancePercent}%, " +
                $"lootMedio={averageLoot:0.00}, brutoDia={gross:0.00}, liquidoDia={net:0.00}, " +
                $"retornoDias={paybackDays:0.0}, pesos={string.Join(",", entries.Select(entry => $"{entry.ItemId}:{entry.Weight}"))}");
            Assert.True(net > 0, $"Covo na estação {season} deve ser lucrativo após a isca ({net:0.00}/dia).");
            Assert.True(net < 15, $"Covo na estação {season} não pode dominar a economia ({net:0.00}/dia).");
            Assert.True(paybackDays <= 90, $"Retorno do covo ({paybackDays:0.0} dias) deve ser razoável.");
            Assert.NotEmpty(entries);
        }

        int caught = 0;
        var bySeason = new int[4, 3];
        for (int index = 0; index < samples; index++)
        {
            for (int season = 0; season < 4; season++)
            {
                WeatherKind weather = season == 3 ? WeatherKind.Snow : WeatherKind.Sunny;
                string loot = FishingEncounterRules.SelectCrabPotLoot(catalog.CrabPot, index, "farm", 15, 49,
                    catalog.WorldSeed, season, weather, out bool success, potId: 1, cycle: index);
                if (!success) continue;
                Assert.Contains(catalog.CrabPot.Loot, entry => entry.ItemId == loot);
                if (season == 0) caught++;
                if (loot == "sunfish") bySeason[season, 0]++;
                if (loot == "bass") bySeason[season, 1]++;
                if (loot == "perch") bySeason[season, 2]++;
            }
        }
        _output.WriteLine($"Covo amostragem: primavera={caught}/{samples} " +
            $"({100.0 * caught / samples:0.0}%), peixes sazonais por estacao=" +
            string.Join(" | ", Enumerable.Range(0, 4).Select(season =>
                $"{season}:sunfish={bySeason[season, 0]},bass={bySeason[season, 1]},perch={bySeason[season, 2]}")));
        Assert.InRange(caught / (double)samples, 0.72, 0.88);
        Assert.True(bySeason[0, 0] > 0 && bySeason[1, 0] > 0);
        Assert.Equal(0, bySeason[1, 2]);
        Assert.Equal(0, bySeason[2, 0]);
        Assert.True(bySeason[3, 2] > 0);
        Assert.True(bySeason[0, 1] > 0 && bySeason[2, 1] > 0 && bySeason[1, 1] == 0);
    }

    private readonly record struct CurveResult(int Captures, double AverageSeconds, double TotalSeconds, bool AllFinished);

    private static CurveResult RunCurve(FishingCatalog catalog, FishingSpeciesDefinition template,
        FishingBehavior behavior, int difficulty, int seeds, int delaySteps, ITestOutputHelper output)
    {
        int captures = 0;
        double totalSeconds = 0;
        int perfects = 0;
        bool allFinished = true;
        for (int index = 0; index < seeds; index++)
        {
            ulong seed = DeterministicRandom.DeriveSeed(0x30BA1A,
                ((ulong)(uint)behavior << 32) | ((ulong)(uint)difficulty << 16) | (ulong)(uint)index, 0x9E37);
            FishingSpeciesDefinition species = template with
            {
                ItemId = $"probe-{behavior}-{difficulty}",
                Kind = FishingSpeciesKind.Fish,
                Difficulty = difficulty,
                Behavior = behavior,
                Interaction = FishingInteraction.Minigame,
            };
            var game = new FishingMinigame(seed, catalog.Minigame, species, 0, 1,
                catalog.GetBehavior(behavior), 0);
            var queue = new bool[Math.Max(1, delaySteps)];
            int guard = 0;
            while (!game.IsFinished && guard++ < 6000)
            {
                double error = game.BarY - game.FishY + game.BarVelocity * 0.14;
                bool desired = error > 0;
                bool held = desired;
                if (delaySteps > 0)
                {
                    held = queue[0];
                    for (int q = 0; q < queue.Length - 1; q++) queue[q] = queue[q + 1];
                    queue[^1] = desired;
                }
                game.Step(held);
            }
            if (!game.IsFinished) allFinished = false;
            if (game.Captured)
            {
                captures++;
                totalSeconds += game.ElapsedSeconds;
                if (game.Perfect) perfects++;
            }
            else if (game.TimedOut)
            {
                output.WriteLine($"Minijogo timeout: perfil={behavior} diff={difficulty} " +
                    $"delay={delaySteps} seed={index}");
            }
        }
        double average = captures > 0 ? totalSeconds / captures : 0;
        output.WriteLine($"Minijogo perfil={behavior} diff={difficulty} delay={delaySteps} " +
            $"capturas={captures}/{seeds} perfeitos={perfects} tempoMedio={average:0.00}s");
        return new CurveResult(captures, average, totalSeconds, allFinished);
    }

    private static Dictionary<string, int> SampleSpecies(FishingCatalog catalog, string region,
        int depth, int season, int minute, WeatherKind weather, string? baitItemId, int samples,
        out int trashAlgae)
    {
        FishingBaitDefinition? bait = null;
        if (baitItemId is not null)
        {
            Assert.True(catalog.TryGetBait(baitItemId, out bait));
        }
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        int junk = 0;
        for (int index = 0; index < samples; index++)
        {
            ulong seed = FishingEncounterRules.CreateSeed(catalog.WorldSeed, 0, index);
            FishingSpeciesDefinition species = FishingEncounterRules.SelectSpecies(catalog, region, depth,
                season, minute, weather, seed, bait);
            counts[species.ItemId] = counts.GetValueOrDefault(species.ItemId) + 1;
            if (!species.IsCatch) junk++;
        }
        trashAlgae = junk;
        return counts;
    }

    private static void FleetCount(FishingCatalog catalog, double treasureBonus,
        int samples, out double rate)
    {
        FishingSpeciesDefinition species = catalog.Species.First(entry => entry.RequiresMinigame);
        int scheduled = 0;
        for (int index = 0; index < samples; index++)
        {
            ulong seed = DeterministicRandom.DeriveSeed(0x7EA5, unchecked((ulong)index), 0x11);
            var game = new FishingMinigame(seed, catalog.Minigame, species, 0, 1,
                catalog.GetBehavior(species.Behavior), treasureBonus);
            if (game.TreasureScheduled) scheduled++;
        }
        rate = scheduled / (double)samples;
    }

    private static long SellPrice(EconomyPricing pricing, ItemCatalog items, string itemId,
        CropQuality quality = CropQuality.Normal)
    {
        if (!pricing.TryGetItemPrice(itemId, out EconomyItemPrice? price) || price is null || !price.Sellable)
            return 0;
        return pricing.GetSellPrice(items, itemId, quality);
    }

    private static double ExpectedCastValue(FishingCatalog catalog, EconomyPricing pricing,
        ItemCatalog items, string region, int depth, int season, int minute, WeatherKind weather,
        string? baitId)
    {
        FishingBaitDefinition? bait = null;
        if (baitId is not null) Assert.True(catalog.TryGetBait(baitId, out bait));
        FishingSpeciesDefinition[] candidates = catalog.Species
            .Where(entry => entry.MatchesRegion(region) && entry.MatchesDepth(depth)
                && entry.MatchesSeason(season) && entry.MatchesTime(minute)
                && entry.MatchesWeather(weather))
            .ToArray();
        Assert.NotEmpty(candidates);
        double total = 0;
        double weighted = 0;
        foreach (FishingSpeciesDefinition species in candidates)
        {
            double weight = species.Weight;
            if (bait is not null && Array.IndexOf(bait.BoostSpecies, species.ItemId) >= 0)
                weight *= bait.BoostWeightMultiplier;
            total += weight;
            long unit = SellPrice(pricing, items, species.ItemId,
                FishingEncounterRules.ComputeBaseQuality(species.MinSizeCm, species));
            weighted += weight * unit;
        }
        return weighted / total;
    }
}
