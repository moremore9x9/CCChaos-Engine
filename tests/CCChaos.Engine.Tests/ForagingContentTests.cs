using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using CCChaos.Game.Foraging;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// §10.1 — catálogo, tabelas declarativas, validação cruzada, economia, remessa e arte provisional.
/// </summary>
public sealed class ForagingContentTests
{
    [Fact]
    public void ProductionCatalogAndValidatorAreValid()
    {
        ForagingCatalog catalog = ForagingTestData.Catalog;
        Assert.Equal(ForagingCatalog.CurrentVersion, catalog.Version);
        Assert.Equal(19, catalog.Items.Count);
        Assert.Equal(
            ["ecologyMeadow", "ecologyGrove", "ecologyNursery", "ecologyShaded",
                "ecologyBramble", "ecologyBeach", "ecologyAmberGlade"],
            catalog.Maps.Select(map => map.MapId));
        Assert.Equal([4, 1, 1, 1, 1, 2, 1], catalog.Maps.Select(map => map.PoolList.Length));
        Assert.Equal(11, catalog.Maps.Sum(map => map.PoolList.Length));
        Assert.Equal(3, catalog.BushSpecies.Count);
        Assert.Equal(3, catalog.TreeSpecies.Count);
        Assert.Equal("amberBloom", catalog.Event.Id);
        Assert.DoesNotContain(catalog.Items, item => item.Id == "sap");

        IReadOnlyList<ForagingContentError> errors = ForagingContentValidator.Validate(
            catalog, ForagingTestData.Items, ForagingTestData.Maps);
        Assert.Empty(errors);
    }

    [Fact]
    public void CatalogTablesDeclareExpectedSourcesAndLimits()
    {
        (string MapId, int Daily, int Weekly, int Max)[] budgets =
        [
            ("ecologyMeadow", 6, 24, 24),
            ("ecologyGrove", 4, 16, 16),
            ("ecologyNursery", 2, 8, 8),
            ("ecologyShaded", 4, 16, 16),
            ("ecologyBramble", 3, 12, 12),
            ("ecologyBeach", 5, 20, 20),
            ("ecologyAmberGlade", 3, 12, 8),
        ];
        foreach ((string mapId, int daily, int weekly, int max) in budgets)
        {
            ForageMapDefinition map = ForagingTestData.MapConfigFor(mapId);
            Assert.Equal(daily, map.DailyBudget);
            Assert.Equal(weekly, map.WeeklyBudget);
            Assert.Equal(max, map.MaxActive);
            Assert.Equal(2, map.MinimumSpacing);
            Assert.Equal(3, map.ExpiresAfterDays);
            Assert.Equal(3, map.SpawnMinimumDistanceFromPlayer);
            Assert.All(map.PoolList, pool =>
            {
                Assert.NotEmpty(pool.Seasons);
                Assert.NotEmpty(pool.TerrainTags);
                Assert.All(pool.Entries, entry => Assert.True(entry.Weight > 0 && entry.MinQuantity >= 1
                    && entry.MaxQuantity >= entry.MinQuantity));
            });
        }

        ForagePoolDefinition eventPool = ForagingTestData.MapConfigFor(ForagingTestData.AmberMapId)
            .PoolList.Single(pool => pool.Id == "event_bloom");
        Assert.Equal("event", eventPool.ZoneKind);
        Assert.Equal(2, eventPool.BudgetCost);
        Assert.All(eventPool.Entries, entry => Assert.True(entry.EventOnly));

        ForagePoolDefinition rainPool = ForagingTestData.MapConfigFor(ForagingTestData.BeachMapId)
            .PoolList.Single(pool => pool.Id == "coast_rain");
        Assert.All(rainPool.Entries, entry => Assert.NotNull(entry.Weathers));
        Assert.Contains("Rain", rainPool.Entries[0].Weathers!);
        Assert.Contains("Storm", rainPool.Entries[0].Weathers!);

        Assert.All(ForagingTestData.Catalog.BushSpecies.SelectMany(species => species.Windows),
            window => Assert.InRange(window.FirstDay, 1, 28));
    }

