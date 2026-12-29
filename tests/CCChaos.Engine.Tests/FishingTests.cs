using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CCChaos.Engine.Entities;
using CCChaos.Engine.Input;
using CCChaos.Engine.Maps;
using CCChaos.Engine.Persistence;
using CCChaos.Engine.Randomness;
using CCChaos.Engine.Simulation;
using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.ContentValidation;
using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using CCChaos.Game.Fishing;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Caracteriza o domínio da Fase 30 (Pesca): catálogo/validação de conteúdo, água e regiões,
/// encontros determinísticos, minijogo, covos, transações, persistência e integração de dia.
/// </summary>
public sealed class FishingTests
{
    private static readonly ItemCatalog Items = FishingTestData.Items;

    [Fact]
    public void RodCastCostsEightEnergyAtLevelZeroPerAttempt()
    {
        Assert.Equal(8f, FishingCatalog.RodCastEnergyCost);
        var energy = new CCChaos.Game.Combat.PlayerEnergyState();
        energy.Spend(FishingCatalog.RodCastEnergyCost);
        Assert.Equal(262f, energy.CurrentEnergy);
        Assert.False(energy.IsExhausted);
        energy.Spend(FishingCatalog.RodCastEnergyCost);
        Assert.Equal(254f, energy.CurrentEnergy);
    }

    [Fact]
    public void ProductionCatalogLoadsValidatesAndCoversFarmWaterRegions()
    {
        FishingCatalog catalog = FishingTestData.Catalog();
        Assert.Empty(FishingContentValidator.Validate(catalog, Items));

        TileMap farm = FishingTestData.FarmMap();
        var maps = new Dictionary<string, TileMap>(StringComparer.Ordinal) { ["farm"] = farm };
        Assert.Empty(FishingContentValidator.ValidateRegions(catalog, maps));

        Assert.Equal(2, catalog.Regions.Count);
        Assert.Equal("farm.lake", catalog.GetRegion("farm.lake").Id);
        Assert.Equal(new Point(16, 58), catalog.GetRegion("farm.lake").Anchor);
        Assert.Equal("farm.eastPond", catalog.GetRegion("farm.eastPond").Id);
        Assert.Equal(new Point(83, 49), catalog.GetRegion("farm.eastPond").Anchor);
        Assert.True(catalog.TryGetRod("bambooRod", out _));
        Assert.True(catalog.TryGetRod("fiberglassRod", out _));
        Assert.True(catalog.TryGetBait("bait", out _));
        Assert.True(catalog.TryGetTackle("bobber", out _));
        Assert.True(catalog.TryGetTackle("spinnerTackle", out _));
        Assert.Equal("crabPot", catalog.CrabPot.ItemId);
        Assert.InRange(catalog.CrabPot.ChancePercent, 1, 100);
        Assert.Equal(14, catalog.CatchSpecies.Count);
        Assert.Contains(catalog.Species, entry => entry.Kind == FishingSpeciesKind.Trash);
        Assert.Contains(catalog.Species, entry => entry.Kind == FishingSpeciesKind.Algae);
        Assert.Contains(catalog.Species, entry => entry.ItemId == "moonfish" && entry.IsCatch);
        Assert.Contains(catalog.Species, entry => entry.ItemId == "goldenKoi" && entry.IsCatch);

        // Espécies e equipamento usam o atlas provisório de pesca; a área artística
        // continua sujeita à aprovação final do proprietário.
        foreach (FishingSpeciesDefinition species in catalog.Species)
        {
            ItemDefinition item = Items.Get(species.ItemId);
            Assert.False(item.IsArtless);
            Assert.NotNull(item.IconFrame);
            Assert.Equal(FishingIconAtlas.TextureAsset, item.IconTextureAsset);
            Assert.Equal(species.IsCatch, item.Category == ItemCategory.Fish);
        }
        foreach (FishingRodDefinition rod in catalog.Rods)
            Assert.Equal(ItemCategory.FishingRod, Items.Get(rod.ItemId).Category);
        foreach (FishingBaitDefinition bait in catalog.Baits)
            Assert.Equal(ItemCategory.Bait, Items.Get(bait.ItemId).Category);
        foreach (FishingTackleDefinition tackle in catalog.Tackles)
            Assert.Equal(ItemCategory.FishingTackle, Items.Get(tackle.ItemId).Category);
        Assert.Equal(ItemCategory.CrabPot, Items.Get(catalog.CrabPot.ItemId).Category);
    }

    [Fact]
    public void CatalogRejectsInvalidStructureAndInvalidContentValidatorReportsErrors()
    {
        Assert.Throws<JsonException>(() => FishingTestData.Catalog(doc => doc["worldSeed"] = 0));
        Assert.Throws<JsonException>(() => FishingTestData.Catalog(doc =>
            doc["species"]![0]!["time"] = new JsonObject { ["startMinute"] = 500, ["endMinute"] = 500 }));
        Assert.Throws<JsonException>(() => FishingTestData.Catalog(doc =>
            doc["species"]![0]!["weathers"] = new JsonArray("lava")));
        Assert.Throws<JsonException>(() => FishingTestData.Catalog(doc =>
            doc["crabPot"]!["chancePercent"] = 0));
        Assert.Throws<JsonException>(() => FishingTestData.Catalog(doc =>
            doc["regions"]![0]!["id"] = "região inválida"));

        FishingCatalog wrongCategory = FishingTestData.Catalog(doc =>
            doc["rods"]![0]!["itemId"] = "carp");
        Assert.Contains(FishingContentValidator.Validate(wrongCategory, Items),
            error => error.Name == "item.carp.category");

        FishingCatalog missingRodItem = FishingTestData.Catalog(doc =>
            doc["rods"]![0]!["itemId"] = "missingRod");
        Assert.Contains(FishingContentValidator.Validate(missingRodItem, Items),
            error => error.Name == "item.missingRod");

        FishingCatalog duplicateAnchor = FishingTestData.Catalog(doc =>
            doc["regions"]![1]!["anchor"] = new JsonObject { ["x"] = 16, ["y"] = 58 });
        TileMap farm = FishingTestData.FarmMap();
        var maps = new Dictionary<string, TileMap>(StringComparer.Ordinal) { ["farm"] = farm };
        Assert.Contains(FishingContentValidator.ValidateRegions(duplicateAnchor, maps),
            error => error.Name == "region.farm.eastPond.anchor");

        FishingCatalog landAnchor = FishingTestData.Catalog(doc =>
            doc["regions"]![0]!["anchor"] = new JsonObject { ["x"] = 0, ["y"] = 0 });
        Assert.Contains(FishingContentValidator.ValidateRegions(landAnchor, maps),
            error => error.Name == "region.farm.lake.anchor");

        FishingCatalog badCells = FishingTestData.Catalog(doc =>
            doc["regions"]![0]!["minCells"] = 9999);
        Assert.Contains(FishingContentValidator.ValidateRegions(badCells, maps),
            error => error.Name == "region.farm.lake.cells");
    }

    [Fact]
    public void WaterResolverResolvesRegionsShallowAndDeepCells()
    {
        FishingCatalog catalog = FishingTestData.Catalog();
        var resolver = FishingTestData.Resolver(catalog);

        Assert.True(resolver.TryResolve("farm", 15, 49, out FishingWaterTarget shallowLake));
        Assert.Equal("farm.lake", shallowLake.RegionId);
        Assert.Equal(1, shallowLake.Depth);

        Assert.True(resolver.TryResolve("farm", 15, 60, out FishingWaterTarget deepLake));
        Assert.Equal("farm.lake", deepLake.RegionId);
        Assert.Equal(12, deepLake.Depth);

        Assert.True(resolver.TryResolve("farm", 83, 44, out FishingWaterTarget shallowPond));
        Assert.Equal("farm.eastPond", shallowPond.RegionId);
        Assert.Equal(1, shallowPond.Depth);

        Assert.True(resolver.TryResolve("farm", 83, 49, out FishingWaterTarget deepPond));
        Assert.Equal("farm.eastPond", deepPond.RegionId);
        Assert.Equal(6, deepPond.Depth);

        Assert.False(resolver.TryResolve("farm", 0, 0, out _));
        Assert.False(resolver.TryResolve("farm", -1, 49, out _));
        Assert.False(resolver.TryResolve("farm", 1000, 49, out _));
        Assert.False(resolver.TryResolve("unknown", 15, 49, out _));
        Assert.False(resolver.IsWater("farm", 0, 0));
        Assert.False(resolver.IsWater("unknown", 0, 0));
        Assert.Equal(0, resolver.Depth("farm", 0, 0));
    }

