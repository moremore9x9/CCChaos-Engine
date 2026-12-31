using System.Text.Json;
using CCChaos.Engine.Containers;
using CCChaos.Engine.Persistence;
using CCChaos.Engine.PortabilitySample;
using Xunit;

namespace CCChaos.Engine.PortabilitySample.Tests;

public sealed class SamplePersistenceTests
{
    [Fact]
    public void SaveRoundTripsThroughJsonSaveStoreWithSampleSchema()
    {
        string directory = Directory.CreateTempSubdirectory("ccchaos-sample-save-").FullName;
        try
        {
            var store = new JsonSaveStore<SampleSaveData>(
                new SampleStorageLocation(directory), "drift-save.json", 1, 64 * 1024);
            Assert.Equal(SaveLoadStatus.Missing, store.Load().Status);

            var driver = new SampleDriver();
            driver.Move(SampleAction.MoveUp, 50);
            driver.Frame(SampleAction.Interact);
            driver.Frame(SampleAction.Confirm);
            driver.Frame();
            driver.Frame(SampleAction.Confirm);
            driver.Frame();
            driver.Move(SampleAction.MoveDown, 11);
            SampleSaveData expected = driver.Session.CaptureSave();

            SaveWriteResult write = store.Save(expected, out SaveWriteMetrics metrics);
            Assert.True(write.Succeeded, write.Error);
            Assert.True(metrics.Bytes > 0);
            Assert.True(File.Exists(store.FilePath));
            Assert.Equal(["drift-save.json"], Directory.GetFiles(directory).Select(Path.GetFileName));

            string envelope = File.ReadAllText(store.FilePath);
            using (JsonDocument document = JsonDocument.Parse(envelope))
            {
                JsonElement root = document.RootElement;
                Assert.Equal(1, root.GetProperty("version").GetInt32());
                JsonElement data = root.GetProperty("data");
                Assert.Equal(SampleRules.CourtyardArea, data.GetProperty("areaId").GetString());
                Assert.Equal(1, data.GetProperty("pulses").GetInt32());
                Assert.True(data.TryGetProperty("litObjectIds", out _));
                Assert.True(data.TryGetProperty("chest", out _));
                Assert.False(data.TryGetProperty("inventorySlots", out _));
            }

            SaveLoadResult<SampleSaveData> load = store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, load.Status);
            Assert.NotNull(load.Value);
            Assert.Equal(JsonSerializer.Serialize(expected), JsonSerializer.Serialize(load.Value));

            SampleWorldSession restored = SampleFixture.NewSession();
            restored.Restore(load.Value!);
            Assert.Equal(JsonSerializer.Serialize(expected), JsonSerializer.Serialize(restored.CaptureSave()));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void SaveBoundFailurePreservesPreviousSlotAndTemporaryCleanup()
    {
        string directory = Directory.CreateTempSubdirectory("ccchaos-sample-bound-").FullName;
        try
        {
            var store = new JsonSaveStore<SampleSaveData>(
                new SampleStorageLocation(directory), "drift-save.json", 1, 64 * 1024);
            var session = SampleFixture.NewSession();
            SampleSaveData original = session.CaptureSave();
            Assert.True(store.Save(original, out SaveWriteMetrics first).Succeeded);
            byte[] originalBytes = File.ReadAllBytes(store.FilePath);

            SampleSaveData oversized = session.CaptureSave();
            oversized.AreaId = new string('x', 100_000);
            SaveWriteResult failed = store.Save(oversized, out SaveWriteMetrics failedMetrics);

            Assert.False(failed.Succeeded);
            Assert.Equal("Save excede o limite de tamanho.", failed.Error);
            Assert.True(failedMetrics.Bytes > 64 * 1024);
            Assert.Equal(TimeSpan.Zero, failedMetrics.Flush);
            Assert.Equal(TimeSpan.Zero, failedMetrics.Publish);
            Assert.Equal(originalBytes, File.ReadAllBytes(store.FilePath));
            Assert.Equal(["drift-save.json"], Directory.GetFiles(directory).Select(Path.GetFileName));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void SaveEnvelopeErrorsAreReportedWithoutChangingExistingSlot()
    {
        string directory = Directory.CreateTempSubdirectory("ccchaos-sample-envelope-").FullName;
        try
        {
            var store = new JsonSaveStore<SampleSaveData>(
                new SampleStorageLocation(directory), "drift-save.json", 1, 64 * 1024);
            Assert.True(store.Save(SampleFixture.NewSession().CaptureSave()).Succeeded);
            string valid = File.ReadAllText(store.FilePath);

            File.WriteAllText(store.FilePath, valid.Replace("\"version\": 1", "\"version\": 2"));
            Assert.Equal(SaveLoadStatus.UnsupportedVersion, store.Load().Status);

            File.WriteAllText(store.FilePath, "{ not json");
            Assert.Equal(SaveLoadStatus.Invalid, store.Load().Status);

            File.WriteAllText(store.FilePath, valid.Replace("\"data\": {", "\"data\": { \"extra\": 1, "));
            Assert.Equal(SaveLoadStatus.Invalid, store.Load().Status);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void RestoreRejectsTamperedStateAtomically()
    {
        var session = new SampleDriver();
        session.Move(SampleAction.MoveUp, 5);
        string before = JsonSerializer.Serialize(session.Session.CaptureSave());
        SampleSaveData baseline = session.Session.CaptureSave();
        string beaconId = baseline.Areas.Single(a => a.AreaId == SampleRules.CourtyardArea)
            .Objects.Single(o => o.DefinitionId == SampleRules.BeaconId).Id;
        string chestId = baseline.Areas.Single(a => a.AreaId == SampleRules.CourtyardArea)
            .Objects.Single(o => o.DefinitionId == SampleRules.ChestId).Id;

        List<Action<SampleSaveData>> cases =
        [
            save => save.AreaId = "unknown-area",
            save => { save.FacingX = 1; save.FacingY = 1; },
            save => save.ClockTicks = -1,
            save => save.TimelineTotalSteps = -1,
            save => save.ClockRateRemainder = 5,
            save => save.Areas = null!,
            save => save.Areas.Clear(),
            save => save.Areas.Add(Clone(save.Areas[0])),
            save => save.Areas[0].LastProcessedWorldTicks = long.MaxValue,
            save => save.Areas[0].Objects.Add(new SamplePlacedSave
            {
                Id = "placed.duplicate",
                DefinitionId = SampleRules.BeaconId,
                TileX = 2,
                TileY = 0,
            }),
            save => save.Areas[0].Objects.Add(new SamplePlacedSave
            {
                Id = "placed.unknown",
                DefinitionId = "drift.unknown",
                TileX = 5,
                TileY = 5,
            }),
            save => save.Areas[0].Objects[0].TileX = 99,
            save => save.LitObjectIds.Add("drift.missing"),
            save => save.LitObjectIds.Add(chestId),
            save => { save.LitObjectIds.Add(beaconId); save.LitObjectIds.Add(beaconId); },
            save => save.Inventory.RemoveAt(0),
            save => save.Inventory[0] = new SampleSlotSave { ItemId = "drift.unknown", Quantity = 1 },
            save => save.Inventory[0] = new SampleSlotSave { ItemId = SampleRules.SparkId, Quantity = 0 },
            save => save.Inventory[0] = new SampleSlotSave { ItemId = SampleRules.SparkId, Quantity = SampleRules.MaxStack + 1 },
            save => save.ClockTicks = 0,
            save => save.Pulses = 2,
            save => save.AmbientPaletteIndex = 4,
            save => save.AmbientPhase = float.NaN,
            save =>
            {
                save.AreaId = SampleRules.CourtyardArea;
                save.ActorX = 20;
                save.ActorY = 84;
            },
        ];

        foreach (Action<SampleSaveData> tamper in cases)
        {
            SampleSaveData copy = Clone(baseline);
            tamper(copy);
            Assert.Throws<InvalidDataException>(() => session.Session.Restore(copy));
            Assert.Equal(before, JsonSerializer.Serialize(session.Session.CaptureSave()));
        }
    }

    private static SampleSaveData Clone(SampleSaveData source) =>
        JsonSerializer.Deserialize<SampleSaveData>(JsonSerializer.Serialize(source))!;

    private static SampleAreaSave Clone(SampleAreaSave source) =>
        JsonSerializer.Deserialize<SampleAreaSave>(JsonSerializer.Serialize(source))!;
}
