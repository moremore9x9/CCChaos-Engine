using CCChaos.Engine.Entities;
using CCChaos.Engine.Maps;
using CCChaos.Engine.Persistence;
using CCChaos.Engine.Randomness;
using CCChaos.Engine.Simulation;
using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using CCChaos.Game.Fishing;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Simulações de 28 e 112 dias com os sistemas reais de agricultura, economia, clima,
/// transição diária, save e pesca (vara, iscas, minijogo, coleção e covo). Comprova
/// invariantes contábeis e persistência headless; não substitui aceite visual/manual.
/// </summary>
public sealed class FishingCycleSimulationTests
{
    private readonly ITestOutputHelper _output;

    public FishingCycleSimulationTests(ITestOutputHelper output) => _output = output;

    [Fact]
    public void TwentyEightDayCycleCombinesFishingFarmingShippingAndSave()
    {
        using var cycle = new FishingCycleHarness(_output, "28");
        cycle.Run(28);
    }

    [Fact]
    public void OneHundredTwelveDayCycleCrossesSeasonsKeepsFishingLedgerAndSaveConsistent()
    {
        using var cycle = new FishingCycleHarness(_output, "112");
        cycle.Run(112);
    }

    private sealed class FishingCycleHarness : IDisposable
    {
        private const string Farm = "farm";
        private const int StartingGold = 500;
        private const string CropA = "cropA";
        private const string CropB = "cropB";
        private const string CropASeed = "cropASeed";
        private const string CropBSeed = "cropBSeed";
        private const string CropAProduce = "cropAProduce";
        private const string CropBProduce = "cropBProduce";
        private const string Bait = "bait";
        private const string BambooRod = "bambooRod";
        private const string FiberglassRod = "fiberglassRod";
        private const string CarbonRod = "carbonRod";
        private const string Bobber = "bobber";
        private const string CrabPot = "crabPot";

        private static readonly (int X, int Y, string Seed)[] InitialCropPlan =
        [
            (10, 20, CropASeed), (11, 20, CropASeed), (12, 20, CropASeed),
            (10, 21, CropASeed), (11, 21, CropASeed), (12, 21, CropASeed),
            (13, 20, CropBSeed), (14, 20, CropBSeed), (15, 20, CropBSeed), (16, 20, CropBSeed),
        ];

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
        private readonly FishingCatalog _fishingCatalog;
        private readonly FishingWaterResolver _resolver;
        private readonly FishingWaterTarget _lakeDeep;
        private readonly FishingWaterTarget _pond;
        private readonly Point _potCell;
        private readonly string _potRegion;

        private FarmingSession _farming;
        private ValleyWeather _weather;
        private Wallet _wallet;
        private ShippingBin _bin;
        private CommerceState _commerce;
        private FishingState _fishing;
        private DemoSaveData _lastCandidate;
        private long _currentDay;
        private long _worldTicks;

        private long _totalPurchases;
        private long _fishingPurchases;
        private long _farmingPurchases;
        private long _totalDirectSales;
        private long _totalShippingPayments;
        private long _directFishingSales;
        private int _purchaseCount;
        private int _directSaleCount;
        private int _fishingPurchaseCount;
        private int _farmingPurchaseCount;
        private int _harvestCount;
        private int _shippingPaymentCount;
        private int _shippingDepositCount;
        private int _attempts;
        private int _captures;
        private int _escapes;
        private int _quickCatches;
        private int _perfectCatches;
        private int _treasures;
        private int _pendingCreated;
        private int _pendingDelivered;
        private int _potCollections;
        private int _potBaits;
        private int _potCatches;
        private long _estimatedFishingValue;
        private long _estimatedFarmingValue;
        private double _minigameSeconds;
        private bool _placedPot;
        private bool _boughtFiberglass;
        private bool _boughtCarbon;
        private bool _boughtBobber;
        private bool _didDirectFishingSale;
        private readonly Dictionary<long, long> _directSalesByDay = [];
        private readonly HashSet<long> _shippingPaymentDays = [];
        private readonly Dictionary<string, int> _capturesBySpecies = new(StringComparer.Ordinal);
        private readonly Dictionary<int, int> _castsBySeason = [];
        private readonly Dictionary<WeatherKind, int> _castsByWeather = [];
        private readonly Dictionary<FishingBehavior, int> _minigameAttemptsByBehavior = [];
        private readonly Dictionary<FishingBehavior, int> _minigameCapturesByBehavior = [];
        private readonly Dictionary<FishingBehavior, double> _minigameSecondsByBehavior = [];
        private readonly Dictionary<CropQuality, int> _catchesByQuality = [];
        private readonly Dictionary<string, int> _harvestsByCrop = new(StringComparer.Ordinal);

