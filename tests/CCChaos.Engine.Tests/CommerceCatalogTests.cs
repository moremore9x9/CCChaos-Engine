using System.Text.Json.Nodes;
using CCChaos.Game.Calendar;
using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Catálogo comercial autoral: agenda [início, fim), múltiplas janelas, virada de meia-noite,
/// dias/estações/anos fechados, desbloqueio, visitas semanais e validação estrita do documento.
/// </summary>
public sealed class CommerceCatalogTests
{
    private static readonly ItemCatalog Items = FarmingTestData.Items();
    private static readonly EconomyPricing Pricing = EconomyTestData.ProductionPricing();
    private static readonly CommerceCatalog Catalog = CommerceTestData.ProductionCatalog(Pricing, Items);
    private static readonly CommerceState State = CommerceState.Create(Catalog, currentDay: 0);

    [Fact]
    public void ProductionCatalogLoadsAuthoredCommercesAndBindsToProductionMaps()
    {
        Assert.Equal(["farm.buyer", "farm.itinerant", "farm.store"], Catalog.All.Keys.Order());
        Assert.Empty(CommerceCatalog.ValidateDocument(CommerceCatalog.Parse(CommerceTestData.ProductionJson()),
            Items, Pricing));
        Assert.Empty(EconomyContentValidator.Validate(Pricing, Items));

        CommerceCatalog.ValidateBindings(Catalog, new DayTransitionTestWorld().Maps);
    }

    [Fact]
    public void BindingValidationRejectsUnknownMismatchedOrUnboundCatalogEntries()
    {
        var maps = new DayTransitionTestWorld().Maps;

        JsonObject renamed = CommerceTestData.ProductionDocument();
        CommerceTestData.Commerce(renamed, "farm.store")["id"] = "farm.shop";
        Assert.Throws<InvalidDataException>(() => CommerceCatalog.ValidateBindings(
            CommerceTestData.Create(renamed, Pricing, Items), maps));

        JsonObject wrongPoint = CommerceTestData.ProductionDocument();
        CommerceTestData.Commerce(wrongPoint, "farm.store")["pointId"] = "rack.wrong";
        Assert.Throws<InvalidDataException>(() => CommerceCatalog.ValidateBindings(
            CommerceTestData.Create(wrongPoint, Pricing, Items), maps));

        JsonObject extra = CommerceTestData.ProductionDocument();
        JsonObject copy = CommerceTestData.Commerce(extra, "farm.store").DeepClone().AsObject();
        copy["id"] = "farm.extra";
        extra["commerces"]!.AsArray().Add(copy);
        Assert.Throws<InvalidDataException>(() => CommerceCatalog.ValidateBindings(
            CommerceTestData.Create(extra, Pricing, Items), maps));
    }

    [Fact]
    public void StandardStoreScheduleIsHalfOpenAndClosedOnAuthoredWeekday()
    {
        CommerceDefinition store = Catalog.Get("farm.store");
        Assert.Equal(CommerceAvailability.Open,
            CommerceCatalog.EvaluateAvailability(store, State, CommerceTestData.DayTicks(0, 6)));
        Assert.Equal(CommerceAvailability.Open,
            CommerceCatalog.EvaluateAvailability(store, State, CommerceTestData.DayTicks(0, 17, 59)));
        Assert.Equal(CommerceAvailability.ClosedSchedule,
            CommerceCatalog.EvaluateAvailability(store, State, CommerceTestData.DayTicks(0, 18)));
        Assert.Equal(CommerceAvailability.ClosedSchedule,
            CommerceCatalog.EvaluateAvailability(store, State, CommerceTestData.DayTicks(0, 6) - 1));
        Assert.Equal(CommerceAvailability.ClosedSchedule,
            CommerceCatalog.EvaluateAvailability(store, State, -1));
        Assert.Equal(CommerceAvailability.ClosedDay,
            CommerceCatalog.EvaluateAvailability(store, State, CommerceTestData.DayTicks(6, 9)));
        Assert.Equal(CommerceAvailability.Open,
            CommerceCatalog.EvaluateAvailability(store, State, CommerceTestData.DayTicks(7, 9)));

        CommerceDefinition buyer = Catalog.Get("farm.buyer");
        Assert.Equal(CommerceAvailability.Open,
            CommerceCatalog.EvaluateAvailability(buyer, State, CommerceTestData.DayTicks(6, 9)));
        Assert.Equal(CommerceAvailability.Open,
            CommerceCatalog.EvaluateAvailability(buyer, State, CommerceTestData.DayTicks(0, 19, 59)));
        Assert.Equal(CommerceAvailability.ClosedSchedule,
            CommerceCatalog.EvaluateAvailability(buyer, State, CommerceTestData.DayTicks(0, 20)));
    }

