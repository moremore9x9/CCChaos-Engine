namespace CCChaos.Engine.Diagnostics;

/// <summary>Contadores acumulados desde a criação da instância.</summary>
public readonly record struct DiagnosticsTotals(
    int UpdateCount,
    int DrawCount,
    long UpdateTicks,
    long DrawTicks,
    long UpdateAllocatedBytes,
    long DrawAllocatedBytes);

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

        DiagnosticsSnapshot snapshot = Snapshot(_updateCount, _drawCount, _updateTicks, _drawTicks,
            _updateAllocatedBytes, _drawAllocatedBytes, elapsed);

        _updateCount = 0;
        _drawCount = 0;
        _updateTicks = 0;
        _drawTicks = 0;
        _updateAllocatedBytes = 0;
        _drawAllocatedBytes = 0;
        return snapshot;
    }

    /// <summary>Captura os acumuladores sem limpar os contadores.</summary>
    public DiagnosticsTotals CaptureTotals() => new(_updateCount, _drawCount, _updateTicks, _drawTicks,
        _updateAllocatedBytes, _drawAllocatedBytes);

    /// <summary>
    /// Calcula uma janela desde um checkpoint sem interferir em outros consumidores do diagnóstico.
    /// A instância deve continuar sendo usada por um único thread.
    /// </summary>
    public DiagnosticsSnapshot SnapshotSince(DiagnosticsTotals start, TimeSpan elapsed)
    {
        if (elapsed <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(elapsed), "O intervalo deve ser positivo.");
        DiagnosticsTotals end = CaptureTotals();
        if (start.UpdateCount < 0 || start.DrawCount < 0
            || start.UpdateCount > end.UpdateCount || start.DrawCount > end.DrawCount
            || start.UpdateTicks < 0 || start.DrawTicks < 0
            || start.UpdateTicks > end.UpdateTicks || start.DrawTicks > end.DrawTicks
            || start.UpdateAllocatedBytes < 0 || start.DrawAllocatedBytes < 0
            || start.UpdateAllocatedBytes > end.UpdateAllocatedBytes
            || start.DrawAllocatedBytes > end.DrawAllocatedBytes)
            throw new ArgumentOutOfRangeException(nameof(start), "O checkpoint não pertence a esta janela acumulada.");

        return Snapshot(end.UpdateCount - start.UpdateCount, end.DrawCount - start.DrawCount,
            end.UpdateTicks - start.UpdateTicks, end.DrawTicks - start.DrawTicks,
            end.UpdateAllocatedBytes - start.UpdateAllocatedBytes,
            end.DrawAllocatedBytes - start.DrawAllocatedBytes, elapsed);
    }

    private static DiagnosticsSnapshot Snapshot(int updateCount, int drawCount, long updateTicks, long drawTicks,
        long updateAllocatedBytes, long drawAllocatedBytes, TimeSpan elapsed) => new(
            updateCount,
            drawCount,
            updateCount / elapsed.TotalSeconds,
            drawCount / elapsed.TotalSeconds,
            updateCount == 0 ? 0 : TimeSpan.FromTicks(updateTicks).TotalMilliseconds / updateCount,
            drawCount == 0 ? 0 : TimeSpan.FromTicks(drawTicks).TotalMilliseconds / drawCount,
            drawCount == 0 ? 0 : elapsed.TotalMilliseconds / drawCount,
            updateAllocatedBytes,
            drawAllocatedBytes);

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
