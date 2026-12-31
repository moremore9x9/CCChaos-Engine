using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;
using CCChaos.Game.Foraging;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>§10.3 — plantio, crescimento, inverno, competição, musgo, sementes e corte de árvores silvestres.</summary>
public sealed class ForagingTreeTests
{
    [Fact]
    public void PlantWildSeedValidatesSelectionBoundsOccupancyTerrainZoneAndCallback()
    {
        const string mapId = ForagingTestData.NurseryMapId;
        ForagingSession session = ForagingTestData.Create();
        Inventory inventory = ForagingTestData.NewInventory();
        Assert.Equal(3, inventory.Add("sunwillowSeed", 3, ForagingTestData.Items));
        MapAssets.Definition map = ForagingTestData.Map(mapId);
        int treeCount = session.TreesForMap(mapId).Count;

        Assert.Equal(ForageActionResult.Unavailable, session.PlantWildSeed(mapId, 19, 3,
            "sunwillowSeed", 0, inventory, ForagingTestData.Items).Result);
        Assert.Equal(ForageActionResult.Unavailable, session.PlantWildSeed("unknown", 19, 3,
            "sunwillowSeed", 0, inventory, ForagingTestData.Items).Result);
        Assert.Equal(ForageActionResult.Unavailable, session.PlantWildSeed(mapId, -1, 5,
            "sunwillowSeed", 0, inventory, ForagingTestData.Items).Result);
        Assert.Equal(ForageActionResult.Unavailable, session.PlantWildSeed(mapId, 60, 5,
            "sunwillowSeed", 0, inventory, ForagingTestData.Items).Result);
        // Spawn reservado, água sólida, árvore existente e vizinho de árvore.
        Assert.Contains("ocupado", session.PlantWildSeed(mapId, 19, 3, "sunwillowSeed", 0,
            inventory, ForagingTestData.Items).Message);
        Point water = FirstCellWithTerrain(map, "water", solid: true);
        Assert.Equal(ForageActionResult.Unavailable, session.PlantWildSeed(mapId,
            water.X, water.Y, "sunwillowSeed", 0, inventory, ForagingTestData.Items).Result);
        Assert.Equal(ForageActionResult.Unavailable, session.PlantWildSeed(mapId, 26, 24,
            "sunwillowSeed", 0, inventory, ForagingTestData.Items).Result);
        Assert.Equal(ForageActionResult.Unavailable, session.PlantWildSeed(mapId, 27, 24,
            "sunwillowSeed", 0, inventory, ForagingTestData.Items).Result);
        Assert.Equal(3, inventory.Count("sunwillowSeed"));
        Assert.Equal(treeCount, session.TreesForMap(mapId).Count);

        // Areia do viveiro: terreno inadequado para sunwillow.
        Point sand = FirstCellWithTerrain(map, "sand", solid: false);
        ForageActionOutcome wrongTerrain = session.PlantWildSeed(mapId, sand.X, sand.Y,
            "sunwillowSeed", 0, inventory, ForagingTestData.Items);
        Assert.Equal(ForageActionResult.Unavailable, wrongTerrain.Result);
        Assert.Contains("Terreno", wrongTerrain.Message, StringComparison.Ordinal);

        // Grama na sebe: terreno válido, porém zona inválida para sunwillow.
        MapAssets.Definition bramble = ForagingTestData.Map(ForagingTestData.BrambleMapId);
        MapAssets.ForageZoneDefinition bushes = ForagingTestData.Zone("bushes", ForagingTestData.BrambleMapId);
        Point wrongZone = FindZoneTile(bramble, bushes, "grass",
            (x, y) => !session.IsTileReserved(ForagingTestData.BrambleMapId, x, y)
                && !session.IsTileReserved(ForagingTestData.BrambleMapId, x, y)
                && session.BushesForMap(ForagingTestData.BrambleMapId, 0).All(bush =>
                    Math.Abs(bush.TileX - x) + Math.Abs(bush.TileY - y) > 1));
        ForageActionOutcome zoneOutcome = session.PlantWildSeed(ForagingTestData.BrambleMapId,
            wrongZone.X, wrongZone.Y, "sunwillowSeed", 0, inventory, ForagingTestData.Items);
        Assert.Equal(ForageActionResult.Unavailable, zoneOutcome.Result);
        Assert.Contains("Zona", zoneOutcome.Message, StringComparison.Ordinal);

        Point tile = ForagingTestData.FreePlantingTile(session);
        ForageActionOutcome callbackBlocked = session.PlantWildSeed(mapId, tile.X, tile.Y,
            "sunwillowSeed", 0, inventory, ForagingTestData.Items,
            occupied: (_, x, y) => x == tile.X && y == tile.Y);
        Assert.Equal(ForageActionResult.Unavailable, callbackBlocked.Result);
        Assert.Equal(3, inventory.Count("sunwillowSeed"));
        Assert.Equal(treeCount, session.TreesForMap(mapId).Count);

        ForageActionOutcome planted = session.PlantWildSeed(mapId, tile.X, tile.Y,
            "sunwillowSeed", 0, inventory, ForagingTestData.Items, occupied: (_, _, _) => false);
        Assert.Equal(ForageActionResult.Planted, planted.Result);
        Assert.Equal(2, inventory.Count("sunwillowSeed"));
        WildTreeView tree = session.TreesForMap(mapId)
            .Single(candidate => candidate.Planted);
        Assert.Equal(0, tree.Stage);
        Assert.False(tree.Mature);
        Assert.False(session.BlocksCell(mapId, tile.X, tile.Y));
        Assert.Equal(ForageActionResult.Unavailable, session.PlantWildSeed(mapId,
            tile.X, tile.Y, "sunwillowSeed", 0, inventory, ForagingTestData.Items).Result);
        Point neighbor = new(tile.X + 1, tile.Y);
        Assert.Equal(ForageActionResult.Unavailable, session.PlantWildSeed(mapId,
            neighbor.X, neighbor.Y, "sunwillowSeed", 0, inventory, ForagingTestData.Items).Result);
        Assert.Equal(2, inventory.Count("sunwillowSeed"));
    }

