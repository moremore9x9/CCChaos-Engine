using CCChaos.Engine.Maps;
using Microsoft.Xna.Framework;

namespace CCChaos.Game.Fishing;

internal readonly record struct FishingWaterTarget(
    string MapId, string RegionId, int TileX, int TileY, int Depth);

/// <summary>
/// Resolve qual região de pesca e qual profundidade correspondem a uma célula de água.
/// Usa a mesma análise de componentes/profundidade da Engine que a validação de conteúdo.
/// </summary>
internal sealed class FishingWaterResolver
{
    private readonly FishingCatalog _catalog;
    private readonly Dictionary<string, TileGridAnalysis> _waterByMap = new(StringComparer.Ordinal);
    private readonly Dictionary<string, TileMap> _mapsById = new(StringComparer.Ordinal);

    private FishingWaterResolver(FishingCatalog catalog)
    {
        _catalog = catalog;
    }

    public static FishingWaterResolver Create(FishingCatalog catalog,
        IEnumerable<(string MapId, TileMap Map)> maps)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(maps);
        var resolver = new FishingWaterResolver(catalog);
        foreach ((string mapId, TileMap map) in maps)
        {
            resolver._mapsById[mapId] = map;
            resolver._waterByMap[mapId] = TileGridQuery.Analyze(map.Width, map.Height,
                (x, y) => TerrainSemantics.GetCell(map, x, y).Id == "water");
        }
        return resolver;
    }

    public bool IsWater(string mapId, int tileX, int tileY)
    {
        if (!_mapsById.TryGetValue(mapId, out TileMap? map)) return false;
        if ((uint)tileX >= (uint)map.Width || (uint)tileY >= (uint)map.Height) return false;
        return TerrainSemantics.GetCell(map, tileX, tileY).Id == "water";
    }

    public int Depth(string mapId, int tileX, int tileY) =>
        _waterByMap.TryGetValue(mapId, out TileGridAnalysis? analysis) ? analysis.Depth(tileX, tileY) : 0;

    /// <summary>
    /// Valida colocação de covo usando a consulta genérica de grade da Engine: a célula precisa
    /// ser água rasa existente, dentro dos limites e livre dos bloqueadores fornecidos pelo Game
    /// (covos, objetos colocados, colisão). A acessibilidade é reforçada pelo alcance de uso.
    /// </summary>
    public bool CanPlaceCrabPot(string mapId, int tileX, int tileY, Func<int, int, bool>? blocked = null)
    {
        if (!_mapsById.TryGetValue(mapId, out TileMap? map)
            || !_waterByMap.TryGetValue(mapId, out TileGridAnalysis? analysis)) return false;
        return TileGridQuery.CanPlace(map.Width, map.Height, new Point(tileX, tileY), new Point(1, 1),
            allowed: (x, y) => TerrainSemantics.GetCell(map, x, y).Id == "water" && analysis.Depth(x, y) <= 1,
            blocked: blocked);
    }

    public bool TryResolve(string mapId, int tileX, int tileY, out FishingWaterTarget target)
    {
        target = default;
        if (!_mapsById.TryGetValue(mapId, out TileMap? map)
            || !_waterByMap.TryGetValue(mapId, out TileGridAnalysis? analysis)) return false;
        if ((uint)tileX >= (uint)map.Width || (uint)tileY >= (uint)map.Height) return false;
        if (TerrainSemantics.GetCell(map, tileX, tileY).Id != "water") return false;
        int component = analysis.RegionId(tileX, tileY);
        if (component <= 0) return false;
        string? regionId = ResolveRegion(mapId, component, analysis);
        if (regionId is null) return false;
        target = new FishingWaterTarget(mapId, regionId, tileX, tileY, analysis.Depth(tileX, tileY));
        return true;
    }

    private string? ResolveRegion(string mapId, int component, TileGridAnalysis analysis)
    {
        FishingRegionDefinition[] candidates = _catalog.Regions
            .Where(region => string.Equals(region.MapId, mapId, StringComparison.Ordinal)).ToArray();
        foreach (FishingRegionDefinition region in candidates)
        {
            if (analysis.RegionId(region.Anchor.X, region.Anchor.Y) == component)
                return region.Id;
        }
        int cells = analysis.Regions[component - 1].CellCount;
        foreach (FishingRegionDefinition region in candidates)
        {
            if (cells >= region.MinCells && cells <= region.MaxCells) return region.Id;
        }
        return null;
    }
}
