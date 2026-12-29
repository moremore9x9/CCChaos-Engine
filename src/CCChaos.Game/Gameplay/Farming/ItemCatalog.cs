using System.Text.Json;
using System.Text.Json.Serialization;
using CCChaos.Game.Combat;
using CCChaos.Game.Fishing;
using CCChaos.Game.Foraging;

namespace CCChaos.Game.Farming;

internal enum ItemCategory
{
    Tool,
    Seed,
    Produce,
    Weapon,
    Fertilizer,
    Sprinkler,
    Sapling,
    Fish,
    Trash,
    Algae,
    Treasure,
    Bait,
    FishingTackle,
    FishingRod,
    CrabPot,
    Forage,
    Backpack,
}

/// <summary>Definição imutável de um item autorado; não contém textura nem estado de inventário.</summary>
internal sealed record ItemDefinition(
    string Id,
    string DisplayName,
    ItemCategory Category,
    int MaxStack,
    int AtlasFrame,
    string? CropId,
    WeaponDefinition? Weapon = null,
    int? IconFrame = null,
    string? IconTextureAsset = null)
{
    public bool IsTool => Category == ItemCategory.Tool;
    public bool IsWeapon => Category == ItemCategory.Weapon;
    public bool IsFishingCatch => Category is ItemCategory.Fish or ItemCategory.Trash
        or ItemCategory.Algae or ItemCategory.Treasure;
    public bool AllowsQuality => Category is ItemCategory.Produce or ItemCategory.Fish;
    public bool IsArtless => AtlasFrame < 0 && IconFrame is null;
    public bool IsBackpack => Category == ItemCategory.Backpack;
    public bool UsesSingleSlot => IsTool || IsWeapon || Category == ItemCategory.FishingRod;
}

/// <summary>
/// Catálogo de itens lido de Data/items.json. Os IDs são estáveis e as referências de
/// cultivo são validadas em conjunto com o catálogo de cultivos.
/// </summary>
internal sealed class ItemCatalog
{
    public const int MaximumItems = 256;
    public const int MaximumStack = 999;
    public const int MaximumDisplayNameLength = 80;

    private readonly Dictionary<string, ItemDefinition> _byId;
    private readonly IReadOnlyList<ItemDefinition> _items;

    public string TextureAsset { get; }
    public string? IconTextureAsset { get; }
    public IReadOnlyList<ItemDefinition> Items => _items;

    private ItemCatalog(string textureAsset, string? iconTextureAsset, ItemDefinition[] items)
    {
        TextureAsset = textureAsset;
        IconTextureAsset = iconTextureAsset;
        _items = Array.AsReadOnly(items);
        _byId = new Dictionary<string, ItemDefinition>(StringComparer.Ordinal);
        foreach (ItemDefinition item in items) _byId.Add(item.Id, item);
    }

    public ItemDefinition Get(string id) => _byId.TryGetValue(id, out ItemDefinition? item) ? item
        : throw new InvalidDataException($"Item não definido: '{id}'.");

    public bool TryGet(string id, out ItemDefinition? item) => _byId.TryGetValue(id, out item);

    internal static ItemCatalog ReadDocument(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        };
        options.Converters.Add(new JsonStringEnumConverter<ItemCategory>(JsonNamingPolicy.CamelCase,
            allowIntegerValues: false));
        ItemDocument document = JsonSerializer.Deserialize<ItemDocument>(stream, options)
            ?? throw new JsonException("O catálogo de itens está vazio.");
        if (string.IsNullOrWhiteSpace(document.TextureAsset) || document.TextureAsset.Length > 128)
            throw new JsonException("textureAsset deve identificar o atlas de farming.");
        if (document.IconTextureAsset is { } globalIconTextureAsset
            && (string.IsNullOrWhiteSpace(globalIconTextureAsset) || globalIconTextureAsset.Length > 128))
            throw new JsonException("iconTextureAsset deve identificar um atlas de ícones válido.");
        ArgumentNullException.ThrowIfNull(document.Items);
        if (document.Items.Length is 0 or > MaximumItems)
            throw new JsonException($"O catálogo deve conter entre 1 e {MaximumItems} itens.");

