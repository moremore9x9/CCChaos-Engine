namespace CCChaos.Engine.Diagnostics;

/// <summary>
/// Medidas de um intervalo real. Tempos são médias de CPU por chamada;
/// o intervalo entre frames também inclui espera e apresentação.
/// Bytes representam apenas os trechos medidos no thread que fez as chamadas.
/// </summary>
public readonly record struct DiagnosticsSnapshot(
    int UpdateCount,
    int DrawCount,
    double UpdatesPerSecond,
    double FramesPerSecond,
    double UpdateMilliseconds,
    double DrawMilliseconds,
    double FrameIntervalMilliseconds,
    long UpdateAllocatedBytes,
    long DrawAllocatedBytes);
