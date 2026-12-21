using CCChaos.Game.Calendar;
using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Estado comercial persistido: estoque finito/infinito, reposição idempotente por dia,
/// oferta itinerante determinística/isolada, consumo preservado em reload e validação estrita.
/// </summary>
public sealed class CommerceStateTests
{
    private static readonly ItemCatalog Items = FarmingTestData.Items();
    private static readonly EconomyPricing Pricing = EconomyTestData.ProductionPricing();
    private static readonly CommerceCatalog Catalog = CommerceTestData.ProductionCatalog(Pricing, Items);

    [Fact]
    public void CreateStartsDailyStockAtConfiguredAmountsAndInfiniteStockUntracked()
    {
        CommerceState state = CommerceState.Create(Catalog, currentDay: 0);
        Assert.Equal(0, state.Revision);
        Assert.Null(state.Itinerant);
        Assert.False(state.HasFlag("any"));

        Assert.Equal(12, state.RemainingShopStock(Catalog, "farm.store", "cropASeed"));
        Assert.Equal(8, state.RemainingShopStock(Catalog, "farm.store", "cropBSeed"));
        Assert.Equal(6, state.RemainingShopStock(Catalog, "farm.store", "fertilizerQualityBasic"));
        Assert.Equal(4, state.RemainingShopStock(Catalog, "farm.store", "fertilizerSpeedBasic"));
        Assert.Equal(2, state.RemainingShopStock(Catalog, "farm.store", "sprinklerBasic"));
        Assert.Equal(-1, state.RemainingShopStock(Catalog, "farm.store", "wood"));
        Assert.Equal(0, state.RemainingShopStock(Catalog, "farm.store", "cropAProduce"));
        Assert.Equal(0, state.RemainingShopStock(Catalog, "farm.buyer", "cropASeed"));

        CommerceStateSaveData capture = state.Capture();
        Assert.Equal(["farm.buyer", "farm.store"], capture.Shops!.Select(shop => shop.Id).ToArray());
        Assert.All(capture.Shops!, shop => Assert.Equal(0, shop.LastRestockDay));
        Assert.Null(capture.Itinerant);
        Assert.Null(capture.UnlockedFlags);
    }

    [Fact]
    public void RestockResetsOnlyDailyOffersOncePerDayAndKeepsInfiniteStock()
    {
        CommerceState day0 = CommerceState.Create(Catalog, currentDay: 0);
        Assert.True(day0.TryConsumeOffer(Catalog, "farm.store", "cropASeed", 5, out CommerceState? afterBuy));
        Assert.Equal(7, afterBuy!.RemainingShopStock(Catalog, "farm.store", "cropASeed"));
        Assert.True(afterBuy.TryConsumeOffer(Catalog, "farm.store", "wood", 10, out CommerceState? afterWood));
        Assert.Same(afterBuy, afterWood);
        Assert.Equal(7, afterWood!.RemainingShopStock(Catalog, "farm.store", "cropASeed"));

        Assert.Same(afterWood, afterWood.Restock(Catalog, 0));
        Assert.Equal(7, afterWood.Restock(Catalog, 0).RemainingShopStock(Catalog, "farm.store", "cropASeed"));

        CommerceState day1 = afterWood.Restock(Catalog, 1);
        Assert.NotSame(afterWood, day1);
        Assert.Equal(afterWood.Revision + 1, day1.Revision);
        Assert.Equal(12, day1.RemainingShopStock(Catalog, "farm.store", "cropASeed"));
        Assert.Equal(8, day1.RemainingShopStock(Catalog, "farm.store", "cropBSeed"));
        Assert.Equal(-1, day1.RemainingShopStock(Catalog, "farm.store", "wood"));
        Assert.Same(day1, day1.Restock(Catalog, 1));
        Assert.Same(day1, day1.Restock(Catalog, 0));

        Assert.True(day1.TryConsumeOffer(Catalog, "farm.store", "cropASeed", 3, out CommerceState? day1Consumed));
        Assert.Equal(9, day1Consumed!.RemainingShopStock(Catalog, "farm.store", "cropASeed"));
        CommerceState day2 = day1Consumed.Restock(Catalog, 2);
        Assert.Equal(12, day2.RemainingShopStock(Catalog, "farm.store", "cropASeed"));

        CommerceStateSaveData saved = day2.Capture();
        Assert.Equal(12, saved.Shops!.Single(shop => shop.Id == "farm.store")
            .Offers!.Single(offer => offer.ItemId == "cropASeed").RemainingStock);
        Assert.Equal(2, saved.Shops!.Single(shop => shop.Id == "farm.store").LastRestockDay);

        CommerceState restored = CommerceState.Restore(saved, Catalog, Pricing, Items, currentDay: 2);
        Assert.Equal(12, restored.RemainingShopStock(Catalog, "farm.store", "cropASeed"));
        Assert.Same(restored, restored.Restock(Catalog, 2));
    }

