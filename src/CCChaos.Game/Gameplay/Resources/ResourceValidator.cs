using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;

namespace CCChaos.Game.Resources;

/// <summary>Erro de autoria independente de apresentação; runtime e CLI o compartilham.</summary>
internal readonly record struct ResourceContentError(string Name, string Message, string Requirement);

/// <summary>
/// Valida o catálogo contra os mapas reais: área, camada visual, retângulo de células, footprint
/// não estático e ausência de conflito com spawns, portais, farmland, props e NPCs. É a mesma
/// regra usada por <c>--validate-content</c> e pela inicialização do jogo.
/// </summary>
internal static class ResourceValidator
{
    public static IReadOnlyList<ResourceContentError> Validate(ResourceCatalog catalog,
        IReadOnlyList<MapAssets.Definition> maps, FarmlandCatalog? farmland, Vector2 playerSize,
        ItemCatalog? items = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(maps);
        var errors = new List<ResourceContentError>();
        if (items is not null)
        {
            ValidateTools(catalog, items, errors);
            ValidateRewards(catalog, items, errors);
        }
        var mapsById = new Dictionary<string, MapAssets.Definition>(StringComparer.Ordinal);
        foreach (MapAssets.Definition map in maps)
        {
            ArgumentNullException.ThrowIfNull(map);
            mapsById.TryAdd(map.Id, map);
        }

        var cellOwners = new Dictionary<(string AreaId, int X, int Y), string>();
        var claimedLayers = new HashSet<(string AreaId, string LayerId)>();
        foreach (ResourceInstanceDefinition instance in catalog.Instances)
        {
            if (!mapsById.TryGetValue(instance.AreaId, out MapAssets.Definition? map))
            {
                errors.Add(new ResourceContentError(instance.Id,
                    $"O recurso '{instance.Id}' referencia a área '{instance.AreaId}', que não está carregada.",
                    "areaId deve identificar um mapa listado em settings.json."));
                continue;
            }

            if (!claimedLayers.Add((instance.AreaId, instance.Visual.LayerId)))
            {
                errors.Add(new ResourceContentError(instance.Id,
                    $"A camada visual '{instance.Visual.LayerId}' é usada por mais de um recurso na área '{instance.AreaId}'.",
                    "cada recurso deve ter exatamente uma camada visual própria."));
            }
            ValidateVisual(errors, map, instance);
            ValidateFootprint(errors, map, instance, cellOwners, farmland, playerSize);
        }

        return errors;
    }

    private static void ValidateTools(ResourceCatalog catalog, ItemCatalog items,
        List<ResourceContentError> errors)
    {
        foreach (ResourceTypeDefinition type in catalog.Types)
        {
            if (!items.TryGet(type.ToolItemId, out ItemDefinition? item) || item is null)
            {
                errors.Add(new ResourceContentError(type.Id,
                    $"O tipo de recurso '{type.Id}' referencia a ferramenta inexistente '{type.ToolItemId}'.",
                    "toolItemId deve identificar um item de Data/items.json."));
                continue;
            }

            if (!item.IsTool)
            {
                errors.Add(new ResourceContentError(type.Id,
                    $"O item '{type.ToolItemId}' do tipo de recurso '{type.Id}' não é uma ferramenta.",
                    "toolItemId deve apontar para um item da categoria tool."));
            }
        }
    }

    private static void ValidateRewards(ResourceCatalog catalog, ItemCatalog items,
        List<ResourceContentError> errors)
    {
        foreach (ResourceTypeDefinition type in catalog.Types)
        {
            ValidateReward(type, type.IntactReward, "intactReward", items, errors);
            if (type.HasStump)
            {
                ValidateReward(type, type.StumpReward, "stumpReward", items, errors);
            }
            else if (type.StumpReward is not null)
            {
                errors.Add(new ResourceContentError(type.Id,
                    $"O tipo de recurso '{type.Id}' não tem toco, mas declara stumpReward.",
                    "stumpReward só pode existir em tipos com stumpHits maior que zero."));
            }
        }
    }

    private static void ValidateReward(ResourceTypeDefinition type, ResourceRewardDefinition? reward,
        string propertyName, ItemCatalog items, List<ResourceContentError> errors)
    {
        if (reward is null)
        {
            errors.Add(new ResourceContentError(type.Id,
                $"O tipo de recurso '{type.Id}' não declara {propertyName}.",
                "cada transição concluída precisa de uma recompensa autorada."));
            return;
        }

        if (reward.Quantity < 1)
        {
            errors.Add(new ResourceContentError(type.Id,
                $"A recompensa {propertyName} do tipo '{type.Id}' deve ter quantidade positiva.",
                "recompensas não podem ser zero ou negativas."));
        }

        if (!items.TryGet(reward.ItemId, out ItemDefinition? item) || item is null)
        {
            errors.Add(new ResourceContentError(type.Id,
                $"O tipo de recurso '{type.Id}' referencia o item de recompensa inexistente '{reward.ItemId}'.",
                $"{propertyName}.itemId deve identificar um item de Data/items.json."));
            return;
        }

        if (item.IsTool || item.MaxStack <= 1)
        {
            errors.Add(new ResourceContentError(type.Id,
                $"O item '{reward.ItemId}' da recompensa {propertyName} do tipo '{type.Id}' não é empilhável.",
                "recompensas devem apontar para um item empilhável, nunca para uma ferramenta."));
        }
    }

