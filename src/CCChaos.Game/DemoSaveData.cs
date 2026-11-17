using CCChaos.Engine.Collision;
using CCChaos.Engine.Entities;
using CCChaos.Engine.Simulation;
using CCChaos.Engine.World;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

// O slot captura a área ativa e o estado persistente das áreas modificadas.
internal sealed record DemoSaveData
{
    public const long SimulationRateNumerator = 600;
    public const long SimulationRateDenominator = 7;

    public required string AreaId { get; init; }
    public required EntityState Player { get; init; }
    public required DemoNpc.State[] Npcs { get; init; }
    public required DemoAudioSettings Audio { get; init; }
    public AreaSaveData[]? Areas { get; init; } = [];
    public SimulationClockState WorldTime { get; init; } =
        new(0, 0, SimulationRateNumerator, SimulationRateDenominator);

    /// <summary>Estado de farming embutido; saves anteriores ao 17B não possuem este campo.</summary>
    public FarmingStateSaveData? Farming { get; init; }

    public int Validate(MapAssets[] maps, Vector2 playerSize, PropAssets propAssets, SimulationClock clock,
        FarmlandCatalog? farmland = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(AreaId);
        ArgumentNullException.ThrowIfNull(Player);
        ArgumentNullException.ThrowIfNull(Npcs);
        ArgumentNullException.ThrowIfNull(Audio);
        ArgumentNullException.ThrowIfNull(propAssets);
        ArgumentNullException.ThrowIfNull(clock);
        ValidateTemporalState(clock);
        Audio.Validate();
        int index = Array.FindIndex(maps, map => map.Id == AreaId);
        if (index < 0) throw new InvalidDataException($"Área salva não existe: '{AreaId}'.");
        MapAssets area = maps[index];
        var playerPosition = new Vector2(Player.X, Player.Y);
        if (Player.Id != "player" || TileCollision.IsBlocked(area.Map, playerPosition, playerSize))
            throw new InvalidDataException("Identidade/posição do jogador salvo inválida.");
        foreach (MapAssets.Transition transition in area.Transitions)
            if (transition.Region.Intersects(playerPosition, playerSize)) throw new InvalidDataException("Jogador salvo sobre um portal.");
        if (Npcs.Length != area.Npcs.Count) throw new InvalidDataException("O save não corresponde ao conjunto de NPCs da área.");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (DemoNpc.State state in Npcs)
        {
            ArgumentNullException.ThrowIfNull(state);
            ArgumentNullException.ThrowIfNull(state.Entity);
            if (!ids.Add(state.Entity.Id) || !area.Npcs.Any(npc => npc.Id == state.Entity.Id)
                || state.InteractionCount < 0
                || TileCollision.IsBlocked(area.Map, new Vector2(state.Entity.X, state.Entity.Y), playerSize))
                throw new InvalidDataException("Estado de NPC salvo inválido, desconhecido ou repetido.");
        }

        if (Areas is not null)
        {
            var areaIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (AreaSaveData areaSave in Areas)
            {
                ArgumentNullException.ThrowIfNull(areaSave);
                ArgumentException.ThrowIfNullOrWhiteSpace(areaSave.AreaId);
                if (!areaIds.Add(areaSave.AreaId))
                    throw new InvalidDataException($"Área duplicada no save: '{areaSave.AreaId}'.");

                MapAssets? targetMap = Array.Find(maps, m => m.Id == areaSave.AreaId);
                if (targetMap is null)
                    throw new InvalidDataException($"Área com objetos salvos não existe: '{areaSave.AreaId}'.");

                if (areaSave.PlacedObjects is null)
                    throw new InvalidDataException($"Coleção de objetos nula na área '{areaSave.AreaId}'.");

                var objectIds = new HashSet<string>(StringComparer.Ordinal);
                var occupiedPositions = new HashSet<Point>();

                foreach (PlacedObjectState obj in areaSave.PlacedObjects)
                {
                    ArgumentNullException.ThrowIfNull(obj);
                    ArgumentException.ThrowIfNullOrWhiteSpace(obj.Id);
                    ArgumentException.ThrowIfNullOrWhiteSpace(obj.DefinitionId);
                    if (!objectIds.Add(obj.Id))
                        throw new InvalidDataException($"ID de objeto colocado repetido no save: '{obj.Id}'.");

                    PropAssets.PropDefinition def = propAssets.Get(obj.DefinitionId);
                    int tilesX = (int)(def.FootprintSize.X / targetMap.Map.TileSize.X);
                    int tilesY = (int)(def.FootprintSize.Y / targetMap.Map.TileSize.Y);

                    if (obj.TileX < 0 || obj.TileY < 0 || obj.TileX + tilesX > targetMap.Map.Width || obj.TileY + tilesY > targetMap.Map.Height)
                        throw new InvalidDataException($"Objeto '{obj.Id}' fora dos limites do mapa '{areaSave.AreaId}'.");

                    for (int y = obj.TileY; y < obj.TileY + tilesY; y++)
                    {
                        for (int x = obj.TileX; x < obj.TileX + tilesX; x++)
                        {
                            var pt = new Point(x, y);
                            if (!occupiedPositions.Add(pt))
                                throw new InvalidDataException($"Sobreposição de objetos salvos na célula ({x}, {y}) do mapa '{areaSave.AreaId}'.");

                            if (targetMap.Map.IsSolid(x, y))
                                throw new InvalidDataException($"Objeto salvo '{obj.Id}' sobrepõe terreno sólido no mapa '{areaSave.AreaId}'.");
                            if (farmland?.FindRegion(areaSave.AreaId, x, y) is not null)
                                throw new InvalidDataException($"Objeto salvo '{obj.Id}' ocupa farmland na célula ({x}, {y}) da área '{areaSave.AreaId}'.");
                        }
                    }

                    if (areaSave.AreaId == AreaId)
                    {
                        var objPixelRect = new Rectangle(obj.TileX * targetMap.Map.TileSize.X, obj.TileY * targetMap.Map.TileSize.Y,
                            (int)def.FootprintSize.X, (int)def.FootprintSize.Y);
                        var playerPixelRect = new Rectangle((int)Player.X, (int)Player.Y, (int)playerSize.X, (int)playerSize.Y);
                        if (objPixelRect.Intersects(playerPixelRect))
                            throw new InvalidDataException($"Objeto salvo '{obj.Id}' sobrepõe a posição salva do jogador.");
                    }
                }
            }
        }

        return index;
    }