    [Fact]
    public void ItinerantOfferIsDeterministicPerSeedDayAndCommerceIdentity()
    {
        long friday = CommerceTestData.DayTicks(4, 9);
        CommerceState first = CommerceState.Create(Catalog, 4)
            .EnsureItinerantOffer(Catalog, Items, Pricing, CommerceTestData.Seed, friday);
        var arbitrary = new Random(12345);
        for (int i = 0; i < 100; i++) arbitrary.Next();
        _ = new CCChaos.Engine.Randomness.DeterministicRandom((ulong)arbitrary.Next());
        CommerceState second = CommerceState.Create(Catalog, 4)
            .EnsureItinerantOffer(Catalog, Items, Pricing, CommerceTestData.Seed, friday);

        Assert.NotNull(first.Itinerant);
        Assert.Equal("farm.itinerant", first.Itinerant!.CommerceId);
        Assert.Equal(4, first.Itinerant.VisitDay);
        Assert.Equal(3, first.Itinerant.Offers.Length);
        Assert.Equal(3, first.Itinerant.Offers.Select(offer => offer.ItemId).Distinct().Count());
        Assert.All(first.Itinerant.Offers, offer =>
        {
            Assert.Contains(offer.ItemId, Catalog.Get("farm.itinerant").ItinerantPool!);
            Assert.Equal(2, offer.RemainingStock);
            Assert.Equal(1, offer.MaxPerTransaction);
            long minimum = Pricing.GetSellPrice(Items, offer.ItemId, CropQuality.Normal, 120);
            long maximum = Pricing.GetSellPrice(Items, offer.ItemId, CropQuality.Normal, 300);
            Assert.InRange(offer.UnitPrice, minimum, maximum);
        });
        Assert.Equal(CommerceTestData.SaveSnapshot(first.Capture()),
            CommerceTestData.SaveSnapshot(second.Capture()));
        Assert.Same(first, first.EnsureItinerantOffer(Catalog, Items, Pricing, CommerceTestData.Seed, friday));
        // O mesmo estado/dia preserva a oferta já sorteada mesmo se outro seed for apresentado.
        Assert.Same(first, first.EnsureItinerantOffer(Catalog, Items, Pricing, CommerceTestData.Seed + 1, friday));

        CommerceState differentSeed = CommerceState.Create(Catalog, 4)
            .EnsureItinerantOffer(Catalog, Items, Pricing, CommerceTestData.Seed + 1, friday);
        Assert.NotEqual(CommerceTestData.SaveSnapshot(first.Capture()),
            CommerceTestData.SaveSnapshot(differentSeed.Capture()));

        long nextFriday = CommerceTestData.DayTicks(11, 9);
        CommerceState nextVisit = first.EnsureItinerantOffer(Catalog, Items, Pricing,
            CommerceTestData.Seed, nextFriday);
        Assert.Equal(11, nextVisit.Itinerant!.VisitDay);
        Assert.NotEqual(CommerceTestData.SaveSnapshot(first.Itinerant.Offers),
            CommerceTestData.SaveSnapshot(nextVisit.Itinerant.Offers));

        CommerceState nonVisit = CommerceState.Create(Catalog, 0)
            .EnsureItinerantOffer(Catalog, Items, Pricing, CommerceTestData.Seed, CommerceTestData.DayTicks(0, 9));
        Assert.Null(nonVisit.Itinerant);
        Assert.Equal(0, nonVisit.Revision);
    }

