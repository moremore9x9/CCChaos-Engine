using System.Text.Json;
using CCChaos.Engine.Entities;
using CCChaos.Engine.Persistence;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class JsonSaveStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "ccchaos-save-tests-" + Guid.NewGuid().ToString("N"));
    private JsonSaveStore<Snapshot> Store(int version = 1, long maxBytes = 1024 * 1024) =>
        new(new Location(_directory), "save.json", version, maxBytes);

    [Fact]
    public void MissingSlotDoesNotCreateDirectories()
    {
        Assert.Equal(SaveLoadStatus.Missing, Store().Load().Status);
        Assert.False(Directory.Exists(_directory));
    }

    [Fact]
    public void ReplacesCompleteSnapshotsWithUtf8AndPreservesUnrelatedTemporaryFiles()
    {
        JsonSaveStore<Snapshot> store = Store();
        Assert.True(store.Save(new("ação, café, avô, maçã", new("player", 12.5f, 32))).Succeeded);
        byte[] first = File.ReadAllBytes(store.FilePath);
        using (JsonDocument doc = JsonDocument.Parse(first))
            Assert.Equal(1, doc.RootElement.GetProperty("version").GetInt32());
        Assert.Equal("ação, café, avô, maçã", store.Load().Value!.Label);
        string orphan = Path.Combine(_directory, ".save.json.orphan.tmp");
        File.WriteAllText(orphan, "preservar");
        var next = new Snapshot("novo", new("player", 45, 67));
        Assert.True(store.Save(next).Succeeded);
        SaveLoadResult<Snapshot> loaded = store.Load();
        Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
        Assert.Equal(next, loaded.Value);
        Assert.Equal("preservar", File.ReadAllText(orphan));
        Assert.Equal(2, Directory.GetFiles(_directory).Length);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void UnsupportedSchemaIsRecognizedBeforeDeserializationAndPreserved(int version)
    {
        JsonSaveStore<Snapshot> store = Store();
        Directory.CreateDirectory(_directory);
        string json = $$"""{"version":{{version}},"differentSchema":[42]}""";
        File.WriteAllText(store.FilePath, json);
        Assert.Equal(SaveLoadStatus.UnsupportedVersion, store.Load().Status);
        Assert.Equal(json, File.ReadAllText(store.FilePath));
    }

    [Theory]
    [InlineData("{")]
    [InlineData("[]")]
    [InlineData("{\"data\":{}}")]
    [InlineData("{\"version\":1,\"data\":null}")]
    [InlineData("{\"version\":1,\"version\":1,\"data\":{}}")]
    [InlineData("{\"version\":1,\"data\":{},\"extra\":0}")]
    [InlineData("{\"version\":1,\"data\":{\"label\":\"x\"}}")]
    [InlineData("{\"version\":1,\"data\":{\"label\":\"x\",\"label\":\"y\",\"player\":{\"id\":\"player\",\"x\":0,\"y\":0}}}")]
    [InlineData("{\"version\":1,\"data\":{\"label\":\"x\",\"player\":{\"id\":\"player\",\"x\":0}}}")]
    [InlineData("{\"version\":1,\"data\":{\"label\":\"x\",\"player\":{\"id\":\"\",\"x\":0,\"y\":0}}}")]
    public void RejectsMalformedOrAmbiguousDataWithoutChangingTheSlot(string json)
    {
        JsonSaveStore<Snapshot> store = Store();
        Directory.CreateDirectory(_directory);
        File.WriteAllText(store.FilePath, json);
        Assert.Equal(SaveLoadStatus.Invalid, store.Load().Status);
        Assert.Equal(json, File.ReadAllText(store.FilePath));
    }

    [Fact]
    public void SizeLimitsProtectReadsAndKeepThePreviousSlotOnWriteFailure()
    {
        JsonSaveStore<Snapshot> store = Store(maxBytes: 300);
        Assert.True(store.Save(new("original", new("player", 1, 2))).Succeeded);
        byte[] original = File.ReadAllBytes(store.FilePath);
        Assert.False(store.Save(new(new string('x', 500), new("player", 3, 4))).Succeeded);
        Assert.Equal(original, File.ReadAllBytes(store.FilePath));
        Assert.Single(Directory.GetFiles(_directory));
        Assert.Equal(SaveLoadStatus.Invalid, Store(maxBytes: 10).Load().Status);
    }

    [Fact]
    public void ExactMegabyteIsAcceptedAndAnExtraByteDoesNotReplaceTheSlot()
    {
        JsonSaveStore<Snapshot> store = Store();
        var sample = new Snapshot("x", new("player", 1, 2));
        Assert.True(store.Save(sample, out SaveWriteMetrics first).Succeeded);
        int count = checked(1024 * 1024 - (int)first.Bytes + 1);
        Snapshot maximum = sample with { Label = new string('x', count) };
        Assert.True(store.Save(maximum, out SaveWriteMetrics bound).Succeeded);
        Assert.Equal(1024 * 1024, bound.Bytes);
        Assert.Equal(maximum, store.Load().Value);

        Assert.False(store.Save(maximum with { Label = maximum.Label + "x" }).Succeeded);
        Assert.Equal(maximum, store.Load().Value);
        using (Stream append = File.Open(store.FilePath, FileMode.Append)) append.WriteByte((byte)' ');
        Assert.Equal(SaveLoadStatus.Invalid, store.Load().Status);
        Assert.Single(Directory.GetFiles(_directory));
    }

    [Fact]
    public void AcceptsUtf8ByteOrderMarkFromAnExistingSlot()
    {
        JsonSaveStore<Snapshot> store = Store();
        Assert.True(store.Save(new("original", new("player", 1, 2))).Succeeded);
        string json = File.ReadAllText(store.FilePath);
        File.WriteAllText(store.FilePath, json, new System.Text.UTF8Encoding(true));
        Assert.Equal("original", store.Load().Value!.Label);
    }

    [Fact]
    public void SerializationFailureKeepsPublishedBytesAndCleansOnlyItsOwnTemporary()
    {
        JsonSaveStore<Snapshot> store = Store();
        Assert.True(store.Save(new("original", new("player", 1, 2))).Succeeded);
        byte[] original = File.ReadAllBytes(store.FilePath);
        var cyclicStore = new JsonSaveStore<Cycle>(new Location(_directory), "save.json", 1);
        var cycle = new Cycle();
        cycle.Next = cycle;
        Assert.Throws<JsonException>(() => cyclicStore.Save(cycle));
        Assert.Equal(original, File.ReadAllBytes(store.FilePath));
        Assert.Single(Directory.GetFiles(_directory));
    }

    [Theory]
    [InlineData("OpenTemporary")]
    [InlineData("Serialize")]
    [InlineData("Flush")]
    [InlineData("Publish")]
    public void InjectedIoFailureBeforePublicationRetainsPreviousSnapshotAndAllowsRetry(string failure)
    {
        JsonSaveStore<Snapshot> store = Store();
        var first = new Snapshot("anterior", new("player", 1, 2));
        var next = new Snapshot("novo", new("player", 3, 4));
        Assert.True(store.Save(first).Succeeded);
        byte[] previous = File.ReadAllBytes(store.FilePath);
        SaveWritePhase failedPhase = Enum.Parse<SaveWritePhase>(failure);
        SaveWriteResult result = store.Save(next, out _, phase =>
        {
            if (phase == failedPhase) throw new IOException("falha de teste antes de " + failure);
        });
        Assert.False(result.Succeeded);
        Assert.Contains(failure, result.Error, StringComparison.Ordinal);
        Assert.Equal(previous, File.ReadAllBytes(store.FilePath));
        Assert.Equal(first, store.Load().Value);
        Assert.Single(Directory.GetFiles(_directory));
        Assert.True(store.Save(next).Succeeded);
        Assert.Equal(next, store.Load().Value);
    }

    [Fact]
    public void PublicationFailureIsReportedWithoutDeletingTheDestinationDirectory()
    {
        JsonSaveStore<Snapshot> store = Store();
        Directory.CreateDirectory(store.FilePath);
        Assert.False(store.Save(new("x", new("player", 1, 2))).Succeeded);
        Assert.True(Directory.Exists(store.FilePath));
        Assert.Empty(Directory.GetFiles(_directory));
    }

    [Fact]
    public void UnusableStorageDirectoryReturnsExpectedIoFailure()
    {
        Directory.CreateDirectory(_directory);
        string blocked = Path.Combine(_directory, "blocked");
        File.WriteAllText(blocked, "preservar");
        var store = new JsonSaveStore<Snapshot>(new Location(blocked), "save.json", 1);
        Assert.False(store.Save(new("x", new("player", 1, 2))).Succeeded);
        Assert.Equal("preservar", File.ReadAllText(blocked));
        Assert.NotEqual(SaveLoadStatus.Loaded, store.Load().Status);
    }

    [Fact]
    public void RejectsRelativeDirectoriesAndSlotTraversal()
    {
        Assert.Throws<ArgumentException>(() => new JsonSaveStore<Snapshot>(new Location("relative"), "save.json", 1));
        Assert.Throws<ArgumentException>(() => new JsonSaveStore<Snapshot>(new Location(_directory), "../save.json", 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Store(version: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Store(maxBytes: 0));
    }

    public void Dispose()
    {
        // Cada teste possui um diretório aleatório exclusivo; nenhum dado do usuário é removido.
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }

    private sealed record Location(string DirectoryPath) : IStorageLocation;
    public sealed record Snapshot(string Label, EntityState Player);
    public sealed class Cycle { public Cycle? Next { get; set; } }
}
