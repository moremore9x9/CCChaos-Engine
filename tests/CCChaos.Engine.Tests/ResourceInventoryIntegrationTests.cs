using CCChaos.Game.Farming;
using CCChaos.Game.Resources;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>Reprova o último golpe sem espaço compatível e confirma a retomada após liberar um slot real.</summary>
public sealed class ResourceInventoryIntegrationTests
{
    [Fact]
    public void CompatibleStackWithAllTwelveSlotsOccupiedAcceptsTransitionReward()
    {
        var harness = new ResourceGameplayHarness(ResourceGameplayHarness.LoadFarmMap(),
            ResourceGameplayHarness.LoadCatalog(), "farm");
        ResourceState tree = harness.Session.Get("farm.tree.west_b");
        for (int hit = 1; hit <= 9; hit++)
            Assert.False(harness.Execute(tree, FarmingItemIds.Axe).StateChanged);

        Inventory inventory = harness.Farming.Inventory;
        while (inventory.Slots.Any(slot => slot.IsEmpty))
            Assert.Equal(99, inventory.Add(FarmingItemIds.Wood, 99, harness.Farming.Items));
        Assert.All(inventory.Slots, slot => Assert.False(slot.IsEmpty));
        Assert.True(inventory.Remove(FarmingItemIds.Wood, 12, harness.Farming.Items));
        Assert.All(inventory.Slots, slot => Assert.False(slot.IsEmpty));
        Assert.True(inventory.CanAdd(FarmingItemIds.Wood, 12, harness.Farming.Items));

        int before = inventory.Count(FarmingItemIds.Wood);
        ResourceActionResult result = harness.Execute(tree, FarmingItemIds.Axe);

        Assert.True(result.StateChanged);
        Assert.Equal(ResourceStage.Stump, tree.Stage);
        Assert.Equal(before + 12, inventory.Count(FarmingItemIds.Wood));
        Assert.True(harness.Grid.IsSolid(3, 25));
    }

    [Fact]
    public void FullInventoryRejectsFinalStumpHitAtomicallyAndRetryAfterRemovalSucceeds()
    {
        var harness = new ResourceGameplayHarness(ResourceGameplayHarness.LoadFarmMap(),
            ResourceGameplayHarness.LoadCatalog(), "farm");
        ResourceState tree = harness.Session.Get("farm.tree.west_b");
        for (int hit = 1; hit <= 9; hit++)
            Assert.False(harness.Execute(tree, FarmingItemIds.Axe).StateChanged);
        Assert.True(harness.Execute(tree, FarmingItemIds.Axe).StateChanged);
        Assert.Equal(ResourceStage.Stump, tree.Stage);
        Assert.Equal(12, harness.Farming.Inventory.Count(FarmingItemIds.Wood));

        for (int fill = 0; fill < 5; fill++)
            Assert.Equal(99, harness.Farming.Inventory.Add(FarmingItemIds.Wood, 99,
                harness.Farming.Items));
        Assert.Equal(87, harness.Farming.Inventory.Add(FarmingItemIds.Wood, 87,
            harness.Farming.Items));
        Assert.Equal(Inventory.SlotCount, harness.Farming.Inventory.Slots.Count(slot => !slot.IsEmpty));
        Assert.False(harness.Farming.Inventory.CanAdd(FarmingItemIds.Wood, 12,
            harness.Farming.Items));

        for (int hit = 1; hit <= 4; hit++)
            Assert.False(harness.Execute(tree, FarmingItemIds.Axe).StateChanged);
        int version = harness.Session.Version;
        int wood = harness.Farming.Inventory.Count(FarmingItemIds.Wood);
        ResourceActionResult refused = harness.Execute(tree, FarmingItemIds.Axe);
        Assert.False(refused.StateChanged);
        Assert.Equal(harness.Farming.Messages.InventoryFull, refused.Message);
        Assert.Equal(ResourceStage.Stump, tree.Stage);
        Assert.Equal(1, tree.RemainingHits);
        Assert.Equal(version, harness.Session.Version);
        Assert.Equal(wood, harness.Farming.Inventory.Count(FarmingItemIds.Wood));
        Assert.True(harness.Grid.IsSolid(3, 25));

        Assert.True(harness.Farming.Inventory.Remove(FarmingItemIds.Wood, 99, harness.Farming.Items));
        ResourceActionResult retry = harness.Execute(tree, FarmingItemIds.Axe);
        Assert.True(retry.StateChanged);
        Assert.Equal(ResourceStage.Removed, tree.Stage);
        Assert.Equal(wood - 99 + 5, harness.Farming.Inventory.Count(FarmingItemIds.Wood));
        Assert.False(harness.Grid.IsSolid(3, 25));
    }
}