    [Fact]
    public void ConsumedItinerantStockSurvivesCaptureAndReloadWithoutReroll()
    {
        long friday = CommerceTestData.DayTicks(4, 9);
        CommerceState visit = CommerceState.Create(Catalog, 4)
            .EnsureItinerantOffer(Catalog, Items, Pricing, CommerceTestData.Seed, friday);
        CommerceItinerantOfferState target = visit.Itinerant!.Offers[0];
        Assert.True(visit.TryConsumeOffer(Catalog, "farm.itinerant", target.ItemId, 1, out CommerceState? consumed));
        Assert.Equal(1, consumed!.Itinerant!.Offers[0].RemainingStock);
        Assert.Equal(2, consumed.Itinerant.Offers[1].RemainingStock);

        CommerceStateSaveData saved = consumed.Capture();
        CommerceState restored = CommerceState.Restore(saved, Catalog, Pricing, Items, currentDay: 4);
        Assert.Equal(1, restored.Itinerant!.Offers[0].RemainingStock);
        Assert.Equal(target.UnitPrice, restored.Itinerant.Offers[0].UnitPrice);
        Assert.Same(restored, restored.EnsureItinerantOffer(Catalog, Items, Pricing,
            CommerceTestData.Seed, friday));
        Assert.True(restored.TryConsumeOffer(Catalog, "farm.itinerant", target.ItemId, 1,
            out CommerceState? last));
        Assert.Equal(0, last!.Itinerant!.Offers[0].RemainingStock);
        Assert.False(last.TryConsumeOffer(Catalog, "farm.itinerant", target.ItemId, 1, out _));

        CommerceState sunday = restored.EnsureItinerantOffer(Catalog, Items, Pricing,
            CommerceTestData.Seed, CommerceTestData.DayTicks(6, 9));
        Assert.Equal(6, sunday.Itinerant!.VisitDay);
        Assert.All(sunday.Itinerant.Offers, offer => Assert.Equal(2, offer.RemainingStock));

        CommerceState nonVisit = sunday.EnsureItinerantOffer(Catalog, Items, Pricing,
            CommerceTestData.Seed, CommerceTestData.DayTicks(7, 9));
        Assert.Same(sunday, nonVisit);
    }

    [Fact]
    public void UnlockFlagsAreIdempotentAndPersisted()
    {
        CommerceState initial = CommerceState.Create(Catalog, 0);
        CommerceState unlocked = initial.Unlock("festival.open");
        Assert.Equal(1, unlocked.Revision);
        Assert.True(unlocked.HasFlag("festival.open"));
        Assert.Same(unlocked, unlocked.Unlock("festival.open"));
        Assert.Equal(1, unlocked.Revision);

        CommerceState restored = CommerceState.Restore(unlocked.Capture(), Catalog, Pricing, Items, 0);
        Assert.True(restored.HasFlag("festival.open"));
        Assert.Throws<ArgumentException>(() => restored.Unlock(" "));
        Assert.Throws<ArgumentException>(() => restored.Unlock("bad\nflag"));
        Assert.Throws<ArgumentException>(() => restored.Unlock(new string('x', 65)));
    }

    [Fact]
    public void RestoreNullCreatesInitialStateAndMissingDailyOffersAreFilled()
    {
        CommerceState initial = CommerceState.Restore(null, Catalog, Pricing, Items, currentDay: 3);
        Assert.Equal(12, initial.RemainingShopStock(Catalog, "farm.store", "cropASeed"));
        Assert.Null(initial.Itinerant);

        var partial = new CommerceStateSaveData
        {
            Shops = [new CommerceShopStateSaveData { Id = "farm.store", LastRestockDay = 3, Offers = [] }],
        };
        CommerceState restored = CommerceState.Restore(partial, Catalog, Pricing, Items, currentDay: 3);
        Assert.Equal(12, restored.RemainingShopStock(Catalog, "farm.store", "cropASeed"));
        Assert.Equal(8, restored.RemainingShopStock(Catalog, "farm.store", "cropBSeed"));
        Assert.Equal(2, restored.RemainingShopStock(Catalog, "farm.store", "sprinklerBasic"));
        Assert.Equal(0, restored.RemainingShopStock(Catalog, "farm.store", "unknownItem"));
    }