    [Fact]
    public void ItinerantOnlyOpensOnVisitDayAndCurrentOffer()
    {
        CommerceDefinition itinerant = Catalog.Get("farm.itinerant");
        long friday = CommerceTestData.DayTicks(4, 9);
        long sunday = CommerceTestData.DayTicks(6, 9);
        // A disponibilidade segue dias de visita e agenda; a oferta do dia é outro contrato.
        Assert.Equal(CommerceAvailability.Open,
            CommerceCatalog.EvaluateAvailability(itinerant, State, friday));
        Assert.Equal(CommerceAvailability.Open,
            CommerceCatalog.EvaluateAvailability(itinerant, State, sunday));
        Assert.Equal(CommerceAvailability.ClosedDay,
            CommerceCatalog.EvaluateAvailability(itinerant, State, CommerceTestData.DayTicks(0, 9)));
        Assert.Equal(CommerceAvailability.ClosedDay,
            CommerceCatalog.EvaluateAvailability(itinerant, State, CommerceTestData.DayTicks(5, 9)));

        CommerceState visit = State.EnsureItinerantOffer(Catalog, Items, Pricing,
            CommerceTestData.Seed, friday);
        Assert.Equal(CommerceAvailability.Open,
            CommerceCatalog.EvaluateAvailability(itinerant, visit, friday));
        Assert.Equal(CommerceAvailability.ClosedSchedule,
            CommerceCatalog.EvaluateAvailability(itinerant, visit, CommerceTestData.DayTicks(4, 7, 59)));
        Assert.Equal(CommerceAvailability.Open,
            CommerceCatalog.EvaluateAvailability(itinerant, visit, CommerceTestData.DayTicks(4, 8)));
        Assert.Equal(CommerceAvailability.ClosedSchedule,
            CommerceCatalog.EvaluateAvailability(itinerant, visit, CommerceTestData.DayTicks(4, 20)));
    }

    [Fact]
    public void MultipleWindowsAndMidnightCrossingUseHalfOpenMinuteRanges()
    {
        CommerceDefinition multiple = new("test.windows", "Janelas", "building", "farm", "rack.farm",
            [new CommerceScheduleWindow(360, 540), new CommerceScheduleWindow(900, 1200)]);
        Assert.Equal(CommerceAvailability.Open,
            CommerceCatalog.EvaluateAvailability(multiple, State, CommerceTestData.DayTicks(0, 6)));
        Assert.Equal(CommerceAvailability.Open,
            CommerceCatalog.EvaluateAvailability(multiple, State, CommerceTestData.DayTicks(0, 8, 59)));
        Assert.Equal(CommerceAvailability.ClosedSchedule,
            CommerceCatalog.EvaluateAvailability(multiple, State, CommerceTestData.DayTicks(0, 9)));
        Assert.Equal(CommerceAvailability.ClosedSchedule,
            CommerceCatalog.EvaluateAvailability(multiple, State, CommerceTestData.DayTicks(0, 14, 59)));
        Assert.Equal(CommerceAvailability.Open,
            CommerceCatalog.EvaluateAvailability(multiple, State, CommerceTestData.DayTicks(0, 15)));
        Assert.Equal(CommerceAvailability.Open,
            CommerceCatalog.EvaluateAvailability(multiple, State, CommerceTestData.DayTicks(0, 19, 59)));
        Assert.Equal(CommerceAvailability.ClosedSchedule,
            CommerceCatalog.EvaluateAvailability(multiple, State, CommerceTestData.DayTicks(0, 20)));

        CommerceDefinition overnight = new("test.night", "Noturno", "service", "farm", "rack.farm",
            [new CommerceScheduleWindow(1380, 420)]);
        Assert.Equal(CommerceAvailability.ClosedSchedule,
            CommerceCatalog.EvaluateAvailability(overnight, State, CommerceTestData.DayTicks(0, 22, 59)));
        Assert.Equal(CommerceAvailability.Open,
            CommerceCatalog.EvaluateAvailability(overnight, State, CommerceTestData.DayTicks(0, 23)));
        Assert.Equal(CommerceAvailability.Open,
            CommerceCatalog.EvaluateAvailability(overnight, State, CommerceTestData.DayTicks(0, 24, 30)));
        Assert.Equal(CommerceAvailability.Open,
            CommerceCatalog.EvaluateAvailability(overnight, State, CommerceTestData.DayTicks(0, 25, 59)));
        Assert.Equal(CommerceAvailability.Open,
            CommerceCatalog.EvaluateAvailability(overnight, State, CommerceTestData.DayTicks(0, 26)));
        Assert.Equal(CommerceAvailability.Open,
            CommerceCatalog.EvaluateAvailability(overnight, State, CommerceTestData.DayTicks(0, 6, 30)));
        Assert.Equal(CommerceAvailability.ClosedSchedule,
            CommerceCatalog.EvaluateAvailability(overnight, State, CommerceTestData.DayTicks(0, 7)));
    }

