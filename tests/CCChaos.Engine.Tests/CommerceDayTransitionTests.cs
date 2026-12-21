using CCChaos.Engine.Maps;
using CCChaos.Engine.Persistence;
using CCChaos.Engine.Simulation;
using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Economy;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Integração do comércio com a transação de dia: reposição por dia, oferta itinerante
/// determinística por seed/dia e rejeição antes de gravar quando falta clima/preços.
/// </summary>
public sealed class CommerceDayTransitionTests
{
    [Fact]
    public void TransitionRestocksDailyOffersAndCreatesDeterministicItinerantOfferOnFriday()
    {
        var world = new DayTransitionTestWorld();
        string directory = Path.Combine("/tmp/opencode", $"ccchaos-29e-commerce-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            var store = new JsonSaveStore<DemoSaveData>(new TestLocation(directory), "save.json", 1);
            long ticks = 3 * GameCalendar.DayLengthTicks + 8 * TimeSpan.TicksPerHour;
            var time = new SimulationClockState(ticks, 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
            Assert.True(store.Save(world.CaptureBaseline(time)).Succeeded);

            EconomyPricing pricing = EconomyTestData.ProductionPricing();
            CommerceCatalog catalog = CommerceTestData.ProductionCatalog(pricing, world.Farming.Items);
            CommerceState commerce = CommerceState.Create(catalog, 3);
            Assert.True(commerce.TryConsumeOffer(catalog, "farm.store", "cropASeed", 5,
                out CommerceState? consumed));
            commerce = consumed!;
            Assert.Equal(7, commerce.RemainingShopStock(catalog, "farm.store", "cropASeed"));
            var weather = ValleyWeather.Create(CommerceTestData.Seed, 3);
            DayTransitionContext context = world.Context(time) with
            {
                Wallet = Wallet.Create(pricing).CaptureState(),
                Pricing = pricing,
                Weather = weather,
                Commerce = commerce,
                CommerceCatalog = catalog,
            };

            DayTransitionPrepared<WakeScene>? prepared = null;
            string? invalid = null;
            SaveWriteResult? writeFailure = null;
            int published = 0;
            bool result = DayTransitionRunner.TryRun(ticks, voluntarySleep: true, context,
                AuthoredNpcStates, (_, _, _, _, _) => new WakeScene(), store.Save,
                value => { published++; prepared = value; }, _ => { },
                message => invalid = message, value => writeFailure = value);

            Assert.True(result);
            Assert.Equal(1, published);
            Assert.Null(invalid);
            Assert.Null(writeFailure);
            DemoSaveData candidate = prepared!.Candidate;
            Assert.NotNull(candidate.Commerce);
            Assert.Equal(4, prepared.Plan.FarmingDay);
            long wakeTicks = 4 * GameCalendar.DayLengthTicks;
            Assert.Equal(wakeTicks, candidate.WorldTime.WorldTicks);

            CommerceState expected = commerce.Restock(catalog, 4)
                .EnsureItinerantOffer(catalog, world.Farming.Items, pricing, weather.Seed, wakeTicks);
            Assert.Equal(CommerceTestData.SaveSnapshot(expected.Capture()),
                CommerceTestData.SaveSnapshot(candidate.Commerce));
            candidate.Commerce!.ValidateStructure();
            CommerceState transitioned = CommerceState.Restore(candidate.Commerce, catalog, pricing,
                world.Farming.Items, currentDay: 4);
            Assert.Equal(12, transitioned.RemainingShopStock(catalog, "farm.store", "cropASeed"));
            Assert.Equal(8, transitioned.RemainingShopStock(catalog, "farm.store", "cropBSeed"));
            Assert.Equal(-1, transitioned.RemainingShopStock(catalog, "farm.store", "wood"));
            Assert.NotNull(transitioned.Itinerant);
            Assert.Equal(4, transitioned.Itinerant!.VisitDay);
            Assert.Equal(3, transitioned.Itinerant.Offers.Length);
            Assert.All(transitioned.Itinerant.Offers, offer =>
            {
                Assert.Equal(2, offer.RemainingStock);
                Assert.Equal(1, offer.MaxPerTransaction);
            });

            SaveLoadResult<DemoSaveData> loaded = store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
            Assert.Equal(CommerceTestData.SaveSnapshot(candidate.Commerce),
                CommerceTestData.SaveSnapshot(loaded.Value!.Commerce));
            CommerceState reloaded = CommerceState.Restore(loaded.Value.Commerce, catalog, pricing,
                world.Farming.Items, currentDay: 4);
            Assert.Equal(CommerceTestData.SaveSnapshot(transitioned.Capture()),
                CommerceTestData.SaveSnapshot(reloaded.Capture()));
            Assert.Same(reloaded, reloaded.Restock(catalog, 4));
            Assert.Same(reloaded, reloaded.EnsureItinerantOffer(catalog, world.Farming.Items,
                pricing, weather.Seed, wakeTicks + 5 * TimeSpan.TicksPerHour));
            // A carteira transportada sem venda/compra permanece intacta na publicação.
            Assert.Equal(500, candidate.Wallet!.Gold);
            Assert.Equal(0, candidate.Wallet.Revision);
            Assert.Empty(candidate.Wallet.Entries);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TransitionCommerceMissingWeatherOrPricingIsRejectedBeforeWriteOrPublish(bool missingWeather)
    {
        var world = new DayTransitionTestWorld();
        string directory = Path.Combine("/tmp/opencode", $"ccchaos-29e-commerce-invalid-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            var store = new JsonSaveStore<DemoSaveData>(new TestLocation(directory), "save.json", 1);
            long ticks = 3 * GameCalendar.DayLengthTicks + 8 * TimeSpan.TicksPerHour;
            var time = new SimulationClockState(ticks, 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
            Assert.True(store.Save(world.CaptureBaseline(time)).Succeeded);
            string savePath = Path.Combine(directory, "save.json");
            byte[] oldSave = File.ReadAllBytes(savePath);
            EconomyPricing pricing = EconomyTestData.ProductionPricing();
            CommerceCatalog catalog = CommerceTestData.ProductionCatalog(pricing, world.Farming.Items);
            CommerceState commerce = CommerceState.Create(catalog, 3);
            DayTransitionContext context = world.Context(time) with
            {
                Pricing = missingWeather ? pricing : null,
                Weather = missingWeather ? null : ValleyWeather.Create(CommerceTestData.Seed, 3),
                Commerce = commerce,
                CommerceCatalog = catalog,
            };
            int writes = 0;
            int published = 0;
            int invalid = 0;

            bool result = DayTransitionRunner.TryRun(ticks, voluntarySleep: true, context,
                AuthoredNpcStates, (_, _, _, _, _) => new WakeScene(),
                _ => { writes++; return new SaveWriteResult(true); },
                _ => published++, _ => { }, _ => invalid++, _ => { });

            Assert.False(result);
            Assert.Equal(0, writes);
            Assert.Equal(0, published);
            Assert.Equal(1, invalid);
            Assert.True(oldSave.SequenceEqual(File.ReadAllBytes(savePath)));
            Assert.Equal(3, commerce.Capture().Shops!.Single(shop => shop.Id == "farm.store").LastRestockDay);
            Assert.Null(commerce.Itinerant);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static DemoNpc.State[] AuthoredNpcStates(MapAssets.Definition wakeMap, long _) =>
        wakeMap.Npcs.Select(npc => new DemoNpc.State(
            new CCChaos.Engine.Entities.EntityState(npc.Id, npc.Position.X, npc.Position.Y), 0)
        {
            AreaId = wakeMap.Id,
        }).ToArray();

    private sealed class WakeScene;

    private sealed record TestLocation(string DirectoryPath) : IStorageLocation;
}
