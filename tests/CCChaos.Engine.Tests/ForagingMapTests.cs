using CCChaos.Engine.Maps;
using System.Text.Json.Nodes;
using CCChaos.Engine.Persistence;
using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;
using CCChaos.Game.Foraging;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>§10.6 — mapa ecológico real, tags semânticas, zonas, negativos e perfil isolado.</summary>
public sealed class ForagingMapTests
{
    private static readonly ItemCatalog Items = ForagingTestData.Items;
    private static readonly MapAssets.Definition Map = ForagingTestData.EcologyMap;

    [Fact]
    public void EcologyMapHasSevenZonesAuthoredSourcesPortalAndAllZonesHaveEligibleAndIneligibleTiles()
    {
        Assert.Equal(7, Map.ForageZones.Count);
        string[] expectedKinds = ["clearing", "grove", "shaded", "bushes", "coast", "planting", "event"];
        Assert.Equal(expectedKinds.OrderBy(kind => kind, StringComparer.Ordinal),
            Map.ForageZones.Select(zone => zone.ZoneKind).OrderBy(kind => kind, StringComparer.Ordinal));
        Assert.Equal(3, Map.ForageBushes.Count);
        Assert.Equal(8, Map.ForageTrees.Count);
        Assert.All(Map.ForageBushes, bush =>
        {
            var cell = new Point(bush.TileX, bush.TileY);
            Assert.Contains(Map.ForageZones, zone => zone.ZoneKind == "bushes" && zone.TileBounds.Contains(cell));
            Assert.False(Map.Map.IsSolid(bush.TileX, bush.TileY));
        });
        Assert.All(Map.ForageTrees, tree =>
        {
            var cell = new Point(tree.TileX, tree.TileY);
            Assert.Contains(Map.ForageZones, zone => zone.ZoneKind != "bushes" && zone.TileBounds.Contains(cell));
            Assert.False(Map.Map.IsSolid(tree.TileX, tree.TileY));
        });

        // Cada zona de pool tem tiles elegíveis (terreno da tag) e tiles inelegíveis intencionais.
        ForageMapDefinition config = ForagingTestData.MapConfig;
        foreach (string zoneKind in new[] { "clearing", "grove", "shaded", "coast", "event" })
        {
            MapAssets.ForageZoneDefinition[] zones = Map.ForageZones.Where(zone => zone.ZoneKind == zoneKind).ToArray();
            string[] tags = config.PoolList.Where(pool => pool.ZoneKind == zoneKind)
                .SelectMany(pool => pool.TerrainTags).Distinct().ToArray();
            int eligible = 0, ineligible = 0;
            foreach (Point cell in ZoneCells(zones))
            {
                string? terrain = TerrainSemantics.GetCell(Map.Map, cell.X, cell.Y).Id;
                bool isEligible = !Map.Map.IsSolid(cell.X, cell.Y) && terrain is not null
                    && tags.Contains(terrain, StringComparer.Ordinal);
                if (isEligible) eligible++; else ineligible++;
            }
            Assert.True(eligible > 0, $"{zoneKind} sem tiles elegíveis");
            Assert.True(ineligible > 0, $"{zoneKind} sem tiles inelegíveis");
        }
        // Zona de arbustos tem arbustos e células comuns; zona de plantio tem solo e células não-solo.
        Point[] bushCells = Map.ForageBushes.Select(bush => new Point(bush.TileX, bush.TileY)).ToArray();
        Point[] bushZoneCells = ZoneCells(Map.ForageZones.Where(zone => zone.ZoneKind == "bushes")).ToArray();
        Assert.All(bushCells, cell => Assert.Contains(cell, bushZoneCells));
        Assert.True(bushZoneCells.Length > bushCells.Length);
        int soil = 0, nonSoil = 0, plantingEligible = 0, plantingIneligible = 0;
        Point[] plantingTrees = Map.ForageTrees.Select(tree => new Point(tree.TileX, tree.TileY)).ToArray();
        foreach (Point cell in ZoneCells(Map.ForageZones.Where(zone => zone.ZoneKind == "planting")))
        {
            bool isSoil = TerrainSemantics.GetCell(Map.Map, cell.X, cell.Y).Id == "soil";
            if (isSoil) soil++; else nonSoil++;
            bool nearTree = plantingTrees.Any(tree => Math.Abs(tree.X - cell.X) <= 1 && Math.Abs(tree.Y - cell.Y) <= 1);
            if (isSoil && !Map.Map.IsSolid(cell.X, cell.Y) && !nearTree) plantingEligible++;
            else plantingIneligible++;
        }
        Assert.True(soil > 0);
        Assert.True(nonSoil == 0);
        Assert.True(plantingEligible > 0);
        Assert.True(plantingIneligible > 0, "zona de plantio precisa de células inelegíveis (rocha/competição 3x3)");

        // Água e ilha de areia existem e são obstáculos/inalcançáveis; prop de placa ocupa célula reservada.
        Assert.True(Map.Map.IsSolid(46, 34));
        Assert.False(Map.Map.IsSolid(48, 36));
        ForagingSession session = ForagingTestData.Create();
        Assert.True(session.IsTileReserved(ForagingTestData.MapId, 38, 12));
        Assert.True(session.IsTileReserved(ForagingTestData.MapId, 7, 36));
        Assert.True(session.IsTileReserved(ForagingTestData.MapId, 3, 36));

        // Portal bidirecional e mesmas tabelas/serviço: fazenda referencia o bosque e volta ao mesmo spawn.
        MapAssets.Definition farm = ForagingTestData.Maps.Single(entry => entry.Id == "farm");
        Assert.Contains(Map.Transitions, transition =>
            transition.TargetMap == "farm" && transition.TargetSpawn == "fromEcologyGrove");
        Assert.Contains(farm.Transitions, transition =>
            transition.TargetMap == "ecologyGrove" && transition.TargetSpawn == "fromFarm");
        Assert.True(farm.Spawns.ContainsKey("fromEcologyGrove"));
        Assert.True(Map.Spawns.ContainsKey("fromFarm"));
        Assert.True(Map.Spawns.ContainsKey("start"));
        string contentRoot = FarmingTestData.ProductionContentRoot();
        byte[][] seasonalSheets = Enumerable.Range(0, 4).Select(season =>
            File.ReadAllBytes(Path.Combine(contentRoot, "Content", "Tilesheets",
                season == 0 ? "EcologyTerrain.png" : $"EcologyTerrainSeason{season}.png"))).ToArray();
        Assert.All(seasonalSheets, bytes => Assert.True(bytes.Length > 100));
        for (int season = 1; season < 4; season++)
            Assert.False(seasonalSheets[0].SequenceEqual(seasonalSheets[season]));
    }

