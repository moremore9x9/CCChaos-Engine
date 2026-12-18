using System.Text.Json;
using CCChaos.Game.Farming;
using CCChaos.Game.Farming.FruitTrees;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Testes puros da coleção de árvores frutíferas da Fase 28: plantio 3x3, dia canônico
/// idempotente, produção/coleta, remoção transacional e save versionado. Não usam Game,
/// GraphicsDevice, áudio, cena, inventário real ou save pessoal.
/// </summary>
public sealed class FruitTreeCollectionDomainTests
{
    private const string Farm = "farm";
    private const string GreenhouseArea = "greenhouse";

    private static FruitTreeCatalog Catalog => FruitTreeCatalog.Default;

    private static FruitTreeDefinition Apple => Catalog.Get("apple");

    private static FruitTreeDefinition Banana => Catalog.Get("banana");

    private static FruitTreeState Tree(string speciesId = "apple", string areaId = Farm,
        int tileX = 10, int tileY = 10, CropQuality sapling = CropQuality.Normal,
        int growth = 28, CropQuality fruit = CropQuality.Normal, int fruits = 0,
        long planted = 0) =>
        new(Catalog.Get(speciesId), areaId, tileX, tileY, sapling, growth, fruit, fruits, planted);

    private static FruitTreeCollection CollectionWith(params FruitTreeState[] trees) =>
        FruitTreeCollection.Restore(Catalog, trees);

    private static FruitTreeSaveData Entry(string speciesId = "apple", string areaId = Farm,
        int tileX = 10, int tileY = 10, CropQuality sapling = CropQuality.Normal,
        int growth = 28, CropQuality fruit = CropQuality.Normal, int fruits = 0,
        long planted = 0) => new()
        {
            SpeciesId = speciesId,
            AreaId = areaId,
            TileX = tileX,
            TileY = tileY,
            SaplingQuality = sapling,
            GrowthProgress = growth,
            FruitQuality = fruit,
            AccumulatedFruits = fruits,
            PlantedDay = planted,
        };

    private static FruitTreeCollectionSaveData Save(params FruitTreeSaveData[] trees) =>
        new() { Trees = trees };

    private static void AssertInvalidSave(FruitTreeCollectionSaveData data) =>
        Assert.Throws<InvalidDataException>(() => data.Restore(Catalog));

    private static void AssertTreeMatches(FruitTreeState expected, FruitTreeState actual)
    {
        Assert.Equal(expected.SpeciesId, actual.SpeciesId);
        Assert.Equal(expected.AreaId, actual.AreaId);
        Assert.Equal(expected.TileX, actual.TileX);
        Assert.Equal(expected.TileY, actual.TileY);
        Assert.Equal(expected.SaplingQuality, actual.SaplingQuality);
        Assert.Equal(expected.GrowthProgress, actual.GrowthProgress);
        Assert.Equal(expected.FruitQuality, actual.FruitQuality);
        Assert.Equal(expected.AccumulatedFruits, actual.AccumulatedFruits);
        Assert.Equal(expected.PlantedDay, actual.PlantedDay);
    }

    [Fact]
    public void PlantAddsTreeAtBaseTileAndExposesItsFootprint()
    {
        FruitTreeCollection collection = FruitTreeCollection.Create();
        Assert.Null(collection.LastAdvancedDay);

        FruitTreePlantResult result = collection.Plant(Apple, CropQuality.Silver, Farm, 10, 10, 0);

        Assert.True(result.Succeeded);
        Assert.Equal(FruitTreePlantStatus.Success, result.Status);
        Assert.Single(collection.Trees);
        Assert.Same(result.Tree, collection.Trees[0]);
        Assert.Same(result.Tree, collection.FindAt(Farm, 10, 10));
        Assert.Same(result.Tree, collection.FindOccupantAt(Farm, 9, 9));
        Assert.Same(result.Tree, collection.FindOccupantAt(Farm, 11, 11));
        Assert.Null(collection.FindAt(Farm, 9, 9));
        Assert.Null(collection.FindOccupantAt(Farm, 12, 10));
        Assert.Equal(0, result.Tree!.GrowthProgress);
        Assert.Equal(CropQuality.Silver, result.Tree.SaplingQuality);
        Assert.Equal(0, result.Tree.PlantedDay);

        Assert.True(collection.Plant(Apple, CropQuality.Normal, GreenhouseArea, 10, 10, 0).Succeeded);
        Assert.Equal(2, collection.Count);
    }

