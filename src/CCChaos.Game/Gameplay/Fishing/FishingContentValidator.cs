using CCChaos.Engine.Maps;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;

namespace CCChaos.Game.Fishing;

internal sealed record FishingContentError(string Path, string Name, string Message, string Requirement);

/// <summary>
/// Validação cruzada do catálogo de pesca: referências de itens/categorias, oportunidades por
/// região e estação e ancoragem das regiões em componentes reais de água do Tiled.
/// </summary>
internal static class FishingContentValidator
{
    public static IReadOnlyList<FishingContentError> Validate(FishingCatalog catalog, ItemCatalog items)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(items);
        var errors = new List<FishingContentError>();
        const string path = FishingCatalog.ContentPath;

        foreach (FishingRodDefinition rod in catalog.Rods)
            RequireCategory(errors, path, items, rod.ItemId, ItemCategory.FishingRod, "vara de pesca");
        foreach (FishingBaitDefinition bait in catalog.Baits)
            RequireCategory(errors, path, items, bait.ItemId, ItemCategory.Bait, "isca");
        foreach (FishingTackleDefinition tackle in catalog.Tackles)
            RequireCategory(errors, path, items, tackle.ItemId, ItemCategory.FishingTackle, "acessório de pesca");
        RequireCategory(errors, path, items, catalog.CrabPot.ItemId, ItemCategory.CrabPot, "covo");
        RequireAtLeastOneRod(errors, path, catalog, items);
        if (catalog.Rods.Count > 0)
        {
            bool initial = catalog.Rods.Any(rod => !rod.AllowsBait && rod.TackleSlots == 0);
            bool intermediate = catalog.Rods.Any(rod => rod.AllowsBait && rod.TackleSlots == 0);
            bool advanced = catalog.Rods.Any(rod => rod.AllowsBait && rod.TackleSlots >= 1);
            if (!initial || !intermediate || !advanced)
            {
                errors.Add(new FishingContentError(path, "rods.tiers",
                    "O catálogo precisa de três patamares funcionais: inicial sem isca, intermediário com isca e avançado com isca e acessório.",
                    "cada patamar deve existir como item real e ser comprovável em dados."));
            }
        }
        bool hasCommonBait = catalog.Baits.Any(bait => bait.BoostSpecies.Length == 0 && bait.TreasureChanceBonus == 0);
        bool hasTargetedBait = catalog.Baits.Any(bait => bait.BoostSpecies.Length > 0 && bait.BoostWeightMultiplier > 1);
        bool hasSpecialBait = catalog.Baits.Any(bait => bait.TreasureChanceBonus > 0);
        if (catalog.Baits.Count > 0 && (!hasCommonBait || !hasTargetedBait || !hasSpecialBait))
        {
            errors.Add(new FishingContentError(path, "baits.kinds",
                "O catálogo precisa de isca comum, direcionada e especializada.",
                "cada tipo de isca deve declarar seu benefício em dados."));
        }

        foreach (FishingSpeciesDefinition entry in catalog.Species)
        {
            ItemCategory expected = entry.Kind switch
            {
                FishingSpeciesKind.Fish or FishingSpeciesKind.Special => ItemCategory.Fish,
                FishingSpeciesKind.Trash => ItemCategory.Trash,
                _ => ItemCategory.Algae,
            };
            RequireCategory(errors, path, items, entry.ItemId, expected, $"espécie {entry.Kind}");
        }

        foreach (FishingLootEntry loot in catalog.TreasureLoot)
            RequireCatchItem(errors, path, items, loot.ItemId, "tesouro");
        foreach (FishingLootEntry loot in catalog.CrabPot.Loot)
            RequireCatchItem(errors, path, items, loot.ItemId, "covo");