    [Fact]
    public void FacingCastReachesFarthestContiguousWaterAndNotOnlyCarp()
    {
        FishingCatalog catalog = FishingTestData.Catalog();
        FishingWaterResolver resolver = FishingTestData.Resolver(catalog);

        Assert.True(resolver.TryResolveFacingCast("farm", 15, 48, 0, 1, 3, out FishingWaterTarget reach3));
        Assert.Equal("farm.lake", reach3.RegionId);
        Assert.Equal(51, reach3.TileY);
        Assert.Equal(3, reach3.Depth);

        Assert.True(resolver.TryResolveFacingCast("farm", 15, 48, 0, 1, 5, out FishingWaterTarget reach5));
        Assert.Equal(53, reach5.TileY);
        Assert.Equal(5, reach5.Depth);

        Assert.False(resolver.TryResolveFacingCast("farm", 15, 48, 0, 1, 0, out _));
        Assert.False(resolver.TryResolveFacingCast("farm", 15, 48, 1, 1, 3, out _));
        Assert.False(resolver.TryResolveFacingCast("farm", -5, -5, 0, 1, 3, out _));
        Assert.False(resolver.TryResolveFacingCast("farm", 15, 48, 0, -1, 3, out _));

        // Clique na margem rasa também projeta o lançamento nos eixos mirados.
        Assert.True(resolver.TryResolveAimedCast("farm", 15, 48, 15, 49, 3, out FishingWaterTarget aimed));
        Assert.Equal(reach3, aimed);
        Assert.True(resolver.TryResolveAimedCast("farm", 15, 48, 16, 50, 3, out FishingWaterTarget diagonal));
        Assert.Equal(reach3, diagonal);
        // Diagonal com empate horizontal: o eixo horizontal fica em terra, mas o vertical alcança o lago.
        Assert.True(resolver.TryResolveAimedCast("farm", 15, 48, 16, 49, 3, out FishingWaterTarget tie));
        Assert.Equal(reach3, tie);
        // Margem norte do lago leste, clique diagonal raso: escolhe a água mais profunda dos dois eixos.
        Assert.True(resolver.TryResolveAimedCast("farm", 83, 43, 84, 44, 3, out FishingWaterTarget pondAim));
        Assert.Equal(83, pondAim.TileX);
        Assert.Equal(46, pondAim.TileY);
        Assert.Equal(3, pondAim.Depth);
        Assert.False(resolver.TryResolveAimedCast("farm", 15, 48, 15, 48, 3, out _));
        Assert.False(resolver.TryResolveAimedCast("farm", 15, 48, 15, 52, 3, out _));
        Assert.True(resolver.TryResolveAimedCast("farm", 15, 48, 15, 52, 4, out FishingWaterTarget reach4));
        Assert.Equal(52, reach4.TileY);
        Assert.Equal(4, reach4.Depth);
        Assert.False(resolver.TryResolveAimedCast("farm", 15, 48, 15, 53, 4, out _));

        var springLake = new HashSet<string>(StringComparer.Ordinal);
        for (ulong seedIndex = 1; seedIndex <= 200; seedIndex++)
        {
            ulong seed = DeterministicRandom.DeriveSeed(20260430, 0, seedIndex);
            springLake.Add(FishingEncounterRules.SelectSpecies(catalog, reach3.RegionId, reach3.Depth,
                0, 600, WeatherKind.Sunny, seed).ItemId);
        }
        Assert.Contains("carp", springLake);
        Assert.Contains("bass", springLake);

        Assert.True(resolver.TryResolveFacingCast("farm", 83, 43, 0, 1, 3, out FishingWaterTarget pond));
        foreach (FishingWaterTarget target in new[] { reach3, pond })
        {
            for (int season = 0; season < 4; season++)
            {
                FishingSpeciesDefinition[] eligible = catalog.Species
                    .Where(species => species.IsCatch && species.ItemId != "carp"
                        && species.MatchesRegion(target.RegionId)
                        && species.MatchesDepth(target.Depth)
                        && species.MatchesSeason(season)
                        && species.MatchesTime(600)
                        && species.MatchesWeather(WeatherKind.Sunny))
                    .ToArray();
                Assert.True(eligible.Length > 0,
                    $"{target.RegionId} na estação {season} deveria ter peixe além da carpa em profundidade {target.Depth}.");
            }
        }
    }

    [Fact]
    public void EastPondExcludesCarpAndEveryFishSpeciesIsReachable()
    {
        FishingCatalog catalog = FishingTestData.Catalog();
        FishingWaterResolver resolver = FishingTestData.Resolver(catalog);
        Assert.True(resolver.TryResolveFacingCast("farm", 15, 48, 0, 1, 5, out FishingWaterTarget lake));
        Assert.True(resolver.TryResolveFacingCast("farm", 83, 43, 0, 1, 3, out FishingWaterTarget pond));
        Assert.Equal("farm.lake", lake.RegionId);
        Assert.Equal(5, lake.Depth);
        Assert.Equal("farm.eastPond", pond.RegionId);
        Assert.Equal(3, pond.Depth);

        FishingSpeciesDefinition carp = catalog.Species.Single(entry => entry.ItemId == "carp");
        Assert.False(carp.MatchesRegion("farm.eastPond"));

        var pondSpecies = new HashSet<string>(StringComparer.Ordinal);
        foreach (int season in Enumerable.Range(0, 4))
        {
            foreach (WeatherKind weather in Enum.GetValues<WeatherKind>())
            {
                foreach (int minute in new[] { 0, 360, 600, 720, 1000, 1200, 1500 })
                {
                    for (ulong seed = 1; seed <= 8; seed++)
                    {
                        FishingSpeciesDefinition selected = FishingEncounterRules.SelectSpecies(catalog,
                            pond.RegionId, pond.Depth, season, minute, weather, seed);
                        Assert.NotEqual("carp", selected.ItemId);
                        Assert.True(selected.MatchesRegion(pond.RegionId));
                        Assert.True(selected.MatchesDepth(pond.Depth));
                        Assert.True(selected.MatchesSeason(season));
                        Assert.True(selected.MatchesTime(minute));
                        Assert.True(selected.MatchesWeather(weather));
                        pondSpecies.Add(selected.ItemId);
                    }
                }
            }
        }
        foreach (string expected in new[] { "sunfish", "flounder", "herring", "perch", "pike", "eel" })
            Assert.Contains(expected, pondSpecies);

        foreach (FishingSpeciesDefinition species in catalog.Species.Where(entry => entry.IsCatch))
        {
            FishingWaterTarget target = species.MatchesRegion(lake.RegionId) ? lake : pond;
            int season = species.SeasonIndexes.Length > 0 ? species.SeasonIndexes[0] : 0;
            WeatherKind weather = Enum.GetValues<WeatherKind>().First(species.MatchesWeather);
            int minute = Enumerable.Range(0, FishingCatalog.LatestMinute + 1).First(species.MatchesTime);
            bool found = false;
            for (ulong seed = 1; seed <= 2000 && !found; seed++)
            {
                FishingSpeciesDefinition selected = FishingEncounterRules.SelectSpecies(catalog,
                    target.RegionId, target.Depth, season, minute, weather, seed);
                found = selected.ItemId == species.ItemId;
            }
            Assert.True(found,
                $"{species.ItemId} deveria ser selecionável em {target.RegionId} na profundidade {target.Depth}.");

            bool captured = false;
            for (ulong index = 1; index <= 64 && !captured; index++)
            {
                ulong minigameSeed = DeterministicRandom.DeriveSeed(0xCA7C4, index, 0);
                var minigame = new FishingMinigame(minigameSeed, catalog.Minigame, species, 0.05, 0.85,
                    catalog.GetBehavior(species.Behavior));
                int guard = 0;
                while (!minigame.IsFinished && guard++ < 6000)
                {
                    bool held = minigame.BarY - minigame.FishY + minigame.BarVelocity * 0.14 > 0;
                    minigame.Step(held);
                }
                captured = minigame.Captured;
            }
            Assert.True(captured, $"{species.ItemId} deveria ser capturável no minijogo.");
        }
    }

    [Fact]
    public void EncounterSeedsAreDeterministicAndSensitiveToInputs()
    {
        ulong a = FishingEncounterRules.CreateSeed(20260430, 12, 7);
        ulong b = FishingEncounterRules.CreateSeed(20260430, 12, 7);
        Assert.Equal(a, b);
        Assert.NotEqual(a, FishingEncounterRules.CreateSeed(20260430, 13, 7));
        Assert.NotEqual(a, FishingEncounterRules.CreateSeed(20260430, 12, 8));
        Assert.NotEqual(a, FishingEncounterRules.CreateSeed(20260431, 12, 7));

        ulong pot = FishingEncounterRules.CreatePotSeed(20260430, 12, "farm", 15, 49);
        Assert.Equal(pot, FishingEncounterRules.CreatePotSeed(20260430, 12, "farm", 15, 49));
        Assert.NotEqual(pot, FishingEncounterRules.CreatePotSeed(20260430, 12, "farm", 15, 50));
        Assert.NotEqual(pot, FishingEncounterRules.CreatePotSeed(20260430, 12, "farmhouse", 15, 49));
        Assert.NotEqual(pot, FishingEncounterRules.CreatePotSeed(20260430, 13, "farm", 15, 49));
    }