    [Fact]
    public void PlantedTreeGrowsThroughStagesAndStopsInWinter()
    {
        ForagingSession session = ForagingTestData.Create();
        Inventory inventory = ForagingTestData.NewInventory();
        WildTreeView tree = ForagingTestData.PlantTree(session, inventory, "sunwillowSeed");
        int[] expectedStages = { 0, 1, 1, 2, 2, 2, 3, 3, 3, 4 };
        for (int day = 1; day <= 10; day++)
        {
            session.AdvanceDay(day, WeatherKind.Sunny);
            WildTreeView current = Find(session, tree.EntityId);
            Assert.Equal(expectedStages[day - 1], current.Stage);
            Assert.Equal(current.Stage >= 1, session.BlocksCell(ForagingTestData.NurseryMapId, tree.TileX, tree.TileY));
            Assert.Equal(day >= 10, current.Mature);
        }
        session.AdvanceDay(20, WeatherKind.Sunny);
        Assert.Equal(4, Find(session, tree.EntityId).Stage);

        ForagingSession winter = ForagingTestData.Create(startingDay: 84);
        Inventory winterInventory = ForagingTestData.NewInventory();
        WildTreeView winterTree = ForagingTestData.PlantTree(winter, winterInventory, "sunwillowSeed");
        winter.AdvanceDay(111, WeatherKind.Snow);
        Assert.Equal(0, Find(winter, winterTree.EntityId).Stage);
        Assert.Equal(0, Find(winter, winterTree.EntityId).GrowthDays);
        winter.AdvanceDay(112, WeatherKind.Sunny);
        Assert.Equal(0, Find(winter, winterTree.EntityId).Stage);
        Assert.Equal(1, Find(winter, winterTree.EntityId).GrowthDays);
        winter.AdvanceDay(113, WeatherKind.Sunny);
        Assert.Equal(1, Find(winter, winterTree.EntityId).Stage);
    }

