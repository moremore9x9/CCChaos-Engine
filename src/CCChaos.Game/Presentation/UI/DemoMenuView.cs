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
    private static readonly Color DisabledColor = new(24, 24, 24, 200);
    private static readonly Color DisabledBorderColor = new(70, 70, 70, 255);
    private static readonly Color DisabledLabelColor = new(105, 105, 105, 255);

    public static void Draw(SpriteRenderer renderer, SpriteFont font, DemoUiState state, Texture2D atlas,
        DemoText text)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(atlas);
        ArgumentNullException.ThrowIfNull(text);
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
            renderer.DrawText(font, entry.Quantity, new Vector2(bounds.X + 20, bounds.Y + 19), QuantityColor);
        }

        DrawScaleControl(renderer, font, state, text);
        DrawDiagnosticsToggle(renderer, font, state, text);
        renderer.DrawRectangle(state.FlashOptionBounds, PanelColor);
        DrawBorder(renderer, state.FlashOptionBounds, BorderColor, 1);
        renderer.DrawText(font, "Efeitos de clarão", state.FlashOptionBounds.Location.ToVector2() + new Vector2(3, 2), Color.White);
        renderer.DrawText(font, state.LightFlashes ? "Ligado" : "Desligado",
            state.FlashOptionBounds.Location.ToVector2() + new Vector2(3, 15), Color.Wheat);
        renderer.DrawRectangle(state.SnowOptionBounds, PanelColor);
        DrawBorder(renderer, state.SnowOptionBounds, BorderColor, 1);
        renderer.DrawText(font, state.SnowOpacityLabel, state.SnowOptionBounds.Location.ToVector2() + new Vector2(3, 2), Color.White);
    }

    /// <summary>
    /// Linha única do toggle de apresentação. O retângulo vem do estado e é o mesmo usado no
    /// consumo do clique; o menu continua exibindo a opção quando os painéis estão ocultos.
    /// </summary>
    private static void DrawDiagnosticsToggle(SpriteRenderer renderer, SpriteFont font, DemoUiState state,
        DemoText text)
    {
        Rectangle bounds = state.MenuToggleBounds;
        bool hovered = state.PointerPosition is Point pointer && bounds.Contains(pointer);
        renderer.DrawRectangle(bounds, hovered ? HoverColor : SlotColor);
        DrawBorder(renderer, bounds, BorderColor, 1);
        string label = state.ShowDiagnosticsAndHints ? text.DiagnosticsToggleOn : text.DiagnosticsToggleOff;
        renderer.DrawText(font, label, new Vector2(bounds.X + 2, bounds.Y + 1), LabelColor);
    }

    /// <summary>
    /// Rodapé compacto do menu com o percentual e botões de passo. O desenho usa as mesmas
    /// regiões publicadas pelo estado para hit testing; não mede texto por frame.
    /// </summary>
    private static void DrawScaleControl(SpriteRenderer renderer, SpriteFont font, DemoUiState state, DemoText text)
    {
        Rectangle footer = state.MenuScaleBounds;
        renderer.DrawRectangle(new Rectangle(footer.X, footer.Y - 2, footer.Width, 1), BorderColor);
        renderer.DrawText(font, text.UiScaleLabel, new Vector2(footer.X, footer.Y), LabelColor);
        DrawScaleButton(renderer, font, state.MenuScaleMinusBounds, "-", state.CanDecreaseUiScale,
            state.PointerPosition);
        DrawScaleButton(renderer, font, state.MenuScalePlusBounds, "+", state.CanIncreaseUiScale,
            state.PointerPosition);
        renderer.DrawText(font, state.UiScaleText,
            new Vector2(state.MenuScaleValueBounds.X + 2, state.MenuScaleValueBounds.Y + 2), LabelColor);
    }

    private static void DrawScaleButton(SpriteRenderer renderer, SpriteFont font, Rectangle bounds, string label,
        bool enabled, Point? pointer)
    {
        bool hovered = enabled && pointer is Point position && bounds.Contains(position);
        renderer.DrawRectangle(bounds, enabled ? hovered ? HoverColor : SlotColor : DisabledColor);
        DrawBorder(renderer, bounds, enabled ? BorderColor : DisabledBorderColor, 1);
        renderer.DrawText(font, label, new Vector2(bounds.X + 4, bounds.Y + 2),
            enabled ? LabelColor : DisabledLabelColor);
    }

    private static void DrawBorder(SpriteRenderer renderer, Rectangle bounds, Color color, int thickness)
    {
        renderer.DrawRectangle(new Rectangle(bounds.X, bounds.Y, bounds.Width, thickness), color);
        renderer.DrawRectangle(new Rectangle(bounds.X, bounds.Bottom - thickness, bounds.Width, thickness), color);
        renderer.DrawRectangle(new Rectangle(bounds.X, bounds.Y, thickness, bounds.Height), color);
        renderer.DrawRectangle(new Rectangle(bounds.Right - thickness, bounds.Y, thickness, bounds.Height), color);
    }
}
