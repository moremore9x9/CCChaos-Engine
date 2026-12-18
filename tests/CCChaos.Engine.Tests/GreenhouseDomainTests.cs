using CCChaos.Game.Farming;
using CCChaos.Game.Farming.Greenhouse;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class GreenhouseDomainTests
{
    private static GreenhouseState Restored() => new GreenhouseState().Unlock();

    [Fact]
    public void InteriorHasExactly120PlantableTilesInATwelveByTenGrid()
    {
        int interiorCount = 0;
        int plantableCount = 0;
        for (int tileY = -5; tileY <= 15; tileY++)
        {
            for (int tileX = -5; tileX <= 18; tileX++)
            {
                if (GreenhouseDefinition.IsInteriorSoil(tileX, tileY)) interiorCount++;
                if (GreenhouseDefinition.IsPlantableSoil(tileX, tileY)) plantableCount++;
            }
        }

        Assert.Equal(12, GreenhouseDefinition.SoilWidth);
        Assert.Equal(10, GreenhouseDefinition.SoilHeight);
        Assert.Equal(120, GreenhouseDefinition.SoilTileCount);
        Assert.Equal(120, interiorCount);
        Assert.Equal(120, plantableCount);

        for (int tileY = GreenhouseDefinition.SoilMinY;
             tileY < GreenhouseDefinition.SoilMinY + GreenhouseDefinition.SoilHeight;
             tileY++)
        {
            for (int tileX = GreenhouseDefinition.SoilMinX;
                 tileX < GreenhouseDefinition.SoilMinX + GreenhouseDefinition.SoilWidth;
                 tileX++)
            {
                Assert.True(GreenhouseDefinition.IsInteriorSoil(tileX, tileY));
                Assert.True(GreenhouseDefinition.IsPlantableSoil(tileX, tileY));
                Assert.False(GreenhouseDefinition.IsBorder(tileX, tileY));
                Assert.False(GreenhouseDefinition.IsOuterStrip(tileX, tileY));
            }
        }

        Assert.False(GreenhouseDefinition.IsPlantableSoil(-1, 0));
        Assert.False(GreenhouseDefinition.IsPlantableSoil(0, -1));
        Assert.False(GreenhouseDefinition.IsPlantableSoil(12, 10));
    }

    [Fact]
    public void BorderIsTheSingleWoodenRingAroundTheInteriorSoil()
    {
        int borderCount = 0;
        for (int tileY = -5; tileY <= 15; tileY++)
        {
            for (int tileX = -5; tileX <= 18; tileX++)
            {
                if (GreenhouseDefinition.IsBorder(tileX, tileY)) borderCount++;
            }
        }

        Assert.Equal(48, borderCount);
        Assert.True(GreenhouseDefinition.IsBorder(-1, -1));
        Assert.True(GreenhouseDefinition.IsBorder(12, -1));
        Assert.True(GreenhouseDefinition.IsBorder(-1, 10));
        Assert.True(GreenhouseDefinition.IsBorder(12, 10));
        Assert.True(GreenhouseDefinition.IsBorder(-1, 0));
        Assert.True(GreenhouseDefinition.IsBorder(12, 9));
        Assert.True(GreenhouseDefinition.IsBorder(0, -1));
        Assert.True(GreenhouseDefinition.IsBorder(11, 10));

        Assert.False(GreenhouseDefinition.IsBorder(0, 0));
        Assert.False(GreenhouseDefinition.IsBorder(11, 9));
        Assert.False(GreenhouseDefinition.IsBorder(-2, 0));
        Assert.False(GreenhouseDefinition.IsBorder(13, 0));
        Assert.False(GreenhouseDefinition.IsBorder(0, -2));
        Assert.False(GreenhouseDefinition.IsBorder(0, 11));
    }

    [Fact]
    public void OuterStripIsTwoTilesWideAndExcludesBorderAndInteriorSoil()
    {
        int outerStripCount = 0;
        for (int tileY = -5; tileY <= 15; tileY++)
        {
            for (int tileX = -5; tileX <= 18; tileX++)
            {
                if (GreenhouseDefinition.IsOuterStrip(tileX, tileY)) outerStripCount++;
            }
        }

        Assert.Equal(120, outerStripCount);
        Assert.True(GreenhouseDefinition.IsOuterStrip(-3, -3));
        Assert.True(GreenhouseDefinition.IsOuterStrip(14, 12));
        Assert.True(GreenhouseDefinition.IsOuterStrip(-2, 0));
        Assert.True(GreenhouseDefinition.IsOuterStrip(13, 9));
        Assert.True(GreenhouseDefinition.IsOuterStrip(0, -2));
        Assert.True(GreenhouseDefinition.IsOuterStrip(0, 11));

        Assert.False(GreenhouseDefinition.IsOuterStrip(0, 0));
        Assert.False(GreenhouseDefinition.IsOuterStrip(-1, 0));
        Assert.False(GreenhouseDefinition.IsOuterStrip(0, -1));
        Assert.False(GreenhouseDefinition.IsOuterStrip(-4, 0));
        Assert.False(GreenhouseDefinition.IsOuterStrip(15, 0));
        Assert.False(GreenhouseDefinition.IsOuterStrip(0, 13));
    }

    [Fact]
    public void FruitTreeSlotsAreEighteenUniquePeripheralPositions()
    {
        IReadOnlyList<GreenhouseTile> slots = GreenhouseDefinition.FruitTreeSlots;

        Assert.Equal(18, slots.Count);
        Assert.Equal(18, slots.Distinct().Count());
        Assert.All(slots, slot =>
        {
            Assert.True(GreenhouseDefinition.IsOuterStrip(slot.X, slot.Y));
            Assert.False(GreenhouseDefinition.IsInteriorSoil(slot.X, slot.Y));
            Assert.False(GreenhouseDefinition.IsBorder(slot.X, slot.Y));
            Assert.False(GreenhouseDefinition.IsPlantableSoil(slot.X, slot.Y));
            Assert.False(GreenhouseDefinition.CanPlaceSprinkler(slot.X, slot.Y));
            Assert.True(GreenhouseDefinition.IsFruitTreeSlot(slot.X, slot.Y));
        });

        Assert.Equal(5, slots.Count(slot => slot.Y == GreenhouseDefinition.OuterStripMinY));
        Assert.Equal(5, slots.Count(slot => slot.Y == GreenhouseDefinition.OuterStripMaxY));
        Assert.Equal(4, slots.Count(slot => slot.X == GreenhouseDefinition.OuterStripMinX));
        Assert.Equal(4, slots.Count(slot => slot.X == GreenhouseDefinition.OuterStripMaxX));
        Assert.DoesNotContain(GreenhouseDefinition.WaterPoint, slots);
        Assert.False(GreenhouseDefinition.IsFruitTreeSlot(0, 0));
        Assert.False(GreenhouseDefinition.IsFruitTreeSlot(-2, 0));
    }

    [Fact]
    public void SprinklersAreAllowedOnInteriorSoilAndTheWoodenBorderOnly()
    {
        Assert.True(GreenhouseDefinition.CanPlaceSprinkler(0, 0));
        Assert.True(GreenhouseDefinition.CanPlaceSprinkler(11, 9));
        Assert.True(GreenhouseDefinition.CanPlaceSprinkler(-1, -1));
        Assert.True(GreenhouseDefinition.CanPlaceSprinkler(-1, 0));
        Assert.True(GreenhouseDefinition.CanPlaceSprinkler(12, 9));
        Assert.True(GreenhouseDefinition.CanPlaceSprinkler(0, -1));
        Assert.True(GreenhouseDefinition.CanPlaceSprinkler(11, 10));

        Assert.False(GreenhouseDefinition.CanPlaceSprinkler(-2, 0));
        Assert.False(GreenhouseDefinition.CanPlaceSprinkler(13, 9));
        Assert.False(GreenhouseDefinition.CanPlaceSprinkler(0, -2));
        Assert.False(GreenhouseDefinition.CanPlaceSprinkler(0, 11));
        Assert.False(GreenhouseDefinition.CanPlaceSprinkler(GreenhouseDefinition.WaterPointX,
            GreenhouseDefinition.WaterPointY));
        Assert.False(GreenhouseDefinition.CanPlaceSprinkler(
            GreenhouseDefinition.FruitTreeSlots[0].X, GreenhouseDefinition.FruitTreeSlots[0].Y));
    }

    [Fact]
    public void CropsCanBePlantedOnlyInRestoredInteriorSoil()
    {
        GreenhouseState restored = Restored();
        GreenhouseState unrestored = new();

        Assert.True(GreenhouseRules.CanPlantCrop(restored, 0, 0));
        Assert.True(GreenhouseRules.CanPlantCrop(restored, 11, 9));
        Assert.False(GreenhouseRules.CanPlantCrop(restored, -1, 0));
        Assert.False(GreenhouseRules.CanPlantCrop(restored, 12, 9));
        Assert.False(GreenhouseRules.CanPlantCrop(restored, -2, 0));
        Assert.False(GreenhouseRules.CanPlantCrop(restored, 0, -2));
        Assert.False(GreenhouseRules.CanPlantCrop(restored,
            GreenhouseDefinition.WaterPointX, GreenhouseDefinition.WaterPointY));
        Assert.False(GreenhouseRules.CanPlantCrop(restored,
            GreenhouseDefinition.FruitTreeSlots[0].X, GreenhouseDefinition.FruitTreeSlots[0].Y));

        Assert.False(GreenhouseRules.CanPlantCrop(unrestored, 0, 0));
        Assert.False(GreenhouseRules.CanPlantCrop(unrestored, 5, 5));
    }

    [Fact]
    public void GreenhouseNeverReceivesRain()
    {
        Assert.False(GreenhouseRules.ReceivesRain(new GreenhouseState()));
        Assert.False(GreenhouseRules.ReceivesRain(Restored()));
    }

    [Fact]
    public void RestoredCropsIgnoreSeasonBlocksAndSurviveTheSeasonChange()
    {
        Assert.True(GreenhouseRules.SeasonBlocksCrop(new GreenhouseState()));
        Assert.False(GreenhouseRules.SeasonBlocksCrop(Restored()));
    }

    [Fact]
    public void SprinklersWateringCanAndRetentionWorkInTheRestoredInterior()
    {
        GreenhouseState restored = Restored();
        GreenhouseState unrestored = new();

        Assert.True(GreenhouseRules.AllowsSprinklers(restored));
        Assert.True(GreenhouseRules.AllowsWateringCan(restored));
        Assert.True(GreenhouseRules.SupportsWaterRetention(restored));

        Assert.False(GreenhouseRules.AllowsSprinklers(unrestored));
        Assert.False(GreenhouseRules.AllowsWateringCan(unrestored));
        Assert.False(GreenhouseRules.SupportsWaterRetention(unrestored));
    }

    [Fact]
    public void FruitTreesProduceAllYearAndOnlyUsePeripheralSlots()
    {
        GreenhouseState restored = Restored();
        GreenhouseState unrestored = new();
        GreenhouseTile slot = GreenhouseDefinition.FruitTreeSlots[0];

        Assert.True(GreenhouseRules.TreeProduces(restored));
        Assert.False(GreenhouseRules.TreeProduces(unrestored));
        Assert.True(GreenhouseRules.CanPlantFruitTree(restored, slot.X, slot.Y));
        Assert.False(GreenhouseRules.CanPlantFruitTree(restored, 0, 0));
        Assert.False(GreenhouseRules.CanPlantFruitTree(restored, 5, 5));
        Assert.False(GreenhouseRules.CanPlantFruitTree(unrestored, slot.X, slot.Y));
    }

    [Fact]
    public void FertilizerPersistsAcrossSeasonsAndLeavesOnlyWithThePickaxe()
    {
        Assert.True(GreenhouseRules.FertilizerPersistsAcrossSeasons(Restored()));
        Assert.False(GreenhouseRules.FertilizerPersistsAcrossSeasons(new GreenhouseState()));

        Assert.True(GreenhouseRules.CanRemoveFertilizer(FarmingItemIds.Pickaxe));
        Assert.False(GreenhouseRules.CanRemoveFertilizer(FarmingItemIds.Hoe));
        Assert.False(GreenhouseRules.CanRemoveFertilizer(FarmingItemIds.Axe));
        Assert.False(GreenhouseRules.CanRemoveFertilizer(FarmingItemIds.WateringCan));
        Assert.False(GreenhouseRules.CanRemoveFertilizer(null));
        Assert.False(GreenhouseRules.CanRemoveFertilizer(string.Empty));
    }

    [Fact]
    public void WaterPointIsFixedOnTheNorthWallOutsideTheSoil()
    {
        Assert.Equal(new GreenhouseTile(5, -2), GreenhouseDefinition.WaterPoint);
        Assert.Equal(GreenhouseDefinition.BorderMinY - 1, GreenhouseDefinition.WaterPointY);
        Assert.True(GreenhouseDefinition.IsWaterPoint(5, -2));
        Assert.False(GreenhouseDefinition.IsWaterPoint(4, -2));
        Assert.True(GreenhouseDefinition.IsOuterStrip(
            GreenhouseDefinition.WaterPointX, GreenhouseDefinition.WaterPointY));
        Assert.False(GreenhouseDefinition.IsInteriorSoil(
            GreenhouseDefinition.WaterPointX, GreenhouseDefinition.WaterPointY));
        Assert.False(GreenhouseDefinition.IsBorder(
            GreenhouseDefinition.WaterPointX, GreenhouseDefinition.WaterPointY));
        Assert.False(GreenhouseDefinition.IsPlantableSoil(
            GreenhouseDefinition.WaterPointX, GreenhouseDefinition.WaterPointY));
        Assert.False(GreenhouseDefinition.CanPlaceSprinkler(
            GreenhouseDefinition.WaterPointX, GreenhouseDefinition.WaterPointY));
        Assert.False(GreenhouseDefinition.IsFruitTreeSlot(
            GreenhouseDefinition.WaterPointX, GreenhouseDefinition.WaterPointY));
    }

    [Fact]
    public void DefaultFactoryIsRestoredWhileExplicitUnrestoredRequiresUnlock()
    {
        GreenhouseState initial = new();

        Assert.Equal(GreenhouseRestorationState.Unrestored, initial.Restoration);
        Assert.False(initial.IsRestored);
        Assert.Equal(initial, GreenhouseState.CreateUnrestored());
        Assert.True(GreenhouseState.Default.IsRestored);
        Assert.Equal(GreenhouseRestorationState.Restored, GreenhouseState.Default.Restoration);
        Assert.Equal(GreenhouseState.Default, GreenhouseState.CreateRestored());

        GreenhouseState restored = initial.Unlock();
        Assert.Equal(GreenhouseRestorationState.Restored, restored.Restoration);
        Assert.True(restored.IsRestored);
        Assert.Equal(restored, restored.Unlock());
        Assert.False(initial.IsRestored);
    }

    [Fact]
    public void InteriorAccessGateAllowsNormalDefaultAndSurvivesSaveAndRepeatedUnlock()
    {
        Assert.False(GreenhouseRules.CanEnterInterior(new GreenhouseState()));
        Assert.True(GreenhouseRules.CanEnterInterior(GreenhouseState.Default));
        Assert.True(GreenhouseRules.CanEnterInterior(GreenhouseState.CreateRestored()));
        Assert.True(GreenhouseRules.CanEnterInterior(GreenhouseState.FromLegacySave()));

        GreenhouseState restored = new GreenhouseState().Unlock();
        Assert.True(GreenhouseRules.CanEnterInterior(restored));
        Assert.Equal(restored, restored.Unlock());

        GreenhouseSaveData saved = restored.CaptureState();
        saved.Validate();
        GreenhouseState loaded = GreenhouseState.FromSaveData(saved);
        Assert.True(GreenhouseRules.CanEnterInterior(loaded));
        Assert.Equal(restored, loaded);

        // O estado não é consumido por viagem ou novo carregamento; a persistência é idempotente.
        Assert.True(GreenhouseRules.CanEnterInterior(loaded));
        Assert.Equal(GreenhouseRestorationState.Restored,
            GreenhouseState.FromSaveData(loaded.CaptureState()).Restoration);
    }

    [Fact]
    public void LegacySavesDefaultAndMigratedUnrestoredSavesAreRestored()
    {
        Assert.True(GreenhouseState.Default.IsRestored);
        Assert.True(GreenhouseState.CreateRestored().IsRestored);
        Assert.False(GreenhouseState.CreateUnrestored().IsRestored);
        Assert.True(GreenhouseState.FromLegacySave().IsRestored);

        // O carregamento normal do jogo promove saves que persistiram Unrestored (DemoGame).
        Assert.Equal(GreenhouseState.CreateRestored(), GreenhouseState.FromNormalPlaySave(null));
        Assert.Equal(GreenhouseState.CreateRestored(),
            GreenhouseState.FromNormalPlaySave(GreenhouseSaveData.CreateUnrestored()));
        Assert.Equal(GreenhouseState.CreateRestored(),
            GreenhouseState.FromNormalPlaySave(GreenhouseState.CreateRestored().CaptureState()));
        // A API de DTO estrita continua preservando Unrestored para fixtures/validação.
        Assert.False(GreenhouseState.FromSaveData(GreenhouseSaveData.CreateUnrestored()).IsRestored);
    }

    [Fact]
    public void SaveDataDefaultsToCurrentVersionAreaAndUnrestoredState()
    {
        GreenhouseSaveData data = GreenhouseSaveData.CreateUnrestored();

        Assert.Equal(GreenhouseDefinition.AreaId, data.AreaId);
        Assert.Equal(GreenhouseSaveData.CurrentVersion, data.Version);
        Assert.Equal(GreenhouseRestorationState.Unrestored, data.Restoration);
        data.Validate();
    }

    [Fact]
    public void SaveDataRoundTripsUnrestoredAndRestoredStates()
    {
        GreenhouseState initial = new();
        GreenhouseSaveData initialData = initial.CaptureState();

        Assert.Equal(GreenhouseDefinition.AreaId, initialData.AreaId);
        Assert.Equal(GreenhouseSaveData.CurrentVersion, initialData.Version);
        Assert.Equal(GreenhouseRestorationState.Unrestored, initialData.Restoration);
        initialData.Validate();
        Assert.Equal(initial, GreenhouseState.FromSaveData(initialData));

        GreenhouseState restored = initial.Unlock();
        GreenhouseSaveData restoredData = restored.CaptureState();
        restoredData.Validate();
        Assert.Equal(GreenhouseRestorationState.Restored, restoredData.Restoration);
        Assert.Equal(restored, GreenhouseState.FromSaveData(restoredData));
    }

    [Fact]
    public void SaveValidationRejectsWrongAreaVersionAndState()
    {
        Assert.Throws<InvalidDataException>(() => InvalidSave(areaId: "farm").Validate());
        Assert.Throws<InvalidDataException>(() => InvalidSave(areaId: string.Empty).Validate());
        Assert.Throws<InvalidDataException>(() => InvalidSave(version: 0).Validate());
        Assert.Throws<InvalidDataException>(() =>
            InvalidSave(version: GreenhouseSaveData.CurrentVersion + 1).Validate());
        Assert.Throws<InvalidDataException>(() =>
            InvalidSave(restoration: (GreenhouseRestorationState)99).Validate());

        Assert.Throws<InvalidDataException>(() => GreenhouseState.FromSaveData(InvalidSave(version: 0)));
        Assert.Throws<ArgumentNullException>(() => GreenhouseState.FromSaveData(null!));
    }

    private static GreenhouseSaveData InvalidSave(
        string areaId = GreenhouseDefinition.AreaId,
        int? version = null,
        GreenhouseRestorationState restoration = GreenhouseRestorationState.Unrestored) => new()
    {
        AreaId = areaId,
        Version = version ?? GreenhouseSaveData.CurrentVersion,
        Restoration = restoration,
    };
}
