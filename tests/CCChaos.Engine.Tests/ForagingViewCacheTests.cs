using CCChaos.Game.Calendar;
using CCChaos.Game.Foraging;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class ForagingViewCacheTests
{
    [Fact]
    public void SteadyStateReadsReuseViewsWithoutAllocatingAndRefreshAfterMutations()
    {
        ForagingSession session = ForagingTestData.Create();
        session.AdvanceDay(1, WeatherKind.Sunny);
        const string mapId = ForagingTestData.MeadowMapId;
        long day = session.LastProcessedDay;

        for (int index = 0; index < 10; index++)
        {
            _ = session.ActiveForMap(mapId);
            _ = session.TreesForMap(mapId);
            _ = session.BushesForMap(mapId, day);
        }
        IReadOnlyList<ActiveForageView> active = session.ActiveForMap(mapId);
        IReadOnlyList<WildTreeView> trees = session.TreesForMap(mapId);
        IReadOnlyList<ForageBushView> bushes = session.BushesForMap(mapId, day);
        Assert.True(active.Count > 0, "O cenário de medição precisa conter views ativas.");
        Assert.Same(active, session.ActiveForMap(mapId));
        Assert.Same(trees, session.TreesForMap(mapId));
        Assert.Same(bushes, session.BushesForMap(mapId, day));

        long before = GC.GetAllocatedBytesForCurrentThread();
        int total = 0;
        for (int index = 0; index < 1000; index++)
            total += session.ActiveForMap(mapId).Count + session.TreesForMap(mapId).Count
                + session.BushesForMap(mapId, day).Count;
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Equal((active.Count + trees.Count + bushes.Count) * 1000, total);
        Assert.Equal(0, allocated);

        ActiveForageView collected = active[0];
        ForageActionOutcome outcome = session.CollectAt(mapId, collected.TileX, collected.TileY, day,
            ForagingTestData.NewInventory(), ForagingTestData.Items);
        Assert.Equal(ForageActionResult.Collected, outcome.Result);
        IReadOnlyList<ActiveForageView> afterCollect = session.ActiveForMap(mapId);
        Assert.NotSame(active, afterCollect);
        Assert.Equal(active.Count - 1, afterCollect.Count);
        Assert.DoesNotContain(afterCollect, item => item.Id == collected.Id);

        IReadOnlyList<ForageBushView> nextDay = session.BushesForMap(mapId, day + 1);
        Assert.Equal(bushes.Count, nextDay.Count);
        Assert.Same(nextDay, session.BushesForMap(mapId, day + 1));
    }
}
