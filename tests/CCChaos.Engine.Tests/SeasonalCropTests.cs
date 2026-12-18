using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Prova a morte sazonal externa, a preservação da estufa e a expiração do fertilizante
/// usando o catálogo real e uma matriz sazonal explícita para as quatro viradas do ano.
/// </summary>
public sealed class SeasonalCropTests
{
    [Fact]
    public void OutdoorCropDiesAtWinterBoundaryWhileProtectedGreenhouseKeepsIt()
    {
        ItemCatalog items = FarmingTestData.Items();
        CropCatalog crops = FarmingTestData.Crops();
        FarmlandCatalog farmland = FarmingTestData.Farmland();
        FarmingMessages messages = FarmingTestData.Messages();
        FarmingSession session = FarmingSession.CreateStarting(items, crops, farmland, messages,
            lastProcessedDay: 83);
        CropDefinition crop = crops.Get("cropA");

        FarmTileState outdoor = new FarmTileState { IsTilled = true, IsWatered = true }
            .Plant(crop).WithFertilizer("fertilizerQualityBasic");
        FarmTileState indoor = new FarmTileState { IsTilled = true, IsWatered = true }.Plant(crop);
        session.State.SetTile("farm", 9, 20, outdoor, crops, farmland);
        session.State.SetTile("greenhouse", 4, 3, indoor, crops, farmland);

        int changed = session.AdvanceToDay(84,
            areaId => areaId == "greenhouse" ? AreaClimate.Protected : AreaClimate.Outdoor);

        Assert.Equal(2, changed);
        FarmTileState dead = session.State.GetTile("farm", 9, 20);
        Assert.True(dead.IsTilled);
        Assert.NotNull(dead.Crop);
        Assert.True(dead.Crop!.IsDead);
        Assert.Null(dead.FertilizerId);

        FarmTileState alive = session.State.GetTile("greenhouse", 4, 3);
        Assert.NotNull(alive.Crop);
        Assert.False(alive.Crop!.IsDead);
        Assert.Equal("cropA", alive.Crop.CropId);

        FarmingActionResult removed = session.UseTool("farm", 9, 20, FarmingItemIds.Pickaxe);
        Assert.True(removed.Succeeded);
        Assert.Equal(messages.CropRemoved, removed.Message);
        FarmTileState cleared = session.State.GetTile("farm", 9, 20);
        Assert.True(cleared.IsTilled);
        Assert.Null(cleared.Crop);
        Assert.Null(cleared.FertilizerId);

        FarmingActionResult reset = session.UseTool("farm", 9, 20, FarmingItemIds.Pickaxe);
        Assert.True(reset.Succeeded);
        Assert.Equal(messages.SoilReset, reset.Message);
        Assert.False(session.State.GetTile("farm", 9, 20).IsTilled);
    }

    [Fact]
    public void MatureReadyCropDiesAtAllowedSeasonBoundaryAndClearsFertilizer()
    {
        ItemCatalog items = FarmingTestData.Items();
        CropCatalog crops = FarmingTestData.Crops();
        FarmlandCatalog farmland = FarmingTestData.Farmland();
        FarmingMessages messages = FarmingTestData.Messages();
        CropDefinition crop = crops.Get("cropA");
        CropState mature = new()
        {
            CropId = crop.Id,
            Phase = crop.MaturePhase,
            DaysInPhase = crop.DaysInPhase[crop.MaturePhase],
        };
        Assert.True(crop.GrowsInSeason(1));

        FarmingSession summer = FarmingSession.CreateStarting(items, crops, farmland, messages,
            lastProcessedDay: 27);
        FarmTileState withFertilizer = new FarmTileState { IsTilled = true, Crop = mature }
            .WithFertilizer("fertilizerQualityBasic");
        summer.State.SetTile("farm", 9, 20, withFertilizer, crops, farmland);
        summer.AdvanceToDay(28, _ => AreaClimate.Outdoor);

        FarmTileState dead = summer.State.GetTile("farm", 9, 20);
        Assert.True(dead.IsTilled);
        Assert.NotNull(dead.Crop);
        Assert.True(dead.Crop!.IsDead);
        Assert.Null(dead.FertilizerId);

        FarmingSession winter = FarmingSession.CreateStarting(items, crops, farmland, messages,
            lastProcessedDay: 83);
        winter.State.SetTile("farm", 9, 20, withFertilizer, crops, farmland);
        winter.AdvanceToDay(84, _ => AreaClimate.Outdoor);
        FarmTileState winterDead = winter.State.GetTile("farm", 9, 20);
        Assert.NotNull(winterDead.Crop);
        Assert.True(winterDead.Crop!.IsDead);
        Assert.Null(winterDead.FertilizerId);
    }

