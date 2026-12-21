using CCChaos.Engine.Collision;
using CCChaos.Engine.Entities;
using CCChaos.Engine.Maps;
using CCChaos.Engine.Persistence;
using CCChaos.Engine.Simulation;
using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using CCChaos.Game.Farming.FruitTrees;
using CCChaos.Game.Farming.Greenhouse;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Simulações econômicas de 28 e 112 dias sobre os sistemas reais: comércio, carteira,
/// remessa, cultivos, árvores frutíferas, estações, transação diária e round-trip real de save.
/// Não substitui aceite visual/manual; comprova invariantes contábeis e persistência headless.
/// </summary>
public sealed class EconomyCycleSimulationTests
{
    private readonly ITestOutputHelper _output;

    public EconomyCycleSimulationTests(ITestOutputHelper output) => _output = output;

    [Fact]
    public void TwentyEightDayCycleKeepsLedgerStockFarmingTreesAndSaveConsistent()
    {
        using var cycle = new CycleHarness(_output, "28");
        cycle.RunTwentyEightDayCycle();
    }

    [Fact]
    public void OneHundredTwelveDayCycleCrossesSeasonsMaintainsGreenhouseAndPaysOncePerDay()
    {
        using var cycle = new CycleHarness(_output, "112");
        cycle.RunOneHundredTwelveDayCycle();
    }

    private sealed class CycleHarness : IDisposable
    {
        private const string Farm = "farm";
        private const string Greenhouse = GreenhouseDefinition.AreaId;
        private const int StartingGold = 500;
        private const string CropA = "cropA";
        private const string CropB = "cropB";
        private const string CropASeed = "cropASeed";
        private const string CropBSeed = "cropBSeed";
        private const string CropAProduce = "cropAProduce";
        private const string CropBProduce = "cropBProduce";
        private const string BasicFertilizer = "fertilizerQualityBasic";

        private readonly ITestOutputHelper _output;
        private readonly string _directory;
        private readonly JsonSaveStore<DemoSaveData> _store;
        private readonly DayTransitionTestWorld _world;
        private readonly ItemCatalog _items;
        private readonly CropCatalog _crops;
        private readonly FarmlandCatalog _farmland;
        private readonly FarmingMessages _messages;
        private readonly EconomyPricing _pricing;
        private readonly CommerceCatalog _catalog;
        private readonly TileMap _farmMap;
        private readonly DynamicObstacleGrid _farmGrid;
        private readonly TileMap _greenhouseMap;
        private readonly DynamicObstacleGrid _greenhouseGrid;
        private readonly List<(string AreaId, int X, int Y)> _cropTiles = [];
        private readonly List<(string AreaId, Point Tile)> _treeSites = [];

        private FarmingSession _farming;
        private FruitTreeCollection _trees;
        private GreenhouseState _greenhouse;
        private ValleyWeather _weather;
        private Wallet _wallet;
        private ShippingBin _bin;
        private CommerceState _commerce;
        private DemoSaveData _lastCandidate;
        private long _currentDay;
        private long _worldTicks;

        private long _totalPurchases;
        private long _totalDirectSales;
        private long _totalShippingPayments;
        private int _purchaseCount;
        private int _directSaleCount;
        private int _harvestCount;
        private int _fruitHarvestCount;
        private int _fruitUnits;
        private int _deadCropLosses;
        private int _shippingPaymentCount;
        private int _shippingDepositCount;
        private readonly HashSet<long> _shippingPaymentDays = [];
        private readonly Dictionary<long, long> _directSalesByDay = [];
        private readonly Dictionary<string, int> _harvestsByCrop = new(StringComparer.Ordinal);

