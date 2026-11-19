using CCChaos.Engine.Navigation;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>Erro de agenda independente de apresentação; o runtime e a validação de conteúdo o compartilham.</summary>
internal readonly record struct NpcScheduleError(string Name, string Message, string Requirement);

/// <summary>
/// Valida as referências de agenda contra os mapas autorados: NPC existente, horário já validado
/// pelo parser, área, alvo livre e rota BFS. É a mesma regra usada por <c>--validate-content</c>.
/// </summary>
internal static class NpcScheduleValidator
{
    public static IReadOnlyList<NpcScheduleError> Validate(NpcScheduleCatalog catalog,
        IReadOnlyList<MapAssets.Definition> maps, FarmlandCatalog? farmland)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(maps);
        var errors = new List<NpcScheduleError>();
        var areas = new Dictionary<string, MapAssets.Definition>(StringComparer.Ordinal);
        var npcs = new Dictionary<string, (MapAssets.Definition Area, MapAssets.NpcDefinition Npc)>(StringComparer.Ordinal);

        foreach (MapAssets.Definition area in maps)
        {
            if (!areas.TryAdd(area.Id, area)) continue;
            foreach (MapAssets.NpcDefinition npc in area.Npcs)
            {
                if (!npcs.TryAdd(npc.Id, (area, npc)))
                    errors.Add(Error($"{npc.Id}.entityId", $"O NPC '{npc.Id}' aparece em mais de um mapa.",
                        "cada NPC lógico deve ter uma única definição autorada."));
            }
        }

        foreach (NpcScheduleDefinition definition in catalog.Definitions)
        {
            if (!npcs.TryGetValue(definition.NpcId, out (MapAssets.Definition Area, MapAssets.NpcDefinition Npc) owner))
            {
                errors.Add(Error($"{definition.NpcId}.npcId",
                    $"A agenda referencia o NPC '{definition.NpcId}', que não existe nos mapas.",
                    "npcId deve identificar um NPC autorado em um mapa listado."));
                continue;
            }

            ValidateDay(definition, definition.Default, owner.Area, owner.Npc, areas, farmland, errors);
            foreach (NpcScheduleDay variant in definition.Variants)
                ValidateDay(definition, variant, owner.Area, owner.Npc, areas, farmland, errors);
        }

