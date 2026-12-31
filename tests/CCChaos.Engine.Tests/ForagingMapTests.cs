using System.Text.Json.Nodes;
using CCChaos.Engine.Collision;
using CCChaos.Engine.Maps;
using CCChaos.Engine.Persistence;
using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;
using CCChaos.Game.Foraging;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>§10.6 — os sete mapas ecológicos reais, tags semânticas, zonas, negativos e perfil isolado.</summary>
public sealed class ForagingMapTests
{
    private static readonly ItemCatalog Items = ForagingTestData.Items;

    [Fact]
    public void EcologyMapsHaveExpectedZonesAuthoredSourcesAndEligibleAndIneligibleTiles()
    {
        (string MapId, string[] Zones, int Trees, int Bushes)[] expected =
        [
            (ForagingTestData.MeadowMapId, ["clearing"], 0, 0),
            (ForagingTestData.GroveMapId, ["grove"], 12, 0),
            (ForagingTestData.NurseryMapId, ["grove", "planting"], 4, 0),
            (ForagingTestData.ShadedMapId, ["shaded"], 6, 0),
            (ForagingTestData.BrambleMapId, ["bushes"], 0, 6),
            (ForagingTestData.BeachMapId, ["coast"], 0, 0),
            (ForagingTestData.AmberMapId, ["event"], 0, 0),
        ];
        foreach ((string mapId, string[] kinds, int treeCount, int bushCount) in expected)
        {
            MapAssets.Definition map = ForagingTestData.Map(mapId);
            Assert.Equal(kinds.OrderBy(kind => kind, StringComparer.Ordinal),
                map.ForageZones.Select(zone => zone.ZoneKind).OrderBy(kind => kind, StringComparer.Ordinal));
            Assert.Equal(treeCount, map.ForageTrees.Count);
            Assert.Equal(bushCount, map.ForageBushes.Count);
            Assert.All(map.ForageBushes, bush =>
            {
                var cell = new Point(bush.TileX, bush.TileY);
                Assert.Contains(map.ForageZones, zone => zone.ZoneKind == "bushes" && zone.TileBounds.Contains(cell));
                Assert.False(map.Map.IsSolid(bush.TileX, bush.TileY));
            });
            Assert.All(map.ForageTrees, tree =>
            {
                var cell = new Point(tree.TileX, tree.TileY);
                MapAssets.ForageZoneDefinition zone = Assert.Single(map.ForageZones,
                    candidate => candidate.TileBounds.Contains(cell));
                Assert.False(map.Map.IsSolid(tree.TileX, tree.TileY));
                Assert.Contains(zone.ZoneKind, ForagingTestData.Catalog.GetTree(tree.SpeciesId).ValidZoneKinds);
            });

            ForageMapDefinition config = ForagingTestData.MapConfigFor(mapId);
            foreach (string zoneKind in kinds.Where(kind => kind != "planting"
                && config.PoolList.Any(pool => pool.ZoneKind == kind)))
            {
                string[] tags = config.PoolList.Where(pool => pool.ZoneKind == zoneKind)
                    .SelectMany(pool => pool.TerrainTags).Distinct().ToArray();
                int eligible = 0, ineligible = 0;
                foreach (Point cell in ZoneCells(map.ForageZones.Where(zone => zone.ZoneKind == zoneKind)))
                {
                    string? terrain = TerrainSemantics.GetCell(map.Map, cell.X, cell.Y).Id;
                    bool isEligible = !map.Map.IsSolid(cell.X, cell.Y) && terrain is not null
                        && tags.Contains(terrain, StringComparer.Ordinal);
                    if (isEligible) eligible++; else ineligible++;
                }
                Assert.True(eligible > 0, $"{mapId}/{zoneKind} sem tiles elegíveis");
                Assert.True(ineligible > 0, $"{mapId}/{zoneKind} sem tiles inelegíveis");
            }
        }

        MapAssets.Definition nursery = ForagingTestData.Map(ForagingTestData.NurseryMapId);
        Point[] nurseryTrees = nursery.ForageTrees.Select(tree => new Point(tree.TileX, tree.TileY)).ToArray();
        int soil = 0, nonSoil = 0, plantingEligible = 0, plantingIneligible = 0;
        foreach (Point cell in ZoneCells(nursery.ForageZones.Where(zone => zone.ZoneKind == "planting")))
        {
            bool isSoil = TerrainSemantics.GetCell(nursery.Map, cell.X, cell.Y).Id == "soil";
            if (isSoil) soil++; else nonSoil++;
            bool nearTree = nurseryTrees.Any(tree => Math.Abs(tree.X - cell.X) <= 1 && Math.Abs(tree.Y - cell.Y) <= 1);
            if (isSoil && !nursery.Map.IsSolid(cell.X, cell.Y) && !nearTree) plantingEligible++;
            else plantingIneligible++;
        }
        Assert.True(soil > 0);
        Assert.Equal(0, nonSoil);
        Assert.True(plantingEligible > 0);
        Assert.True(plantingIneligible > 0, "zona de plantio precisa de células inelegíveis (competição 3x3)");

        ForagingSession session = ForagingTestData.Create();
        foreach (string mapId in ForagingTestData.EcologyMapIds)
        {
            MapAssets.Definition map = ForagingTestData.Map(mapId);
            Assert.Equal(map.ForageTrees.Count, session.TreesForMap(mapId).Count);
            Assert.Equal(map.ForageBushes.Count, session.BushesForMap(mapId, 10).Count);
            foreach (MapAssets.PropPlacement prop in map.Props)
            {
                int tileX = (int)(prop.Position.X / map.Map.TileSize.X);
                int tileY = (int)(prop.Position.Y / map.Map.TileSize.Y);
                Assert.True(session.IsTileReserved(mapId, tileX, tileY), $"{mapId} prop {prop.Id} não reservado");
            }
            Assert.True(map.Spawns.ContainsKey("start"));
        }

        string contentRoot = FarmingTestData.ProductionContentRoot();
        byte[][] seasonalSheets = Enumerable.Range(0, 4).Select(season =>
            File.ReadAllBytes(Path.Combine(contentRoot, "Content", "Tilesheets",
                season == 0 ? "EcologyTerrain.png" : $"EcologyTerrainSeason{season}.png"))).ToArray();
        Assert.All(seasonalSheets, bytes => Assert.True(bytes.Length > 100));
        for (int season = 1; season < 4; season++)
            Assert.False(seasonalSheets[0].SequenceEqual(seasonalSheets[season]));
    }

