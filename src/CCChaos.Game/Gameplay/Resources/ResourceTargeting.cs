using Microsoft.Xna.Framework;

namespace CCChaos.Game.Resources;

/// <summary>
/// Resolve o recurso atingido pela ferramenta usando o tile travado e a direção travada.
/// O alcance frontal permanece um tile; a tolerância é somente perpendicular ao facing,
/// o que permite acertar a lateral de árvores e pedras sem encurtar a distância segura.
/// </summary>
internal static class ResourceTargeting
{
    /// <summary>
    /// Exige acerto exato primeiro. Quando ele falta, aceita um recurso na célula lateral
    /// (perpendicular ao facing) somente para a ferramenta correta do tipo.
    /// </summary>
    public static bool TryGet(ResourceSession session, string areaId, Point target, Point facing,
        string? toolItemId, out ResourceState? resource)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (session.TryGetAt(areaId, target.X, target.Y, out resource)) return true;

        if (string.IsNullOrWhiteSpace(toolItemId) || (facing.X == 0) == (facing.Y == 0))
            return false;
        if (facing.X is < -1 or > 1 || facing.Y is < -1 or > 1)
            return false;

        int offsetX = facing.X != 0 ? 0 : 1;
        int offsetY = facing.X != 0 ? 1 : 0;
        for (int sign = -1; sign <= 1; sign += 2)
        {
            int x = target.X + offsetX * sign;
            int y = target.Y + offsetY * sign;
            if (!session.TryGetAt(areaId, x, y, out ResourceState? candidate)
                || candidate is null
                || !string.Equals(candidate.Type.ToolItemId, toolItemId, StringComparison.Ordinal)) continue;
            resource = candidate;
            return true;
        }

        resource = null;
        return false;
    }
}
