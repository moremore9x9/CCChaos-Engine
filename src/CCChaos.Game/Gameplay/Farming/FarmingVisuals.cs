namespace CCChaos.Game.Farming;

/// <summary>
/// Seleção pura dos frames do atlas para solo e cultivos. A cena usa estes resultados para
/// desenhar de forma determinística, sem conhecer detalhes de fases ou regrowth.
/// </summary>
internal static class FarmingVisuals
{
    public static int SoilFrame(FarmTileState tile)
    {
        ArgumentNullException.ThrowIfNull(tile);
        if (!tile.IsTilled) throw new ArgumentException("O solo precisa estar preparado.", nameof(tile));
        return tile.IsWatered ? FarmingAtlas.TilledWetFrame : FarmingAtlas.TilledDryFrame;
    }

    public static int CropFrame(CropState crop, CropCatalog crops)
    {
        ArgumentNullException.ThrowIfNull(crop);
        ArgumentNullException.ThrowIfNull(crops);
        CropDefinition definition = crops.Get(crop.CropId);
        if (crop.IsRegrowing)
        {
            return definition.RegrowAtlasFrame
                ?? throw new InvalidDataException($"O cultivo '{definition.Id}' não possui frame de regrowth.");
        }

        if (crop.Phase < 0 || crop.Phase >= definition.AtlasFrames.Count)
            throw new InvalidDataException($"A fase {crop.Phase} de '{definition.Id}' não possui frame visual.");
        return definition.AtlasFrames[crop.Phase];
    }
}