    [Fact]
    public void PlantRequiresAFreeThreeByThreeAndRejectsNegativeOrEdgeTiles()
    {
        FruitTreeCollection collection = FruitTreeCollection.Create();
        Assert.True(collection.Plant(Apple, CropQuality.Normal, Farm, 10, 10, 0).Succeeded);

        for (int offsetY = -1; offsetY <= 1; offsetY++)
        {
            for (int offsetX = -1; offsetX <= 1; offsetX++)
            {
                if (offsetX == 0 && offsetY == 0) continue;
                int candidateX = 10 + offsetX;
                int candidateY = 10 + offsetY;
                Assert.False(collection.CanPlantAt(Farm, candidateX, candidateY));
                Assert.Equal(FruitTreePlantStatus.Occupied,
                    collection.Plant(Banana, CropQuality.Normal, Farm, candidateX, candidateY, 0).Status);
            }
        }

        Assert.Equal(FruitTreePlantStatus.Occupied,
            collection.Plant(Banana, CropQuality.Normal, Farm, 10, 10, 0).Status);
        Assert.Equal(1, collection.Count);

        Assert.True(collection.CanPlantAt(Farm, 13, 10));
        Assert.True(collection.Plant(Banana, CropQuality.Normal, Farm, 13, 10, 0).Succeeded);
        Assert.Equal(2, collection.Count);

        Assert.False(collection.CanPlantAt(Farm, 0, 10));
        Assert.False(collection.CanPlantAt(Farm, 10, 0));
        Assert.False(collection.CanPlantAt(Farm, -1, 10));
        Assert.False(collection.CanPlantAt(Farm, 10, -1));
        Assert.Equal(FruitTreePlantStatus.InvalidTile,
            collection.Plant(Banana, CropQuality.Normal, Farm, 0, 10, 0).Status);
        Assert.Equal(FruitTreePlantStatus.InvalidTile,
            collection.Plant(Banana, CropQuality.Normal, Farm, 10, 0, 0).Status);
        Assert.Equal(2, collection.Count);

        Assert.True(collection.Plant(Apple, CropQuality.Normal, GreenhouseArea, 10, 10, 0).Succeeded);
        Assert.Equal(3, collection.Count);
    }

    [Fact]
    public void EdgeOverhangAllowsPerimeterSlotsOnlyWhenRequested()
    {
        FruitTreeCollection collection = FruitTreeCollection.Create();

        Assert.False(collection.CanPlantAt(GreenhouseArea, 1, 0));
        Assert.Equal(FruitTreePlantStatus.InvalidTile,
            collection.Plant(Apple, CropQuality.Normal, GreenhouseArea, 1, 0, 0).Status);
        Assert.True(collection.CanPlantAt(GreenhouseArea, 1, 0, allowEdgeOverhang: true));
        Assert.True(collection.Plant(Apple, CropQuality.Normal, GreenhouseArea, 1, 0, 0,
            allowEdgeOverhang: true).Succeeded);

        Assert.Equal(FruitTreePlantStatus.Occupied,
            collection.Plant(Apple, CropQuality.Normal, GreenhouseArea, 3, 0, 0,
                allowEdgeOverhang: true).Status);
        Assert.True(collection.Plant(Apple, CropQuality.Normal, GreenhouseArea, 3, 4, 0,
            allowEdgeOverhang: true).Succeeded);
        Assert.Equal(2, collection.Count);
    }

