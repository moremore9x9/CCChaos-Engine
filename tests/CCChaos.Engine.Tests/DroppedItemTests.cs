using CCChaos.Engine.Maps;
using CCChaos.Game;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class DroppedItemTests
{
    private static readonly ItemCatalog Catalog = FarmingTestData.Items();
    private static readonly Lazy<MapAssets.Definition[]> FarmMaps = new(LoadFarmMaps);

    [Fact]
    public void AddAdvanceAndRemoveKeepAreasIndependentAndIdsUnique()
    {
        var collection = new DroppedItemCollection();
        DroppedItem first = collection.Add("farm", FarmingItemIds.Wood, 4, CropQuality.Normal, 80, 96);
        DroppedItem second = collection.Add("farm", FarmingItemIds.Stone, 2, CropQuality.Normal, 96, 96);
        DroppedItem third = collection.Add("farmhouse", FarmingItemIds.CropASeed, 6, CropQuality.Normal, 48, 48);

        Assert.Equal(3, collection.Count);
        Assert.Equal(3, new[] { first.Id, second.Id, third.Id }.Distinct().Count());
        Assert.Equal(new[] { first, second }, collection.ForArea("farm"));
        Assert.Equal(new[] { third }, collection.ForArea("farmhouse"));
        Assert.Empty(collection.ForArea("missing"));

        collection.Advance(DroppedItemCollection.PickupDelay, "farm");
        Assert.Equal(DroppedItemCollection.PickupDelay, first.Age, 3);
        Assert.Equal(0f, third.Age);

        Assert.True(collection.Remove(first));
        Assert.False(collection.Remove(first));
        Assert.Equal(new[] { second }, collection.ForArea("farm"));
        Assert.Equal(2, collection.Count);
    }

    [Fact]
    public void CaptureAndRestoreRoundTripIdentityPositionStackAndQuality()
    {
        var collection = new DroppedItemCollection();
        collection.Add("farm", FarmingItemIds.CropAProduce, 7, CropQuality.Gold, 112, 144);
        collection.Add("farmhouse", FarmingItemIds.Wood, 99, CropQuality.Normal, 64, 80);
        DroppedItemsSaveData saved = collection.CaptureState();

        DroppedItemCollection restored = DroppedItemCollection.Restore(saved, FarmMaps.Value, Catalog);

        Assert.Equal(2, restored.Count);
        DroppedItem produce = Assert.Single(restored.ForArea("farm"));
        Assert.Equal("dropped.1", produce.Id);
        Assert.Equal(FarmingItemIds.CropAProduce, produce.ItemId);
        Assert.Equal(7, produce.Quantity);
        Assert.Equal(CropQuality.Gold, produce.Quality);
        Assert.Equal((112, 144), (produce.X, produce.Y));
        Assert.Equal(DroppedItemCollection.PickupDelay, produce.Age, 3);
        DroppedItem wood = Assert.Single(restored.ForArea("farmhouse"));
        Assert.Equal("dropped.2", wood.Id);
        Assert.Equal(99, wood.Quantity);

        DroppedItem next = restored.Add("farm", FarmingItemIds.Stone, 1, CropQuality.Normal, 100, 100);
        Assert.Equal("dropped.3", next.Id);
        Assert.Empty(DroppedItemCollection.Restore(null, FarmMaps.Value, Catalog).ForArea("farm"));
    }

    [Theory]
    [InlineData("missingItem", 1, CropQuality.Normal)]
    [InlineData("backpackLarge", 1, CropQuality.Normal)]
    [InlineData(FarmingItemIds.Hoe, 1, CropQuality.Normal)]
    [InlineData("bambooRod", 1, CropQuality.Normal)]
    [InlineData(FarmingItemIds.CropAProduce, 100, CropQuality.Normal)]
    [InlineData(FarmingItemIds.CropASeed, 1, CropQuality.Gold)]
    public void RestoreRejectsUnknownProtectedOverstackedOrInvalidQualityItems(
        string itemId, int quantity, CropQuality quality)
    {
        DroppedItemsSaveData data = Save(itemId, quantity, quality);

        Assert.Throws<InvalidDataException>(() =>
            DroppedItemCollection.Restore(data, FarmMaps.Value, Catalog));
    }

    [Fact]
    public void ValidateSaveStructureRejectsMalformedDroppedItemData()
    {
        Assert.Throws<InvalidDataException>(() =>
            DroppedItemCollection.ValidateSaveStructure(new DroppedItemsSaveData { Items = null! }, FarmMaps.Value));
        Assert.Throws<InvalidDataException>(() =>
            DroppedItemCollection.ValidateSaveStructure(new DroppedItemsSaveData { Items = [null!] }, FarmMaps.Value));
        Assert.Throws<InvalidDataException>(() => DroppedItemCollection.ValidateSaveStructure(
            new DroppedItemsSaveData { Items = [Item(id: " ")] }, FarmMaps.Value));
        Assert.Throws<InvalidDataException>(() => DroppedItemCollection.ValidateSaveStructure(
            new DroppedItemsSaveData { Items = [Item(itemId: " ")] }, FarmMaps.Value));
        Assert.Throws<InvalidDataException>(() => DroppedItemCollection.ValidateSaveStructure(
            new DroppedItemsSaveData { Items = [Item() with { Quantity = 0 }] }, FarmMaps.Value));
        Assert.Throws<InvalidDataException>(() => DroppedItemCollection.ValidateSaveStructure(
            new DroppedItemsSaveData { Items = [Item() with { Quantity = ItemCatalog.MaximumStack + 1 }] }, FarmMaps.Value));
        Assert.Throws<InvalidDataException>(() => DroppedItemCollection.ValidateSaveStructure(
            new DroppedItemsSaveData { Items = [Item() with { Quality = (CropQuality)99 }] }, FarmMaps.Value));
        Assert.Throws<InvalidDataException>(() => DroppedItemCollection.ValidateSaveStructure(
            new DroppedItemsSaveData { Items = [Item(areaId: "unknown")] }, FarmMaps.Value));
        Assert.Throws<InvalidDataException>(() => DroppedItemCollection.ValidateSaveStructure(
            new DroppedItemsSaveData { Items = [Item(x: -1)] }, FarmMaps.Value));
        Assert.Throws<InvalidDataException>(() => DroppedItemCollection.ValidateSaveStructure(
            new DroppedItemsSaveData { Items = [Item(x: FarmMaps.Value[0].Map.PixelSize.X)] }, FarmMaps.Value));
        Assert.Throws<InvalidDataException>(() => DroppedItemCollection.ValidateSaveStructure(
            new DroppedItemsSaveData { Items = [Item(), Item()] }, FarmMaps.Value));

        var valid = new DroppedItemsSaveData { Items = [Item()] };
        DroppedItemCollection.ValidateSaveStructure(valid, FarmMaps.Value);
        DroppedItemCollection.ValidateSaveStructure(null, FarmMaps.Value);
    }

    [Fact]
    public void DropTileSelectionPrefersFacingWithDeterministicFallbacks()
    {
        Assert.True(DroppedItemCollection.TryChooseDropTile(10, 10, new Point(5, 5), new Point(0, 1),
            (_, _) => false, out Point down));
        Assert.Equal(new Point(5, 6), down);

        Assert.True(DroppedItemCollection.TryChooseDropTile(10, 10, new Point(5, 5), new Point(1, 0),
            (_, _) => false, out Point right));
        Assert.Equal(new Point(6, 5), right);

        Assert.True(DroppedItemCollection.TryChooseDropTile(10, 10, new Point(5, 5), default,
            (_, _) => false, out Point defaultFacing));
        Assert.Equal(new Point(5, 6), defaultFacing);

        Assert.True(DroppedItemCollection.TryChooseDropTile(10, 10, new Point(5, 5), new Point(1, 1),
            (_, _) => false, out Point diagonalFacing));
        Assert.Equal(new Point(6, 5), diagonalFacing);

        Assert.True(DroppedItemCollection.TryChooseDropTile(10, 10, new Point(5, 5), new Point(0, 1),
            (x, y) => x == 5 && y == 6, out Point fallback));
        Assert.Equal(new Point(4, 6), fallback);

        Assert.True(DroppedItemCollection.TryChooseDropTile(10, 10, new Point(0, 0), new Point(0, -1),
            (_, _) => false, out Point edge));
        Assert.Equal(new Point(1, 0), edge);

        Assert.False(DroppedItemCollection.TryChooseDropTile(10, 10, new Point(5, 5), new Point(0, 1),
            (_, _) => true, out Point blocked));
        Assert.Equal(default, blocked);
        Assert.False(DroppedItemCollection.TryChooseDropTile(0, 10, new Point(5, 5), new Point(0, 1),
            (_, _) => false, out _));
    }

    [Fact]
    public void DropTileSelectionSkipsTilesOccupiedByExistingDroppedItems()
    {
        var collection = new DroppedItemCollection();
        collection.Add("farmhouse", FarmingItemIds.Stone, 1, CropQuality.Normal, 5 * 16 + 8, 6 * 16 + 8);

        Assert.False(collection.OccupiesTile("farm", 5, 6, 16));
        Assert.True(collection.OccupiesTile("farmhouse", 5, 6, 16));
        Assert.False(collection.OccupiesTile("missing", 5, 6, 16));

        var playerTile = new Point(5, 5);
        var facing = new Point(0, 1);
        Assert.True(DroppedItemCollection.TryChooseDropTile(10, 10, playerTile, facing,
            (x, y) => collection.OccupiesTile("farm", x, y, 16), out Point first));
        Assert.Equal(new Point(5, 6), first);

        collection.Add("farm", FarmingItemIds.Wood, 1, CropQuality.Normal, first.X * 16 + 8, first.Y * 16 + 8);
        Assert.True(collection.OccupiesTile("farm", 5, 6, 16));
        Assert.False(collection.OccupiesTile("farm", 4, 6, 16));
        Assert.True(DroppedItemCollection.TryChooseDropTile(10, 10, playerTile, facing,
            (x, y) => collection.OccupiesTile("farm", x, y, 16), out Point second));

        Assert.Equal(new Point(4, 6), second);
        Assert.NotEqual(first, second);
        Assert.Throws<ArgumentOutOfRangeException>(() => collection.OccupiesTile("farm", 5, 6, 0));
    }

    [Fact]
    public void CollectNearRespectsDelayRadiusQualityAndPartialCapacity()
    {
        var collection = new DroppedItemCollection();
        DroppedItem produce = collection.Add("farm", FarmingItemIds.CropAProduce, 3, CropQuality.Iridium,
            100, 100);
        Inventory inventory = Inventory.Restore(new InventorySaveData
        {
            Slots = Enumerable.Range(0, Inventory.SlotCount).Select(_ => new InventorySlotSaveData()).ToArray(),
        }, Catalog);

        Assert.False(collection.CollectNear("farm", new Vector2(100, 100), 11, inventory, Catalog).Collected);
        collection.Advance(DroppedItemCollection.PickupDelay, "farm");
        Assert.False(collection.CollectNear("farm", new Vector2(200, 200), 11, inventory, Catalog).Collected);
        Assert.Equal(1, collection.Count);

        DroppedPickupResult result = collection.CollectNear("farm", new Vector2(100, 100), 11, inventory, Catalog);

        Assert.True(result.Collected);
        Assert.False(result.InventoryFull);
        Assert.Equal(3, result.Quantity);
        Assert.Equal(FarmingItemIds.CropAProduce, result.ItemId);
        Assert.Equal(0, collection.Count);
        InventorySlot slot = Assert.Single(inventory.Slots, entry => entry.ItemId == FarmingItemIds.CropAProduce);
        Assert.Equal(3, slot.Quantity);
        Assert.Equal(CropQuality.Iridium, slot.Quality);
        Assert.Equal(0, produce.Quantity);
    }

    [Fact]
    public void CollectNearLeavesRemainderWhenInventoryIsPartiallyOrFullyFull()
    {
        var collection = new DroppedItemCollection();
        collection.Add("farm", FarmingItemIds.Wood, 5, CropQuality.Normal, 100, 100,
            age: DroppedItemCollection.PickupDelay);
        int stoneMax = Catalog.Get(FarmingItemIds.Stone).MaxStack;
        int woodMax = Catalog.Get(FarmingItemIds.Wood).MaxStack;
        InventorySlotSaveData[] slots = Enumerable.Range(0, Inventory.SlotCount)
            .Select(_ => new InventorySlotSaveData { ItemId = FarmingItemIds.Stone, Quantity = stoneMax }).ToArray();
        slots[^1] = new InventorySlotSaveData { ItemId = FarmingItemIds.Wood, Quantity = woodMax - 2 };
        Inventory inventory = Inventory.Restore(new InventorySaveData { Slots = slots }, Catalog);

        DroppedPickupResult partial = collection.CollectNear("farm",
            new Vector2(100, 100), DroppedItemCollection.PickupRadius, inventory, Catalog);

        Assert.Equal(2, partial.Quantity);
        Assert.False(partial.InventoryFull);
        DroppedItem remaining = Assert.Single(collection.ForArea("farm"));
        Assert.Equal(3, remaining.Quantity);
        Assert.Equal(woodMax, inventory.Slots[^1].Quantity);

        DroppedPickupResult full = collection.CollectNear("farm",
            new Vector2(100, 100), DroppedItemCollection.PickupRadius, inventory, Catalog);
        Assert.False(full.Collected);
        Assert.True(full.InventoryFull);
        Assert.Equal(FarmingItemIds.Wood, full.ItemId);
        Assert.Equal(3, remaining.Quantity);

        DroppedPickupResult repeated = collection.CollectNear("farm",
            new Vector2(100, 100), DroppedItemCollection.PickupRadius, inventory, Catalog);
        Assert.False(repeated.Collected);
        Assert.False(repeated.InventoryFull);
        Assert.Equal(1, collection.Count);
    }

    [Fact]
    public void ItemDroppedUnderPlayerWaitsUntilPlayerLeavesPickupRadius()
    {
        var collection = new DroppedItemCollection();
        collection.Add("farm", FarmingItemIds.Wood, 2, CropQuality.Normal, 100, 100);
        Inventory inventory = Inventory.Restore(new InventorySaveData
        {
            Slots = Enumerable.Range(0, Inventory.SlotCount).Select(_ => new InventorySlotSaveData()).ToArray(),
        }, Catalog);
        collection.Advance(DroppedItemCollection.PickupDelay, "farm");

        Assert.False(collection.CollectNear("farm", new Vector2(100, 100),
            DroppedItemCollection.PickupRadius, inventory, Catalog).Collected);
        Assert.False(collection.CollectNear("farm", new Vector2(100, 100),
            DroppedItemCollection.PickupRadius, inventory, Catalog).Collected);
        Assert.Equal(1, collection.Count);

        Assert.False(collection.CollectNear("farm", new Vector2(200, 200),
            DroppedItemCollection.PickupRadius, inventory, Catalog).Collected);
        DroppedPickupResult picked = collection.CollectNear("farm", new Vector2(100, 100),
            DroppedItemCollection.PickupRadius, inventory, Catalog);
        Assert.True(picked.Collected);
        Assert.Equal(2, picked.Quantity);
        Assert.Equal(0, collection.Count);
    }

    private static DroppedItemSaveData Item(string id = "dropped.1", string areaId = "farm",
        string itemId = FarmingItemIds.Wood, int quantity = 1, CropQuality quality = CropQuality.Normal,
        int x = 100, int y = 100) =>
        new()
        {
            Id = id,
            AreaId = areaId,
            ItemId = itemId,
            Quantity = quantity,
            Quality = quality,
            X = x,
            Y = y,
        };

    private static DroppedItemsSaveData Save(string itemId, int quantity, CropQuality quality) =>
        new() { Items = [Item(itemId: itemId, quantity: quantity, quality: quality)] };

    private static MapAssets.Definition[] LoadFarmMaps()
    {
        string root = FarmingTestData.ContentRoot();
        string productionRoot = FarmingTestData.ProductionContentRoot();
        PropAssets.Definition definition;
        using (FileStream stream = File.OpenRead(Path.Combine(productionRoot, "Content", "Data", "props.json")))
            definition = PropAssets.ReadDocument(stream);
        Dictionary<string, PropAssets.PropDefinition> props =
            PropAssets.BuildDefinitions(definition, textureSize: null);
        TileMap map = TiledMapReader.Load(Path.Combine(root, "Content", "Maps", "Farm.tmj"));
        MapAssets.Definition farm = MapAssets.Definition.Read(map, "Content/Maps/Farm.tmj", 16,
            new Vector2(16, 16), id => props[id]);
        TileMap farmhouseMap = TiledMapReader.Load(
            Path.Combine(productionRoot, "Content", "Maps", "Farmhouse.tmj"));
        MapAssets.Definition farmhouse = MapAssets.Definition.Read(farmhouseMap,
            "Content/Maps/Farmhouse.tmj", 16, new Vector2(16, 16), id => props[id]);
        return [farm, farmhouse];
    }
}