    [Fact]
    public void EveryBoundaryKillsIncompatibleCropWhileKeepingStillGrowingCropAndItsFertilizer()
    {
        ItemCatalog items = FarmingTestData.Items();
        FarmlandCatalog farmland = FarmingTestData.Farmland();
        FarmingMessages messages = FarmingTestData.Messages();
        CropCatalog crops = SeasonalCatalog();
        (int PriorDay, int EventDay, string Dying, string Growing)[] transitions =
        [
            (27, 28, "dieSpring", "liveSpringSummer"),
            (55, 56, "dieSummer", "liveSummerFall"),
            (83, 84, "dieFall", "liveFallWinter"),
            (111, 112, "dieWinter", "liveWinterSpring"),
        ];

        foreach ((int priorDay, int eventDay, string dyingId, string growingId) in transitions)
        {
            FarmingSession session = FarmingSession.CreateStarting(items, crops, farmland, messages,
                lastProcessedDay: priorDay);
            FarmTileState dying = new FarmTileState { IsTilled = true }
                .Plant(crops.Get(dyingId)).WithFertilizer("fertilizerQualityBasic");
            FarmTileState growing = new FarmTileState { IsTilled = true }
                .Plant(crops.Get(growingId)).WithFertilizer("fertilizerSpeedQuality");
            FarmTileState empty = new FarmTileState { IsTilled = true }
                .WithFertilizer("fertilizerRetainingDeluxe");
            session.State.SetTile("farm", 9, 20, dying, crops, farmland);
            session.State.SetTile("farm", 10, 20, growing, crops, farmland);
            session.State.SetTile("farm", 11, 20, empty, crops, farmland);

            int changed = session.AdvanceToDay(eventDay, _ => AreaClimate.Outdoor);
            Assert.Equal(2, changed);

            FarmTileState dead = session.State.GetTile("farm", 9, 20);
            Assert.True(dead.IsTilled);
            Assert.NotNull(dead.Crop);
            Assert.True(dead.Crop!.IsDead);
            Assert.Null(dead.FertilizerId);

            FarmTileState alive = session.State.GetTile("farm", 10, 20);
            Assert.True(alive.IsTilled);
            Assert.NotNull(alive.Crop);
            Assert.False(alive.Crop!.IsDead);
            Assert.Equal(0, alive.Crop.Phase);
            Assert.Equal("fertilizerSpeedQuality", alive.FertilizerId);

            FarmTileState cleared = session.State.GetTile("farm", 11, 20);
            Assert.True(cleared.IsTilled);
            Assert.Null(cleared.Crop);
            Assert.Null(cleared.FertilizerId);

            int repeated = session.AdvanceToDay(eventDay, _ => AreaClimate.Outdoor);
            Assert.Equal(0, repeated);
            Assert.Equal(dead, session.State.GetTile("farm", 9, 20));
            Assert.Equal(alive, session.State.GetTile("farm", 10, 20));
            Assert.Equal(cleared, session.State.GetTile("farm", 11, 20));
        }
    }