        // Ausência de agenda não é erro: o ator mantém a patrulha autorada e continua no roster.
        return errors;
    }

    private static void ValidateDay(NpcScheduleDefinition definition, NpcScheduleDay day,
        MapAssets.Definition homeArea, MapAssets.NpcDefinition homeNpc,
        IReadOnlyDictionary<string, MapAssets.Definition> areas, FarmlandCatalog? farmland,
        List<NpcScheduleError> errors)
    {
        string context = $"{definition.NpcId}.{day.Key}";
        NpcScheduleEntry? previous = null;
        for (int index = 0; index < day.Entries.Count; index++)
        {
            NpcScheduleEntry entry = day.Entries[index];
            string name = $"{context}[{index}]";
            MapAssets.Definition? area = areas.TryGetValue(entry.AreaId, out MapAssets.Definition? resolved)
                ? resolved : null;
            if (area is null)
            {
                errors.Add(Error($"{name}.areaId",
                    $"A área '{entry.AreaId}' da agenda não existe entre os mapas carregados.",
                    "areaId deve identificar um mapa listado em settings.json."));
                previous = null;
                continue;
            }

            ValidateTarget(name, area, homeNpc, entry, farmland, errors);
            if (index == 0)
            {
                if (entry.Commitment != NpcCommitment.Stay)
                    errors.Add(Error($"{name}.commitment",
                        $"A primeira entrada de '{definition.NpcId}' deve ser stay.",
                        "o NPC precisa de uma presença inicial estável às 06:00."));
                if (!string.Equals(entry.AreaId, homeArea.Id, StringComparison.Ordinal))
                    errors.Add(Error($"{name}.areaId",
                        $"A primeira entrada de '{definition.NpcId}' deve ocorrer na área autorada '{homeArea.Id}'.",
                        "a agenda começa na área em que o NPC foi definido."));
                else if (!HasPath(homeArea, ToTile(homeNpc.Position, homeArea.Map.TileSize), entry.Tile))
                    errors.Add(Error($"{name}.tile",
                        $"Não existe rota BFS do ponto autorado do NPC '{homeNpc.Id}' até ({entry.Tile.X}, {entry.Tile.Y}).",
                        "o alvo inicial deve ser alcançável a partir da posição autorada."));
                previous = entry;
                continue;
            }

            if (previous is null)
            {
                previous = entry;
                continue;
            }

            bool sameArea = string.Equals(previous.AreaId, entry.AreaId, StringComparison.Ordinal);
            if (sameArea)
            {
                if (entry.Commitment == NpcCommitment.Travel)
                    errors.Add(Error($"{name}.commitment",
                        $"A entrada travel de '{definition.NpcId}' precisa mudar de área.",
                        "travel representa a travessia entre áreas por um portal."));
                if (entry.Commitment == NpcCommitment.Visit && entry.Tile == previous.Tile)
                    errors.Add(Error($"{name}.tile",
                        $"A entrada visit de '{definition.NpcId}' deve mover o NPC para outro tile.",
                        "visit representa um deslocamento dentro da mesma área."));
                if (areas.TryGetValue(previous.AreaId, out MapAssets.Definition? previousArea)
                    && HasPath(previousArea, previous.Tile, entry.Tile))
                {
                    // Rota intra-área válida.
                }
                else
                {
                    errors.Add(Error($"{name}.tile",
                        $"Não existe rota BFS de ({previous.Tile.X}, {previous.Tile.Y}) até ({entry.Tile.X}, {entry.Tile.Y}) em '{entry.AreaId}'.",
                        "toda partida deve alcançar o alvo pela colisão estática autorada."));
                }
            }
            else
            {
                if (entry.Commitment != NpcCommitment.Travel)
                    errors.Add(Error($"{name}.commitment",
                        $"A mudança de área de '{definition.NpcId}' exige commitment travel.",
                        "deslocamentos entre áreas devem ser declarados como travel."));
                if (!areas.TryGetValue(previous.AreaId, out MapAssets.Definition? previousArea))
                {
                    previous = entry;
                    continue;
                }
                if (!NpcTravelPlanner.TryFindRoute(previousArea, entry.AreaId, previous.Tile, areas,
                        out NpcTravelRoute route))
                {
                    errors.Add(Error($"{name}.areaId",
                        $"Não existe portal direto de '{previous.AreaId}' para '{entry.AreaId}' alcançável a partir de ({previous.Tile.X}, {previous.Tile.Y}).",
                        "travel deve usar um portal autorado com rota BFS livre."));
                }
                else
                {
                    Point spawnTile = ToTile(route.SpawnPosition, area.Map.TileSize);
                    if (!HasPath(area, spawnTile, entry.Tile))
                        errors.Add(Error($"{name}.tile",
                            $"O alvo ({entry.Tile.X}, {entry.Tile.Y}) não é alcançável a partir do spawn '{route.Transition.TargetSpawn}' de '{entry.AreaId}'.",
                            "a chegada deve continuar por BFS a partir do spawn do portal."));
                }
            }
            previous = entry;
        }
    }

    private static void ValidateTarget(string name, MapAssets.Definition area, MapAssets.NpcDefinition homeNpc,
        NpcScheduleEntry entry, FarmlandCatalog? farmland, List<NpcScheduleError> errors)
    {
        Point tile = entry.Tile;
        if (tile.X >= area.Map.Width || tile.Y >= area.Map.Height)
        {
            errors.Add(Error($"{name}.tile",
                $"O alvo ({tile.X}, {tile.Y}) está fora do mapa '{area.Id}'.",
                "todo alvo de agenda deve estar dentro dos limites do mapa."));
            return;
        }

        if (area.Map.IsSolid(tile.X, tile.Y))
        {
            errors.Add(Error($"{name}.tile",
                $"O alvo ({tile.X}, {tile.Y}) é sólido no mapa '{area.Id}'.",
                "o alvo da agenda deve estar livre na colisão estática."));
        }
        if (area.FindPropAt(tile) is MapAssets.PropPlacement prop)
        {
            errors.Add(Error($"{name}.tile",
                $"O alvo ({tile.X}, {tile.Y}) ocupa o prop autorado '{prop.Id}'.",
                "props autorados são obstáculos e não podem ser alvo de agenda."));
        }

        var bounds = new Rectangle(tile.X * area.Map.TileSize.X, tile.Y * area.Map.TileSize.Y,
            area.Map.TileSize.X, area.Map.TileSize.Y);
        foreach (MapAssets.Transition transition in area.Transitions)
        {
            if (!transition.Region.Intersects(new Vector2(bounds.X, bounds.Y),
                    new Vector2(bounds.Width, bounds.Height))) continue;
            errors.Add(Error($"{name}.tile",
                $"O alvo ({tile.X}, {tile.Y}) sobrepõe o portal '{transition.Region.Name}'.",
                "o portal continua sendo um gatilho de contato e não um ponto de permanência."));
            break;
        }

        foreach ((string spawnName, Vector2 spawn) in area.Spawns)
        {
            var spawnBounds = new Rectangle((int)spawn.X, (int)spawn.Y, area.Map.TileSize.X, area.Map.TileSize.Y);
            if (!bounds.Intersects(spawnBounds)) continue;
            errors.Add(Error($"{name}.tile",
                $"O alvo ({tile.X}, {tile.Y}) sobrepõe o spawn '{spawnName}'.",
                "spawns de jogador e de despertar permanecem reservados."));
            break;
        }

        if (area.SleepPoint is Vector2 sleep)
        {
            var sleepBounds = new Rectangle((int)sleep.X, (int)sleep.Y, area.Map.TileSize.X, area.Map.TileSize.Y);
            if (bounds.Intersects(sleepBounds))
                errors.Add(Error($"{name}.tile",
                    $"O alvo ({tile.X}, {tile.Y}) sobrepõe o ponto de sono.",
                    "o ponto de sono permanece reservado ao jogador."));
        }

        if (farmland?.FindRegion(area.Id, tile.X, tile.Y) is FarmRegionDefinition region)
            errors.Add(Error($"{name}.tile",
                $"O alvo ({tile.X}, {tile.Y}) ocupa o farmland '{region.Id}'.",
                "a agenda não pode reservar solo cultivável."));

        foreach (MapAssets.NpcDefinition other in area.Npcs)
        {
            if (string.Equals(other.Id, homeNpc.Id, StringComparison.Ordinal)) continue;
            if (!NpcPlacementProtection.IntersectsProtectedArea(other, other.Position,
                    new Vector2(area.Map.TileSize.X, area.Map.TileSize.Y), bounds)) continue;
            errors.Add(Error($"{name}.tile",
                $"O alvo ({tile.X}, {tile.Y}) invade a área protegida do NPC '{other.Id}'.",
                "a agenda não pode sobrepor a posição ou o corredor de patrulha de outro NPC."));
            break;
        }
    }

    private static bool HasPath(MapAssets.Definition area, Point from, Point to)
    {
        GridPathResult result = GridPathfinder.FindPath(area.Map, from, to);
        return result.Status is GridPathStatus.Found or GridPathStatus.AlreadyAtDestination;
    }

    private static Point ToTile(Vector2 position, Point tileSize) => new(
        (int)MathF.Floor(position.X / tileSize.X),
        (int)MathF.Floor(position.Y / tileSize.Y));

    private static NpcScheduleError Error(string name, string message, string requirement) =>
        new(name, message, requirement);
}
