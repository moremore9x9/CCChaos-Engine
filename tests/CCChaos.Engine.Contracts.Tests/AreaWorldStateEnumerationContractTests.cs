using CCChaos.Engine.World;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Contracts.Tests;

public sealed class AreaWorldStateEnumerationContractTests
{
    [Fact]
    public void EnumerateMatchesGetAllAndDoesNotBoxInSteadyState()
    {
        var area = new AreaWorldState("sample-area");
        for (int index = 0; index < 32; index++)
            Assert.True(area.TryAdd("fixture", new Point(index % 8, index / 8), out _));

        List<string> expected = area.GetAll().Select(item => item.Id).ToList();
        var actual = new List<string>();
        foreach (PlacedObjectState item in area.Enumerate())
            actual.Add(item.Id);
        Assert.Equal(expected, actual);

        // Aquece o JIT antes de medir uma iteração direta sobre o enumerador struct.
        int sum = 0;
        foreach (PlacedObjectState item in area.Enumerate())
            sum += item.TileX;
        Assert.True(sum >= 0);

        long before = GC.GetAllocatedBytesForCurrentThread();
        foreach (PlacedObjectState item in area.Enumerate())
            sum += item.TileX;
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, allocated);
        Assert.Equal(32, area.Count);
    }
}
