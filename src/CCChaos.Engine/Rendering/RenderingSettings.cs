namespace CCChaos.Engine.Rendering;

/// <summary>
/// Resolução fixa do mundo/UI, independente dos pixels disponíveis no display.
/// </summary>
public sealed record RenderingSettings
{
    public required int InternalWidth { get; init; }
    public required int InternalHeight { get; init; }
    public ScalingMode ScalingMode { get; init; } = ScalingMode.Integer;

    public void Validate()
    {
        if (InternalWidth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(InternalWidth), "A largura interna deve ser positiva.");
        }

        if (InternalHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(InternalHeight), "A altura interna deve ser positiva.");
        }

        if (!Enum.IsDefined(ScalingMode))
        {
            throw new ArgumentOutOfRangeException(nameof(ScalingMode), "Modo de escala desconhecido.");
        }
    }
}