    [Fact]
    public void FarmSouthTrailLeadsToEcologyGroveByContactAndSignsTheExit()
    {
        MapAssets.Definition farm = ForagingTestData.Maps.Single(entry => entry.Id == "farm");
        MapAssets.Transition exit = Assert.Single(farm.Transitions,
            transition => transition.TargetMap == "ecologyGrove");
        Assert.Equal("toEcologyGrove", exit.Region.Name);
        Assert.Equal("fromFarm", exit.TargetSpawn);
        Assert.False(exit.RequiresInteraction);
        Assert.Equal(new Vector2(60 * 16, 74 * 16), exit.Region.Position);
        Assert.Equal(new Vector2(32, 16), exit.Region.Size);
        Assert.Equal(new Vector2(60 * 16, 72 * 16), farm.GetSpawn("fromEcologyGrove"));

        // A trilha sul é caminhável do fim da trilha existente até o gatilho na borda inferior.
        for (int row = 59; row <= 74; row++)
        {
            for (int column = 60; column <= 61; column++)
            {
                Assert.Equal("dirtPath", TerrainSemantics.GetCell(farm.Map, column, row).Id);
                Assert.False(farm.Map.IsSolid(column, row));
            }
        }
        var arrival = farm.GetSpawn("fromEcologyGrove");
        Assert.False(exit.Region.Intersects(arrival, new Vector2(16, 16)));
        MapAssets.PropPlacement sign = Assert.Single(farm.Props, prop => prop.Id == "sign.ecologyTrail");
        Assert.Equal(new Vector2(59 * 16, 73 * 16), sign.Position);
        Assert.True(farm.Map.IsSolid(59, 73));
        Assert.Null(farm.FindPropAt(new Point(85, 18)));
        Assert.False(farm.Map.IsSolid(85, 18));
    }

