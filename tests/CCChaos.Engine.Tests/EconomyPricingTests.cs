using System.Text.Json;
using System.Text.Json.Nodes;
using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class EconomyPricingTests
{
    [Fact]
    public void ProductionPricingMatchesAuthoredContentAndCatalog()
    {
        EconomyPricing pricing = EconomyTestData.ProductionPricing();
        ItemCatalog catalog = FarmingTestData.Items();

        Assert.Empty(EconomyContentValidator.Validate(pricing, catalog));
        Assert.Equal(500, pricing.StartingGold);
        Assert.Equal(int.MaxValue, pricing.MaxGold);
        Assert.Equal(200, pricing.BuyPricePercent);
        Assert.Equal(100, pricing.SellPricePercent);
        Assert.Equal(90, pricing.Items.Count);
        Assert.Equal(catalog.Items.Count, pricing.Items.Count);

        Assert.True(pricing.TryGetItemPrice("hoe", out EconomyItemPrice? hoe));
        Assert.NotNull(hoe);
        Assert.False(hoe!.Buyable);
        Assert.False(hoe.Sellable);
        Assert.True(pricing.TryGetItemPrice("cropAProduce", out EconomyItemPrice? produce));
        Assert.NotNull(produce);
        Assert.False(produce!.Buyable);
        Assert.True(produce.Sellable);
    }

    [Fact]
    public void LegacyFixtureMatchesLegacyCatalog()
    {
        EconomyPricing pricing = EconomyTestData.LegacyPricing();
        ItemCatalog catalog = EconomyTestData.LegacyCatalog();

        Assert.Empty(EconomyContentValidator.Validate(pricing, catalog));
        Assert.Equal(12, pricing.Items.Count);
        Assert.Equal(12, catalog.Items.Count);
        Assert.Equal(500, pricing.StartingGold);
    }

    [Fact]
    public void PricesApplyPercentagesSequentiallyWithFloorPerStage()
    {
        EconomyPricing production = EconomyTestData.ProductionPricing();
        Assert.Equal(20, production.GetBuyPrice("cropASeed"));
        Assert.Equal(10, production.GetSellPrice(ItemCategory.Seed, "cropASeed"));
        Assert.Equal(35, production.GetSellPrice(ItemCategory.Produce, "cropAProduce"));
        Assert.Equal(43, production.GetSellPrice(ItemCategory.Produce, "cropAProduce", CropQuality.Silver));
        Assert.Equal(52, production.GetSellPrice(ItemCategory.Produce, "cropAProduce", CropQuality.Gold));
        Assert.Equal(70, production.GetSellPrice(ItemCategory.Produce, "cropAProduce", CropQuality.Iridium));
        Assert.Equal(30, production.GetBuyPrice("cropASeed", progressionPercent: 150));
        Assert.Equal(15, production.GetSellPrice(ItemCategory.Seed, "cropASeed",
            progressionPercent: 150));

        EconomyPricing custom = EconomyTestData.Pricing(root =>
        {
            root["buyPricePercent"] = 150;
            root["sellPricePercent"] = 100;
            root["qualitySellPercents"]!.AsObject()["silver"] = 125;
            root["categorySellPercents"]!.AsObject()["produce"] = 150;
            EconomyTestData.SetItem(root, "cropASeed", item => item["basePrice"] = 3);
            EconomyTestData.SetItem(root, "cropAProduce", item => item["basePrice"] = 3);
        });

        // Compra: floor(3*150/100)=4 e depois floor(4*200/100)=8. O cálculo combinado daria 9.
        Assert.Equal(8, custom.GetBuyPrice("cropASeed", progressionPercent: 200));
        // Venda: floor(3*125/100)=3, floor(3*150/100)=4, 4 e depois floor(4*200/100)=8.
        Assert.Equal(8, custom.GetSellPrice(ItemCategory.Produce, "cropAProduce",
            CropQuality.Silver, progressionPercent: 200));
    }

    [Fact]
    public void MinimumOneGoldIsAppliedAtEveryStage()
    {
        EconomyPricing pricing = EconomyTestData.Pricing(root =>
        {
            root["buyPricePercent"] = 50;
            root["sellPricePercent"] = 100;
            root["qualitySellPercents"]!.AsObject()["silver"] = 50;
            root["categorySellPercents"]!.AsObject()["produce"] = 200;
            EconomyTestData.SetItem(root, "cropAProduce", item => item["basePrice"] = 1);
        });

        // Compra: floor(1*50/100)=0 -> piso 1; floor(1*200/100)=2.
        Assert.Equal(2, pricing.GetBuyPrice("cropAProduce", progressionPercent: 200));
        // Venda: qualidade 0 -> piso 1; categoria 200% -> 2; restantes 100% preservam 2.
        Assert.Equal(2, pricing.GetSellPrice(ItemCategory.Produce, "cropAProduce",
            CropQuality.Silver));
    }

    [Fact]
    public void CategoryAndQualityPercentagesAreIndependent()
    {
        EconomyPricing pricing = EconomyTestData.Pricing(root =>
        {
            root["sellPricePercent"] = 100;
            root["qualitySellPercents"]!.AsObject()["silver"] = 200;
            root["categorySellPercents"]!.AsObject()["produce"] = 50;
            EconomyTestData.SetItem(root, "cropAProduce", item => item["basePrice"] = 35);
        });

        // 35*200/100=70; 70*50/100=35.
        Assert.Equal(35, pricing.GetSellPrice(ItemCategory.Produce, "cropAProduce",
            CropQuality.Silver));
        Assert.Equal(17, pricing.GetSellPrice(ItemCategory.Produce, "cropAProduce"));
    }

    [Fact]
    public void InvalidQualityCategoryProgressionAndUnknownItemsAreRejected()
    {
        EconomyPricing pricing = EconomyTestData.ProductionPricing();
        ItemCatalog catalog = FarmingTestData.Items();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            pricing.GetSellPrice(ItemCategory.Seed, "cropASeed", CropQuality.Silver));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            pricing.GetSellPrice(ItemCategory.Produce, "cropAProduce", (CropQuality)99));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            pricing.GetSellPrice((ItemCategory)99, "cropAProduce"));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            pricing.GetBuyPrice("cropASeed", progressionPercent: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            pricing.GetSellPrice(ItemCategory.Seed, "cropASeed", progressionPercent: 1001));
        Assert.Throws<InvalidDataException>(() => pricing.GetBuyPrice("unknown.item"));
        Assert.Throws<InvalidDataException>(() =>
            pricing.GetSellPrice(ItemCategory.Seed, "unknown.item"));
        Assert.Throws<InvalidDataException>(() => pricing.GetItemPrice("unknown.item"));
        Assert.False(pricing.TryGetItemPrice("unknown.item", out EconomyItemPrice? missing));
        Assert.Null(missing);
        Assert.Equal(43, pricing.GetSellPrice(catalog, "cropAProduce", CropQuality.Silver));
        Assert.Throws<ArgumentNullException>(() =>
            pricing.GetSellPrice((ItemCatalog)null!, "cropAProduce"));
        Assert.Throws<ArgumentNullException>(() => EconomyPricing.ReadDocument(null!));
    }

    [Theory]
    [InlineData("empty")]
    [InlineData("duplicate-property")]
    [InlineData("unknown-property")]
    [InlineData("missing-starting-gold")]
    [InlineData("missing-max-gold")]
    [InlineData("missing-buy-percent")]
    [InlineData("missing-sell-percent")]
    [InlineData("missing-quality-block")]
    [InlineData("missing-category-block")]
    [InlineData("missing-quality-value")]
    [InlineData("missing-category-value")]
    [InlineData("missing-item-id")]
    [InlineData("missing-item-price")]
    [InlineData("missing-item-flag")]
    [InlineData("null-items")]
    [InlineData("null-quality-block")]
    [InlineData("null-category-block")]
    [InlineData("null-item")]
    [InlineData("empty-items")]
    [InlineData("too-many-items")]
    [InlineData("negative-starting-gold")]
    [InlineData("starting-above-max")]
    [InlineData("zero-max-gold")]
    [InlineData("max-gold-too-high")]
    [InlineData("zero-buy-percent")]
    [InlineData("sell-percent-too-high")]
    [InlineData("zero-quality-percent")]
    [InlineData("category-percent-too-high")]
    [InlineData("item-base-zero")]
    [InlineData("item-base-too-high")]
    [InlineData("item-bad-id")]
    [InlineData("item-duplicate-id")]
    public void ReadDocumentRejectsMalformedOrOutOfRangeDocuments(string defect)
    {
        string json = defect switch
        {
            "empty" => string.Empty,
            "duplicate-property" => EconomyTestData.ProductionJson().Replace(
                "\"startingGold\": 500,", "\"startingGold\": 500,\n  \"startingGold\": 500,"),
            _ => MutatedDocument(defect).ToJsonString(),
        };

        Assert.Throws<JsonException>(() => FarmingTestData.Read(json, EconomyPricing.ReadDocument));
    }

    [Fact]
    public void ContentValidatorReportsMissingAndUnknownEconomyItems()
    {
        ItemCatalog catalog = FarmingTestData.Items();
        EconomyPricing missing = EconomyTestData.Pricing(root =>
        {
            JsonArray items = root["items"]!.AsArray();
            JsonObject wood = EconomyTestData.Item(root, "wood");
            items.Remove(wood);
        });
        IReadOnlyList<EconomyContentError> missingErrors =
            EconomyContentValidator.Validate(missing, catalog);
        EconomyContentError missingError = Assert.Single(missingErrors);
        Assert.Equal(EconomyPricing.ContentPath, missingError.Path);
        Assert.Equal("items", missingError.Name);
        Assert.Contains("wood", missingError.Message);
        Assert.NotEmpty(missingError.Requirement);

        EconomyPricing unknown = EconomyTestData.Pricing(root =>
        {
            root["items"]!.AsArray().Add(new JsonObject
            {
                ["id"] = "unknownItem",
                ["basePrice"] = 1,
                ["buyable"] = true,
                ["sellable"] = true,
            });
        });
        EconomyContentError unknownError = Assert.Single(EconomyContentValidator.Validate(unknown, catalog));
        Assert.Equal(EconomyPricing.ContentPath, unknownError.Path);
        Assert.Contains("unknownItem", unknownError.Message);
        Assert.NotEmpty(unknownError.Requirement);
    }

    private static JsonObject MutatedDocument(string defect)
    {
        JsonObject root = EconomyTestData.ProductionDocument();
        switch (defect)
        {
            case "unknown-property":
                root["unexpected"] = true;
                break;
            case "missing-starting-gold":
                root.Remove("startingGold");
                break;
            case "missing-max-gold":
                root.Remove("maxGold");
                break;
            case "missing-buy-percent":
                root.Remove("buyPricePercent");
                break;
            case "missing-sell-percent":
                root.Remove("sellPricePercent");
                break;
            case "missing-quality-block":
                root.Remove("qualitySellPercents");
                break;
            case "missing-category-block":
                root.Remove("categorySellPercents");
                break;
            case "missing-quality-value":
                root["qualitySellPercents"]!.AsObject().Remove("normal");
                break;
            case "missing-category-value":
                root["categorySellPercents"]!.AsObject().Remove("tool");
                break;
            case "missing-item-id":
                EconomyTestData.Item(root, "hoe").Remove("id");
                break;
            case "missing-item-price":
                EconomyTestData.Item(root, "hoe").Remove("basePrice");
                break;
            case "missing-item-flag":
                EconomyTestData.Item(root, "hoe").Remove("buyable");
                break;
            case "null-items":
                root["items"] = null;
                break;
            case "null-quality-block":
                root["qualitySellPercents"] = null;
                break;
            case "null-category-block":
                root["categorySellPercents"] = null;
                break;
            case "null-item":
                var nullItemArray = new JsonArray();
                nullItemArray.Add((JsonNode?)null);
                root["items"] = nullItemArray;
                break;
            case "empty-items":
                root["items"] = new JsonArray();
                break;
            case "too-many-items":
                var many = new JsonArray();
                JsonObject template = EconomyTestData.Item(root, "hoe");
                for (int index = 0; index <= ItemCatalog.MaximumItems; index++)
                {
                    JsonObject copy = template.DeepClone().AsObject();
                    copy["id"] = $"item{index}";
                    many.Add(copy);
                }
                root["items"] = many;
                break;
            case "negative-starting-gold":
                root["startingGold"] = -1;
                break;
            case "starting-above-max":
                root["maxGold"] = 100;
                root["startingGold"] = 101;
                break;
            case "zero-max-gold":
                root["maxGold"] = 0;
                break;
            case "max-gold-too-high":
                root["maxGold"] = (long)int.MaxValue + 1;
                break;
            case "zero-buy-percent":
                root["buyPricePercent"] = 0;
                break;
            case "sell-percent-too-high":
                root["sellPricePercent"] = 1001;
                break;
            case "zero-quality-percent":
                root["qualitySellPercents"]!.AsObject()["silver"] = 0;
                break;
            case "category-percent-too-high":
                root["categorySellPercents"]!.AsObject()["sprinkler"] = 1001;
                break;
            case "item-base-zero":
                EconomyTestData.SetItem(root, "hoe", item => item["basePrice"] = 0);
                break;
            case "item-base-too-high":
                EconomyTestData.SetItem(root, "hoe",
                    item => item["basePrice"] = EconomyPricing.MaximumBasePrice + 1);
                break;
            case "item-bad-id":
                EconomyTestData.SetItem(root, "hoe", item => item["id"] = "Bad ID");
                break;
            case "item-duplicate-id":
                EconomyTestData.SetItem(root, "wateringCan", item => item["id"] = "hoe");
                break;
            default:
                throw new InvalidOperationException($"Defeito desconhecido: {defect}.");
        }
        return root;
    }
}
