using CCChaos.Engine.Entities;
using CCChaos.Engine.Persistence;
using CCChaos.Engine.Simulation;
using CCChaos.Engine.World;
using CCChaos.Game;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class DemoTemporalPersistenceTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "ccchaos-temporal-save-" + Guid.NewGuid().ToString("N"));
    private JsonSaveStore<DemoSaveData> Store() => new(new TestLocation(_directory), "save.json", version: 1);

    [Fact]
    public void InactiveAreaProgressSurvivesReentryAndSaveRestartWithoutRepeating()
    {
        var clock = new SimulationClock(
            DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
        var world = new WorldState();
        AreaWorldState courtyard = world.GetOrCreate(DemoTemporalProgression.MarkerAreaId);
        AreaWorldState room = world.GetOrCreate("farmhouse");
        Assert.True(courtyard.TryAdd("tree", new Point(4, 5), out PlacedObjectState? courtyardTree));
        Assert.True(room.TryAdd("tree", new Point(2, 3), out PlacedObjectState? roomTree));

        Assert.False(DemoTemporalProgression.Reconcile(courtyard, clock.WorldTicks));

        // The courtyard is inactive while elapsed world time advances in the room.
        Assert.Equal(DemoTemporalProgression.MarkerBoundaryTicks, clock.Advance(TimeSpan.FromSeconds(84)));
        Assert.Equal(DemoTemporalProgression.MarkerBoundaryTicks, clock.WorldTicks);
        Assert.False(DemoTemporalProgression.Reconcile(room, clock.WorldTicks));
        Assert.Equal(0, courtyard.LastProcessedWorldTicks);

        // Reentering reconciles the courtyard once; a repeated entry at the same time is idempotent.
        Assert.True(DemoTemporalProgression.Reconcile(courtyard, clock.WorldTicks));
        Assert.True(DemoTemporalProgression.IsMarkerReached(courtyard));
        Assert.False(DemoTemporalProgression.Reconcile(courtyard, clock.WorldTicks));

        AreaSaveData[] areaSnapshots = world.Areas.Values
            .Select(area => new AreaSaveData
            {
                AreaId = area.AreaId,
                PlacedObjects = area.GetAll().ToArray(),
                LastProcessedWorldTicks = area.LastProcessedWorldTicks,
            })
            .ToArray();
        var save = new DemoSaveData
        {
            AreaId = "farmhouse",
            Player = new EntityState("player", 32, 32),
            Npcs = [],
            Audio = new DemoAudioSettings { MusicVolume = 0.1f, EffectsVolume = 0.35f, Muted = false },
            Areas = areaSnapshots,
            WorldTime = clock.CaptureState(),
        };
        Assert.True(Store().Save(save).Succeeded);

        // A new store and reconstructed session represent loading after application restart.
        SaveLoadResult<DemoSaveData> loaded = Store().Load();
        Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
        loaded.Value!.ValidateTemporalState(new SimulationClock(
            DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator));
        (SimulationClock restoredClock, WorldState restoredWorld) = loaded.Value.CreateRestoredState(clock);

        Assert.Equal("farmhouse", loaded.Value.AreaId);
        Assert.Equal(clock.CaptureState(), restoredClock.CaptureState());
        Assert.True(restoredWorld.TryGet(DemoTemporalProgression.MarkerAreaId, out AreaWorldState? restoredCourtyard));
        Assert.Equal(DemoTemporalProgression.MarkerBoundaryTicks, restoredCourtyard!.LastProcessedWorldTicks);
        Assert.True(DemoTemporalProgression.IsMarkerReached(restoredCourtyard));
        Assert.True(restoredCourtyard.TryGetAt(new Point(4, 5), out PlacedObjectState? restoredCourtyardTree));
        Assert.Equal(courtyardTree!.Id, restoredCourtyardTree!.Id);
        Assert.True(restoredWorld.TryGet("farmhouse", out AreaWorldState? restoredRoom));
        Assert.True(restoredRoom!.TryGetAt(new Point(2, 3), out PlacedObjectState? restoredRoomTree));
        Assert.Equal(roomTree!.Id, restoredRoomTree!.Id);
        Assert.False(DemoTemporalProgression.Reconcile(restoredCourtyard, restoredClock.WorldTicks));
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }

    private sealed record TestLocation(string DirectoryPath) : IStorageLocation;
}