        public FishingCycleHarness(ITestOutputHelper output, string label)
        {
            _output = output;
            _directory = Path.Combine("/tmp/opencode",
                $"ccchaos-30-cycle-{label}-{Guid.NewGuid():N}");
            Directory.CreateDirectory(_directory);
            _world = new DayTransitionTestWorld();
            _items = FarmingTestData.Items();
            _crops = FarmingTestData.Crops();
            _farmland = FarmingTestData.Farmland();
            _messages = FarmingTestData.Messages();
            _pricing = EconomyTestData.ProductionPricing();
            _catalog = CommerceTestData.ProductionCatalog(_pricing, _items);
            _fishingCatalog = FishingTestData.Catalog();
            _resolver = FishingTestData.Resolver(_fishingCatalog);
            _lakeDeep = FindWaterTarget("farm.lake", minimumDepth: 4);
            _pond = FindWaterTarget("farm.eastPond", minimumDepth: 2);
            (_potCell, _potRegion) = FindPotCell();
            _store = new JsonSaveStore<DemoSaveData>(new TestLocation(_directory), "save.json", 1);
            _farming = FarmingSession.CreateStarting(_items, _crops, _farmland, _messages,
                lastProcessedDay: 0);
            _weather = ValleyWeather.Create(CommerceTestData.Seed, 0);
            _wallet = Wallet.Create(_pricing);
            _bin = ShippingBin.Create(_items);
            _commerce = CommerceState.Create(_catalog, 0);
            _fishing = FishingState.CreateEmpty();
            _currentDay = 0;
            _worldTicks = DayTicks(0, 6);
            var time = new SimulationClockState(_worldTicks, 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
            _lastCandidate = _world.CaptureBaseline(time);
            if (!_store.Save(_lastCandidate).Succeeded)
                throw new InvalidOperationException("Não foi possível gravar o save inicial da simulação de pesca.");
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

        public void Run(int days)
        {
            Assert.Equal(0, _currentDay);
            RunDayZero();
            Sleep();

            for (int day = 1; day <= days; day++)
            {
                Assert.Equal(day, _currentDay);
                RunDay(day);
                if (day == days) break;
                Sleep();
            }

            Assert.Equal(days, _currentDay);
            if (days == 28)
                Assert.Equal(new GameDate(1, 1, 1), GameDate.FromDayIndex(_currentDay));
            else
                Assert.Equal(new GameDate(2, 0, 1), GameDate.FromDayIndex(_currentDay));

            PersistAndReloadCurrent();
            Audit($"{days} dias");
        }

        private void RunDayZero()
        {
            CommerceResult rod = Buy(BambooRod, 1, hour: 10);
            Assert.True(rod.Succeeded, rod.Failure.ToString());
            Assert.Equal(120, rod.TotalPrice);
            Assert.True(_fishing.TryEquipRod(BambooRod, _fishingCatalog));
            CommerceResult pot = Buy(CrabPot, 1, hour: 10);
            Assert.True(pot.Succeeded, pot.Failure.ToString());
            Assert.Equal(240, pot.TotalPrice);
            CommerceResult bait = Buy(Bait, 4, hour: 10);
            Assert.True(bait.Succeeded, bait.Failure.ToString());
            Assert.Equal(48, bait.TotalPrice);
            Assert.Equal(StartingGold - 408, _wallet.Gold);
            Assert.Equal(0, _farming.Inventory.Count(BambooRod) - 1);

            Assert.True(FishingTransaction.TryConsume(_farming.Inventory, _items, CrabPot, 1));
            Assert.True(_fishing.TryAddCrabPot(Farm, _potCell.X, _potCell.Y, _potRegion, 1, out _));
            _placedPot = true;
            BaitPot();

            foreach ((int x, int y, string seed) in InitialCropPlan)
                TillPlantWater(x, y, seed);

            RunFishing();
            ShipOrSellInventory();
            WaterCrops();
        }

        private void RunDay(int day)
        {
            HarvestAndReplant(day);
            if (day % 7 != 6)
            {
                BuyUsualSupplies(day);
                TryUpgradeEquipment();
            }
            else
            {
                Assert.True(Buy(BambooRod, 1, hour: 10).Failure is CommerceFailure.ClosedDay
                    or CommerceFailure.AlreadyOwned or CommerceFailure.NotOffered or CommerceFailure.LimitExceeded);
            }

            ServiceCrabPot();
            RunFishing();
            ShipOrSellInventory();
            WaterCrops();
        }

        private void BuyUsualSupplies(int day)
        {
            if (day > 0 && _farming.Inventory.Count(Bait) <= 4 && _wallet.Gold >= 90)
            {
                int quantity = _wallet.Gold >= 300 ? 10 : 5;
                CommerceResult bait = Buy(Bait, quantity, hour: 10);
                Assert.True(bait.Succeeded, $"Falha ao comprar isca no dia {day}: {bait.Failure}");
            }

            bool canPlant = GameDate.FromDayIndex(_currentDay).SeasonIndex != 3;
            if (canPlant && _farming.Inventory.Count(CropASeed) <= 2 && _wallet.Gold >= 220)
            {
                CommerceResult seeds = Buy(CropASeed, 4, hour: 10);
                Assert.True(seeds.Succeeded, $"Falha ao comprar sementes no dia {day}: {seeds.Failure}");
            }
        }

        private void TryUpgradeEquipment()
        {
            if (!_boughtFiberglass && _wallet.Gold >= 840 + 150)
            {
                CommerceResult rod = Buy(FiberglassRod, 1, hour: 10);
                Assert.True(rod.Succeeded, rod.Failure.ToString());
                Assert.Equal(840, rod.TotalPrice);
                Assert.True(_fishing.TryEquipRod(FiberglassRod, _fishingCatalog));
                _boughtFiberglass = true;
                ShipObsoleteRod(BambooRod);
            }

            if (_boughtFiberglass && !_boughtCarbon && _wallet.Gold >= 1900 + 200)
            {
                CommerceResult rod = Buy(CarbonRod, 1, hour: 10);
                Assert.True(rod.Succeeded, rod.Failure.ToString());
                Assert.Equal(1900, rod.TotalPrice);
                Assert.True(_fishing.TryEquipRod(CarbonRod, _fishingCatalog));
                _boughtCarbon = true;
                ShipObsoleteRod(FiberglassRod);
            }

            if (_boughtCarbon && !_boughtBobber && _wallet.Gold >= 180 + 150)
            {
                CommerceResult tackle = Buy(Bobber, 1, hour: 10);
                Assert.True(tackle.Succeeded, tackle.Failure.ToString());
                Assert.Equal(180, tackle.TotalPrice);
                Assert.True(_fishing.TryAttachTackle(Bobber, _fishingCatalog));
                _boughtBobber = true;
            }
        }

        private void ShipObsoleteRod(string rodId)
        {
            int slot = FindSlot(rodId);
            if (slot < 0) return;
            long ticks = DayTicks(_currentDay, 10);
            var session = new ShippingSession(_bin, _farming.Inventory, _items, _pricing,
                _currentDay, ticks, _wallet);
            Assert.True(session.Ship(slot, single: false));
            _wallet = session.Wallet!;
            _shippingDepositCount++;
        }

        private void RunFishing()
        {
            if (_fishing.EquippedRodItemId is null)
                throw new InvalidOperationException("A pesca diária exige uma vara equipada.");
            AutoAttachBait();
            bool evening = _currentDay % 2 == 1;
            Cast(_lakeDeep, minuteOfDay: evening ? 1200 : 600, hour: evening ? 20 : 10);
            Cast(_pond, minuteOfDay: 720, hour: 12);
        }

        private void AutoAttachBait()
        {
            if (_fishing.AttachedBaitItemId is not null
                && _farming.Inventory.Count(_fishing.AttachedBaitItemId) <= 0)
                _fishing.DetachBait();
            if (_fishing.AttachedBaitItemId is not null) return;
            if (_fishing.EquippedRodItemId is null
                || !_fishingCatalog.TryGetRod(_fishing.EquippedRodItemId, out FishingRodDefinition? rod)
                || rod is null || !rod.AllowsBait) return;
            if (_farming.Inventory.Count(Bait) > 0)
                Assert.True(_fishing.TryAttachBait(Bait, _fishingCatalog));
        }

        private void Cast(FishingWaterTarget water, int minuteOfDay, int hour)
        {
            FishingRodDefinition rod = _fishingCatalog.Rods.Single(entry =>
                string.Equals(entry.ItemId, _fishing.EquippedRodItemId, StringComparison.Ordinal));
            FishingBaitDefinition? bait = null;
            if (_fishing.AttachedBaitItemId is not null
                && _fishingCatalog.TryGetBait(_fishing.AttachedBaitItemId, out FishingBaitDefinition? b))
                bait = b;
            FishingTackleDefinition? tackle = null;
            if (_fishing.AttachedTackleItemId is not null
                && _fishingCatalog.TryGetTackle(_fishing.AttachedTackleItemId, out FishingTackleDefinition? t))
                tackle = t;

            double biteMultiplier = rod.BiteTimeMultiplier
                * (bait?.BiteTimeMultiplier ?? 1.0)
                * (tackle?.BiteTimeMultiplier ?? 1.0);
            double barBonus = rod.BarSizeBonus + (tackle?.BarSizeBonus ?? 0);
            double escapePenalty = tackle?.EscapePenaltyMultiplier ?? 1.0;
            double treasureBonus = (bait?.TreasureChanceBonus ?? 0)
                + (tackle?.TreasureChanceBonus ?? 0);
            GameDate date = GameDate.FromDayIndex(_currentDay);
            WeatherKind weather = _weather.Today;
            long counter = _fishing.PeekNextEncounterCounter;
            ulong seed = FishingEncounterRules.CreateSeed(
                _fishingCatalog.WorldSeed, _currentDay, counter);
            FishingSpeciesDefinition species = FishingEncounterRules.SelectSpecies(
                _fishingCatalog, water.RegionId, water.Depth, date.SeasonIndex,
                minuteOfDay, weather, seed, bait);
            double size = FishingEncounterRules.RollSize(species, seed);
            _ = FishingEncounterRules.RollBiteSeconds(_fishingCatalog.Minigame, seed, biteMultiplier);

            if (bait is not null)
            {
                Assert.True(FishingTransaction.TryConsume(
                    _farming.Inventory, _items, bait.ItemId, 1));
                if (_farming.Inventory.Count(bait.ItemId) <= 0) _fishing.DetachBait();
            }

            _fishing.CommitNextEncounter();
            _fishing.RecordAttempt();
            _attempts++;
            _castsBySeason[date.SeasonIndex] = _castsBySeason.GetValueOrDefault(date.SeasonIndex) + 1;
            _castsByWeather[weather] = _castsByWeather.GetValueOrDefault(weather) + 1;

            if (!species.RequiresMinigame)
            {
                CropQuality quickQuality = FishingEncounterRules.ComputeBaseQuality(size, species);
                GrantCatch(species, size, quickQuality, perfect: false,
                    treasureId: null, water.RegionId, date.SeasonIndex, weather, seed);
                _quickCatches++;
                return;
            }

            var game = new FishingMinigame(seed, _fishingCatalog.Minigame, species,
                barBonus, escapePenalty, _fishingCatalog.GetBehavior(species.Behavior),
                treasureBonus);
            int guard = 0;
            while (!game.IsFinished && guard++ < 10_000)
            {
                double error = game.BarY - game.FishY + game.BarVelocity * 0.14;
                game.Step(error > 0);
            }
            Assert.True(game.IsFinished,
                $"Minijogo não terminou em {water.RegionId}/{species.ItemId} no dia {_currentDay}.");
            FishingBehavior behavior = species.Behavior;
            _minigameAttemptsByBehavior[behavior] =
                _minigameAttemptsByBehavior.GetValueOrDefault(behavior) + 1;
            _minigameSecondsByBehavior[behavior] =
                _minigameSecondsByBehavior.GetValueOrDefault(behavior) + game.ElapsedSeconds;
            _minigameSeconds += game.ElapsedSeconds;
            if (!game.Captured)
            {
                _fishing.RecordEscape();
                _escapes++;
                return;
            }

            _minigameCapturesByBehavior[behavior] =
                _minigameCapturesByBehavior.GetValueOrDefault(behavior) + 1;
            if (game.Perfect) _perfectCatches++;
            CropQuality quality = FishingEncounterRules.ComputeQuality(
                game.Perfect, size, species);
            string? treasureId = game.TreasureCollected
                ? FishingEncounterRules.SelectTreasure(
                    _fishingCatalog, date.SeasonIndex, weather, seed)
                : null;
            GrantCatch(species, size, quality, game.Perfect, treasureId,
                water.RegionId, date.SeasonIndex, weather, seed);
        }

        private void GrantCatch(FishingSpeciesDefinition species, double size, CropQuality quality,
            bool perfect, string? treasureId, string regionId, int seasonIndex, WeatherKind weather,
            ulong seed)
        {
            var grants = new List<FishingGrant> { new(species.ItemId, 1, quality) };
            if (treasureId is not null) grants.Add(new FishingGrant(treasureId, 1));
            if (FishingTransaction.TryGrant(_farming.Inventory, _items, grants))
            {
                RegisterCatch(species, size, quality, treasureId, regionId);
                return;
            }

            var pending = new FishingPendingCatch(species.ItemId, size, quality, perfect,
                regionId, _currentDay, FishingCatchMethod.Rod, treasureId);
            if (_fishing.AddPendingCatch(pending))
            {
                _pendingCreated++;
                RegisterCatch(species, size, quality, treasureId, regionId);
                return;
            }

            throw new InvalidOperationException(
                $"Inventário e pendências cheios ao capturar {species.ItemId} no dia {_currentDay}.");
        }

        private void RegisterCatch(FishingSpeciesDefinition species, double size, CropQuality quality,
            string? treasureId, string regionId)
        {
            _captures++;
            _catchesByQuality[quality] = _catchesByQuality.GetValueOrDefault(quality) + 1;
            _capturesBySpecies[species.ItemId] =
                _capturesBySpecies.GetValueOrDefault(species.ItemId) + 1;
            if (species.IsCatch)
            {
                _fishing.RecordCatch(species.ItemId, size, quality, regionId,
                    _currentDay, FishingCatchMethod.Rod);
                _estimatedFishingValue += _pricing.GetSellPrice(_items, species.ItemId, quality);
            }

            if (treasureId is not null)
            {
                _treasures++;
                _estimatedFishingValue += _pricing.GetSellPrice(_items, treasureId, CropQuality.Normal);
            }
        }

        private void ServiceCrabPot()
        {
            if (!_placedPot) return;
            CrabPotState? pot = _fishing.FindPot(Farm, _potCell.X, _potCell.Y);
            Assert.NotNull(pot);
            if (pot!.Phase == CrabPotPhase.Ready && pot.PendingItemId is not null)
            {
                EnsureInventorySpace(2);
                int quantity = pot.PendingQuantity > 0 ? pot.PendingQuantity : 1;
                var grant = new FishingGrant(pot.PendingItemId, quantity, pot.PendingQuality);
                Assert.True(FishingTransaction.TryGrant(_farming.Inventory, _items, [grant]),
                    $"Covo pendente {pot.PendingItemId}x{quantity} ({pot.PendingQuality}) no dia {_currentDay}; " +
                    $"inventario=[{string.Join(", ", _farming.Inventory.Slots.Where(s => !s.IsEmpty).Select(s => $"{s.ItemId}x{s.Quantity}:{s.Quality}"))}]");
                Assert.True(_fishing.ClearPotPending(Farm, _potCell.X, _potCell.Y));
                if (_fishingCatalog.TryGetSpecies(pot.PendingItemId, out FishingSpeciesDefinition? species)
                    && species is { IsCatch: true })
                {
                    _fishing.RecordCatch(pot.PendingItemId, pot.PendingSizeCm, pot.PendingQuality,
                        pot.RegionId, _currentDay, FishingCatchMethod.CrabPot);
                    _potCatches++;
                    _capturesBySpecies[pot.PendingItemId] =
                        _capturesBySpecies.GetValueOrDefault(pot.PendingItemId) + 1;
                    _estimatedFishingValue += _pricing.GetSellPrice(_items, pot.PendingItemId,
                        pot.PendingQuality);
                }

                _potCollections++;
            }

            pot = _fishing.FindPot(Farm, _potCell.X, _potCell.Y);
            if (pot!.Phase == CrabPotPhase.Empty)
                BaitPot();
        }

        private void BaitPot()
        {
            if (!_placedPot) return;
            CrabPotState? pot = _fishing.FindPot(Farm, _potCell.X, _potCell.Y);
            if (pot is null || pot.Phase != CrabPotPhase.Empty) return;
            if (_farming.Inventory.Count(Bait) <= 0) return;
            Assert.True(FishingTransaction.TryConsume(_farming.Inventory, _items, Bait, 1));
            if (!_fishing.TryBaitCrabPot(Farm, _potCell.X, _potCell.Y, Bait, _fishingCatalog))
            {
                Assert.True(FishingTransaction.TryGrant(
                    _farming.Inventory, _items, [new FishingGrant(Bait, 1)]));
                return;
            }
            _potBaits++;
        }

        private void HarvestAndReplant(int day)
        {
            EnsureInventorySpace(3);
            bool winter = GameDate.FromDayIndex(_currentDay).SeasonIndex == 3;
            foreach ((int x, int y, string seedId) in InitialCropPlan)
            {
                FarmTileState tile = _farming.State.GetTile(Farm, x, y);
                if (tile.Crop is not null && tile.Crop.IsDead)
                {
                    FarmingActionResult cleared = _farming.UseTool(Farm, x, y, FarmingItemIds.Pickaxe);
                    Assert.True(cleared.Succeeded, $"Falha ao remover cultura morta em ({x},{y}).");
                    continue;
                }

                if (tile.Crop is not null && tile.IsMature(_crops))
                {
                    string cropId = tile.Crop!.CropId;
                    FarmingActionResult harvest = _farming.Harvest(Farm, x, y);
                    Assert.True(harvest.Succeeded,
                        $"Falha ao colher ({x},{y}) no dia {day}: {harvest.Status}; " +
                        $"inventario=[{string.Join(", ", _farming.Inventory.Slots.Where(s => !s.IsEmpty).Select(s => $"{s.ItemId}x{s.Quantity}:{s.Quality}"))}]; " +
                        $"pendentes={_fishing.PendingCatches.Count}");
                    Assert.Equal(1, harvest.Quantity);
                    Assert.NotNull(harvest.ItemId);
                    _harvestCount++;
                    _harvestsByCrop[cropId] = _harvestsByCrop.GetValueOrDefault(cropId) + 1;
                    if (harvest.Quality is CropQuality q)
                        _estimatedFarmingValue += _pricing.GetSellPrice(_items, harvest.ItemId!, q);
                    tile = _farming.State.GetTile(Farm, x, y);
                    if (tile.Crop is null && string.Equals(seedId, CropASeed, StringComparison.Ordinal)
                        && !winter && _farming.Inventory.Count(CropASeed) > 0)
                    {
                        FarmingActionResult plant = _farming.Plant(Farm, x, y, CropASeed);
                        if (!plant.Succeeded)
                            throw new InvalidOperationException(
                                $"Falha ao replantar ({x},{y}) no dia {day}: {plant.Status}");
                    }
                }
                else if (tile.Crop is null
                    && string.Equals(seedId, CropASeed, StringComparison.Ordinal)
                    && !winter && _farming.Inventory.Count(CropASeed) > 0)
                {
                    FarmingActionResult plant = _farming.Plant(Farm, x, y, CropASeed);
                    if (!plant.Succeeded)
                        throw new InvalidOperationException(
                            $"Falha ao replantar ({x},{y}) no dia {day}: {plant.Status}");
                }
            }
        }

        private void TillPlantWater(int x, int y, string seedId)
        {
            FarmingActionResult till = _farming.UseTool(Farm, x, y, FarmingItemIds.Hoe);
            Assert.True(till.Succeeded, $"Não foi possível arar ({x},{y}): {till.Status}");
            FarmingActionResult plant = _farming.Plant(Farm, x, y, seedId);
            Assert.True(plant.Succeeded, $"Não foi possível plantar {seedId} em ({x},{y}): {plant.Status}");
            FarmingActionResult water = _farming.UseTool(Farm, x, y, FarmingItemIds.WateringCan);
            Assert.True(water.Succeeded, $"Não foi possível regar ({x},{y}): {water.Status}");
        }

        private void WaterCrops()
        {
            foreach ((int x, int y, _) in InitialCropPlan)
            {
                FarmTileState tile = _farming.State.GetTile(Farm, x, y);
                if (tile.Crop is null || tile.Crop.IsDead) continue;
                FarmingActionResult water = _farming.UseTool(Farm, x, y, FarmingItemIds.WateringCan);
                Assert.True(water.Succeeded || water.Status == FarmingActionStatus.AlreadyWatered,
                    $"Não foi possível regar ({x},{y}) no dia {_currentDay}: {water.Status}");
            }
        }

        private void DiscardTrash()
        {
            IReadOnlyList<InventorySlot> slots = _farming.Inventory.Slots;
            for (int index = 0; index < slots.Count; index++)
            {
                InventorySlot slot = slots[index];
                if (slot.IsEmpty || slot.ItemId is null) continue;
                if (_items.Get(slot.ItemId).Category != ItemCategory.Trash) continue;
                Assert.True(_farming.Inventory.Remove(slot.ItemId, slot.Quantity, _items));
            }
        }

        private int CountEmptySlots() =>
            _farming.Inventory.Slots.Count(slot => slot.IsEmpty);

        private void EnsureInventorySpace(int freeNeeded)
        {
            if (CountEmptySlots() >= freeNeeded) return;
            DiscardTrash();
            DeliverPending();
            int guard = 0;
            while (CountEmptySlots() < freeNeeded && FindSellableSlot() is int slotIndex
                && slotIndex >= 0)
            {
                var session = new ShippingSession(_bin, _farming.Inventory, _items, _pricing,
                    _currentDay, DayTicks(_currentDay, 12), _wallet);
                Assert.True(session.Ship(slotIndex, single: false),
                    $"Falha ao liberar inventário no dia {_currentDay}.");
                _wallet = session.Wallet!;
                _shippingDepositCount++;
                if (++guard > Inventory.SlotCount * 4)
                    throw new InvalidOperationException("Laço inesperado ao liberar inventário.");
            }
        }

        private void ShipOrSellInventory()
        {
            DeliverPending();
            DiscardTrash();
            if (!_didDirectFishingSale)
            {
                IReadOnlyList<InventorySlot> slots = _farming.Inventory.Slots;
                for (int index = 0; index < slots.Count; index++)
                {
                    InventorySlot slot = slots[index];
                    if (slot.IsEmpty || slot.ItemId is null) continue;
                    if (_items.Get(slot.ItemId).Category != ItemCategory.Fish) continue;
                    long ticks = DayTicks(_currentDay, 12);
                    CommerceResult sale = CommerceService.TrySell(_catalog, _items, _pricing,
                        "farm.buyer", slot.ItemId, slot.Quantity, slot.Quality, ticks,
                        _farming.Inventory, _wallet, _commerce,
                        out Wallet? updatedWallet, out CommerceState? updatedState);
                    Assert.True(sale.Succeeded, $"Falha ao vender peixe direto: {sale.Failure}");
                    Assert.NotNull(updatedWallet);
                    Assert.NotNull(updatedState);
                    _wallet = updatedWallet!;
                    _commerce = updatedState!;
                    _totalDirectSales += sale.TotalPrice;
                    _directFishingSales += sale.TotalPrice;
                    _directSaleCount++;
                    _directSalesByDay[_currentDay] =
                        _directSalesByDay.GetValueOrDefault(_currentDay) + sale.TotalPrice;
                    _didDirectFishingSale = true;
                    break;
                }
            }

            var session = new ShippingSession(_bin, _farming.Inventory, _items, _pricing,
                _currentDay, DayTicks(_currentDay, 12), _wallet);
            int guard = 0;
            while (FindSellableSlot() is int slotIndex && slotIndex >= 0)
            {
                Assert.True(session.Ship(slotIndex, single: false),
                    $"Falha ao remeter item no dia {_currentDay}.");
                _wallet = session.Wallet!;
                _shippingDepositCount++;
                if (++guard > Inventory.SlotCount * 4)
                    throw new InvalidOperationException("Laço inesperado ao remeter itens de pesca/colheita.");
            }

            DeliverPending();
        }

        private int FindSellableSlot()
        {
            IReadOnlyList<InventorySlot> slots = _farming.Inventory.Slots;
            for (int index = 0; index < slots.Count; index++)
            {
                InventorySlot slot = slots[index];
                if (slot.IsEmpty || slot.ItemId is null) continue;
                ItemCategory category = _items.Get(slot.ItemId).Category;
                if (category is ItemCategory.Fish or ItemCategory.Algae
                    or ItemCategory.Treasure or ItemCategory.Produce
                    && _pricing.TryGetItemPrice(slot.ItemId, out EconomyItemPrice? price)
                    && price is { Sellable: true })
                    return index;
            }
            return -1;
        }

        private void DeliverPending()
        {
            int index = 0;
            int attempts = 0;
            while (index < _fishing.PendingCatches.Count
                && attempts < FishingState.MaximumPendingCatches)
            {
                attempts++;
                FishingPendingCatch pending = _fishing.PendingCatches[index];
                var grants = new List<FishingGrant>
                {
                    new(pending.SpeciesItemId, 1, pending.Quality),
                };
                if (pending.TreasureItemId is not null)
                    grants.Add(new FishingGrant(pending.TreasureItemId, 1));
                if (!FishingTransaction.TryGrant(_farming.Inventory, _items, grants))
                {
                    index++;
                    continue;
                }
                _fishing.RemovePendingCatchAt(index);
                _pendingDelivered++;
            }
        }

        private CommerceResult Buy(string itemId, int quantity, int hour = 12)
        {
            long ticks = DayTicks(_currentDay, hour);
            _worldTicks = ticks;
            CommerceResult result = CommerceService.TryBuy(_catalog, _items, _pricing, "farm.store",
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
                bool farmingItem = itemId is CropASeed or CropBSeed;
                if (farmingItem)
                {
                    _farmingPurchases += result.TotalPrice;
                    _farmingPurchaseCount++;
                }
                else
                {
                    _fishingPurchases += result.TotalPrice;
                    _fishingPurchaseCount++;
                }
            }
            return result;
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
                Wallet = _wallet.CaptureState(),
                ShippingBin = _bin.Capture(),
                Pricing = _pricing,
                Weather = _weather,
                Commerce = _commerce,
                CommerceCatalog = _catalog,
                Fishing = _fishing,
                FishingCatalog = _fishingCatalog,
                FishingWorldSeed = _fishingCatalog.WorldSeed,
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
            Assert.NotNull(prepared!.Fishing);
            DemoSaveData candidate = prepared.Candidate;
            Assert.Equal(_currentDay + 1, prepared.Plan.FarmingDay);
            Assert.NotNull(candidate.Weather);
            Assert.NotNull(candidate.Wallet);
            Assert.NotNull(candidate.Commerce);
            Assert.NotNull(candidate.ShippingBin);
            Assert.NotNull(candidate.Fishing);
            candidate.Fishing!.ValidateStructure();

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
            Assert.Equal(CommerceTestData.SaveSnapshot(candidate.Fishing),
                CommerceTestData.SaveSnapshot(_fishing.Capture()));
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
                Weather = _weather,
                Fishing = _fishing.Capture(),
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
            _weather = data.Weather
                ?? throw new InvalidOperationException("O save da simulação precisa conter o clima do dia.");
            _wallet = Wallet.Restore(data.Wallet, _pricing);
            _bin = ShippingBin.Restore(data.ShippingBin, _farming.Items, _pricing);
            _commerce = CommerceState.Restore(data.Commerce, _catalog, _pricing,
                _farming.Items, _currentDay);
            _fishing = FishingState.Restore(data.Fishing, _fishingCatalog, _resolver, _items);
            _lastCandidate = data;
        }

        private void Audit(string label)
        {
            long expectedGold = StartingGold - _totalPurchases + _totalDirectSales + _totalShippingPayments;
            Assert.Equal(expectedGold, _wallet.Gold);
            Assert.True(_wallet.Gold > 0);
            Assert.Equal(_totalDirectSales + _totalShippingPayments, _wallet.LifetimeEarnings);
            Assert.True(_wallet.Revision > 0);
            Assert.InRange(_wallet.Entries.Count, 1, Wallet.MaxLedgerEntries);
            Assert.InRange(_wallet.ProcessedKeys.Count, 0, Wallet.MaxIdempotencyKeys);
            Assert.All(_wallet.Entries, entry => Assert.True(entry.BalanceAfter >= 0));
            Assert.Equal(_wallet.Gold, _wallet.Entries[^1].BalanceAfter);
            Assert.Equal(_shippingPaymentCount, _shippingPaymentDays.Count);
            Assert.True(_purchaseCount > 0);
            Assert.True(_fishingPurchaseCount > 0);
            Assert.True(_farmingPurchaseCount > 0);
            Assert.True(_directSaleCount > 0);
            Assert.True(_harvestCount > 0);
            Assert.True(_fishing.Records.Count > 0);
            Assert.True(_attempts > 0);
            Assert.Equal(_fishing.Attempts, _attempts);
            Assert.Equal(_attempts, _captures + _escapes);
            Assert.True(_captures > 0);
            Assert.True(_capturesBySpecies.Count >= 2);
            Assert.True(_quickCatches > 0);
            Assert.True(_potBaits > 0 && _potCollections > 0);
            Assert.True(_placedPot);
            Assert.Single(_fishing.CrabPots);
            Assert.True(_pendingCreated >= _pendingDelivered);
            Assert.Empty(_fishing.PendingCatches);
            Assert.Equal(_fishing.Escapes, _escapes);
            Assert.True(_fishingPurchaseCount >= 4);
            Assert.True(_boughtFiberglass || _currentDay < 28);

            InventorySaveData inventorySave = _farming.Inventory.CaptureState();
            Inventory restoredInventory = Inventory.Restore(inventorySave, _items);
            Assert.Equal(CommerceTestData.SaveSnapshot(inventorySave),
                CommerceTestData.SaveSnapshot(restoredInventory.CaptureState()));

            SaveLoadResult<DemoSaveData> loaded = _store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
            Assert.NotNull(loaded.Value);
            Assert.Equal(CommerceTestData.SaveSnapshot(_lastCandidate),
                CommerceTestData.SaveSnapshot(loaded.Value));
            Assert.Equal(CommerceTestData.SaveSnapshot(_wallet.CaptureState()),
                CommerceTestData.SaveSnapshot(loaded.Value!.Wallet));
            Assert.Equal(CommerceTestData.SaveSnapshot(_fishing.Capture()),
                CommerceTestData.SaveSnapshot(loaded.Value.Fishing));
            Assert.NotNull(loaded.Value.Fishing);
            loaded.Value.Fishing!.ValidateStructure();
            FishingState restoredFishing = FishingState.Restore(
                loaded.Value.Fishing, _fishingCatalog, _resolver, _items);
            Assert.Equal(CommerceTestData.SaveSnapshot(_fishing.Capture()),
                CommerceTestData.SaveSnapshot(restoredFishing.Capture()));
            foreach (FishingCatchRecord record in _fishing.Records.Values)
            {
                Assert.True(record.CaughtCount >= 1);
                Assert.True(record.LastCaughtDay >= record.FirstCaughtDay);
                Assert.True(record.LargestSizeCm >= 0);
                Assert.True(_fishingCatalog.TryGetSpecies(record.ItemId, out _));
            }

            string behaviorSummary = string.Join("; ", _minigameAttemptsByBehavior
                .OrderBy(pair => pair.Key)
                .Select(pair =>
                {
                    int attempts = pair.Value;
                    int captures = _minigameCapturesByBehavior.GetValueOrDefault(pair.Key);
                    double seconds = _minigameSecondsByBehavior.GetValueOrDefault(pair.Key);
                    return $"{pair.Key}:{captures}/{attempts} " +
                        $"{(attempts > 0 ? seconds / attempts : 0):0.0}s";
                }));
            _output.WriteLine(
                $"{label}: dia={_currentDay}, data={GameDate.FromDayIndex(_currentDay)}, " +
                $"ouro={_wallet.Gold}, ganhos={_wallet.LifetimeEarnings}, " +
                $"compras={_totalPurchases} (pesca={_fishingPurchases}/{_fishingPurchaseCount}, " +
                $"agricultura={_farmingPurchases}/{_farmingPurchaseCount}), " +
                $"vendasDiretas={_totalDirectSales} (pesca={_directFishingSales}), " +
                $"remessasPagas={_totalShippingPayments} ({_shippingPaymentCount} dias), " +
                $"depositos={_shippingDepositCount}, colheitas={_harvestCount} " +
                $"({string.Join(',', _harvestsByCrop.Select(pair => $"{pair.Key}:{pair.Value}"))}), " +
                $"tentativas={_attempts}, capturas={_captures}, fugas={_escapes}, " +
                $"rapidas={_quickCatches}, perfeitas={_perfectCatches}, tesouros={_treasures}, " +
                $"pendentes={_pendingCreated}/{_pendingDelivered}, " +
                $"covo={_potCollections} coletas/{_potCatches} peixes/{_potBaits} iscagens, " +
                $"valorEstimadoPesca={_estimatedFishingValue}, valorEstimadoAgricultura={_estimatedFarmingValue}, " +
                $"minijogo={_minigameSeconds:0.0}s, ledger={_wallet.Entries.Count}/{_wallet.ProcessedKeys.Count}, " +
                $"especies={string.Join(',', _capturesBySpecies.OrderBy(pair => pair.Key).Select(pair => $"{pair.Key}:{pair.Value}"))}, " +
                $"qualidades={string.Join(',', _catchesByQuality.OrderBy(pair => pair.Key).Select(pair => $"{pair.Key}:{pair.Value}"))}, " +
                $"estacoes={string.Join(',', _castsBySeason.OrderBy(pair => pair.Key).Select(pair => $"{pair.Key}:{pair.Value}"))}, " +
                $"climas={string.Join(',', _castsByWeather.OrderBy(pair => pair.Key).Select(pair => $"{pair.Key}:{pair.Value}"))}, " +
                $"perfis=[{behaviorSummary}], " +
                $"upgrades={(_boughtFiberglass ? "fiberglass" : "-")}+{(_boughtCarbon ? "carbon" : "-")}+{(_boughtBobber ? "bobber" : "-")}");
        }

        private FishingWaterTarget FindWaterTarget(string regionId, int minimumDepth)
        {
            TileMap map = FishingTestData.FarmMap();
            for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
            {
                if (!_resolver.TryResolve(Farm, x, y, out FishingWaterTarget target)) continue;
                if (target.RegionId == regionId && target.Depth >= minimumDepth)
                    return target;
            }
            throw new InvalidOperationException(
                $"Nenhuma célula de {regionId} com profundidade >= {minimumDepth}.");
        }

        private (Point Cell, string Region) FindPotCell()
        {
            TileMap map = FishingTestData.FarmMap();
            for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
            {
                if (!_resolver.TryResolve(Farm, x, y, out FishingWaterTarget target)) continue;
                if (target.Depth != 1 || !_resolver.CanPlaceCrabPot(Farm, x, y)) continue;
                return (new Point(x, y), target.RegionId);
            }
            throw new InvalidOperationException("Nenhuma célula rasa disponível para o covo.");
        }

        private int FindSlot(string itemId)
        {
            IReadOnlyList<InventorySlot> slots = _farming.Inventory.Slots;
            for (int index = 0; index < slots.Count; index++)
            {
                InventorySlot slot = slots[index];
                if (!slot.IsEmpty && slot.ItemId == itemId) return index;
            }
            return -1;
        }

        private static long DayTicks(long day, int hour, int minute = 0) =>
            CommerceTestData.DayTicks(checked((int)day), hour, minute);

        private static DemoNpc.State[] AuthoredNpcStates(MapAssets.Definition wakeMap, long _) =>
            wakeMap.Npcs.Select(npc => new DemoNpc.State(
                new EntityState(npc.Id, npc.Position.X, npc.Position.Y), 0)
            {
                AreaId = wakeMap.Id,
            }).ToArray();

        private sealed class WakeScene;

        private sealed record TestLocation(string DirectoryPath) : IStorageLocation;
    }
}
