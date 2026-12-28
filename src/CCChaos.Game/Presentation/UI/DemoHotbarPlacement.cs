using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>
/// Regras puras da hotbar móvel: sobe ao topo quando o jogador se aproxima da base da tela,
/// como a barra de ferramentas de Stardew Valley, ou permanece fixa no canto inferior quando
/// a opção Travar barra de ferramentas está ativa, perdendo opacidade atrás do jogador.
/// Não depende de Game, GraphicsDevice nem de estado mutável.
/// </summary>
internal static class DemoHotbarPlacement
{
    /// <summary>Folga de histerese para a hotbar não alternar entre topo e base no limiar.</summary>
    public const int ReleaseMargin = 2;

    /// <summary>Opacidade mínima da hotbar travada quando o jogador fica atrás dela.</summary>
    public const float LockedMinimumOpacity = 0.35f;

    public static bool ShouldRaise(Rectangle playerBounds, Rectangle baseHotbarBounds,
        bool lockToolbar, bool currentlyRaised)
    {
        if (lockToolbar) return false;
        int threshold = baseHotbarBounds.Top - (currentlyRaised ? ReleaseMargin : 0);
        return playerBounds.Bottom >= threshold;
    }

    /// <summary>
    /// A barra travada permanece na base; quando o personagem a cobre, a opacidade cai
    /// proporcionalmente à penetração vertical, atingindo o mínimo quando fica inteiramente atrás.
    /// </summary>
    public static float Opacity(Rectangle playerBounds, Rectangle baseHotbarBounds, bool lockToolbar)
    {
        if (!lockToolbar || !playerBounds.Intersects(baseHotbarBounds)) return 1f;
        int reference = Math.Min(playerBounds.Height, baseHotbarBounds.Height);
        if (reference <= 0) return LockedMinimumOpacity;
        int overlap = Math.Min(playerBounds.Bottom, baseHotbarBounds.Bottom)
            - Math.Max(playerBounds.Top, baseHotbarBounds.Top);
        float penetration = Math.Clamp(overlap / (float)reference, 0f, 1f);
        return MathHelper.Lerp(1f, LockedMinimumOpacity, penetration);
    }

    /// <summary>
    /// Posição superior da hotbar: no topo da tela quando o HUD de dicas/diagnósticos está
    /// oculto (data/horário e ouro são deslocados para baixo), ou logo abaixo do cabeçalho
    /// quando esse overlay está visível. Mantém a mesma coluna horizontal e recua para a base
    /// se não houver espaço vertical.
    /// </summary>
    public static Rectangle RaisedBounds(DemoHudLayout layout, bool hintsVisible, bool diagnosticsVisible)
    {
        ArgumentNullException.ThrowIfNull(layout);
        Rectangle baseBounds = layout.HotbarBounds;
        int top = hintsVisible
            ? layout.GetHeaderBounds(diagnosticsVisible).Bottom + DemoHudLayout.EdgeMargin
            : DemoHudLayout.EdgeMargin;
        if (top >= baseBounds.Top) return baseBounds;
        return new Rectangle(baseBounds.X, top, baseBounds.Width, baseBounds.Height);
    }

    /// <summary>
    /// Deslocamento vertical de data/horário, clima e ouro para que fiquem abaixo da hotbar
    /// quando ela ocupa o topo da tela. Quando a hotbar já está abaixo do bloco superior
    /// (por exemplo, sob o cabeçalho visível) ou está na base, o deslocamento é zero.
    /// </summary>
    public static int TopHudOffsetY(DemoHudLayout layout, Rectangle hotbarBounds, bool hotbarRaised)
    {
        ArgumentNullException.ThrowIfNull(layout);
        if (!hotbarRaised) return 0;
        int calendarTop = layout.HeaderTop + DemoHudLayout.HeaderTitleOffsetY - 2;
        int goldBottom = layout.GetPlayerGoldBounds(0).Bottom;
        if (hotbarBounds.Top >= goldBottom + DemoHudLayout.EdgeMargin) return 0;
        return Math.Max(0, hotbarBounds.Bottom + DemoHudLayout.EdgeMargin - calendarTop);
    }
}
