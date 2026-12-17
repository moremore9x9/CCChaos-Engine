using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>
/// Resolve portais marcados com <c>requiresInteraction</c> sem contato automático.
/// O jogador precisa estar sobre o retângulo do portal ou mirar um tile que o sobreponha.
/// </summary>
internal static class TransitionInteraction
{
    public static MapAssets.Transition? Find(MapAssets.Definition area, Vector2 playerPosition,
        Vector2 playerSize, Point? actionTile = null)
    {
        ArgumentNullException.ThrowIfNull(area);
        for (int i = 0; i < area.Transitions.Count; i++)
        {
            MapAssets.Transition transition = area.Transitions[i];
            if (!transition.RequiresInteraction) continue;
            if (transition.Region.Intersects(playerPosition, playerSize)) return transition;
            if (actionTile is not Point tile) continue;
            Point tileSize = area.Map.TileSize;
            var tilePosition = new Vector2(tile.X * tileSize.X, tile.Y * tileSize.Y);
            if (transition.Region.Intersects(tilePosition, new Vector2(tileSize.X, tileSize.Y)))
                return transition;
        }
        return null;
    }
}