    [Fact]
    public void TreeSpeciesDeclareGrowthMossAndFutureTapperMetadata()
    {
        ForagingCatalog catalog = ForagingTestData.Catalog;
        ForageTreeSpecies sunwillow = catalog.GetTree("sunwillow");
        Assert.Equal([2, 2, 3, 3], sunwillow.GrowthDaysPerStage);
        Assert.Equal(4, sunwillow.MatureStage);
        Assert.Equal("sunwillowSeed", sunwillow.SeedItemId);
        Assert.NotEmpty(sunwillow.FutureTapperProducts);
        Assert.Equal(3, sunwillow.Moss.MaxLevel);
        Assert.All(catalog.TreeSpecies, species =>
        {
            Assert.Equal(species.MatureStage, species.GrowthDaysPerStage.Length);
            Assert.All(species.GrowthDaysPerStage, days => Assert.InRange(days, 1, 28));
            Assert.NotEmpty(species.ValidTerrains);
            Assert.NotEmpty(species.ValidZoneKinds);
            Assert.NotEmpty(species.FutureTapperProducts);
            Assert.False(ForagingTestData.Items.TryGet(species.WoodItemId, out _) is false);
        });
        // Tapper/resina permanecem somente metadados: nenhum item/produto futuro é ativado.
        foreach (string future in catalog.TreeSpecies.SelectMany(species => species.FutureTapperProducts))
            Assert.False(ForagingTestData.Items.TryGet(future, out _), future);
        Assert.False(catalog.TryGetItem("sunwillowSyrup", out _));
    }

    [Theory]
    [InlineData("dailyBudget")]
    [InlineData("duplicatePool")]
    [InlineData("entryWeight")]
    [InlineData("entryQuantity")]
    [InlineData("weather")]
    [InlineData("bushOverlap")]
    [InlineData("growthMismatch")]
    [InlineData("mossLevel")]
    [InlineData("eventDuration")]
    [InlineData("eventChance")]
    [InlineData("duplicateItem")]
    [InlineData("emptyPools")]
    public void CatalogRejectsInvalidDeclaration(string scenario)
    {
        Action<JsonNode> mutate = scenario switch
        {
            "dailyBudget" => root => root["maps"]![0]!["dailyBudget"] = -1,
            "duplicatePool" => root => root["maps"]![0]!["pools"]![1]!["id"] =
                root["maps"]![0]!["pools"]![0]!["id"]!.GetValue<string>(),
            "entryWeight" => root => root["maps"]![0]!["pools"]![0]!["entries"]![0]!["weight"] = 0,
            "entryQuantity" => root =>
            {
                JsonNode entry = root["maps"]![0]!["pools"]![0]!["entries"]![0]!;
                entry["minQuantity"] = 3;
                entry["maxQuantity"] = 2;
            },
            "weather" => root =>
            {
                JsonNode beach = root["maps"]!.AsArray().Single(node =>
                    node!["mapId"]!.GetValue<string>() == "ecologyBeach")!;
                beach["pools"]!.AsArray().Single(node =>
                    node!["id"]!.GetValue<string>() == "coast_rain")!["entries"]![0]!["weathers"] =
                    new JsonArray("Fog");
            },
            "bushOverlap" => root =>
            {
                JsonNode bush = root["bushes"]![0]!;
                bush["windows"] = new JsonArray(
                    new JsonObject { ["season"] = 0, ["firstDay"] = 1, ["lastDay"] = 10 },
                    new JsonObject { ["season"] = 0, ["firstDay"] = 10, ["lastDay"] = 18 });
            },
            "growthMismatch" => root =>
            {
                JsonNode tree = root["trees"]![0]!;
                JsonArray growth = tree["growthDaysPerStage"]!.AsArray();
                growth.RemoveAt(growth.Count - 1);
            },
            "mossLevel" => root => root["trees"]![0]!["moss"]!["maxLevel"] = 0,
            "eventDuration" => root => root["event"]!["durationDays"] = 0,
            "eventChance" => root => root["event"]!["chancePercent"] = 0,
            "duplicateItem" => root => root["items"]![1]!["id"] = root["items"]![0]!["id"]!.GetValue<string>(),
            "emptyPools" => root => root["maps"]![0]!["pools"] = new JsonArray(),
            _ => throw new ArgumentOutOfRangeException(nameof(scenario)),
        };
        string json = FarmingTestData.MutateContentFile("Content/Data/foraging.json", mutate);
        Assert.ThrowsAny<Exception>(() =>
            FarmingTestData.Read(json, ForagingCatalog.ReadDocument));
    }

