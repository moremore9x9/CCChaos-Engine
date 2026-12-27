using CCChaos.Game.Farming;

namespace CCChaos.Game.Economy;

/// <summary>Categoria estável e localizada usada somente pelo resumo de remessas.</summary>
internal sealed record ShippingCategoryDefinition(string Id, TitleKey LabelKey, int IconFrame, int Order);

/// <summary>
/// Taxonomia do domínio do jogo para o resumo noturno. A ordem é determinística e somente
/// categorias com linhas reais aparecem; itens desconhecidos caem em "other".
/// </summary>
internal static class ShippingCategoryCatalog
{
    public const string Crops = "crops";
    public const string Seeds = "seeds";
    public const string Fertilizers = "fertilizers";
    public const string Sprinklers = "sprinklers";
    public const string Saplings = "saplings";
    public const string Materials = "materials";
    public const string Other = "other";

    private static readonly ShippingCategoryDefinition[] Definitions =
    [
        new(Crops, TitleKey.ShippingCategoryCrops, 0, 0),
        new(Seeds, TitleKey.ShippingCategorySeeds, 1, 1),
        new(Fertilizers, TitleKey.ShippingCategoryFertilizers, 2, 2),
        new(Sprinklers, TitleKey.ShippingCategorySprinklers, 3, 3),
        new(Saplings, TitleKey.ShippingCategorySaplings, 4, 4),
        new(Materials, TitleKey.ShippingCategoryMaterials, 5, 5),
        new(Other, TitleKey.ShippingCategoryOther, 6, 6),
    ];

    private static readonly Dictionary<string, ShippingCategoryDefinition> ById =
        Definitions.ToDictionary(definition => definition.Id, StringComparer.Ordinal);

    public static IReadOnlyList<ShippingCategoryDefinition> Ordered => Definitions;

    public static bool TryGet(string? id, out ShippingCategoryDefinition? definition)
    {
        if (id is not null && ById.TryGetValue(id, out ShippingCategoryDefinition? found))
        {
            definition = found;
            return true;
        }
        definition = null;
        return false;
    }

    public static bool IsKnown(string? id) => id is not null && ById.ContainsKey(id);

    public static ShippingCategoryDefinition Resolve(string? id) =>
        TryGet(id, out ShippingCategoryDefinition? definition) ? definition! : ById[Other];

    /// <summary>
    /// Classificação usada no momento da liquidação e apenas como fallback para saves legados.
    /// Recursos (madeira, pedra, gosma) não são culturas apesar de usarem ItemCategory.Produce.
    /// </summary>
    public static ShippingCategoryDefinition Classify(ItemDefinition? item)
    {
        if (item is null) return ById[Other];
        if (item.Id is "wood" or "stone" or "slime" or "sap") return ById[Materials];
        if (item.Category == ItemCategory.Forage) return ById[Other];
        return item.Category switch
        {
            ItemCategory.Produce => ById[Crops],
            ItemCategory.Seed => ById[Seeds],
            ItemCategory.Fertilizer => ById[Fertilizers],
            ItemCategory.Sprinkler => ById[Sprinklers],
            ItemCategory.Sapling => ById[Saplings],
            _ => ById[Other],
        };
    }
}
