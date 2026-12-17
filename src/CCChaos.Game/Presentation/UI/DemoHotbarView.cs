using CCChaos.Engine.Rendering;
using CCChaos.Engine.UI;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CCChaos.Game;

/// <summary>
/// Desenho coeso da hotbar no passe de UI. Usa somente o pixel branco do renderer, a fonte
/// emprestada, o atlas de farming emprestado e o mesmo SlotGridLayout da hit testing; não cria
/// texturas, fontes ou render targets.
/// </summary>
internal static class DemoHotbarView
{
    private static readonly Color BarColor = new(0, 0, 0, 200);
    private static readonly Color SlotColor = new(18, 18, 18, 225);
    private static readonly Color HoverColor = new(52, 52, 52, 235);
    private static readonly Color SelectedColor = new(74, 64, 24, 235);
    private static readonly Color BorderColor = new(110, 110, 110, 255);
    private static readonly Color SelectedBorderColor = new(255, 210, 96, 255);
    private static readonly Color QuantityColor = new(235, 235, 235, 255);
    private static readonly Color QuantityBackdropColor = new(0, 0, 0, 170);

    public static void Draw(SpriteRenderer renderer, SpriteFont font, DemoUiState state,
        Texture2D atlas, Texture2D iconAtlas)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(atlas);
        ArgumentNullException.ThrowIfNull(iconAtlas);

        renderer.DrawRectangle(state.HotbarBounds, BarColor);
        SlotGridLayout layout = state.HotbarLayout;
        for (int index = 0; index < layout.Count; index++)
        {
            Rectangle bounds = layout.GetBounds(index);
            bool selected = index == state.HotbarSelection.Index;
            bool hovered = index == state.HoveredHotbarIndex;
            renderer.DrawRectangle(bounds, selected ? SelectedColor : hovered ? HoverColor : SlotColor);
            DrawBorder(renderer, bounds, selected ? SelectedBorderColor : BorderColor, selected ? 2 : 1);

            DemoHotbarEntry entry = state.HotbarEntries[index];
            if (!entry.IsEmpty && entry.IconFrame is int iconFrame)
            {
                Rectangle source = FarmingIconAtlas.GetCell(iconFrame);
                renderer.DrawSprite(iconAtlas, new Vector2(bounds.X + 3, bounds.Y + 3), Color.White, source);
            }
            else if (!entry.IsEmpty && entry.AtlasFrame is int frame)
            {
                FarmAtlasCell cell = FarmingAtlas.GetCell(frame);
                renderer.DrawSprite(atlas, new Vector2(bounds.X + 3, bounds.Y + 3), Color.White,
                    new Rectangle(cell.X, cell.Y, cell.Width, cell.Height));
            }

            if (entry.IsEmpty) continue;
            Rectangle quantityBounds = new(bounds.X + 1, bounds.Bottom - 9, bounds.Width - 2, 8);
            renderer.DrawRectangle(quantityBounds, QuantityBackdropColor);
            renderer.DrawText(font, entry.Quantity, new Vector2(quantityBounds.X + 1, quantityBounds.Y), QuantityColor);
        }
    }

    private static void DrawBorder(SpriteRenderer renderer, Rectangle bounds, Color color, int thickness)
    {
        renderer.DrawRectangle(new Rectangle(bounds.X, bounds.Y, bounds.Width, thickness), color);
        renderer.DrawRectangle(new Rectangle(bounds.X, bounds.Bottom - thickness, bounds.Width, thickness), color);
        renderer.DrawRectangle(new Rectangle(bounds.X, bounds.Y, thickness, bounds.Height), color);
        renderer.DrawRectangle(new Rectangle(bounds.Right - thickness, bounds.Y, thickness, bounds.Height), color);
    }
}