    [Fact]
    public void MatureMultiSeasonCropDiesAtEveryBoundaryEvenWhenNextSeasonAllowsTheSpecies()
    {
        ItemCatalog items = FarmingTestData.Items();
        FarmlandCatalog farmland = FarmingTestData.Farmland();
        FarmingMessages messages = FarmingTestData.Messages();
        CropCatalog crops = SeasonalCatalog();

        foreach ((int priorDay, int eventDay, string growingId) in new[]
        {
            (27, 28, "liveSpringSummer"),
            (55, 56, "liveSummerFall"),
            (83, 84, "liveFallWinter"),
            (111, 112, "liveWinterSpring"),
        })
        {
            CropDefinition definition = crops.Get(growingId);
            Assert.True(definition.GrowsInSeason(GameDate.FromDayIndex(eventDay).SeasonIndex));
            CropState mature = new()
            {
                CropId = definition.Id,
                Phase = definition.MaturePhase,
                DaysInPhase = definition.DaysInPhase[definition.MaturePhase],
            };
            FarmTileState tile = new FarmTileState { IsTilled = true, Crop = mature }
                .WithFertilizer("fertilizerQualityBasic");
            FarmingSession session = FarmingSession.CreateStarting(items, crops, farmland, messages,
                lastProcessedDay: priorDay);
            session.State.SetTile("farm", 9, 20, tile, crops, farmland);

            session.AdvanceToDay(eventDay, _ => AreaClimate.Outdoor);

            FarmTileState dead = session.State.GetTile("farm", 9, 20);
            Assert.True(dead.IsTilled);
            Assert.NotNull(dead.Crop);
            Assert.True(dead.Crop!.IsDead);
            Assert.Null(dead.FertilizerId);
        }
    }

    [Fact]
    public void GreenhouseCropsAndFertilizerPersistAcrossAllFourSeasonBoundariesUntilExplicitUntill()
    {
        ItemCatalog items = FarmingTestData.Items();
        CropCatalog crops = FarmingTestData.Crops();
        FarmlandCatalog farmland = FarmingTestData.Farmland();
        FarmingMessages messages = FarmingTestData.Messages();
        CropDefinition definition = crops.Get("cropA");
        CropState mature = new()
        {
            CropId = definition.Id,
            Phase = definition.MaturePhase,
            DaysInPhase = definition.DaysInPhase[definition.MaturePhase],
        };
        FarmTileState growing = new FarmTileState { IsTilled = true }
            .Plant(definition).WithFertilizer("fertilizerRetainingDeluxe");
        FarmTileState matureFertilized = new FarmTileState { IsTilled = true, Crop = mature }
            .WithFertilizer("fertilizerQualityBasic");
        FarmTileState emptyFertilized = new FarmTileState { IsTilled = true }
            .WithFertilizer("fertilizerSpeedQuality");
        FarmingSession session = FarmingSession.CreateStarting(items, crops, farmland, messages);
        session.State.SetTile("greenhouse", 4, 3, growing, crops, farmland);
        session.State.SetTile("greenhouse", 5, 3, matureFertilized, crops, farmland);
        session.State.SetTile("greenhouse", 6, 3, emptyFertilized, crops, farmland);

        for (long day = 1; day <= 112; day++)
        {
            int changed = session.AdvanceToDay(day,
                areaId => areaId == "greenhouse" ? AreaClimate.Protected : AreaClimate.Outdoor);
            Assert.Equal(0, changed);
            if (day is 28 or 56 or 84 or 112)
            {
                Assert.Equal(growing, session.State.GetTile("greenhouse", 4, 3));
                Assert.Equal(matureFertilized, session.State.GetTile("greenhouse", 5, 3));
                Assert.Equal(emptyFertilized, session.State.GetTile("greenhouse", 6, 3));
            }
        }

        FarmingActionResult reset = session.UseTool("greenhouse", 6, 3, FarmingItemIds.Pickaxe);
        Assert.True(reset.Succeeded);
        Assert.Equal(messages.SoilReset, reset.Message);
        FarmTileState untilled = session.State.GetTile("greenhouse", 6, 3);
        Assert.False(untilled.IsTilled);
        Assert.Null(untilled.Crop);
        Assert.Null(untilled.FertilizerId);

        // A remoção explícita do solo não afeta as células vizinhas.
        Assert.Equal(growing, session.State.GetTile("greenhouse", 4, 3));
        Assert.Equal(matureFertilized, session.State.GetTile("greenhouse", 5, 3));
    }

