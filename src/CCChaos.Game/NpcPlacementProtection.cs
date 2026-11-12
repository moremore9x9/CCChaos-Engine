using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>
/// Preserva a proteção da Fase 11: a colocação não pode sobrepor a AABB atual do NPC nem
/// o corredor reto de patrulha autorado. A navegação consulta essa mesma área, sem reduzi-la.
/// </summary>
internal static class NpcPlacementProtection
{
    public static bool IntersectsProtectedArea(MapAssets.NpcDefinition definition, Vector2 npcPosition,
        Vector2 npcSize, Rectangle target)
    {
        ArgumentNullException.ThrowIfNull(definition);
        var npcBounds = new Rectangle((int)npcPosition.X, (int)npcPosition.Y, (int)npcSize.X, (int)npcSize.Y);
        if (target.Intersects(npcBounds)) return true;

        var patrolBounds = new Rectangle((int)definition.Position.X, (int)definition.Position.Y,
            (int)(npcSize.X + definition.PatrolDistance), (int)npcSize.Y);
        return target.Intersects(patrolBounds);
    }
}