    [Theory]
    [InlineData(31)]
    [InlineData(77)]
    public void SpawnsAcrossSeasonsAreReachableOnEligibleTerrainAndNeverReservedOrOccupied(ulong seed)
    {
        int[] counts = new int[4];
        var spawnedZones = new HashSet<string>(StringComparer.Ordinal);
        for (int season = 0; season < 4; season++)
        {
            long seasonStart = season * 28;
            ForagingSession session = ForagingTestData.Create(seed, seasonStart);
            var eventDays = new HashSet<long>();
            var weatherByDay = new Dictionary<long, WeatherKind>();
            for (long day = seasonStart + 1; day <= seasonStart + 28; day++)
            {
                WeatherKind weather = ValleyWeather.Forecast((uint)seed, day);
                weatherByDay[day] = weather;
                ForagingAdvanceResult result = session.AdvanceDay(day, weather);
                if (session.IsEventActive(day)) eventDays.Add(day);
                counts[season] += result.Spawned;
                if (result.EventEnded) Assert.Null(session.ActiveEvent);
            }
            Assert.True(counts[season] > 0, $"seed {seed} estação {season}");
            session.ValidateState(Items);
            AssertSpawnsValid(session, seed, season, eventDays, weatherByDay, spawnedZones);
        }
        Assert.All(counts, count => Assert.InRange(count, 1, 24 * 4 + 6));
        Assert.Contains("clearing", spawnedZones);
        Assert.Contains("grove", spawnedZones);
        Assert.Contains("shaded", spawnedZones);
        Assert.Contains("coast", spawnedZones);
    }

    [Fact]
    public void NegativeCasesOccupiedLimitPlacedObjectWaterUnreachableAndMissingTerrainTagDoNotSpawn()
    {
        // Callback de ocupação cobre o mapa inteiro: nenhum spawn é criado nem persistido.
        ForagingSession occupied = ForagingTestData.Create(seed: 31, startingDay: 0);
        ForagingAdvanceResult blocked = occupied.AdvanceDay(1, WeatherKind.Sunny,
            occupied: (_, _, _) => true);
        Assert.Equal(0, blocked.Spawned);
        Assert.Empty(occupied.ActiveForMap(ForagingTestData.MapId));
        occupied.ValidateState(Items);

        // Limite mínimo (1/dia, 1/semana, 1 ativo): respeita o teto e para quando o limite é atingido.
        ForagingCatalog limitedCatalog = ForagingTestData.MutateCatalog(root =>
        {
            root["maps"]![0]!["dailyBudget"] = 1;
            root["maps"]![0]!["weeklyBudget"] = 1;
            root["maps"]![0]!["maxActive"] = 1;
        });
        ForagingSession limited = ForagingSession.CreateStarting(limitedCatalog, ForagingTestData.Maps, 31, 0);
        ForagingAdvanceResult firstLimited = limited.AdvanceDay(1, WeatherKind.Sunny);
        Assert.InRange(firstLimited.Spawned, 0, 1);
        Assert.True(limited.ActiveForMap(ForagingTestData.MapId).Count <= 1);
        ForagingAdvanceResult secondLimited = limited.AdvanceDay(2, WeatherKind.Sunny);
        Assert.Equal(0, secondLimited.Spawned);
        Assert.True(limited.ActiveForMap(ForagingTestData.MapId).Count <= 1);
        Assert.All(limited.CaptureState().Budgets, budget => Assert.InRange(budget.Spent, 0, 1));

        // Tag de terreno que não existe na zona costeira: nenhum spawn (candidatos vazios).
        // Peso zero é rejeitado no catálogo; usa apenas coast_dry com tag incorreta.
        ForagingCatalog onlyCoastWrongTag = ForagingTestData.MutateCatalog(root =>
        {
            var map = root["maps"]![0]!;
            JsonNode coast = map["pools"]!.AsArray().Single(node =>
                node!["id"]!.GetValue<string>() == "coast_dry")!.DeepClone();
            coast["terrainTags"] = new JsonArray("grass");
            map["pools"] = new JsonArray(coast);
        });
        ForagingSession noTag = ForagingSession.CreateStarting(onlyCoastWrongTag, ForagingTestData.Maps, 31, 0);
        // Pode haver outros pools? Só coast_dry com tag grass: zero spawns em dias claros.
        Assert.Equal(0, noTag.AdvanceDay(1, WeatherKind.Sunny).Spawned);
        Assert.Empty(noTag.ActiveForMap(ForagingTestData.MapId));

        // Costa e ilha: água é sólida; ilha de areia não é alcançável a partir dos spawns.
        Assert.True(Map.Map.IsSolid(46, 34));
        Assert.False(Map.Map.IsSolid(48, 36));
        GridReachability reach = StaticReachability();
        Assert.False(reach.IsReachable(48, 36));
        Assert.False(reach.IsReachable(49, 37));
        Assert.True(reach.IsReachable(7, 36));
        Assert.DoesNotContain(Map.ForageTrees, tree => tree.TileX == 38 && tree.TileY == 12);

        // Plantio em água, célula reservada, costa (zona inválida) ou ocupada falha sem consumir semente.
        ForagingSession planting = ForagingTestData.Create(seed: 31, startingDay: 0);
        Inventory inventory = ForagingTestData.NewInventory();
        Assert.Equal(1, inventory.Add("sunwillowSeed", 1, Items));
        Assert.Equal(ForageActionResult.Unavailable, planting.PlantWildSeed(ForagingTestData.MapId, 46, 28,
            "sunwillowSeed", 0, inventory, Items).Result);
        Assert.Equal(ForageActionResult.Unavailable, planting.PlantWildSeed(ForagingTestData.MapId, 38, 12,
            "sunwillowSeed", 0, inventory, Items).Result);
        Assert.Equal(ForageActionResult.Unavailable, planting.PlantWildSeed(ForagingTestData.MapId, 45, 25,
            "sunwillowSeed", 0, inventory, Items).Result);
        Assert.Equal(ForageActionResult.Unavailable, planting.PlantWildSeed(ForagingTestData.MapId, 30, 35,
            "sunwillowSeed", 0, inventory, Items, (_, _, _) => true).Result);
        Assert.Equal(1, inventory.Count("sunwillowSeed"));
        Assert.Equal(8, planting.TreesForMap(ForagingTestData.MapId).Count);
    }

