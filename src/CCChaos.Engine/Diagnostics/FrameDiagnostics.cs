namespace CCChaos.Engine.Diagnostics;

/// <summary>
/// Acumula medidas sem depender de relógio, GC ou gráficos.
/// O dono informa tempo real decorrido e utiliza somente um thread.
/// </summary>
public sealed class FrameDiagnostics
{
    private int _updateCount;
    private int _drawCount;
    private long _updateTicks;
    private long _drawTicks;
    private long _updateAllocatedBytes;
    private long _drawAllocatedBytes;

    public void RecordUpdate(TimeSpan duration, long allocatedBytes)
    {
        ValidateSample(duration, allocatedBytes);
        _updateCount++;
        _updateTicks += duration.Ticks;
        _updateAllocatedBytes += allocatedBytes;
    }

    public void RecordDraw(TimeSpan duration, long allocatedBytes)
    {
        ValidateSample(duration, allocatedBytes);
        _drawCount++;
        _drawTicks += duration.Ticks;
        _drawAllocatedBytes += allocatedBytes;
    }

    /// <summary>
    /// Captura o intervalo e zera os acumuladores. elapsed deve ser tempo real positivo,
    /// contado desde a captura anterior ou desde o início da medição.
    /// </summary>
    public DiagnosticsSnapshot TakeSnapshot(TimeSpan elapsed)
    {
        if (elapsed <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(elapsed), "O intervalo deve ser positivo.");
        }

        var snapshot = new DiagnosticsSnapshot(
            _updateCount,
            _drawCount,
            _updateCount / elapsed.TotalSeconds,
            _drawCount / elapsed.TotalSeconds,
            _updateCount == 0 ? 0 : TimeSpan.FromTicks(_updateTicks).TotalMilliseconds / _updateCount,
            _drawCount == 0 ? 0 : TimeSpan.FromTicks(_drawTicks).TotalMilliseconds / _drawCount,
            _drawCount == 0 ? 0 : elapsed.TotalMilliseconds / _drawCount,
            _updateAllocatedBytes,
            _drawAllocatedBytes);

        _updateCount = 0;
        _drawCount = 0;
        _updateTicks = 0;
        _drawTicks = 0;
        _updateAllocatedBytes = 0;
        _drawAllocatedBytes = 0;
        return snapshot;
    }

    private static void ValidateSample(TimeSpan duration, long allocatedBytes)
    {
        if (duration < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(duration), "A duração não pode ser negativa.");
        }

        if (allocatedBytes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(allocatedBytes), "A alocação não pode ser negativa.");
        }
    }
}
