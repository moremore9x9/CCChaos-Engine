using CCChaos.Engine.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CCChaos.Game;

/// <summary>
/// Confirmação modal de sono no passe de UI. Reutiliza o pixel branco e a fonte emprestada;
/// não cria recursos, não altera o calendário e não participa do hit testing do mundo.
/// </summary>
internal static class DemoSleepPromptView
{
    private static readonly Color PanelColor = new(0, 0, 0, 235);
    private static readonly Color BorderColor = new(255, 210, 96, 255);
    private static readonly Color HintColor = new(205, 205, 205, 255);

    public static void Draw(SpriteRenderer renderer, SpriteFont font, DemoUiState state, DemoText text)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(text);
        if (!state.IsSleepPromptOpen) return;

        Rectangle bounds = state.SleepPromptBounds;
        renderer.DrawRectangle(bounds, PanelColor);
        DrawBorder(renderer, bounds, BorderColor, 2);

        DrawCentered(renderer, font, text.SleepPromptTitle, bounds,
            bounds.Y + 8, Color.White);
        DrawCentered(renderer, font, text.SleepPromptHint, bounds,
            bounds.Y + 12 + font.LineSpacing, HintColor);
    }

    private static void DrawCentered(SpriteRenderer renderer, SpriteFont font, string text, Rectangle bounds,
        int y, Color color)
    {
        float width = font.MeasureString(text).X;
        renderer.DrawText(font, text, new Vector2((int)MathF.Round(bounds.X + (bounds.Width - width) * 0.5f), y), color);
    }

    private static void DrawBorder(SpriteRenderer renderer, Rectangle bounds, Color color, int thickness)
    {
        renderer.DrawRectangle(new Rectangle(bounds.X, bounds.Y, bounds.Width, thickness), color);
        renderer.DrawRectangle(new Rectangle(bounds.X, bounds.Bottom - thickness, bounds.Width, thickness), color);
        renderer.DrawRectangle(new Rectangle(bounds.X, bounds.Y, thickness, bounds.Height), color);
        renderer.DrawRectangle(new Rectangle(bounds.Right - thickness, bounds.Y, thickness, bounds.Height), color);
    }
}