    internal void ValidateTemporalState(SimulationClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        clock.ValidateState(WorldTime);
        if (Areas is null) return;

        foreach (AreaSaveData areaSave in Areas)
        {
            ArgumentNullException.ThrowIfNull(areaSave);
            if (areaSave.LastProcessedWorldTicks < 0 || areaSave.LastProcessedWorldTicks > WorldTime.WorldTicks)
                throw new InvalidDataException($"Progresso temporal inválido na área '{areaSave.AreaId}'.");
        }
    }

    internal WorldState CreateWorldState()
    {
        var restored = new WorldState();
        if (Areas is null) return restored;

        foreach (AreaSaveData areaData in Areas)
        {
            ArgumentNullException.ThrowIfNull(areaData);
            restored.GetOrCreate(areaData.AreaId)
                .Restore(areaData.PlacedObjects, areaData.LastProcessedWorldTicks);
        }

        return restored;
    }

    internal (SimulationClock Clock, WorldState World) CreateRestoredState(SimulationClock clockTemplate)
    {
        ValidateTemporalState(clockTemplate);
        var restoredClock = new SimulationClock(clockTemplate.RateNumerator, clockTemplate.RateDenominator);
        restoredClock.RestoreState(WorldTime);
        return (restoredClock, CreateWorldState());
    }
}

internal sealed record AreaSaveData
{
    public required string AreaId { get; init; }
    public required PlacedObjectState[] PlacedObjects { get; init; }
    public long LastProcessedWorldTicks { get; init; }
}