    [Fact]
    public void PlantConsultsTheBlockedDelegateForEveryFootprintTile()
    {
        var visited = new HashSet<(int X, int Y)>();
        FruitTreeCollection collection = FruitTreeCollection.Create();

        FruitTreePlantResult result = collection.Plant(Apple, CropQuality.Normal, Farm, 10, 10, 0,
            (x, y) =>
            {
                visited.Add((x, y));
                return false;
            });

        Assert.True(result.Succeeded);
        Assert.Equal(9, visited.Count);
        for (int y = 9; y <= 11; y++)
            for (int x = 9; x <= 11; x++)
                Assert.Contains((x, y), visited);

        Assert.Equal(FruitTreePlantStatus.Blocked,
            FruitTreeCollection.Create()
                .Plant(Apple, CropQuality.Normal, Farm, 10, 10, 0, (x, y) => x == 9 && y == 9).Status);
        Assert.Equal(FruitTreePlantStatus.Blocked,
            FruitTreeCollection.Create()
                .Plant(Apple, CropQuality.Normal, Farm, 10, 10, 0, (x, y) => x == 11 && y == 11).Status);
        Assert.Equal(FruitTreePlantStatus.Blocked,
            FruitTreeCollection.Create()
                .Plant(Apple, CropQuality.Normal, Farm, 10, 10, 0, (x, y) => x == 10 && y == 10).Status);

        FruitTreeCollection empty = FruitTreeCollection.Create();
        Assert.False(empty.CanPlantAt(Farm, 10, 10, (x, y) => x == 10 && y == 10));
        Assert.True(empty.CanPlantAt(Farm, 10, 10, (x, y) => x == 12 && y == 10));
        Assert.Empty(empty.Trees);

        int calls = 0;
        FruitTreeCollection outside = FruitTreeCollection.Create();
        Assert.True(outside.Plant(Apple, CropQuality.Normal, Farm, 10, 10, 0,
            (x, y) =>
            {
                calls++;
                return x == 12 && y == 10;
            }).Succeeded);
        Assert.Equal(9, calls);
        Assert.Single(outside.Trees);
    }

