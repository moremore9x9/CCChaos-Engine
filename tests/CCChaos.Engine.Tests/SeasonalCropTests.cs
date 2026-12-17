using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Prova a morte sazonal externa e a preservação da estufa usando o catálogo real. A
/// virada de outono para inverno é o limite coberto; o fertilizante do tile morto sai
/// junto, enquanto a cultura protegida continua.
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
    public void MatureCropSurvivesIntoAnAllowedSeasonAndDiesOutOfSeason()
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

        FarmingSession summer = FarmingSession.CreateStarting(items, crops, farmland, messages,
            lastProcessedDay: 27);
        summer.State.SetTile("farm", 9, 20,
            new FarmTileState { IsTilled = true, Crop = mature }, crops, farmland);
        summer.AdvanceToDay(28, _ => AreaClimate.Outdoor);
        FarmTileState alive = summer.State.GetTile("farm", 9, 20);
        Assert.NotNull(alive.Crop);
        Assert.False(alive.Crop!.IsDead);

        FarmTileState withFertilizer = new FarmTileState { IsTilled = true, Crop = mature }
            .WithFertilizer("fertilizerQualityBasic");
        FarmingSession winter = FarmingSession.CreateStarting(items, crops, farmland, messages,
            lastProcessedDay: 83);
        winter.State.SetTile("farm", 9, 20, withFertilizer, crops, farmland);
        winter.AdvanceToDay(84, _ => AreaClimate.Outdoor);
        FarmTileState dead = winter.State.GetTile("farm", 9, 20);
        Assert.NotNull(dead.Crop);
        Assert.True(dead.Crop!.IsDead);
        Assert.Null(dead.FertilizerId);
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
}
