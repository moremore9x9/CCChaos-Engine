using CCChaos.Engine.World;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class SprinklerDomainTests
{
    [Fact]
    public void CatalogHasThreeAuthoredRanges()
    {
        Assert.Equal(3, SprinklerCatalog.All.Count);
        SprinklerDefinition basic = SprinklerCatalog.Get(SprinklerCatalog.BasicId);
        SprinklerDefinition quality = SprinklerCatalog.Get(SprinklerCatalog.QualityId);
        SprinklerDefinition iridium = SprinklerCatalog.Get(SprinklerCatalog.IridiumId);

        Assert.Equal(4, SprinklerCatalog.Coverage(basic, new Point(10, 10)).Count);
        Assert.Equal(8, SprinklerCatalog.Coverage(quality, new Point(10, 10)).Count);
        Assert.Equal(24, SprinklerCatalog.Coverage(iridium, new Point(10, 10)).Count);
        Assert.DoesNotContain(new Point(10, 10), SprinklerCatalog.Coverage(iridium, new Point(10, 10)));
        Assert.Contains(new Point(9, 10), SprinklerCatalog.Coverage(basic, new Point(10, 10)));
        Assert.Contains(new Point(12, 12), SprinklerCatalog.Coverage(iridium, new Point(10, 10)));
    }

    [Fact]
    public void MorningIrrigationWatersOnlyTilledDryCoveredTiles()
    {
        ItemCatalog items = FarmingTestData.Items();
        CropCatalog crops = FarmingTestData.Crops();
        FarmlandCatalog farmland = FarmingTestData.Farmland();
        FarmingState state = FarmingState.CreateStarting(items);
        state.SetTile("farm", 9, 20, FarmTileState.Untilled.Till(), crops, farmland);
        state.SetTile("farm", 9, 22, FarmTileState.Untilled.Till(), crops, farmland);

        var world = new WorldState();
        Assert.True(world.GetOrCreate("farm").TryAdd(SprinklerCatalog.BasicId, new Point(9, 21), out _));

        int watered = SprinklerIrrigation.Apply(state, crops, farmland, world);

        Assert.Equal(2, watered);
        Assert.True(state.GetTile("farm", 9, 20).IsWatered);
        Assert.True(state.GetTile("farm", 9, 22).IsWatered);
        Assert.False(state.GetTile("farm", 9, 21).IsWatered);
        Assert.False(state.GetTile("farm", 9, 19).IsWatered);
    }

    [Fact]
    public void IrrigationIsIdempotentAndSkipsUntilledSoil()
    {
        ItemCatalog items = FarmingTestData.Items();
        CropCatalog crops = FarmingTestData.Crops();
        FarmlandCatalog farmland = FarmingTestData.Farmland();
        FarmingState state = FarmingState.CreateStarting(items);
        state.SetTile("farm", 9, 20, FarmTileState.Untilled.Till(), crops, farmland);
        var world = new WorldState();
        world.GetOrCreate("farm").TryAdd(SprinklerCatalog.QualityId, new Point(9, 21), out _);

        Assert.Equal(1, SprinklerIrrigation.Apply(state, crops, farmland, world));
        Assert.Equal(0, SprinklerIrrigation.Apply(state, crops, farmland, world));
        Assert.False(state.GetTile("farm", 10, 20).IsWatered);
        Assert.True(state.GetTile("farm", 9, 20).IsWatered);
    }

    [Fact]
    public void SprinklerInAnotherAreaIsProcessedWithoutPlayerPresence()
    {
        ItemCatalog items = FarmingTestData.Items();
        CropCatalog crops = FarmingTestData.Crops();
        FarmlandCatalog farmland = FarmingTestData.Farmland();
        FarmingState state = FarmingState.CreateStarting(items);
        state.SetTile("farm", 65, 24, FarmTileState.Untilled.Till(), crops, farmland);
        var world = new WorldState();
        world.GetOrCreate("farm").TryAdd(SprinklerCatalog.IridiumId, new Point(65, 25), out _);

        Assert.Equal(1, SprinklerIrrigation.Apply(state, crops, farmland, world));
        Assert.True(state.GetTile("farm", 65, 24).IsWatered);
    }
}
