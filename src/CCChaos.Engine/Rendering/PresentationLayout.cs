using Microsoft.Xna.Framework;

namespace CCChaos.Engine.Rendering;

/// <summary>
/// Mapeia coordenadas internas para pixels do backbuffer, incluindo letterboxing.
/// Um layout vazio indica que a apresentação está suspensa.
/// </summary>
public readonly record struct PresentationLayout
{
    public Rectangle Destination { get; }
    public Point InternalSize { get; }
    public bool IsDrawable => Destination.Width > 0 && Destination.Height > 0;

    private PresentationLayout(Rectangle destination, Point internalSize)
    {
        Destination = destination;
        InternalSize = internalSize;
    }

    public static PresentationLayout Calculate(Point internalSize, DisplayMetrics display, ScalingMode mode)
    {
        if (internalSize.X <= 0 || internalSize.Y <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(internalSize), "A resolução interna deve ser positiva.");
        }

        if (display.BackBufferWidth < 0 || display.BackBufferHeight < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(display), "As dimensões do display não podem ser negativas.");
        }

        if (!Enum.IsDefined(mode))
        {
            throw new ArgumentOutOfRangeException(nameof(mode), "Modo de escala desconhecido.");
        }

        int width = display.BackBufferWidth;
        int height = display.BackBufferHeight;
        if (width == 0 || height == 0)
        {
            return new PresentationLayout(Rectangle.Empty, internalSize);
        }

        int destinationWidth;
        int destinationHeight;
        if (mode == ScalingMode.Integer)
        {
            int scale = Math.Min(width / internalSize.X, height / internalSize.Y);
            destinationWidth = internalSize.X * scale;
            destinationHeight = internalSize.Y * scale;
        }
        else if ((long)width * internalSize.Y <= (long)height * internalSize.X)
        {
            destinationWidth = width;
            destinationHeight = (int)((long)width * internalSize.Y / internalSize.X);
        }
        else
        {
            destinationWidth = (int)((long)height * internalSize.X / internalSize.Y);
            destinationHeight = height;
        }

        // A divisão inteira evita oscilações de um pixel causadas por precisão de ponto flutuante.
        var destination = new Rectangle((width - destinationWidth) / 2, (height - destinationHeight) / 2,
            destinationWidth, destinationHeight);
        return new PresentationLayout(destination, internalSize);
    }

    /// <summary>
    /// Converte pixels físicos do backbuffer. As barras e as bordas direita/inferior são excluídas.
    /// </summary>
    public bool TryScreenToInternal(Vector2 screenPosition, out Vector2 internalPosition)
    {
        internalPosition = default;
        if (!IsDrawable || !float.IsFinite(screenPosition.X) || !float.IsFinite(screenPosition.Y)
            || screenPosition.X < Destination.Left || screenPosition.X >= Destination.Right
            || screenPosition.Y < Destination.Top || screenPosition.Y >= Destination.Bottom)
        {
            return false;
        }

        internalPosition = new Vector2(
            (screenPosition.X - Destination.X) * InternalSize.X / Destination.Width,
            (screenPosition.Y - Destination.Y) * InternalSize.Y / Destination.Height);
        return true;
    }

    /// <summary>
    /// Converte posições internas, inclusive fora da área visível. Exige layout desenhável.
    /// </summary>
    public Vector2 InternalToScreen(Vector2 internalPosition)
    {
        if (!IsDrawable)
        {
            throw new InvalidOperationException("Não há área disponível para apresentação.");
        }

        return new Vector2(
            Destination.X + internalPosition.X * Destination.Width / InternalSize.X,
            Destination.Y + internalPosition.Y * Destination.Height / InternalSize.Y);
    }
}