    [Fact]
    public void TreeGrowthStopsForNeighborCompetitionAndObstacleCallback()
    {
        var probe = ForagingTestData.Create();
        var used = new HashSet<Point>();
        Point a = ForagingTestData.FreePlantingTile(probe, used);
        used.Add(a);
        Point b = AdjacentFreePlantingTile(probe, a, used);
        used.Add(b);
        var pairSave = ForagingTestData.SaveWith(0, trees:
        [
            ForagingTestData.TreeSave("wild.test.a", "sunwillow", a.X, a.Y, 0, remainingHits: 4),
            ForagingTestData.TreeSave("wild.test.b", "sunwillow", b.X, b.Y, 0, remainingHits: 4),
        ]);
        ForagingSession pair = ForagingTestData.Restore(pairSave);
        Point c = ForagingTestData.FreePlantingTile(pair, used);
        var session = ForagingTestData.Restore(ForagingTestData.SaveWith(0, trees:
        [
            ForagingTestData.TreeSave("wild.test.a", "sunwillow", a.X, a.Y, 0, remainingHits: 4),
            ForagingTestData.TreeSave("wild.test.b", "sunwillow", b.X, b.Y, 0, remainingHits: 4),
            ForagingTestData.TreeSave("wild.test.c", "sunwillow", c.X, c.Y, 0, remainingHits: 4),
        ]));
        session.AdvanceDay(10, WeatherKind.Sunny);
        Assert.Equal(0, Find(session, "wild.test.a").Stage);
        Assert.Equal(0, Find(session, "wild.test.b").Stage);
        Assert.Equal(4, Find(session, "wild.test.c").Stage);

        Point d = ForagingTestData.FreePlantingTile(ForagingTestData.Create());
        ForagingSession obstacle = ForagingTestData.Restore(ForagingTestData.SaveWith(0, trees:
        [
            ForagingTestData.TreeSave("wild.test.d", "sunwillow", d.X, d.Y, 0, remainingHits: 4),
        ]));
        obstacle.AdvanceDay(2, WeatherKind.Sunny,
            occupied: (map, x, y) => map == ForagingTestData.NurseryMapId && x == d.X + 1 && y == d.Y);
        Assert.Equal(0, Find(obstacle, "wild.test.d").Stage);
        obstacle.AdvanceDay(4, WeatherKind.Sunny);
        Assert.Equal(1, Find(obstacle, "wild.test.d").Stage);
    }

    [Fact]
    public void AuthoredTreesPersistWithoutDuplicationAndChoppedTreesStayRemoved()
    {
        ForagingSession session = ForagingTestData.Create();
        WildTreeView[] authored = session.TreesForMap(ForagingTestData.GroveMapId).ToArray();
        Assert.Equal(12, authored.Length);
        Assert.All(authored, tree => Assert.False(tree.Planted));
        Assert.Equal(12, authored.Select(tree => tree.EntityId).Distinct().Count());

        Inventory inventory = ForagingTestData.NewInventory();
        WildTreeView planted = ForagingTestData.PlantTree(session, inventory, "ironoakSeed");
        ForagingSaveData state = session.CaptureState();
        ForagingSession restored = ForagingSession.Restore(ForagingTestData.Catalog, ForagingTestData.Maps,
            state, 31, session.LastProcessedDay, ForagingTestData.Items);
        WildTreeView[] groveTrees = restored.TreesForMap(ForagingTestData.GroveMapId).ToArray();
        WildTreeView[] nurseryTrees = restored.TreesForMap(ForagingTestData.NurseryMapId).ToArray();
        Assert.Equal(12, groveTrees.Length);
        Assert.All(groveTrees, tree => Assert.False(tree.Planted));
        Assert.Equal(5, nurseryTrees.Length);
        Assert.Single(nurseryTrees, tree => tree.Planted);
        Assert.Equal(4, nurseryTrees.Count(tree => !tree.Planted));
        foreach (WildTreeView original in authored)
            Assert.Contains(groveTrees, tree => tree.EntityId == original.EntityId);
        restored.ValidateState(ForagingTestData.Items);

        // Derrubar uma árvore autorada remove-a do clone e do save sem ressuscitar no Restore.
        ForagingSession chopping = ForagingTestData.Restore(state);
        Inventory axe = ForagingTestData.NewInventory();
        for (int hit = 0; hit < 3; hit++)
            Assert.Equal(ForageActionResult.Damaged, chopping.ChopWildTree(ForagingTestData.GroveMapId, 8, 8,
                FarmingItemIds.Axe, axe, ForagingTestData.Items).Result);
        Assert.Equal(ForageActionResult.Chopped, chopping.ChopWildTree(ForagingTestData.GroveMapId, 8, 8,
            FarmingItemIds.Axe, axe, ForagingTestData.Items).Result);
        Assert.DoesNotContain(chopping.TreesForMap(ForagingTestData.GroveMapId),
            tree => tree.EntityId == "tree.grove.sunwillow01");
        ForagingSession cloned = chopping.Clone();
        Assert.DoesNotContain(cloned.TreesForMap(ForagingTestData.GroveMapId),
            tree => tree.EntityId == "tree.grove.sunwillow01");
        ForagingSession reloaded = ForagingTestData.Restore(chopping.CaptureState());
        Assert.DoesNotContain(reloaded.TreesForMap(ForagingTestData.GroveMapId),
            tree => tree.EntityId == "tree.grove.sunwillow01");
        Assert.Equal(11, reloaded.TreesForMap(ForagingTestData.GroveMapId).Count);
        reloaded.ValidateState(ForagingTestData.Items);
    }

