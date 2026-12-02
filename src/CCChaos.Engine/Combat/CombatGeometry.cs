using Microsoft.Xna.Framework;

namespace CCChaos.Engine.Combat;

/// <summary>Geometria cardinal reutilizável para ataques frontais em coordenadas de mundo.</summary>
public static class CombatGeometry
{
    /// <summary>
    /// Constrói a região ofensiva à frente do footprint do atacante. A profundidade começa
    /// exatamente na borda frontal e a largura é ampliada lateralmente para os dois lados.
    /// </summary>
    public static CombatBox FrontalBox(Vector2 actorPosition, Vector2 actorSize, Point facing,
        float reach, float lateralExtension)
    {
        if (!float.IsFinite(actorPosition.X) || !float.IsFinite(actorPosition.Y))
            throw new ArgumentOutOfRangeException(nameof(actorPosition));
        if (!float.IsFinite(actorSize.X) || !float.IsFinite(actorSize.Y)
            || actorSize.X <= 0 || actorSize.Y <= 0)
            throw new ArgumentOutOfRangeException(nameof(actorSize));
        if (!IsCardinal(facing)) throw new ArgumentOutOfRangeException(nameof(facing));
        if (!float.IsFinite(reach) || reach <= 0) throw new ArgumentOutOfRangeException(nameof(reach));
        if (!float.IsFinite(lateralExtension) || lateralExtension < 0)
            throw new ArgumentOutOfRangeException(nameof(lateralExtension));

        if (facing.X > 0)
            return new CombatBox(actorPosition.X + actorSize.X, actorPosition.Y - lateralExtension,
                reach, actorSize.Y + lateralExtension * 2);
        if (facing.X < 0)
            return new CombatBox(actorPosition.X - reach, actorPosition.Y - lateralExtension,
                reach, actorSize.Y + lateralExtension * 2);
        if (facing.Y > 0)
            return new CombatBox(actorPosition.X - lateralExtension, actorPosition.Y + actorSize.Y,
                actorSize.X + lateralExtension * 2, reach);
        return new CombatBox(actorPosition.X - lateralExtension, actorPosition.Y - reach,
            actorSize.X + lateralExtension * 2, reach);
    }

    public static bool IsCardinal(Point direction) =>
        (direction.X == 0 && (direction.Y == -1 || direction.Y == 1))
        || (direction.Y == 0 && (direction.X == -1 || direction.X == 1));
}