    [Fact]
    public void ClosedSeasonYearAndUnlockFlagsTakePrecedenceOverSchedule()
    {
        CommerceDefinition seasonal = new("test.season", "Estação", "building", "farm", "rack.farm",
            [new CommerceScheduleWindow(360, 1200)], ClosedSeasons: [1], ClosedYears: [2],
            RequiresFlag: "festival.open");
        long springDay = CommerceTestData.DayTicks(2, 9);
        long summerDay = CommerceTestData.DayTicks(28 + 2, 9);
        long yearTwoDay = CommerceTestData.DayTicks(GameCalendar.DaysPerYear + 2, 9);
        Assert.Equal(1, GameDate.FromDayIndex(28 + 2).SeasonIndex);
        Assert.Equal(2, GameDate.FromDayIndex(GameCalendar.DaysPerYear + 2).Year);

        Assert.Equal(CommerceAvailability.Locked,
            CommerceCatalog.EvaluateAvailability(seasonal, State, springDay));
        // A trava tem precedência mesmo em dia fechado/estação fechada.
        Assert.Equal(CommerceAvailability.Locked,
            CommerceCatalog.EvaluateAvailability(seasonal, State, summerDay));

        CommerceState unlocked = State.Unlock("festival.open");
        Assert.Equal(CommerceAvailability.Open,
            CommerceCatalog.EvaluateAvailability(seasonal, unlocked, springDay));
        Assert.Equal(CommerceAvailability.ClosedSeason,
            CommerceCatalog.EvaluateAvailability(seasonal, unlocked, summerDay));
        Assert.Equal(CommerceAvailability.ClosedYear,
            CommerceCatalog.EvaluateAvailability(seasonal, unlocked, yearTwoDay));
    }

    [Fact]
    public void SyntheticClosedDayTakesPrecedenceOverSeasonAndYear()
    {
        CommerceDefinition definition = new("test.closed", "Fechado", "building", "farm", "rack.farm",
            [new CommerceScheduleWindow(360, 1200)], ClosedDays: [2], ClosedSeasons: [0], ClosedYears: [1]);
        // EvaluateAvailability: dia fechado primeiro, depois estação/ano.
        Assert.Equal(CommerceAvailability.ClosedDay,
            CommerceCatalog.EvaluateAvailability(definition, State, CommerceTestData.DayTicks(2, 9)));
    }

    [Theory]
    [MemberData(nameof(InvalidDocuments))]
    public void MalformedCommerceDocumentIsRejectedWithDiagnostic(string name, Action<JsonObject> mutate)
    {
        JsonObject document = CommerceTestData.ProductionDocument();
        mutate(document);
        CommerceDocument parsed = CommerceCatalog.Parse(document.ToJsonString());
        List<EconomyContentError> errors = CommerceCatalog.ValidateDocument(parsed, Items, Pricing);

        Assert.True(errors.Count > 0, $"Caso '{name}' deveria falhar na validação.");
        Assert.All(errors, error => Assert.Equal(CommerceCatalog.ContentPath, error.Path));
        Assert.Throws<InvalidDataException>(() => CommerceCatalog.Create(parsed, Items, Pricing));
    }

