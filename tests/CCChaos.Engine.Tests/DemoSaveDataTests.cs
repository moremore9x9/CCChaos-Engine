using System.Text.Json;
using CCChaos.Engine.Entities;
using CCChaos.Engine.Persistence;
using CCChaos.Engine.Simulation;
using CCChaos.Engine.World;
using CCChaos.Game;
using CCChaos.Game.Combat;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class DemoSaveDataTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "ccchaos-demo-save-tests-" + Guid.NewGuid().ToString("N"));
    private JsonSaveStore<DemoSaveData> Store() => new(new TestLocation(_directory), "save.json", version: 1);

    [Fact]
    public void VersionOneSaveWithoutTemporalFieldsLoadsWithZeroDefaults()
    {
        JsonSaveStore<DemoSaveData> store = Store();
        Directory.CreateDirectory(_directory);
        File.WriteAllText(store.FilePath,
            """{"version":1,"data":{"areaId":"farm","player":{"id":"player","x":32,"y":32},"npcs":[],"audio":{"musicVolume":0.1,"effectsVolume":0.35,"muted":false}}}""");

        SaveLoadResult<DemoSaveData> result = store.Load();

        Assert.Equal(SaveLoadStatus.Loaded, result.Status);
        Assert.Equal(new SimulationClockState(0, 0,
            DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator), result.Value!.WorldTime);
        Assert.Empty(result.Value.Areas!);
        Assert.Null(result.Value.Farming);
        Assert.Equal(270f, result.Value.SavedPlayerEnergy);
        Assert.Equal(270f, result.Value.SavedPlayerMaximumEnergy);
        Assert.False(result.Value.SavedPlayerExhausted);
        result.Value.ValidateTemporalState(new SimulationClock(
            DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator));
        (SimulationClock restoredClock, WorldState restoredWorld) = result.Value.CreateRestoredState(new SimulationClock(
            DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator));
        Assert.Equal(0, restoredClock.WorldTicks);
        Assert.Empty(restoredWorld.Areas);
    }

    [Fact]
    public void VersionOneAreaSaveWithoutProgressMarkerDefaultsToZero()
    {
        JsonSaveStore<DemoSaveData> store = Store();
        Directory.CreateDirectory(_directory);
        File.WriteAllText(store.FilePath,
            """{"version":1,"data":{"areaId":"farm","player":{"id":"player","x":32,"y":32},"npcs":[],"audio":{"musicVolume":0.1,"effectsVolume":0.35,"muted":false},"areas":[{"areaId":"farm","placedObjects":[]}]}}""");

        SaveLoadResult<DemoSaveData> result = store.Load();

        Assert.Equal(SaveLoadStatus.Loaded, result.Status);
        Assert.Equal(0, result.Value!.Areas![0].LastProcessedWorldTicks);
        Assert.Equal(0, result.Value.CreateWorldState().GetOrCreate("farm").LastProcessedWorldTicks);
    }

    [Fact]
    public void SaveRoundTripPreservesWorldTimeAndInactiveAreaProgress()
    {
        JsonSaveStore<DemoSaveData> store = Store();
        var data = CreateData(
            new SimulationClockState(3 * TimeSpan.TicksPerHour, 5,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator),
            [
                new AreaSaveData
                {
                    AreaId = "farmhouse",
                    PlacedObjects =
                    [
                        new PlacedObjectState
                        {
                            Id = "placed.farmhouse.3.4.1",
                            DefinitionId = "tree",
                            TileX = 3,
                            TileY = 4,
                        },
                    ],
                    LastProcessedWorldTicks = 2 * TimeSpan.TicksPerHour,
                },
                new AreaSaveData
                {
                    AreaId = "farm",
                    PlacedObjects =
                    [
                        new PlacedObjectState
                        {
                            Id = "placed.farm.6.9.1",
                            DefinitionId = "tree",
                            TileX = 6,
                            TileY = 9,
                        },
                    ],
                    LastProcessedWorldTicks = TimeSpan.TicksPerHour,
                },
            ]);

        Assert.True(store.Save(data).Succeeded);
        SaveLoadResult<DemoSaveData> loaded = Store().Load();

        Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
        Assert.Equal(data.WorldTime, loaded.Value!.WorldTime);
        var clockTemplate = new SimulationClock(
            DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
        clockTemplate.Advance(TimeSpan.FromSeconds(7));
        loaded.Value.ValidateTemporalState(clockTemplate);
        SimulationClockState templateState = clockTemplate.CaptureState();
        (SimulationClock restoredClock, WorldState restored) = loaded.Value.CreateRestoredState(clockTemplate);
        Assert.Equal(data.WorldTime, restoredClock.CaptureState());
        Assert.Equal(templateState, clockTemplate.CaptureState());
        Assert.True(restored.TryGet("farmhouse", out AreaWorldState? room));
        Assert.Equal(2 * TimeSpan.TicksPerHour, room!.LastProcessedWorldTicks);
        Assert.True(room.TryGetAt(new Microsoft.Xna.Framework.Point(3, 4), out PlacedObjectState? placed));
        Assert.Equal("placed.farmhouse.3.4.1", placed!.Id);
        Assert.True(restored.TryGet("farm", out AreaWorldState? farm));
        Assert.Equal(TimeSpan.TicksPerHour, farm!.LastProcessedWorldTicks);
        Assert.True(farm.TryGetAt(new Microsoft.Xna.Framework.Point(6, 9), out PlacedObjectState? farmPlaced));
        Assert.Equal("placed.farm.6.9.1", farmPlaced!.Id);

        using JsonDocument document = JsonDocument.Parse(File.ReadAllBytes(store.FilePath));
        Assert.Equal(1, document.RootElement.GetProperty("version").GetInt32());
    }

    [Fact]
    public void InvalidSavedWorldTimeDoesNotChangeCurrentClockOrWorld()
    {
        JsonSaveStore<DemoSaveData> store = Store();
        var invalid = CreateData(new SimulationClockState(-1, 0,
            DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator), []);
        Assert.True(store.Save(invalid).Succeeded);
        byte[] publishedBytes = File.ReadAllBytes(store.FilePath);

        var currentClock = new SimulationClock(
            DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
        currentClock.Advance(TimeSpan.FromSeconds(7));
        SimulationClockState currentClockState = currentClock.CaptureState();
        var currentWorld = new WorldState();
        AreaWorldState currentArea = currentWorld.GetOrCreate("farmhouse");
        Assert.True(currentArea.TryAdd("tree", new Microsoft.Xna.Framework.Point(2, 2), out _));
        int currentObjectCount = currentArea.Count;

        SaveLoadResult<DemoSaveData> loaded = store.Load();
        Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
        Assert.Throws<ArgumentOutOfRangeException>(() => loaded.Value!.CreateRestoredState(currentClock));

        Assert.Equal(currentClockState, currentClock.CaptureState());
        Assert.Equal(currentObjectCount, currentArea.Count);
        Assert.True(currentWorld.TryGet("farmhouse", out AreaWorldState? unchanged));
        Assert.Same(currentArea, unchanged);
        Assert.Equal(publishedBytes, File.ReadAllBytes(store.FilePath));
    }

    [Fact]
    public void RejectsProgressMarkerAheadOfWorldTime()
    {
        var data = CreateData(
            new SimulationClockState(10, 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator),
            [
                new AreaSaveData { AreaId = "farm", PlacedObjects = [], LastProcessedWorldTicks = 11 },
            ]);

        Assert.Throws<InvalidDataException>(() => data.ValidateTemporalState(new SimulationClock(
            DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator)));
    }

    [Fact]
    public void RejectsNegativeAreaProgressMarker()
    {
        var data = CreateData(
            new SimulationClockState(10, 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator),
            [
                new AreaSaveData { AreaId = "farm", PlacedObjects = [], LastProcessedWorldTicks = -1 },
            ]);

        Assert.Throws<InvalidDataException>(() => data.ValidateTemporalState(new SimulationClock(
            DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator)));
    }

    [Fact]
    public void CorruptJsonIsRejectedWithoutReplacingTheSaveBytes()
    {
        JsonSaveStore<DemoSaveData> store = Store();
        Directory.CreateDirectory(_directory);
        const string corrupt = """{"version":1,"data":{"worldTime":{"worldTicks":""";
        File.WriteAllText(store.FilePath, corrupt);

        SaveLoadResult<DemoSaveData> result = store.Load();

        Assert.Equal(SaveLoadStatus.Invalid, result.Status);
        Assert.Equal(corrupt, File.ReadAllText(store.FilePath));
    }

    [Fact]
    public void NpcStateSchemaKeepsNavigationOutOfTheSave()
    {
        var state = new DemoNpc.State(new EntityState("courtyard.greeter", 272, 208), 4);
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        };

        string json = JsonSerializer.Serialize(state, options);
        using JsonDocument document = JsonDocument.Parse(json);

        string[] fields = document.RootElement.EnumerateObject()
            .Select(property => property.Name).OrderBy(name => name, StringComparer.Ordinal).ToArray();
        string[] entityFields = document.RootElement.GetProperty("entity").EnumerateObject()
            .Select(property => property.Name).OrderBy(name => name, StringComparer.Ordinal).ToArray();

        Assert.Equal(["entity", "interactionCount"], fields);
        Assert.Equal(["id", "x", "y"], entityFields);
    }

    [Fact]
    public void NpcStateWritesAreaIdOnlyWhenTheActorIsOutsideTheSavedArea()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        };
        var active = new DemoNpc.State(new EntityState("courtyard.greeter", 272, 208), 4);
        var away = new DemoNpc.State(new EntityState("courtyard.greeter", 224, 208), 4)
        {
            AreaId = "farmhouse",
        };

        using JsonDocument activeDocument = JsonDocument.Parse(JsonSerializer.Serialize(active, options));
        using JsonDocument awayDocument = JsonDocument.Parse(JsonSerializer.Serialize(away, options));

        Assert.False(activeDocument.RootElement.TryGetProperty("areaId", out _));
        Assert.Equal("farmhouse", awayDocument.RootElement.GetProperty("areaId").GetString());
    }

    [Fact]
    public void EnergyRoundTripsFractionalAndExhaustedState()
    {
        JsonSaveStore<DemoSaveData> store = Store();
        var data = CreateData(
            new SimulationClockState(3 * TimeSpan.TicksPerHour, 5,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator), []) with
        {
            Energy = EnergySaveData.Capture(123.5f, 270f, exhausted: true),
        };

        Assert.True(store.Save(data).Succeeded);
        SaveLoadResult<DemoSaveData> loaded = Store().Load();

        Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
        Assert.Equal(123.5f, loaded.Value!.SavedPlayerEnergy);
        Assert.Equal(270f, loaded.Value.SavedPlayerMaximumEnergy);
        Assert.True(loaded.Value.SavedPlayerExhausted);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }

    private static DemoSaveData CreateData(SimulationClockState worldTime, AreaSaveData[]? areas) => new()
    {
        AreaId = "farm",
        Player = new EntityState("player", 32, 32),
        Npcs = [],
        Audio = new DemoAudioSettings { MusicVolume = 0.1f, EffectsVolume = 0.35f, Muted = false },
        Areas = areas,
        WorldTime = worldTime,
    };

    private sealed record TestLocation(string DirectoryPath) : IStorageLocation;
}