    [Fact]
    public void PlantRejectsForeignDefinitionInvalidQualityAndNegativeDay()
    {
        FruitTreeCollection collection = FruitTreeCollection.Create();
        FruitTreeDefinition foreign = Apple with { DisplayName = "Maçã estrangeira" };

        Assert.Throws<ArgumentException>(() =>
            collection.Plant(foreign, CropQuality.Normal, Farm, 10, 10, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            collection.Plant(Apple, (CropQuality)4, Farm, 10, 10, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            collection.Plant(Apple, CropQuality.Normal, Farm, 10, 10, -1));
        Assert.Throws<ArgumentException>(() =>
            collection.Plant(Apple, CropQuality.Normal, " ", 10, 10, 0));
        Assert.Throws<ArgumentNullException>(() =>
            collection.Plant(null!, CropQuality.Normal, Farm, 10, 10, 0));

        Assert.Empty(collection.Trees);
    }

    [Fact]
    public void MaturityReleasesSurroundingThreeByThreeSpace()
    {
        FruitTreeCollection collection = FruitTreeCollection.Create();
        FruitTreePlantResult planted =
            collection.Plant(Apple, CropQuality.Normal, Farm, 10, 10, 0);

        Assert.True(planted.Succeeded);
        FruitTreeState tree = Assert.IsType<FruitTreeState>(planted.Tree);
        Assert.False(tree.IsMature);
        Assert.Equal(9, tree.OccupiedTiles.Count);
        Assert.False(collection.CanPlantAt(Farm, 12, 10));
        Assert.Equal(FruitTreePlantStatus.Occupied,
            collection.Plant(Banana, CropQuality.Normal, Farm, 12, 10, 0).Status);

        for (int day = 1; day <= 28; day++)
            Assert.True(collection.AdvanceDay(day, isGreenhouse: false).Applied);

        Assert.True(tree.IsMature);
        Assert.Equal(28, tree.GrowthProgress);
        Assert.Single(tree.OccupiedTiles);
        Assert.True(collection.CanPlantAt(Farm, 12, 10));
        // O centro da árvore madura ainda pertence ao 3x3 da candidata em (11,10).
        Assert.False(collection.CanPlantAt(Farm, 11, 10));
        Assert.True(collection.Plant(Banana, CropQuality.Normal, Farm, 12, 10, 28).Succeeded);
        Assert.Equal(2, collection.Count);
    }

    [Fact]
    public void RemovableBlockedFootprintBecomesAvailableWhilePermanentBlockerStaysRejected()
    {
        bool removableBlocker = true;
        bool IsRemovableBlocked(int x, int y) => removableBlocker && x == 10 && y == 10;
        FruitTreeCollection collection = FruitTreeCollection.Create();

        Assert.False(collection.CanPlantAt(Farm, 10, 10, IsRemovableBlocked));
        Assert.Equal(FruitTreePlantStatus.Blocked,
            collection.Plant(Apple, CropQuality.Normal, Farm, 10, 10, 0, IsRemovableBlocked).Status);
        Assert.Empty(collection.Trees);

        removableBlocker = false;
        Assert.True(collection.CanPlantAt(Farm, 10, 10, IsRemovableBlocked));
        Assert.True(collection.Plant(Apple, CropQuality.Normal, Farm, 10, 10, 0,
            IsRemovableBlocked).Succeeded);
        Assert.Single(collection.Trees);

        FruitTreeCollection permanent = FruitTreeCollection.Create();
        Assert.False(permanent.CanPlantAt(Farm, 10, 10, (_, _) => true));
        Assert.Equal(FruitTreePlantStatus.Blocked,
            permanent.Plant(Apple, CropQuality.Normal, Farm, 10, 10, 0, (_, _) => true).Status);
        Assert.Empty(permanent.Trees);
    }

    [Fact]
    public void AdvanceDayIsIdempotentAndRejectsBackwardDays()
    {
        FruitTreeState tree = Tree(growth: 28);
        FruitTreeCollection collection = CollectionWith(tree);

        FruitTreeDayAdvance first = collection.AdvanceDay(56, isGreenhouse: false);

        Assert.True(first.Applied);
        Assert.Equal(56, first.DayIndex);
        Assert.Equal(1, first.TreesAdvanced);
        Assert.Equal(1, first.NewFruits);
        Assert.Equal(29, tree.GrowthProgress);
        Assert.Equal(1, tree.AccumulatedFruits);
        Assert.Equal(56, collection.LastAdvancedDay);

        FruitTreeDayAdvance duplicate = collection.AdvanceDay(56, isGreenhouse: false);

        Assert.False(duplicate.Applied);
        Assert.Equal(0, duplicate.TreesAdvanced);
        Assert.Equal(0, duplicate.NewFruits);
        Assert.Equal(29, tree.GrowthProgress);
        Assert.Equal(1, tree.AccumulatedFruits);

        FruitTreeDayAdvance next = collection.AdvanceDay(57, isGreenhouse: false);

        Assert.True(next.Applied);
        Assert.Equal(1, next.NewFruits);
        Assert.Equal(30, tree.GrowthProgress);
        Assert.Equal(2, tree.AccumulatedFruits);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => collection.AdvanceDay(55, isGreenhouse: false));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => collection.AdvanceDay(-1, isGreenhouse: false));
        Assert.Equal(30, tree.GrowthProgress);
        Assert.Equal(2, tree.AccumulatedFruits);
    }

    [Fact]
    public void AdvanceDayDerivesSeasonFromCanonicalDayIndex()
    {
        Assert.Equal(FruitTreeSeason.Spring, FruitTreeCollection.SeasonForDay(0));
        Assert.Equal(FruitTreeSeason.Spring, FruitTreeCollection.SeasonForDay(27));
        Assert.Equal(FruitTreeSeason.Summer, FruitTreeCollection.SeasonForDay(28));
        Assert.Equal(FruitTreeSeason.Summer, FruitTreeCollection.SeasonForDay(55));
        Assert.Equal(FruitTreeSeason.Fall, FruitTreeCollection.SeasonForDay(56));
        Assert.Equal(FruitTreeSeason.Fall, FruitTreeCollection.SeasonForDay(83));
        Assert.Equal(FruitTreeSeason.Winter, FruitTreeCollection.SeasonForDay(84));
        Assert.Equal(FruitTreeSeason.Winter, FruitTreeCollection.SeasonForDay(111));
        Assert.Equal(FruitTreeSeason.Spring, FruitTreeCollection.SeasonForDay(112));
        Assert.Throws<ArgumentOutOfRangeException>(() => FruitTreeCollection.SeasonForDay(-1));

        FruitTreeState apple = Tree(growth: 28);
        FruitTreeState banana = Tree("banana", tileX: 20, growth: 28);
        FruitTreeCollection collection = CollectionWith(apple, banana);

        Assert.Equal(0, collection.AdvanceDay(0, isGreenhouse: false).NewFruits);
        Assert.Equal(1, collection.AdvanceDay(28, isGreenhouse: false).NewFruits);
        Assert.Equal(0, apple.AccumulatedFruits);
        Assert.Equal(1, banana.AccumulatedFruits);
        Assert.Equal(1, collection.AdvanceDay(56, isGreenhouse: false).NewFruits);
        Assert.Equal(1, apple.AccumulatedFruits);
        Assert.Equal(1, banana.AccumulatedFruits);
        Assert.Equal(0, collection.AdvanceDay(84, isGreenhouse: false).NewFruits);
        Assert.Equal(1, apple.AccumulatedFruits);
        Assert.Equal(1, banana.AccumulatedFruits);
    }