    [Fact]
    public void ValidatorRejectsItemCategoryAndFutureTagViolations()
    {
        string itemsJson = FarmingTestData.MutateContentFile("Content/Data/items.json", root =>
        {
            JsonNode item = root["items"]!.AsArray().Single(node =>
                node!["id"]!.GetValue<string>() == "dawnClover")!;
            item["category"] = "produce";
        });
        ItemCatalog mutatedItems = FarmingTestData.Read(itemsJson, ItemCatalog.ReadDocument);
        IReadOnlyList<ForagingContentError> categoryErrors = ForagingContentValidator.Validate(
            ForagingTestData.Catalog, mutatedItems, ForagingTestData.Maps);
        Assert.Contains(categoryErrors, error => error.Name == "dawnClover"
            && error.Message.Contains("forage", StringComparison.Ordinal));

        ForagingCatalog futureCatalog = ForagingTestData.MutateCatalog(root =>
            root["items"]![0]!["usageTags"]!.AsArray().Add("future"));
        IReadOnlyList<ForagingContentError> futureErrors = ForagingContentValidator.Validate(
            futureCatalog, ForagingTestData.Items, ForagingTestData.Maps);
        Assert.Contains(futureErrors, error => error.Message.Contains("future", StringComparison.Ordinal));
    }

    [Fact]
    public void ValidatorRejectsUnknownTerrainZoneKindAndMissingMap()
    {
        ForagingCatalog terrainCatalog = ForagingTestData.MutateCatalog(root =>
            root["maps"]![0]!["pools"]![0]!["terrainTags"]!.AsArray().Add("lava"));
        Assert.Contains(ForagingContentValidator.Validate(terrainCatalog, ForagingTestData.Items,
            ForagingTestData.Maps), error => error.Message.Contains("terreno", StringComparison.Ordinal));

        ForagingCatalog zoneCatalog = ForagingTestData.MutateCatalog(root =>
            root["maps"]![0]!["pools"]![0]!["zoneKind"] = "swamp");
        Assert.Contains(ForagingContentValidator.Validate(zoneCatalog, ForagingTestData.Items,
            ForagingTestData.Maps), error => error.Message.Contains("zona 'swamp'", StringComparison.Ordinal));

        IReadOnlyList<ForagingContentError> missingMap = ForagingContentValidator.Validate(
            ForagingTestData.Catalog, ForagingTestData.Items,
            ForagingTestData.Maps.Where(map => map.Id != "ecologyGrove").ToArray());
        Assert.Contains(missingMap, error => error.Name == "ecologyGrove"
            && error.Message.Contains("não existe", StringComparison.Ordinal));
    }

    [Fact]
    public void ValidatorRejectsSeasonMismatchEventOnlyOutsideEventAndUnsourcedItem()
    {
        ForagingCatalog seasonCatalog = ForagingTestData.MutateCatalog(root =>
        {
            JsonNode pool = root["maps"]![0]!["pools"]![0]!;
            pool["seasons"] = new JsonArray(0);
            foreach (JsonNode? entry in pool["entries"]!.AsArray())
                entry!["seasons"] = new JsonArray(1);
        });
        Assert.Contains(ForagingContentValidator.Validate(seasonCatalog, ForagingTestData.Items,
            ForagingTestData.Maps), error => error.Message.Contains("nenhuma estação", StringComparison.Ordinal));

        ForagingCatalog eventCatalog = ForagingTestData.MutateCatalog(root =>
        {
            root["event"]!["seasons"] = new JsonArray(3);
            JsonNode amber = root["maps"]!.AsArray().Single(node =>
                node!["mapId"]!.GetValue<string>() == "ecologyAmberGlade")!;
            JsonNode pool = amber["pools"]!.AsArray().Single(node =>
                node!["id"]!.GetValue<string>() == "event_bloom")!;
            pool["seasons"] = new JsonArray(0, 1, 2);
            foreach (JsonNode? entry in pool["entries"]!.AsArray())
                entry!["seasons"] = new JsonArray(0, 1, 2);
        });
        Assert.Contains(ForagingContentValidator.Validate(eventCatalog, ForagingTestData.Items,
            ForagingTestData.Maps), error => error.Message.Contains("nenhuma estação", StringComparison.Ordinal));

        ForagingCatalog unsourcedCatalog = ForagingTestData.MutateCatalog(root =>
            root["bushes"]![0]!["itemId"] = "dawnClover");
        Assert.Contains(ForagingContentValidator.Validate(unsourcedCatalog, ForagingTestData.Items,
            ForagingTestData.Maps), error => error.Name == "springberry"
                && error.Message.Contains("fonte alcançável", StringComparison.Ordinal));
    }

