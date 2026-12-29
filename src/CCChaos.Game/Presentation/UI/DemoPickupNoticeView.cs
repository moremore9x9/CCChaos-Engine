using System.Text;
using CCChaos.Engine.Rendering;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CCChaos.Game;

/// <summary>
/// Desenho das notificações de item recebido no canto inferior esquerdo, no mesmo estilo de
/// papel e madeira do cartão do HUD. Usa apenas primitivas do renderer, a fonte do HUD e os
/// atlas de ícones já existentes; não cria texturas nem altera o inventário.
/// </summary>
internal sealed class DemoPickupNoticeView
{
    private static readonly Color Ink = new(38, 24, 40);
    private static readonly Color DarkWood = new(96, 57, 45);
    private static readonly Color FrameWood = new(139, 86, 55);
    private static readonly Color LightWood = new(190, 130, 78);
    private static readonly Color PaperRecess = new(222, 191, 142);
    private static readonly Color Paper = new(242, 219, 172);
    private static readonly Color PaperHighlight = new(255, 242, 208);
    private static readonly Color QuantityBackdrop = new(38, 24, 40, 190);
    private static readonly Color QuantityText = new(255, 242, 208);
    private const float QuantityScale = 0.75f;

    private readonly StringBuilder _fitted = new();

    public void Draw(SpriteRenderer renderer, SpriteFont font, DemoUiState state,
        PickupNoticeFeed feed, FarmingAssets assets)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(feed);
        ArgumentNullException.ThrowIfNull(assets);