    [Fact]
    public void GreenhouseOverrideAndPerTreePredicateControlProduction()
    {
        FruitTreeState farm = Tree(growth: 28);
        FruitTreeState greenhouse = Tree(areaId: GreenhouseArea, tileX: 20, growth: 28);
        FruitTreeCollection collection = CollectionWith(farm, greenhouse);

        FruitTreeDayAdvance winter = collection.AdvanceDay(84, FruitTreeSeason.Winter,
            tree => string.Equals(tree.AreaId, GreenhouseArea, StringComparison.Ordinal));

        Assert.True(winter.Applied);
        Assert.Equal(1, winter.NewFruits);
        Assert.Equal(0, farm.AccumulatedFruits);
        Assert.Equal(1, greenhouse.AccumulatedFruits);

        Assert.Equal(0, collection.AdvanceDay(85, FruitTreeSeason.Winter, false).NewFruits);
        Assert.Equal(2, collection.AdvanceDay(86, FruitTreeSeason.Winter, true).NewFruits);
        Assert.Equal(1, farm.AccumulatedFruits);
        Assert.Equal(2, greenhouse.AccumulatedFruits);
    }

    [Fact]
    public void MatureTreesAccumulateAtMostThreeFruitsAndCollectZerosAtomically()
    {
        FruitTreeState tree = Tree(growth: 28);
        FruitTreeCollection collection = CollectionWith(tree);

        Assert.Equal(1, collection.AdvanceDay(0, isGreenhouse: true).NewFruits);
        Assert.Equal(1, collection.AdvanceDay(1, isGreenhouse: true).NewFruits);
        Assert.Equal(1, collection.AdvanceDay(2, isGreenhouse: true).NewFruits);
        Assert.Equal(0, collection.AdvanceDay(3, isGreenhouse: true).NewFruits);
        Assert.Equal(0, collection.AdvanceDay(4, isGreenhouse: true).NewFruits);
        Assert.Equal(3, tree.AccumulatedFruits);

        FruitTreeCollectResult harvest = collection.CollectAt(Farm, 10, 10);

        Assert.True(harvest.Succeeded);
        Assert.Same(tree, harvest.Tree);
        Assert.Equal("apple", harvest.ProduceItemId);
        Assert.Equal(3, harvest.Quantity);
        Assert.Equal(CropQuality.Normal, harvest.Quality);
        Assert.Equal(0, tree.AccumulatedFruits);

        FruitTreeCollectResult empty = collection.CollectAt(Farm, 10, 10);

        Assert.False(empty.Succeeded);
        Assert.Same(tree, empty.Tree);
        Assert.Equal(0, empty.Quantity);
        Assert.Equal(0, tree.AccumulatedFruits);

        Assert.Equal(1, collection.AdvanceDay(5, isGreenhouse: true).NewFruits);
        Assert.Equal(1, tree.AccumulatedFruits);
    }

