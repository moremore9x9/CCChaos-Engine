namespace CCChaos.Engine;

/// <summary>
/// Descreve a janela inicial. A plataforma aplica estas opções antes de criar o device.
/// </summary>
public sealed record WindowSettings
{
    public required int Width { get; init; }
    public required int Height { get; init; }
    public required string Title { get; init; }
    public bool Fullscreen { get; init; }
    public bool VSync { get; init; } = true;
    public bool Resizable { get; init; } = true;

    /// <summary>
    /// Rejeita dimensões não positivas e títulos vazios antes da inicialização gráfica.
    /// </summary>
    public void Validate()
    {
        if (Width <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(Width), "A largura deve ser positiva.");
        }

        if (Height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(Height), "A altura deve ser positiva.");
        }

        if (string.IsNullOrWhiteSpace(Title))
        {
            throw new ArgumentException("O título não pode ser vazio.", nameof(Title));
        }
    }
}