    [Fact]
    public void FarmSouthTrailLeadsToMeadowHubAndHubLinksAllSatelliteMaps()
    {
        MapAssets.Definition farm = ForagingTestData.Map("farm");
        MapAssets.Definition meadow = ForagingTestData.Map(ForagingTestData.MeadowMapId);
        MapAssets.Transition exit = Assert.Single(farm.Transitions,
            transition => transition.TargetMap == ForagingTestData.MeadowMapId);
        Assert.Equal("toEcologyMeadow", exit.Region.Name);
        Assert.Equal("fromFarm", exit.TargetSpawn);
        Assert.False(exit.RequiresInteraction);
        Assert.Equal(new Vector2(60 * 16, 74 * 16), exit.Region.Position);
        Assert.Equal(new Vector2(32, 16), exit.Region.Size);
        Assert.Equal(new Vector2(60 * 16, 72 * 16), farm.GetSpawn("fromEcologyMeadow"));

        for (int row = 59; row <= 74; row++)
        for (int column = 60; column <= 61; column++)
        {
            Assert.Equal("dirtPath", TerrainSemantics.GetCell(farm.Map, column, row).Id);
            Assert.False(farm.Map.IsSolid(column, row));
        }
        var arrival = farm.GetSpawn("fromEcologyMeadow");
        Assert.False(exit.Region.Intersects(arrival, new Vector2(16, 16)));
        MapAssets.PropPlacement sign = Assert.Single(farm.Props, prop => prop.Id == "sign.ecologyTrail");
        Assert.Equal(new Vector2(59 * 16, 73 * 16), sign.Position);
        Assert.True(farm.Map.IsSolid(59, 73));

        // O prado é o hub: retorna à fazenda e possui portais interativos para os seis satélites.
        MapAssets.Transition toFarm = Assert.Single(meadow.Transitions,
            transition => transition.TargetMap == "farm");
        Assert.Equal("toFarm", toFarm.Region.Name);
        Assert.Equal("fromEcologyMeadow", toFarm.TargetSpawn);
        Assert.True(toFarm.RequiresInteraction);
        Assert.True(meadow.Spawns.ContainsKey("fromFarm"));
        (string MapId, string Portal, string ReturnSpawn)[] satellites =
        [
            (ForagingTestData.GroveMapId, "toGrove", "fromGrove"),
            (ForagingTestData.NurseryMapId, "toNursery", "fromNursery"),
            (ForagingTestData.ShadedMapId, "toShaded", "fromShaded"),
            (ForagingTestData.BrambleMapId, "toBramble", "fromBramble"),
            (ForagingTestData.BeachMapId, "toBeach", "fromBeach"),
            (ForagingTestData.AmberMapId, "toAmberGlade", "fromAmberGlade"),
        ];
        Assert.Equal(7, meadow.Transitions.Count);
        foreach ((string mapId, string portal, string returnSpawn) in satellites)
        {
            MapAssets.Transition outward = Assert.Single(meadow.Transitions,
                transition => transition.TargetMap == mapId);
            Assert.Equal(portal, outward.Region.Name);
            Assert.Equal("fromMeadow", outward.TargetSpawn);
            Assert.True(outward.RequiresInteraction);
            Assert.True(meadow.Spawns.ContainsKey(returnSpawn));

            MapAssets.Definition satellite = ForagingTestData.Map(mapId);
            MapAssets.Transition back = Assert.Single(satellite.Transitions);
            Assert.Equal("toMeadow", back.Region.Name);
            Assert.Equal(ForagingTestData.MeadowMapId, back.TargetMap);
            Assert.Equal(returnSpawn, back.TargetSpawn);
            Assert.True(back.RequiresInteraction);
            Assert.True(satellite.Spawns.ContainsKey("fromMeadow"));
            Assert.True(satellite.Spawns.ContainsKey("start"));
        }
    }

