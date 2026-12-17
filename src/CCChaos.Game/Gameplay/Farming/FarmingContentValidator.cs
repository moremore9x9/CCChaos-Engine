namespace CCChaos.Game.Farming;

internal readonly record struct FarmingContentError(string Path, string? Name, string Message, string Requirement);

/// <summary>
/// Valida referências entre itens, cultivos e farmland sem depender de mapas ou gráficos.
/// A ligação das regiões com os mapas é feita pelo ContentValidator.
/// </summary>
internal static class FarmingContentValidator
{
    private const string ItemsPath = "Content/Data/items.json";
    private const string CropsPath = "Content/Data/crops.json";

    public static IReadOnlyList<FarmingContentError> Validate(ItemCatalog items, CropCatalog crops,
        FarmlandCatalog farmland)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(crops);
        ArgumentNullException.ThrowIfNull(farmland);

        var errors = new List<FarmingContentError>();
        ValidateRequiredItems(items, errors);
        ValidateCropReferences(items, crops, errors);
        ValidateAtlasAssignments(items, crops, errors);
        ValidateStartingInventory(items, errors);
        return errors;
    }

    private static void ValidateRequiredItems(ItemCatalog items, List<FarmingContentError> errors)
    {
        RequireItem(items, FarmingItemIds.Hoe, ItemCategory.Tool, expectedCropId: null, errors);
        RequireItem(items, FarmingItemIds.WateringCan, ItemCategory.Tool, expectedCropId: null, errors);
        RequireItem(items, FarmingItemIds.Axe, ItemCategory.Tool, expectedCropId: null, errors);
        RequireItem(items, FarmingItemIds.Pickaxe, ItemCategory.Tool, expectedCropId: null, errors);
        RequireItem(items, FarmingItemIds.CropASeed, ItemCategory.Seed, FarmingCropIds.CropA, errors);
        RequireItem(items, FarmingItemIds.CropBSeed, ItemCategory.Seed, FarmingCropIds.CropB, errors);
    }

    private static void RequireItem(ItemCatalog items, string id, ItemCategory category, string? expectedCropId,
        List<FarmingContentError> errors)
    {
        if (!items.TryGet(id, out ItemDefinition? item) || item is null)
        {
            errors.Add(new FarmingContentError(ItemsPath, "items",
                $"O item obrigatório '{id}' não está definido.", "o inventário inicial e o plantio exigem esse item."));
            return;
        }
        if (item.Category != category)
            errors.Add(new FarmingContentError(ItemsPath, "items",
                $"O item '{id}' deve ter categoria {category}.", "as ferramentas e sementes têm papéis distintos."));
        if (item.CropId != expectedCropId)
            errors.Add(new FarmingContentError(ItemsPath, "items",
                $"O item '{id}' deve referenciar cropId '{expectedCropId ?? "null"}'.",
                "a semente precisa apontar para o cultivo correspondente."));
    }

    private static void ValidateCropReferences(ItemCatalog items, CropCatalog crops, List<FarmingContentError> errors)
    {
        for (int index = 0; index < crops.Crops.Count; index++)
        {
            CropDefinition crop = crops.Crops[index];
            string location = $"crops[{index}]";
            if (!items.TryGet(crop.SeedItemId, out ItemDefinition? seed) || seed is null)
            {
                errors.Add(new FarmingContentError(CropsPath, $"{location}.seedItemId",
                    $"O cultivo '{crop.Id}' referencia a semente inexistente '{crop.SeedItemId}'.",
                    "seedItemId deve existir em Data/items.json."));
            }
            else
            {
                if (seed.Category != ItemCategory.Seed)
                    errors.Add(new FarmingContentError(CropsPath, $"{location}.seedItemId",
                        $"O item '{seed.Id}' do cultivo '{crop.Id}' não é uma semente.",
                        "seedItemId deve apontar para um item da categoria seed."));
                if (seed.CropId != crop.Id)
                    errors.Add(new FarmingContentError(CropsPath, $"{location}.seedItemId",
                        $"A semente '{seed.Id}' aponta para '{seed.CropId}', não para '{crop.Id}'.",
                        "item.cropId e crop.seedItemId devem concordar."));
            }

            if (!items.TryGet(crop.ProduceItemId, out ItemDefinition? produce) || produce is null)
            {
                errors.Add(new FarmingContentError(CropsPath, $"{location}.produceItemId",
                    $"O cultivo '{crop.Id}' referencia o produto inexistente '{crop.ProduceItemId}'.",
                    "produceItemId deve existir em Data/items.json."));
            }
            else if (produce.Category != ItemCategory.Produce)
            {
                errors.Add(new FarmingContentError(CropsPath, $"{location}.produceItemId",
                    $"O item '{produce.Id}' do cultivo '{crop.Id}' não é um produto.",
                    "produceItemId deve apontar para um item da categoria produce."));
            }
        }

        for (int index = 0; index < items.Items.Count; index++)
        {
            ItemDefinition item = items.Items[index];
            if (item.CropId is null) continue;
            if (!crops.TryGet(item.CropId, out _))
                errors.Add(new FarmingContentError(ItemsPath, $"items[{index}].cropId",
                    $"O item '{item.Id}' referencia o cultivo inexistente '{item.CropId}'.",
                    "cropId deve existir em Data/crops.json."));
        }
    }

    private static void ValidateAtlasAssignments(ItemCatalog items, CropCatalog crops,
        List<FarmingContentError> errors)
    {
        var owners = new Dictionary<int, string>();
        for (int index = 0; index < items.Items.Count; index++)
        {
            ItemDefinition item = items.Items[index];
            if (item.AtlasFrame >= 0 && !owners.TryAdd(item.AtlasFrame, $"item '{item.Id}'"))
                errors.Add(new FarmingContentError(ItemsPath, $"items[{index}].atlasFrame",
                    $"O frame {item.AtlasFrame} do item '{item.Id}' já pertence a {owners[item.AtlasFrame]}.",
                    "cada frame do atlas deve ter um único uso autorado."));
        }

        for (int index = 0; index < crops.Crops.Count; index++)
        {
            CropDefinition crop = crops.Crops[index];
            for (int phase = 0; phase < crop.AtlasFrames.Count; phase++)
            {
                int frame = crop.AtlasFrames[phase];
                if (!owners.TryAdd(frame, $"cultivo '{crop.Id}', fase {phase}"))
                    errors.Add(new FarmingContentError(CropsPath, $"crops[{index}].atlasFrames[{phase}]",
                        $"O frame {frame} do cultivo '{crop.Id}' já pertence a {owners[frame]}.",
                        "cada frame do atlas deve ter um único uso autorado."));
            }
            if (crop.RegrowAtlasFrame is int regrowFrame
                && !owners.TryAdd(regrowFrame, $"cultivo '{crop.Id}', regrowth"))
            {
                errors.Add(new FarmingContentError(CropsPath, $"crops[{index}].regrowAtlasFrame",
                    $"O frame {regrowFrame} do regrowth de '{crop.Id}' já pertence a {owners[regrowFrame]}.",
                    "cada frame do atlas deve ter um único uso autorado."));
            }
        }
    }

    private static void ValidateStartingInventory(ItemCatalog items, List<FarmingContentError> errors)
    {
        if (items.TryGet(FarmingItemIds.StarterSword, out ItemDefinition? starter)
            && starter is { IsWeapon: false })
        {
            errors.Add(new FarmingContentError(ItemsPath, FarmingItemIds.StarterSword,
                "O item inicial 'starterSword' deve pertencer à categoria weapon.",
                "a arma inicial deve ser validada como arma, não como ferramenta agrícola."));
        }

        string[] required =
        [
            FarmingItemIds.Hoe,
            FarmingItemIds.WateringCan,
            FarmingItemIds.Axe,
            FarmingItemIds.Pickaxe,
            FarmingItemIds.CropASeed,
            FarmingItemIds.CropBSeed,
            FarmingItemIds.StarterSword,
        ];
        foreach (string id in required)
            if (!items.TryGet(id, out _)) return;

        try
        {
            _ = Inventory.CreateStarting(items);
        }
        catch (InvalidDataException exception)
        {
            errors.Add(new FarmingContentError(ItemsPath, "startingInventory", exception.Message,
                "os stacks iniciais devem caber nos 12 slots e respeitar maxStack."));
        }
    }
}
