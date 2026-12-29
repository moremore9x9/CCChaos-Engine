using CCChaos.Engine.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CCChaos.Game;

/// <summary>
/// Desenho do cartão superior do HUD em arte provisória original: moldura de madeira, campo
/// de papel, medalhões de estação e clima e rodapé com moeda e ouro. Usa somente o pixel
/// branco do renderer, a fonte e o atlas de ícones emprestados; não guarda estado nem cria
/// recursos ou altera o calendário, o clima ou a carteira.
/// </summary>
internal static class DemoHudCardView
{
    private static readonly Color Ink = new(38, 24, 40);
    private static readonly Color DarkWood = new(96, 57, 45);
    private static readonly Color ShadowWood = new(74, 43, 46);
    private static readonly Color FrameWood = new(139, 86, 55);
    private static readonly Color LightWood = new(190, 130, 78);
    private static readonly Color PaperRecess = new(222, 191, 142);
    private static readonly Color Paper = new(242, 219, 172);
    private static readonly Color PaperHighlight = new(255, 242, 208);
    private static readonly Color Brass = new(235, 180, 82);
    private static readonly Color GoldText = new(255, 225, 138);
    private static readonly Color FooterWood = new(96, 57, 45);
    private static readonly Color FooterHighlight = new(117, 80, 58);
    private static readonly Color SeasonBack = new(48, 99, 68);
    private static readonly Color SeasonHighlight = new(95, 158, 91);
    private static readonly Color WeatherBack = new(30, 38, 71);
    private static readonly Color WeatherHighlight = new(47, 60, 104);
    private static readonly Color WeatherShadow = new(20, 25, 48);

    public static void Draw(SpriteRenderer renderer, SpriteFont font, Rectangle bounds,
        string date, string time, string gold, int seasonFrame, int weatherFrame, Texture2D atlas)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(date);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(gold);
        ArgumentNullException.ThrowIfNull(atlas);

        int x = bounds.X;
        int y = bounds.Y;
        int width = bounds.Width;
        int mainHeight = DemoHudLayout.HudCardMainHeight;
        int height = DemoHudLayout.HudCardHeight;

        // Painel principal com cantos chanfrados e moldura de madeira de 2 px.
        Fill(renderer, x + 1, y, width - 2, mainHeight, Ink);
        Fill(renderer, x, y + 1, width, mainHeight - 2, Ink);
        Fill(renderer, x + 1, y + 1, width - 2, mainHeight - 2, FrameWood);
        Fill(renderer, x + 1, y + 1, width - 2, 1, LightWood);
        Fill(renderer, x + 1, y + 1, 1, mainHeight - 2, LightWood);
        Fill(renderer, x + 1, y + mainHeight - 2, width - 2, 1, DarkWood);
        Fill(renderer, x + width - 2, y + 1, 1, mainHeight - 2, DarkWood);

        // Campo de papel rebaixado.
        Fill(renderer, x + 3, y + 3, width - 6, mainHeight - 6, Paper);
        Fill(renderer, x + 3, y + 3, width - 6, 1, PaperRecess);
        Fill(renderer, x + 3, y + 3, 1, mainHeight - 6, PaperRecess);
        Fill(renderer, x + 3, y + mainHeight - 4, width - 6, 1, PaperHighlight);
        Fill(renderer, x + width - 4, y + 3, 1, mainHeight - 6, PaperHighlight);
        DrawPaperSpeck(renderer, x, y, 8, mainHeight - 6, width, mainHeight);
        DrawPaperSpeck(renderer, x, y, width - 9, 6, width, mainHeight);
        DrawPaperSpeck(renderer, x, y, width / 2, mainHeight - 5, width, mainHeight);
        DrawPaperSpeck(renderer, x, y, width - 15, mainHeight - 6, width, mainHeight);
        Fill(renderer, x + 2, y + 2, 1, 1, Brass);
        Fill(renderer, x + width - 3, y + 2, 1, 1, Brass);
        Fill(renderer, x + 2, y + mainHeight - 3, 1, 1, Brass);
        Fill(renderer, x + width - 3, y + mainHeight - 3, 1, 1, Brass);