    [Fact]
    public void SpeciesSelectionRespectsRegionDepthSeasonTimeAndWeather()
    {
        FishingCatalog catalog = FishingTestData.Catalog();
        for (ulong seedIndex = 1; seedIndex <= 60; seedIndex++)
        {
            ulong seed = DeterministicRandom.DeriveSeed(99, 0, seedIndex);
            FishingSpeciesDefinition sunny = FishingEncounterRules.SelectSpecies(catalog, "farm.lake", 2, 0,
                720, WeatherKind.Sunny, seed);
            Assert.True(sunny.MatchesRegion("farm.lake"));
            Assert.True(sunny.MatchesDepth(2));
            Assert.True(sunny.MatchesSeason(0));
            if (sunny.MatchesTime(720)) { }
            else Assert.Fail("Seleção estrita deveria respeitar a janela de horário.");
            Assert.True(sunny.MatchesWeather(WeatherKind.Sunny));
            Assert.NotEqual("catfish", sunny.ItemId);

            FishingSpeciesDefinition rain = FishingEncounterRules.SelectSpecies(catalog, "farm.lake", 2, 0,
                1200, WeatherKind.Rain, seed);
            Assert.True(rain.MatchesRegion("farm.lake"));
            Assert.True(rain.MatchesDepth(2));
            Assert.True(rain.MatchesSeason(0));
            Assert.True(rain.MatchesWeather(WeatherKind.Rain));
            Assert.True(rain.MatchesTime(1200));

            FishingSpeciesDefinition pond = FishingEncounterRules.SelectSpecies(catalog, "farm.eastPond", 1, 0,
                600, WeatherKind.Sunny, seed);
            Assert.True(pond.MatchesRegion("farm.eastPond"));
            Assert.True(pond.MatchesDepth(1));
            Assert.True(pond.MatchesSeason(0));
            Assert.True(pond.MatchesTime(600));
            Assert.True(pond.MatchesWeather(WeatherKind.Sunny));
        }

        // Mesmo fora de horário/clima, a seleção é estrita (carp/lixo/algas sem restrição) e
        // nunca devolve uma espécie inelegível.
        FishingSpeciesDefinition midnight = FishingEncounterRules.SelectSpecies(catalog, "farm.lake", 2, 0,
            0, WeatherKind.Snow, 42);
        Assert.True(midnight.MatchesRegion("farm.lake"));
        Assert.True(midnight.MatchesDepth(2));
        Assert.True(midnight.MatchesSeason(0));
        Assert.True(midnight.MatchesTime(0));
        Assert.True(midnight.MatchesWeather(WeatherKind.Snow));

        // Sem nenhum candidato estrito, o seletor falha em vez de ignorar horário/clima.
        FishingCatalog strictOnly = FishingTestData.Catalog(doc =>
        {
            JsonArray regions = doc["regions"]!.AsArray();
            regions.RemoveAt(1);
            doc["baits"] = new JsonArray();
            foreach (JsonNode? rod in doc["rods"]!.AsArray())
                rod!["allowedBaits"] = new JsonArray();
            JsonArray species = doc["species"]!.AsArray();
            JsonNode bass = species.First(node => (string?)node!["itemId"] == "bass")!.DeepClone();
            species.Clear();
            species.Add(bass);
        });
        Assert.Throws<InvalidOperationException>(() =>
            FishingEncounterRules.SelectSpecies(strictOnly, "farm.lake", 2, 1, 1200, WeatherKind.Sunny, 7));
        Assert.Equal("bass", FishingEncounterRules.SelectSpecies(strictOnly, "farm.lake", 2, 0, 600,
            WeatherKind.Sunny, 7).ItemId);
        Assert.Throws<InvalidOperationException>(() =>
            FishingEncounterRules.SelectSpecies(strictOnly, "farm.lake", 1, 0, 600, WeatherKind.Sunny, 7));

        // Profundidade máxima opcional restringe a faixa [minDepth, maxDepth].
        FishingCatalog bounded = FishingTestData.Catalog(doc =>
        {
            JsonNode bass = doc["species"]!.AsArray().First(node => (string?)node!["itemId"] == "bass")!;
            bass["maxDepth"] = 3;
        });
        Assert.True(bounded.TryGetSpecies("bass", out FishingSpeciesDefinition? limited));
        Assert.True(limited!.MatchesDepth(2));
        Assert.True(limited.MatchesDepth(3));
        Assert.False(limited.MatchesDepth(4));
        Assert.False(limited.MatchesDepth(1));
        Assert.Throws<JsonException>(() => FishingTestData.Catalog(doc =>
        {
            JsonNode bass = doc["species"]!.AsArray().First(node => (string?)node!["itemId"] == "bass")!;
            bass["maxDepth"] = 1;
        }));
        Assert.Throws<JsonException>(() => FishingTestData.Catalog(doc =>
        {
            JsonNode bass = doc["species"]!.AsArray().First(node => (string?)node!["itemId"] == "bass")!;
            bass["maxDepth"] = -1;
        }));

        // Seed fixa com o mesmo resultado sempre.
        Assert.Equal(
            FishingEncounterRules.SelectSpecies(catalog, "farm.lake", 4, 2, 1200, WeatherKind.Rain, 777).ItemId,
            FishingEncounterRules.SelectSpecies(catalog, "farm.lake", 4, 2, 1200, WeatherKind.Rain, 777).ItemId);
    }

    [Fact]
    public void WeatherAndTimeFiltersActuallyChangeAvailableSpecies()
    {
        FishingCatalog catalog = FishingTestData.Catalog();
        var sunnyIds = new HashSet<string>();
        var rainIds = new HashSet<string>();
        for (ulong seedIndex = 1; seedIndex <= 200; seedIndex++)
        {
            ulong seed = DeterministicRandom.DeriveSeed(1234, 0, seedIndex);
            sunnyIds.Add(FishingEncounterRules.SelectSpecies(catalog, "farm.lake", 4, 2, 1200,
                WeatherKind.Sunny, seed).ItemId);
            rainIds.Add(FishingEncounterRules.SelectSpecies(catalog, "farm.lake", 4, 2, 1200,
                WeatherKind.Rain, seed).ItemId);
        }
        Assert.DoesNotContain("eel", sunnyIds);
        Assert.DoesNotContain("catfish", sunnyIds);
        Assert.Contains("eel", rainIds);
        Assert.Contains("catfish", rainIds);
    }

    [Fact]
    public void BiteSizeAndQualityRollsFollowRules()
    {
        FishingCatalog catalog = FishingTestData.Catalog();
        FishingMinigameRules rules = catalog.Minigame;
        Assert.Equal(FishingEncounterRules.RollBiteSeconds(rules, 55, 1.0),
            FishingEncounterRules.RollBiteSeconds(rules, 55, 1.0));
        Assert.InRange(FishingEncounterRules.RollBiteSeconds(rules, 55, 1.0),
            rules.BaseBiteMinSeconds, rules.BaseBiteMaxSeconds);
        Assert.InRange(FishingEncounterRules.RollBiteSeconds(rules, 55, 0.01),
            0.5, rules.BaseBiteMaxSeconds * 0.25 + 0.001);
        Assert.InRange(FishingEncounterRules.RollBiteSeconds(rules, 55, 100.0),
            0.5, rules.BaseBiteMaxSeconds * 4.0);
        Assert.True(FishingEncounterRules.RollBiteSeconds(rules, 55, 0.75)
            < FishingEncounterRules.RollBiteSeconds(rules, 55, 1.0) || rules.BaseBiteMinSeconds == rules.BaseBiteMaxSeconds);

        FishingSpeciesDefinition pike = catalog.Species.Single(entry => entry.ItemId == "pike");
        FishingSpeciesDefinition carp = catalog.Species.Single(entry => entry.ItemId == "carp");
        FishingSpeciesDefinition boot = catalog.Species.Single(entry => entry.ItemId == "oldBoot");
        for (ulong seed = 1; seed <= 30; seed++)
        {
            double size = FishingEncounterRules.RollSize(pike, seed * 7919);
            Assert.InRange(size, pike.MinSizeCm, pike.MaxSizeCm);
            Assert.Equal(Math.Round(size, 1, MidpointRounding.AwayFromZero), size);
            Assert.Equal(0, FishingEncounterRules.RollSize(boot, seed * 7919));
        }

        // Qualidade base por tamanho: <55% Normal, >=55% Prata, >=85% Ouro; nunca promove Normal.
        Assert.Equal(CropQuality.Normal, FishingEncounterRules.ComputeBaseQuality(45, boot));
        Assert.Equal(CropQuality.Normal, FishingEncounterRules.ComputeBaseQuality(45, pike));
        Assert.Equal(CropQuality.Silver, FishingEncounterRules.ComputeBaseQuality(78, pike));
        Assert.Equal(CropQuality.Gold, FishingEncounterRules.ComputeBaseQuality(90, pike));
        Assert.Equal(CropQuality.Normal, FishingEncounterRules.ComputeQuality(true, 45, pike));
        Assert.Equal(CropQuality.Normal, FishingEncounterRules.ComputeQuality(true, 45, boot));
        Assert.Equal(CropQuality.Silver, FishingEncounterRules.ComputeQuality(false, 78, pike));
        Assert.Equal(CropQuality.Gold, FishingEncounterRules.ComputeQuality(true, 78, pike));
        Assert.Equal(CropQuality.Gold, FishingEncounterRules.ComputeQuality(false, 90, pike));
        Assert.Equal(CropQuality.Iridium, FishingEncounterRules.ComputeQuality(true, 90, pike));
        Assert.Equal(CropQuality.Silver, FishingEncounterRules.ComputeBaseQuality(50, carp));
        Assert.Equal(CropQuality.Gold, FishingEncounterRules.ComputeQuality(true, 50, carp));
        Assert.Equal(CropQuality.Gold, FishingEncounterRules.ComputeBaseQuality(57, carp));
        Assert.Equal(CropQuality.Iridium, FishingEncounterRules.ComputeQuality(true, 57, carp));
        Assert.Equal(CropQuality.Normal, FishingEncounterRules.ComputeQuality(true, 50,
            carp with { MinSizeCm = 50, MaxSizeCm = 50 }));

        // Raridade afeta a chance de seleção, não a qualidade.
        Assert.Equal(FishingEncounterRules.ComputeQuality(true, 78, pike),
            FishingEncounterRules.ComputeQuality(true, 78, pike with { Rarity = "special" }));
        Assert.Equal(FishingEncounterRules.ComputeBaseQuality(57, carp),
            FishingEncounterRules.ComputeBaseQuality(57, carp with { Rarity = "special" }));
    }

