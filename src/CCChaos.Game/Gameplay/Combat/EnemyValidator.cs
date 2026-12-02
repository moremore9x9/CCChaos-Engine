using CCChaos.Engine.Collision;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;

namespace CCChaos.Game.Combat;

/// <summary>Erro de autoria de inimigos compartilhado pelo runtime e por --validate-content.</summary>
internal readonly record struct EnemyContentError(string Name, string Message, string Requirement);

/// <summary>
/// Valida o catálogo contra os mapas reais. A hurtbox é a única área física do inimigo; o
/// retângulo visual pode ser maior, mas o spawn precisa caber em terreno livre e permanecer fora
/// de portais, props, NPCs, cama, boneco e do alcance inicial de detecção dos spawns do jogador.
/// </summary>
internal static class EnemyValidator
{
    public static IReadOnlyList<EnemyContentError> Validate(EnemyCatalog catalog,
        IReadOnlyList<MapAssets.Definition> maps, Vector2 playerSize, ItemCatalog? items = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(maps);
        var errors = new List<EnemyContentError>();
        var mapsById = new Dictionary<string, MapAssets.Definition>(StringComparer.Ordinal);
        foreach (MapAssets.Definition map in maps)
        {
            ArgumentNullException.ThrowIfNull(map);
            mapsById.TryAdd(map.Id, map);
        }

        foreach (EnemyDefinition type in catalog.Types)
        {
            if (type.RewardItemId != FarmingItemIds.Slime || type.RewardQuantity != 1
                || (items is not null && (!items.TryGet(type.RewardItemId, out ItemDefinition? item)
                    || item is not { Category: ItemCategory.Produce, MaxStack: 99, AtlasFrame: FarmingAtlas.SlimeFrame })))
                errors.Add(new EnemyContentError(type.Id, "Recompensa de gel inválida.",
                    "Declare 1 slime empilhável até 99 no frame 29."));
        }

        var spawnIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (EnemySpawnDefinition spawn in catalog.Spawns)
        {
            if (!spawnIds.Add(spawn.Id))
            {
                errors.Add(new EnemyContentError(spawn.Id, $"O ID de spawn '{spawn.Id}' está repetido.",
                    "ids de inimigos devem ser globalmente únicos."));
                continue;
            }

            if (!catalog.TryGetType(spawn.TypeId, out EnemyDefinition? type) || type is null)
            {
                errors.Add(new EnemyContentError(spawn.Id,
                    $"O spawn '{spawn.Id}' referencia o tipo inexistente '{spawn.TypeId}'.",
                    "typeId deve identificar um tipo de Data/enemies.json."));
                continue;
            }

            if (type.VisualSize != new Vector2(CombatAtlas.GelFrameSize, CombatAtlas.GelFrameSize))
            {
                errors.Add(new EnemyContentError(spawn.Id,
                    $"O tipo '{type.Id}' declara visual {type.VisualSize.X}x{type.VisualSize.Y}, mas o atlas fornece quadros {CombatAtlas.GelFrameSize}x{CombatAtlas.GelFrameSize}.",
                    "visualWidth/visualHeight devem coincidir com o quadro do atlas de combate."));
            }

            if (!mapsById.TryGetValue(spawn.AreaId, out MapAssets.Definition? map))
            {
                errors.Add(new EnemyContentError(spawn.Id,
                    $"O spawn '{spawn.Id}' referencia a área '{spawn.AreaId}', que não está carregada.",
                    "areaId deve identificar um mapa listado em settings.json."));
                continue;
            }

            if (map.Id != ArenaVisit.ArenaAreaId || map.SleepPoint is not null)
                errors.Add(new EnemyContentError(spawn.Id, "Área de expedição inválida.",
                    "Os géis da expedição pertencem à Arena e ela não contém cama."));

            var position = new Vector2(spawn.X, spawn.Y);
            var footprint = new Rectangle(spawn.X, spawn.Y, (int)type.FootprintSize.X,
                (int)type.FootprintSize.Y);
            if (footprint.Right > map.Map.PixelSize.X || footprint.Bottom > map.Map.PixelSize.Y)
            {
                errors.Add(new EnemyContentError(spawn.Id,
                    $"O spawn '{spawn.Id}' está fora dos limites da área '{spawn.AreaId}'.",
                    "x/y e footprint precisam caber no mapa."));
                continue;
            }

            if (TileCollision.IsBlocked(map.Map, position, type.FootprintSize))
            {
                errors.Add(new EnemyContentError(spawn.Id,
                    $"O spawn '{spawn.Id}' ocupa terreno sólido na área '{spawn.AreaId}'.",
                    "a hurtbox do inimigo deve começar em terreno transitável."));
            }

            foreach (MapAssets.Transition transition in map.Transitions)
            {
                if (!transition.Region.Intersects(position, type.FootprintSize)) continue;
                errors.Add(new EnemyContentError(spawn.Id,
                    $"O spawn '{spawn.Id}' sobrepõe o portal '{transition.Region.Name}'.",
                    "inimigos não podem bloquear ou nascer dentro de transições."));
            }

            foreach (MapAssets.PropPlacement prop in map.Props)
            {
                var propBounds = new Rectangle((int)prop.Position.X, (int)prop.Position.Y,
                    (int)prop.Definition.FootprintSize.X, (int)prop.Definition.FootprintSize.Y);
                if (!propBounds.Intersects(footprint)) continue;
                errors.Add(new EnemyContentError(spawn.Id,
                    $"O spawn '{spawn.Id}' sobrepõe o prop '{prop.Id}'.",
                    "inimigos não podem nascer dentro de props permanentes."));
            }

            foreach (MapAssets.NpcDefinition npc in map.Npcs)
            {
                if (!NpcPlacementProtection.IntersectsProtectedArea(npc, npc.Position, playerSize,
                        footprint)) continue;
                errors.Add(new EnemyContentError(spawn.Id,
                    $"O spawn '{spawn.Id}' invade a área protegida do NPC '{npc.Id}'.",
                    "inimigos não podem nascer no corredor de patrulha de NPCs."));
            }

            if (map.TrainingDummy is MapAssets.TrainingDummyPlacement dummy)
            {
                var dummyBounds = new Rectangle((int)dummy.Position.X, (int)dummy.Position.Y,
                    (int)dummy.Size.X, (int)dummy.Size.Y);
                if (dummyBounds.Intersects(footprint))
                {
                    errors.Add(new EnemyContentError(spawn.Id,
                        $"O spawn '{spawn.Id}' sobrepõe o boneco de treino.",
                        "inimigos não podem compartilhar a área do boneco."));
                }
            }

            if (map.SleepPoint is Vector2 sleep
                && footprint.Contains((int)sleep.X, (int)sleep.Y))
            {
                errors.Add(new EnemyContentError(spawn.Id,
                    $"O spawn '{spawn.Id}' ocupa o ponto de sono.",
                    "inimigos não podem nascer sobre a cama."));
            }

            foreach ((string spawnName, Vector2 playerSpawn) in map.Spawns)
            {
                var playerBounds = new Rectangle((int)playerSpawn.X, (int)playerSpawn.Y,
                    (int)playerSize.X, (int)playerSize.Y);
                if (playerBounds.Intersects(footprint))
                {
                    errors.Add(new EnemyContentError(spawn.Id,
                        $"O spawn '{spawn.Id}' sobrepõe o spawn do jogador '{spawnName}'.",
                        "inimigos precisam de espaço livre ao redor do ponto de entrada."));
                }

                var enemyCenter = position + type.FootprintSize * 0.5f;
                var playerCenter = playerSpawn + playerSize * 0.5f;
                float distance = MathF.Max(MathF.Abs(enemyCenter.X - playerCenter.X),
                    MathF.Abs(enemyCenter.Y - playerCenter.Y));
                if (distance <= type.DetectionDistance)
                {
                    errors.Add(new EnemyContentError(spawn.Id,
                        $"O spawn '{spawn.Id}' inicia a {distance:0.#} px do spawn '{spawnName}', dentro da detecção de {type.DetectionDistance:0.#} px.",
                        "a entrada da área precisa começar fora do alcance de detecção do inimigo."));
                }
            }
        }

        return errors;
    }
}
