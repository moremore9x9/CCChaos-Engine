using System.Globalization;
using CCChaos.Engine.Rendering;
using CCChaos.Game.Combat;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CCChaos.Game;

/// <summary>
/// Leitura numérica exibida ao pairar o ponteiro sobre as barras verticais de energia ou vida,
/// como no HUD de Stardew Valley. Mostra apenas atual/máximo à esquerda das barras, sem caixa,
/// não cria recursos, não participa do hit testing e não consome cliques.
/// </summary>
internal static class DemoPlayerMeterTooltipView
{
    private static readonly Color EnergyColor = new(250, 246, 232, 255);
    private static readonly Color HealthColor = new(255, 104, 92, 255);
    private static readonly Color ShadowColor = new(44, 31, 25, 220);

    public static string FormatEnergy(PlayerEnergyState energy)
    {
        ArgumentNullException.ThrowIfNull(energy);
        int maximum = Math.Max(1, (int)MathF.Round(energy.MaximumEnergy, MidpointRounding.AwayFromZero));
        int current = Math.Clamp((int)Math.Max(0f, energy.CurrentEnergy), 0, maximum);
        return string.Create(CultureInfo.InvariantCulture, $"{current}/{maximum}");
    }

    public static string FormatHealth(int health, int maximum)
    {
        if (maximum <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maximum), "A vida máxima precisa ser positiva.");
        }

        int current = Math.Clamp(health, 0, maximum);
        return string.Create(CultureInfo.InvariantCulture, $"{current}/{maximum}");
    }

    public static void Draw(SpriteRenderer renderer, SpriteFont font, DemoHudLayout hud, Point? pointer,
        bool healthVisible, PlayerEnergyState energy, int health)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(hud);
        ArgumentNullException.ThrowIfNull(energy);
        if (pointer is not Point cursor)
        {
            return;
        }

        PlayerMeterHover hover = hud.HitTestPlayerMeters(cursor, healthVisible);
        if (hover == PlayerMeterHover.None)
        {
            return;
        }

        string text = hover == PlayerMeterHover.Energy
            ? FormatEnergy(energy)
            : FormatHealth(health, PlayerCombatState.MaximumHealth);
        Vector2 measured = font.MeasureString(text);
        var size = new Point((int)MathF.Ceiling(measured.X), (int)MathF.Ceiling(measured.Y));
        Rectangle bounds = hud.GetPlayerMeterTooltipBounds(hover, healthVisible, size);
        Color color = hover == PlayerMeterHover.Energy ? EnergyColor : HealthColor;
        renderer.DrawText(font, text, new Vector2(bounds.X + 1, bounds.Y + 1), ShadowColor);
        renderer.DrawText(font, text, new Vector2(bounds.X, bounds.Y), color);
    }
}