    [Fact]
    public void SeasonalDeathAndFertilizerExpirySurviveSaveRoundTripAndRemainIdempotent()
    {
        ItemCatalog items = FarmingTestData.Items();
        CropCatalog crops = FarmingTestData.Crops();
        FarmlandCatalog farmland = FarmingTestData.Farmland();
        FarmingMessages messages = FarmingTestData.Messages();
        CropDefinition definition = crops.Get("cropA");
        CropState mature = new()
        {
            CropId = definition.Id,
            Phase = definition.MaturePhase,
            DaysInPhase = definition.DaysInPhase[definition.MaturePhase],
        };
        FarmingSession original = FarmingSession.CreateStarting(items, crops, farmland, messages,
            lastProcessedDay: 27);
        original.State.SetTile("farm", 9, 20,
            new FarmTileState { IsTilled = true }.Plant(definition)
                .WithFertilizer("fertilizerSpeedQuality"), crops, farmland);
        original.State.SetTile("farm", 10, 20,
            new FarmTileState { IsTilled = true, Crop = mature }
                .WithFertilizer("fertilizerQualityBasic"), crops, farmland);
        original.State.SetTile("farm", 11, 20,
            new FarmTileState { IsTilled = true }.WithFertilizer("fertilizerRetainingDeluxe"),
            crops, farmland);
        original.State.SetTile("greenhouse", 4, 3,
            new FarmTileState { IsTilled = true, Crop = mature }
                .WithFertilizer("fertilizerQualityDeluxe"), crops, farmland);

        FarmingStateSaveData before = original.State.CaptureState();
        FarmingSession restoredBefore = FarmingSession.Restore(before, items, crops, farmland, messages);
        Assert.Equal(27, restoredBefore.LastProcessedDay);
        restoredBefore.AdvanceToDay(28,
            areaId => areaId == "greenhouse" ? AreaClimate.Protected : AreaClimate.Outdoor);

        FarmTileState alive = restoredBefore.State.GetTile("farm", 9, 20);
        Assert.NotNull(alive.Crop);
        Assert.False(alive.Crop!.IsDead);
        Assert.Equal("fertilizerSpeedQuality", alive.FertilizerId);

        FarmTileState dead = restoredBefore.State.GetTile("farm", 10, 20);
        Assert.True(dead.IsTilled);
        Assert.NotNull(dead.Crop);
        Assert.True(dead.Crop!.IsDead);
        Assert.Null(dead.FertilizerId);

        FarmTileState empty = restoredBefore.State.GetTile("farm", 11, 20);
        Assert.True(empty.IsTilled);
        Assert.Null(empty.Crop);
        Assert.Null(empty.FertilizerId);

        FarmTileState greenhouse = restoredBefore.State.GetTile("greenhouse", 4, 3);
        Assert.NotNull(greenhouse.Crop);
        Assert.False(greenhouse.Crop!.IsDead);
        Assert.Equal("fertilizerQualityDeluxe", greenhouse.FertilizerId);

        FarmingStateSaveData after = restoredBefore.State.CaptureState();
        FarmingSession restoredAfter = FarmingSession.Restore(after, items, crops, farmland, messages);
        Assert.Equal(dead, restoredAfter.State.GetTile("farm", 10, 20));
        Assert.Equal(alive, restoredAfter.State.GetTile("farm", 9, 20));
        Assert.Equal(empty, restoredAfter.State.GetTile("farm", 11, 20));
        Assert.Equal(greenhouse, restoredAfter.State.GetTile("greenhouse", 4, 3));
        Assert.Equal(0, restoredAfter.AdvanceToDay(28,
            areaId => areaId == "greenhouse" ? AreaClimate.Protected : AreaClimate.Outdoor));

        Assert.True(restoredAfter.UseTool("farm", 10, 20, FarmingItemIds.Pickaxe).Succeeded);
        FarmTileState removed = restoredAfter.State.GetTile("farm", 10, 20);
        Assert.True(removed.IsTilled);
        Assert.Null(removed.Crop);
        Assert.Null(removed.FertilizerId);
    }

