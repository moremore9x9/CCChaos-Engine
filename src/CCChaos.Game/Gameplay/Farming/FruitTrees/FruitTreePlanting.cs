using CCChaos.Game.Farming.Greenhouse;
using Microsoft.Xna.Framework;

namespace CCChaos.Game.Farming.FruitTrees;

/// <summary>
/// Regras Game-owned de elegibilidade do plantio de árvore frutífera no mapa ativo. A
/// colisão do jogador não faz parte do 3x3: o jogador pode plantar o tile à sua frente,
/// como em Stardew. O domínio de pegada/ocupação continua em FruitTreeCollection.
/// </summary>
internal static class FruitTreePlanting
{
    public static bool IsSiteEligible(FarmingSession farming, string areaId, Point tile,
        bool greenhouse, GreenhouseState greenhouseState)
    {
        ArgumentNullException.ThrowIfNull(farming);
        ArgumentNullException.ThrowIfNull(greenhouseState);
        if (farming.State.GetTile(areaId, tile.X, tile.Y).IsTilled) return false;
        if (!greenhouse) return true;

        int originX = 4;
        int originY = 3;
        foreach (FarmRegionDefinition region in farming.Farmland.Regions)
        {
            if (!string.Equals(region.AreaId, GreenhouseDefinition.AreaId, StringComparison.Ordinal)) continue;
            originX = region.TileX;
            originY = region.TileY;
            break;
        }
        return GreenhouseRules.CanPlantFruitTree(greenhouseState, tile.X - originX, tile.Y - originY);
    }

    /// <summary>
    /// Tenta plantar consumindo exatamente uma muda quando o site é válido. A coleção só é
    /// mutada depois de validar inventário, solo não arado, slot da estufa, limites e 3x3.
    /// </summary>
    public static bool TryPlant(FarmingSession farming, FruitTreeCollection collection,
        FruitTreeDefinition definition, string areaId, Point tile, bool greenhouse,
        GreenhouseState greenhouseState, Func<int, int, bool> isBlocked)
    {
        ArgumentNullException.ThrowIfNull(farming);
        ArgumentNullException.ThrowIfNull(collection);
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(isBlocked);
        if (farming.Inventory.Count(definition.SaplingItemId) < 1) return false;
        if (!IsSiteEligible(farming, areaId, tile, greenhouse, greenhouseState)) return false;
        FruitTreePlantResult planted = collection.Plant(definition, CropQuality.Normal, areaId,
            tile.X, tile.Y, farming.LastProcessedDay, isBlocked, allowEdgeOverhang: greenhouse);
        if (!planted.Succeeded) return false;
        farming.Inventory.Remove(definition.SaplingItemId, 1, farming.Items);
        return true;
    }
}
