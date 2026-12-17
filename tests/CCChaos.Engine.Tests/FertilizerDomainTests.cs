using CCChaos.Game.Farming;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class FertilizerDomainTests
{
    [Fact]
    public void CatalogDefinesExactlyNineFertilizers()
    {
        Assert.Equal(9, FertilizerCatalog.All.Count);
        Assert.Equal(9, FertilizerCatalog.All.Select(entry => entry.Id).Distinct(StringComparer.Ordinal).Count());
        Assert.All(FertilizerCatalog.All, entry => Assert.DoesNotContain('.', entry.Id));
        Assert.Equal(10, FertilizerCatalog.SpeedPercent("fertilizerSpeedBasic"));
        Assert.Equal(25, FertilizerCatalog.SpeedPercent("fertilizerSpeedQuality"));
        Assert.Equal(33, FertilizerCatalog.SpeedPercent("fertilizerSpeedDeluxe"));
        Assert.Equal(33, FertilizerCatalog.RetentionPercent("fertilizerRetainingBasic"));
        Assert.Equal(66, FertilizerCatalog.RetentionPercent("fertilizerRetainingQuality"));
        Assert.Equal(100, FertilizerCatalog.RetentionPercent("fertilizerRetainingDeluxe"));
        Assert.True(FertilizerCatalog.RequiresPreEmergence("fertilizerQualityBasic"));
        Assert.True(FertilizerCatalog.RequiresPreEmergence("fertilizerQualityQuality"));
        Assert.False(FertilizerCatalog.RequiresPreEmergence("fertilizerQualityDeluxe"));
    }

    [Fact]
    public void SpeedBudgetUsesCeilingAndNeverReducesAPhaseBelowOneDay()
    {
        CropDefinition crop = new("test", "Teste", "seed", "produce", [2, 2, 2], [2, 3, 4],
            regrowDays: null, regrowAtlasFrame: null, totalGrowthDays: 6);

        Assert.Equal([2, 2, 2], FarmingGrowth.EffectivePhaseDays(crop, null));
        Assert.Equal([2, 2, 2], FarmingGrowth.EffectivePhaseDays(crop, "fertilizerSpeedBasic"));
        Assert.Equal([1, 2, 2], FarmingGrowth.EffectivePhaseDays(crop, "fertilizerSpeedQuality"));
        Assert.Equal([1, 2, 2], FarmingGrowth.EffectivePhaseDays(crop, "fertilizerSpeedDeluxe"));
    }

    [Fact]
    public void SpeedMakesMaturityReachTheEffectiveMatureDuration()
    {
        CropDefinition crop = new("test", "Teste", "seed", "produce", [1, 1, 2], [2, 3, 4],
            regrowDays: null, regrowAtlasFrame: null, totalGrowthDays: 4);
        CropState state = CropState.Plant(crop);

        state = FarmingGrowth.Advance(state, crop, "fertilizerSpeedDeluxe");

        Assert.Equal(1, state.Phase);
        Assert.False(FarmingGrowth.IsMature(state, crop, "fertilizerSpeedDeluxe"));
        state = new CropState { CropId = "test", Phase = 2, DaysInPhase = 1 };
        Assert.True(FarmingGrowth.IsMature(state, crop, "fertilizerSpeedDeluxe"));
        Assert.False(FarmingGrowth.IsMature(state, crop, null));
    }

    [Fact]
    public void ApplyFertilizerConsumesOnlyOnSuccessAndRejectsSecondApplication()
    {
        ItemCatalog items = FarmingTestData.Items();
        FarmingMessages messages = LoadMessages();
        Inventory inventory = Inventory.CreateStarting(items, includeSword: false);
        Assert.Equal(1, inventory.Add("fertilizerQualityBasic", 1, items));

        var tile = new FarmTileState { IsTilled = true };
        FarmingActionResult applied = FarmingActions.ApplyFertilizer(tile, "fertilizerQualityBasic",
            inventory, items, messages);
        Assert.True(applied.Succeeded);
        Assert.Equal("fertilizerQualityBasic", applied.Tile.FertilizerId);
        Assert.Equal(0, inventory.Count("fertilizerQualityBasic"));

        FarmingActionResult again = FarmingActions.ApplyFertilizer(applied.Tile, "fertilizerQualityBasic",
            inventory, items, messages);
        Assert.Equal(FarmingActionStatus.AlreadyFertilized, again.Status);
    }

    [Fact]
    public void InvalidApplicationDoesNotConsumeTheItem()
    {
        ItemCatalog items = FarmingTestData.Items();
        FarmingMessages messages = LoadMessages();
        Inventory inventory = Inventory.CreateStarting(items, includeSword: false);
        Assert.Equal(1, inventory.Add("fertilizerQualityBasic", 1, items));

        FarmingActionResult untilled = FarmingActions.ApplyFertilizer(FarmTileState.Untilled,
            "fertilizerQualityBasic", inventory, items, messages);
        Assert.Equal(FarmingActionStatus.NotTilled, untilled.Status);
        Assert.Equal(1, inventory.Count("fertilizerQualityBasic"));

        CropDefinition crop = FarmingTestData.Crops().Get("cropA");
        var emerged = new FarmTileState
        {
            IsTilled = true,
            Crop = new CropState { CropId = crop.Id, Phase = 1, DaysInPhase = 0 },
        };
        FarmingActionResult late = FarmingActions.ApplyFertilizer(emerged, "fertilizerQualityBasic",
            inventory, items, messages);
        Assert.Equal(FarmingActionStatus.CannotFertilize, late.Status);
        Assert.Equal(1, inventory.Count("fertilizerQualityBasic"));
    }

    [Fact]
    public void DeluxeQualityFertilizerCanBeAppliedToAnEmergedCrop()
    {
        ItemCatalog items = FarmingTestData.Items();
        FarmingMessages messages = LoadMessages();
        Inventory inventory = Inventory.CreateStarting(items, includeSword: false);
        Assert.Equal(1, inventory.Add("fertilizerQualityDeluxe", 1, items));
        CropDefinition crop = FarmingTestData.Crops().Get("cropA");
        var tile = new FarmTileState
        {
            IsTilled = true,
            IsWatered = true,
            Crop = new CropState { CropId = crop.Id, Phase = 1, DaysInPhase = 1 },
        };

        FarmingActionResult applied = FarmingActions.ApplyFertilizer(tile, "fertilizerQualityDeluxe",
            inventory, items, messages);

        Assert.True(applied.Succeeded);
        Assert.Equal("fertilizerQualityDeluxe", applied.Tile.FertilizerId);
        Assert.Equal(0, inventory.Count("fertilizerQualityDeluxe"));
    }

    [Fact]
    public void RetainingWaterIsDeterministicAndFullyRetainsAtDeluxe()
    {
        bool first = FarmingGrowth.RetainsWater("farm", 9, 20, 4, "fertilizerRetainingQuality");
        bool second = FarmingGrowth.RetainsWater("farm", 9, 20, 4, "fertilizerRetainingQuality");
        Assert.Equal(first, second);
        Assert.False(FarmingGrowth.RetainsWater("farm", 9, 20, 4, null));
        Assert.False(FarmingGrowth.RetainsWater("farm", 9, 20, 4, "fertilizerSpeedBasic"));
        Assert.True(FarmingGrowth.RetainsWater("farm", 9, 20, 4, "fertilizerRetainingDeluxe"));
    }

    [Fact]
    public void FertilizerSurvivesAFarmingStateSaveRoundTrip()
    {
        ItemCatalog items = FarmingTestData.Items();
        CropCatalog crops = FarmingTestData.Crops();
        FarmlandCatalog farmland = FarmingTestData.Farmland();
        FarmingState state = FarmingState.CreateStarting(items, lastProcessedDay: 3, includeSword: false);
        var tile = new FarmTileState { IsTilled = true, IsWatered = true };
        state.SetTile("farm", 9, 20, tile.WithFertilizer("fertilizerSpeedQuality"), crops, farmland);

        FarmingStateSaveData saved = state.CaptureState();
        FarmingState restored = FarmingState.Restore(saved, items, crops, farmland);
        FarmTileState restoredTile = restored.GetTile("farm", 9, 20);

        Assert.Equal("fertilizerSpeedQuality", restoredTile.FertilizerId);
        Assert.True(restoredTile.IsWatered);
    }

    [Fact]
    public void UnknownFertilizerIsRejected()
    {
        Assert.False(FertilizerCatalog.TryGet("missing", out _));
        Assert.Throws<InvalidDataException>(() => new FarmTileState { IsTilled = true }
            .WithFertilizer("missing"));
    }

    [Fact]
    public void FertilizerQualityParticipatesInHarvestRoll()
    {
        ItemCatalog items = FarmingTestData.Items();
        CropCatalog crops = FarmingTestData.Crops();
        FarmlandCatalog farmland = FarmingTestData.Farmland();
        FarmingMessages messages = LoadMessages();
        CropDefinition crop = crops.Get("cropA");
        CropQuality expected = CropQuality.Normal;
        int targetX = -1;
        int targetY = -1;
        for (int y = 20; y < 30 && targetX < 0; y++)
        {
            for (int x = 9; x < 20; x++)
            {
                CropQuality without = CropQualityPolicy.Select(FarmingSkill.Level, CropQuality.Normal,
                    FarmingQualityRandom.CreateRoller("farm", x, y, 0, crop.MaturePhase));
                CropQuality withDeluxe = CropQualityPolicy.Select(FarmingSkill.Level, CropQuality.Iridium,
                    FarmingQualityRandom.CreateRoller("farm", x, y, 0, crop.MaturePhase));
                if (without == withDeluxe) continue;
                targetX = x;
                targetY = y;
                expected = withDeluxe;
                break;
            }
        }

        Assert.True(targetX >= 0, "Nenhum tile com rolls distintos para qualidade.");
        FarmingSession session = FarmingSession.CreateStarting(items, crops, farmland, messages);
        var mature = new CropState
        {
            CropId = crop.Id,
            Phase = crop.MaturePhase,
            DaysInPhase = crop.DaysInPhase[crop.MaturePhase],
        };
        FarmTileState tile = new FarmTileState { IsTilled = true, Crop = mature }
            .WithFertilizer("fertilizerQualityDeluxe");
        session.State.SetTile("farm", targetX, targetY, tile, crops, farmland);

        FarmingActionResult result = session.Harvest("farm", targetX, targetY);

        Assert.True(result.Succeeded);
        Assert.Equal("cropAProduce", result.ItemId);
        Assert.Equal(expected, result.Quality);
    }

    private static FarmingMessages LoadMessages()
    {
        string path = Path.Combine(FarmingTestData.ProductionContentRoot(), "Content", "Localization", "farming-messages.json");
        using FileStream stream = File.OpenRead(path);
        return FarmingMessages.ReadDocument(stream);
    }
}