    [Fact]
    public void EcologySignsHaveDialoguesAndCollisionCoversRootedTreesAndBushes()
    {
        ForagingSession session = ForagingTestData.Create();
        (string MapId, string SignId)[] signs =
        [
            (ForagingTestData.MeadowMapId, "sign.meadow"),
            (ForagingTestData.GroveMapId, "sign.grove"),
            (ForagingTestData.NurseryMapId, "sign.nursery"),
            (ForagingTestData.ShadedMapId, "sign.shaded"),
            (ForagingTestData.BrambleMapId, "sign.bramble"),
            (ForagingTestData.BeachMapId, "sign.beach"),
            (ForagingTestData.AmberMapId, "sign.amber"),
            ("farm", "sign.ecologyTrail"),
        ];
        string contentRoot = FarmingTestData.ProductionContentRoot();
        var dialogueIds = JsonNode.Parse(File.ReadAllText(Path.Combine(contentRoot,
            "Content", "Localization", "dialogue.json")))!["dialogues"]!.AsArray()
            .Select(dialogue => dialogue!["id"]!.GetValue<string>())
            .ToHashSet(StringComparer.Ordinal);
        foreach ((string mapId, string signId) in signs)
        {
            MapAssets.Definition map = ForagingTestData.Map(mapId);
            MapAssets.PropPlacement sign = Assert.Single(map.Props, prop => prop.Id == signId);
            Assert.Equal(signId, sign.DialogueId);
            Assert.Contains(sign.DialogueId!, dialogueIds);
            int tileX = (int)(sign.Position.X / map.Map.TileSize.X);
            int tileY = (int)(sign.Position.Y / map.Map.TileSize.Y);
            Assert.Equal(sign, map.FindPropAt(new Point(tileX, tileY)));
        }

        foreach (string mapId in ForagingTestData.EcologyMapIds)
        {
            MapAssets.Definition map = ForagingTestData.Map(mapId);
            WildTreeView[] trees = session.TreesForMap(mapId).ToArray();
            ForageBushView[] bushes = session.BushesForMap(mapId, 10).ToArray();
            HashSet<Point> cells = DemoScene.ForagingCollisionCells(trees, bushes);
            int rootedTrees = trees.Count(tree => tree.Stage >= 1);
            Assert.Equal(rootedTrees + bushes.Length, cells.Count);
            foreach (WildTreeView tree in trees.Where(tree => tree.Stage == 0))
                Assert.DoesNotContain(new Point(tree.TileX, tree.TileY), cells);
            foreach (ForageBushView bush in bushes)
                Assert.Contains(new Point(bush.TileX, bush.TileY), cells);

            var grid = new DynamicObstacleGrid(map.Map);
            foreach (Point cell in cells) grid.AddObstacle(cell.X, cell.Y);
            foreach (Point cell in cells) Assert.True(grid.IsSolid(cell.X, cell.Y));
        }

        HashSet<Point> brambleCells = DemoScene.ForagingCollisionCells(
            session.TreesForMap(ForagingTestData.BrambleMapId),
            session.BushesForMap(ForagingTestData.BrambleMapId, 10));
        Assert.Equal(new HashSet<Point>
        {
            new(8, 10), new(14, 20), new(24, 10),
            new(30, 20), new(34, 9), new(20, 23),
        }, brambleCells);
        HashSet<Point> groveCells = DemoScene.ForagingCollisionCells(
            session.TreesForMap(ForagingTestData.GroveMapId),
            session.BushesForMap(ForagingTestData.GroveMapId, 10));
        Assert.Equal(10, groveCells.Count);
        Assert.Contains(new Point(8, 8), groveCells);
        Assert.Contains(new Point(36, 8), groveCells);
        Assert.DoesNotContain(new Point(15, 13), groveCells);
        Assert.DoesNotContain(new Point(22, 21), groveCells);
    }

