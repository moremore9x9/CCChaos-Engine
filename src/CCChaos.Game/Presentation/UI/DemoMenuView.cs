using CCChaos.Engine.Rendering;
using CCChaos.Engine.UI;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CCChaos.Game;

/// <summary>
/// Desenho do menu modal no passe de UI. Reutiliza o pixel branco, a fonte emprestada, o atlas
/// de farming emprestado e o mesmo SlotGridLayout usado na hit testing; não cria textura, fonte
/// ou render target.
/// </summary>
internal static class DemoMenuView
{
    private static readonly Color PanelColor = new(0, 0, 0, 215);
    private static readonly Color SlotColor = new(18, 18, 18, 235);
    private static readonly Color HoverColor = new(52, 52, 52, 235);
    private static readonly Color SelectedColor = new(74, 64, 24, 235);
    private static readonly Color BorderColor = new(110, 110, 110, 255);
    private static readonly Color SelectedBorderColor = new(255, 210, 96, 255);
    private static readonly Color LabelColor = Color.White;
    private static readonly Color QuantityColor = new(215, 215, 215, 255);

    public static void Draw(SpriteRenderer renderer, SpriteFont font, DemoUiState state, Texture2D atlas)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(atlas);
        if (!state.IsMenuOpen)
        {
            return;
        }

        renderer.DrawRectangle(state.MenuBounds, PanelColor);
        DrawBorder(renderer, state.MenuBounds, BorderColor, 2);
        SlotGridLayout layout = state.MenuLayout;
        for (int index = 0; index < layout.Count; index++)
        {
            Rectangle bounds = layout.GetBounds(index);
            bool selected = index == state.MenuSelection.Index;
            bool hovered = index == state.HoveredMenuIndex;
            renderer.DrawRectangle(bounds, selected ? SelectedColor : hovered ? HoverColor : SlotColor);
            DrawBorder(renderer, bounds, selected ? SelectedBorderColor : BorderColor, selected ? 2 : 1);

            DemoHotbarEntry entry = state.HotbarEntries[index];
            if (!entry.IsEmpty && entry.AtlasFrame is int frame)
            {
                FarmAtlasCell cell = FarmingAtlas.GetCell(frame);
                renderer.DrawSprite(atlas, new Vector2(bounds.X + 8, bounds.Y + 3), Color.White,
                    new Rectangle(cell.X, cell.Y, cell.Width, cell.Height));
            }

            if (entry.IsEmpty) continue;
            renderer.DrawText(font, entry.Label, new Vector2(bounds.X + 2, bounds.Y + 19), LabelColor);
            renderer.DrawText(font, entry.Quantity, new Vector2(bounds.X + 20, bounds.Y + 19), QuantityColor);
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
