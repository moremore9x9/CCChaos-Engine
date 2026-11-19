using Microsoft.Xna.Framework;

namespace CCChaos.Engine.Rendering;

/// <summary>
/// Converte entre coordenadas internas da renderização e coordenadas lógicas da UI.
/// A escala da UI é aplicada somente ao passe de UI; o mundo continua usando a câmera e a
/// resolução interna. O tamanho lógico é sempre positivo e usa divisão inteira para baixo.
/// </summary>
public readonly record struct UiScaleTransform
{
    public float Scale { get; }

    public bool IsIdentity => Scale == 1f;

    public UiScaleTransform(float scale)
    {
        if (!float.IsFinite(scale) || scale <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(scale), "A escala da UI deve ser finita e positiva.");
        }

        Scale = scale;
    }

    /// <summary>Cria a transformação a partir de um percentual inteiro positivo.</summary>
    public static UiScaleTransform FromPercent(int percent)
    {
        if (percent <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(percent), "O percentual da UI deve ser positivo.");
        }

        return new UiScaleTransform(percent / 100f);
    }

    /// <summary>
    /// Retorna o tamanho lógico da viewport de UI para a resolução interna informada.
    /// A divisão para baixo mantém todas as coordenadas lógicas dentro do render target.
    /// </summary>
    public Point GetLogicalSize(Point internalSize)
    {
        if (internalSize.X <= 0 || internalSize.Y <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(internalSize), "A resolução interna deve ser positiva.");
        }

        return new Point(
            Math.Max(1, (int)MathF.Floor(internalSize.X / Scale)),
            Math.Max(1, (int)MathF.Floor(internalSize.Y / Scale)));
    }

    /// <summary>Converte uma posição lógica para coordenadas internas do render target.</summary>
    public Vector2 ToInternal(Vector2 logicalPosition) => logicalPosition * Scale;

    /// <summary>Converte uma posição interna do render target para coordenadas lógicas da UI.</summary>
    public Vector2 ToLogical(Vector2 internalPosition) => internalPosition / Scale;

    /// <summary>
    /// Converte a posição física da janela para coordenadas lógicas da UI, aplicando primeiro a
    /// apresentação (janela para interno) e somente depois a escala da UI. Barras e bordas falham.
    /// </summary>
    public bool TryWindowToLogical(PresentationLayout layout, Vector2 windowPosition, Point windowSize,
        out Vector2 logicalPosition)
    {
        logicalPosition = default;
        if (!layout.TryWindowToInternal(windowPosition, windowSize, out Vector2 internalPosition))
        {
            return false;
        }

        logicalPosition = ToLogical(internalPosition);
        return true;
    }
}
