using System.Text.Json.Nodes;
using CCChaos.Game.Economy;
using CCChaos.Game.Farming;

namespace CCChaos.Engine.Tests;

/// <summary>Fixtures originais da economia para testes de preço, carteira e trocas.</summary>
internal static class EconomyTestData
{
    public static string ProductionJson() => FarmingTestData.ReadContentFile("Content/Data/economy.json");

    public static EconomyPricing ProductionPricing() =>
        FarmingTestData.Read(ProductionJson(), EconomyPricing.ReadDocument);

    public static JsonObject ProductionDocument() =>
        JsonNode.Parse(ProductionJson())!.AsObject();

    public static EconomyPricing Pricing(JsonObject document) =>
        FarmingTestData.Read(document.ToJsonString(), EconomyPricing.ReadDocument);

    public static EconomyPricing Pricing(Action<JsonObject> mutate)
    {
        JsonObject document = ProductionDocument();
        mutate(document);
        return Pricing(document);
    }

    public static string LegacyJson() => File.ReadAllText(Path.Combine(
        FarmingTestData.LegacyContentRoot(), "Data", "economy.json"));

    public static EconomyPricing LegacyPricing() =>
        FarmingTestData.Read(LegacyJson(), EconomyPricing.ReadDocument);

    public static ItemCatalog LegacyCatalog() => FarmingTestData.Read(
        File.ReadAllText(Path.Combine(FarmingTestData.LegacyContentRoot(), "Data", "items.json")),
        ItemCatalog.ReadDocument);

    public static JsonObject Item(JsonObject document, string id) =>
        document["items"]!.AsArray()
            .Select(node => node!.AsObject())
            .Single(item => item["id"]!.GetValue<string>() == id);

    public static void SetItem(JsonObject document, string id, Action<JsonObject> mutate) =>
        mutate(Item(document, id));

    public static WalletEntrySaveData Entry(long sequence, long delta, long balanceAfter,
        string reason = "test") => new()
        {
            Sequence = sequence,
            Delta = delta,
            BalanceAfter = balanceAfter,
            Reason = reason,
        };
}
