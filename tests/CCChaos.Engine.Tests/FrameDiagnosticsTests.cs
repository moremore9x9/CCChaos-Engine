using CCChaos.Engine.Diagnostics;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class FrameDiagnosticsTests
{
    [Fact]
    public void SeparatesUpdateAndDrawRatesAndCosts()
    {
        var diagnostics = new FrameDiagnostics();
        diagnostics.RecordUpdate(TimeSpan.FromMilliseconds(1), 16);
        diagnostics.RecordUpdate(TimeSpan.FromMilliseconds(3), 32);
        diagnostics.RecordDraw(TimeSpan.FromMilliseconds(5), 64);

        DiagnosticsSnapshot snapshot = diagnostics.TakeSnapshot(TimeSpan.FromMilliseconds(500));

        Assert.Equal(2, snapshot.UpdateCount);
        Assert.Equal(1, snapshot.DrawCount);
        Assert.Equal(4, snapshot.UpdatesPerSecond);
        Assert.Equal(2, snapshot.FramesPerSecond);
        Assert.Equal(2, snapshot.UpdateMilliseconds);
        Assert.Equal(5, snapshot.DrawMilliseconds);
        Assert.Equal(500, snapshot.FrameIntervalMilliseconds);
        Assert.Equal(48, snapshot.UpdateAllocatedBytes);
        Assert.Equal(64, snapshot.DrawAllocatedBytes);
    }

    [Fact]
    public void ResetsTheCountersAfterEachSnapshot()
    {
        var diagnostics = new FrameDiagnostics();
        diagnostics.RecordUpdate(TimeSpan.FromMilliseconds(3), 8);
        diagnostics.RecordDraw(TimeSpan.FromMilliseconds(4), 16);
        _ = diagnostics.TakeSnapshot(TimeSpan.FromSeconds(1));

        DiagnosticsSnapshot snapshot = diagnostics.TakeSnapshot(TimeSpan.FromSeconds(1));

        Assert.Equal(default, snapshot);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void RejectsNonPositiveIntervalsWithoutConsumingSamples(int milliseconds)
    {
        var diagnostics = new FrameDiagnostics();
        diagnostics.RecordDraw(TimeSpan.Zero, 0);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            diagnostics.TakeSnapshot(TimeSpan.FromMilliseconds(milliseconds)));

        Assert.Equal(1, diagnostics.TakeSnapshot(TimeSpan.FromSeconds(1)).DrawCount);
    }

    [Fact]
    public void RejectsInvalidSamplesWithoutChangingCounters()
    {
        var diagnostics = new FrameDiagnostics();

        Assert.Throws<ArgumentOutOfRangeException>(() => diagnostics.RecordUpdate(TimeSpan.FromTicks(-1), 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => diagnostics.RecordDraw(TimeSpan.Zero, -1));

        Assert.Equal(default, diagnostics.TakeSnapshot(TimeSpan.FromSeconds(1)));
    }

}
