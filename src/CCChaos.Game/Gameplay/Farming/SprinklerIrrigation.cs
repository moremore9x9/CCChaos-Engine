using CCChaos.Engine.World;

namespace CCChaos.Game.Farming;

/// <summary>
/// Aplica a irrigação da manhã seguinte usando os aspersores já colocados no
/// <see cref="WorldState"/>. A operação é idempotente e não cria umidade em tile não arado,
/// não rega o próprio aspersor e ignora coordenadas fora das regiões farmáveis.
/// </summary>
internal static class SprinklerIrrigation
{
    public static int Apply(FarmingState state, CropCatalog crops, FarmlandCatalog farmland, WorldState world)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(crops);
        ArgumentNullException.ThrowIfNull(farmland);
        ArgumentNullException.ThrowIfNull(world);

        int watered = 0;
        foreach (KeyValuePair<string, AreaWorldState> area in world.Areas)
        foreach (PlacedObjectState placed in area.Value.Enumerate())
        {
            if (!SprinklerCatalog.TryGet(placed.DefinitionId, out SprinklerDefinition? sprinkler)
                || sprinkler is null) continue;
            IReadOnlyList<Microsoft.Xna.Framework.Point> coverage =
                SprinklerCatalog.Coverage(sprinkler, new Microsoft.Xna.Framework.Point(placed.TileX, placed.TileY));
            for (int i = 0; i < coverage.Count; i++)
            {
                Microsoft.Xna.Framework.Point tile = coverage[i];
                if (tile.X < 0 || tile.Y < 0) continue;
                FarmTileState current = state.GetTile(area.Key, tile.X, tile.Y);
                if (!current.IsTilled || current.IsWatered) continue;
                state.SetTile(area.Key, tile.X, tile.Y, current.Water(), crops, farmland);
                watered++;
            }
        }
        return watered;
    }
}
