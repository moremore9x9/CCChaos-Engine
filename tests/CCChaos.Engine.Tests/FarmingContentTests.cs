using System.Text.Json;
using System.Text.Json.Nodes;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class FarmingContentTests
{
    [Fact]
    public void AtlasLayoutMatchesTheAuthoredTexture()
    {
        Assert.Equal(8, FarmingAtlas.Columns);
        Assert.Equal(4, FarmingAtlas.Rows);
        Assert.Equal(32, FarmingAtlas.FrameCount);
        Assert.Equal(128, FarmingAtlas.TextureWidth);
        Assert.Equal(64, FarmingAtlas.TextureHeight);
        Assert.Equal(16, FarmingAtlas.CellSize);

        FarmAtlasCell first = FarmingAtlas.GetCell(0);
        Assert.Equal(new FarmAtlasCell(0, 0, 16, 16), first);
        Assert.Equal(0, first.X);
        Assert.Equal(0, first.Y);

        FarmAtlasCell wrapped = FarmingAtlas.GetCell(8);
        Assert.Equal(new FarmAtlasCell(0, 1, 16, 16), wrapped);
        Assert.Equal(0, wrapped.X);
        Assert.Equal(16, wrapped.Y);

        FarmAtlasCell last = FarmingAtlas.GetCell(31);
        Assert.Equal(7, last.Column);
        Assert.Equal(3, last.Row);
        Assert.Equal(112, last.X);
        Assert.Equal(48, last.Y);
        Assert.Throws<ArgumentOutOfRangeException>(() => FarmingAtlas.GetCell(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => FarmingAtlas.GetCell(32));
        Assert.False(FarmingAtlas.IsValidFrame(-1));
        Assert.False(FarmingAtlas.IsValidFrame(32));
        Assert.True(FarmingAtlas.IsValidFrame(31));
        Assert.Equal(new FarmAtlasCell(0, 3, 16, 16), FarmingAtlas.GetCell(FarmingAtlas.AxeFrame));
        Assert.Equal(new FarmAtlasCell(1, 3, 16, 16), FarmingAtlas.GetCell(FarmingAtlas.PickaxeFrame));
    }

    [Fact]
    public void PlantLayerRemovesOnlyTheDrySoilBackgroundFromCropFrames()
    {
        var soil = new Color(80, 50, 30, 255);
        var source = new Color[FarmingAtlas.TextureWidth * FarmingAtlas.TextureHeight];
        Array.Fill(source, soil);

        FarmAtlasCell cropCell = FarmingAtlas.GetCell(FarmingAtlas.CropASeedlingFrame);
        int cropOffset = cropCell.Y * FarmingAtlas.TextureWidth + cropCell.X;
        var plant = new Color(40, 140, 60, 255);
        source[cropOffset + 5] = plant;

        Color[] layer = FarmingAtlas.CreatePlantLayer(source);

        // O frame de solo seco permanece intacto; a cena o desenha por baixo.
        Assert.Equal(soil, layer[0]);
        // Todo o fundo de solo seco do frame de cultivo vira transparente; o broto permanece.
        for (int row = 0; row < FarmingAtlas.CellSize; row++)
        {
            for (int column = 0; column < FarmingAtlas.CellSize; column++)
            {
                int index = cropOffset + row * FarmingAtlas.TextureWidth + column;
                Assert.Equal(row == 0 && column == 5 ? plant : Color.Transparent, layer[index]);
            }
        }
        // Frames que não são de cultivo continuam inalterados.
        FarmAtlasCell otherCell = FarmingAtlas.GetCell(5);
        Assert.Equal(soil, layer[otherCell.Y * FarmingAtlas.TextureWidth + otherCell.X]);

        Assert.Throws<ArgumentException>(() => FarmingAtlas.CreatePlantLayer(new Color[1]));
    }

    [Theory]
    [InlineData("hoe", false, true)]
    [InlineData("wateringCan", false, true)]
    [InlineData("courtyard.garden", true, true)]
    [InlineData("courtyard.garden.extra", true, true)]
    [InlineData("Hoe", false, false)]
    [InlineData("1hoe", false, false)]
    [InlineData("crop_a", false, false)]
    [InlineData("crop-a", false, false)]
    [InlineData("courtyard..garden", true, false)]
    [InlineData("courtyard.garden.", true, false)]
    [InlineData(".courtyard", true, false)]
    [InlineData("courtyard.garden", false, false)]
    [InlineData("", false, false)]
    [InlineData(null, false, false)]
    public void IdentifierValidationFollowsTheAuthoredFormat(string? value, bool allowDot, bool expected)
    {
        Assert.Equal(expected, FarmingIdentifier.IsValid(value, allowDot));
    }

    [Fact]
    public void AuthoredItemCatalogLoadsAndPreservesReferences()
    {
        ItemCatalog catalog = FarmingTestData.Items();

        Assert.Equal("Farming", catalog.TextureAsset);
        Assert.Equal(12, catalog.Items.Count);
        Assert.Same(catalog.Get(FarmingItemIds.Hoe), catalog.Get(FarmingItemIds.Hoe));
        Assert.Equal(ItemCategory.Tool, catalog.Get(FarmingItemIds.Hoe).Category);
        Assert.Equal(1, catalog.Get(FarmingItemIds.Hoe).MaxStack);
        Assert.Equal(16, catalog.Get(FarmingItemIds.Hoe).AtlasFrame);
        Assert.Equal(17, catalog.Get(FarmingItemIds.WateringCan).AtlasFrame);
        Assert.Equal(24, catalog.Get(FarmingItemIds.Axe).AtlasFrame);
        Assert.Equal(25, catalog.Get(FarmingItemIds.Pickaxe).AtlasFrame);
        Assert.Equal(ItemCategory.Produce, catalog.Get(FarmingItemIds.Wood).Category);
        Assert.Equal(99, catalog.Get(FarmingItemIds.Wood).MaxStack);
        Assert.Equal(26, catalog.Get(FarmingItemIds.Wood).AtlasFrame);
        Assert.Equal(ItemCategory.Produce, catalog.Get(FarmingItemIds.Stone).Category);
        Assert.Equal(99, catalog.Get(FarmingItemIds.Stone).MaxStack);
        Assert.Equal(27, catalog.Get(FarmingItemIds.Stone).AtlasFrame);
        Assert.Equal("cropA", catalog.Get(FarmingItemIds.CropASeed).CropId);
        Assert.Equal("cropB", catalog.Get(FarmingItemIds.CropBSeed).CropId);
        Assert.Equal(ItemCategory.Seed, catalog.Get(FarmingItemIds.CropASeed).Category);
        Assert.Equal(99, catalog.Get(FarmingItemIds.CropASeed).MaxStack);
        Assert.Equal(ItemCategory.Produce, catalog.Get(FarmingItemIds.CropAProduce).Category);
        Assert.Equal(20, catalog.Get(FarmingItemIds.CropAProduce).AtlasFrame);
        Assert.Equal(21, catalog.Get(FarmingItemIds.CropBProduce).AtlasFrame);
        Assert.Equal(ItemCategory.Produce, catalog.Get(FarmingItemIds.Wood).Category);
        Assert.Equal(99, catalog.Get(FarmingItemIds.Wood).MaxStack);
        Assert.Equal(FarmingAtlas.WoodFrame, catalog.Get(FarmingItemIds.Wood).AtlasFrame);
        Assert.Equal(ItemCategory.Produce, catalog.Get(FarmingItemIds.Stone).Category);
        Assert.Equal(99, catalog.Get(FarmingItemIds.Stone).MaxStack);
        Assert.Equal(FarmingAtlas.StoneFrame, catalog.Get(FarmingItemIds.Stone).AtlasFrame);
        var sword = catalog.Get(FarmingItemIds.StarterSword);
        Assert.Equal(ItemCategory.Weapon, sword.Category);
        Assert.True(sword.IsWeapon);
        Assert.False(sword.IsTool);
        Assert.Equal(1, sword.MaxStack);
        Assert.Equal(FarmingAtlas.StarterSwordFrame, sword.AtlasFrame);
        Assert.NotNull(sword.Weapon);
        Assert.Equal(3, sword.Weapon.Damage);
        Assert.Equal(24, sword.Weapon.Reach);
        Assert.Equal(8, sword.Weapon.LateralExtension);
        Assert.Equal(80, sword.Weapon.PreparationMilliseconds);
        Assert.Equal(100, sword.Weapon.ActiveMilliseconds);
        Assert.Equal(220, sword.Weapon.RecoveryMilliseconds);
        Assert.Throws<InvalidDataException>(() => catalog.Get("missing"));
        Assert.False(catalog.TryGet("missing", out _));
    }

    [Fact]
    public void ItemCatalogRejectsDuplicateIds()
    {
        string json = FarmingTestData.MutateContentFile("Data/items.json", root =>
            root["items"]![1]!["id"] = FarmingItemIds.Hoe);

        Assert.Throws<JsonException>(() => FarmingTestData.Read(json, ItemCatalog.ReadDocument));
    }

    [Fact]
    public void ItemCatalogRejectsToolStackAboveOne()
    {
        string json = FarmingTestData.MutateContentFile("Data/items.json", root =>
            root["items"]![0]!["maxStack"] = 2);

        Assert.Throws<JsonException>(() => FarmingTestData.Read(json, ItemCatalog.ReadDocument));
    }

    [Fact]
    public void ItemCatalogRejectsFrameOutsideTheAtlas()
    {
        string json = FarmingTestData.MutateContentFile("Data/items.json", root =>
            root["items"]![0]!["atlasFrame"] = FarmingAtlas.FrameCount);

        Assert.Throws<JsonException>(() => FarmingTestData.Read(json, ItemCatalog.ReadDocument));
    }

    [Fact]
    public void ItemCatalogRejectsSeedWithoutCropId()
    {
        string json = FarmingTestData.MutateContentFile("Data/items.json", root =>
            root["items"]![4]!.AsObject().Remove("cropId"));

        Assert.Throws<JsonException>(() => FarmingTestData.Read(json, ItemCatalog.ReadDocument));
    }

    [Fact]
    public void ItemCatalogRejectsUnknownProperties()
    {
        string json = FarmingTestData.MutateContentFile("Data/items.json", root =>
            root["items"]![0]!["unexpected"] = true);

        Assert.Throws<JsonException>(() => FarmingTestData.Read(json, ItemCatalog.ReadDocument));
    }

    [Fact]
    public void ItemCatalogRejectsUnknownCategory()
    {
        string json = FarmingTestData.MutateContentFile("Data/items.json", root =>
            root["items"]![0]!["category"] = "weapon");

        Assert.Throws<JsonException>(() => FarmingTestData.Read(json, ItemCatalog.ReadDocument));
    }

    [Fact]
    public void AuthoredCropCatalogDescribesSingleHarvestAndRegrowth()
    {
        CropCatalog catalog = FarmingTestData.Crops();

        Assert.Equal(2, catalog.Crops.Count);
        CropDefinition cropA = catalog.Get("cropA");
        Assert.Equal(new[] { 1, 1, 2 }, cropA.DaysInPhase);
        Assert.Equal(new[] { 2, 3, 4 }, cropA.AtlasFrames);
        Assert.Equal(4, cropA.TotalGrowthDays);
        Assert.Equal(2, cropA.MaturePhase);
        Assert.False(cropA.Regrows);
        Assert.Null(cropA.RegrowDays);
        Assert.Null(cropA.RegrowAtlasFrame);

        CropDefinition cropB = catalog.Get("cropB");
        Assert.Equal(new[] { 1, 2, 1 }, cropB.DaysInPhase);
        Assert.Equal(new[] { 8, 9, 10 }, cropB.AtlasFrames);
        Assert.Equal(4, cropB.TotalGrowthDays);
        Assert.True(cropB.Regrows);
        Assert.Equal(2, cropB.RegrowDays);
        Assert.Equal(11, cropB.RegrowAtlasFrame);
        Assert.Equal(FarmingItemIds.CropBSeed, cropB.SeedItemId);
        Assert.Equal(FarmingItemIds.CropBProduce, cropB.ProduceItemId);
    }

    [Fact]
    public void CropCatalogRejectsFrameCountMismatch()
    {
        string json = FarmingTestData.MutateContentFile("Data/crops.json", root =>
            root["crops"]![0]!["atlasFrames"]!.AsArray().RemoveAt(2));

        Assert.Throws<JsonException>(() => FarmingTestData.Read(json, CropCatalog.ReadDocument));
    }

    [Fact]
    public void CropCatalogRejectsNonPositivePhaseDuration()
    {
        string json = FarmingTestData.MutateContentFile("Data/crops.json", root =>
            root["crops"]![0]!["daysInPhase"]![0] = 0);

        Assert.Throws<JsonException>(() => FarmingTestData.Read(json, CropCatalog.ReadDocument));
    }

    [Fact]
    public void CropCatalogRejectsRepeatedAtlasFramesAcrossPhases()
    {
        string json = FarmingTestData.MutateContentFile("Data/crops.json", root =>
            root["crops"]![0]!["atlasFrames"]![1] = 2);

        Assert.Throws<JsonException>(() => FarmingTestData.Read(json, CropCatalog.ReadDocument));
    }

    [Fact]
    public void CropCatalogRejectsRegrowFrameWithoutRegrowDays()
    {
        string json = FarmingTestData.MutateContentFile("Data/crops.json", root =>
            root["crops"]![1]!.AsObject().Remove("regrowDays"));

        Assert.Throws<JsonException>(() => FarmingTestData.Read(json, CropCatalog.ReadDocument));
    }

    [Fact]
    public void CropCatalogRejectsRegrowDaysWithoutFrame()
    {
        string json = FarmingTestData.MutateContentFile("Data/crops.json", root =>
            root["crops"]![1]!.AsObject().Remove("regrowAtlasFrame"));

        Assert.Throws<JsonException>(() => FarmingTestData.Read(json, CropCatalog.ReadDocument));
    }

    [Fact]
    public void CropCatalogRejectsDuplicateIds()
    {
        string json = FarmingTestData.MutateContentFile("Data/crops.json", root =>
            root["crops"]![1]!["id"] = "cropA");

        Assert.Throws<JsonException>(() => FarmingTestData.Read(json, CropCatalog.ReadDocument));
    }

    [Fact]
    public void AuthoredFarmlandLoadsTheGardenAndFarmRegions()
    {
        FarmlandCatalog catalog = FarmingTestData.Farmland();

        Assert.Equal(864000000000, catalog.DayLengthWorldTicks);
        Assert.Equal(3, catalog.Regions.Count);
        FarmRegionDefinition garden = Assert.Single(catalog.Regions, region => region.Id == "courtyard.garden");
        Assert.Equal("courtyard", garden.AreaId);
        Assert.Equal(12, garden.TileX);
        Assert.Equal(20, garden.TileY);
        Assert.Equal(6, garden.Width);
        Assert.Equal(4, garden.Height);
        Assert.Equal(24, garden.TileCount);

        FarmRegionDefinition main = Assert.Single(catalog.Regions, region => region.Id == "farm.main");
        Assert.Equal("farm", main.AreaId);
        Assert.Equal(9, main.TileX);
        Assert.Equal(20, main.TileY);
        Assert.Equal(22, main.Width);
        Assert.Equal(17, main.Height);
        Assert.Equal(374, main.TileCount);

        FarmRegionDefinition secondary = Assert.Single(catalog.Regions, region => region.Id == "farm.secondary");
        Assert.Equal("farm", secondary.AreaId);
        Assert.Equal(36, secondary.TileX);
        Assert.Equal(24, secondary.TileY);
        Assert.Equal(9, secondary.Width);
        Assert.Equal(9, secondary.Height);
        Assert.Equal(81, secondary.TileCount);

        Assert.True(catalog.HasArea("courtyard"));
        Assert.True(catalog.HasArea("farm"));
        Assert.False(catalog.HasArea("room"));
        Assert.Same(garden, catalog.FindRegion("courtyard", 12, 20));
        Assert.Same(garden, catalog.FindRegion("courtyard", 17, 23));
        Assert.Null(catalog.FindRegion("courtyard", 18, 20));
        Assert.Null(catalog.FindRegion("room", 12, 20));
        Assert.Same(main, catalog.FindRegion("farm", 11, 23));
        Assert.Same(main, catalog.FindRegion("farm", 30, 36));
        Assert.Null(catalog.FindRegion("farm", 31, 36));
        Assert.Same(secondary, catalog.FindRegion("farm", 36, 24));
        Assert.Same(secondary, catalog.FindRegion("farm", 44, 32));
        Assert.Null(catalog.FindRegion("farm", 45, 32));
        Assert.True(garden.Contains(14, 21));
        Assert.False(garden.Contains(11, 20));
    }

    [Fact]
    public void FarmlandCatalogRejectsOverlappingRegions()
    {
        string json = FarmingTestData.MutateContentFile("Data/farmland.json", root =>
        {
            JsonObject clone = root["regions"]![0]!.DeepClone().AsObject();
            clone["id"] = "courtyard.other";
            root["regions"]!.AsArray().Add(clone);
        });

        Assert.Throws<JsonException>(() => FarmingTestData.Read(json, FarmlandCatalog.ReadDocument));
    }

    [Fact]
    public void FarmlandCatalogRejectsInvalidAreaId()
    {
        string json = FarmingTestData.MutateContentFile("Data/farmland.json", root =>
            root["regions"]![0]!["areaId"] = "Courtyard");

        Assert.Throws<JsonException>(() => FarmingTestData.Read(json, FarmlandCatalog.ReadDocument));
    }

    [Fact]
    public void FarmlandCatalogRejectsRegionAboveTheTileLimit()
    {
        string json = FarmingTestData.MutateContentFile("Data/farmland.json", root =>
        {
            root["regions"]![0]!["width"] = FarmlandCatalog.MaximumRegionTiles + 1;
            root["regions"]![0]!["height"] = 1;
        });

        Assert.Throws<JsonException>(() => FarmingTestData.Read(json, FarmlandCatalog.ReadDocument));
    }

    [Fact]
    public void FarmlandCatalogRejectsNegativeCoordinates()
    {
        string json = FarmingTestData.MutateContentFile("Data/farmland.json", root =>
            root["regions"]![0]!["tileX"] = -1);

        Assert.Throws<JsonException>(() => FarmingTestData.Read(json, FarmlandCatalog.ReadDocument));
    }

    [Fact]
    public void FarmlandCatalogRejectsDayLengthBelowOneMinute()
    {
        string json = FarmingTestData.MutateContentFile("Data/farmland.json", root =>
            root["dayLengthWorldTicks"] = FarmlandCatalog.MinimumDayLengthWorldTicks - 1);

        Assert.Throws<JsonException>(() => FarmingTestData.Read(json, FarmlandCatalog.ReadDocument));
    }

    [Fact]
    public void FarmlandCatalogRejectsDuplicateRegionIds()
    {
        string json = FarmingTestData.MutateContentFile("Data/farmland.json", root =>
        {
            JsonObject clone = root["regions"]![0]!.DeepClone().AsObject();
            clone["tileX"] = 30;
            root["regions"]!.AsArray().Add(clone);
        });

        Assert.Throws<JsonException>(() => FarmingTestData.Read(json, FarmlandCatalog.ReadDocument));
    }

    [Fact]
    public void AuthoredMessagesFormatWithTheExpectedArguments()
    {
        FarmingMessages messages = FarmingTestData.Messages();

        Assert.Equal("Cultivo A plantado.", string.Format(messages.Planted, "Cultivo A"));
        Assert.Equal("Cultivo B colhido.", string.Format(messages.Harvested, "Cultivo B"));
        Assert.Equal("Cultivo B voltará a crescer em 2 dias.",
            string.Format(messages.Regrowing, "Cultivo B", 2));
        Assert.Equal("Solo preparado.", messages.Tilled);
        Assert.Contains("Inventário", messages.InventoryFull, StringComparison.Ordinal);
    }

    [Fact]
    public void MessagesAllowEscapedBraces()
    {
        string json = FarmingTestData.MutateContentFile("Data/farming-messages.json", root =>
            root["tilled"] = "Solo {{preparado}}.");

        FarmingMessages messages = FarmingTestData.Read(json, FarmingMessages.ReadDocument);
        Assert.Equal("Solo {preparado}.", string.Format(messages.Tilled));
    }

    [Fact]
    public void MessagesRejectMissingPlaceholders()
    {
        string json = FarmingTestData.MutateContentFile("Data/farming-messages.json", root =>
            root["planted"] = "Cultivo plantado.");

        Assert.Throws<JsonException>(() => FarmingTestData.Read(json, FarmingMessages.ReadDocument));
    }

    [Fact]
    public void MessagesRejectOutOfOrderPlaceholders()
    {
        string json = FarmingTestData.MutateContentFile("Data/farming-messages.json", root =>
            root["regrowing"] = "{1} voltará em {0} dias.");

        Assert.Throws<JsonException>(() => FarmingTestData.Read(json, FarmingMessages.ReadDocument));
    }

    [Fact]
    public void MessagesRejectEmptyText()
    {
        string json = FarmingTestData.MutateContentFile("Data/farming-messages.json", root =>
            root["tilled"] = " ");

        Assert.Throws<JsonException>(() => FarmingTestData.Read(json, FarmingMessages.ReadDocument));
    }

    [Fact]
    public void AuthoredFarmingContentPassesCrossReferenceValidation()
    {
        IReadOnlyList<FarmingContentError> errors = FarmingContentValidator.Validate(
            FarmingTestData.Items(), FarmingTestData.Crops(), FarmingTestData.Farmland());

        Assert.Empty(errors);
    }

    [Fact]
    public void CrossReferenceValidationReportsASeedPointingToAnotherCrop()
    {
        string json = FarmingTestData.MutateContentFile("Data/items.json", root =>
            root["items"]![4]!["cropId"] = "cropB");
        ItemCatalog items = FarmingTestData.Read(json, ItemCatalog.ReadDocument);

        IReadOnlyList<FarmingContentError> errors = FarmingContentValidator.Validate(
            items, FarmingTestData.Crops(), FarmingTestData.Farmland());

        Assert.Contains(errors, error => error.Message.Contains("aponta", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Message.Contains("cropASeed", StringComparison.Ordinal));
    }

    [Fact]
    public void CrossReferenceValidationReportsAMissingRequiredItem()
    {
        string json = FarmingTestData.MutateContentFile("Data/items.json", root =>
            root["items"]!.AsArray().RemoveAt(0));
        ItemCatalog items = FarmingTestData.Read(json, ItemCatalog.ReadDocument);

        IReadOnlyList<FarmingContentError> errors = FarmingContentValidator.Validate(
            items, FarmingTestData.Crops(), FarmingTestData.Farmland());

        Assert.Contains(errors, error => error.Message.Contains(FarmingItemIds.Hoe, StringComparison.Ordinal));
    }

    [Fact]
    public void CrossReferenceValidationReportsAReusedAtlasFrame()
    {
        string json = FarmingTestData.MutateContentFile("Data/items.json", root =>
            root["items"]![4]!["atlasFrame"] = 4);
        ItemCatalog items = FarmingTestData.Read(json, ItemCatalog.ReadDocument);

        IReadOnlyList<FarmingContentError> errors = FarmingContentValidator.Validate(
            items, FarmingTestData.Crops(), FarmingTestData.Farmland());

        Assert.Contains(errors, error => error.Message.Contains("já pertence", StringComparison.Ordinal));
    }
}