    [Fact]
    public void CatalogSeasonsRejectWinterAndAllowTheDocumentedOutdoorRange()
    {
        CropCatalog crops = FarmingTestData.Crops();
        CropDefinition cropA = crops.Get("cropA");
        CropDefinition cropB = crops.Get("cropB");

        foreach (CropDefinition crop in new[] { cropA, cropB })
        {
            Assert.True(crop.GrowsInSeason(0));
            Assert.True(crop.GrowsInSeason(1));
            Assert.True(crop.GrowsInSeason(2));
            Assert.False(crop.GrowsInSeason(3));
        }
    }

    private static CropCatalog SeasonalCatalog()
    {
        const string json = """
        {
          "crops": [
            { "id": "dieSpring", "displayName": "Morre na primavera", "seedItemId": "dieSpringSeed", "produceItemId": "dieSpringProduce", "daysInPhase": [1, 1, 2], "atlasFrames": [2, 3, 4], "seasons": ["spring"] },
            { "id": "dieSummer", "displayName": "Morre no verão", "seedItemId": "dieSummerSeed", "produceItemId": "dieSummerProduce", "daysInPhase": [1, 1, 2], "atlasFrames": [2, 3, 4], "seasons": ["summer"] },
            { "id": "dieFall", "displayName": "Morre no outono", "seedItemId": "dieFallSeed", "produceItemId": "dieFallProduce", "daysInPhase": [1, 1, 2], "atlasFrames": [2, 3, 4], "seasons": ["fall"] },
            { "id": "dieWinter", "displayName": "Morre no inverno", "seedItemId": "dieWinterSeed", "produceItemId": "dieWinterProduce", "daysInPhase": [1, 1, 2], "atlasFrames": [2, 3, 4], "seasons": ["winter"] },
            { "id": "liveSpringSummer", "displayName": "Primavera e verão", "seedItemId": "liveSpringSummerSeed", "produceItemId": "liveSpringSummerProduce", "daysInPhase": [1, 1, 2], "atlasFrames": [2, 3, 4], "seasons": ["spring", "summer"] },
            { "id": "liveSummerFall", "displayName": "Verão e outono", "seedItemId": "liveSummerFallSeed", "produceItemId": "liveSummerFallProduce", "daysInPhase": [1, 1, 2], "atlasFrames": [2, 3, 4], "seasons": ["summer", "fall"] },
            { "id": "liveFallWinter", "displayName": "Outono e inverno", "seedItemId": "liveFallWinterSeed", "produceItemId": "liveFallWinterProduce", "daysInPhase": [1, 1, 2], "atlasFrames": [2, 3, 4], "seasons": ["fall", "winter"] },
            { "id": "liveWinterSpring", "displayName": "Inverno e primavera", "seedItemId": "liveWinterSpringSeed", "produceItemId": "liveWinterSpringProduce", "daysInPhase": [1, 1, 2], "atlasFrames": [2, 3, 4], "seasons": ["winter", "spring"] }
          ]
        }
        """;
        return FarmingTestData.Read(json, CropCatalog.ReadDocument);
    }
}