        DemoHudLayout layout = state.HudLayout;
        int visible = Math.Min(feed.Count, layout.VisiblePickupNoticeCount);
        if (visible <= 0) return;
        IReadOnlyList<PickupNotice> notices = feed.Notices;
        for (int row = 0; row < visible; row++)
        {
            PickupNotice notice = notices[notices.Count - 1 - row];
            DrawNotice(renderer, font, layout, notice, row, assets);
        }
    }

    private void DrawNotice(SpriteRenderer renderer, SpriteFont font, DemoHudLayout layout,
        PickupNotice notice, int row, FarmingAssets assets)
    {
        float transparency = Math.Clamp(notice.Transparency, 0f, 1f);
        int maxTextWidth = layout.PickupNoticeMaxTextWidth;
        string displayName = FitText(font, notice.DisplayName, maxTextWidth);
        int textWidth = (int)MathF.Ceiling(font.MeasureString(displayName).X);
        int width = Math.Clamp(DemoHudLayout.PickupNoticeTextOffsetX + textWidth
            + DemoHudLayout.PickupNoticeRightPadding, DemoHudLayout.PickupNoticeMinimumWidth,
            layout.PickupNoticeMaxWidth);
        Rectangle bounds = layout.GetPickupNoticeBounds(row, width);
        int x = bounds.X;
        int y = bounds.Y;
        int height = bounds.Height;

        // Caixa original em papel e madeira, com cantos chanfrados e moldura de 1 px.
        Fill(renderer, x + 1, y, width - 2, height, Fade(Ink, transparency));
        Fill(renderer, x, y + 1, width, height - 2, Fade(Ink, transparency));
        Fill(renderer, x + 1, y + 1, width - 2, height - 2, Fade(FrameWood, transparency));
        Fill(renderer, x + 1, y + 1, width - 2, 1, Fade(LightWood, transparency));
        Fill(renderer, x + 1, y + 1, 1, height - 2, Fade(LightWood, transparency));
        Fill(renderer, x + 1, y + height - 2, width - 2, 1, Fade(DarkWood, transparency));
        Fill(renderer, x + width - 2, y + 1, 1, height - 2, Fade(DarkWood, transparency));
        Fill(renderer, x + 2, y + 2, width - 4, height - 4, Fade(Paper, transparency));
        Fill(renderer, x + 2, y + 2, width - 4, 1, Fade(PaperRecess, transparency));
        Fill(renderer, x + 2, y + 2, 1, height - 4, Fade(PaperRecess, transparency));
        Fill(renderer, x + 2, y + height - 3, width - 4, 1, Fade(PaperHighlight, transparency));
        Fill(renderer, x + width - 3, y + 2, 1, height - 4, Fade(PaperHighlight, transparency));

        // Divisória do medalhão de ícone, com 26 px lógicos à esquerda.
        int dividerX = x + DemoHudLayout.PickupNoticeIconWidth;
        Fill(renderer, dividerX, y + 2, 1, height - 4, Fade(PaperRecess, transparency));
        Fill(renderer, dividerX + 1, y + 2, 1, height - 4, Fade(PaperHighlight, transparency));

        DrawIcon(renderer, font, assets, notice, x, y, dividerX, transparency);

        int textY = y + (height - font.LineSpacing) / 2;
        var textPosition = new Vector2(x + DemoHudLayout.PickupNoticeTextOffsetX, textY);
        renderer.DrawText(font, displayName, textPosition, Fade(Ink, transparency));
    }

    private static void DrawIcon(SpriteRenderer renderer, SpriteFont font, FarmingAssets assets,
        PickupNotice notice, int boxX, int boxY, int dividerX, float transparency)
    {
        int centerX = (boxX + dividerX) / 2;
        int centerY = boxY + DemoHudLayout.PickupNoticeHeight / 2;
        Color iconColor = Fade(Color.White, transparency);
        bool drawn = false;
        if (assets.Items.TryGet(notice.ItemId, out ItemDefinition? item) && item is not null)
        {
            if (item.IconFrame is not null)
            {
                int size = Math.Max(1, (int)MathF.Round(16f * notice.PopScale));
                var destination = new Rectangle(centerX - size / 2, centerY - size / 2, size, size);
                renderer.DrawSprite(assets.GetIconTexture(item), destination, iconColor, assets.GetIconCell(item));
                drawn = true;
            }
            else if (item.AtlasFrame >= 0)
            {
                int size = Math.Max(1, (int)MathF.Round(16f * notice.PopScale));
                FarmAtlasCell cell = FarmingAtlas.GetCell(item.AtlasFrame);
                var destination = new Rectangle(centerX - size / 2, centerY - size / 2, size, size);
                renderer.DrawSprite(assets.Texture, destination, iconColor,
                    new Rectangle(cell.X, cell.Y, cell.Width, cell.Height));
                drawn = true;
            }
        }

        if (!drawn)
        {
            string initial = notice.DisplayName.Length > 0
                ? notice.DisplayName[..1].ToUpperInvariant()
                : "?";
            Vector2 size = font.MeasureString(initial);
            renderer.DrawText(font, initial,
                new Vector2(centerX - size.X / 2f, boxY + (DemoHudLayout.PickupNoticeHeight - font.LineSpacing) / 2),
                Fade(Ink, transparency));
        }

        if (notice.Quantity <= 1) return;
        Vector2 quantitySize = font.MeasureString(notice.QuantityText) * QuantityScale;
        int quantityWidth = (int)MathF.Ceiling(quantitySize.X) + 2;
        int quantityHeight = (int)MathF.Ceiling(font.LineSpacing * QuantityScale) + 1;
        var quantityBackdrop = new Rectangle(dividerX - quantityWidth - 1,
            boxY + DemoHudLayout.PickupNoticeHeight - quantityHeight - 1, quantityWidth, quantityHeight);
        renderer.DrawRectangle(quantityBackdrop, Fade(QuantityBackdrop, transparency));
        var quantityPosition = new Vector2(quantityBackdrop.X + 1, quantityBackdrop.Y);
        renderer.DrawText(font, notice.QuantityText, quantityPosition,
            Fade(QuantityText, transparency), QuantityScale);
    }

    private string FitText(SpriteFont font, string text, int maxWidth)
    {
        if (font.MeasureString(text).X <= maxWidth) return text;
        const string suffix = "...";
        int low = 0;
        int high = text.Length;
        while (low < high)
        {
            int middle = (low + high + 1) / 2;
            _fitted.Clear();
            _fitted.Append(text, 0, middle).Append(suffix);
            if (font.MeasureString(_fitted).X <= maxWidth) low = middle;
            else high = middle - 1;
        }
        if (low > 0 && char.IsHighSurrogate(text[low - 1])) low--;
        _fitted.Clear();
        _fitted.Append(text, 0, low).Append(suffix);
        return _fitted.ToString();
    }

    private static Color Fade(Color color, float opacity) => opacity >= 1f
        ? color
        : new Color(color.R, color.G, color.B, (byte)MathF.Round(color.A * opacity));

    private static void Fill(SpriteRenderer renderer, int x, int y, int width, int height, Color color)
    {
        if (width <= 0 || height <= 0) return;
        renderer.DrawRectangle(new Rectangle(x, y, width, height), color);
    }
}
