using CCChaos.Engine.Maps;
using CCChaos.Engine.Randomness;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Contracts.Tests;

public sealed class TileGridQueryReachabilityTests
{
    [Fact]
    public void Reachable_RespeitaBarreirasEIgnoraOrigensInvalidas()
    {
        GridReachability reach = TileGridQuery.Reachable(6, 4,
            [new Point(0, 0), new Point(99, 0), new Point(2, 1), new Point(5, 3)],
            (x, y) => x != 2 && x != 4);
        Assert.True(reach.IsReachable(0, 0));
        Assert.True(reach.IsReachable(1, 2));
        Assert.True(reach.IsReachable(5, 3));
        Assert.False(reach.IsReachable(3, 0));
        Assert.False(reach.IsReachable(2, 1));
        Assert.False(reach.IsReachable(-1, 0));
        Assert.Equal(reach.ReachableCount, reach.Cells.Count);
        Assert.Contains(new Point(5, 3), reach.Cells);
        Assert.Equal(reach.Cells.OrderBy(p => p.Y).ThenBy(p => p.X), reach.Cells);
    }

    [Fact]
    public void SelectCandidates_EhDeterministicoERespeitaDistanciaExclusaoELimite()
    {
        var candidates = new List<Point>();
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++) candidates.Add(new Point(x, y));
        var rngA = new DeterministicRandom(0x31A1UL);
        var rngB = new DeterministicRandom(0x31A1UL);
        IReadOnlyList<Point> a = TileGridQuery.SelectCandidates(candidates, 8, 8, 2,
            (x, y) => x == 0 && y == 0, 12, rngA);
        IReadOnlyList<Point> b = TileGridQuery.SelectCandidates(candidates.OrderBy(p => p.X).ToList(), 8, 8, 2,
            (x, y) => x == 0 && y == 0, 12, rngB);
        Assert.Equal(a, b);
        Assert.True(a.Count <= 12);
        Assert.DoesNotContain(new Point(0, 0), a);
        for (int i = 0; i < a.Count; i++)
            for (int j = i + 1; j < a.Count; j++)
                Assert.True(Math.Max(Math.Abs(a[i].X - a[j].X), Math.Abs(a[i].Y - a[j].Y)) >= 2);
    }

    [Fact]
    public void SelectCandidates_LimitaPorMaximoEMaximoZero()
    {
        var candidates = new[] { new Point(0, 0), new Point(4, 0), new Point(0, 4) };
        Assert.Empty(TileGridQuery.SelectCandidates(candidates, 8, 8, 1, null, 0, new DeterministicRandom(1)));
        var selected = TileGridQuery.SelectCandidates(candidates, 8, 8, 1, null, 2, new DeterministicRandom(1));
        Assert.Equal(2, selected.Count);
    }
}