        public CycleHarness(ITestOutputHelper output, string label)
        {
            _output = output;
            _directory = Path.Combine("/tmp/opencode", $"ccchaos-29-cycle-{label}-{Guid.NewGuid():N}");
            Directory.CreateDirectory(_directory);
            _world = new DayTransitionTestWorld();
            _items = FarmingTestData.Items();
            _crops = FarmingTestData.Crops();
            _farmland = FarmingTestData.Farmland();
            _messages = FarmingTestData.Messages();
            _pricing = EconomyTestData.ProductionPricing();
            _catalog = CommerceTestData.ProductionCatalog(_pricing, _items);
            _farmMap = TiledMapReader.Load(
                Path.Combine(FarmingTestData.ContentRoot(), "Content", "Maps", "Farm.tmj"));
            _farmGrid = new DynamicObstacleGrid(_farmMap);
            _greenhouseMap = TiledMapReader.Load(
                Path.Combine(FarmingTestData.ContentRoot(), "Content", "Maps", "Greenhouse.tmj"));
            _greenhouseGrid = new DynamicObstacleGrid(_greenhouseMap);
            _store = new JsonSaveStore<DemoSaveData>(new TestLocation(_directory), "save.json", 1);
            _farming = FarmingSession.CreateStarting(_items, _crops, _farmland, _messages, lastProcessedDay: 0);
            _trees = FruitTreeCollection.Create();
            _greenhouse = GreenhouseState.Default;
            _weather = ValleyWeather.Create(CommerceTestData.Seed, 0);
            _wallet = Wallet.Create(_pricing);
            _bin = ShippingBin.Create(_items);
            _commerce = CommerceState.Create(_catalog, 0);
            _currentDay = 0;
            _worldTicks = DayTicks(0, 6);
            var time = new SimulationClockState(_worldTicks, 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
            _lastCandidate = _world.CaptureBaseline(time);
            if (!_store.Save(_lastCandidate).Succeeded)
                throw new InvalidOperationException("Não foi possível gravar o save inicial isolado da simulação.");
        }

        public void Dispose()
        {
            try
            {
                if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
            }
            catch (IOException)
            {
            }
        }

        public void RunTwentyEightDayCycle()
        {
            CommerceResult buyASeed = Buy("farm.store", CropASeed, 2, 10);
            Assert.True(buyASeed.Succeeded);
            Assert.Equal(40, buyASeed.TotalPrice);
            Assert.Equal(10, buyASeed.RemainingStock);
            CommerceResult buyFertilizer = Buy("farm.store", BasicFertilizer, 2, 10, 1);
            Assert.True(buyFertilizer.Succeeded);
            Assert.Equal(120, buyFertilizer.TotalPrice);
            Assert.Equal(4, buyFertilizer.RemainingStock);
            Assert.Equal(340, _wallet.Gold);

            CommerceResult overLimit = Buy("farm.store", BasicFertilizer, 4, 10, 2);
            Assert.Equal(CommerceFailure.LimitExceeded, overLimit.Failure);
            Assert.Equal(340, _wallet.Gold);
            Assert.Equal(2, _farming.Inventory.Count(BasicFertilizer));
            long revisionBeforeClosed = _commerce.Revision;
            CommerceResult atClosing = Buy("farm.store", CropASeed, 1, 18);
            Assert.Equal(CommerceFailure.ClosedSchedule, atClosing.Failure);
            Assert.Equal(340, _wallet.Gold);
            Assert.Equal(revisionBeforeClosed, _commerce.Revision);

            TillPlantWater(Farm, 10, 20, CropASeed);
            TillPlantWater(Farm, 11, 20, CropASeed);
            TillPlantWater(Farm, 12, 20, CropASeed);
            TillPlantWater(Farm, 13, 20, CropBSeed, BasicFertilizer);
            TillPlantWater(Farm, 14, 20, CropBSeed);
            TillPlantWater(Farm, 15, 20, CropBSeed);
            TillPlantWater(Farm, 16, 20, CropBSeed);
            Assert.Equal(5, _farming.Inventory.Count(CropASeed));
            Assert.Equal(0, _farming.Inventory.Count(CropBSeed));
            Assert.Equal(1, _farming.Inventory.Count(BasicFertilizer));

            Sleep();

            for (int day = 1; day <= 28; day++)
            {
                Assert.Equal(day, _currentDay);
                List<HarvestRecord> harvests = HarvestMature();

                if (day == 4)
                {
                    Assert.Equal(7, harvests.Count);
                    HarvestRecord fertilized = harvests.Single(record =>
                        record.AreaId == Farm && record.X == 13 && record.Y == 20);
                    Assert.Equal(CropQuality.Gold, fertilized.Quality);
                    HarvestRecord unfertilized = harvests.Single(record =>
                        record.AreaId == Farm && record.X == 10 && record.Y == 20);
                    Assert.Equal(CropQuality.Normal, unfertilized.Quality);
                    AssertItinerantOffers(day,
                        ("cherrySapling", 377), ("sprinklerBasic", 222), (BasicFertilizer, 73));
                }

                if (day == 5)
                {
                    CommerceResult seeds = Buy("farm.store", CropASeed, 5, 10);
                    Assert.True(seeds.Succeeded);
                    Assert.Equal(100, seeds.TotalPrice);
                    TillPlantWater(Farm, 10, 21, CropASeed, BasicFertilizer);
                    TillPlantWater(Farm, 11, 21, CropASeed);
                    TillPlantWater(Farm, 12, 21, CropASeed);
                    TillPlantWater(Farm, 13, 21, CropASeed);
                    TillPlantWater(Farm, 14, 21, CropASeed);
                }

                if (day == 6)
                {
                    long goldBefore = _wallet.Gold;
                    long stateRevision = _commerce.Revision;
                    CommerceResult sunday = Buy("farm.store", CropASeed, 1, 10);
                    Assert.Equal(CommerceFailure.ClosedDay, sunday.Failure);
                    Assert.Equal(goldBefore, _wallet.Gold);
                    Assert.Equal(stateRevision, _commerce.Revision);

                    AssertItinerantOffers(day,
                        ("fertilizerSpeedBasic", 57), ("apricotSapling", 284), (CropBSeed, 36));
                    CommerceResult sapling = Buy("farm.itinerant", "apricotSapling", 1, 10);
                    Assert.True(sapling.Succeeded);
                    Assert.Equal(284, sapling.TotalPrice);
                    Assert.Equal(1, sapling.RemainingStock);
                    Assert.Equal(1, _farming.Inventory.Count("apricotSapling"));
                    long afterPurchase = _wallet.Gold;
                    CommerceResult overItinerantLimit = Buy("farm.itinerant", "apricotSapling", 2, 10, 2);
                    Assert.Equal(CommerceFailure.LimitExceeded, overItinerantLimit.Failure);
                    Assert.Equal(afterPurchase, _wallet.Gold);
                    Assert.Equal(1, _farming.Inventory.Count("apricotSapling"));

                    PersistAndReloadCurrent();
                    Point treeTile = PlantGreenhouseTree("apricot");
                    Assert.Equal(0, _farming.Inventory.Count("apricotSapling"));
                    Assert.NotNull(_trees.FindAt(Greenhouse, treeTile.X, treeTile.Y));
                }

                if (day == 12)
                {
                    CommerceResult seeds = Buy("farm.store", CropBSeed, 4, 10);
                    Assert.True(seeds.Succeeded);
                    Assert.Equal(120, seeds.TotalPrice);
                    TillPlantWater(Farm, 10, 22, CropBSeed);
                    TillPlantWater(Farm, 11, 22, CropBSeed);
                    TillPlantWater(Farm, 12, 22, CropBSeed);
                    TillPlantWater(Farm, 13, 22, CropBSeed);
                }

                WaterCrops();

                if (day == 4)
                {
                    SellAllDirect(CropAProduce);
                    ShipSingleAndRetrieve(CropBProduce, hour: 11);
                    ShipAll(CropBProduce);
                    Assert.False(_bin.IsEmpty);
                    ShippingBin nextDayCopy = ShippingBin.Restore(_bin.Capture(), _items, _pricing);
                    var nextDaySession = new ShippingSession(nextDayCopy, _farming.Inventory, _items,
                        _pricing, currentDay: _currentDay + 1,
                        DayTicks(_currentDay + 1, 8), _wallet);
                    int produceBefore = _farming.Inventory.Count(CropBProduce);
                    Assert.False(nextDaySession.CanRetrieveLast);
                    Assert.False(nextDaySession.RetrieveLast());
                    Assert.Equal(produceBefore, _farming.Inventory.Count(CropBProduce));
                }
                else if (day == 28)
                {
                    SellAllDirect(CropAProduce);
                    ShipAll(CropBProduce);
                }
                else
                {
                    SellAllDirect(CropAProduce);
                    ShipAll(CropBProduce);
                }

                if (day == 28) break;
                Sleep();
            }

            Assert.Equal(new GameDate(1, 1, 1), GameDate.FromDayIndex(_currentDay));
            Assert.Equal(28, _currentDay);
            FruitTreeState tree = Assert.IsType<FruitTreeState>(_trees.FindAt(Greenhouse, 5, 0));
            Assert.False(tree.IsMature);
            Assert.Equal(22, tree.GrowthProgress);
            Assert.Equal(0, tree.AccumulatedFruits);
            Assert.Equal(5, _farming.Inventory.Count(CropASeed));
            Assert.Equal(0, _farming.Inventory.Count(CropBSeed));
            PersistAndReloadCurrent();
            Audit("28 dias", expectFruit: false);
        }

        public void RunOneHundredTwelveDayCycle()
        {
            CommerceResult buySeeds = Buy("farm.store", CropBSeed, 4, 10);
            Assert.True(buySeeds.Succeeded);
            Assert.Equal(120, buySeeds.TotalPrice);
            CommerceResult buyFertilizer = Buy("farm.store", BasicFertilizer, 2, 10, 1);
            Assert.True(buyFertilizer.Succeeded);
            Assert.Equal(120, buyFertilizer.TotalPrice);
            Assert.Equal(260, _wallet.Gold);

            TillPlantWater(Farm, 10, 20, CropASeed);
            TillPlantWater(Farm, 11, 20, CropASeed);
            TillPlantWater(Farm, 12, 20, CropASeed);
            TillPlantWater(Farm, 13, 20, CropBSeed, BasicFertilizer);
            TillPlantWater(Farm, 14, 20, CropBSeed);
            TillPlantWater(Farm, 15, 20, CropBSeed);
            TillPlantWater(Farm, 16, 20, CropBSeed);
            TillPlantWater(Greenhouse, 5, 4, CropBSeed, BasicFertilizer);
            TillPlantWater(Greenhouse, 6, 4, CropBSeed);
            TillPlantWater(Greenhouse, 7, 4, CropBSeed);
            TillPlantWater(Greenhouse, 8, 4, CropBSeed);

            Sleep();
            long greenhouseTreeDay = -1;

            for (int day = 1; day <= 112; day++)
            {
                Assert.Equal(day, _currentDay);
                if (day is 28 or 56 or 84 or 112)
                    AssertSeasonStart(day);
                if (day is 28 or 56)
                    RetireAndReplantFarmCrop(expectedLosses: day == 28 ? 4 : 8);
                if (day == 84)
                {
                    AssertWinterOutdoorDeathAndGreenhouseSurvival();
                    RetireDeadCrops();
                    Assert.Equal(12, _deadCropLosses);
                }

                List<HarvestRecord> harvests = HarvestMature();
                if (day == 4) Assert.Equal(11, harvests.Count);
                if (day == 6)
                {
                    Assert.Equal(8, harvests.Count);
                    SellAllDirect(CropBProduce);
                    AssertItinerantOffers(day,
                        ("fertilizerSpeedBasic", 57), ("apricotSapling", 284), (CropBSeed, 36));
                    CommerceResult firstSapling = Buy("farm.itinerant", "apricotSapling", 1, 10);
                    Assert.True(firstSapling.Succeeded);
                    Assert.Equal(284, firstSapling.TotalPrice);
                    Assert.Equal(1, firstSapling.RemainingStock);
                    CommerceResult secondSapling = Buy("farm.itinerant", "apricotSapling", 1, 10, 1);
                    Assert.True(secondSapling.Succeeded);
                    Assert.Equal(284, secondSapling.TotalPrice);
                    Assert.Equal(0, secondSapling.RemainingStock);
                    long goldBefore = _wallet.Gold;
                    CommerceResult exhausted = Buy("farm.itinerant", "apricotSapling", 1, 10, 2);
                    Assert.Equal(CommerceFailure.OutOfStock, exhausted.Failure);
                    Assert.Equal(goldBefore, _wallet.Gold);

                    PlantGreenhouseTree("apricot");
                    greenhouseTreeDay = _trees.FindAt(Greenhouse, 5, 0)!.PlantedDay;
                    Assert.Equal(6, greenhouseTreeDay);
                    Point farmTree = PlantFarmTree("apricot");
                    Assert.Equal(0, _farming.Inventory.Count("apricotSapling"));
                    Assert.NotNull(_trees.FindAt(Farm, farmTree.X, farmTree.Y));
                    PersistAndReloadCurrent();
                }

                WaterCrops();

                if (day == 4)
                {
                    SellAllDirect(CropAProduce);
                    ShipAll(CropBProduce);
                    Assert.False(_bin.IsEmpty);
                }
                else if (day != 6)
                {
                    SellAllDirect(CropAProduce);
                    ShipAll(CropBProduce);
                }

                if (day is >= 34 and <= 111 && (day - 34) % 7 == 0)
                {
                    if (day == 34)
                    {
                        FruitTreeState greenhouseTree = Assert.IsType<FruitTreeState>(
                            _trees.FindAt(Greenhouse, 5, 0));
                        Assert.True(greenhouseTree.IsMature);
                        Assert.Equal(28, greenhouseTree.GrowthProgress);
                        Assert.Equal(1, greenhouseTree.AccumulatedFruits);
                        Point farmSite = _treeSites.Single(site => site.AreaId == Farm).Tile;
                        FruitTreeState outdoorTree = Assert.IsType<FruitTreeState>(
                            _trees.FindAt(Farm, farmSite.X, farmSite.Y));
                        Assert.True(outdoorTree.IsMature);
                        Assert.Equal(28, outdoorTree.GrowthProgress);
                        Assert.Equal(0, outdoorTree.AccumulatedFruits);
                    }

                    FruitTreeCollectResult fruit = CollectFruit(Greenhouse, 5, 0);
                    Assert.True(fruit.Succeeded);
                    Assert.Equal("apricot", fruit.ProduceItemId);
                    Assert.Equal(day == 34 ? 1 : 3, fruit.Quantity);
                    SellAllDirect("apricot");
                }

                if (day == 112)
                {
                    Point farmSite = _treeSites.Single(site => site.AreaId == Farm).Tile;
                    FruitTreeState outdoorTree = Assert.IsType<FruitTreeState>(
                        _trees.FindAt(Farm, farmSite.X, farmSite.Y));
                    FruitTreeState greenhouseTree = Assert.IsType<FruitTreeState>(
                        _trees.FindAt(Greenhouse, 5, 0));
                    Assert.Equal(106, outdoorTree.GrowthProgress);
                    Assert.Equal(106, greenhouseTree.GrowthProgress);
                    Assert.Equal(1, outdoorTree.AccumulatedFruits);
                    Assert.Equal(1, greenhouseTree.AccumulatedFruits);

                    FruitTreeCollectResult greenhouseFruit = CollectFruit(Greenhouse, 5, 0);
                    Assert.True(greenhouseFruit.Succeeded);
                    Assert.Equal(1, greenhouseFruit.Quantity);
                    FruitTreeCollectResult outdoorFruit = CollectFruit(Farm, farmSite.X, farmSite.Y);
                    Assert.True(outdoorFruit.Succeeded);
                    Assert.Equal("apricot", outdoorFruit.ProduceItemId);
                    Assert.Equal(1, outdoorFruit.Quantity);
                    SellAllDirect("apricot");
                }

                if (day == 112) break;
                Sleep();
            }

            Assert.Equal(112, _currentDay);
            PersistAndReloadCurrent();
            Audit("112 dias", expectFruit: true);
        }

        private static long DayTicks(long day, int hour, int minute = 0) =>
            CommerceTestData.DayTicks(checked((int)day), hour, minute);

        private CommerceResult Buy(string commerceId, string itemId, int quantity,
            int hour = 12, int minute = 0)
        {
            long ticks = DayTicks(_currentDay, hour, minute);
            _worldTicks = ticks;
            CommerceResult result = CommerceService.TryBuy(_catalog, _items, _pricing, commerceId,
                itemId, quantity, ticks, _farming.Inventory, _wallet, _commerce,
                out Wallet? updatedWallet, out CommerceState? updatedState);
            if (result.Succeeded)
            {
                Assert.NotNull(updatedWallet);
                Assert.NotNull(updatedState);
                Assert.Equal(_wallet.Gold - result.TotalPrice, updatedWallet!.Gold);
                _wallet = updatedWallet;
                _commerce = updatedState!;
                _totalPurchases += result.TotalPrice;
                _purchaseCount++;
            }

            return result;
        }

        private void SellAllDirect(string itemId, int hour = 12)
        {
            long ticks = DayTicks(_currentDay, hour);
            _worldTicks = ticks;
            long goldBefore = _wallet.Gold;
            foreach (CropQuality quality in Enum.GetValues<CropQuality>())
            {
                int quantity = CountQuality(itemId, quality);
                if (quantity == 0) continue;
                long expectedUnit = _pricing.GetSellPrice(_items, itemId, quality);
                CommerceResult result = CommerceService.TrySell(_catalog, _items, _pricing,
                    "farm.buyer", itemId, quantity, quality, ticks, _farming.Inventory,
                    _wallet, _commerce, out Wallet? updatedWallet, out CommerceState? updatedState);
                Assert.True(result.Succeeded,
                    $"Falha ao vender {quantity}x {itemId} ({quality}) em {_currentDay}: {result.Failure}");
                Assert.Equal(expectedUnit, result.UnitPrice);
                Assert.Equal(expectedUnit * quantity, result.TotalPrice);
                Assert.NotNull(updatedWallet);
                Assert.NotNull(updatedState);
                _wallet = updatedWallet!;
                _commerce = updatedState!;
                _directSaleCount++;
            }

            long earned = _wallet.Gold - goldBefore;
            if (earned > 0)
            {
                _directSalesByDay[_currentDay] =
                    _directSalesByDay.GetValueOrDefault(_currentDay) + earned;
                _totalDirectSales += earned;
            }
        }

        private void ShipAll(string itemId, int hour = 12)
        {
            long ticks = DayTicks(_currentDay, hour);
            _worldTicks = ticks;
            var session = new ShippingSession(_bin, _farming.Inventory, _items, _pricing,
                _currentDay, ticks, _wallet);
            int guard = 0;
            while (FindSlot(itemId) is int index && index >= 0)
            {
                Assert.True(session.Ship(index, single: false),
                    $"Falha ao remeter pilha de {itemId} no dia {_currentDay}.");
                Assert.NotNull(session.Wallet);
                _wallet = session.Wallet!;
                _shippingDepositCount++;
                if (++guard > Inventory.SlotCount)
                    throw new InvalidOperationException("Laço inesperado ao remeter pilhas do inventário.");
            }
        }

        private void ShipSingleAndRetrieve(string itemId, int hour = 12)
        {
            long ticks = DayTicks(_currentDay, hour);
            _worldTicks = ticks;
            int before = _farming.Inventory.Count(itemId);
            Assert.True(before > 0);
            int slot = FindSlot(itemId);
            Assert.True(slot >= 0);
            var session = new ShippingSession(_bin, _farming.Inventory, _items, _pricing,
                _currentDay, ticks, _wallet);
            Assert.True(session.Ship(slot, single: true));
            _wallet = session.Wallet!;
            _shippingDepositCount++;
            Assert.Equal(before - 1, _farming.Inventory.Count(itemId));
            Assert.Equal(1, _bin.RetrievableCount);
            Assert.True(session.CanRetrieveLast);
            Assert.True(session.RetrieveLast());
            _wallet = session.Wallet!;
            Assert.Equal(before, _farming.Inventory.Count(itemId));
            Assert.True(_bin.IsEmpty);
        }

        private void TillPlantWater(string areaId, int x, int y, string seedId,
            string? fertilizerId = null)
        {
            FarmingActionResult till = _farming.UseTool(areaId, x, y, FarmingItemIds.Hoe);
            Assert.True(till.Succeeded, $"Não foi possível arar ({areaId},{x},{y}): {till.Status}");
            if (fertilizerId is not null)
            {
                FarmingActionResult fertilize = _farming.ApplyFertilizer(areaId, x, y, fertilizerId);
                Assert.True(fertilize.Succeeded,
                    $"Não foi possível fertilizar ({areaId},{x},{y}): {fertilize.Status}");
            }

            FarmingActionResult plant = _farming.Plant(areaId, x, y, seedId);
            Assert.True(plant.Succeeded, $"Não foi possível plantar {seedId} em ({areaId},{x},{y}): {plant.Status}");
            FarmingActionResult water = _farming.UseTool(areaId, x, y, FarmingItemIds.WateringCan);
            Assert.True(water.Succeeded, $"Não foi possível regar ({areaId},{x},{y}): {water.Status}");
            _cropTiles.Add((areaId, x, y));
        }

        private List<HarvestRecord> HarvestMature()
        {
            var records = new List<HarvestRecord>();
            foreach ((string areaId, int x, int y) in _cropTiles.Distinct())
            {
                FarmTileState tile = _farming.State.GetTile(areaId, x, y);
                if (tile.Crop is not CropState crop || crop.IsDead || !tile.IsMature(_crops)) continue;
                FarmingActionResult result = _farming.Harvest(areaId, x, y);
                Assert.True(result.Succeeded,
                    $"Falha ao colher ({areaId},{x},{y}) {crop.CropId}: {result.Status}");
                Assert.Equal(1, result.Quantity);
                Assert.False(string.IsNullOrWhiteSpace(result.ItemId));
                records.Add(new HarvestRecord(areaId, x, y, crop.CropId, result.ItemId!, result.Quality));
                _harvestCount += result.Quantity;
                _harvestsByCrop[crop.CropId] = _harvestsByCrop.GetValueOrDefault(crop.CropId) + result.Quantity;
            }

            return records;
        }

        private void WaterCrops(Func<string, int, int, bool>? skip = null)
        {
            foreach ((string areaId, int x, int y) in _cropTiles.Distinct())
            {
                if (skip is not null && skip(areaId, x, y)) continue;
                FarmTileState tile = _farming.State.GetTile(areaId, x, y);
                if (!tile.IsTilled || tile.IsWatered || tile.Crop is not CropState crop || crop.IsDead)
                    continue;
                FarmingActionResult result = _farming.UseTool(areaId, x, y, FarmingItemIds.WateringCan);
                Assert.True(result.Succeeded,
                    $"Falha ao regar ({areaId},{x},{y}) no dia {_currentDay}: {result.Status}");
            }
        }

        private void RetireDeadCrops()
        {
            foreach ((string areaId, int x, int y) in _cropTiles.Distinct())
            {
                FarmTileState tile = _farming.State.GetTile(areaId, x, y);
                if (tile.Crop is not CropState { IsDead: true }) continue;
                FarmingActionResult removed = _farming.UseTool(areaId, x, y, FarmingItemIds.Pickaxe);
                Assert.True(removed.Succeeded,
                    $"Falha ao remover cultura morta em ({areaId},{x},{y}): {removed.Status}");
                FarmTileState cleared = _farming.State.GetTile(areaId, x, y);
                Assert.Null(cleared.Crop);
                Assert.Null(cleared.FertilizerId);
                _deadCropLosses++;
            }
        }

        private void AssertWinterOutdoorDeathAndGreenhouseSurvival()
        {
            foreach (int x in Enumerable.Range(13, 4))
            {
                FarmTileState tile = _farming.State.GetTile(Farm, x, 20);
                Assert.NotNull(tile.Crop);
                Assert.True(tile.Crop!.IsDead, $"Cultura externa em ({x},20) deveria secar no inverno.");
                Assert.Null(tile.FertilizerId);
            }

            foreach (int x in Enumerable.Range(5, 4))
            {
                FarmTileState tile = _farming.State.GetTile(Greenhouse, x, 4);
                Assert.NotNull(tile.Crop);
                Assert.False(tile.Crop!.IsDead, $"Cultura da estufa em ({x},4) não pode secar.");
            }

            FarmTileState fertilizedGreenhouse = _farming.State.GetTile(Greenhouse, 5, 4);
            Assert.Equal(BasicFertilizer, fertilizedGreenhouse.FertilizerId);
        }

        private Point PlantGreenhouseTree(string species)
        {
            FruitTreeDefinition definition = FruitTreeCatalog.Default.Get(species);
            var tile = new Point(5, 0);
            bool planted = FruitTreePlanting.TryPlant(_farming, _trees, definition, Greenhouse,
                tile, greenhouse: true, _greenhouse, IsGreenhouseBlocked);
            Assert.True(planted);
            _treeSites.Add((Greenhouse, tile));
            return tile;
        }

        private Point PlantFarmTree(string species)
        {
            FruitTreeDefinition definition = FruitTreeCatalog.Default.Get(species);
            for (int y = 24; y <= 44; y++)
            for (int x = 18; x <= 41; x++)
            {
                bool clear = true;
                for (int offsetY = -1; offsetY <= 1 && clear; offsetY++)
                for (int offsetX = -1; offsetX <= 1; offsetX++)
                {
                    if (IsFarmBlocked(x + offsetX, y + offsetY))
                    {
                        clear = false;
                        break;
                    }
                }

                if (!clear) continue;
                if (_treeSites.Any(site => site.AreaId == Farm
                    && Math.Abs(site.Tile.X - x) <= 2 && Math.Abs(site.Tile.Y - y) <= 2))
                    continue;
                var candidate = new Point(x, y);
                if (FruitTreePlanting.TryPlant(_farming, _trees, definition, Farm, candidate,
                    greenhouse: false, _greenhouse, IsFarmBlocked))
                {
                    _treeSites.Add((Farm, candidate));
                    return candidate;
                }
            }

            throw new InvalidOperationException("Não foi encontrado local 3x3 livre na Fazenda para a árvore.");
        }

        private bool IsGreenhouseBlocked(int x, int y) => x >= 0 && y >= 0
            && x < _greenhouseMap.Width && y < _greenhouseMap.Height
            && _greenhouseGrid.IsOccupied(x, y);

        private bool IsFarmBlocked(int x, int y) => x < 0 || y < 0
            || x >= _farmMap.Width || y >= _farmMap.Height
            || _farmGrid.IsSolid(x, y);

        private FruitTreeCollectResult CollectFruit(string areaId, int x, int y)
        {
            FruitTreeCollectResult result = _trees.CollectAt(areaId, x, y);
            if (!result.Succeeded) return result;
            Assert.NotNull(result.ProduceItemId);
            int added = _farming.Inventory.Add(result.ProduceItemId!, result.Quantity, _items, result.Quality);
            Assert.Equal(result.Quantity, added);
            _fruitHarvestCount++;
            _fruitUnits += result.Quantity;
            return result;
        }

        private void AssertItinerantOffers(long day, params (string ItemId, long UnitPrice)[] expected)
        {
            CommerceItinerantState? itinerant = _commerce.Itinerant;
            Assert.NotNull(itinerant);
            Assert.Equal("farm.itinerant", itinerant!.CommerceId);
            Assert.Equal(day, itinerant.VisitDay);
            Assert.Equal(expected.Length, itinerant.Offers.Length);
            foreach ((string itemId, long unitPrice) in expected)
            {
                Assert.Contains(itinerant.Offers, offer =>
                    offer.ItemId == itemId && offer.UnitPrice == unitPrice);
            }
        }

        private void AssertSeasonStart(int day)
        {
            GameDate expected = day switch
            {
                28 => new GameDate(1, 1, 1),
                56 => new GameDate(1, 2, 1),
                84 => new GameDate(1, 3, 1),
                112 => new GameDate(2, 0, 1),
                _ => throw new ArgumentOutOfRangeException(nameof(day)),
            };
            Assert.Equal(expected, GameDate.FromDayIndex(day));
        }

        private void RetireAndReplantFarmCrop(int expectedLosses)
        {
            foreach (int x in Enumerable.Range(13, 4))
            {
                FarmTileState tile = _farming.State.GetTile(Farm, x, 20);
                Assert.NotNull(tile.Crop);
                Assert.True(tile.Crop!.IsDead, $"Cultivo externo maduro em ({x},20) seca na virada de estação.");
                Assert.Null(tile.FertilizerId);
            }

            foreach (int x in Enumerable.Range(5, 4))
            {
                FarmTileState tile = _farming.State.GetTile(Greenhouse, x, 4);
                Assert.NotNull(tile.Crop);
                Assert.False(tile.Crop!.IsDead, $"Cultivo da estufa em ({x},4) sobrevive à virada de estação.");
            }

            RetireDeadCrops();
            Assert.Equal(expectedLosses, _deadCropLosses);
            CommerceResult seeds = Buy("farm.store", CropBSeed, 4, 10);
            Assert.True(seeds.Succeeded, $"Falha ao recomprar sementes na virada de estação: {seeds.Failure}");
            Assert.Equal(120, seeds.TotalPrice);
            foreach (int x in Enumerable.Range(13, 4))
            {
                FarmTileState tile = _farming.State.GetTile(Farm, x, 20);
                Assert.True(tile.IsTilled && tile.Crop is null);
                FarmingActionResult plant = _farming.Plant(Farm, x, 20, CropBSeed);
                Assert.True(plant.Succeeded, $"Falha ao replantar ({x},20): {plant.Status}");
                FarmingActionResult water = _farming.UseTool(Farm, x, 20, FarmingItemIds.WateringCan);
                Assert.True(water.Succeeded, $"Falha ao regar replantio ({x},20): {water.Status}");
            }
        }

        private void Sleep(int hour = 22)
        {
            long ticks = DayTicks(_currentDay, hour);
            _worldTicks = ticks;
            var clockState = new SimulationClockState(ticks, 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
            DayTransitionContext context = _world.Context(clockState) with
            {
                Farming = _farming,
                Greenhouse = _greenhouse,
                FruitTrees = _trees,
                Wallet = _wallet.CaptureState(),
                ShippingBin = _bin.Capture(),
                Pricing = _pricing,
                Weather = _weather,
                Commerce = _commerce,
                CommerceCatalog = _catalog,
            };

            long goldBeforeSleep = _wallet.Gold;
            long lifetimeBeforeSleep = _wallet.LifetimeEarnings;
            long expectedShipping = _bin.ExpectedGold(_pricing, _items);
            long expectedDirectSale = _directSalesByDay.GetValueOrDefault(_currentDay);
            DayTransitionPrepared<WakeScene>? prepared = null;
            string? invalid = null;
            SaveWriteResult? writeFailure = null;
            int published = 0;
            bool result = DayTransitionRunner.TryRun(ticks, voluntarySleep: true, context,
                AuthoredNpcStates, (_, _, _, _, _) => new WakeScene(), _store.Save,
                value =>
                {
                    published++;
                    prepared = value;
                },
                _ => { },
                message => invalid = message,
                value => writeFailure = value);

            Assert.Null(invalid);
            Assert.Null(writeFailure);
            Assert.True(result);
            Assert.Equal(1, published);
            Assert.NotNull(prepared);
            DemoSaveData candidate = prepared!.Candidate;
            Assert.Equal(_currentDay + 1, prepared.Plan.FarmingDay);
            Assert.NotNull(candidate.Weather);
            Assert.NotNull(candidate.Wallet);
            Assert.NotNull(candidate.Commerce);
            Assert.NotNull(candidate.ShippingBin);

            if (expectedShipping > 0)
            {
                ShippingSummarySaveData? summary = candidate.ShippingSummary;
                Assert.NotNull(summary);
                summary!.Validate(_pricing, _items);
                Assert.Equal(prepared.Plan.FarmingDay, summary.Day);
                Assert.Equal(expectedShipping, summary.TotalGold);
                Assert.Equal(goldBeforeSleep, summary.BalanceBefore ?? long.MinValue);
                Assert.Equal(goldBeforeSleep + expectedShipping, summary.BalanceAfter ?? long.MinValue);
                Assert.Equal(expectedDirectSale, summary.DirectSaleGold ?? long.MinValue);
                Assert.Equal(goldBeforeSleep + expectedShipping, candidate.Wallet!.Gold);
                Assert.Equal(lifetimeBeforeSleep + expectedShipping, candidate.Wallet.LifetimeEarnings);
                Assert.True(_shippingPaymentDays.Add(prepared.Plan.FarmingDay));
                _shippingPaymentCount++;

                Wallet paidWallet = Wallet.Restore(candidate.Wallet, _pricing);
                ShippingBin oldBin = ShippingBin.Restore(context.ShippingBin, _farming.Items, _pricing);
                ShippingSale duplicate = ShippingBin.SellAll(oldBin, paidWallet, _pricing,
                    _items, prepared.Plan.FarmingDay);
                Assert.Null(duplicate.Summary);
                Assert.Equal(paidWallet.Gold, duplicate.Wallet.Gold);
                Assert.Equal(paidWallet.LifetimeEarnings, duplicate.Wallet.LifetimeEarnings);
                Assert.True(ShippingBin.Restore(duplicate.ClearedBin, _items, _pricing).IsEmpty);
            }
            else
            {
                Assert.Null(candidate.ShippingSummary);
                Assert.Equal(goldBeforeSleep, candidate.Wallet!.Gold);
                Assert.Equal(lifetimeBeforeSleep, candidate.Wallet.LifetimeEarnings);
            }

            _totalShippingPayments += expectedShipping;
            SaveLoadResult<DemoSaveData> loaded = _store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
            Assert.NotNull(loaded.Value);
            Assert.Equal(CommerceTestData.SaveSnapshot(candidate),
                CommerceTestData.SaveSnapshot(loaded.Value));
            _currentDay = prepared.Plan.FarmingDay;
            RestoreFromSave(loaded.Value!);
            _worldTicks = DayTicks(_currentDay, 6);
        }

        private void PersistAndReloadCurrent()
        {
            var candidate = _lastCandidate with
            {
                Farming = _farming.State.CaptureState(),
                Wallet = _wallet.CaptureState(),
                ShippingBin = _bin.Capture(),
                Commerce = _commerce.Capture(),
                Greenhouse = _greenhouse.CaptureState(),
                Weather = _weather,
                FruitTrees = _trees.CaptureState().ToEmbeddedSaveData(),
            };
            candidate.Validate(_world.Maps, new Vector2(16, 16), _world.GetProp, _world.Clock,
                _farmland, _world.Catalog);
            SaveWriteResult write = _store.Save(candidate);
            Assert.True(write.Succeeded);
            SaveLoadResult<DemoSaveData> loaded = _store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
            Assert.NotNull(loaded.Value);
            Assert.Equal(CommerceTestData.SaveSnapshot(candidate),
                CommerceTestData.SaveSnapshot(loaded.Value));
            RestoreFromSave(loaded.Value!);
        }

        private void RestoreFromSave(DemoSaveData data)
        {
            _farming = FarmingSession.RestoreForWorldDay(data.Farming, _items, _crops,
                _farmland, _messages, _currentDay);
            _trees = FruitTreeCollectionSaveData.RestoreOrEmpty(
                data.FruitTrees is null
                    ? null
                    : FruitTreeCollectionSaveData.FromEmbeddedSaveData(data.FruitTrees),
                FruitTreeCatalog.Default);
            _greenhouse = GreenhouseState.Default;
            _weather = data.Weather
                ?? throw new InvalidOperationException("O save da simulação precisa conter o clima do dia.");
            _wallet = Wallet.Restore(data.Wallet, _pricing);
            _bin = ShippingBin.Restore(data.ShippingBin, _farming.Items, _pricing);
            _commerce = CommerceState.Restore(data.Commerce, _catalog, _pricing,
                _farming.Items, _currentDay);
            _lastCandidate = data;
        }

        private void Audit(string label, bool expectFruit)
        {
            long expectedGold = StartingGold - _totalPurchases + _totalDirectSales + _totalShippingPayments;
            Assert.Equal(expectedGold, _wallet.Gold);
            Assert.True(_wallet.Gold >= 0);
            Assert.Equal(_totalDirectSales + _totalShippingPayments, _wallet.LifetimeEarnings);
            Assert.True(_wallet.Revision > 0);
            Assert.InRange(_wallet.Entries.Count, 0, 64);
            Assert.InRange(_wallet.ProcessedKeys.Count, 0, 256);
            Assert.All(_wallet.Entries, entry => Assert.True(entry.BalanceAfter >= 0));
            if (_wallet.Entries.Count > 0)
                Assert.Equal(_wallet.Gold, _wallet.Entries[^1].BalanceAfter);
            Assert.Equal(_shippingPaymentCount, _shippingPaymentDays.Count);
            Assert.True(_purchaseCount > 0);
            Assert.True(_directSaleCount > 0);
            Assert.True(_harvestCount > 0);
            Assert.Equal(expectFruit, _fruitUnits > 0);

            InventorySaveData inventorySave = _farming.Inventory.CaptureState();
            Inventory restoredInventory = Inventory.Restore(inventorySave, _items);
            Assert.Equal(CommerceTestData.SaveSnapshot(inventorySave),
                CommerceTestData.SaveSnapshot(restoredInventory.CaptureState()));
            foreach (CropQuality quality in Enum.GetValues<CropQuality>())
            {
                Assert.True(CountQuality(CropAProduce, quality) >= 0);
                Assert.True(CountQuality(CropBProduce, quality) >= 0);
            }

            SaveLoadResult<DemoSaveData> loaded = _store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
            Assert.NotNull(loaded.Value);
            Assert.Equal(CommerceTestData.SaveSnapshot(_lastCandidate),
                CommerceTestData.SaveSnapshot(loaded.Value));
            Assert.Equal(SaveSnapshot(_wallet.CaptureState()),
                SaveSnapshot(loaded.Value!.Wallet));

            _output.WriteLine($"{label}: dia={_currentDay}, data={GameDate.FromDayIndex(_currentDay)}, " +
                $"ouro={_wallet.Gold}, ganhos={_wallet.LifetimeEarnings}, compras={_totalPurchases} ({_purchaseCount}), " +
                $"vendasDiretas={_totalDirectSales} ({_directSaleCount}), remessasPagas={_totalShippingPayments} " +
                $"({_shippingPaymentCount} dias), depósitos={_shippingDepositCount}, colheitas={_harvestCount}, " +
                $"frutos={_fruitUnits} ({_fruitHarvestCount} coletas), perdasInverno={_deadCropLosses}, " +
                $"ledger={_wallet.Entries.Count}/{_wallet.ProcessedKeys.Count}, " +
                $"revisão={_wallet.Revision}, cultura={string.Join(',', _harvestsByCrop.Select(pair => $"{pair.Key}:{pair.Value}"))}");
        }

        private int FindSlot(string itemId, CropQuality? quality = null)
        {
            IReadOnlyList<InventorySlot> slots = _farming.Inventory.Slots;
            for (int index = 0; index < slots.Count; index++)
            {
                InventorySlot slot = slots[index];
                if (slot.IsEmpty || slot.ItemId != itemId) continue;
                if (quality is not null && slot.Quality != quality) continue;
                return index;
            }

            return -1;
        }

        private int CountQuality(string itemId, CropQuality quality)
        {
            int total = 0;
            foreach (InventorySlot slot in _farming.Inventory.Slots)
                if (!slot.IsEmpty && slot.ItemId == itemId && slot.Quality == quality)
                    total += slot.Quantity;
            return total;
        }

        private static string SaveSnapshot<T>(T value) => CommerceTestData.SaveSnapshot(value);

        private static DemoNpc.State[] AuthoredNpcStates(MapAssets.Definition wakeMap, long _) =>
            wakeMap.Npcs.Select(npc => new DemoNpc.State(
                new EntityState(npc.Id, npc.Position.X, npc.Position.Y), 0)
            {
                AreaId = wakeMap.Id,
            }).ToArray();

        private sealed record HarvestRecord(string AreaId, int X, int Y, string CropId,
            string ItemId, CropQuality Quality);

        private sealed class WakeScene;

        private sealed record TestLocation(string DirectoryPath) : IStorageLocation;
    }
}
