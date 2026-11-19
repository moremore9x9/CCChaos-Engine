using CCChaos.Engine.Maps;
using CCChaos.Engine.Navigation;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>Rota direta para outra área: portal de saída, tile de portal e spawn de chegada.</summary>
internal readonly record struct NpcTravelRoute(
    MapAssets.Transition Transition,
    Point PortalTile,
    Vector2 SpawnPosition)
{
    public string TargetAreaId => Transition.TargetMap;
}

/// <summary>
/// Resolve uma viagem direta entre áreas autoradas usando os portais existentes e a BFS da Engine.
/// Não mantém mapa de navegação próprio e não inventa rotas indiretas entre áreas.
/// </summary>
internal static class NpcTravelPlanner
{
    public static bool TryFindRoute(MapAssets.Definition from, string targetAreaId, Point fromTile,
        IReadOnlyDictionary<string, MapAssets.Definition> areas, out NpcTravelRoute route)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentException.ThrowIfNullOrWhiteSpace(targetAreaId);
        ArgumentNullException.ThrowIfNull(areas);
        route = default;
        if (!areas.ContainsKey(targetAreaId)) return false;

        int tileWidth = from.Map.TileSize.X;
        int tileHeight = from.Map.TileSize.Y;
        bool found = false;
        int bestDistance = int.MaxValue;
        foreach (MapAssets.Transition transition in from.Transitions)
        {
            if (!string.Equals(transition.TargetMap, targetAreaId, StringComparison.Ordinal)) continue;
            MapObject region = transition.Region;
            int left = (int)(region.Position.X / tileWidth);
            int top = (int)(region.Position.Y / tileHeight);
            int right = (int)((region.Position.X + region.Size.X) / tileWidth);
            int bottom = (int)((region.Position.Y + region.Size.Y) / tileHeight);
            for (int row = top; row < bottom; row++)
            {
                for (int column = left; column < right; column++)
                {
                    if (from.Map.IsSolid(column, row)) continue;
                    GridPathResult path = GridPathfinder.FindPath(from.Map, fromTile, new Point(column, row));
                    if (path.Status is not GridPathStatus.Found and not GridPathStatus.AlreadyAtDestination)
                        continue;
                    if (!areas[targetAreaId].Spawns.TryGetValue(transition.TargetSpawn, out Vector2 spawn))
                        continue;
                    int distance = path.Status == GridPathStatus.AlreadyAtDestination ? 0 : path.Waypoints.Length;
                    if (distance >= bestDistance) continue;
                    bestDistance = distance;
                    route = new NpcTravelRoute(transition, new Point(column, row), spawn);
                    found = true;
                }
            }
        }
        return found;
    }
}
