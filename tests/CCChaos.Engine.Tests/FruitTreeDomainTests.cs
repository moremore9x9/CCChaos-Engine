using CCChaos.Game.Farming;
using CCChaos.Game.Farming.FruitTrees;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class FruitTreeDomainTests
{
    private const string Farm = "farm";
    private const string Greenhouse = "greenhouse";

    private static FruitTreeCatalog Catalog => FruitTreeCatalog.Default;

    private static FruitTreeDefinition Definition(string id) => Catalog.Get(id);

    private static FruitTreeState State(string speciesId = "apple", CropQuality sapling = CropQuality.Normal,
        int growth = 0, CropQuality fruit = CropQuality.Normal, int fruits = 0, long planted = 0,
        string areaId = Farm, int tileX = 10, int tileY = 10) =>
        new(Definition(speciesId), areaId, tileX, tileY, sapling, growth, fruit, fruits, planted);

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

    private static FruitTreesSaveData Save(params FruitTreeSaveData[] trees) => new() { Trees = trees };

    private static void AssertInvalidSave(FruitTreesSaveData data) =>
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
    public void CatalogContainsExactlyTheEightStableSpeciesAndSeasons()
    {
        string[] expectedIds =
        [
            "apricot", "cherry", "banana", "mango", "orange", "peach", "apple", "pomegranate",
        ];
        FruitTreeSeason[] expectedSeasons =
        [
            FruitTreeSeason.Spring, FruitTreeSeason.Spring,
            FruitTreeSeason.Summer, FruitTreeSeason.Summer,
            FruitTreeSeason.Summer, FruitTreeSeason.Summer,
            FruitTreeSeason.Fall, FruitTreeSeason.Fall,
        ];

        Assert.Equal(FruitTreeCatalog.SpeciesCount, Catalog.Count);
        Assert.Equal(expectedIds, Catalog.All.Select(definition => definition.Id).ToArray());
        for (int index = 0; index < expectedIds.Length; index++)
        {
            FruitTreeDefinition definition = Catalog.Get(expectedIds[index]);
            Assert.Same(definition, Catalog.All[index]);
            Assert.Equal(expectedSeasons[index], definition.Season);
            Assert.False(string.IsNullOrWhiteSpace(definition.DisplayName));
            Assert.Equal(expectedIds[index], definition.ProduceItemId);
            Assert.Equal(expectedIds[index] + "Sapling", definition.SaplingItemId);
            Assert.Equal("wood", definition.WoodItemId);
        }

        Assert.True(Catalog.TryGet("apple", out FruitTreeDefinition? apple));
        Assert.Equal("Maçã", apple!.DisplayName);
        Assert.False(Catalog.TryGet("winterberry", out _));
        Assert.Throws<InvalidDataException>(() => Catalog.Get("winterberry"));
    }

    [Fact]
    public void CatalogRejectsEmptyDuplicateAndExtraSpecies()
    {
        FruitTreeDefinition[] definitions = Catalog.All.ToArray();

        Assert.Throws<ArgumentException>(() => FruitTreeCatalog.FromDefinitions([]));

        FruitTreeDefinition[] duplicate = definitions.ToArray();
        duplicate[7] = duplicate[7] with { Id = duplicate[0].Id };
        Assert.Throws<ArgumentException>(() => FruitTreeCatalog.FromDefinitions(duplicate));

        FruitTreeDefinition[] emptyId = definitions.ToArray();
        emptyId[0] = emptyId[0] with { Id = "" };
        Assert.Throws<ArgumentException>(() => FruitTreeCatalog.FromDefinitions(emptyId));

        FruitTreeDefinition[] extra = [.. definitions, definitions[0] with { Id = "extra" }];
        Assert.Throws<ArgumentException>(() => FruitTreeCatalog.FromDefinitions(extra));
    }

    [Fact]
    public void GrowthUsesFourSevenUnitStagesAndMaturesAtTwentyEight()
    {
        Assert.Equal(0, FruitTreeRules.Stage(0));
        Assert.Equal(0, FruitTreeRules.Stage(6));
        Assert.Equal(1, FruitTreeRules.Stage(7));
        Assert.Equal(1, FruitTreeRules.Stage(13));
        Assert.Equal(2, FruitTreeRules.Stage(14));
        Assert.Equal(2, FruitTreeRules.Stage(20));
        Assert.Equal(3, FruitTreeRules.Stage(21));
        Assert.Equal(3, FruitTreeRules.Stage(27));
        Assert.Equal(3, FruitTreeRules.Stage(28));

        Assert.False(FruitTreeRules.IsMature(0));
        Assert.False(FruitTreeRules.IsMature(27));
        Assert.True(FruitTreeRules.IsMature(28));
        Assert.Equal(28, FruitTreeRules.BaseGrowthUnits);
        Assert.Equal(7, FruitTreeRules.GrowthUnitsPerStage);

        FruitTreeState fresh = FruitTreeState.Plant(Definition("apple"), CropQuality.Normal,
            Farm, 10, 10, 0);
        Assert.Equal(0, fresh.Stage);
        Assert.False(fresh.IsMature);
        Assert.Equal(28, fresh.DaysToMaturity);

        for (int day = 0; day < 27; day++)
            Assert.False(fresh.AdvanceDay(FruitTreeSeason.Fall, inGreenhouse: false));
        Assert.False(fresh.IsMature);
        Assert.Equal(27, fresh.GrowthProgress);

        Assert.True(fresh.AdvanceDay(FruitTreeSeason.Fall, inGreenhouse: false));
        Assert.True(fresh.IsMature);
        Assert.Equal(28, fresh.GrowthProgress);
        Assert.Equal(0, fresh.DaysToMaturity);
    }

    [Theory]
    [InlineData(CropQuality.Normal, 1, 28)]
    [InlineData(CropQuality.Silver, 2, 14)]
    [InlineData(CropQuality.Gold, 3, 10)]
    [InlineData(CropQuality.Iridium, 5, 6)]
    public void SaplingQualityMultipliesDailyGrowth(CropQuality quality, int multiplier,
        int daysToMaturity)
    {
        FruitTreeState tree = State(sapling: quality);

        Assert.Equal(multiplier, tree.GrowthMultiplier);
        Assert.Equal(daysToMaturity, tree.DaysToMaturity);
        Assert.False(tree.AdvanceDay(FruitTreeSeason.Spring, inGreenhouse: true));
        Assert.Equal(multiplier, tree.GrowthProgress);
    }

    [Fact]
    public void IridiumSaplingReachesIridiumFruitAfterSeventyThreeDays()
    {
        FruitTreeState tree = State(sapling: CropQuality.Iridium);

        for (int day = 0; day < 72; day++)
            tree.AdvanceDay(FruitTreeSeason.Fall, inGreenhouse: true);

        Assert.Equal(360, tree.GrowthProgress);
        Assert.Equal(332, tree.AgeProgress);
        Assert.Equal(CropQuality.Gold, tree.FruitQuality);
        Assert.NotEqual(CropQuality.Iridium, tree.FruitQuality);

        Assert.False(tree.AdvanceDay(FruitTreeSeason.Fall, inGreenhouse: true));
        Assert.Equal(365, tree.GrowthProgress);
        Assert.Equal(337, tree.AgeProgress);
        Assert.Equal(CropQuality.Iridium, tree.FruitQuality);

        FruitTreeHarvest harvest = tree.Collect();
        Assert.True(harvest.Succeeded);
        Assert.Equal(3, harvest.Quantity);
        Assert.Equal(CropQuality.Iridium, harvest.Quality);
    }

    [Theory]
    [InlineData(0, CropQuality.Normal)]
    [InlineData(111, CropQuality.Normal)]
    [InlineData(112, CropQuality.Silver)]
    [InlineData(223, CropQuality.Silver)]
    [InlineData(224, CropQuality.Gold)]
    [InlineData(335, CropQuality.Gold)]
    [InlineData(336, CropQuality.Iridium)]
    [InlineData(337, CropQuality.Iridium)]
    public void FruitQualityUsesExactAgeThresholds(int ageProgress, CropQuality expected)
    {
        Assert.Equal(expected, FruitTreeRules.FruitQualityForAge(ageProgress));
    }

    [Fact]
    public void FruitQualityProgressDiscountsTheBaseTwentyEightUnits()
    {
        Assert.Equal(CropQuality.Normal, FruitTreeRules.FruitQualityForProgress(27));
        Assert.Equal(CropQuality.Normal, FruitTreeRules.FruitQualityForProgress(28));
        Assert.Equal(CropQuality.Normal, FruitTreeRules.FruitQualityForProgress(139));
        Assert.Equal(CropQuality.Silver, FruitTreeRules.FruitQualityForProgress(140));
        Assert.Equal(CropQuality.Silver, FruitTreeRules.FruitQualityForProgress(251));
        Assert.Equal(CropQuality.Gold, FruitTreeRules.FruitQualityForProgress(252));
        Assert.Equal(CropQuality.Gold, FruitTreeRules.FruitQualityForProgress(363));
        Assert.Equal(CropQuality.Iridium, FruitTreeRules.FruitQualityForProgress(364));
        Assert.Throws<ArgumentOutOfRangeException>(() => FruitTreeRules.FruitQualityForAge(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => FruitTreeRules.FruitQualityForProgress(-1));
    }

    [Fact]
    public void MatureTreeProducesOnlyInItsSeasonOrGreenhouse()
    {
        FruitTreeState tree = State("apple", growth: 28);

        Assert.False(tree.AdvanceDay(FruitTreeSeason.Summer, inGreenhouse: false));
        Assert.Equal(0, tree.AccumulatedFruits);
        Assert.Equal(29, tree.GrowthProgress);

        Assert.True(tree.AdvanceDay(FruitTreeSeason.Fall, inGreenhouse: false));
        Assert.Equal(1, tree.AccumulatedFruits);

        Assert.False(tree.AdvanceDay(FruitTreeSeason.Winter, inGreenhouse: false));
        Assert.Equal(1, tree.AccumulatedFruits);

        Assert.True(tree.AdvanceDay(FruitTreeSeason.Winter, inGreenhouse: true));
        Assert.Equal(2, tree.AccumulatedFruits);
    }

    [Fact]
    public void ProductionCapsAtThreeAndResumesAfterCollection()
    {
        FruitTreeState tree = State(growth: 28);

        Assert.True(tree.AdvanceDay(FruitTreeSeason.Fall, inGreenhouse: true));
        Assert.True(tree.AdvanceDay(FruitTreeSeason.Fall, inGreenhouse: true));
        Assert.True(tree.AdvanceDay(FruitTreeSeason.Fall, inGreenhouse: true));
        Assert.False(tree.AdvanceDay(FruitTreeSeason.Fall, inGreenhouse: true));
        Assert.Equal(3, tree.AccumulatedFruits);

        FruitTreeHarvest harvest = tree.Collect();
        Assert.True(harvest.Succeeded);
        Assert.Equal(3, harvest.Quantity);

        Assert.True(tree.AdvanceDay(FruitTreeSeason.Fall, inGreenhouse: true));
        Assert.Equal(1, tree.AccumulatedFruits);
    }

    [Fact]
    public void CollectReturnsQuantityAndQualityAtomicallyAndEmptyCollectDoesNotMutate()
    {
        FruitTreeState tree = State(growth: 252, fruit: CropQuality.Gold, fruits: 2);
        int growthBefore = tree.GrowthProgress;

        FruitTreeHarvest harvest = tree.Collect();

        Assert.True(harvest.Succeeded);
        Assert.Equal(2, harvest.Quantity);
        Assert.Equal(CropQuality.Gold, harvest.Quality);
        Assert.Equal(0, tree.AccumulatedFruits);
        Assert.Equal(growthBefore, tree.GrowthProgress);
        Assert.Equal(CropQuality.Gold, tree.FruitQuality);

        FruitTreeHarvest empty = tree.Collect();
        Assert.False(empty.Succeeded);
        Assert.Equal(0, empty.Quantity);
        Assert.Equal(0, tree.AccumulatedFruits);
        Assert.Equal(growthBefore, tree.GrowthProgress);
        Assert.Equal(CropQuality.Gold, tree.FruitQuality);
    }

    [Fact]
    public void SaveRoundTripPreservesQualityProgressFruitsAndPlantingDay()
    {
        FruitTreeState apple = State("apple", CropQuality.Gold, 252, CropQuality.Gold, 2, 5,
            Farm, 10, 20);
        FruitTreeState banana = State("banana", CropQuality.Iridium, 365, CropQuality.Iridium,
            3, 10, Greenhouse, 3, 4);

        FruitTreesSaveData data = FruitTreesSaveData.Capture([apple, banana]);

        Assert.Equal(FruitTreesSaveData.CurrentVersion, data.Version);
        Assert.NotNull(data.Trees);
        Assert.Equal(2, data.Trees.Length);
        Assert.Equal("farm", data.Trees[0].AreaId);
        Assert.Equal("apple", data.Trees[0].SpeciesId);
        Assert.Equal("greenhouse", data.Trees[1].AreaId);

        FruitTreeState[] restored = data.Restore(Catalog);
        Assert.Equal(2, restored.Length);
        AssertTreeMatches(apple, restored[0]);
        AssertTreeMatches(banana, restored[1]);

        FruitTreesSaveData empty = FruitTreesSaveData.Capture([]);
        Assert.Empty(empty.Restore(Catalog));
    }

    [Fact]
    public void SaveRejectsInvalidDocuments()
    {
        AssertInvalidSave(new FruitTreesSaveData { Version = FruitTreesSaveData.CurrentVersion + 1 });
        AssertInvalidSave(new FruitTreesSaveData { Trees = null });
        AssertInvalidSave(Save([null!]));
        AssertInvalidSave(Save(Entry() with { AreaId = "" }));
        AssertInvalidSave(Save(Entry() with { SpeciesId = "winterberry" }));
        AssertInvalidSave(Save(Entry() with { TileX = -1 }));
        AssertInvalidSave(Save(Entry() with { TileY = -1 }));
        AssertInvalidSave(Save(Entry() with { SaplingQuality = (CropQuality)4 }));
        AssertInvalidSave(Save(Entry() with { FruitQuality = (CropQuality)(-1) }));
        AssertInvalidSave(Save(Entry() with { GrowthProgress = -1 }));
        AssertInvalidSave(Save(Entry() with { AccumulatedFruits = 4 }));
        AssertInvalidSave(Save(Entry() with { PlantedDay = -1 }));
        AssertInvalidSave(Save(Entry(), Entry(speciesId: "banana")));

        FruitTreeSaveData[] tooMany = Enumerable.Range(0, FruitTreesSaveData.MaximumTrees + 1)
            .Select(index => Entry(tileX: index % 100, tileY: index / 100))
            .ToArray();
        AssertInvalidSave(Save(tooMany));
    }

    [Fact]
    public void PlantingRequiresACenterAndAFreeThreeByThreeFootprint()
    {
        Assert.True(FruitTreeRules.CanPlantAt(Farm, 10, 10, [], []));
        Assert.False(FruitTreeRules.CanPlantAt(Farm, 0, 0, [], []));
        Assert.False(FruitTreeRules.CanPlantAt(Farm, 10, 10, [],
            [new FruitTreeTile(Farm, 10, 10)]));
        Assert.False(FruitTreeRules.CanPlantAt(Farm, 10, 10, [],
            [new FruitTreeTile(Farm, 9, 9)]));
        Assert.True(FruitTreeRules.CanPlantAt(Farm, 10, 10, [],
            [new FruitTreeTile(Greenhouse, 10, 10)]));

        FruitTreeState immature = FruitTreeState.Plant(Definition("apple"), CropQuality.Normal,
            Farm, 13, 10, 0);
        FruitTreeState adjacentImmature = FruitTreeState.Plant(Definition("apple"),
            CropQuality.Normal, Farm, 12, 10, 0);
        FruitTreeState mature = State(growth: 28, tileX: 12, tileY: 10);

        Assert.Equal(9, immature.OccupiedTiles.Count);
        Assert.True(FruitTreeRules.CanPlantAt(Farm, 10, 10, [immature], []));
        Assert.False(FruitTreeRules.CanPlantAt(Farm, 10, 10, [adjacentImmature], []));
        Assert.True(FruitTreeRules.CanPlantAt(Farm, 10, 10, [mature], []));
        Assert.False(FruitTreeRules.CanPlantAt(Farm, 11, 10, [mature], []));

        Assert.True(FruitTreeRules.Occupies(immature, new FruitTreeTile(Farm, 12, 9)));
        Assert.False(FruitTreeRules.Occupies(mature, new FruitTreeTile(Farm, 11, 10)));
        Assert.True(FruitTreeRules.Occupies(mature, new FruitTreeTile(Farm, 12, 10)));
        Assert.False(FruitTreeRules.Occupies(mature, new FruitTreeTile(Greenhouse, 12, 10)));
        Assert.Single(mature.OccupiedTiles);
    }

    [Fact]
    public void MatureCandidateOnlyNeedsItsCenterWhileImmatureNeighborReservesThreeByThree()
    {
        FruitTreeState matureCandidate = State(growth: 28);
        FruitTreeState matureNeighbor = State(growth: 28, tileX: 11);
        FruitTreeState immatureNeighbor = State(growth: 0, tileX: 11);

        Assert.True(FruitTreeRules.CanPlantAt(matureCandidate, [matureNeighbor], []));
        Assert.False(FruitTreeRules.CanPlantAt(matureCandidate, [immatureNeighbor], []));
        Assert.False(FruitTreeRules.CanPlantAt(State(growth: 0), [matureNeighbor], []));
    }

    [Fact]
    public void AxeRemovalReturnsWoodAndOneSpeciesSaplingWithCurrentQuality()
    {
        FruitTreeState mature = State(sapling: CropQuality.Silver, growth: 252,
            fruit: CropQuality.Gold, fruits: 2);

        FruitTreeRemovalResult axe = FruitTreeRules.Remove(mature, FruitTreeRules.AxeItemId);

        Assert.True(axe.Succeeded);
        Assert.Equal(2, axe.Rewards.Count);
        Assert.Equal(2, axe.Rewards.Select(reward => reward.ItemId).Distinct().Count());
        FruitTreeItemReward wood = axe.Rewards.Single(reward => reward.ItemId == "wood");
        Assert.Equal(1, wood.Quantity);
        Assert.Equal(CropQuality.Normal, wood.Quality);
        FruitTreeItemReward sapling = axe.Rewards.Single(reward =>
            reward.ItemId == Definition("apple").SaplingItemId);
        Assert.Equal(1, sapling.Quantity);
        Assert.Equal(CropQuality.Gold, sapling.Quality);

        Assert.Equal(CropQuality.Silver, FruitTreeRules.Remove(mature, FruitTreeRules.HoeItemId)
            .Rewards.Single().Quality);
        Assert.False(FruitTreeRules.Remove(mature, "pickaxe").Succeeded);
        Assert.Empty(FruitTreeRules.Remove(mature, "pickaxe").Rewards);
        Assert.False(FruitTreeRules.Remove(mature, null).Succeeded);

        FruitTreeState firstStage = State(sapling: CropQuality.Silver, growth: 6,
            fruit: CropQuality.Gold);
        FruitTreeRemovalResult firstStageAxe = FruitTreeRules.RemoveWithAxe(firstStage);
        FruitTreeItemReward firstStageSapling = Assert.Single(firstStageAxe.Rewards);
        Assert.Equal(Definition("apple").SaplingItemId, firstStageSapling.ItemId);
        Assert.Equal(CropQuality.Silver, firstStageSapling.Quality);

        FruitTreeState secondStage = State(sapling: CropQuality.Silver, growth: 7,
            fruit: CropQuality.Gold);
        Assert.Equal(CropQuality.Gold,
            FruitTreeRules.RemoveWithAxe(secondStage).Rewards.Single(reward =>
                reward.ItemId == Definition("apple").SaplingItemId).Quality);
    }

    [Fact]
    public void HoeRemovalReturnsOnlyTheSaplingAndPreservesItsQuality()
    {
        FruitTreeState tree = State(sapling: CropQuality.Iridium, growth: 252,
            fruit: CropQuality.Gold);

        FruitTreeRemovalResult result = FruitTreeRules.RemoveWithHoe(tree);

        Assert.True(result.Succeeded);
        Assert.Single(result.Rewards);
        Assert.Equal(Definition("apple").SaplingItemId, result.Rewards[0].ItemId);
        Assert.Equal(1, result.Rewards[0].Quantity);
        Assert.Equal(CropQuality.Iridium, result.Rewards[0].Quality);
    }

    [Fact]
    public void StateRejectsInvalidInputs()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => State(growth: -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => State(fruits: 4));
        Assert.Throws<ArgumentOutOfRangeException>(() => State(sapling: (CropQuality)4));
        Assert.Throws<ArgumentOutOfRangeException>(() => State(fruit: (CropQuality)4));
        Assert.Throws<ArgumentOutOfRangeException>(() => State(planted: -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => State(tileX: -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => State(tileY: -1));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            FruitTreeRules.GrowthMultiplier((CropQuality)4));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            State().AdvanceDay((FruitTreeSeason)4, inGreenhouse: true));
    }
}