    [Fact]
    public void CollectUsesBaseTileAndReturnsCurrentQualityAndProduceItem()
    {
        FruitTreeState tree = Tree(growth: 364, fruit: CropQuality.Iridium, fruits: 2);
        FruitTreeCollection collection = CollectionWith(tree);

        FruitTreeCollectResult harvest = collection.CollectAt(Farm, 10, 10);

        Assert.True(harvest.Succeeded);
        Assert.Same(tree, harvest.Tree);
        Assert.Equal("apple", harvest.ProduceItemId);
        Assert.Equal(2, harvest.Quantity);
        Assert.Equal(CropQuality.Iridium, harvest.Quality);
        Assert.Equal(0, tree.AccumulatedFruits);

        Assert.Equal(0, collection.CollectAt(Farm, 10, 10).Quantity);
        Assert.False(collection.CollectAt(Farm, 9, 9).Succeeded);
        Assert.False(collection.CollectAt(Farm, 11, 10).Succeeded);
        Assert.False(collection.CollectAt(GreenhouseArea, 10, 10).Succeeded);
        Assert.False(collection.CollectAt(Farm, -1, 10).Succeeded);
    }

    [Fact]
    public void AxeRemovalReturnsWoodAndSpeciesSaplingExactlyOnce()
    {
        FruitTreeState tree = Tree(sapling: CropQuality.Silver, growth: 364,
            fruit: CropQuality.Iridium, fruits: 3);
        FruitTreeCollection collection = CollectionWith(tree);

        Assert.Equal(FruitTreeRemovalAttemptStatus.TreeNotFound,
            collection.RemoveAt(Farm, 9, 9, FruitTreeRules.AxeItemId).Status);
        Assert.Single(collection.Trees);

        FruitTreeRemovalAttempt removal =
            collection.RemoveAt(Farm, 10, 10, FruitTreeRules.AxeItemId);

        Assert.True(removal.Succeeded);
        Assert.Equal(FruitTreeRemovalAttemptStatus.Success, removal.Status);
        Assert.Same(tree, removal.Tree);
        Assert.Equal(2, removal.Rewards.Count);
        Assert.Equal(2, removal.Rewards.Select(reward => reward.ItemId).Distinct().Count());

        FruitTreeItemReward wood = removal.Rewards.Single(reward => reward.ItemId == "wood");
        Assert.Equal(1, wood.Quantity);
        Assert.Equal(CropQuality.Normal, wood.Quality);

        FruitTreeItemReward sapling = removal.Rewards.Single(reward =>
            reward.ItemId == Apple.SaplingItemId);
        Assert.Equal(1, sapling.Quantity);
        Assert.Equal(CropQuality.Iridium, sapling.Quality);
        Assert.Empty(collection.Trees);

        FruitTreeRemovalAttempt again =
            collection.RemoveAt(Farm, 10, 10, FruitTreeRules.AxeItemId);

        Assert.False(again.Succeeded);
        Assert.Equal(FruitTreeRemovalAttemptStatus.TreeNotFound, again.Status);
        Assert.Null(again.Tree);
        Assert.Empty(again.Rewards);
        Assert.Empty(collection.Trees);
    }

    [Fact]
    public void AxeRemovalOfFirstStageReturnsTheOriginalSaplingQuality()
    {
        FruitTreeState firstStage = Tree(sapling: CropQuality.Silver, growth: 6);
        FruitTreeCollection firstCollection = CollectionWith(firstStage);

        FruitTreeRemovalAttempt first =
            firstCollection.RemoveAt(Farm, 10, 10, FruitTreeRules.AxeItemId);

        Assert.True(first.Succeeded);
        Assert.Single(first.Rewards);
        Assert.Equal(CropQuality.Silver,
            first.Rewards.Single(reward => reward.ItemId == Apple.SaplingItemId).Quality);

        FruitTreeState secondStage = Tree(sapling: CropQuality.Silver, growth: 7);
        FruitTreeCollection secondCollection = CollectionWith(secondStage);

        FruitTreeRemovalAttempt second =
            secondCollection.RemoveAt(Farm, 10, 10, FruitTreeRules.AxeItemId);

        Assert.True(second.Succeeded);
        Assert.Equal(2, second.Rewards.Count);
        Assert.Equal(CropQuality.Normal,
            second.Rewards.Single(reward => reward.ItemId == Apple.SaplingItemId).Quality);
    }

