using CCChaos.Engine.Persistence;
using Xunit;

namespace CCChaos.Engine.Contracts.Tests;

public sealed class JsonSaveStoreBoundContractTests
{
    private sealed record Payload(string Text);

    private sealed class Location(string directory) : IStorageLocation
    {
        public string DirectoryPath => directory;
    }

    [Fact]
    public void OversizedPayloadIsRejectedWithoutGrowingTheTemporaryOrReplacingTheSlot()
    {
        string directory = Directory.CreateTempSubdirectory("ccchaos-bound-save-").FullName;
        try
        {
            var location = new Location(directory);
            var store = new JsonSaveStore<Payload>(location, "save.json", 1, maxFileBytes: 4096);
            Assert.True(store.Save(new Payload("original")).Succeeded);
            byte[] original = File.ReadAllBytes(store.FilePath);

            var oversized = new Payload(new string('x', 2_000_000));
            SaveWriteResult result = store.Save(oversized, out SaveWriteMetrics metrics);

            Assert.False(result.Succeeded);
            Assert.Equal("Save excede o limite de tamanho.", result.Error);
            Assert.Equal(original, File.ReadAllBytes(store.FilePath));
            Assert.Equal(["save.json"], Directory.GetFiles(directory).Select(Path.GetFileName));
            Assert.True(metrics.Bytes > 4096);
            Assert.Equal(TimeSpan.Zero, metrics.Flush);
            Assert.Equal(TimeSpan.Zero, metrics.Publish);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void ExactByteBoundaryStillSavesAndLoads()
    {
        string directory = Directory.CreateTempSubdirectory("ccchaos-bound-exact-").FullName;
        try
        {
            var location = new Location(directory);
            var probe = new JsonSaveStore<Payload>(location, "probe.json", 1, maxFileBytes: 64 * 1024 * 1024);
            Assert.True(probe.Save(new Payload("x"), out SaveWriteMetrics probeMetrics).Succeeded);
            var bounded = new JsonSaveStore<Payload>(location, "save.json", 1, maxFileBytes: probeMetrics.Bytes);
            Assert.True(bounded.Save(new Payload("x")).Succeeded);

            var tooSmall = new JsonSaveStore<Payload>(location, "small.json", 1, maxFileBytes: probeMetrics.Bytes - 1);
            Assert.False(tooSmall.Save(new Payload("x")).Succeeded);
            Assert.False(File.Exists(tooSmall.FilePath));
            Assert.Equal(probeMetrics.Bytes, new FileInfo(bounded.FilePath).Length);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
