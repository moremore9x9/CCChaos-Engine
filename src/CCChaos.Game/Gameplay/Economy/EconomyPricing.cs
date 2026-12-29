using System.Collections.ObjectModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using CCChaos.Game.Farming;

namespace CCChaos.Game.Economy;

/// <summary>Preço-base autoral de um item e em quais operações ele pode participar.</summary>
internal sealed record EconomyItemPrice(string Id, long BasePrice, bool Buyable, bool Sellable);

/// <summary>Diagnóstico de validação cruzada entre economy.json e items.json.</summary>
internal sealed record EconomyContentError(string Path, string Name, string Message, string Requirement);

/// <summary>
/// Tabela de preços e percentuais do jogo. Não conhece UI, lojas ou save; produz preços
/// inteiros determinísticos a partir dos dados autorais. A matemática é em Int128 para que
/// percentuais máximos não estourem silenciosamente antes do piso de 1 moeda.
/// </summary>
internal sealed class EconomyPricing
{
    public const string ContentPath = "Content/Data/economy.json";
    public const long MaximumGold = int.MaxValue;
    public const long MaximumBasePrice = 1_000_000_000;
    public const int MinimumPercent = 1;
    public const int MaximumPercent = 1000;
    public const long DefaultProgressionPercent = 100;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        AllowDuplicateProperties = false,
    };

    private readonly ReadOnlyDictionary<string, EconomyItemPrice> _itemsById;
    private readonly IReadOnlyList<EconomyItemPrice> _items;
    private readonly ReadOnlyDictionary<ItemCategory, long> _categorySellPercents;
    private readonly ReadOnlyDictionary<CropQuality, long> _qualitySellPercents;

    public long StartingGold { get; }
    public long MaxGold { get; }
    public long BuyPricePercent { get; }
    public long SellPricePercent { get; }
    public IReadOnlyList<EconomyItemPrice> Items => _items;

    private EconomyPricing(long startingGold, long maxGold, long buyPricePercent, long sellPricePercent,
        Dictionary<ItemCategory, long> categorySellPercents, Dictionary<CropQuality, long> qualitySellPercents,
        EconomyItemPrice[] items)
    {
        StartingGold = startingGold;
        MaxGold = maxGold;
        BuyPricePercent = buyPricePercent;
        SellPricePercent = sellPricePercent;
        _categorySellPercents = new ReadOnlyDictionary<ItemCategory, long>(categorySellPercents);
        _qualitySellPercents = new ReadOnlyDictionary<CropQuality, long>(qualitySellPercents);
        _items = Array.AsReadOnly(items);
        var byId = new Dictionary<string, EconomyItemPrice>(items.Length, StringComparer.Ordinal);
        foreach (EconomyItemPrice item in items) byId.Add(item.Id, item);
        _itemsById = new ReadOnlyDictionary<string, EconomyItemPrice>(byId);
    }

    public static EconomyPricing Load(ItemCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        string path = Path.Combine(AppContext.BaseDirectory, "Content", "Data", "economy.json");
        try
        {
            EconomyPricing pricing;
            using (FileStream stream = File.OpenRead(path))
                pricing = ReadDocument(stream);
            IReadOnlyList<EconomyContentError> errors = EconomyContentValidator.Validate(pricing, catalog);
            if (errors.Count > 0)
            {
                EconomyContentError error = errors[0];
                throw new InvalidDataException($"Economia inválida ({error.Name}): {error.Message} {error.Requirement}");
            }
            return pricing;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
            or JsonException or InvalidDataException)
        {
            throw new InvalidDataException($"Não foi possível carregar '{path}': {exception.Message}", exception);
        }
    }

    internal static EconomyPricing ReadDocument(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        EconomyDocument document = JsonSerializer.Deserialize<EconomyDocument>(stream, JsonOptions)
            ?? throw new JsonException("A configuração de economia está vazia.");
        if (document.MaxGold is < 1 or > MaximumGold)
            throw new JsonException($"maxGold deve estar entre 1 e {MaximumGold}.");
        if (document.StartingGold < 0 || document.StartingGold > document.MaxGold)
            throw new JsonException("startingGold deve estar entre 0 e maxGold.");
        long buyPercent = ValidatePercent(document.BuyPricePercent, "buyPricePercent");
        long sellPercent = ValidatePercent(document.SellPricePercent, "sellPricePercent");
        if (document.QualitySellPercents is null)
            throw new JsonException("qualitySellPercents é obrigatório.");
        if (document.CategorySellPercents is null)
            throw new JsonException("categorySellPercents é obrigatório.");

        var qualityPercents = new Dictionary<CropQuality, long>
        {
            [CropQuality.Normal] = ValidatePercent(document.QualitySellPercents.Normal, "qualitySellPercents.normal"),
            [CropQuality.Silver] = ValidatePercent(document.QualitySellPercents.Silver, "qualitySellPercents.silver"),
            [CropQuality.Gold] = ValidatePercent(document.QualitySellPercents.Gold, "qualitySellPercents.gold"),
            [CropQuality.Iridium] = ValidatePercent(document.QualitySellPercents.Iridium, "qualitySellPercents.iridium"),
        };
        var categoryPercents = new Dictionary<ItemCategory, long>
        {
            [ItemCategory.Tool] = ValidatePercent(document.CategorySellPercents.Tool, "categorySellPercents.tool"),
            [ItemCategory.Seed] = ValidatePercent(document.CategorySellPercents.Seed, "categorySellPercents.seed"),
            [ItemCategory.Produce] = ValidatePercent(document.CategorySellPercents.Produce, "categorySellPercents.produce"),
            [ItemCategory.Weapon] = ValidatePercent(document.CategorySellPercents.Weapon, "categorySellPercents.weapon"),
            [ItemCategory.Fertilizer] = ValidatePercent(document.CategorySellPercents.Fertilizer, "categorySellPercents.fertilizer"),
            [ItemCategory.Sprinkler] = ValidatePercent(document.CategorySellPercents.Sprinkler, "categorySellPercents.sprinkler"),
            [ItemCategory.Sapling] = ValidatePercent(document.CategorySellPercents.Sapling, "categorySellPercents.sapling"),
            [ItemCategory.Fish] = ValidatePercent(document.CategorySellPercents.Fish, "categorySellPercents.fish"),
            [ItemCategory.Trash] = ValidatePercent(document.CategorySellPercents.Trash, "categorySellPercents.trash"),
            [ItemCategory.Algae] = ValidatePercent(document.CategorySellPercents.Algae, "categorySellPercents.algae"),
            [ItemCategory.Treasure] = ValidatePercent(document.CategorySellPercents.Treasure, "categorySellPercents.treasure"),
            [ItemCategory.Bait] = ValidatePercent(document.CategorySellPercents.Bait, "categorySellPercents.bait"),
            [ItemCategory.FishingTackle] = ValidatePercent(document.CategorySellPercents.FishingTackle, "categorySellPercents.fishingTackle"),
            [ItemCategory.FishingRod] = ValidatePercent(document.CategorySellPercents.FishingRod, "categorySellPercents.fishingRod"),
            [ItemCategory.CrabPot] = ValidatePercent(document.CategorySellPercents.CrabPot, "categorySellPercents.crabPot"),
            [ItemCategory.Forage] = ValidatePercent(document.CategorySellPercents.Forage, "categorySellPercents.forage"),
            [ItemCategory.Backpack] = ValidatePercent(document.CategorySellPercents.Backpack, "categorySellPercents.backpack"),
        };

        if (document.Items is null)
            throw new JsonException("items é obrigatório.");
        if (document.Items.Length is 0 or > ItemCatalog.MaximumItems)
            throw new JsonException($"items deve conter entre 1 e {ItemCatalog.MaximumItems} entradas.");
        var items = new EconomyItemPrice[document.Items.Length];
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (int index = 0; index < document.Items.Length; index++)
        {
            EconomyItemDocument? entry = document.Items[index]
                ?? throw new JsonException($"Entrada de economia nula no índice {index}.");
            if (!FarmingIdentifier.IsValid(entry.Id))
                throw new JsonException($"items[{index}].id inválido: '{entry.Id}'.");
            if (!ids.Add(entry.Id))
                throw new JsonException($"ID de item repetido na economia: '{entry.Id}'.");
            if (entry.BasePrice is < 1 or > MaximumBasePrice)
                throw new JsonException(
                    $"items[{index}].basePrice de '{entry.Id}' deve estar entre 1 e {MaximumBasePrice}.");
            items[index] = new EconomyItemPrice(entry.Id, entry.BasePrice, entry.Buyable, entry.Sellable);
        }

        return new EconomyPricing(document.StartingGold, document.MaxGold, buyPercent, sellPercent,
            categoryPercents, qualityPercents, items);
    }

    public bool TryGetItemPrice(string itemId, out EconomyItemPrice? price)
    {
        if (string.IsNullOrWhiteSpace(itemId))
        {
            price = null;
            return false;
        }
        return _itemsById.TryGetValue(itemId, out price);
    }

    public EconomyItemPrice GetItemPrice(string itemId) =>
        TryGetItemPrice(itemId, out EconomyItemPrice? price)
            ? price!
            : throw new InvalidDataException($"O item '{itemId}' não possui preço na economia.");

    /// <summary>
    /// Preço de compra: base * buyPricePercent / 100 * progressão / 100, truncando a cada etapa.
    /// </summary>
    public long GetBuyPrice(string itemId, long progressionPercent = DefaultProgressionPercent)
    {
        ValidateProgression(progressionPercent);
        EconomyItemPrice price = GetItemPrice(itemId);
        long value = ApplyPercent(price.BasePrice, BuyPricePercent);
        return ApplyPercent(value, progressionPercent);
    }

    /// <summary>
    /// Preço de venda inspirado no modelo de Stardew Valley: a qualidade multiplica o preço
    ///-base e depois incide o percentual da categoria, o global e a progressão, com piso de 1
    /// moeda e truncamento por etapa. Ferramentas, armas e outros não-produtos só aceitam Normal.
    /// </summary>
    public long GetSellPrice(ItemCategory category, string itemId, CropQuality quality = CropQuality.Normal,
        long progressionPercent = DefaultProgressionPercent)
    {
        if (category is < ItemCategory.Tool or > ItemCategory.Backpack)
            throw new ArgumentOutOfRangeException(nameof(category), "Categoria de item inválida.");
        if (quality is < CropQuality.Normal or > CropQuality.Iridium)
            throw new ArgumentOutOfRangeException(nameof(quality), "Qualidade deve estar entre Normal e Irídio.");
        if (category is not (ItemCategory.Produce or ItemCategory.Fish) && quality != CropQuality.Normal)
            throw new ArgumentOutOfRangeException(nameof(quality), "Só itens das categorias Produce e Fish aceitam qualidade.");
        ValidateProgression(progressionPercent);
        EconomyItemPrice price = GetItemPrice(itemId);
        long value = ApplyPercent(price.BasePrice, _qualitySellPercents[quality]);
        value = ApplyPercent(value, _categorySellPercents[category]);
        value = ApplyPercent(value, SellPricePercent);
        return ApplyPercent(value, progressionPercent);
    }

    public long GetSellPrice(ItemCatalog catalog, string itemId, CropQuality quality = CropQuality.Normal,
        long progressionPercent = DefaultProgressionPercent)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ItemDefinition item = catalog.Get(itemId);
        return GetSellPrice(item.Category, itemId, quality, progressionPercent);
    }

    private static void ValidateProgression(long progressionPercent)
    {
        if (progressionPercent is < MinimumPercent or > MaximumPercent)
            throw new ArgumentOutOfRangeException(nameof(progressionPercent),
                $"O percentual de progressão deve estar entre {MinimumPercent} e {MaximumPercent}.");
    }

    private static long ValidatePercent(long value, string name)
    {
        if (value is < MinimumPercent or > MaximumPercent)
            throw new JsonException($"{name} deve estar entre {MinimumPercent} e {MaximumPercent}.");
        return value;
    }

    private static long ApplyPercent(long value, long percent)
    {
        Int128 scaled = (Int128)value * percent / 100;
        return scaled < 1 ? 1 : (long)scaled;
    }

    private sealed record EconomyDocument
    {
        public required long StartingGold { get; init; }
        public required long MaxGold { get; init; }
        public required int BuyPricePercent { get; init; }
        public required int SellPricePercent { get; init; }
        public required QualityPercentsDocument QualitySellPercents { get; init; }
        public required CategoryPercentsDocument CategorySellPercents { get; init; }
        public required EconomyItemDocument[] Items { get; init; }
    }

    private sealed record QualityPercentsDocument
    {
        public required int Normal { get; init; }
        public required int Silver { get; init; }
        public required int Gold { get; init; }
        public required int Iridium { get; init; }
    }

    private sealed record CategoryPercentsDocument
    {
        public required int Tool { get; init; }
        public required int Seed { get; init; }
        public required int Produce { get; init; }
        public required int Weapon { get; init; }
        public required int Fertilizer { get; init; }
        public required int Sprinkler { get; init; }
        public required int Sapling { get; init; }
        public required int Fish { get; init; }
        public required int Trash { get; init; }
        public required int Algae { get; init; }
        public required int Treasure { get; init; }
        public required int Bait { get; init; }
        public required int FishingTackle { get; init; }
        public required int FishingRod { get; init; }
        public required int CrabPot { get; init; }
        // Aditivo na Fase 31: fixtures legadas sem a categoria de coleta assumem 100%.
        public int Forage { get; init; } = 100;
        // Aditivo para as ampliações de mochila; fixtures legadas assumem 100%.
        public int Backpack { get; init; } = 100;
    }

    private sealed record EconomyItemDocument
    {
        public required string Id { get; init; }
        public required long BasePrice { get; init; }
        public required bool Buyable { get; init; }
        public required bool Sellable { get; init; }
    }
}

/// <summary>Valida a coerência entre a economia e o catálogo de itens sem tocar em JSON/save.</summary>
internal static class EconomyContentValidator
{
    private const string ItemsPath = "Content/Data/items.json";

    public static IReadOnlyList<EconomyContentError> Validate(EconomyPricing pricing, ItemCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(pricing);
        ArgumentNullException.ThrowIfNull(catalog);
        var errors = new List<EconomyContentError>();
        foreach (ItemDefinition item in catalog.Items)
        {
            if (!pricing.TryGetItemPrice(item.Id, out _))
            {
                errors.Add(new EconomyContentError(EconomyPricing.ContentPath, "items",
                    $"O item '{item.Id}' do catálogo não possui preço base na economia.",
                    "cada item de Data/items.json deve ter uma entrada em Data/economy.json."));
            }
        }
        foreach (EconomyItemPrice price in pricing.Items)
        {
            if (!catalog.TryGet(price.Id, out _))
            {
                errors.Add(new EconomyContentError(EconomyPricing.ContentPath, "items",
                    $"A economia referencia o item desconhecido '{price.Id}'.",
                    $"as entradas de economy.json devem corresponder a itens de {ItemsPath}."));
            }
        }
        return errors;
    }
}