    [Fact]
    public void TreasureAndCrabPotLootAreDeterministicAndFiltered()
    {
        FishingCatalog catalog = FishingTestData.Catalog();
        string first = FishingEncounterRules.SelectTreasure(catalog, 0, WeatherKind.Sunny, 123);
        Assert.Equal(first, FishingEncounterRules.SelectTreasure(catalog, 0, WeatherKind.Sunny, 123));
        Assert.Contains(catalog.TreasureLoot, entry => entry.ItemId == first);

        int caughtCount = 0;
        bool sawSunfish = false;
        bool sawPerch = false;
        for (int day = 1; day <= 400; day++)
        {
            string spring = FishingEncounterRules.SelectCrabPotLoot(catalog.CrabPot, day, "farm", 15, 49,
                catalog.WorldSeed, seasonIndex: 0, WeatherKind.Sunny, out bool caughtSpring);
            string springAgain = FishingEncounterRules.SelectCrabPotLoot(catalog.CrabPot, day, "farm", 15, 49,
                catalog.WorldSeed, 0, WeatherKind.Sunny, out bool caughtAgain);
            Assert.Equal(spring, springAgain);
            Assert.Equal(caughtSpring, caughtAgain);
            if (caughtSpring)
            {
                caughtCount++;
                Assert.Contains(catalog.CrabPot.Loot, entry => entry.ItemId == spring);
                if (spring == "sunfish") sawSunfish = true;
                Assert.NotEqual("perch", spring);
            }
            else
            {
                Assert.Equal(string.Empty, spring);
            }
            string winter = FishingEncounterRules.SelectCrabPotLoot(catalog.CrabPot, day, "farm", 15, 49,
                catalog.WorldSeed, 3, WeatherKind.Snow, out bool caughtWinter);
            if (caughtWinter)
            {
                Assert.Contains(catalog.CrabPot.Loot, entry => entry.ItemId == winter);
                if (winter == "perch") sawPerch = true;
                Assert.NotEqual("sunfish", winter);
            }
        }
        Assert.InRange(caughtCount, 200, 320);
        Assert.True(sawSunfish);
        Assert.True(sawPerch);
    }

    [Fact]
    public void MinigameIsDeterministicAndRespondsToHoldInput()
    {
        FishingCatalog catalog = FishingTestData.Catalog();
        FishingSpeciesDefinition carp = catalog.Species.Single(entry => entry.ItemId == "carp");

        // Como no Stardew, barra e peixe começam no fundo, já dentro da zona (sem miss inicial).
        var rising = new FishingMinigame(1001, catalog.Minigame, carp, 0, 1);
        double startBar = rising.BarY;
        Assert.Equal(1 - rising.BarSize / 2, startBar, 6);
        Assert.Equal(0.95, rising.FishY, 6);
        Assert.True(Math.Abs(rising.FishY - rising.BarY)
            <= rising.BarSize / 2 + catalog.Minigame.FishHalfSize);
        Assert.Equal(0, rising.MissedSteps);
        for (int step = 0; step < 10; step++) rising.Step(true);
        Assert.True(rising.BarY < startBar);
        Assert.True(rising.BarY >= rising.BarSize / 2);
        Assert.Equal(10, rising.Steps);

        // Segurar sobe a barra; soltar depois a derruba por gravidade.
        var falling = new FishingMinigame(1001, catalog.Minigame, carp, 0, 1);
        for (int step = 0; step < 10; step++) falling.Step(true);
        double raised = falling.BarY;
        for (int step = 0; step < 30; step++) falling.Step(false);
        Assert.True(falling.BarY > raised);

        // Mesma seed + mesmos passos produz exatamente o mesmo estado e resultado.
        var left = new FishingMinigame(4242, catalog.Minigame, carp, 0.02, 0.8);
        var right = new FishingMinigame(4242, catalog.Minigame, carp, 0.02, 0.8);
        for (int step = 0; step < 400 && !left.IsFinished; step++)
        {
            bool held = (step / 8) % 2 == 0;
            left.Step(held);
            right.Step(held);
            Assert.Equal(left.BarY, right.BarY);
            Assert.Equal(left.FishY, right.FishY);
            Assert.Equal(left.Progress, right.Progress);
        }
        Assert.Equal(left.Result, right.Result);
        Assert.Equal(0.24 + 0.02, left.BarSize, 6);

        // Passos incompletos via Update(TimeSpan) e HoldInputTracker são determinísticos.
        var tracker = new HoldInputTracker<DemoAction>();
        var updated = new FishingMinigame(7, catalog.Minigame, carp, 0, 1);
        for (int frame = 0; frame < 40 && !updated.IsFinished; frame++)
        {
            bool held = frame % 5 < 2;
            tracker.Update(DemoAction.UseTool, TimeSpan.FromMilliseconds(16), held);
            updated.Update(TimeSpan.FromMilliseconds(16), tracker);
        }
        Assert.True(updated.Steps > 0);
    }

    [Fact]
    public void MinigameCanBeCapturedPerfectlyAndTimesOutWithCustomRules()
    {
        FishingCatalog catalog = FishingTestData.Catalog();
        FishingSpeciesDefinition carp = catalog.Species.Single(entry => entry.ItemId == "carp");
        FishingSpeciesDefinition boot = catalog.Species.Single(entry => entry.ItemId == "oldBoot");

        // Controlador determinístico persegue o alvo do peixe: segura para subir (BarY diminui),
        // solta para descer, com antecipação da velocidade para permanecer na zona.
        FishingMinigameResult Play(FishingSpeciesDefinition species, ulong seed)
        {
            var game = new FishingMinigame(seed, catalog.Minigame, species, 0.05, 0.8,
                catalog.GetBehavior(species.Behavior));
            int safety = 0;
            while (!game.IsFinished && safety++ < 10000)
            {
                double error = game.BarY - game.FishTargetY;
                bool held = error + game.BarVelocity * 0.12 > 0;
                game.Step(held);
            }
            Assert.True(game.IsFinished);
            return game.Result;
        }

        ulong perfectSeed = 0;
        for (ulong seed = 1; seed <= 500; seed++)
        {
            FishingMinigameResult candidate = Play(carp, seed);
            if (!candidate.Captured || !candidate.Perfect || candidate.TimedOut) continue;
            perfectSeed = seed;
            break;
        }
        Assert.NotEqual(0UL, perfectSeed);
        FishingMinigameResult first = Play(carp, perfectSeed);
        FishingMinigameResult second = Play(carp, perfectSeed);
        Assert.Equal(first, second);
        Assert.True(first.Captured);
        Assert.True(first.Perfect);
        Assert.False(first.TimedOut);
        CropQuality quality = FishingEncounterRules.ComputeQuality(first.Perfect, 50, carp);
        Assert.Equal(CropQuality.Gold, quality);

        // Regras customizadas com ganho/perda ínfimos forçam o timeout de 5s sem captura.
        FishingCatalog slow = FishingTestData.Catalog(doc =>
        {
            JsonObject minigame = doc["minigame"]!.AsObject();
            minigame["timeoutSeconds"] = 5;
            minigame["baseGainPerSecond"] = 0.01;
            minigame["baseLossPerSecond"] = 0.01;
            minigame["treasureChance"] = 0.9;
        });
        var timed = new FishingMinigame(88, slow.Minigame, boot, 0, 1);
        while (!timed.IsFinished)
        {
            bool held = timed.BarY - timed.FishY + timed.BarVelocity * 0.18 > 0;
            timed.Step(held);
        }
        Assert.True(timed.TimedOut);
        Assert.False(timed.Captured);
        Assert.True(timed.ElapsedSeconds >= slow.Minigame.TimeoutSeconds);
        Assert.True(timed.ElapsedSeconds <= slow.Minigame.TimeoutSeconds + slow.Minigame.StepMilliseconds / 1000.0 + 1e-9);
    }

    [Fact]
    public void MinigameProgressUsesStardewRatesAndFirstFishGrace()
    {
        FishingCatalog catalog = FishingTestData.Catalog();
        Assert.Equal(0.12, catalog.Minigame.BaseGainPerSecond, 6);
        Assert.Equal(0.18, catalog.Minigame.BaseLossPerSecond, 6);
        FishingSpeciesDefinition carp = catalog.Species.Single(entry => entry.ItemId == "carp");
        double dt = catalog.Minigame.StepMilliseconds / 1000.0;

        var regular = new FishingMinigame(1001, catalog.Minigame, carp, 0, 0.5);
        Assert.Equal(0.3, regular.Progress, 6);
        double before = regular.Progress;
        regular.Step(false);
        Assert.Equal(before + 0.12 * dt, regular.Progress, 9);
        for (int step = 0; step < 60; step++) regular.Step(true);
        Assert.False(regular.IsFinished);
        Assert.True(Math.Abs(regular.BarY - regular.FishY)
            > regular.BarSize / 2 + catalog.Minigame.FishHalfSize);
        before = regular.Progress;
        regular.Step(true);
        Assert.Equal(before - 0.18 * 0.5 * dt, regular.Progress, 9);

        var first = new FishingMinigame(1001, catalog.Minigame, carp, 0, 0.5,
            firstCatch: true);
        Assert.Equal(0.1, first.Progress, 6);
        before = first.Progress;
        first.Step(false);
        Assert.Equal(before + 0.12 * dt, first.Progress, 9);
        for (int step = 0; step < 60; step++) first.Step(true);
        Assert.False(first.IsFinished);
        Assert.True(Math.Abs(first.BarY - first.FishY)
            > first.BarSize / 2 + catalog.Minigame.FishHalfSize);
        before = first.Progress;
        first.Step(true);
        Assert.Equal(before, first.Progress, 9);
    }