        foreach (FishingRegionDefinition region in catalog.Regions)
        {
            for (int season = 0; season < FishingCatalog.SeasonNames.Length; season++)
            {
                bool hasCatch = catalog.Species.Any(entry => entry.IsCatch
                    && entry.MatchesRegion(region.Id) && entry.MatchesSeason(season));
                if (!hasCatch)
                {
                    errors.Add(new FishingContentError(path, $"region.{region.Id}.season{season}",
                        $"A região '{region.Id}' não tem peixes disponíveis na estação {FishingCatalog.SeasonNames[season]}.",
                        "cada região e estação precisa oferecer ao menos uma espécie pescável."));
                }
            }
        }

        // Verifica que cada região tem pelo menos uma espécie exclusiva em relação às demais,
        // garantindo oportunidades próprias em vez de um catálogo idêntico em toda parte.
        foreach (FishingRegionDefinition region in catalog.Regions)
        {
            IReadOnlyList<FishingRegionDefinition> others = catalog.Regions.Where(other => other.Id != region.Id).ToArray();
            bool exclusive = catalog.Species.Any(entry => entry.IsCatch
                && entry.MatchesRegion(region.Id) && !others.Any(other => entry.MatchesRegion(other.Id)));
            if (catalog.Regions.Count > 1 && !exclusive)
            {
                errors.Add(new FishingContentError(path, $"region.{region.Id}.exclusive",
                    $"A região '{region.Id}' não possui nenhuma espécie exclusiva.",
                    "cada região deve oferecer oportunidades próprias."));
            }
        }
        return errors;
    }

    public static IReadOnlyList<FishingContentError> ValidateRegions(FishingCatalog catalog,
        IReadOnlyDictionary<string, TileMap> maps)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(maps);
        var errors = new List<FishingContentError>();
        const string path = FishingCatalog.ContentPath;
        foreach (IGrouping<string, FishingRegionDefinition> group in catalog.Regions.GroupBy(r => r.MapId))
        {
            if (!maps.TryGetValue(group.Key, out TileMap? map))
            {
                errors.Add(new FishingContentError(path, $"region.map.{group.Key}",
                    $"O mapa '{group.Key}' das regiões de pesca não existe.",
                    "cada região deve referenciar um mapa carregado em settings.json."));
                continue;
            }

            TileGridAnalysis water;
            try
            {
                water = TileGridQuery.Analyze(map.Width, map.Height,
                    (x, y) => TerrainSemantics.GetCell(map, x, y).Id == "water");
            }
            catch (InvalidDataException exception)
            {
                errors.Add(new FishingContentError(path, $"region.map.{group.Key}",
                    $"Não foi possível interpretar o terreno de '{group.Key}': {exception.Message}",
                    "o mapa deve declarar a camada de terreno com propriedades válidas."));
                continue;
            }
            if (water.Regions.Count == 0)
            {
                errors.Add(new FishingContentError(path, $"region.water.{group.Key}",
                    $"O mapa '{group.Key}' não possui células de água.",
                    "regiões de pesca precisam de água autorada no terreno."));
                continue;
            }

            var anchoredComponents = new Dictionary<int, string>();
            foreach (FishingRegionDefinition region in group)
            {
                if (region.Anchor.X >= map.Width || region.Anchor.Y >= map.Height)
                {
                    errors.Add(new FishingContentError(path, $"region.{region.Id}.anchor",
                        $"A âncora ({region.Anchor.X},{region.Anchor.Y}) está fora do mapa '{group.Key}'.",
                        "a âncora deve apontar para uma célula de água existente."));
                    continue;
                }
                if (TerrainSemantics.GetCell(map, region.Anchor.X, region.Anchor.Y).Id != "water")
                {
                    errors.Add(new FishingContentError(path, $"region.{region.Id}.anchor",
                        $"A âncora ({region.Anchor.X},{region.Anchor.Y}) não é água no mapa '{group.Key}'.",
                        "a âncora deve apontar para uma célula de água existente."));
                    continue;
                }
                int component = water.RegionId(region.Anchor.X, region.Anchor.Y);
                if (anchoredComponents.TryGetValue(component, out string? existing))
                {
                    errors.Add(new FishingContentError(path, $"region.{region.Id}.anchor",
                        $"A região '{region.Id}' compartilha o mesmo corpo de água que '{existing}'.",
                        "cada região deve ancorar um componente de água distinto."));
                    continue;
                }
                anchoredComponents.Add(component, region.Id);
                GridRegion gridRegion = water.Regions[component - 1];
                if (gridRegion.CellCount < region.MinCells || gridRegion.CellCount > region.MaxCells)
                {
                    errors.Add(new FishingContentError(path, $"region.{region.Id}.cells",
                        $"O corpo de água da região '{region.Id}' tem {gridRegion.CellCount} células, fora de {region.MinCells}..{region.MaxCells}.",
                        "minCells/maxCells devem abranger o componente ancorado."));
                }
            }

            foreach (GridRegion component in water.Regions)
            {
                if (anchoredComponents.ContainsKey(component.Id)) continue;
                FishingRegionDefinition[] matches = group
                    .Where(region => component.CellCount >= region.MinCells && component.CellCount <= region.MaxCells)
                    .ToArray();
                if (matches.Length == 0)
                {
                    errors.Add(new FishingContentError(path, $"region.water.{group.Key}",
                        $"O componente de água {component.Id} ({component.CellCount} células) não pertence a nenhuma região.",
                        "toda água pescável deve ser coberta por uma região."));
                }
                else if (matches.Length > 1)
                {
                    errors.Add(new FishingContentError(path, $"region.water.{group.Key}",
                        $"O componente de água {component.Id} é reivindicado por mais de uma região.",
                        "os intervalos minCells/maxCells das regiões não podem se sobrepor para o mesmo componente."));
                }
            }
        }
        return errors;
    }

    private static void RequireCategory(List<FishingContentError> errors, string path, ItemCatalog items,
        string itemId, ItemCategory expected, string role)
    {
        if (!items.TryGet(itemId, out ItemDefinition? item) || item is null)
        {
            errors.Add(new FishingContentError(path, $"item.{itemId}",
                $"O {role} referencia o item desconhecido '{itemId}'.",
                "todo item de pesca deve existir em items.json."));
            return;
        }
        if (item.Category != expected)
        {
            errors.Add(new FishingContentError(path, $"item.{itemId}.category",
                $"O item '{itemId}' usado como {role} tem categoria {item.Category}, esperada {expected}.",
                "as categorias de itens de pesca devem corresponder ao papel no catálogo."));
        }
    }

    private static void RequireCatchItem(List<FishingContentError> errors, string path, ItemCatalog items,
        string itemId, string role)
    {
        if (!items.TryGet(itemId, out ItemDefinition? item) || item is null)
        {
            errors.Add(new FishingContentError(path, $"item.{itemId}",
                $"O loot de {role} referencia o item desconhecido '{itemId}'.",
                "todo item de loot deve existir em items.json."));
            return;
        }
        if (!item.IsFishingCatch)
        {
            errors.Add(new FishingContentError(path, $"item.{itemId}.category",
                $"O item '{itemId}' no loot de {role} tem categoria {item.Category}, esperada Fish, Trash, Algae ou Treasure.",
                "o loot de pesca deve usar itens de captura."));
        }
    }

    private static void RequireAtLeastOneRod(List<FishingContentError> errors, string path,
        FishingCatalog catalog, ItemCatalog items)
    {
        if (catalog.Rods.Count == 0)
        {
            errors.Add(new FishingContentError(path, "rods",
                "O catálogo de pesca não declara nenhuma vara.",
                "deve existir ao menos uma vara utilizável."));
        }
        foreach (FishingRodDefinition rod in catalog.Rods)
            if (!items.TryGet(rod.ItemId, out ItemDefinition? item) || item is null)
            {
                errors.Add(new FishingContentError(path, $"rod.{rod.ItemId}",
                    $"A vara '{rod.ItemId}' não existe em items.json.",
                    "toda vara deve existir no catálogo de itens."));
            }
    }
}