        var items = new ItemDefinition[document.Items.Length];
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (int index = 0; index < document.Items.Length; index++)
        {
            ItemEntry entry = document.Items[index] ?? throw new JsonException($"Item nulo no índice {index}.");
            string location = $"items[{index}]";
            if (!FarmingIdentifier.IsValid(entry.Id))
                throw new JsonException($"{location}: id inválido ou repetido: '{entry.Id}'.");
            if (!ids.Add(entry.Id!))
                throw new JsonException($"ID de item repetido: '{entry.Id}'.");
            if (string.IsNullOrWhiteSpace(entry.DisplayName) || entry.DisplayName.Length > MaximumDisplayNameLength)
                throw new JsonException($"O item '{entry.Id}' precisa de displayName não vazio e com no máximo {MaximumDisplayNameLength} caracteres.");
            if (entry.MaxStack is < 1 or > MaximumStack)
                throw new JsonException($"O item '{entry.Id}' deve ter maxStack entre 1 e {MaximumStack}.");
            bool fishingItem = entry.Category is ItemCategory.Fish or ItemCategory.Trash
                or ItemCategory.Algae or ItemCategory.Treasure or ItemCategory.Bait
                or ItemCategory.FishingTackle or ItemCategory.FishingRod or ItemCategory.CrabPot;
            if (fishingItem)
            {
                // Itens de pesca usam o atlas próprio de ícones; atlasFrame -1 continua
                // aceito para frames de pesca que não vêm do atlas principal de farming.
                if (entry.AtlasFrame != -1 && !FarmingAtlas.IsValidFrame(entry.AtlasFrame))
                    throw new JsonException($"O item '{entry.Id}' deve usar atlasFrame -1 ou um frame válido.");
            }
            else if (entry.Category is ItemCategory.Produce or ItemCategory.Fertilizer
                or ItemCategory.Sprinkler or ItemCategory.Sapling or ItemCategory.Forage
                or ItemCategory.Backpack)
            {
                // Itens com ícone próprio usam atlasFrame -1 e um iconFrame do atlas de
                // ícones; outro frame continua sujeito ao atlas principal de farming.
                if (entry.AtlasFrame != -1 && !FarmingAtlas.IsValidFrame(entry.AtlasFrame))
                    throw new JsonException($"O item '{entry.Id}' deve usar atlasFrame -1 ou um frame válido.");
            }
            else if (!FarmingAtlas.IsValidFrame(entry.AtlasFrame))
            {
                throw new JsonException($"O item '{entry.Id}' referencia um atlasFrame fora de 0..{FarmingAtlas.FrameCount - 1}.");
            }

            string? itemIconTextureAsset = entry.IconTextureAsset;
            if (itemIconTextureAsset is not null
                && (string.IsNullOrWhiteSpace(itemIconTextureAsset) || itemIconTextureAsset.Length > 128))
                throw new JsonException($"O item '{entry.Id}' declara iconTextureAsset inválido.");
            if (itemIconTextureAsset is not null
                && itemIconTextureAsset != FishingIconAtlas.TextureAsset
                && itemIconTextureAsset != ForagingIconAtlas.TextureAsset
                && itemIconTextureAsset != BackpackIconAtlas.TextureAsset
                && itemIconTextureAsset != document.IconTextureAsset)
                throw new JsonException(
                    $"O item '{entry.Id}' declara um iconTextureAsset desconhecido.");
            string? iconTextureAsset = itemIconTextureAsset ?? document.IconTextureAsset;
            bool usesFishingIcons = iconTextureAsset == FishingIconAtlas.TextureAsset;
            bool usesForagingIcons = iconTextureAsset == ForagingIconAtlas.TextureAsset;
            bool usesBackpackIcons = iconTextureAsset == BackpackIconAtlas.TextureAsset;
            if (usesFishingIcons && !fishingItem)
                throw new JsonException(
                    $"O item '{entry.Id}' não é de pesca e não pode usar o atlas de ícones de pesca.");
            if (usesBackpackIcons && entry.Category != ItemCategory.Backpack)
                throw new JsonException(
                    $"O item '{entry.Id}' não é mochila e não pode usar o atlas de ícones de mochilas.");

            if (entry.IconFrame is int iconFrame)
            {
                bool valid = usesFishingIcons
                    ? FishingIconAtlas.IsValidItemFrame(iconFrame)
                    : usesForagingIcons
                        ? ForagingIconAtlas.IsValidFrame(iconFrame)
                        : usesBackpackIcons
                            ? BackpackIconAtlas.IsValidFrame(iconFrame)
                            : FarmingIconAtlas.IsValidFrame(iconFrame);
                if (!valid)
                    throw new JsonException(usesFishingIcons
                        ? $"O item '{entry.Id}' referencia um iconFrame fora de 0..{FishingIconAtlas.ItemFrameCount - 1}."
                        : usesForagingIcons
                            ? $"O item '{entry.Id}' referencia um iconFrame fora de 0..{ForagingIconAtlas.FrameCount - 1}."
                            : usesBackpackIcons
                                ? $"O item '{entry.Id}' referencia um iconFrame fora de 0..{BackpackIconAtlas.FrameCount - 1}."
                                : $"O item '{entry.Id}' referencia um iconFrame fora de 0..{FarmingIconAtlas.FrameCount - 1}.");
            }
            if (entry.AtlasFrame < 0 && (entry.IconFrame is null || iconTextureAsset is null))
                throw new JsonException($"O item '{entry.Id}' sem atlasFrame precisa de iconFrame e iconTextureAsset.");
            if (entry.IconFrame is not null && iconTextureAsset is null)
                throw new JsonException($"O item '{entry.Id}' declara iconFrame sem iconTextureAsset.");

            string? cropId = entry.CropId;
            WeaponDefinition? weapon = null;
            switch (entry.Category)
            {
                case ItemCategory.Tool:
                    if (entry.MaxStack != 1)
                        throw new JsonException($"A ferramenta '{entry.Id}' deve ter maxStack 1.");
                    if (cropId is not null)
                        throw new JsonException($"A ferramenta '{entry.Id}' não pode declarar cropId.");
                    break;
                case ItemCategory.Seed:
                    if (!FarmingIdentifier.IsValid(cropId))
                        throw new JsonException($"A semente '{entry.Id}' precisa de cropId válido.");
                    break;
                case ItemCategory.Produce:
                    if (cropId is not null)
                        throw new JsonException($"O produto '{entry.Id}' não pode declarar cropId.");
                    break;
                case ItemCategory.Fertilizer:
                    if (cropId is not null)
                        throw new JsonException($"O fertilizante '{entry.Id}' não pode declarar cropId.");
                    if (entry.MaxStack is < 1 or > MaximumStack)
                        throw new JsonException($"O fertilizante '{entry.Id}' deve ter maxStack entre 1 e {MaximumStack}.");
                    if (entry.Weapon is not null)
                        throw new JsonException($"O fertilizante '{entry.Id}' não pode declarar weapon.");
                    break;
                case ItemCategory.Sprinkler:
                    if (cropId is not null)
                        throw new JsonException($"O aspersor '{entry.Id}' não pode declarar cropId.");
                    if (entry.Weapon is not null)
                        throw new JsonException($"O aspersor '{entry.Id}' não pode declarar weapon.");
                    break;
                case ItemCategory.Sapling:
                    if (cropId is not null)
                        throw new JsonException($"A muda '{entry.Id}' não pode declarar cropId.");
                    if (entry.Weapon is not null)
                        throw new JsonException($"A muda '{entry.Id}' não pode declarar weapon.");
                    break;
                case ItemCategory.Weapon:
                    if (entry.MaxStack != 1)
                        throw new JsonException($"A arma '{entry.Id}' deve ter maxStack 1.");
                    if (cropId is not null)
                        throw new JsonException($"A arma '{entry.Id}' não pode declarar cropId.");
                    weapon = entry.Weapon
                        ?? throw new JsonException($"A arma '{entry.Id}' precisa de um bloco weapon.");
                    try
                    {
                        weapon.Validate();
                    }
                    catch (InvalidDataException exception)
                    {
                        throw new JsonException($"{location}.weapon: {exception.Message}");
                    }
                    break;
                case ItemCategory.Fish:
                case ItemCategory.Trash:
                case ItemCategory.Algae:
                case ItemCategory.Treasure:
                case ItemCategory.Bait:
                case ItemCategory.FishingTackle:
                case ItemCategory.CrabPot:
                    if (cropId is not null)
                        throw new JsonException($"O item de pesca '{entry.Id}' não pode declarar cropId.");
                    if (entry.Weapon is not null)
                        throw new JsonException($"O item de pesca '{entry.Id}' não pode declarar weapon.");
                    break;
                case ItemCategory.FishingRod:
                    if (entry.MaxStack != 1)
                        throw new JsonException($"A vara de pesca '{entry.Id}' deve ter maxStack 1.");
                    if (cropId is not null)
                        throw new JsonException($"A vara de pesca '{entry.Id}' não pode declarar cropId.");
                    if (entry.Weapon is not null)
                        throw new JsonException($"A vara de pesca '{entry.Id}' não pode declarar weapon.");
                    break;
                case ItemCategory.Forage:
                    if (cropId is not null)
                        throw new JsonException($"O item de coleta '{entry.Id}' não pode declarar cropId.");
                    if (entry.Weapon is not null)
                        throw new JsonException($"O item de coleta '{entry.Id}' não pode declarar weapon.");
                    if (entry.AtlasFrame != -1 || entry.IconFrame is null
                        || iconTextureAsset != ForagingIconAtlas.TextureAsset)
                        throw new JsonException(
                            $"O item de coleta '{entry.Id}' precisa usar o atlas de ícones de coleta.");
                    break;
                case ItemCategory.Backpack:
                    if (entry.MaxStack != 1)
                        throw new JsonException($"A mochila '{entry.Id}' deve ter maxStack 1.");
                    if (cropId is not null)
                        throw new JsonException($"A mochila '{entry.Id}' não pode declarar cropId.");
                    if (entry.Weapon is not null)
                        throw new JsonException($"A mochila '{entry.Id}' não pode declarar weapon.");
                    if (entry.AtlasFrame != -1 || entry.IconFrame is null
                        || iconTextureAsset != BackpackIconAtlas.TextureAsset)
                        throw new JsonException(
                            $"A mochila '{entry.Id}' precisa usar o atlas de ícones de mochilas.");
                    break;
                default:
                    throw new JsonException($"Categoria de item inválida em '{entry.Id}'.");
            }

            if (entry.Category != ItemCategory.Weapon && entry.Weapon is not null)
                throw new JsonException($"O item '{entry.Id}' não pode declarar weapon fora da categoria weapon.");

            items[index] = new ItemDefinition(entry.Id!, entry.DisplayName, entry.Category, entry.MaxStack,
                entry.AtlasFrame, cropId, weapon, entry.IconFrame,
                entry.IconFrame is null ? null : iconTextureAsset);
        }

        return new ItemCatalog(document.TextureAsset, document.IconTextureAsset, items);
    }

    internal sealed class ItemDocument
    {
        public required string TextureAsset { get; init; }
        public string? IconTextureAsset { get; init; }
        public required ItemEntry[] Items { get; init; }
    }

    internal sealed class ItemEntry
    {
        public required string Id { get; init; }
        public required string DisplayName { get; init; }
        public required ItemCategory Category { get; init; }
        public required int MaxStack { get; init; }
        public required int AtlasFrame { get; init; }
        public int? IconFrame { get; init; }
        public string? IconTextureAsset { get; init; }
        public string? CropId { get; init; }
        public WeaponDefinition? Weapon { get; init; }
    }
}