    [Fact]
    public void ValidatorRejectsNonForageTreeSeedAndUnknownTreeMetadata()
    {
        ForagingCatalog catalog = ForagingTestData.MutateCatalog(root =>
            root["trees"]![0]!["seedItemId"] = "wood");
        IReadOnlyList<ForagingContentError> errors = ForagingContentValidator.Validate(
            catalog, ForagingTestData.Items, ForagingTestData.Maps);
        Assert.Contains(errors, error => error.Name == "sunwillow"
            && error.Message.Contains("Semente", StringComparison.Ordinal));
    }

    [Fact]
    public void ForageItemsUseEconomyShippingAndAtlasContracts()
    {
        ItemCatalog items = ForagingTestData.Items;
        EconomyPricing pricing = EconomyPricing.Load(items);
        Assert.Equal(92, pricing.Items.Count);
        Assert.All(ForagingTestData.Catalog.Items, definition =>
        {
            ItemDefinition item = items.Get(definition.Id);
            Assert.Equal(ItemCategory.Forage, item.Category);
            Assert.NotNull(pricing.GetItemPrice(definition.Id));
            EconomyItemPrice price = pricing.GetItemPrice(definition.Id);
            Assert.True(price.BasePrice > 0);
            Assert.False(price.Buyable);
            Assert.True(price.Sellable);
            Assert.Equal(price.BasePrice, pricing.GetSellPrice(items, definition.Id));
            Assert.Equal(ShippingCategoryCatalog.Other, ShippingCategoryCatalog.Classify(item).Id);
            Assert.Equal(ForagingIconAtlas.TextureAsset, item.IconTextureAsset);
            Assert.True(item.IconFrame is int frame && ForagingIconAtlas.IsValidFrame(frame));
            Assert.DoesNotContain("future", definition.UsageTags, StringComparer.Ordinal);
        });
        Assert.Equal(ShippingCategoryCatalog.Materials,
            ShippingCategoryCatalog.Classify(items.Get("sap")).Id);
        Assert.Equal(ShippingCategoryCatalog.Materials,
            ShippingCategoryCatalog.Classify(items.Get("wood")).Id);
        Assert.Equal(ItemCategory.Produce, items.Get("sap").Category);
        Assert.Equal(32, ForagingIconAtlas.FrameCount);
        Assert.Equal(128, ForagingIconAtlas.TextureWidth);
        Assert.Equal(64, ForagingIconAtlas.TextureHeight);
        Assert.Equal(256, ForagingSpriteAtlas.TextureWidth);
        Assert.Equal(128, ForagingSpriteAtlas.TextureHeight);
        for (int frame = 0; frame < 20; frame++)
            Assert.True(ForagingIconAtlas.GetCell(frame).Right <= ForagingIconAtlas.TextureWidth);
        for (int frame = 0; frame < 32; frame++)
            Assert.True(ForagingSpriteAtlas.GetCell(frame).Bottom <= ForagingSpriteAtlas.TextureHeight);
    }