    [Fact]
    public void MossGrowsOnlyOnEligibleMatureTreesAndIsBounded()
    {
        Point tile = ForagingTestData.FreePlantingTile(ForagingTestData.Create());
        ForagingSaveData save = ForagingTestData.SaveWith(0, trees:
        [
            ForagingTestData.TreeSave("wild.test.moss", "sunwillow", tile.X, tile.Y, 4, remainingHits: 4),
        ]);
        ForagingSession session = ForagingTestData.Restore(save);
        ForagingSession twin = ForagingTestData.Restore(save);
        long grownDay = -1;
        for (long day = 1; day <= 40; day++)
        {
            session.AdvanceDay(day, WeatherKind.Rain);
            if (Find(session, "wild.test.moss").MossLevel > 0)
            {
                grownDay = day;
                break;
            }
        }
        Assert.True(grownDay > 0, "Musgo deveria crescer em primavera chuvosa para árvore madura elegível.");
        for (long day = 1; day <= grownDay; day++) twin.AdvanceDay(day, WeatherKind.Rain);
        Assert.Equal(Find(session, "wild.test.moss").MossLevel, Find(twin, "wild.test.moss").MossLevel);
        Assert.InRange(Find(session, "wild.test.moss").MossLevel, 1, 3);

        // Musgo nunca cresce antes da maturidade; a árvore continua crescendo normalmente.
        Point youngTile = ForagingTestData.FreePlantingTile(ForagingTestData.Create());
        ForagingSession young = ForagingTestData.Restore(ForagingTestData.SaveWith(0, trees:
        [
            ForagingTestData.TreeSave("wild.test.young", "sunwillow", youngTile.X, youngTile.Y, 0, remainingHits: 4),
        ]));
        for (long day = 1; day <= 10; day++)
        {
            young.AdvanceDay(day, WeatherKind.Rain);
            WildTreeView tree = Find(young, "wild.test.young");
            if (day < 10) Assert.Equal(0, tree.MossLevel);
            else Assert.Equal(4, tree.Stage);
        }
        Assert.Equal(0, Find(young, "wild.test.young").MossLevel);

        // Inverno bloqueia musgo de sunwillow (regra sazonal), mas não de ironoak.
        Point winterTile = ForagingTestData.FreePlantingTile(ForagingTestData.Create());
        ForagingSession winterSunwillow = ForagingTestData.Restore(ForagingTestData.SaveWith(84, trees:
        [
            ForagingTestData.TreeSave("wild.test.winter-sun", "sunwillow", winterTile.X, winterTile.Y, 4,
                remainingHits: 4),
        ]));
        winterSunwillow.AdvanceDay(100, WeatherKind.Rain);
        Assert.Equal(0, Find(winterSunwillow, "wild.test.winter-sun").MossLevel);

        ForagingSession winterIronoak = ForagingTestData.Restore(ForagingTestData.SaveWith(84, trees:
        [
            ForagingTestData.TreeSave("wild.test.winter-iron", "ironoak", winterTile.X, winterTile.Y, 4,
                remainingHits: 5),
        ]));
        bool grew = false;
        for (long day = 85; day <= 111 && !grew; day++)
        {
            winterIronoak.AdvanceDay(day, WeatherKind.Rain);
            grew = Find(winterIronoak, "wild.test.winter-iron").MossLevel > 0;
        }
        Assert.True(grew, "Ironoak é elegível a musgo no inverno.");
    }

