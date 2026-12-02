using Microsoft.Xna.Framework;

namespace CCChaos.Engine.Rendering;

/// <summary>Fonte radial em coordenadas de mundo.</summary>
public readonly record struct Light2D(Vector2 Position, float Radius, Color Color, float Intensity)
{
    public const int MaximumPerFrame = 32;

    public bool IsValid => float.IsFinite(Position.X) && float.IsFinite(Position.Y)
        && float.IsFinite(Radius) && Radius is > 0 and <= 2048
        && float.IsFinite(Intensity) && Intensity is >= 0 and <= 1;

    public bool TryProject(Camera2D camera, Point size, out Rectangle bounds)
    {
        Vector2 center = camera.WorldToInternal(Position);
        float projectedRadius = Radius * camera.Zoom;
        bounds = default;
        if (!IsValid || !float.IsFinite(projectedRadius) || projectedRadius > int.MaxValue / 4
            || !float.IsFinite(center.X) || !float.IsFinite(center.Y)
            || center.X < -projectedRadius - 1 || center.X > size.X + projectedRadius + 1
            || center.Y < -projectedRadius - 1 || center.Y > size.Y + projectedRadius + 1) return false;
        int radius = Math.Max(1, (int)MathF.Round(projectedRadius));
        bounds = new Rectangle((int)MathF.Round(center.X) - radius, (int)MathF.Round(center.Y) - radius,
            radius * 2, radius * 2);
        return bounds.Intersects(new Rectangle(Point.Zero, size));
    }

    public static float RadialFalloff(float distanceSquared)
    {
        float falloff = Math.Clamp(1 - distanceSquared, 0, 1);
        return falloff * falloff;
    }

    public static Color Compose(Color pixel, Color mask) =>
        new(pixel.R * mask.R / 255, pixel.G * mask.G / 255, pixel.B * mask.B / 255, pixel.A);
}
