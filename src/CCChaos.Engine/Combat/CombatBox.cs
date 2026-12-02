using Microsoft.Xna.Framework;

namespace CCChaos.Engine.Combat;

/// <summary>
/// AABB de combate em coordenadas de mundo. A interseção exige área positiva: encostar
/// apenas nas bordas não conta como acerto.
/// </summary>
public readonly record struct CombatBox
{
    public float X { get; }
    public float Y { get; }
    public float Width { get; }
    public float Height { get; }
    public float Right => X + Width;
    public float Bottom => Y + Height;
    public Vector2 Center => new(X + Width * 0.5f, Y + Height * 0.5f);

    public CombatBox(float x, float y, float width, float height)
    {
        if (!float.IsFinite(x) || !float.IsFinite(y) || !float.IsFinite(width) || !float.IsFinite(height))
            throw new ArgumentOutOfRangeException(nameof(x), "A caixa de combate precisa de coordenadas finitas.");
        if (width <= 0 || height <= 0)
            throw new ArgumentOutOfRangeException(nameof(width), "A caixa de combate precisa ter dimensões positivas.");
        X = x;
        Y = y;
        Width = width;
        Height = height;
    }

    public static CombatBox FromPosition(Vector2 position, Vector2 size)
    {
        if (!float.IsFinite(position.X) || !float.IsFinite(position.Y))
            throw new ArgumentOutOfRangeException(nameof(position));
        return new CombatBox(position.X, position.Y, size.X, size.Y);
    }

    /// <summary>Interseção estrita; tangência em qualquer eixo não é acerto.</summary>
    public bool Intersects(CombatBox other) =>
        X < other.Right && Right > other.X && Y < other.Bottom && Bottom > other.Y;
}