    public static TheoryData<string, Action<JsonObject>> InvalidDocuments() => new()
    {
        { "duplicate-id", doc => doc["commerces"]!.AsArray()[1]!["id"] = "farm.store" },
        { "blank-name", doc => CommerceTestData.Commerce(doc, "farm.store")["name"] = "  " },
        { "invalid-kind", doc => CommerceTestData.Commerce(doc, "farm.store")["kind"] = "mall" },
        { "invalid-map", doc => CommerceTestData.Commerce(doc, "farm.store")["mapId"] = "farm map" },
        { "blank-point", doc => CommerceTestData.Commerce(doc, "farm.store")["pointId"] = "" },
        { "empty-schedule", doc => CommerceTestData.Commerce(doc, "farm.store")["schedule"] = new JsonArray() },
        { "equal-window", doc => CommerceTestData.Commerce(doc, "farm.store")["schedule"]![0]!["endMinute"] = 360 },
        { "window-before-day", doc => CommerceTestData.Commerce(doc, "farm.store")["schedule"]![0]!["startMinute"] = 359 },
        { "window-after-day", doc => CommerceTestData.Commerce(doc, "farm.store")["schedule"]![0]!["endMinute"] = 1561 },
        { "closed-day", doc => CommerceTestData.Commerce(doc, "farm.store")["closedDays"] = new JsonArray(7) },
        { "closed-season", doc => CommerceTestData.Commerce(doc, "farm.store")["closedSeasons"] = new JsonArray(4) },
        { "closed-year", doc => CommerceTestData.Commerce(doc, "farm.store")["closedYears"] = new JsonArray(0) },
        { "flag-blank", doc => CommerceTestData.Commerce(doc, "farm.store")["requiresFlag"] = " " },
        { "unknown-offer", doc => CommerceTestData.Offer(CommerceTestData.Commerce(doc, "farm.store"), "cropASeed")["itemId"] = "unknownSeed" },
        { "non-buyable-offer", doc => CommerceTestData.Offer(CommerceTestData.Commerce(doc, "farm.store"), "cropASeed")["itemId"] = "cropAProduce" },
        { "duplicate-offer", doc =>
            {
                JsonObject store = CommerceTestData.Commerce(doc, "farm.store");
                JsonObject copy = CommerceTestData.Offer(store, "cropASeed").DeepClone().AsObject();
                store["offers"]!.AsArray().Add(copy);
            } },
        { "bad-stock-rule", doc => CommerceTestData.Offer(CommerceTestData.Commerce(doc, "farm.store"), "cropASeed")["stockRule"] = "weekly" },
        { "infinite-wrong-stock", doc => CommerceTestData.Offer(CommerceTestData.Commerce(doc, "farm.store"), "wood")["stock"] = 5 },
        { "daily-negative-stock", doc => CommerceTestData.Offer(CommerceTestData.Commerce(doc, "farm.store"), "cropASeed")["stock"] = -1 },
        { "offer-price", doc => CommerceTestData.Offer(CommerceTestData.Commerce(doc, "farm.store"), "cropASeed")["pricePercent"] = 1001 },
        { "offer-limit", doc => CommerceTestData.Offer(CommerceTestData.Commerce(doc, "farm.store"), "cropASeed")["maxPerTransaction"] = -1 },
        { "empty-accept", doc =>
            {
                JsonObject accept = CommerceTestData.Accept(CommerceTestData.Commerce(doc, "farm.buyer"));
                accept["categories"] = new JsonArray();
                accept["items"] = new JsonArray();
            } },
        { "accept-price", doc => CommerceTestData.Accept(CommerceTestData.Commerce(doc, "farm.buyer"))["pricePercent"] = 0 },
        { "accept-category", doc => CommerceTestData.Accept(CommerceTestData.Commerce(doc, "farm.buyer"))["categories"] = new JsonArray("monster") },
        { "accept-item", doc => CommerceTestData.Accept(CommerceTestData.Commerce(doc, "farm.buyer"))["items"] = new JsonArray("unknownItem") },
        { "accept-non-sellable", doc => CommerceTestData.Accept(CommerceTestData.Commerce(doc, "farm.buyer"))["items"] = new JsonArray("hoe") },
        { "itinerant-duplicate-pool", doc =>
            {
                JsonObject itinerant = CommerceTestData.Commerce(doc, "farm.itinerant");
                JsonArray pool = itinerant["itinerantPool"]!.AsArray();
                pool[1] = pool[0]!.GetValue<string>();
            } },
        { "itinerant-non-buyable", doc =>
            {
                JsonObject itinerant = CommerceTestData.Commerce(doc, "farm.itinerant");
                itinerant["itinerantPool"]![0] = "cropAProduce";
            } },
        { "itinerant-offer-count", doc => CommerceTestData.Commerce(doc, "farm.itinerant")["itinerantOfferCount"] = 11 },
        { "itinerant-stock", doc => CommerceTestData.Commerce(doc, "farm.itinerant")["itinerantStock"] = 0 },
        { "itinerant-range", doc =>
            {
                JsonObject itinerant = CommerceTestData.Commerce(doc, "farm.itinerant");
                itinerant["itinerantPriceMinPercent"] = 300;
                itinerant["itinerantPriceMaxPercent"] = 120;
            } },
        { "itinerant-days-empty", doc => CommerceTestData.Commerce(doc, "farm.itinerant")["itinerantVisitDays"] = new JsonArray() },
        { "itinerant-days-duplicate", doc => CommerceTestData.Commerce(doc, "farm.itinerant")["itinerantVisitDays"] = new JsonArray(4, 4) },
        { "itinerant-limit", doc => CommerceTestData.Commerce(doc, "farm.itinerant")["itinerantMaxPerTransaction"] = -1 },
    };
}