    [Fact]
    public void MalformedSavedStateIsRejectedBeforeRestoring()
    {
        CommerceState valid = CommerceState.Create(Catalog, 4)
            .EnsureItinerantOffer(Catalog, Items, Pricing, CommerceTestData.Seed, CommerceTestData.DayTicks(4, 9));
        CommerceStateSaveData saved = valid.Capture();

        CommerceStateSaveData negativeShopDay = saved with
        {
            Shops = [saved.Shops![0] with { LastRestockDay = -1 }],
        };
        Assert.Throws<InvalidDataException>(() =>
            CommerceState.Restore(negativeShopDay, Catalog, Pricing, Items, 4));

        CommerceStateSaveData duplicateShop = saved with
        {
            Shops = [saved.Shops![0], saved.Shops[0]],
        };
        Assert.Throws<InvalidDataException>(() =>
            CommerceState.Restore(duplicateShop, Catalog, Pricing, Items, 4));

        CommerceStateSaveData unknownShop = saved with
        {
            Shops = [saved.Shops![0] with { Id = "farm.unknown" }],
        };
        Assert.Throws<InvalidDataException>(() =>
            CommerceState.Restore(unknownShop, Catalog, Pricing, Items, 4));

        CommerceStateSaveData itinerantAsShop = saved with
        {
            Shops = [saved.Shops![0] with { Id = "farm.itinerant" }],
        };
        Assert.Throws<InvalidDataException>(() =>
            CommerceState.Restore(itinerantAsShop, Catalog, Pricing, Items, 4));

        CommerceStateSaveData overStock = saved with
        {
            Shops = [new CommerceShopStateSaveData
            {
                Id = "farm.store",
                LastRestockDay = 4,
                Offers = [new CommerceOfferStateSaveData { ItemId = "cropASeed", RemainingStock = 13 }],
            }],
        };
        Assert.Throws<InvalidDataException>(() =>
            CommerceState.Restore(overStock, Catalog, Pricing, Items, 4));

        CommerceStateSaveData unknownOffer = saved with
        {
            Shops = [new CommerceShopStateSaveData
            {
                Id = "farm.store",
                LastRestockDay = 4,
                Offers = [new CommerceOfferStateSaveData { ItemId = "cropBProduce", RemainingStock = 1 }],
            }],
        };
        Assert.Throws<InvalidDataException>(() =>
            CommerceState.Restore(unknownOffer, Catalog, Pricing, Items, 4));

        CommerceItinerantStateSaveData validItinerant = saved.Itinerant!;
        Assert.Throws<InvalidDataException>(() => CommerceState.Restore(saved with
        {
            Itinerant = validItinerant with { CommerceId = "farm.unknown" },
        }, Catalog, Pricing, Items, 4));
        Assert.Throws<InvalidDataException>(() => CommerceState.Restore(saved with
        {
            Itinerant = validItinerant with { VisitDay = -1 },
        }, Catalog, Pricing, Items, 4));
        Assert.Throws<InvalidDataException>(() => CommerceState.Restore(saved with
        {
            Itinerant = validItinerant with { Offers = [] },
        }, Catalog, Pricing, Items, 4));
        Assert.Throws<InvalidDataException>(() => CommerceState.Restore(saved with
        {
            Itinerant = validItinerant with
            {
                Offers = validItinerant.Offers
                    .Append(validItinerant.Offers[0] with { ItemId = "wood" }).ToArray(),
            },
        }, Catalog, Pricing, Items, 4));
        Assert.Throws<InvalidDataException>(() => CommerceState.Restore(saved with
        {
            Itinerant = validItinerant with
            {
                Offers = [validItinerant.Offers[0] with { RemainingStock = 3 }],
            },
        }, Catalog, Pricing, Items, 4));
        Assert.Throws<InvalidDataException>(() => CommerceState.Restore(saved with
        {
            Itinerant = validItinerant with
            {
                Offers = [validItinerant.Offers[0] with { UnitPrice = 1 }],
            },
        }, Catalog, Pricing, Items, 4));
        Assert.Throws<InvalidDataException>(() => CommerceState.Restore(saved with
        {
            Itinerant = validItinerant with
            {
                Offers = [validItinerant.Offers[0] with { MaxPerTransaction = 2 }],
            },
        }, Catalog, Pricing, Items, 4));
        Assert.Throws<InvalidDataException>(() => CommerceState.Restore(saved with
        {
            Itinerant = validItinerant with
            {
                Offers = [validItinerant.Offers[0] with { ItemId = "cropAProduce" }],
            },
        }, Catalog, Pricing, Items, 4));
        Assert.Throws<InvalidDataException>(() => CommerceState.Restore(saved with
        {
            Itinerant = validItinerant with
            {
                Offers = [validItinerant.Offers[0], validItinerant.Offers[0]],
            },
        }, Catalog, Pricing, Items, 4));
        Assert.Throws<InvalidDataException>(() => CommerceState.Restore(saved with
        {
            UnlockedFlags = ["flag", "flag"],
        }, Catalog, Pricing, Items, 4));
        Assert.Throws<InvalidDataException>(() => CommerceState.Restore(saved with
        {
            UnlockedFlags = ["bad\nflag"],
        }, Catalog, Pricing, Items, 4));
    }
}