    private static void ValidateVisual(List<ResourceContentError> errors, MapAssets.Definition map,
        ResourceInstanceDefinition instance)
    {
        string expectedId = $"depth:{instance.Visual.LayerId}";
        MapAssets.DepthElement? element = null;
        foreach (MapAssets.DepthElement candidate in map.DepthElements)
            if (string.Equals(candidate.Id, expectedId, StringComparison.Ordinal))
            {
                element = candidate;
                break;
            }
        if (element is null)
        {
            errors.Add(new ResourceContentError(instance.Id,
                $"O recurso '{instance.Id}' referencia a camada visual '{instance.Visual.LayerId}', que não existe como depthMode=feet na área '{instance.AreaId}'.",
                "visual.layerId deve identificar uma camada de profundidade visível do mapa."));
            return;
        }

        int tileSize = map.Map.TileSize.X;
        Rectangle expected = instance.Visual.ToPixelBounds(tileSize);
        if (element.VisualBounds != expected)
        {
            errors.Add(new ResourceContentError(instance.Id,
                $"O recurso '{instance.Id}' declara bounds visuais {expected}, mas a camada '{instance.Visual.LayerId}' ocupa {element.VisualBounds}.",
                "visual.tileX/tileY/width/height devem coincidir com o retângulo da camada."));
            return;
        }

        int expectedCells = instance.Visual.Width * instance.Visual.Height;
        if (element.Cells.Count != expectedCells)
        {
            errors.Add(new ResourceContentError(instance.Id,
                $"A camada '{instance.Visual.LayerId}' contém {element.Cells.Count} células para um retângulo de {expectedCells}.",
                "a camada visual deve preencher completamente o retângulo autorado."));
        }
    }

    private static void ValidateFootprint(List<ResourceContentError> errors, MapAssets.Definition map,
        ResourceInstanceDefinition instance, Dictionary<(string AreaId, int X, int Y), string> cellOwners,
        FarmlandCatalog? farmland, Vector2 playerSize)
    {
        int tileSize = map.Map.TileSize.X;
        foreach (ResourceCell cell in instance.BlockingCells)
        {
            if (!instance.Visual.Contains(cell.X, cell.Y))
            {
                errors.Add(new ResourceContentError(instance.Id,
                    $"A célula de bloqueio ({cell.X}, {cell.Y}) do recurso '{instance.Id}' está fora do visual autorado.",
                    "blockingCells deve permanecer dentro de visual.tileX/tileY/width/height."));
                continue;
            }

            var key = (instance.AreaId, cell.X, cell.Y);
            if (cellOwners.TryGetValue(key, out string? owner))
            {
                errors.Add(new ResourceContentError(instance.Id,
                    $"O recurso '{instance.Id}' compartilha a célula ({cell.X}, {cell.Y}) com '{owner}'.",
                    "footprints de recursos devem ser disjuntos."));
            }
            else
            {
                cellOwners.Add(key, instance.Id);
            }

            if (map.Map.IsSolid(cell.X, cell.Y))
            {
                errors.Add(new ResourceContentError(instance.Id,
                    $"O recurso '{instance.Id}' declara bloqueio na célula estática ({cell.X}, {cell.Y}) da área '{instance.AreaId}'.",
                    "a célula convertida deve ser removida de Obstacles; a colisão inicial vem da sessão de recursos."));
            }

            var tileBounds = new Rectangle(cell.X * tileSize, cell.Y * tileSize, tileSize, tileSize);
            if (farmland?.FindRegion(instance.AreaId, cell.X, cell.Y) is not null)
            {
                errors.Add(new ResourceContentError(instance.Id,
                    $"O recurso '{instance.Id}' ocupa farmland na célula ({cell.X}, {cell.Y}) da área '{instance.AreaId}'.",
                    "recursos não podem bloquear regiões de cultivo."));
            }

            foreach (MapAssets.PropPlacement prop in map.Props)
            {
                var propBounds = new Rectangle((int)prop.Position.X, (int)prop.Position.Y,
                    (int)prop.Definition.FootprintSize.X, (int)prop.Definition.FootprintSize.Y);
                if (!tileBounds.Intersects(propBounds)) continue;
                errors.Add(new ResourceContentError(instance.Id,
                    $"O recurso '{instance.Id}' sobrepõe o prop autorado '{prop.Id}' em ({cell.X}, {cell.Y}).",
                    "recursos não podem compartilhar células com props permanentes."));
            }

            foreach (MapAssets.Transition transition in map.Transitions)
            {
                if (!transition.Region.Intersects(new Vector2(tileBounds.X, tileBounds.Y),
                        new Vector2(tileBounds.Width, tileBounds.Height))) continue;
                errors.Add(new ResourceContentError(instance.Id,
                    $"O recurso '{instance.Id}' sobrepõe o portal '{transition.Region.Name}' em ({cell.X}, {cell.Y}).",
                    "recursos não podem bloquear portais autorados."));
            }

            foreach ((string spawnName, Vector2 spawn) in map.Spawns)
            {
                var spawnBounds = new Rectangle((int)spawn.X, (int)spawn.Y, (int)playerSize.X, (int)playerSize.Y);
                if (!tileBounds.Intersects(spawnBounds)) continue;
                errors.Add(new ResourceContentError(instance.Id,
                    $"O recurso '{instance.Id}' sobrepõe o spawn '{spawnName}' em ({cell.X}, {cell.Y}).",
                    "recursos não podem bloquear spawns autorados."));
            }

            foreach (MapAssets.NpcDefinition npc in map.Npcs)
            {
                if (!NpcPlacementProtection.IntersectsProtectedArea(npc, npc.Position, playerSize, tileBounds))
                    continue;
                errors.Add(new ResourceContentError(instance.Id,
                    $"O recurso '{instance.Id}' invade a área protegida do NPC '{npc.Id}' em ({cell.X}, {cell.Y}).",
                    "recursos não podem bloquear a AABB ou o corredor de patrulha de um NPC."));
            }
        }
    }
}