        // Medalhão da estação à esquerda e caixa de clima à direita.
        DrawBadge(renderer, x + 5, y + 5, SeasonBack, SeasonHighlight, ShadowWood,
            atlas, seasonFrame);
        DrawBadge(renderer, x + width - 25, y + 5, WeatherBack, WeatherHighlight, WeatherShadow,
            atlas, weatherFrame);

        // Rodapé de madeira com a moeda e o ouro.
        Fill(renderer, x, y + mainHeight, width, height - mainHeight - 1, Ink);
        Fill(renderer, x + 1, y + height - 1, width - 2, 1, Ink);
        int footerRows = height - mainHeight - 1;
        Fill(renderer, x + 1, y + mainHeight, width - 2, footerRows, FooterWood);
        Fill(renderer, x + 1, y + mainHeight, width - 2, 1, FooterHighlight);
        Fill(renderer, x + 1, y + mainHeight, 1, footerRows, FooterHighlight);
        Fill(renderer, x + 1, y + height - 2, width - 2, 1, ShadowWood);
        Fill(renderer, x + width - 2, y + mainHeight, 1, footerRows, ShadowWood);
        Fill(renderer, x + 3, y + mainHeight + 2, 1, 1, Brass);
        Fill(renderer, x + width - 4, y + mainHeight + 2, 1, 1, Brass);
        renderer.DrawSprite(atlas, new Vector2(x + DemoHudLayout.HudCardCoinX, y + mainHeight + 1),
            Color.White, HudCardAtlas.Cell(HudCardAtlas.Coin));

        // Data, divisor e horário no campo de papel.
        renderer.DrawText(font, date, new Vector2(x + DemoHudLayout.HudCardDateX, y + 4), Ink);
        Fill(renderer, x + DemoHudLayout.HudCardDateX, y + 14,
            width - DemoHudLayout.HudCardDateX * 2 + 1, 1, PaperRecess);
        renderer.DrawText(font, time, new Vector2(x + DemoHudLayout.HudCardDateX, y + 16), ShadowWood);

        // Ouro alinhado à direita com sombra dura de 1 px.
        int goldWidth = (int)MathF.Ceiling(font.MeasureString(gold).X);
        int goldX = bounds.Right - DemoHudLayout.HudCardGoldRight - goldWidth;
        var goldPosition = new Vector2(goldX, y + mainHeight + 4);
        renderer.DrawText(font, gold, goldPosition + new Vector2(1, 1), Ink);
        renderer.DrawText(font, gold, goldPosition, GoldText);
    }

    private static void DrawPaperSpeck(SpriteRenderer renderer, int x, int y, int speckX, int speckY,
        int width, int mainHeight)
    {
        if (speckX >= 4 && speckX <= width - 5 && speckY >= 4 && speckY <= mainHeight - 5)
            Fill(renderer, x + speckX, y + speckY, 1, 1, PaperRecess);
    }

    private static void DrawBadge(SpriteRenderer renderer, int x, int y, Color back, Color highlight,
        Color shadow, Texture2D atlas, int frame)
    {
        Fill(renderer, x, y, 20, 20, Ink);
        Fill(renderer, x + 1, y + 1, 18, 18, back);
        Fill(renderer, x + 1, y + 1, 18, 1, highlight);
        Fill(renderer, x + 1, y + 1, 1, 18, highlight);
        Fill(renderer, x + 1, y + 18, 18, 1, shadow);
        Fill(renderer, x + 18, y + 1, 1, 18, shadow);
        renderer.DrawSprite(atlas, new Vector2(x + 2, y + 2), Color.White, HudCardAtlas.Cell(frame));
    }

    private static void Fill(SpriteRenderer renderer, int x, int y, int width, int height, Color color)
    {
        if (width <= 0 || height <= 0) return;
        renderer.DrawRectangle(new Rectangle(x, y, width, height), color);
    }
}