    [Fact]
    public void MinigameCollectsTreasureByHoldingBarOverTreasure()
    {
        FishingCatalog catalog = FishingTestData.Catalog(doc =>
        {
            JsonObject minigame = doc["minigame"]!.AsObject();
            minigame["timeoutSeconds"] = 20;
            minigame["baseGainPerSecond"] = 0.05;
            minigame["baseLossPerSecond"] = 0.05;
            minigame["treasureChance"] = 0.9;
        });
        FishingSpeciesDefinition carp = catalog.Species.Single(entry => entry.ItemId == "carp");
        ulong seed = 1;
        var game = new FishingMinigame(seed, catalog.Minigame, carp, 0, 1);
        while (!game.TreasureScheduled && seed < 200)
            game = new FishingMinigame(++seed, catalog.Minigame, carp, 0, 1);
        Assert.True(game.TreasureScheduled);
        Assert.False(game.TreasurePresent);
        Assert.InRange(game.TreasureAppearDelaySeconds, 1.0, 3.0);

        double appearedAt = -1;
        double collectedAt = -1;
        // Antes do baú surgir, persegue o peixe; depois alinha ao baú e então volta ao peixe.
        while (!game.IsFinished)
        {
            double target = !game.TreasureCollected && game.TreasurePresent ? game.TreasureY : game.FishY;
            bool held = game.BarY - target + game.BarVelocity * 0.18 > 0;
            game.Step(held);
            if (game.TreasurePresent && !game.TreasureCollected && appearedAt < 0)
                appearedAt = game.ElapsedSeconds;
            if (game.TreasureCollected && collectedAt < 0) collectedAt = game.ElapsedSeconds;
        }
        Assert.True(game.TreasureCollected);
        Assert.True(game.IsFinished);
        Assert.InRange(appearedAt, 1.0, 3.0 + 0.05);
        Assert.True(collectedAt - appearedAt >= catalog.Minigame.TreasureHoldSeconds - 0.001,
            $"O baú exigiu apenas {collectedAt - appearedAt:0.000}s sobreposto.");
    }

    [Fact]
    public void MinigameTreasureProgressDecaysInsteadOfResettingWhenBarLeaves()
    {
        FishingCatalog catalog = FishingTestData.Catalog(doc =>
        {
            JsonObject minigame = doc["minigame"]!.AsObject();
            minigame["timeoutSeconds"] = 30;
            minigame["baseGainPerSecond"] = 0.01;
            minigame["baseLossPerSecond"] = 0.01;
            minigame["treasureChance"] = 0.9;
            minigame["treasureHoldSeconds"] = 1.0;
            minigame["treasureWindowSeconds"] = 20.0;
        });
        FishingSpeciesDefinition carp = catalog.Species.Single(entry => entry.ItemId == "carp");
        ulong seed = 1;
        var game = new FishingMinigame(seed, catalog.Minigame, carp, 0, 1);
        while (!game.TreasureScheduled && seed < 200)
            game = new FishingMinigame(++seed, catalog.Minigame, carp, 0, 1);
        Assert.True(game.TreasureScheduled);

        while (!game.IsFinished && !game.TreasurePresent)
        {
            bool held = game.BarY - game.FishY + game.BarVelocity * 0.18 > 0;
            game.Step(held);
        }
        Assert.True(game.TreasurePresent);
        while (!game.IsFinished && game.TreasureProgress < 0.5)
        {
            bool held = game.BarY - game.TreasureY + game.BarVelocity * 0.12 > 0;
            game.Step(held);
        }
        Assert.InRange(game.TreasureProgress, 0.5, 0.99);

        double awayTarget = game.TreasureY < 0.5 ? 0.95 : 0.05;
        int guard = 0;
        while (!game.IsFinished
            && Math.Abs(game.BarY - game.TreasureY) <= game.BarSize / 2 + 0.03 && guard++ < 100)
        {
            bool held = game.BarY - awayTarget + game.BarVelocity * 0.12 > 0;
            game.Step(held);
        }
        double separated = game.TreasureProgress;
        Assert.True(separated > 0);
        for (int step = 0; step < 5 && !game.IsFinished; step++)
        {
            bool held = game.BarY - awayTarget + game.BarVelocity * 0.12 > 0;
            game.Step(held);
        }
        Assert.True(game.TreasureProgress > 0 && game.TreasureProgress < separated,
            $"Progresso deveria decair sem zerar ({separated:0.000} -> {game.TreasureProgress:0.000}).");

        while (!game.IsFinished && !game.TreasureCollected)
        {
            bool held = game.BarY - game.TreasureY + game.BarVelocity * 0.12 > 0;
            game.Step(held);
        }
        Assert.True(game.TreasureCollected);
        Assert.Equal(1.0, game.TreasureProgress, 6);
    }

    [Fact]
    public void FishingStateAggregatesRecordsAndCounters()
    {
        FishingState state = FishingState.CreateEmpty();
        Assert.Empty(state.Records);
        Assert.Empty(state.CrabPots);
        Assert.Equal(1, state.PeekNextEncounterCounter);
        Assert.Equal(1, state.CommitNextEncounter());
        Assert.Equal(2, state.PeekNextEncounterCounter);
        Assert.Equal(2, state.CommitNextEncounter());
        Assert.Equal(2, state.EncounterCounter);

        state.RecordCatch("carp", 30.5, CropQuality.Silver);
        state.RecordCatch("carp", 44.2, CropQuality.Normal);
        state.RecordCatch("carp", 28, CropQuality.Iridium);
        FishingCatchRecord record = state.Records["carp"];
        Assert.Equal(3, record.CaughtCount);
        Assert.Equal(44.2, record.LargestSizeCm);
        Assert.Equal(CropQuality.Iridium, record.BestQuality);

        Assert.Throws<ArgumentOutOfRangeException>(() => state.RecordCatch("carp", double.NaN, CropQuality.Normal));
        Assert.Throws<ArgumentOutOfRangeException>(() => state.RecordCatch("carp", 10, (CropQuality)99));
    }

    [Fact]
    public void FishingStateCrabPotsEnforceLimitAndAdvanceDayDeterministically()
    {
        FishingState state = FishingState.CreateEmpty();
        Assert.True(state.TryAddCrabPot("farm", 15, 49));
        Assert.False(state.TryAddCrabPot("farm", 15, 49));
        Assert.NotNull(state.FindPot("farm", 15, 49));
        Assert.Null(state.FindPot("farm", 15, 50));
        for (int index = 1; index < FishingSaveData.MaximumCrabPots; index++)
            Assert.True(state.TryAddCrabPot("farm", index, 60));
        Assert.Equal(FishingSaveData.MaximumCrabPots, state.CrabPots.Count);
        Assert.False(state.TryAddCrabPot("farm", 999, 60));
        Assert.Throws<ArgumentException>(() => state.TryAddCrabPot("", 0, 0));

        FishingCatalog catalog = FishingTestData.Catalog();
        var single = FishingState.CreateEmpty();
        Assert.True(single.TryAddCrabPot("farm", 15, 49, "farm.lake", 1, out CrabPotState? added));
        Assert.NotNull(added);
        Assert.Equal(CrabPotPhase.Empty, single.FindPot("farm", 15, 49)!.Phase);
        Assert.False(single.TryBaitCrabPot("farm", 15, 49, "missingBait", catalog));

        // Covo vazio sem isca não processa e não altera o estado original.
        FishingState unbated = single.AdvanceDay(catalog, 1, 0, WeatherKind.Sunny);
        Assert.Equal(CrabPotPhase.Empty, unbated.CrabPots[0].Phase);
        Assert.Null(unbated.CrabPots[0].PendingItemId);
        Assert.Equal(-1, unbated.CrabPots[0].LastProcessedDay);

        Assert.True(single.TryBaitCrabPot("farm", 15, 49, "bait", catalog));
        Assert.False(single.TryBaitCrabPot("farm", 15, 49, "bait", catalog));
        Assert.Equal(CrabPotPhase.Waiting, single.FindPot("farm", 15, 49)!.Phase);
        Assert.Equal("bait", single.FindPot("farm", 15, 49)!.BaitItemId);

        FishingState current = single;
        FishingState? caughtState = null;
        long caughtDay = 0;
        for (long day = 1; day <= 100 && caughtState is null; day++)
        {
            if (current.CrabPots[0].Phase == CrabPotPhase.Empty)
                Assert.True(current.TryBaitCrabPot("farm", 15, 49, "bait", catalog));
            FishingState next = current.AdvanceDay(catalog, day, 0, WeatherKind.Sunny);
            Assert.Equal(CrabPotPhase.Waiting, current.CrabPots[0].Phase);
            Assert.Null(current.CrabPots[0].PendingItemId);
            Assert.Equal(day, next.CrabPots[0].LastProcessedDay);
            if (next.CrabPots[0].PendingItemId is not null)
            {
                caughtState = next;
                caughtDay = day;
                Assert.Equal(CrabPotPhase.Ready, next.CrabPots[0].Phase);
                Assert.Null(next.CrabPots[0].BaitItemId);
                Assert.Equal(1, next.CrabPots[0].PendingQuantity);
            }
            else
            {
                Assert.Equal(CrabPotPhase.Empty, next.CrabPots[0].Phase);
                Assert.Null(next.CrabPots[0].BaitItemId);
            }
            current = next;
        }
        Assert.NotNull(caughtState);
        string loot = caughtState!.CrabPots[0].PendingItemId!;
        Assert.Contains(catalog.CrabPot.Loot, entry => entry.ItemId == loot);
        // Pronto não reprocessa nem consome nova isca no mesmo dia ou em dias seguintes.
        FishingState repeated = caughtState.AdvanceDay(catalog, caughtDay, 0, WeatherKind.Sunny);
        Assert.Equal(loot, repeated.CrabPots[0].PendingItemId);
        Assert.Equal(caughtDay, repeated.CrabPots[0].LastProcessedDay);
        FishingState later = caughtState.AdvanceDay(catalog, caughtDay + 1, 0, WeatherKind.Sunny);
        Assert.Equal(loot, later.CrabPots[0].PendingItemId);
        Assert.True(caughtState.ClearPotPending("farm", 15, 49));
        Assert.Null(caughtState.CrabPots[0].PendingItemId);
        Assert.Equal(CrabPotPhase.Empty, caughtState.CrabPots[0].Phase);
        Assert.False(caughtState.ClearPotPending("farm", 15, 49));
        Assert.Equal(CrabPotPhase.Empty,
            caughtState.AdvanceDay(catalog, caughtDay + 2, 0, WeatherKind.Sunny).CrabPots[0].Phase);

        // Loot pendente existente não é sobrescrito no dia seguinte.
        var savedPending = FishingState.Restore(new FishingSaveData
        {
            Records = [],
            CrabPots = [new CrabPotSaveData { MapId = "farm", X = 15, Y = 49, PendingItemId = "carp" }],
        }, catalog, FishingTestData.Resolver(catalog), Items);
        FishingState nextDay = savedPending.AdvanceDay(catalog, 999, 0, WeatherKind.Sunny);
        Assert.Equal("carp", nextDay.CrabPots[0].PendingItemId);
        Assert.Equal(CrabPotPhase.Ready, nextDay.CrabPots[0].Phase);
    }

