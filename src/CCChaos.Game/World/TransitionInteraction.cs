using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>
/// Resolve portas/portais de entrada marcados com <c>requiresInteraction</c> sem contato
/// automático. O jogador precisa estar sobre o retângulo do portal ou mirar um tile que o
/// sobreponha. Saídas internas de construções não usam esta via: sem a flag, disparam por
/// contato no <c>DemoScene.Update</c>.
/// </summary>
internal static class TransitionInteraction
{
    /// <summary>Portais de contato disparam ao pisar na região; os interativos ficam só com <see cref="Find"/>.</summary>
    public static bool TriggersOnContact(MapAssets.Transition transition, Vector2 playerPosition,
        Vector2 playerSize) =>
        !transition.RequiresInteraction && transition.Region.Intersects(playerPosition, playerSize);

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
