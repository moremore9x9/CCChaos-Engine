using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>
/// Geometria pura do tooltip. Coloca o retângulo ao lado do ponteiro, inverte o lado quando
/// necessário e mantém uma margem interna em relação às bordas da tela interna.
/// </summary>
internal static class DemoTooltipPlacement
{
    public const int ScreenMargin = 4;

    public static Rectangle Calculate(Point anchor, Point size, Rectangle screenBounds, Point offset)
    {
        if (size.X <= 0 || size.Y <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(size), "O tooltip precisa de dimensões positivas.");
        }

        if (screenBounds.Width <= 0 || screenBounds.Height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(screenBounds), "A tela interna precisa de dimensões positivas.");
        }

        int left = screenBounds.Left + ScreenMargin;
        int top = screenBounds.Top + ScreenMargin;
        int right = screenBounds.Right - ScreenMargin;
        int bottom = screenBounds.Bottom - ScreenMargin;
        int x = anchor.X + offset.X;
        int y = anchor.Y + offset.Y;

        if (x + size.X > right)
        {
            x = anchor.X - offset.X - size.X;
        }

        if (y + size.Y > bottom)
        {
            y = anchor.Y - offset.Y - size.Y;
        }

        x = Math.Clamp(x, left, Math.Max(left, right - size.X));
        y = Math.Clamp(y, top, Math.Max(top, bottom - size.Y));
        return new Rectangle(x, y, size.X, size.Y);
    }

    /// <summary>
    /// Coloca o tooltip horizontalmente sobre o slot e acima da barra, mantendo a margem interna da tela.
    /// O fundo do tooltip fica <see cref="ScreenMargin"/> pixels acima do topo da barra.
    /// </summary>
    public static Rectangle CalculateAbove(Rectangle anchor, Point size, Rectangle barBounds, Rectangle screenBounds)
    {
        if (size.X <= 0 || size.Y <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(size), "O tooltip precisa de dimensões positivas.");
        }

        if (screenBounds.Width <= 0 || screenBounds.Height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(screenBounds), "A tela interna precisa de dimensões positivas.");
        }

        if (barBounds.Width <= 0 || barBounds.Height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(barBounds), "A barra precisa de dimensões positivas.");
        }

        int left = screenBounds.Left + ScreenMargin;
        int top = screenBounds.Top + ScreenMargin;
        int right = screenBounds.Right - ScreenMargin;
        int x = anchor.Center.X - size.X / 2;
        x = Math.Clamp(x, left, Math.Max(left, right - size.X));
        int y = barBounds.Top - ScreenMargin - size.Y;
        y = Math.Max(y, top);
        return new Rectangle(x, y, size.X, size.Y);
    }
}