    [Fact]
    public void FishingStateRoundTripsAndRestoreValidatesPersistedData()
    {
        FishingCatalog catalog = FishingTestData.Catalog();
        var resolver = FishingTestData.Resolver(catalog);
        FishingState state = FishingState.CreateEmpty();
        state.CommitNextEncounter();
        state.RecordCatch("carp", 41.7, CropQuality.Gold);
        state.RecordCatch("moonfish", 88.3, CropQuality.Iridium);
        Assert.True(state.TryAddCrabPot("farm", 15, 49));

        FishingSaveData saved = state.Capture();
        FishingState restored = FishingState.Restore(saved, catalog, resolver, Items);
        Assert.Equal(1, restored.EncounterCounter);
        Assert.Equal(1, restored.PeekNextEncounterCounter - 1);
        Assert.Equal(state.Records["carp"], restored.Records["carp"]);
        Assert.Equal(state.Records["moonfish"], restored.Records["moonfish"]);
        Assert.Equal(state.CrabPots[0].MapId, restored.CrabPots[0].MapId);
        Assert.Equal(state.CrabPots[0].X, restored.CrabPots[0].X);
        Assert.Equal(state.CrabPots[0].Y, restored.CrabPots[0].Y);
        Assert.Null(restored.CrabPots[0].PendingItemId);

        Assert.Empty(FishingState.Restore(null, catalog, resolver, Items).Records);
        Assert.Empty(FishingState.Restore(null, catalog, resolver, Items).CrabPots);

        FishingSaveData Valid() => new()
        {
            Records = [new FishingCatchRecordSaveData
            {
                ItemId = "carp", CaughtCount = 1, LargestSizeCm = 30, BestQuality = CropQuality.Normal,
            }],
            EncounterCounter = 1,
            CrabPots = [new CrabPotSaveData { MapId = "farm", X = 15, Y = 49 }],
        };
        _ = FishingState.Restore(Valid(), catalog, resolver, Items);

        Assert.Throws<InvalidDataException>(() => FishingState.Restore(Valid() with { Records = null },
            catalog, resolver, Items));
        Assert.Throws<InvalidDataException>(() => FishingState.Restore(Valid() with { CrabPots = null },
            catalog, resolver, Items));
        Assert.Throws<InvalidDataException>(() => FishingState.Restore(Valid() with { EncounterCounter = -1 },
            catalog, resolver, Items));
        Assert.Throws<InvalidDataException>(() => FishingState.Restore(Valid() with
        {
            Records = [new FishingCatchRecordSaveData { ItemId = "carp", CaughtCount = 0 },
                new FishingCatchRecordSaveData { ItemId = "carp", CaughtCount = 1 }],
        }, catalog, resolver, Items));
        Assert.Throws<InvalidDataException>(() => FishingState.Restore(Valid() with
        {
            Records = [new FishingCatchRecordSaveData { ItemId = "oldBoot", CaughtCount = 1 }],
        }, catalog, resolver, Items));
        Assert.Throws<InvalidDataException>(() => FishingState.Restore(Valid() with
        {
            Records = [new FishingCatchRecordSaveData { ItemId = "carp", CaughtCount = 1, LargestSizeCm = 999 }],
        }, catalog, resolver, Items));
        Assert.Throws<InvalidDataException>(() => FishingState.Restore(Valid() with
        {
            Records = [new FishingCatchRecordSaveData
            {
                ItemId = "carp", CaughtCount = 1, BestQuality = (CropQuality)99,
            }],
        }, catalog, resolver, Items));
        Assert.Throws<InvalidDataException>(() => FishingState.Restore(Valid() with
        {
            CrabPots = [new CrabPotSaveData { MapId = "farm", X = 15, Y = 60 }],
        }, catalog, resolver, Items));
        Assert.Throws<InvalidDataException>(() => FishingState.Restore(Valid() with
        {
            CrabPots = [new CrabPotSaveData { MapId = "farm", X = 0, Y = 0 }],
        }, catalog, resolver, Items));
        Assert.Throws<InvalidDataException>(() => FishingState.Restore(Valid() with
        {
            CrabPots = [new CrabPotSaveData { MapId = "farm", X = 15, Y = 49, PendingItemId = "bait" }],
        }, catalog, resolver, Items));
        Assert.Throws<InvalidDataException>(() => FishingState.Restore(Valid() with
        {
            CrabPots = [new CrabPotSaveData { MapId = "farm", X = 15, Y = 49 },
                new CrabPotSaveData { MapId = "farm", X = 15, Y = 49 }],
        }, catalog, resolver, Items));
    }

    [Fact]
    public void FishingTransactionsConsumeAndGrantAtomicallyWithQuality()
    {
        var inventory = Inventory.CreateStarting(Items);
        Assert.Equal(12, inventory.Slots.Count);
        Assert.Equal(0, inventory.Count("bambooRod"));
        Assert.Equal(1, inventory.Add("bambooRod", 1, Items));
        Assert.Equal(0, inventory.Add("bambooRod", 1, Items));
        Assert.Equal(0, inventory.Add("fiberglassRod", 2, Items));
        Assert.Equal(1, inventory.Add("fiberglassRod", 1, Items));
        Assert.Equal(0, inventory.Add("fiberglassRod", 1, Items));
        Assert.Equal(2, inventory.Add("bait", 2, Items));
        Assert.True(FishingTransaction.TryConsume(inventory, Items, "bait", 1));
        Assert.Equal(1, inventory.Count("bait"));
        long before = inventory.Revision;
        Assert.False(FishingTransaction.TryConsume(inventory, Items, "bait", 5));
        Assert.False(FishingTransaction.TryConsume(inventory, Items, "missing", 1));
        Assert.Equal(before, inventory.Revision);
        Assert.Equal(1, inventory.Count("bait"));

        Assert.True(FishingTransaction.TryGrant(inventory, Items,
            [new FishingGrant("carp", 1, CropQuality.Gold)]));
        InventorySlot goldSlot = inventory.Slots.Single(slot => slot.ItemId == "carp");
        Assert.Equal(CropQuality.Gold, goldSlot.Quality);
        Assert.Equal(1, goldSlot.Quantity);

        // Adicionar a mesma espécie em outra qualidade usa slot/qualidade corretos.
        Assert.True(FishingTransaction.TryGrant(inventory, Items,
            [new FishingGrant("carp", 2, CropQuality.Normal)]));
        Assert.Equal(2, inventory.Slots.Count(slot => slot.ItemId == "carp"));
        Assert.Equal(3, inventory.Count("carp"));

        // Grant inválido não muta nada (rollback lógico antes da publicação).
        long revision = inventory.Revision;
        Assert.False(FishingTransaction.TryGrant(inventory, Items,
            [new FishingGrant("carp", 1), new FishingGrant("missing", 1)]));
        Assert.Equal(revision, inventory.Revision);
        Assert.False(FishingTransaction.TryGrant(inventory, Items,
            [new FishingGrant("carp", 0)]));
        Assert.False(FishingTransaction.CanGrant(inventory, Items,
            [new FishingGrant("sunfish", 1), new FishingGrant("missing", 1)]));

        // Inventário lotado: CanGrant/TryGrant falham sem alterar o inventário.
        var slots = new InventorySlotSaveData[Inventory.SlotCount];
        ItemDefinition wood = Items.Items.First(item => !item.UsesSingleSlot);
        for (int index = 0; index < slots.Length; index++)
            slots[index] = new InventorySlotSaveData { ItemId = wood.Id, Quantity = wood.MaxStack };
        Inventory full = Inventory.Restore(new InventorySaveData { Slots = slots }, Items);
        Assert.False(FishingTransaction.CanGrant(full, Items, [new FishingGrant("bass", 1)]));
        long fullRevision = full.Revision;
        Assert.False(FishingTransaction.TryGrant(full, Items, [new FishingGrant("bass", 1)]));
        Assert.Equal(fullRevision, full.Revision);
        Assert.Equal(0, full.Count("bass"));
        Assert.True(FishingTransaction.TryConsume(full, Items, wood.Id, wood.MaxStack));
        Assert.True(FishingTransaction.CanGrant(full, Items, [new FishingGrant("bass", 1)]));
        Assert.True(FishingTransaction.TryGrant(full, Items, [new FishingGrant("bass", 1)]));
        Assert.Equal(1, full.Count("bass"));
    }

