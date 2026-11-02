namespace CCChaos.Engine.Entities;

/// <summary>Proximidade entre AABBs ativas na mesma coleção; o jogo escolhe candidatas e executa a interação.</summary>
public static class InteractionQuery
{
    /// <summary>Distância entre bordas, inclusiva; empate resolvido por ID ordinal, sem depender da ordem das candidatas.</summary>
    public static Entity? FindNearest(Entity actor, IReadOnlyList<Entity> candidates, float range)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(candidates);
        ValidateRange(range);
        Entity? nearest = null;
        double best = (double)range * range;
        for (int i = 0; i < candidates.Count; i++)
        {
            Entity candidate = candidates[i];
            ArgumentNullException.ThrowIfNull(candidate);
            if (!CanInteract(actor, candidate)) continue;
            double distance = DistanceSquared(actor, candidate);
            if (distance < best || (distance == best && (nearest is null || string.CompareOrdinal(candidate.Id, nearest.Id) < 0)))
            {
                nearest = candidate;
                best = distance;
            }
        }
        return nearest;
    }

    public static bool IsWithinRange(Entity actor, Entity candidate, float range)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(candidate);
        ValidateRange(range);
        return CanInteract(actor, candidate) && DistanceSquared(actor, candidate) <= (double)range * range;
    }

    private static bool CanInteract(Entity actor, Entity candidate) => actor.IsActive && !ReferenceEquals(actor, candidate)
        && ReferenceEquals(actor.Owner, candidate.Owner);

    private static double DistanceSquared(Entity left, Entity right)
    {
        double dx = Math.Max(0, Math.Max(left.Position.X - ((double)right.Position.X + right.Size.X),
            right.Position.X - ((double)left.Position.X + left.Size.X)));
        double dy = Math.Max(0, Math.Max(left.Position.Y - ((double)right.Position.Y + right.Size.Y),
            right.Position.Y - ((double)left.Position.Y + left.Size.Y)));
        return dx * dx + dy * dy;
    }

    private static void ValidateRange(float range)
    {
        if (!float.IsFinite(range) || range < 0) throw new ArgumentOutOfRangeException(nameof(range));
    }
}
