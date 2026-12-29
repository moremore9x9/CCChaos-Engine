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

    /// <summary>
    /// Lançamento na direção encarada: atravessa a água contígua ao alcance da vara e
    /// devolve a célula mais distante, como uma conjuração de força máxima no Stardew.
    /// </summary>
    public bool TryResolveFacingCast(string mapId, int originX, int originY,
        int facingX, int facingY, int reach, out FishingWaterTarget target)
    {
        target = default;
        if (reach <= 0 || Math.Abs(facingX) + Math.Abs(facingY) != 1) return false;
        bool found = false;
        for (int step = 1; step <= reach; step++)
        {
            int x = originX + facingX * step;
            int y = originY + facingY * step;
            if (!TryResolve(mapId, x, y, out FishingWaterTarget candidate))
            {
                if (found) break;
                continue;
            }
            target = candidate;
            found = true;
        }
        return found;
    }

    /// <summary>
    /// Lançamento mirado no cursor: preserva o tile apontado como fallback, mas projeta o
    /// lançamento nos eixos cardinais indicados pelo clique até a água mais distante dentro
    /// do alcance, como um lançamento de força máxima em vez de parar na margem rasa.
    /// </summary>
    public bool TryResolveAimedCast(string mapId, int originX, int originY,
        int targetX, int targetY, int reach, out FishingWaterTarget target)
    {
        target = default;
        int dx = targetX - originX;
        int dy = targetY - originY;
        if (reach <= 0 || (dx == 0 && dy == 0)
            || Math.Abs(dx) > reach || Math.Abs(dy) > reach
            || !TryResolve(mapId, targetX, targetY, out FishingWaterTarget clicked))
            return false;
        int horizontal = dx == 0 ? 0 : Math.Sign(dx);
        int vertical = dy == 0 ? 0 : Math.Sign(dy);
        bool horizontalFirst = Math.Abs(dx) >= Math.Abs(dy);
        bool found = false;
        FishingWaterTarget best = default;
        for (int pass = 0; pass < 2; pass++)
        {
            bool useHorizontal = pass == 0 ? horizontalFirst : !horizontalFirst;
            int facingX = useHorizontal ? horizontal : 0;
            int facingY = useHorizontal ? 0 : vertical;
            if ((facingX == 0 && facingY == 0)
                || !TryResolveFacingCast(mapId, originX, originY, facingX, facingY, reach,
                    out FishingWaterTarget cast))
                continue;
            if (!found || cast.Depth > best.Depth)
            {
                best = cast;
                found = true;
            }
        }
        if (found)
        {
            target = best;
            return true;
        }
        target = clicked;
        return true;
    }

    /// <summary>
    /// Define o eixo cardinal do lançamento carregado: preserva a projeção do clique quando o
    /// cursor aponta água válida e cai para a direção encarada quando não há alvo utilizável.
    /// </summary>
    public bool TryResolveCastDirection(string mapId, int originX, int originY,
        int facingX, int facingY, int? aimX, int? aimY, int reach, out Point direction)
    {
        direction = default;
        if (reach <= 0) return false;
        if (aimX is int targetX && aimY is int targetY
            && TryResolveAimedCast(mapId, originX, originY, targetX, targetY, reach,
                out FishingWaterTarget projected))
        {
            int dx = projected.TileX - originX;
            int dy = projected.TileY - originY;
            if (Math.Abs(dx) >= Math.Abs(dy) && dx != 0)
            {
                direction = new Point(Math.Sign(dx), 0);
                return true;
            }
            if (dy != 0)
            {
                direction = new Point(0, Math.Sign(dy));
                return true;
            }
        }
        if (Math.Abs(facingX) + Math.Abs(facingY) != 1) return false;
        direction = new Point(facingX, facingY);
        return true;
    }

    /// <summary>
    /// Resolve a célula exata onde uma boia lançada com a força carregada cai: a força define
    /// a fração do alcance da vara (mínimo de 2 tiles); exige água pescável na célula final.
    /// </summary>
    public bool TryResolvePowerCast(string mapId, int originX, int originY,
        int directionX, int directionY, double power, int reach, out FishingWaterTarget target)
    {
        target = default;
        if (reach <= 0 || Math.Abs(directionX) + Math.Abs(directionY) != 1) return false;
        int distance = FishingCastRules.ResolveDistanceTiles(power, reach);
        if (distance <= 0) return false;
        return TryResolve(mapId, originX + directionX * distance, originY + directionY * distance,
            out target);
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
