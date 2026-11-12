using CCChaos.Engine.World;
using CCChaos.Game;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class DemoTemporalProgressionTests
{
    [Fact]
    public void ReconcilesCourtyardAfterBoundaryWhenReturningFromAnotherArea()
    {
        var world = new WorldState();
        AreaWorldState courtyard = world.GetOrCreate(DemoTemporalProgression.MarkerAreaId);
        AreaWorldState room = world.GetOrCreate("room");
        long boundary = DemoTemporalProgression.MarkerBoundaryTicks;

        Assert.False(DemoTemporalProgression.Reconcile(courtyard, boundary - 1));
        Assert.False(DemoTemporalProgression.IsMarkerReached(courtyard));

        // A time jump in another active area does not simulate or mutate the inactive courtyard.
        Assert.False(DemoTemporalProgression.Reconcile(room, boundary + 100));
        Assert.Equal(0, courtyard.LastProcessedWorldTicks);

        Assert.True(DemoTemporalProgression.Reconcile(courtyard, boundary + 100));
        Assert.True(DemoTemporalProgression.IsMarkerReached(courtyard));
        Assert.Equal(boundary, courtyard.LastProcessedWorldTicks);
    }

    [Fact]
    public void ReenteringWithoutMoreTimeDoesNotRepeatProgression()
    {
        AreaWorldState courtyard = new(DemoTemporalProgression.MarkerAreaId);
        long boundary = DemoTemporalProgression.MarkerBoundaryTicks;

        Assert.True(DemoTemporalProgression.Reconcile(courtyard, boundary));
        Assert.False(DemoTemporalProgression.Reconcile(courtyard, boundary));
        Assert.False(DemoTemporalProgression.Reconcile(courtyard, boundary + 1));
        Assert.Equal(boundary, courtyard.LastProcessedWorldTicks);
    }

    [Fact]
    public void RestorePreservesProgressionMarkerAndRejectsBackwardUpdates()
    {
        var original = new AreaWorldState(DemoTemporalProgression.MarkerAreaId);
        long boundary = DemoTemporalProgression.MarkerBoundaryTicks;
        Assert.True(DemoTemporalProgression.Reconcile(original, boundary));
        var restored = new AreaWorldState(original.AreaId);
        restored.Restore([], original.LastProcessedWorldTicks);

        Assert.True(DemoTemporalProgression.IsMarkerReached(restored));
        Assert.False(DemoTemporalProgression.Reconcile(restored, boundary));
    }

    [Fact]
    public void ReconcileRejectsNegativeOrRetrogradeWorldTime()
    {
        AreaWorldState courtyard = new(DemoTemporalProgression.MarkerAreaId);
        Assert.Throws<ArgumentOutOfRangeException>(() => DemoTemporalProgression.Reconcile(courtyard, -1));
        courtyard.RecordTemporalProgress(10);

        Assert.Throws<InvalidDataException>(() => DemoTemporalProgression.Reconcile(courtyard, 9));
        Assert.Equal(10, courtyard.LastProcessedWorldTicks);
    }

    [Fact]
    public void AreaWorldRestoreRejectsInvalidSnapshotWithoutReplacingCurrentState()
    {
        var area = new AreaWorldState("courtyard");
        Assert.True(area.TryAdd("tree", new Point(2, 2), out PlacedObjectState? existing));
        area.RecordTemporalProgress(10);
        var duplicate = new PlacedObjectState
        {
            Id = existing!.Id,
            DefinitionId = "tree",
            TileX = 3,
            TileY = 3,
        };

        Assert.Throws<InvalidDataException>(() => area.Restore([existing, duplicate], 20));

        Assert.Equal(1, area.Count);
        Assert.Equal(10, area.LastProcessedWorldTicks);
        Assert.True(area.TryGetAt(new Point(2, 2), out PlacedObjectState? unchanged));
        Assert.Same(existing, unchanged);
    }
}