    [Fact]
    public void MossHarvestKeepsTreeDoesNotDropWoodAndPreservesWhenInventoryFull()
    {
        Point tile = ForagingTestData.FreePlantingTile(ForagingTestData.Create());
        ForagingSaveData save = ForagingTestData.SaveWith(0, trees:
        [
            ForagingTestData.TreeSave("wild.test.moss", "sunwillow", tile.X, tile.Y, 4,
                remainingHits: 4, mossLevel: 2),
        ]);
        ForagingSession session = ForagingTestData.Restore(save);
        Inventory inventory = ForagingTestData.NewInventory();
        ForageActionOutcome collected = session.CollectAt(ForagingTestData.NurseryMapId, tile.X, tile.Y, 0,
            inventory, ForagingTestData.Items);
        Assert.Equal(ForageActionResult.Collected, collected.Result);
        Assert.Equal("treeMoss", collected.ItemId);
        Assert.Equal(2, collected.Quantity);
        Assert.Equal(2, inventory.Count("treeMoss"));
        Assert.Equal(0, inventory.Count(FarmingItemIds.Wood));
        Assert.Equal(0, inventory.Count("sap"));
        WildTreeView after = Find(session, "wild.test.moss");
        Assert.Equal(0, after.MossLevel);
        Assert.Equal(4, after.Stage);
        Assert.Equal(4, after.RemainingHits);
        Assert.True(after.Mature);

        ForageActionOutcome again = session.CollectAt(ForagingTestData.NurseryMapId, tile.X, tile.Y, 0,
            inventory, ForagingTestData.Items);
        Assert.NotEqual(ForageActionResult.Collected, again.Result);
        Assert.NotNull(Find(session, "wild.test.moss"));

        // Coleta a partir de tile cardealmente adjacente também encontra a árvore.
        Point other = ForagingTestData.FreePlantingTile(ForagingTestData.Create());
        ForagingSession adjacent = ForagingTestData.Restore(ForagingTestData.SaveWith(0, trees:
        [
            ForagingTestData.TreeSave("wild.test.adj", "sunwillow", other.X, other.Y, 4,
                remainingHits: 4, mossLevel: 1),
        ]));
        Inventory adjacentInventory = ForagingTestData.NewInventory();
        ForageActionOutcome adjacentOutcome = adjacent.CollectAt(ForagingTestData.NurseryMapId, other.X + 1, other.Y, 0,
            adjacentInventory, ForagingTestData.Items);
        Assert.Equal(ForageActionResult.Collected, adjacentOutcome.Result);
        Assert.Equal("treeMoss", adjacentOutcome.ItemId);
        Assert.Equal(1, adjacentInventory.Count("treeMoss"));

        ForagingSession fullSession = ForagingTestData.Restore(save);
        Inventory full = ForagingTestData.NewInventory();
        ForagingTestData.FillInventory(full);
        ForageActionOutcome blocked = fullSession.CollectAt(ForagingTestData.NurseryMapId, tile.X, tile.Y, 0,
            full, ForagingTestData.Items);
        Assert.Equal(ForageActionResult.InventoryFull, blocked.Result);
        Assert.Equal(2, Find(fullSession, "wild.test.moss").MossLevel);
        Assert.True(full.Remove("fertilizerQualityBasic", full.Count("fertilizerQualityBasic"),
            ForagingTestData.Items));
        Assert.Equal(ForageActionResult.Collected, fullSession.CollectAt(ForagingTestData.NurseryMapId,
            tile.X, tile.Y, 0, full, ForagingTestData.Items).Result);
        Assert.Equal(2, full.Count("treeMoss"));
    }