    [Fact]
    public void FishingEconomicsPricesCatchQualityAndKeepsTrashPositive()
    {
        EconomyPricing pricing = EconomyTestData.ProductionPricing();
        long normal = pricing.GetSellPrice(Items, "carp");
        long silver = pricing.GetSellPrice(Items, "carp", CropQuality.Silver);
        long gold = pricing.GetSellPrice(Items, "carp", CropQuality.Gold);
        long iridium = pricing.GetSellPrice(Items, "carp", CropQuality.Iridium);
        Assert.True(normal > 0);
        Assert.True(silver > normal);
        Assert.True(gold >= silver);
        Assert.True(iridium >= gold);
        Assert.True(pricing.GetSellPrice(Items, "oldBoot") >= 1);
        Assert.True(pricing.GetSellPrice(Items, "bambooRod") >= 1);
        Assert.Equal(pricing.GetSellPrice(Items, "carp"), pricing.GetSellPrice(Items, "carp", CropQuality.Normal));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            pricing.GetSellPrice(Items, "oldBoot", CropQuality.Gold));
    }

    [Fact]
    public void FishingSaveDataIsAdditiveAndRejectsExplicitNull()
    {
        string directory = Path.Combine("/tmp/opencode", "ccchaos-30-fishing-save-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var store = new JsonSaveStore<DemoSaveData>(new TestLocation(directory), "save.json", version: 1);
            DemoSaveData CreateData() => new()
            {
                AreaId = "farm",
                Player = new EntityState("player", 32, 32),
                Npcs = [],
                Audio = new DemoAudioSettings { MusicVolume = 0.1f, EffectsVolume = 0.35f, Muted = false },
                Areas = [],
                ContentRevision = DemoSaveData.CurrentContentRevision,
                WorldTime = new SimulationClockState(0, 0,
                    DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator),
            };

            var state = FishingState.CreateEmpty();
            state.CommitNextEncounter();
            state.RecordCatch("carp", 33.4, CropQuality.Silver);
            Assert.True(state.TryAddCrabPot("farm", 15, 49));
            DemoSaveData withFishing = CreateData() with { Fishing = state.Capture() };
            Assert.True(store.Save(withFishing).Succeeded);
            SaveLoadResult<DemoSaveData> loaded = store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
            Assert.NotNull(loaded.Value!.Fishing);
            loaded.Value.Fishing!.ValidateStructure();
            Assert.Equal(1, loaded.Value.Fishing!.EncounterCounter);
            Assert.Single(loaded.Value.Fishing.Records!);
            Assert.Single(loaded.Value.Fishing.CrabPots!);
            Assert.Equal(DemoSaveData.CurrentContentRevision, loaded.Value.ContentRevision);

            // Save legado sem o bloco de pesca continua válido e restaura vazio.
            Assert.True(store.Save(CreateData()).Succeeded);
            SaveLoadResult<DemoSaveData> legacy = store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, legacy.Status);
            Assert.Null(legacy.Value!.Fishing);

            // Null explícito no bloco opcional é rejeitado, sem tocar no arquivo.
            string json = File.ReadAllText(store.FilePath);
            string withNull = json.Replace("\"data\": {", "\"data\": {\n    \"fishing\": null,", StringComparison.Ordinal);
            Assert.NotEqual(json, withNull);
            File.WriteAllText(store.FilePath, withNull);
            SaveLoadResult<DemoSaveData> rejected = store.Load();
            Assert.Equal(SaveLoadStatus.Invalid, rejected.Status);
            Assert.Equal(withNull, File.ReadAllText(store.FilePath));
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void DayTransitionAdvancesCrabPotsAndPublishesFishingState()
    {
        var world = new DayTransitionTestWorld();
        string directory = Path.Combine("/tmp/opencode", "ccchaos-30-fishing-day-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var store = new JsonSaveStore<DemoSaveData>(new TestLocation(directory), "save.json", 1);
            long ticks = 3 * GameCalendar.DayLengthTicks + 8 * TimeSpan.TicksPerHour;
            var time = new SimulationClockState(ticks, 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
            Assert.True(store.Save(world.CaptureBaseline(time)).Succeeded);

            FishingCatalog catalog = FishingTestData.Catalog();
            FishingState fishing = FishingState.CreateEmpty();
            fishing.RecordCatch("carp", 30, CropQuality.Normal);
            Assert.True(fishing.TryAddCrabPot("farm", 15, 49));
            long day = 4;
            DayTransitionContext context = world.Context(time) with
            {
                Fishing = fishing,
                FishingCatalog = catalog,
                Weather = ValleyWeather.Create(777, 3),
            };

            DayTransitionPrepared<WakeScene>? prepared = null;
            bool result = DayTransitionRunner.TryRun(ticks, voluntarySleep: true, context,
                AuthoredNpcStates, (_, _, _, _, _) => new WakeScene(), store.Save,
                value => prepared = value, _ => { }, message => Assert.Fail(message),
                value => Assert.Fail(value.Error ?? "falha de gravação"));

            Assert.True(result);
            Assert.NotNull(prepared);
            Assert.Equal(day, prepared!.Plan.FarmingDay);
            Assert.NotNull(prepared.Fishing);
            Assert.NotSame(fishing, prepared.Fishing);
            Assert.Equal(1, prepared.Fishing!.Records["carp"].CaughtCount);
            Assert.NotNull(prepared.Candidate.Fishing);
            prepared.Candidate.Fishing!.ValidateStructure();
            Assert.Equal(prepared.Fishing.Capture().CrabPots![0].PendingItemId,
                prepared.Candidate.Fishing.CrabPots![0].PendingItemId);

            // O estado preparado não mutou o estado vivo.
            Assert.Null(fishing.CrabPots[0].PendingItemId);
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void ContentValidatorReportsFishingRegionErrorsAndAcceptsCurrentContent()
    {
        ContentValidationReport current = ContentValidator.Validate(FarmingTestData.ProductionContentRoot());
        Assert.False(current.HasErrors, string.Join(" | ", current.Diagnostics.Select(d => d.Message)));

        string root = Path.Combine("/tmp/opencode", "ccchaos-30-fishing-content-" + Guid.NewGuid().ToString("N"));
        try
        {
            CopyDirectory(Path.Combine(FarmingTestData.ProductionContentRoot(), "Content"),
                Path.Combine(root, "Content"));
            string fishingPath = Path.Combine(root, "Content", "Data", "fishing.json");
            JsonObject document = JsonNode.Parse(File.ReadAllText(fishingPath))!.AsObject();
            document["regions"]![0]!["anchor"] = new JsonObject { ["x"] = 0, ["y"] = 0 };
            File.WriteAllText(fishingPath, document.ToJsonString());
            ContentValidationReport broken = ContentValidator.Validate(root);
            Assert.True(broken.HasErrors);
            Assert.Contains(broken.Diagnostics, diagnostic => diagnostic.Name == "region.farm.lake.anchor");
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void HotbarAndTitleTextExposeProvisionalFishingArtAndTextualMetadata()
    {
        DemoHotbarEntry rod = DemoHotbarContent.Create(new InventorySlot("bambooRod", 1), Items);
        Assert.False(rod.IsEmpty);
        Assert.Equal("bambooRod", rod.ItemId);
        Assert.Null(rod.AtlasFrame);
        Assert.Equal(0, rod.IconFrame);
        Assert.Equal(FishingIconAtlas.TextureAsset, rod.IconTextureAsset);
        Assert.False(string.IsNullOrWhiteSpace(rod.DisplayName));

        DemoHotbarEntry fish = DemoHotbarContent.Create(
            new InventorySlot("carp", 2, CropQuality.Silver), Items);
        Assert.Equal("2", fish.Quantity);
        Assert.Equal("Prata", fish.QualityLabel);
        Assert.Null(fish.AtlasFrame);
        Assert.Equal(9, fish.IconFrame);
        Assert.Equal(FishingIconAtlas.TextureAsset, fish.IconTextureAsset);
        Assert.False(Items.Get("carp").IsArtless);
        Assert.True(Items.Get("carp").AllowsQuality);
        Assert.True(Items.Get("bambooRod").UsesSingleSlot);

        var text = new TitleText(Path.Combine(FarmingTestData.ProductionContentRoot(),
            "Content", "Localization", "title-text.json"));
        Assert.False(string.IsNullOrWhiteSpace(text[TitleKey.FishingTitle]));
        Assert.False(string.IsNullOrWhiteSpace(text[TitleKey.FishingHoldHint]));
        Assert.False(string.IsNullOrWhiteSpace(text[TitleKey.FishingCollectionEmpty]));
        Assert.Contains("{0}", text[TitleKey.FishingCollectionSummaryFormat]);
        Assert.Contains("{0}", text[TitleKey.FishingCaughtFormat]);
        Assert.False(string.IsNullOrWhiteSpace(text[TitleKey.QualityIridium]));
        Assert.False(string.IsNullOrWhiteSpace(text[TitleKey.MenuCategoryFishingRod]));
        Assert.False(string.IsNullOrWhiteSpace(text[TitleKey.MenuFishingRodDescription]));
    }

    [Fact]
    public void FishingIconAtlasLayoutMatchesTheContract()
    {
        Assert.Equal("Sprites/Fishing/FishingIcons", FishingIconAtlas.TextureAsset);
        Assert.Equal(16, FishingIconAtlas.CellSize);
        Assert.Equal(8, FishingIconAtlas.Columns);
        Assert.Equal(4, FishingIconAtlas.Rows);
        Assert.Equal(32, FishingIconAtlas.FrameCount);
        Assert.Equal(30, FishingIconAtlas.ItemFrameCount);
        Assert.Equal(128, FishingIconAtlas.TextureWidth);
        Assert.Equal(64, FishingIconAtlas.TextureHeight);
        Assert.Equal(new Rectangle(0, 0, 16, 16), FishingIconAtlas.GetCell(0));
        Assert.Equal(new Rectangle(112, 16, 16, 16), FishingIconAtlas.GetCell(15));
        Assert.Equal(new Rectangle(112, 48, 16, 16), FishingIconAtlas.GetCell(31));
        Assert.True(FishingIconAtlas.IsValidFrame(31));
        Assert.False(FishingIconAtlas.IsValidItemFrame(30));
        Assert.False(FishingIconAtlas.IsValidItemFrame(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => FishingIconAtlas.GetCell(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => FishingIconAtlas.GetCell(32));
    }

    [Fact]
    public void FishingItemsMapUniquelyToProvisionalAtlasFrames()
    {
        (string ItemId, int Frame)[] expected =
        [
            ("bambooRod", 0), ("fiberglassRod", 1), ("carbonRod", 2), ("bait", 3),
            ("lureBait", 4), ("treasureBait", 5), ("bobber", 6), ("spinnerTackle", 7),
            ("crabPot", 8), ("carp", 9), ("sunfish", 10), ("bass", 11),
            ("catfish", 12), ("trout", 13), ("pike", 14), ("salmon", 15),
            ("sturgeon", 16), ("flounder", 17), ("herring", 18), ("perch", 19),
            ("eel", 20), ("moonfish", 21), ("goldenKoi", 22), ("oldBoot", 23),
            ("discardedCan", 24), ("driftwood", 25), ("greenAlgae", 26), ("seaweed", 27),
            ("sunkenChest", 28), ("ancientCoin", 29),
        ];
        Assert.Equal(30, expected.Length);
        Assert.Equal(30, expected.Select(entry => entry.ItemId).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(30, expected.Select(entry => entry.Frame).Distinct().Count());
        foreach ((string itemId, int frame) in expected)
        {
            ItemDefinition item = Items.Get(itemId);
            Assert.Equal(frame, item.IconFrame);
            Assert.True(FishingIconAtlas.IsValidItemFrame(frame));
            Assert.Equal(FishingIconAtlas.TextureAsset, item.IconTextureAsset);
            Assert.Equal(-1, item.AtlasFrame);
            Assert.False(item.IsArtless);
        }
        Assert.Equal(30, Items.Items.Count(item => item.IconTextureAsset == FishingIconAtlas.TextureAsset));
        Assert.Equal("Sprites/Farming/Phase28Icons", Items.Get("apple").IconTextureAsset);
        Assert.Equal("Sprites/Farming/Phase28Icons", Items.IconTextureAsset);
    }

    [Fact]
    public void FishingIconAtlasPngIsProvisionalBinaryAlphaAndReservesLastFrames()
    {
        string root = FarmingTestData.ProductionContentRoot();
        string assetPath = Path.Combine(root, "Content", "Sprites", "Fishing", "FishingIcons.png");
        (int width, int height, byte[] rgba) = ReadRgbaPng(assetPath);
        Assert.Equal(FishingIconAtlas.TextureWidth, width);
        Assert.Equal(FishingIconAtlas.TextureHeight, height);
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            byte alpha = rgba[(y * width + x) * 4 + 3];
            Assert.True(alpha is 0 or 255, $"Alfa parcial em ({x},{y}): {alpha}.");
        }
        for (int frame = 0; frame < FishingIconAtlas.ItemFrameCount; frame++)
            Assert.True(CountOpaquePixels(rgba, width, FishingIconAtlas.GetCell(frame)) > 0,
                $"O frame {frame} do atlas de pesca está vazio.");
        for (int frame = FishingIconAtlas.ItemFrameCount; frame < FishingIconAtlas.FrameCount; frame++)
            Assert.Equal(0, CountOpaquePixels(rgba, width, FishingIconAtlas.GetCell(frame)));

        using JsonDocument manifest = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(root, "Content", "Manifests", "assets.json")));
        JsonElement entry = manifest.RootElement.GetProperty("entries").EnumerateArray()
            .Single(candidate => candidate.GetProperty("id").GetString() == "sprite.fishing.icons");
        Assert.Equal("Sprites/Fishing/FishingIcons.png", entry.GetProperty("path").GetString());
        Assert.Equal("sprite", entry.GetProperty("category").GetString());
        Assert.Equal("provisional", entry.GetProperty("state").GetString());
        Assert.Equal("runtime", entry.GetProperty("consumer").GetString());
    }

    private static int CountOpaquePixels(byte[] rgba, int width, Rectangle cell)
    {
        int count = 0;
        for (int y = cell.Y; y < cell.Bottom; y++)
        for (int x = cell.X; x < cell.Right; x++)
            if (rgba[(y * width + x) * 4 + 3] != 0) count++;
        return count;
    }

    private static (int Width, int Height, byte[] Rgba) ReadRgbaPng(string path)
    {
        byte[] bytes = File.ReadAllBytes(path);
        Assert.True(bytes.Length > 8 && bytes[..8].SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }));
        int width = 0, height = 0;
        using var idat = new MemoryStream();
        int offset = 8;
        while (offset + 12 <= bytes.Length)
        {
            int length = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(offset, 4));
            string type = Encoding.ASCII.GetString(bytes, offset + 4, 4);
            ReadOnlySpan<byte> data = bytes.AsSpan(offset + 8, length);
            if (type == "IHDR")
            {
                width = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(data[..4]);
                height = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(data[4..8]);
                Assert.Equal(8, data[8]);
                Assert.Equal(6, data[9]);
                Assert.Equal(0, data[12]);
            }
            else if (type == "IDAT") idat.Write(data);
            else if (type == "IEND") break;
            offset += 12 + length;
        }
        Assert.True(width > 0 && height > 0);
        idat.Position = 0;
        using var compressed = new ZLibStream(idat, CompressionMode.Decompress);
        using var rawStream = new MemoryStream();
        compressed.CopyTo(rawStream);
        byte[] raw = rawStream.ToArray();
        const int stride = 4;
        int rowLength = width * stride;
        Assert.Equal((rowLength + 1) * height, raw.Length);
        byte[] pixels = new byte[rowLength * height];
        for (int y = 0; y < height; y++)
        {
            byte filter = raw[y * (rowLength + 1)];
            int source = y * (rowLength + 1) + 1;
            int target = y * rowLength;
            int previous = target - rowLength;
            for (int x = 0; x < rowLength; x++)
            {
                byte value = raw[source + x];
                int left = x >= stride ? pixels[target + x - stride] : 0;
                int up = y > 0 ? pixels[previous + x] : 0;
                int upLeft = y > 0 && x >= stride ? pixels[previous + x - stride] : 0;
                pixels[target + x] = filter switch
                {
                    0 => value,
                    1 => (byte)(value + left),
                    2 => (byte)(value + up),
                    3 => (byte)(value + ((left + up) >> 1)),
                    4 => (byte)(value + Paeth(left, up, upLeft)),
                    _ => throw new InvalidDataException($"Filtro PNG desconhecido: {filter}."),
                };
            }
        }
        return (width, height, pixels);
    }

    private static int Paeth(int left, int up, int upLeft)
    {
        int estimate = left + up - upLeft;
        int leftDistance = Math.Abs(estimate - left);
        int upDistance = Math.Abs(estimate - up);
        int cornerDistance = Math.Abs(estimate - upLeft);
        return leftDistance <= upDistance && leftDistance <= cornerDistance ? left
            : upDistance <= cornerDistance ? up : upLeft;
    }

    [Fact]
    public void FishingStateCloneAndCaptureAreIndependent()
    {
        FishingState original = FishingState.CreateEmpty();
        original.RecordCatch("carp", 20, CropQuality.Normal);
        original.CommitNextEncounter();
        Assert.True(original.TryAddCrabPot("farm", 15, 49));
        FishingState clone = original.Clone();
        clone.RecordCatch("carp", 50, CropQuality.Gold);
        clone.CommitNextEncounter();
        Assert.Equal(1, original.Records["carp"].CaughtCount);
        Assert.Equal(2, clone.Records["carp"].CaughtCount);
        Assert.Equal(1, original.EncounterCounter);
        Assert.Equal(2, clone.EncounterCounter);

        FishingSaveData captured = original.Capture();
        captured.Records![0] = captured.Records[0] with { CaughtCount = 99 };
        Assert.Equal(1, original.Records["carp"].CaughtCount);
    }

    private static DemoNpc.State[] AuthoredNpcStates(MapAssets.Definition map, long ticks) => [];

    private sealed class WakeScene;

    private sealed record TestLocation(string DirectoryPath) : IStorageLocation;

    private static void CopyDirectory(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach (string file in Directory.GetFiles(source))
            File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), overwrite: true);
        foreach (string directory in Directory.GetDirectories(source))
            CopyDirectory(directory, Path.Combine(destination, Path.GetFileName(directory)));
    }
}

/// <summary>Fixtures de pesca derivadas do conteúdo real; não conhecem GraphicsDevice.</summary>
internal static class FishingTestData
{
    private static readonly Lazy<ItemCatalog> CachedItems = new(() =>
        FarmingTestData.Read(FarmingTestData.ReadContentFile("Content/Data/items.json"), ItemCatalog.ReadDocument));
    private static readonly Lazy<TileMap> CachedFarmMap = new(() =>
        TiledMapReader.Load(Path.Combine(FarmingTestData.ProductionContentRoot(),
            "Content", "Maps", "Farm.tmj")));

    public static ItemCatalog Items => CachedItems.Value;
    public static TileMap FarmMap() => CachedFarmMap.Value;

    public static JsonObject Document() =>
        JsonNode.Parse(FarmingTestData.ReadContentFile("Content/Data/fishing.json"))!.AsObject();

    public static FishingCatalog Catalog(Action<JsonObject>? mutate = null)
    {
        JsonObject document = Document();
        mutate?.Invoke(document);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(document.ToJsonString()));
        return FishingCatalog.ReadDocument(stream);
    }

    public static FishingWaterResolver Resolver(FishingCatalog catalog) =>
        FishingWaterResolver.Create(catalog, [("farm", FarmMap())]);
}
