using System.Text.Json.Nodes;
using CCChaos.Game.Calendar;
using CCChaos.Game.Economy;
using CCChaos.Game.Farming;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Fixtures originais de comércio: carrega o catálogo autoral real, deriva cenários controlados
/// por JSON e converte horários de calendário em ticks da simulação.
/// </summary>
internal static class CommerceTestData
{
    public const uint Seed = 0xC0FFEE29;

    public static string ProductionJson() =>
        FarmingTestData.ReadContentFile("Content/Data/commerce.json");

    public static JsonObject ProductionDocument() =>
        JsonNode.Parse(ProductionJson())!.AsObject();

    public static CommerceCatalog ProductionCatalog(
        EconomyPricing? pricing = null, ItemCatalog? items = null) =>
        Create(ProductionJson(), pricing, items);

    public static CommerceCatalog Create(string json, EconomyPricing? pricing = null,
        ItemCatalog? items = null)
    {
        ItemCatalog catalog = items ?? FarmingTestData.Items();
        EconomyPricing economy = pricing ?? EconomyTestData.ProductionPricing();
        return CommerceCatalog.Create(CommerceCatalog.Parse(json), catalog, economy);
    }

    public static CommerceCatalog Create(JsonObject document, EconomyPricing? pricing = null,
        ItemCatalog? items = null) => Create(document.ToJsonString(), pricing, items);

    public static JsonObject Commerce(JsonObject document, string id) =>
        document["commerces"]!.AsArray()
            .Select(node => node!.AsObject())
            .Single(commerce => commerce["id"]!.GetValue<string>() == id);

    public static JsonObject Offer(JsonObject commerce, string itemId) =>
        commerce["offers"]!.AsArray()
            .Select(node => node!.AsObject())
            .Single(offer => offer["itemId"]!.GetValue<string>() == itemId);

    public static JsonObject Accept(JsonObject commerce, int index = 0) =>
        commerce["accepts"]!.AsArray()[index]!.AsObject();

    /// <summary>Serialização determinística para comparar snapshots com arrays (valores, não referências).</summary>
    public static string SaveSnapshot<T>(T value) => System.Text.Json.JsonSerializer.Serialize(value);

    /// <summary>Horário de relógio do dia jogável (06:00 = 0 ticks; 26:00 = fim do dia).</summary>
    public static long DayTicks(int day, int hour, int minute = 0)
    {
        if (day < 0) throw new ArgumentOutOfRangeException(nameof(day));
        long minutesIntoDay = (hour - GameCalendar.StartHour) * 60L + minute;
        if (minutesIntoDay < 0 || minutesIntoDay >= 24 * 60)
            throw new ArgumentOutOfRangeException(nameof(hour));
        return day * GameCalendar.DayLengthTicks + minutesIntoDay * TimeSpan.TicksPerMinute;
    }

    public static Inventory InventoryWith(ItemCatalog items, params (string ItemId, int Quantity, CropQuality Quality)[] additions)
    {
        Inventory inventory = Inventory.CreateStarting(items);
        foreach ((string itemId, int quantity, CropQuality quality) in additions)
        {
            int added = inventory.Add(itemId, quantity, items, quality);
            if (added != quantity)
                throw new InvalidOperationException($"Não coube {quantity}x '{itemId}' no inventário de teste.");
        }
        return inventory;
    }
}
