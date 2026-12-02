using CCChaos.Engine.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CCChaos.Game;

/// <summary>
/// Tooltip apenas de leitura para o slot sob o ponteiro ou selecionado no menu. É a única
/// superfície que exibe o nome completo do item; não cria recursos, não participa do hit testing
/// e não consome cliques.
/// </summary>
internal static class DemoTooltipView
{
    private const int Padding = 4;
    private const int Gap = 8;
    private static readonly Point Offset = new(8, 8);
    private static readonly Color BackgroundColor = new(0, 0, 0, 235);
    private static readonly Color BorderColor = new(150, 150, 150, 255);
    private static readonly Color LabelColor = Color.White;
    private static readonly Color QuantityColor = new(215, 215, 215, 255);

    public static void Draw(SpriteRenderer renderer, SpriteFont font, DemoUiState state, Rectangle? reservedBounds = null)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(state);
        int index = state.TooltipIndex;
        if (index < 0 || state.TooltipAnchor is not Point anchor)
        {
            return;
        }

        DemoHotbarEntry entry = state.HotbarEntries[index];
        if (entry.IsEmpty) return;

        Vector2 labelSize = font.MeasureString(entry.DisplayName);
        Vector2 quantitySize = font.MeasureString(entry.Quantity);
        int labelWidth = (int)MathF.Ceiling(labelSize.X);
        int quantityWidth = (int)MathF.Ceiling(quantitySize.X);
        int textHeight = (int)MathF.Ceiling(MathF.Max(labelSize.Y, quantitySize.Y));
        var size = new Point(labelWidth + Gap + quantityWidth + Padding * 2, textHeight + Padding * 2);
        Rectangle bounds = state.IsMenuOpen
            ? DemoTooltipPlacement.Calculate(anchor, size, state.LogicalBounds, Offset)
            : DemoTooltipPlacement.CalculateAbove(state.HotbarLayout.GetBounds(index), size,
                state.HotbarBounds, state.LogicalBounds);
        if (reservedBounds is Rectangle reserved && bounds.Intersects(reserved))
            bounds.Y = state.IsMenuOpen ? reserved.Bottom + Padding : reserved.Top - bounds.Height - Padding;
        renderer.DrawRectangle(bounds, BackgroundColor);
        DrawBorder(renderer, bounds, BorderColor);
        var labelPosition = new Vector2(bounds.X + Padding, bounds.Y + Padding);
        renderer.DrawText(font, entry.DisplayName, labelPosition, LabelColor);
        renderer.DrawText(font, entry.Quantity,
            new Vector2(labelPosition.X + labelWidth + Gap, labelPosition.Y), QuantityColor);
    }

    private static void DrawBorder(SpriteRenderer renderer, Rectangle bounds, Color color)
    {
        renderer.DrawRectangle(new Rectangle(bounds.X, bounds.Y, bounds.Width, 1), color);
        renderer.DrawRectangle(new Rectangle(bounds.X, bounds.Bottom - 1, bounds.Width, 1), color);
        renderer.DrawRectangle(new Rectangle(bounds.X, bounds.Y, 1, bounds.Height), color);
        renderer.DrawRectangle(new Rectangle(bounds.Right - 1, bounds.Y, 1, bounds.Height), color);
    }
}
