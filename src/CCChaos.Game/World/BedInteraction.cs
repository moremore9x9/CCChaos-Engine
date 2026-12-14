using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>
/// Regra contextual da cama existente. Usa o ID estável do prop e sua footprint como foco;
/// quando o mapa não declara a cama, conserva o ponto de sono autoral como compatibilidade.
/// </summary>
internal static class BedInteraction
{
    public const string FarmhouseBedId = "bed.farmhouse";

    public static MapAssets.PropPlacement? FindBed(MapAssets.Definition area)
    {
        ArgumentNullException.ThrowIfNull(area);
        for (int i = 0; i < area.Props.Count; i++)
            if (string.Equals(area.Props[i].Id, FarmhouseBedId, StringComparison.Ordinal))
                return area.Props[i];
        return null;
    }

    public static bool CanInteract(MapAssets.Definition area, Vector2 playerCenter, Vector2 playerSize,
        int tileSize, float interactionRange, Func<Vector2, Vector2, bool> hasLineOfSight)
    {
        ArgumentNullException.ThrowIfNull(area);
        return CanInteract(FindBed(area), area.SleepPoint, playerCenter, playerSize, tileSize,
            interactionRange, hasLineOfSight);
    }

    /// <summary>Núcleo testável; a cama tem prioridade e o ponto de sono é o fallback legado.</summary>
    internal static bool CanInteract(MapAssets.PropPlacement? bed, Vector2? sleepPoint, Vector2 playerCenter,
        Vector2 playerSize, int tileSize, float interactionRange, Func<Vector2, Vector2, bool> hasLineOfSight)
    {
        ArgumentNullException.ThrowIfNull(hasLineOfSight);
        if (tileSize <= 0 || !float.IsFinite(interactionRange) || interactionRange <= 0) return false;

        if (bed is not null)
        {
            var bedBounds = new Rectangle((int)MathF.Round(bed.Position.X), (int)MathF.Round(bed.Position.Y),
                (int)MathF.Round(bed.Definition.FootprintSize.X), (int)MathF.Round(bed.Definition.FootprintSize.Y));
            var playerBounds = new Rectangle((int)MathF.Round(playerCenter.X - playerSize.X * 0.5f),
                (int)MathF.Round(playerCenter.Y - playerSize.Y * 0.5f),
                (int)MathF.Round(playerSize.X), (int)MathF.Round(playerSize.Y));
            Rectangle reach = bedBounds;
            int margin = (int)MathF.Ceiling(interactionRange);
            reach.Inflate(margin, margin);
            if (!reach.Intersects(playerBounds)) return false;
            return hasLineOfSight(playerCenter, ExteriorSightPoint(bedBounds, playerCenter));
        }

        if (sleepPoint is not Vector2 sleep) return false;
        Vector2 sleepCenter = sleep + new Vector2(tileSize * 0.5f);
        return Vector2.DistanceSquared(playerCenter, sleepCenter) <= interactionRange * interactionRange;
    }

    /// <summary>
    /// A cama é sólida; mirar o centro faria a linha de visão terminar dentro da própria
    /// footprint e falhar sempre. Usa um ponto 1 px fora da borda mais próxima do jogador,
    /// preservando a checagem de paredes entre ele e a cama.
    /// </summary>
    private static Vector2 ExteriorSightPoint(Rectangle bounds, Vector2 from)
    {
        float y = Math.Clamp(from.Y, bounds.Top, bounds.Bottom - 1);
        float x = Math.Clamp(from.X, bounds.Left, bounds.Right - 1);
        if (from.X < bounds.Left) return new Vector2(bounds.Left - 1, y);
        if (from.X >= bounds.Right) return new Vector2(bounds.Right, y);
        if (from.Y < bounds.Top) return new Vector2(x, bounds.Top - 1);
        if (from.Y >= bounds.Bottom) return new Vector2(x, bounds.Bottom);
        // Jogador dentro da footprint não deveria ocorrer com colisão ativa; mantém um ponto
        // externo determinístico para não mirar uma célula sólida.
        return new Vector2(bounds.Left - 1, y);
    }
}
