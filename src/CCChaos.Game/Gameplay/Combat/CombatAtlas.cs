using CCChaos.Engine.Combat;
using Microsoft.Xna.Framework;

namespace CCChaos.Game.Combat;

/// <summary>
/// Contrato de recortes do atlas <c>Sprites/Characters/Combat.png</c> (160x96). Mantém coordenadas em
/// pixels independentes de <c>GraphicsDevice</c> para compartilhamento entre cena e validador.
/// </summary>
internal static class CombatAtlas
{
    public const string TextureAsset = "Sprites/Characters/Combat";
    public const int TextureWidth = 160;
    public const int TextureHeight = 96;

    public static readonly Rectangle DummyIntactRect = new(0, 0, 16, 24);
    public static readonly Rectangle DummyDefeatedRect = new(16, 0, 16, 24);
    public static readonly Rectangle SwingRightRect = new(0, 24, 24, 32);
    public static readonly Rectangle SwingLeftRect = new(24, 24, 24, 32);
    public static readonly Rectangle SwingDownRect = new(48, 24, 32, 24);
    public static readonly Rectangle SwingUpRect = new(80, 24, 32, 24);
    public const int GelFrameSize = 24;
    public static readonly Rectangle GelIdleRect = new(0, 64, 24, 24);
    public static readonly Rectangle GelChaseRect = new(24, 64, 24, 24);
    public static readonly Rectangle GelWindupRect = new(48, 64, 24, 24);
    public static readonly Rectangle GelLungeRect = new(72, 64, 24, 24);
    public static readonly Rectangle GelHitRect = new(96, 64, 24, 24);
    public static readonly Rectangle GelDefeatedRect = new(120, 64, 24, 24);

    public static Rectangle GetSwingRect(Point direction)
    {
        if (!CombatGeometry.IsCardinal(direction))
            throw new ArgumentOutOfRangeException(nameof(direction));
        if (direction.X > 0) return SwingRightRect;
        if (direction.X < 0) return SwingLeftRect;
        return direction.Y > 0 ? SwingDownRect : SwingUpRect;
    }

    public static Rectangle GetGelRect(GreenGelState state) => state switch
    {
        GreenGelState.Idle or GreenGelState.Recovery => GelIdleRect,
        GreenGelState.Chase => GelChaseRect,
        GreenGelState.Windup => GelWindupRect,
        GreenGelState.Lunge => GelLungeRect,
        GreenGelState.HitReaction => GelHitRect,
        GreenGelState.Defeated => GelDefeatedRect,
        _ => GelIdleRect,
    };

    public static bool FitsTexture(Point textureSize)
    {
        if (textureSize.X != TextureWidth || textureSize.Y != TextureHeight) return false;
        var bounds = new Rectangle(0, 0, textureSize.X, textureSize.Y);
        return Contains(bounds, DummyIntactRect)
            && Contains(bounds, DummyDefeatedRect)
            && Contains(bounds, SwingRightRect)
            && Contains(bounds, SwingLeftRect)
            && Contains(bounds, SwingDownRect)
            && Contains(bounds, SwingUpRect)
            && Contains(bounds, GelIdleRect)
            && Contains(bounds, GelChaseRect)
            && Contains(bounds, GelWindupRect)
            && Contains(bounds, GelLungeRect)
            && Contains(bounds, GelHitRect)
            && Contains(bounds, GelDefeatedRect);
    }

    private static bool Contains(Rectangle outer, Rectangle inner) =>
        inner.Width > 0 && inner.Height > 0
        && inner.X >= outer.X && inner.Y >= outer.Y
        && inner.Right <= outer.Right && inner.Bottom <= outer.Bottom;
}