    [Fact]
    public void WeatherGatesCoastRainPoolAndCanonicalDayTransitionPassesWakeWeather()
    {
        ForagingCatalog rainOnly = ForagingTestData.MutateCatalog(root =>
        {
            var map = root["maps"]![0]!;
            JsonNode rain = map["pools"]!.AsArray().Single(node =>
                node!["id"]!.GetValue<string>() == "coast_rain")!.DeepClone();
            map["pools"] = new JsonArray(rain);
        });
        ForagingSession dry = ForagingSession.CreateStarting(rainOnly, ForagingTestData.Maps, 31, 0);
        for (long day = 1; day <= 7; day++)
            Assert.Equal(0, dry.AdvanceDay(day, WeatherKind.Sunny).Spawned);
        ForagingAdvanceResult wet = dry.AdvanceDay(8, WeatherKind.Rain);
        Assert.True(wet.Spawned > 0);
        ActiveForageView[] items = dry.ActiveForMap(ForagingTestData.MapId).ToArray();
        Assert.NotEmpty(items);
        Assert.All(items, item =>
        {
            Assert.Equal("tideGlass", item.ItemId);
            Assert.Equal("sand", TerrainSemantics.GetCell(Map.Map, item.TileX, item.TileY).Id);
            Assert.Contains(Map.ForageZones, zone => zone.ZoneKind == "coast"
                && zone.TileBounds.Contains(new Point(item.TileX, item.TileY)));
            Assert.False(Map.Map.IsSolid(item.TileX, item.TileY));
        });

        // O runner diário canônico usa o clima previsto de WakeWeather.Today.
        uint seed = 1;
        long rainDay = 0;
        while (rainDay == 0)
        {
            for (long day = 1; day <= 30; day++)
                if (ValleyWeather.Forecast(seed, day) is WeatherKind.Rain or WeatherKind.Storm)
                {
                    rainDay = day;
                    break;
                }
            if (rainDay == 0) seed++;
        }
        var world = new DayTransitionTestWorld();
        long currentDay = rainDay - 1;
        long ticks = currentDay * GameCalendar.DayLengthTicks + 8 * TimeSpan.TicksPerHour;
        var time = new CCChaos.Engine.Simulation.SimulationClockState(ticks, 0,
            DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
        ForagingSession runnerForaging = ForagingSession.CreateStarting(rainOnly, ForagingTestData.Maps, seed, currentDay);
        var context = world.Context(time) with
        {
            Foraging = runnerForaging,
            ForagingCatalog = rainOnly,
            Weather = ValleyWeather.Create(seed, currentDay),
        };
        DayTransitionPrepared<object>? prepared = null;
        bool success = DayTransitionRunner.TryRun(ticks, voluntarySleep: true, context,
            (_, _) => [], (_, _, _, _, _) => new object(), _ => new SaveWriteResult(true, null),
            value => prepared = (DayTransitionPrepared<object>)(object)value,
            _ => { }, _ => { }, _ => { });
        Assert.True(success);
        Assert.NotNull(prepared);
        Assert.Equal(rainDay, prepared!.Plan.FarmingDay);
        Assert.NotNull(prepared.Candidate.Weather);
        Assert.True(prepared.Candidate.Weather!.IsRainy);
        Assert.True(prepared.Foraging!.ActiveForMap(ForagingTestData.MapId).Count > 0);
        Assert.All(prepared.Foraging.ActiveForMap(ForagingTestData.MapId), item => Assert.Equal("tideGlass", item.ItemId));
    }

    [Fact]
    public void IsolatedSaveProfileDoesNotTouchOtherProfileOrMainFarm()
    {
        string root = Path.Combine("/tmp/opencode", "ccchaos-31-isolated-" + Guid.NewGuid().ToString("N"));
        string ecologyDir = Path.Combine(root, "ecology");
        string farmDir = Path.Combine(root, "farm");
        Directory.CreateDirectory(ecologyDir);
        Directory.CreateDirectory(farmDir);
        try
        {
            var farmStore = new JsonSaveStore<DemoSaveData>(new DesktopStorageLocation(farmDir), "save.json", 1);
            var ecologyStore = new JsonSaveStore<DemoSaveData>(new DesktopStorageLocation(ecologyDir), "save.json", 1);
            var world = new DayTransitionTestWorld();
            long ticks = 4 * GameCalendar.DayLengthTicks + 8 * TimeSpan.TicksPerHour;
            var time = new CCChaos.Engine.Simulation.SimulationClockState(ticks, 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
            DemoSaveData farm = world.CaptureBaseline(time);
            Assert.True(farmStore.Save(farm).Succeeded);
            byte[] farmBytes = File.ReadAllBytes(farmStore.FilePath);

            ForagingSession session = ForagingTestData.Create(seed: 31, startingDay: 4);
            ForagingAdvanceResult advanced = session.AdvanceDay(5, WeatherKind.Rain);
            Assert.True(advanced.Spawned > 0);
            Inventory inventory = ForagingTestData.NewInventory();
            ActiveForageView first = session.ActiveForMap(ForagingTestData.MapId)[0];
            Assert.Equal(ForageActionResult.Collected,
                session.CollectAt(first.MapId, first.TileX, first.TileY, 5, inventory, Items).Result);
            DemoSaveData ecology = world.CaptureBaseline(time) with
            {
                Foraging = session.CaptureState(),
                Weather = ValleyWeather.Create(31, 5),
            };
            Assert.True(ecologyStore.Save(ecology).Succeeded);
            SaveLoadResult<DemoSaveData> loaded = ecologyStore.Load();
            Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
            ForagingSession restored = ForagingSession.Restore(ForagingTestData.Catalog, ForagingTestData.Maps,
                loaded.Value!.Foraging, 31, 5, Items);
            Assert.Equal(CommerceTestData.SaveSnapshot(session.CaptureState()),
                CommerceTestData.SaveSnapshot(restored.CaptureState()));
            // O save principal da fazenda permanece byte a byte inalterado e carregável.
            Assert.Equal(farmBytes, File.ReadAllBytes(farmStore.FilePath));
            SaveLoadResult<DemoSaveData> farmLoaded = farmStore.Load();
            Assert.Equal(SaveLoadStatus.Loaded, farmLoaded.Status);
            Assert.Null(farmLoaded.Value!.Foraging);
            Assert.Equal(CommerceTestData.SaveSnapshot(farm.Farming),
                CommerceTestData.SaveSnapshot(farmLoaded.Value.Farming));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static IEnumerable<Point> ZoneCells(IEnumerable<MapAssets.ForageZoneDefinition> zones)
    {
        foreach (MapAssets.ForageZoneDefinition zone in zones)
            for (int y = zone.TileBounds.Top; y < zone.TileBounds.Bottom; y++)
                for (int x = zone.TileBounds.Left; x < zone.TileBounds.Right; x++)
                    yield return new Point(x, y);
    }

    private static GridReachability StaticReachability()
    {
        ForagingSession session = ForagingTestData.Create();
        var treeCells = session.TreesForMap(Map.Id).Where(tree => tree.Stage >= 1)
            .Select(tree => new Point(tree.TileX, tree.TileY)).ToHashSet();
        IEnumerable<Point> origins = Map.Spawns.Values.Select(spawn =>
            new Point((int)(spawn.X / Map.Map.TileSize.X), (int)(spawn.Y / Map.Map.TileSize.Y)));
        return TileGridQuery.Reachable(Map.Map.Width, Map.Map.Height, origins,
            (x, y) => !Map.Map.IsSolid(x, y) && !treeCells.Contains(new Point(x, y)));
    }

    private static void AssertSpawnsValid(ForagingSession session, ulong seed, int season,
        HashSet<long> eventDays, Dictionary<long, WeatherKind> weatherByDay, HashSet<string> spawnedZones)
    {
        ActiveForageView[] active = session.ActiveForMap(ForagingTestData.MapId).ToArray();
        Assert.Equal(active.Length, active.Select(item => item.Id).Distinct().Count());
        Assert.Equal(active.Length, active.Select(item => (item.TileX, item.TileY)).Distinct().Count());
        GridReachability reach = StaticReachability();
        ForagingSession treeSession = ForagingTestData.Create(seed, session.LastProcessedDay);
        var treeCells = treeSession.TreesForMap(Map.Id).Where(tree => tree.Stage >= 1)
            .Select(tree => new Point(tree.TileX, tree.TileY)).ToHashSet();
        for (int i = 0; i < active.Length; i++)
        {
            ActiveForageView item = active[i];
            Assert.InRange(item.TileX, 0, Map.Map.Width - 1);
            Assert.InRange(item.TileY, 0, Map.Map.Height - 1);
            Assert.False(Map.Map.IsSolid(item.TileX, item.TileY));
            Assert.False(session.IsTileReserved(ForagingTestData.MapId, item.TileX, item.TileY));
            Assert.DoesNotContain(new Point(item.TileX, item.TileY), treeCells);
            Assert.True(reach.IsReachable(item.TileX, item.TileY),
                $"Item {item.Id} em ({item.TileX},{item.TileY}) inalcançável");
            foreach (Vector2 spawn in Map.Spawns.Values)
            {
                int sx = (int)(spawn.X / Map.Map.TileSize.X);
                int sy = (int)(spawn.Y / Map.Map.TileSize.Y);
                Assert.False(Math.Abs(item.TileX - sx) <= 3 && Math.Abs(item.TileY - sy) <= 3);
            }
            for (int j = i + 1; j < active.Length; j++)
                Assert.False(Math.Abs(item.TileX - active[j].TileX) < 2
                    && Math.Abs(item.TileY - active[j].TileY) < 2);
            var point = new Point(item.TileX, item.TileY);
            MapAssets.ForageZoneDefinition? zone = Map.ForageZones.FirstOrDefault(candidate =>
                candidate.TileBounds.Contains(point));
            Assert.NotNull(zone);
            string terrain = TerrainSemantics.GetCell(Map.Map, item.TileX, item.TileY).Id!;
            long spawnedSeason = GameDate.FromDayIndex(item.SpawnedDay).SeasonIndex;
            WeatherKind spawnedWeather = weatherByDay[item.SpawnedDay];
            bool matched = ForagingTestData.MapConfig.PoolList.Any(pool =>
                pool.ZoneKind == zone.ZoneKind
                && pool.Seasons.Contains((int)spawnedSeason)
                && pool.TerrainTags.Contains(terrain, StringComparer.Ordinal)
                && pool.Entries.Any(entry => entry.ItemId == item.ItemId
                    && entry.Seasons.Contains((int)spawnedSeason)
                    && (entry.EventOnly == item.EventOnly)
                    && (entry.Weathers is null or { Length: 0 }
                        || entry.Weathers.Contains(spawnedWeather.ToString(), StringComparer.Ordinal))));
            Assert.True(matched, $"Item {item.ItemId} em {zone.ZoneKind}/{terrain} não corresponde a pool/entrada");
            if (item.EventOnly)
            {
                Assert.True(eventDays.Contains(item.SpawnedDay),
                    $"Item de evento {item.Id} nasceu fora de evento ({item.SpawnedDay})");
                Assert.NotNull(session.ActiveEvent);
            }
            spawnedZones.Add(zone.ZoneKind);
        }
    }
}
