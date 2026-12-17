using CCChaos.Game.Farming;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class PlaceableCatalogTests
{
    [Fact]
    public void AllSprinklerItemsMapToStablePlacedDefinitions()
    {
        Assert.Equal(3, PlaceableCatalog.All.Count);
        foreach (PlaceableDefinition definition in PlaceableCatalog.All)
        {
            Assert.True(PlaceableCatalog.TryGetByPlacedId(definition.PlacedId, out PlaceableDefinition? byPlaced));
            Assert.True(PlaceableCatalog.TryGetByItemId(definition.ItemId, out PlaceableDefinition? byItem));
            Assert.Same(definition, byPlaced);
            Assert.Same(definition, byItem);
            Assert.Equal(1, definition.FootprintTiles.X);
            Assert.Equal(1, definition.FootprintTiles.Y);
            Assert.NotNull(definition.Sprinkler);
            Assert.True(SprinklerCatalog.TryGet(definition.PlacedId, out _));
        }

        Assert.True(PlaceableCatalog.IsSprinkler("sprinkler.basic"));
        Assert.True(PlaceableCatalog.IsSprinkler("sprinkler.iridium"));
        Assert.False(PlaceableCatalog.IsSprinkler("tree"));
        Assert.False(PlaceableCatalog.IsSprinkler("sprinkler.unknown"));
    }
}
