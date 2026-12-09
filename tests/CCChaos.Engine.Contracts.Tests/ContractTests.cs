using System.Text.Json;
using CCChaos.Engine.Containers;
using CCChaos.Engine.World;
using Xunit;

namespace CCChaos.Engine.Contracts.Tests;

public sealed class ContainerContractTests
{
    private static readonly IReadOnlyDictionary<string, string> Sealed = new Dictionary<string, string>
    {
        ["seal"] = "blue",
        ["origin"] = "warehouse",
    };

    private static ItemContainer Crate(int capacity) =>
        new(capacity, new FixedContainerPolicy(5, acceptedItems: ["token", "crate"]));

    [Fact]
    public void FullTransferConservesQuantityAndAttributes()
    {
        var warehouse = Crate(2);
        var hall = Crate(2);
        var token = new ItemStack("token", 4, Sealed);
        warehouse.TrySet(0, token);

        TransferResult result = ContainerTransfer.Transfer(warehouse, 0, hall, 0, 4);

        Assert.Equal(TransferOutcome.Moved, result.Outcome);
        Assert.Equal(0, warehouse.Count("token"));
        Assert.Equal(4, hall.Count("token", Sealed));
        Assert.Equal("blue", hall.Slots[0]!.Attributes["seal"]);
    }

    [Fact]
    public void PartialTransferLeavesRemainderInSource()
    {
        var warehouse = Crate(2);
        var hall = Crate(2);
        warehouse.TrySet(0, new ItemStack("token", 4));
        hall.TrySet(1, new ItemStack("token", 3));

        TransferResult result = ContainerTransfer.Transfer(warehouse, 0, hall, 1, 4);

        Assert.Equal(TransferOutcome.PartiallyMoved, result.Outcome);
        Assert.Equal(2, result.Moved);
        Assert.Equal(2, result.Remaining);
        Assert.Equal(2, warehouse.Count("token"));
        Assert.Equal(5, hall.Count("token"));
    }

    [Fact]
    public void RefusalLeavesBothContainersUntouched()
    {
        var warehouse = Crate(1);
        var hall = Crate(1);
        warehouse.TrySet(0, new ItemStack("token", 2, Sealed));
        hall.TrySet(0, new ItemStack("token", 1));

        long leftRevision = warehouse.Revision;
        long rightRevision = hall.Revision;
        TransferResult result = ContainerTransfer.Transfer(warehouse, 0, hall, 0, 2);

        Assert.Equal(TransferOutcome.Refused, result.Outcome);
        Assert.Equal(leftRevision, warehouse.Revision);
        Assert.Equal(rightRevision, hall.Revision);
        Assert.Equal(2, warehouse.Count("token"));
        Assert.Equal(1, hall.Count("token"));
    }

    [Fact]
    public void PolicyRejectsUnknownItemAndInvalidCapacity()
    {
        var hall = Crate(1);
        Assert.Throws<ArgumentException>(() => hall.TrySet(0, new ItemStack("sword", 1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ItemContainer(0, new FixedContainerPolicy(5)));
    }

    [Fact]
    public void CursorNeverDuplicatesOrDeletesItems()
    {
        var warehouse = Crate(2);
        var hall = Crate(2);
        warehouse.TrySet(0, new ItemStack("crate", 2, Sealed));
        var cursor = new ContainerCursor();

        Assert.True(cursor.TryPickup(warehouse, 0, 1));
        Assert.Equal(1, warehouse.Slots[0]!.Quantity);
        Assert.Equal(1, cursor.Held!.Quantity);
        Assert.True(cursor.TryPlace(hall, 1));
        Assert.Null(cursor.Held);
        Assert.Equal(1, hall.Count("crate", Sealed));
        Assert.Equal(2, warehouse.Count("crate", Sealed) + hall.Count("crate", Sealed));
    }
}

public sealed class AreaGraphContractTests
{
    private sealed record Fixture(string InitialArea, string InitialEntry, AreaFixture[] Areas, LinkFixture[] Links);
    private sealed record AreaFixture(string Id, string[] Entries);
    private sealed record LinkFixture(string Area, string Portal, string TargetArea, string TargetEntry);

    private static AreaGraph LoadNeutralFixture()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "neutral-areas.json");
        Fixture fixture = JsonSerializer.Deserialize<Fixture>(File.ReadAllText(path),
            new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        var graph = new AreaGraph();
        foreach (AreaFixture area in fixture.Areas)
            graph.Register(new AreaNode(area.Id, area.Entries));
        foreach (LinkFixture link in fixture.Links)
            graph.Connect(link.Area, new AreaLink(link.Portal, link.TargetArea, link.TargetEntry));
        graph.ValidateReachable(fixture.InitialArea, fixture.InitialEntry);
        return graph;
    }

    [Fact]
    public void ThreeNeutralAreasRegisterAndResolveWithoutGameAssumptions()
    {
        AreaGraph graph = LoadNeutralFixture();

        Assert.Equal(3, graph.Areas.Count);
        Assert.Equal(new AreaDestination("hall", "warehouseGate"), graph.Resolve("warehouse", "toHall"));
        var visit = graph.Resolve("warehouse", "toHall");
        Assert.Equal(new AreaDestination("garden", "hallGate"), graph.Resolve(visit.AreaId, "toGarden"));
    }

    [Fact]
    public void InvalidDestinationFailsWithoutMutatingTheGraph()
    {
        var graph = new AreaGraph();
        graph.Register(new AreaNode("warehouse", "door"));
        Assert.Throws<ArgumentException>(() => graph.Connect("warehouse",
            new AreaLink("north", "hall", "door")));
        Assert.False(graph.TryResolve("warehouse", "north", out _));
    }

    [Fact]
    public void UnreachableAreaIsRejected()
    {
        var graph = new AreaGraph();
        graph.Register(new AreaNode("warehouse", "door"));
        graph.Register(new AreaNode("hall", "door"));
        graph.Register(new AreaNode("garden", "door"));
        graph.Connect("warehouse", new AreaLink("north", "hall", "door"));
        Assert.Throws<InvalidDataException>(() => graph.ValidateReachable("warehouse", "door"));
    }

    [Fact]
    public void ThirdAreaRequiresRegistrationOnly()
    {
        var graph = new AreaGraph();
        graph.Register(new AreaNode("warehouse", "door"));
        graph.Register(new AreaNode("hall", "door"));
        graph.Register(new AreaNode("garden", "door"));
        graph.Connect("warehouse", new AreaLink("north", "hall", "door"));
        graph.Connect("hall", new AreaLink("east", "garden", "door"));
        graph.ValidateReachable("warehouse", "door");
        Assert.Equal(3, graph.Areas.Count);
    }
}