    [Fact]
    public void HoeRemovalReturnsOnlyTheSaplingAndInvalidToolKeepsTheTree()
    {
        FruitTreeState tree = Tree(sapling: CropQuality.Iridium, growth: 252,
            fruit: CropQuality.Gold, fruits: 3);
        FruitTreeCollection collection = CollectionWith(tree);

        FruitTreeRemovalAttempt invalid =
            collection.RemoveAt(Farm, 10, 10, "pickaxe");

        Assert.False(invalid.Succeeded);
        Assert.Equal(FruitTreeRemovalAttemptStatus.InvalidTool, invalid.Status);
        Assert.Same(tree, invalid.Tree);
        Assert.Empty(invalid.Rewards);
        Assert.Single(collection.Trees);
        Assert.Same(tree, collection.FindAt(Farm, 10, 10));

        FruitTreeRemovalAttempt hoe =
            collection.RemoveAt(Farm, 10, 10, FruitTreeRules.HoeItemId);

        Assert.True(hoe.Succeeded);
        Assert.Single(hoe.Rewards);
        Assert.Equal(Apple.SaplingItemId, hoe.Rewards[0].ItemId);
        Assert.Equal(1, hoe.Rewards[0].Quantity);
        Assert.Equal(CropQuality.Iridium, hoe.Rewards[0].Quality);
        Assert.Empty(collection.Trees);

        Assert.Equal(FruitTreeRemovalAttemptStatus.TreeNotFound,
            collection.RemoveAt(Farm, 10, 10, FruitTreeRules.HoeItemId).Status);
    }

    [Fact]
    public void CollectionSaveRoundTripPreservesLastAdvancedDayAndIdempotence()
    {
        FruitTreeCollection collection = CollectionWith(Tree(growth: 28));
        collection.AdvanceDay(56, isGreenhouse: false);

        FruitTreeCollectionSaveData data = collection.CaptureState();
        Assert.Equal(56, data.LastAdvancedDay);
        Assert.Equal(56, data.ToEmbeddedSaveData().LastAdvancedDay);

        FruitTreeCollection restored = data.Restore(Catalog);
        Assert.Equal(56, restored.LastAdvancedDay);
        Assert.False(restored.AdvanceDay(56, isGreenhouse: false).Applied);
        Assert.True(restored.AdvanceDay(57, isGreenhouse: false).Applied);
        Assert.Equal(57, restored.LastAdvancedDay);

        AssertInvalidSave(data with { LastAdvancedDay = -1 });
    }

    [Fact]
    public void CollectionSaveRoundTripPreservesFieldsVersionAndOrdering()
    {
        FruitTreeState apple = Tree(sapling: CropQuality.Gold, growth: 252,
            fruit: CropQuality.Gold, fruits: 2, planted: 5, tileX: 10, tileY: 20);
        FruitTreeState banana = Tree("banana", GreenhouseArea, 3, 4, CropQuality.Iridium,
            growth: 365, fruit: CropQuality.Iridium, fruits: 3, planted: 10);
        FruitTreeCollection collection = CollectionWith(apple, banana);

        FruitTreeCollectionSaveData data = collection.CaptureState();

        Assert.Equal(FruitTreeCollectionSaveData.CurrentVersion, data.Version);
        Assert.Equal(1, data.Version);
        Assert.NotNull(data.Trees);
        Assert.Equal(2, data.Trees.Length);
        Assert.Equal("farm", data.Trees[0].AreaId);
        Assert.Equal("apple", data.Trees[0].SpeciesId);
        Assert.Equal(20, data.Trees[0].TileY);
        Assert.Equal("greenhouse", data.Trees[1].AreaId);
        Assert.Equal("banana", data.Trees[1].SpeciesId);

        FruitTreeCollection restoredCollection = data.Restore(Catalog);

        Assert.Equal(2, restoredCollection.Count);
        AssertTreeMatches(apple, restoredCollection.Trees[0]);
        AssertTreeMatches(banana, restoredCollection.Trees[1]);

        FruitTreeCollectionSaveData roundTrip = restoredCollection.CaptureState();
        Assert.Equal(data.Trees.Length, roundTrip.Trees!.Length);
        Assert.Equal(data.Trees[0], roundTrip.Trees[0]);
        Assert.Equal(data.Trees[1], roundTrip.Trees[1]);

        FruitTreesSaveData embedded = data.ToEmbeddedSaveData();
        Assert.Equal(data.Version, embedded.Version);
        FruitTreeCollectionSaveData converted =
            FruitTreeCollectionSaveData.FromEmbeddedSaveData(embedded);
        Assert.Equal(2, converted.Restore(Catalog).Count);

        string json = JsonSerializer.Serialize(data);
        FruitTreeCollectionSaveData deserialized =
            JsonSerializer.Deserialize<FruitTreeCollectionSaveData>(json)!;
        Assert.Equal(FruitTreeCollectionSaveData.CurrentVersion, deserialized.Version);
        FruitTreeCollection jsonRestored = deserialized.Restore(Catalog);
        Assert.Equal(2, jsonRestored.Count);
        AssertTreeMatches(apple, jsonRestored.Trees[0]);
        AssertTreeMatches(banana, jsonRestored.Trees[1]);

        FruitTreeCollectionSaveData empty = FruitTreeCollection.Create().CaptureState();
        Assert.Empty(empty.Restore(Catalog).Trees);
        Assert.Equal(FruitTreeCollectionSaveData.CurrentVersion, empty.Version);
    }