    [Fact]
    public void ChopRequiresAxeDamagesAndGrantsByMaturity()
    {
        ForagingSession session = ForagingTestData.Create();
        Inventory inventory = ForagingTestData.NewInventory();
        Assert.Equal(ForageActionResult.WrongTool, session.ChopWildTree(ForagingTestData.GroveMapId, 8, 8,
            FarmingItemIds.Pickaxe, inventory, ForagingTestData.Items).Result);
        Assert.Equal(4, Find(session, "tree.grove.sunwillow01", ForagingTestData.GroveMapId).RemainingHits);
        for (int hit = 1; hit <= 3; hit++)
        {
            ForageActionOutcome damaged = session.ChopWildTree(ForagingTestData.GroveMapId, 8, 8,
                FarmingItemIds.Axe, inventory, ForagingTestData.Items);
            Assert.Equal(ForageActionResult.Damaged, damaged.Result);
            Assert.Equal(4 - hit, Find(session, "tree.grove.sunwillow01", ForagingTestData.GroveMapId).RemainingHits);
        }
        ForageActionOutcome chopped = session.ChopWildTree(ForagingTestData.GroveMapId, 8, 8,
            FarmingItemIds.Axe, inventory, ForagingTestData.Items);
        Assert.Equal(ForageActionResult.Chopped, chopped.Result);
        Assert.Equal(6, inventory.Count(FarmingItemIds.Wood));
        Assert.Equal(2, inventory.Count("sap"));
        Assert.DoesNotContain(session.TreesForMap(ForagingTestData.GroveMapId),
            tree => tree.EntityId == "tree.grove.sunwillow01");
        Assert.Equal(ForageActionResult.Unavailable, session.ChopWildTree(ForagingTestData.GroveMapId, 8, 8,
            FarmingItemIds.Axe, inventory, ForagingTestData.Items).Result);

        const string nursery = ForagingTestData.NurseryMapId;
        Point finalTile = ForagingTestData.FreePlantingTile(ForagingTestData.Create());
        ForagingSaveData finalSave = ForagingTestData.SaveWith(0, trees:
        [
            ForagingTestData.TreeSave("wild.test.mature", "sunwillow", finalTile.X, finalTile.Y, 4,
                remainingHits: 1),
        ]);
        ForagingSession fullSession = ForagingTestData.Restore(finalSave);
        Inventory full = ForagingTestData.NewInventory();
        ForagingTestData.FillInventory(full);
        Assert.Equal(ForageActionResult.InventoryFull, fullSession.ChopWildTree(nursery,
            finalTile.X, finalTile.Y, FarmingItemIds.Axe, full, ForagingTestData.Items).Result);
        Assert.NotNull(Find(fullSession, "wild.test.mature"));
        Assert.Equal(1, Find(fullSession, "wild.test.mature").RemainingHits);
        Assert.True(full.Remove("fertilizerQualityBasic", full.Count("fertilizerQualityBasic"),
            ForagingTestData.Items));
        Assert.True(full.Remove("fertilizerQualityQuality", full.Count("fertilizerQualityQuality"),
            ForagingTestData.Items));
        Assert.Equal(ForageActionResult.Chopped, fullSession.ChopWildTree(nursery,
            finalTile.X, finalTile.Y, FarmingItemIds.Axe, full, ForagingTestData.Items).Result);
        Assert.Equal(6, full.Count(FarmingItemIds.Wood));
        Assert.Equal(2, full.Count("sap"));
        Assert.DoesNotContain(fullSession.TreesForMap(nursery),
            tree => tree.EntityId == "wild.test.mature");

        Point youngTile = ForagingTestData.FreePlantingTile(ForagingTestData.Create());
        ForagingSession young = ForagingTestData.Restore(ForagingTestData.SaveWith(0, trees:
        [
            ForagingTestData.TreeSave("wild.test.young", "sunwillow", youngTile.X, youngTile.Y, 0,
                remainingHits: 1, planted: true),
        ]));
        Inventory youngInventory = ForagingTestData.NewInventory();
        ForageActionOutcome youngChop = young.ChopWildTree(nursery, youngTile.X, youngTile.Y,
            FarmingItemIds.Axe, youngInventory, ForagingTestData.Items);
        Assert.Equal(ForageActionResult.Chopped, youngChop.Result);
        Assert.Equal(1, youngInventory.Count("sunwillowSeed"));
        Assert.Equal(0, youngInventory.Count(FarmingItemIds.Wood));
        Assert.Equal(0, youngInventory.Count("sap"));
        Assert.DoesNotContain(young.TreesForMap(nursery), tree => tree.EntityId == "wild.test.young");
        Assert.False(young.BlocksCell(nursery, youngTile.X, youngTile.Y));
    }

