using System.Text.Json;
using System.Text.Json.Serialization;
using CCChaos.Game.Combat;

namespace CCChaos.Game.Farming;

internal enum ItemCategory
{
    Tool,
    Seed,
    Produce,
    Weapon,
}

/// <summary>Definição imutável de um item autorado; não contém textura nem estado de inventário.</summary>
internal sealed record ItemDefinition(
    string Id,
    string DisplayName,
    ItemCategory Category,
    int MaxStack,
    int AtlasFrame,
    string? CropId,
    WeaponDefinition? Weapon = null)
{
    public bool IsTool => Category == ItemCategory.Tool;
    public bool IsWeapon => Category == ItemCategory.Weapon;
    public bool UsesSingleSlot => IsTool || IsWeapon;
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
    public IReadOnlyList<ItemDefinition> Items => _items;

    private ItemCatalog(string textureAsset, ItemDefinition[] items)
    {
        TextureAsset = textureAsset;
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
            if (!FarmingAtlas.IsValidFrame(entry.AtlasFrame))
                throw new JsonException($"O item '{entry.Id}' referencia um atlasFrame fora de 0..{FarmingAtlas.FrameCount - 1}.");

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
                default:
                    throw new JsonException($"Categoria de item inválida em '{entry.Id}'.");
            }

            if (entry.Category != ItemCategory.Weapon && entry.Weapon is not null)
                throw new JsonException($"O item '{entry.Id}' não pode declarar weapon fora da categoria weapon.");

            items[index] = new ItemDefinition(entry.Id!, entry.DisplayName, entry.Category, entry.MaxStack,
                entry.AtlasFrame, cropId, weapon);
        }

        return new ItemCatalog(document.TextureAsset, items);
    }

    internal sealed class ItemDocument
    {
        public required string TextureAsset { get; init; }
        public required ItemEntry[] Items { get; init; }
    }

    internal sealed class ItemEntry
    {
        public required string Id { get; init; }
        public required string DisplayName { get; init; }
        public required ItemCategory Category { get; init; }
        public required int MaxStack { get; init; }
        public required int AtlasFrame { get; init; }
        public string? CropId { get; init; }
        public WeaponDefinition? Weapon { get; init; }
    }
}
