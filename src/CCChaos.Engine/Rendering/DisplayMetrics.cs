namespace CCChaos.Engine.Rendering;

/// <summary>
/// Pixels físicos disponíveis para apresentação, informados pelo host a cada frame.
/// Zero em uma dimensão suspende o desenho; não representa uma resolução interna nova.
/// </summary>
public readonly record struct DisplayMetrics(int BackBufferWidth, int BackBufferHeight);