    [Theory]
    [InlineData(31)]
    [InlineData(77)]
    public void SpawnsAcrossSeasonsAreReachableOnEligibleTerrainAndNeverReservedOrOccupied(ulong seed)
    {
        long[] seasonCounts = new long[4];
        var spawnedZonesByMap = ForagingTestData.EcologyMapIds.ToDictionary(id => id, _ => new HashSet<string>(), StringComparer.Ordinal);
        bool anyEventSpawn = false;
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
                seasonCounts[season] += result.Spawned;
                if (result.EventEnded) Assert.Null(session.ActiveEvent);
            }
            Assert.True(seasonCounts[season] > 0, $"seed {seed} estação {season}");
            session.ValidateState(Items);
            foreach (string mapId in ForagingTestData.EcologyMapIds)
            {
                ForagingBudgetSaveData budget = Assert.Single(session.CaptureState().Budgets,
                    entry => entry.MapId == mapId);
                ForageMapDefinition mapConfig = ForagingTestData.MapConfigFor(mapId);
                Assert.InRange(budget.Spent, 0, mapConfig.WeeklyBudget);
                Assert.True(session.ActiveForMap(mapId).Count <= mapConfig.MaxActive);
                bool hadEvent = AssertSpawnsValid(session, mapId, season, seed, eventDays, weatherByDay,
                    spawnedZonesByMap[mapId]);
                anyEventSpawn |= hadEvent;
            }
        }
        // Soma dos orçamentos diários dos sete mapas = 6+4+2+4+3+5+3 = 27.
        Assert.All(seasonCounts, count => Assert.InRange(count, 1, 27 * 28));
        Assert.Contains("clearing", spawnedZonesByMap[ForagingTestData.MeadowMapId]);
        Assert.Contains("grove", spawnedZonesByMap[ForagingTestData.GroveMapId]);
        Assert.Contains("grove", spawnedZonesByMap[ForagingTestData.NurseryMapId]);
        Assert.Contains("shaded", spawnedZonesByMap[ForagingTestData.ShadedMapId]);
        Assert.Contains("bushes", spawnedZonesByMap[ForagingTestData.BrambleMapId]);
        Assert.Contains("coast", spawnedZonesByMap[ForagingTestData.BeachMapId]);
        if (anyEventSpawn)
            Assert.Contains("event", spawnedZonesByMap[ForagingTestData.AmberMapId]);
    }

    [Fact]
    public void NegativeCasesOccupiedLimitPlacedObjectWaterUnreachableAndMissingTerrainTagDoNotSpawn()
    {
        ForagingSession occupied = ForagingTestData.Create(seed: 31, startingDay: 0);
        ForagingAdvanceResult blocked = occupied.AdvanceDay(1, WeatherKind.Sunny,
            occupied: (_, _, _) => true);
        Assert.Equal(0, blocked.Spawned);
        Assert.All(ForagingTestData.EcologyMapIds, mapId => Assert.Empty(occupied.ActiveForMap(mapId)));
        occupied.ValidateState(Items);

        // Limite mínimo (1/dia, 1/semana, 1 ativo) no mapa isolado do prado.
        ForagingCatalog limitedCatalog = ForagingTestData.MutateCatalog(root =>
        {
            JsonNode meadow = root["maps"]!.AsArray().Single(node =>
                node!["mapId"]!.GetValue<string>() == ForagingTestData.MeadowMapId)!;
            meadow["dailyBudget"] = 1;
            meadow["weeklyBudget"] = 1;
            meadow["maxActive"] = 1;
            root["maps"] = new JsonArray(meadow.DeepClone());
        });
        ForagingSession limited = ForagingSession.CreateStarting(limitedCatalog, ForagingTestData.Maps, 31, 0);
        ForagingAdvanceResult firstLimited = limited.AdvanceDay(1, WeatherKind.Sunny);
        Assert.InRange(firstLimited.Spawned, 0, 1);
        Assert.True(limited.ActiveForMap(ForagingTestData.MeadowMapId).Count <= 1);
        ForagingAdvanceResult secondLimited = limited.AdvanceDay(2, WeatherKind.Sunny);
        Assert.Equal(0, secondLimited.Spawned);
        Assert.True(limited.ActiveForMap(ForagingTestData.MeadowMapId).Count <= 1);
        ForagingBudgetSaveData limitedBudget = Assert.Single(limited.CaptureState().Budgets);
        Assert.Equal(ForagingTestData.MeadowMapId, limitedBudget.MapId);
        Assert.InRange(limitedBudget.Spent, 0, 1);

        // Costa com tag incorreta e sem pool de chuva: nenhum spawn em dia claro.
        ForagingCatalog onlyCoastWrongTag = ForagingTestData.MutateCatalog(root =>
        {
            JsonNode beach = root["maps"]!.AsArray().Single(node =>
                node!["mapId"]!.GetValue<string>() == ForagingTestData.BeachMapId)!;
            JsonNode coast = beach["pools"]!.AsArray().Single(node =>
                node!["id"]!.GetValue<string>() == "coast_dry")!.DeepClone();
            coast["terrainTags"] = new JsonArray("grass");
            beach["pools"] = new JsonArray(coast);
            root["maps"] = new JsonArray(beach.DeepClone());
        });
        ForagingSession noTag = ForagingSession.CreateStarting(onlyCoastWrongTag, ForagingTestData.Maps, 31, 0);
        Assert.Equal(0, noTag.AdvanceDay(1, WeatherKind.Sunny).Spawned);
        Assert.Empty(noTag.ActiveForMap(ForagingTestData.BeachMapId));

        // Costa e ilha: água é sólida; ilha de areia não é alcançável a partir dos spawns.
        MapAssets.Definition beach = ForagingTestData.Map(ForagingTestData.BeachMapId);
        int waterCount = 0;
        for (int y = 0; y < beach.Map.Height; y++)
        for (int x = 0; x < beach.Map.Width; x++)
            if (TerrainSemantics.GetCell(beach.Map, x, y).Id == "water")
            {
                waterCount++;
                Assert.True(beach.Map.IsSolid(x, y));
            }
        Assert.True(waterCount > 0);
        GridReachability beachReach = StaticReachability(beach, ForagingTestData.Create());
        int reachableSand = 0, unreachableSand = 0;
        for (int y = 0; y < beach.Map.Height; y++)
        for (int x = 0; x < beach.Map.Width; x++)
        {
            if (TerrainSemantics.GetCell(beach.Map, x, y).Id != "sand" || beach.Map.IsSolid(x, y)) continue;
            if (beachReach.IsReachable(x, y)) reachableSand++; else unreachableSand++;
        }
        Assert.True(reachableSand > 0);
        Assert.True(unreachableSand > 0, "a ilha de areia deve permanecer inalcançável");

        // Plantio no viveiro: água, placa reservada, zona inválida e ocupação falham sem consumir semente.
        MapAssets.Definition nursery = ForagingTestData.Map(ForagingTestData.NurseryMapId);
        ForagingSession planting = ForagingTestData.Create(seed: 31, startingDay: 0);
        Inventory inventory = ForagingTestData.NewInventory();
        Assert.Equal(1, inventory.Add("sunwillowSeed", 1, Items));
        Point water = FindCell(nursery.Map, "water");
        Assert.Equal(ForageActionResult.Unavailable, planting.PlantWildSeed(
            ForagingTestData.NurseryMapId, water.X, water.Y, "sunwillowSeed", 0, inventory, Items).Result);
        MapAssets.PropPlacement nurserySign = Assert.Single(nursery.Props);
        Point signTile = new((int)(nurserySign.Position.X / 16), (int)(nurserySign.Position.Y / 16));
        Assert.Equal(ForageActionResult.Unavailable, planting.PlantWildSeed(
            ForagingTestData.NurseryMapId, signTile.X, signTile.Y, "sunwillowSeed", 0, inventory, Items).Result);
        Point shore = FindCell(nursery.Map, "sand");
        Assert.Equal(ForageActionResult.Unavailable, planting.PlantWildSeed(
            ForagingTestData.NurseryMapId, shore.X, shore.Y, "sunwillowSeed", 0, inventory, Items).Result);
        Point free = ForagingTestData.FreePlantingTile(planting);
        Assert.Equal(ForageActionResult.Unavailable, planting.PlantWildSeed(
            ForagingTestData.NurseryMapId, free.X, free.Y, "sunwillowSeed", 0, inventory, Items,
            (_, _, _) => true).Result);
        Assert.Equal(1, inventory.Count("sunwillowSeed"));
        Assert.Equal(4, planting.TreesForMap(ForagingTestData.NurseryMapId).Count);
    }

    [Fact]
    public void WeatherGatesBeachRainPoolAndCanonicalDayTransitionPassesWakeWeather()
    {
        ForagingCatalog rainOnly = ForagingTestData.MutateCatalog(root =>
        {
            JsonNode beach = root["maps"]!.AsArray().Single(node =>
                node!["mapId"]!.GetValue<string>() == ForagingTestData.BeachMapId)!;
            JsonNode rain = beach["pools"]!.AsArray().Single(node =>
                node!["id"]!.GetValue<string>() == "coast_rain")!.DeepClone();
            beach["pools"] = new JsonArray(rain);
            root["maps"] = new JsonArray(beach.DeepClone());
        });
        ForagingSession dry = ForagingSession.CreateStarting(rainOnly, ForagingTestData.Maps, 31, 0);
        for (long day = 1; day <= 7; day++)
            Assert.Equal(0, dry.AdvanceDay(day, WeatherKind.Sunny).Spawned);
        ForagingAdvanceResult wet = dry.AdvanceDay(8, WeatherKind.Rain);
        Assert.True(wet.Spawned > 0);
        MapAssets.Definition beach = ForagingTestData.Map(ForagingTestData.BeachMapId);
        ActiveForageView[] items = dry.ActiveForMap(ForagingTestData.BeachMapId).ToArray();
        Assert.NotEmpty(items);
        Assert.All(items, item =>
        {
            Assert.Equal("tideGlass", item.ItemId);
            Assert.Equal("sand", TerrainSemantics.GetCell(beach.Map, item.TileX, item.TileY).Id);
            Assert.Contains(beach.ForageZones, zone => zone.ZoneKind == "coast"
                && zone.TileBounds.Contains(new Point(item.TileX, item.TileY)));
            Assert.False(beach.Map.IsSolid(item.TileX, item.TileY));
        });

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
        Assert.True(prepared.Foraging!.ActiveForMap(ForagingTestData.BeachMapId).Count > 0);
        Assert.All(prepared.Foraging.ActiveForMap(ForagingTestData.BeachMapId),
            item => Assert.Equal("tideGlass", item.ItemId));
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
            ActiveForageView first = session.ActiveForMap(ForagingTestData.BeachMapId)[0];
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

    private static GridReachability StaticReachability(MapAssets.Definition map, ForagingSession session)
    {
        var treeCells = session.TreesForMap(map.Id).Where(tree => tree.Stage >= 1)
            .Select(tree => new Point(tree.TileX, tree.TileY)).ToHashSet();
        IEnumerable<Point> origins = map.Spawns.Values.Select(spawn =>
            new Point((int)(spawn.X / map.Map.TileSize.X), (int)(spawn.Y / map.Map.TileSize.Y)));
        return TileGridQuery.Reachable(map.Map.Width, map.Map.Height, origins,
            (x, y) => !map.Map.IsSolid(x, y) && !treeCells.Contains(new Point(x, y)));
    }

    private static bool AssertSpawnsValid(ForagingSession session, string mapId, int season, ulong seed,
        HashSet<long> eventDays, Dictionary<long, WeatherKind> weatherByDay, HashSet<string> spawnedZones)
    {
        MapAssets.Definition map = ForagingTestData.Map(mapId);
        ForageMapDefinition config = ForagingTestData.MapConfigFor(mapId);
        ActiveForageView[] active = session.ActiveForMap(mapId).ToArray();
        Assert.Equal(active.Length, active.Select(item => item.Id).Distinct().Count());
        Assert.Equal(active.Length, active.Select(item => (item.TileX, item.TileY)).Distinct().Count());
        GridReachability reach = StaticReachability(map, session);
        var treeCells = session.TreesForMap(mapId).Where(tree => tree.Stage >= 1)
            .Select(tree => new Point(tree.TileX, tree.TileY)).ToHashSet();
        bool hadEvent = false;
        for (int i = 0; i < active.Length; i++)
        {
            ActiveForageView item = active[i];
            Assert.InRange(item.TileX, 0, map.Map.Width - 1);
            Assert.InRange(item.TileY, 0, map.Map.Height - 1);
            Assert.False(map.Map.IsSolid(item.TileX, item.TileY));
            Assert.False(session.IsTileReserved(mapId, item.TileX, item.TileY));
            Assert.DoesNotContain(new Point(item.TileX, item.TileY), treeCells);
            Assert.True(reach.IsReachable(item.TileX, item.TileY),
                $"Item {item.Id} em {mapId} ({item.TileX},{item.TileY}) inalcançável");
            foreach (Vector2 spawn in map.Spawns.Values)
            {
                int sx = (int)(spawn.X / map.Map.TileSize.X);
                int sy = (int)(spawn.Y / map.Map.TileSize.Y);
                Assert.False(Math.Abs(item.TileX - sx) <= 3 && Math.Abs(item.TileY - sy) <= 3);
            }
            for (int j = i + 1; j < active.Length; j++)
                Assert.False(Math.Abs(item.TileX - active[j].TileX) < 2
                    && Math.Abs(item.TileY - active[j].TileY) < 2);
            var point = new Point(item.TileX, item.TileY);
            MapAssets.ForageZoneDefinition? zone = map.ForageZones.FirstOrDefault(candidate =>
                candidate.TileBounds.Contains(point));
            Assert.NotNull(zone);
            string terrain = TerrainSemantics.GetCell(map.Map, item.TileX, item.TileY).Id!;
            long spawnedSeason = GameDate.FromDayIndex(item.SpawnedDay).SeasonIndex;
            WeatherKind spawnedWeather = weatherByDay[item.SpawnedDay];
            bool matched = config.PoolList.Any(pool =>
                pool.ZoneKind == zone.ZoneKind
                && pool.Seasons.Contains((int)spawnedSeason)
                && pool.TerrainTags.Contains(terrain, StringComparer.Ordinal)
                && pool.Entries.Any(entry => entry.ItemId == item.ItemId
                    && entry.Seasons.Contains((int)spawnedSeason)
                    && (entry.EventOnly == item.EventOnly)
                    && (entry.Weathers is null or { Length: 0 }
                        || entry.Weathers.Contains(spawnedWeather.ToString(), StringComparer.Ordinal))));
            Assert.True(matched, $"{mapId}: item {item.ItemId} em {zone.ZoneKind}/{terrain} não corresponde a pool/entrada");
            if (item.EventOnly)
            {
                hadEvent = true;
                Assert.True(eventDays.Contains(item.SpawnedDay),
                    $"Item de evento {item.Id} nasceu fora de evento ({item.SpawnedDay})");
                Assert.NotNull(session.ActiveEvent);
            }
            spawnedZones.Add(zone.ZoneKind);
        }
        return hadEvent;
    }

    private static Point FindCell(TileMap map, string terrainId)
    {
        for (int y = 0; y < map.Height; y++)
        for (int x = 0; x < map.Width; x++)
            if (TerrainSemantics.GetCell(map, x, y).Id == terrainId)
                return new Point(x, y);
        throw new InvalidOperationException($"Terreno '{terrainId}' não encontrado no mapa.");
    }
}