    [Fact]
    public void WildTreesReuseFarmPropsAtlasWithSpeciesVariantsAndContainedStages()
    {
        Assert.Equal("Sprites/Objects/FarmProps", WildTreeAtlas.TextureAsset);
        Assert.Equal(256, WildTreeAtlas.TextureWidth);
        Assert.Equal(128, WildTreeAtlas.TextureHeight);
        Assert.Equal(48, WildTreeAtlas.FrameWidth);
        Assert.Equal(64, WildTreeAtlas.FrameHeight);
        Assert.Equal(WildTreeAtlas.VariantCount, ForagingTestData.Catalog.TreeSpecies.Count);
        string[] species = ["sunwillow", "ironoak", "mistpine"];
        Assert.Equal(species, ForagingTestData.Catalog.TreeSpecies.Select(entry => entry.Id));
        for (int variant = 0; variant < WildTreeAtlas.VariantCount; variant++)
        {
            Rectangle source = WildTreeAtlas.GetSourceByVariant(variant);
            Assert.Equal(new Rectangle(variant * 48, 0, 48, 64), source);
            Assert.Equal(source, WildTreeAtlas.GetSource(species[variant]));
            Assert.True(source.Right <= WildTreeAtlas.TextureWidth && source.Bottom <= WildTreeAtlas.TextureHeight);
        }
        Assert.Throws<ArgumentOutOfRangeException>(() => WildTreeAtlas.GetSourceByVariant(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => WildTreeAtlas.GetSourceByVariant(WildTreeAtlas.VariantCount));

        const int tileX = 8;
        const int tileY = 10;
        int previousWidth = 0;
        int previousHeight = 0;
        for (int stage = 0; stage <= WildTreeAtlas.MatureStage; stage++)
        {
            Rectangle destination = WildTreeAtlas.GetDestination(tileX, tileY, stage);
            Assert.Equal((tileY + 1) * 16, destination.Bottom);
            Assert.Equal(tileX * 16 + 8, destination.Left + destination.Width / 2);
            Assert.True(destination.Width > previousWidth);
            Assert.True(destination.Height > previousHeight);
            previousWidth = destination.Width;
            previousHeight = destination.Height;
        }
        Assert.Equal(new Rectangle(tileX * 16 - 16, tileY * 16 - 48, 48, 64),
            WildTreeAtlas.GetDestination(tileX, tileY, WildTreeAtlas.MatureStage));
        Assert.Equal(WildTreeAtlas.GetDestination(tileX, tileY, WildTreeAtlas.MatureStage),
            WildTreeAtlas.GetDestination(tileX, tileY, 99));
        Assert.Equal(WildTreeAtlas.GetDestination(tileX, tileY, 0),
            WildTreeAtlas.GetDestination(tileX, tileY, -3));
        Assert.Equal((tileY + 1) * 16, WildTreeAtlas.GetFeetY(tileY));
        Assert.Equal(new Vector2(tileX * 16 + 8, (tileY + 1) * 16),
            WildTreeAtlas.GetBasePivot(tileX, tileY));
        Rectangle mature = WildTreeAtlas.GetDestination(tileX, tileY, WildTreeAtlas.MatureStage);
        Assert.Equal(mature.Bottom, WildTreeAtlas.GetFeetY(tileY));
        Assert.Equal(mature.Left + mature.Width / 2f, WildTreeAtlas.GetBasePivot(tileX, tileY).X);
        Assert.Throws<ArgumentOutOfRangeException>(() => WildTreeAtlas.GetFeetY(tileY, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => WildTreeAtlas.GetBasePivot(tileX, tileY, 0));
    }

    [Fact]
    public void ProvisionalArtManifestMatchesFilesAndDeclaresProvisionalState()
    {
        string root = FarmingTestData.ProductionContentRoot();
        string manifestPath = Path.Combine(FarmingTestData.RepositoryRoot(), "docs", "phases", "31", "art",
            "art_manifest_provisional.json");
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(manifestPath));
        JsonElement manifest = document.RootElement;
        Assert.Equal("provisional", manifest.GetProperty("state").GetString());
        Assert.Equal("binary {0,255}", manifest.GetProperty("alpha").GetString());
        int files = 0;
        foreach (JsonElement file in manifest.GetProperty("files").EnumerateArray())
        {
            files++;
            string relative = file.GetProperty("path").GetString()!;
            string path = Path.Combine(root, "Content", relative.Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(path), relative);
            byte[] bytes = File.ReadAllBytes(path);
            string actualHash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
            Assert.Equal(file.GetProperty("sha256").GetString(), actualHash);
            string size = file.GetProperty("size").GetString()!;
            (int width, int height) = ReadPngSize(bytes);
            Assert.Equal(size, $"{width}x{height}");
        }
        Assert.Equal(6, files);
    }

    private static (int Width, int Height) ReadPngSize(byte[] bytes)
    {
        Assert.True(bytes.Length > 24);
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, bytes[..8]);
        int width = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
        int height = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];
        return (width, height);
    }
}