    [Fact]
    public void CollectionSaveRejectsInvalidDocumentsAndOverlaps()
    {
        AssertInvalidSave(new FruitTreeCollectionSaveData { Version = 2 });
        AssertInvalidSave(new FruitTreeCollectionSaveData { Version = 0 });
        AssertInvalidSave(new FruitTreeCollectionSaveData { Trees = null });
        AssertInvalidSave(Save([null!]));
        AssertInvalidSave(Save(Entry() with { SpeciesId = "winterberry" }));
        AssertInvalidSave(Save(Entry() with { SpeciesId = "" }));
        AssertInvalidSave(Save(Entry() with { AreaId = "" }));
        AssertInvalidSave(Save(Entry() with { TileX = -1 }));
        AssertInvalidSave(Save(Entry() with { TileY = -1 }));
        AssertInvalidSave(Save(Entry() with { SaplingQuality = (CropQuality)4 }));
        AssertInvalidSave(Save(Entry() with { FruitQuality = (CropQuality)(-1) }));
        AssertInvalidSave(Save(Entry() with { GrowthProgress = -1 }));
        AssertInvalidSave(Save(Entry() with { AccumulatedFruits = 4 }));
        AssertInvalidSave(Save(Entry() with { AccumulatedFruits = -1 }));
        AssertInvalidSave(Save(Entry() with { PlantedDay = -1 }));
        AssertInvalidSave(Save(Entry(), Entry(speciesId: "banana")));
        AssertInvalidSave(Save(
            Entry(speciesId: "apple", growth: 0, tileX: 10, tileY: 10),
            Entry(speciesId: "banana", growth: 28, tileX: 11, tileY: 10)));

        FruitTreeSaveData[] tooMany = Enumerable.Range(0, FruitTreeRules.MaximumTrees + 1)
            .Select(index => Entry(tileX: index % 100, tileY: index / 100))
            .ToArray();
        AssertInvalidSave(Save(tooMany));

        FruitTreeCollectionSaveData adjacentMature = Save(
            Entry(speciesId: "apple", growth: 28, tileX: 10, tileY: 10),
            Entry(speciesId: "banana", growth: 28, tileX: 11, tileY: 10));
        Assert.Equal(2, adjacentMature.Restore(Catalog).Count);
    }

    [Fact]
    public void RestoreOrEmptyMigratesAbsentAndLegacyDocumentsToAnEmptyCollection()
    {
        Assert.Empty(FruitTreeCollectionSaveData.RestoreOrEmpty(null).Trees);

        var legacy = new FruitTreeCollectionSaveData
        {
            Version = 0,
            Trees = [Entry(speciesId: "unknown", tileX: -5, growth: -10)],
        };
        Assert.Empty(FruitTreeCollectionSaveData.RestoreOrEmpty(legacy).Trees);

        var current = Save(Entry());
        FruitTreeCollection restored =
            FruitTreeCollectionSaveData.RestoreOrEmpty(current);
        Assert.Single(restored.Trees);
        Assert.Equal("apple", restored.Trees[0].SpeciesId);

        Assert.Throws<InvalidDataException>(() =>
            FruitTreeCollectionSaveData.RestoreOrEmpty(
                new FruitTreeCollectionSaveData { Version = 2 }));
    }
}