    [Fact]
    public void FindTreeNearViewMatchesChopTargetBeforeRemoval()
    {
        ForagingSession session = ForagingTestData.Create();
        WildTreeView? exact = session.FindTreeNearView(ForagingTestData.GroveMapId, 8, 8);
        Assert.NotNull(exact);
        Assert.Equal("tree.grove.sunwillow01", exact!.EntityId);
        Assert.Equal(exact, session.FindTreeNearView(ForagingTestData.GroveMapId, 9, 8));
        Assert.Equal(exact, session.FindTreeNearView(ForagingTestData.GroveMapId, 8, 9));
        Assert.Null(session.FindTreeNearView(ForagingTestData.GroveMapId, 8, 10));
        Assert.Null(session.FindTreeNearView("unknown", 8, 8));

        Inventory inventory = ForagingTestData.NewInventory();
        for (int hit = 1; hit <= 3; hit++)
            Assert.Equal(ForageActionResult.Damaged, session.ChopWildTree(ForagingTestData.GroveMapId, 8, 8,
                FarmingItemIds.Axe, inventory, ForagingTestData.Items).Result);
        Assert.Equal(ForageActionResult.Chopped, session.ChopWildTree(ForagingTestData.GroveMapId, 8, 8,
            FarmingItemIds.Axe, inventory, ForagingTestData.Items).Result);
        Assert.Null(session.FindTreeNearView(ForagingTestData.GroveMapId, 8, 8));
        Assert.Null(session.FindTreeNearView(ForagingTestData.GroveMapId, 9, 8));
    }

    [Fact]
    public void TreeShakeIsDeterministicOncePerDayAndPreservesStateWhenInventoryFull()
    {
        Point tile = ForagingTestData.FreePlantingTile(ForagingTestData.Create());
        bool sawShakeEmpty = false;
        bool sawShaken = false;
        ForagingSaveData? shakenSave = null;
        long shakenDay = -1;
        for (long day = 0; day <= 30 && !sawShaken; day++)
        {
            ForagingSaveData save = ForagingTestData.SaveWith(day, trees:
            [
                ForagingTestData.TreeSave("wild.test.shake", "sunwillow", tile.X, tile.Y, 4,
                    remainingHits: 4),
            ]);
            ForagingSession probe = ForagingTestData.Restore(save);
            Inventory probeInventory = ForagingTestData.NewInventory();
            ForageActionOutcome outcome = probe.CollectAt(ForagingTestData.NurseryMapId, tile.X, tile.Y, day,
                probeInventory, ForagingTestData.Items);
            if (outcome.Result == ForageActionResult.ShakeEmpty)
            {
                Assert.Equal(0, probeInventory.Count("sunwillowSeed"));
                Assert.Equal(ForageActionResult.Unavailable, probe.CollectAt(ForagingTestData.NurseryMapId, tile.X,
                    tile.Y, day, probeInventory, ForagingTestData.Items).Result);
                sawShakeEmpty = true;
            }
            else if (outcome.Result == ForageActionResult.Shaken)
            {
                Assert.Equal("sunwillowSeed", outcome.ItemId);
                Assert.Equal(1, probeInventory.Count("sunwillowSeed"));
                Assert.Equal(ForageActionResult.Unavailable, probe.CollectAt(ForagingTestData.NurseryMapId, tile.X,
                    tile.Y, day, probeInventory, ForagingTestData.Items).Result);
                sawShaken = true;
                shakenDay = day;
                shakenSave = save;
            }
            else
            {
                Assert.Fail($"Resultado inesperado ao sacudir árvore madura: {outcome.Result}.");
            }
        }
        Assert.True(sawShaken && sawShakeEmpty && shakenDay >= 0 && shakenSave is not null);

        ForagingSession fullSession = ForagingTestData.Restore(shakenSave!);
        Inventory full = ForagingTestData.NewInventory();
        ForagingTestData.FillInventory(full);
        ForageActionOutcome blocked = fullSession.CollectAt(ForagingTestData.NurseryMapId, tile.X, tile.Y, shakenDay,
            full, ForagingTestData.Items);
        Assert.Equal(ForageActionResult.InventoryFull, blocked.Result);
        Assert.Equal(0, full.Count("sunwillowSeed"));
        // A tentativa falha não marca "já sacudida hoje": repetir no mesmo dia volta a falhar por inventário cheio.
        Assert.Equal(ForageActionResult.InventoryFull, fullSession.CollectAt(ForagingTestData.NurseryMapId, tile.X,
            tile.Y, shakenDay, full, ForagingTestData.Items).Result);

        ForagingSession cloneA = ForagingTestData.Restore(shakenSave!);
        ForagingSession cloneB = ForagingTestData.Restore(shakenSave!);
        Inventory inventoryA = ForagingTestData.NewInventory();
        Inventory inventoryB = ForagingTestData.NewInventory();
        ForageActionOutcome outcomeA = cloneA.CollectAt(ForagingTestData.NurseryMapId, tile.X, tile.Y, shakenDay,
            inventoryA, ForagingTestData.Items);
        ForageActionOutcome outcomeB = cloneB.CollectAt(ForagingTestData.NurseryMapId, tile.X, tile.Y, shakenDay,
            inventoryB, ForagingTestData.Items);
        Assert.Equal(ForageActionResult.Shaken, outcomeA.Result);
        Assert.Equal(outcomeA.Result, outcomeB.Result);
        Assert.Equal(outcomeA.ItemId, outcomeB.ItemId);
        Assert.Equal(outcomeA.Quantity, outcomeB.Quantity);
        Assert.Equal(System.Text.Json.JsonSerializer.Serialize(outcomeA.Rewards),
            System.Text.Json.JsonSerializer.Serialize(outcomeB.Rewards));
        Assert.Equal(System.Text.Json.JsonSerializer.Serialize(cloneA.CaptureState()),
            System.Text.Json.JsonSerializer.Serialize(cloneB.CaptureState()));

        Point youngTile = ForagingTestData.FreePlantingTile(ForagingTestData.Create());
        ForagingSession growing = ForagingTestData.Restore(ForagingTestData.SaveWith(0, trees:
        [
            ForagingTestData.TreeSave("wild.test.growing", "sunwillow", youngTile.X, youngTile.Y, 0,
                remainingHits: 4, planted: true),
        ]));
        Inventory growingInventory = ForagingTestData.NewInventory();
        ForageActionOutcome growingOutcome = growing.CollectAt(ForagingTestData.NurseryMapId, youngTile.X, youngTile.Y,
            0, growingInventory, ForagingTestData.Items);
        Assert.Equal(ForageActionResult.Unavailable, growingOutcome.Result);
        Assert.Contains("crescendo", growingOutcome.Message, StringComparison.Ordinal);
        Assert.Equal(0, growingInventory.Count("sunwillowSeed"));
    }

