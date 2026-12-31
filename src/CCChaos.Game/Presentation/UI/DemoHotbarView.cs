using CCChaos.Engine.Rendering;
using CCChaos.Engine.UI;
using CCChaos.Game.Farming;
using CCChaos.Game.Fishing;
using CCChaos.Game.Foraging;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CCChaos.Game;

internal enum HotbarIconAtlasKind
{
    Farming,
    Fishing,
    Foraging,
    Backpack,
}

/// <summary>
/// Desenho coeso da hotbar no passe de UI. Usa somente o pixel branco do renderer, a fonte
/// emprestada, os atlas emprestados e o mesmo SlotGridLayout da hit testing; não cria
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
        Texture2D atlas, Texture2D iconAtlas, Texture2D fishingIconAtlas,
        Texture2D foragingIconAtlas, Texture2D backpackIconAtlas)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(atlas);
        ArgumentNullException.ThrowIfNull(iconAtlas);
        ArgumentNullException.ThrowIfNull(fishingIconAtlas);
        ArgumentNullException.ThrowIfNull(foragingIconAtlas);
        ArgumentNullException.ThrowIfNull(backpackIconAtlas);

        float opacity = Math.Clamp(state.HotbarOpacity, 0f, 1f);
        Color barColor = Fade(BarColor, opacity);
        Color slotColor = Fade(SlotColor, opacity);
        Color hoverColor = Fade(HoverColor, opacity);
        Color selectedColor = Fade(SelectedColor, opacity);
        Color borderColor = Fade(BorderColor, opacity);
        Color selectedBorderColor = Fade(SelectedBorderColor, opacity);
        Color quantityColor = Fade(QuantityColor, opacity);
        Color quantityBackdropColor = Fade(QuantityBackdropColor, opacity);
        Color iconColor = Fade(Color.White, opacity);
        renderer.DrawRectangle(state.HotbarBounds, barColor);
        SlotGridLayout layout = state.HotbarLayout;
        for (int index = 0; index < layout.Count; index++)
        {
            Rectangle bounds = layout.GetBounds(index);
            bool selected = index == state.HotbarSelection.Index;
            bool hovered = index == state.HoveredHotbarIndex;
            renderer.DrawRectangle(bounds, selected ? selectedColor : hovered ? hoverColor : slotColor);
            DrawBorder(renderer, bounds, selected ? selectedBorderColor : borderColor, selected ? 2 : 1);

            DemoHotbarEntry entry = state.HotbarEntries[index];
            if (!entry.IsEmpty && entry.IconFrame is int iconFrame)
            {
                HotbarIconAtlasKind iconAtlasKind = ResolveIconAtlas(entry.IconTextureAsset);
                Texture2D iconTexture = iconAtlasKind switch
                {
                    HotbarIconAtlasKind.Fishing => fishingIconAtlas,
                    HotbarIconAtlasKind.Foraging => foragingIconAtlas,
                    HotbarIconAtlasKind.Backpack => backpackIconAtlas,
                    _ => iconAtlas,
                };
                renderer.DrawSprite(iconTexture,
                    new Vector2(bounds.X + 3, bounds.Y + 3), iconColor,
                    GetIconCell(iconAtlasKind, iconFrame));
            }
            else if (!entry.IsEmpty && entry.AtlasFrame is int frame)
            {
                FarmAtlasCell cell = FarmingAtlas.GetCell(frame);
                renderer.DrawSprite(atlas, new Vector2(bounds.X + 3, bounds.Y + 3), iconColor,
                    new Rectangle(cell.X, cell.Y, cell.Width, cell.Height));
            }
            else if (!entry.IsEmpty)
            {
                // Itens sem frame de ícone (autorados ou sintéticos) usam a inicial como fallback textual.
                string initial = entry.DisplayName.Length > 0 ? entry.DisplayName[..1].ToUpperInvariant() : "?";
                Vector2 size = font.MeasureString(initial);
                renderer.DrawText(font, initial,
                    new Vector2(bounds.Center.X - size.X / 2f, bounds.Y + 3), quantityColor);
            }

            if (entry.IsEmpty) continue;
            Rectangle quantityBounds = new(bounds.X + 1, bounds.Bottom - 9, bounds.Width - 2, 8);
            renderer.DrawRectangle(quantityBounds, quantityBackdropColor);
            renderer.DrawText(font, entry.Quantity, new Vector2(quantityBounds.X + 1, quantityBounds.Y), quantityColor);
        }
    }

    internal static HotbarIconAtlasKind ResolveIconAtlas(string? textureAsset)
    {
        if (textureAsset == FishingIconAtlas.TextureAsset) return HotbarIconAtlasKind.Fishing;
        if (textureAsset == ForagingIconAtlas.TextureAsset) return HotbarIconAtlasKind.Foraging;
        if (textureAsset == BackpackIconAtlas.TextureAsset) return HotbarIconAtlasKind.Backpack;
        return HotbarIconAtlasKind.Farming;
    }

    internal static Rectangle GetIconCell(HotbarIconAtlasKind atlasKind, int iconFrame) => atlasKind switch
    {
        HotbarIconAtlasKind.Fishing => FishingIconAtlas.GetCell(iconFrame),
        HotbarIconAtlasKind.Foraging => ForagingIconAtlas.GetCell(iconFrame),
        HotbarIconAtlasKind.Backpack => BackpackIconAtlas.GetCell(iconFrame),
        _ => FarmingIconAtlas.GetCell(iconFrame),
    };

    private static Color Fade(Color color, float opacity) => opacity >= 1f
        ? color
        : new Color(color.R, color.G, color.B, (byte)MathF.Round(color.A * opacity));

    private static void DrawBorder(SpriteRenderer renderer, Rectangle bounds, Color color, int thickness)
    {
        renderer.DrawRectangle(new Rectangle(bounds.X, bounds.Y, bounds.Width, thickness), color);
        renderer.DrawRectangle(new Rectangle(bounds.X, bounds.Bottom - thickness, bounds.Width, thickness), color);
        renderer.DrawRectangle(new Rectangle(bounds.X, bounds.Y, thickness, bounds.Height), color);
        renderer.DrawRectangle(new Rectangle(bounds.Right - thickness, bounds.Y, thickness, bounds.Height), color);
    }
}