    private static WildTreeView Find(ForagingSession session, string entityId,
        string mapId = ForagingTestData.NurseryMapId) =>
        session.TreesForMap(mapId).Single(tree => tree.EntityId == entityId);

    private static Point FirstCellWithTerrain(MapAssets.Definition map, string terrain, bool solid)
    {
        for (int y = 0; y < map.Map.Height; y++)
        for (int x = 0; x < map.Map.Width; x++)
        {
            if (map.Map.IsSolid(x, y) != solid) continue;
            if (TerrainSemantics.GetCell(map.Map, x, y).Id == terrain) return new Point(x, y);
        }
        throw new InvalidOperationException($"Célula '{terrain}' (solid={solid}) não encontrada.");
    }

    private static Point FindZoneTile(MapAssets.Definition map, MapAssets.ForageZoneDefinition zone,
        string terrain, Func<int, int, bool> predicate)
    {
        for (int y = zone.TileBounds.Top; y < zone.TileBounds.Bottom; y++)
        for (int x = zone.TileBounds.Left; x < zone.TileBounds.Right; x++)
            if (TerrainSemantics.GetCell(map.Map, x, y).Id == terrain && predicate(x, y))
                return new Point(x, y);
        throw new InvalidOperationException($"Tile '{terrain}' não encontrado na zona '{zone.Id}'.");
    }

    private static Point AdjacentFreePlantingTile(ForagingSession session, Point origin, ISet<Point> used)
    {
        const string mapId = ForagingTestData.NurseryMapId;
        MapAssets.Definition map = ForagingTestData.Map(mapId);
        Point[] directions = [new(1, 0), new(-1, 0), new(0, 1), new(0, -1)];
        foreach (Point direction in directions)
        {
            Point candidate = new(origin.X + direction.X, origin.Y + direction.Y);
            if (used.Contains(candidate)) continue;
            if (TerrainSemantics.GetCell(map.Map, candidate.X, candidate.Y).Id != "soil") continue;
            if (session.IsTileReserved(mapId, candidate.X, candidate.Y)
                || session.BlocksCell(mapId, candidate.X, candidate.Y)) continue;
            if (session.TreesForMap(mapId).Any(tree =>
                Math.Abs(tree.TileX - candidate.X) <= 1 && Math.Abs(tree.TileY - candidate.Y) <= 1)) continue;
            if (session.ActiveForMap(mapId).Any(active =>
                active.TileX == candidate.X && active.TileY == candidate.Y)) continue;
            return candidate;
        }
        throw new InvalidOperationException("Nenhum tile adjacente livre para plantio.");
    }
}
