using System.Text.Json;
using System.Text.Json.Serialization;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;

namespace CCChaos.Game.Economy;

internal enum CommerceKind { Building, Npc, Service, Itinerant }

internal enum CommerceAvailability
{
    Open,
    Locked,
    ClosedDay,
    ClosedSeason,
    ClosedYear,
    ClosedSchedule,
}

internal sealed record CommerceScheduleWindow(int StartMinute, int EndMinute);

internal sealed record CommerceOfferDefinition(
    string ItemId,
    int Stock,
    string StockRule,
    int MaxPerTransaction = 0,
    int PricePercent = 100);

internal sealed record CommerceAcceptDefinition(
    string[]? Categories = null,
    string[]? Items = null,
    int PricePercent = 100,
    int MaxPerTransaction = 0);

internal sealed record CommerceDefinition(
    string Id,
    string Name,
    string Kind,
    string MapId,
    string PointId,
    CommerceScheduleWindow[] Schedule,
    int[]? ClosedDays = null,
    int[]? ClosedSeasons = null,
    int[]? ClosedYears = null,
    string? RequiresFlag = null,
    CommerceOfferDefinition[]? Offers = null,
    CommerceAcceptDefinition[]? Accepts = null,
    string[]? ItinerantPool = null,
    int ItinerantOfferCount = 0,
    int ItinerantStock = 0,
    int ItinerantPriceMinPercent = 100,
    int ItinerantPriceMaxPercent = 100,
    int[]? ItinerantVisitDays = null,
    int ItinerantMaxPerTransaction = 0);

internal sealed record CommerceDocument(CommerceDefinition[] Commerces);

/// <summary>
/// Catálogo comercial Game-owned: lojas, compradores, serviços e o comerciante itinerante.
/// Preços e horários são explícitos em dados autorais; nenhuma regra de UI vive aqui.
/// </summary>
internal sealed class CommerceCatalog
{
    public const string ContentPath = "Content/Data/commerce.json";
    public const int DayStartMinute = GameCalendar.StartHour * 60;
    public const int DayEndMinute = (GameCalendar.StartHour + GameCalendar.PlayableHours) * 60;

    private static readonly JsonSerializerOptions JsonOpt = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        AllowDuplicateProperties = false,
        WriteIndented = true,
    };

    private readonly Dictionary<string, CommerceDefinition> _byId;

    private CommerceCatalog(Dictionary<string, CommerceDefinition> byId) => _byId = byId;

    public IReadOnlyDictionary<string, CommerceDefinition> All => _byId;

    public static CommerceCatalog Load(ItemCatalog items, EconomyPricing pricing)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(pricing);
        string path = Path.Combine(AppContext.BaseDirectory, ContentPath);
        using FileStream stream = File.OpenRead(path);
        CommerceDocument document = ReadDocument(stream);
        return Create(document, items, pricing);
    }

    /// <summary>Constrói e valida um catálogo a partir de um documento já desserializado.</summary>
    public static CommerceCatalog Create(CommerceDocument document, ItemCatalog items, EconomyPricing pricing)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(pricing);
        List<EconomyContentError> errors = ValidateDocument(document, items, pricing);
        if (errors.Count > 0)
            throw new InvalidDataException($"Catálogo comercial inválido: {errors[0].Message}");
        return new CommerceCatalog(document.Commerces.ToDictionary(entry => entry.Id, StringComparer.Ordinal));
    }

    public static CommerceDocument ReadDocument(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        return JsonSerializer.Deserialize<CommerceDocument>(stream, JsonOpt)
            ?? throw new JsonException("Documento de comércio vazio.");
    }

    public static CommerceDocument Parse(string json) => ReadDocument(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(json)));

    public CommerceDefinition Get(string id) =>
        _byId.TryGetValue(id, out CommerceDefinition? value)
            ? value
            : throw new KeyNotFoundException($"Comércio desconhecido '{id}'.");

    public bool TryGet(string id, out CommerceDefinition? definition) =>
        _byId.TryGetValue(id, out definition);

    public static CommerceKind KindOf(CommerceDefinition definition) =>
        Enum.Parse<CommerceKind>(definition.Kind, ignoreCase: true);

    /// <summary>
    /// Confere que cada comércio aponta para um mapa e ponto reais e que todo commerceId
    /// autorado nos mapas possui definição correspondente, sem duplicidade entre mapas.
    /// </summary>
    public static void ValidateBindings(CommerceCatalog catalog, IReadOnlyList<MapAssets.Definition> maps)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(maps);
        var mapById = new Dictionary<string, MapAssets.Definition>(StringComparer.Ordinal);
        foreach (MapAssets.Definition map in maps) mapById.TryAdd(map.Id, map);
        var boundIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (MapAssets.Definition map in maps)
        {
            foreach (MapAssets.PropPlacement prop in map.Props)
            {
                if (prop.CommerceId is not string propId) continue;
                if (!boundIds.Add(propId))
                    throw new InvalidDataException(
                        $"commerceId repetido no mundo: '{propId}'.");
                if (!catalog.TryGet(propId, out CommerceDefinition? definition) || definition is null)
                    throw new InvalidDataException(
                        $"commerceId '{propId}' no mapa '{map.Id}' não possui definição comercial.");
                if (definition.MapId != map.Id || definition.PointId != prop.Id)
                    throw new InvalidDataException(
                        $"Definição comercial '{propId}' não corresponde ao prop '{prop.Id}' do mapa '{map.Id}'.");
            }
            foreach (MapAssets.NpcDefinition npc in map.Npcs)
            {
                if (npc.CommerceId is not string npcId) continue;
                if (!boundIds.Add(npcId))
                    throw new InvalidDataException(
                        $"commerceId repetido no mundo: '{npcId}'.");
                if (!catalog.TryGet(npcId, out CommerceDefinition? definition) || definition is null)
                    throw new InvalidDataException(
                        $"commerceId '{npcId}' no NPC '{npc.Id}' não possui definição comercial.");
                if (definition.MapId != map.Id || definition.PointId != npc.Id)
                    throw new InvalidDataException(
                        $"Definição comercial '{npcId}' não corresponde ao NPC '{npc.Id}' do mapa '{map.Id}'.");
            }
        }
        foreach (CommerceDefinition definition in catalog.All.Values)
        {
            if (!mapById.TryGetValue(definition.MapId, out MapAssets.Definition? map))
                throw new InvalidDataException(
                    $"Comércio '{definition.Id}' referencia mapa inexistente '{definition.MapId}'.");
            bool matchesProp = map.Props.Any(prop => prop.Id == definition.PointId
                && prop.CommerceId == definition.Id);
            bool matchesNpc = map.Npcs.Any(npc => npc.Id == definition.PointId
                && npc.CommerceId == definition.Id);
            if (!matchesProp && !matchesNpc)
                throw new InvalidDataException(
                    $"Comércio '{definition.Id}' não está vinculado ao ponto '{definition.PointId}' no mapa '{definition.MapId}'.");
            if (!boundIds.Contains(definition.Id))
                throw new InvalidDataException(
                    $"Comércio '{definition.Id}' não foi encontrado em nenhum ponto do mundo.");
        }
    }

    public static CommerceAvailability EvaluateAvailability(CommerceDefinition definition, CommerceState state,
        long worldTicks)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(state);
        if (worldTicks < 0) return CommerceAvailability.ClosedSchedule;
        if (definition.RequiresFlag is string flag && !state.HasFlag(flag))
            return CommerceAvailability.Locked;
        long day = GameCalendar.DayIndex(worldTicks);
        int weekday = (int)(day % 7);
        if (definition.ClosedDays?.Contains(weekday) == true)
            return CommerceAvailability.ClosedDay;
        GameDate date = GameDate.FromDayIndex(day);
        if (definition.ClosedSeasons?.Contains(date.SeasonIndex) == true)
            return CommerceAvailability.ClosedSeason;
        if (definition.ClosedYears?.Contains(date.Year) == true)
            return CommerceAvailability.ClosedYear;
        if (KindOf(definition) == CommerceKind.Itinerant
            && definition.ItinerantVisitDays?.Contains(weekday) != true)
            return CommerceAvailability.ClosedDay;
        long minute = DayStartMinute + GameCalendar.TicksIntoDay(worldTicks) / TimeSpan.TicksPerMinute;
        foreach (CommerceScheduleWindow window in definition.Schedule)
        {
            bool open = window.StartMinute < window.EndMinute
                ? minute >= window.StartMinute && minute < window.EndMinute
                : minute >= window.StartMinute || minute < window.EndMinute;
            if (open) return CommerceAvailability.Open;
        }
        return CommerceAvailability.ClosedSchedule;
    }

    public static List<EconomyContentError> ValidateDocument(CommerceDocument document, ItemCatalog items,
        EconomyPricing pricing)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(pricing);
        const string path = ContentPath;
        var errors = new List<EconomyContentError>();
        void Error(string name, string message, string requirement) =>
            errors.Add(new EconomyContentError(path, name, message, requirement));
        if (document.Commerces is null)
        {
            Error("commerces", "O catálogo comercial não declarou a lista de comércios.", "commerces[] é obrigatório.");
            return errors;
        }
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (CommerceDefinition definition in document.Commerces)
        {
            if (definition is null)
            {
                Error("commerces", "Comércio nulo.", "cada entrada deve ser um objeto.");
                continue;
            }
            if (!FarmingIdentifier.IsValid(definition.Id, allowDot: true) || definition.Id.Length > 64 || !ids.Add(definition.Id))
                Error(nameof(definition.Id), $"ID comercial inválido ou repetido: '{definition.Id}'.", "use ID estável único.");
            if (string.IsNullOrWhiteSpace(definition.Name) || definition.Name.Length > 80)
                Error(nameof(definition.Name), $"Nome comercial inválido em '{definition.Id}'.", "nome não vazio.");
            if (!Enum.TryParse<CommerceKind>(definition.Kind, true, out CommerceKind kind))
                Error(nameof(definition.Kind), $"Tipo comercial inválido em '{definition.Id}'.", "building/npc/service/itinerant.");
            if (string.IsNullOrWhiteSpace(definition.MapId) || !FarmingIdentifier.IsValid(definition.MapId))
                Error(nameof(definition.MapId), $"Mapa inválido em '{definition.Id}'.", "mapa real existente.");
            if (string.IsNullOrWhiteSpace(definition.PointId))
                Error(nameof(definition.PointId), $"Ponto inválido em '{definition.Id}'.", "entityId real no mapa.");
            ValidateSchedule(definition, Error);
            ValidateClosedValues(definition, Error);
            if (definition.RequiresFlag is string flag
                && (string.IsNullOrWhiteSpace(flag) || flag.Length > 64 || flag.Any(char.IsControl)))
                Error(nameof(definition.RequiresFlag), $"Desbloqueio inválido em '{definition.Id}'.", "flag estável.");
            if (kind == CommerceKind.Itinerant)
                ValidateItinerant(definition, items, pricing, Error);
            else
                ValidateStandard(definition, items, pricing, Error);
        }
        return errors;
    }

    private static void ValidateSchedule(CommerceDefinition definition,
        Action<string, string, string> error)
    {
        if (definition.Schedule is null || definition.Schedule.Length == 0)
        {
            error(nameof(definition.Schedule), $"Agenda ausente em '{definition.Id}'.", "ao menos uma janela.");
            return;
        }
        foreach (CommerceScheduleWindow window in definition.Schedule)
        {
            if (window is null || window.StartMinute == window.EndMinute
                || window.StartMinute < 360 || window.EndMinute > 1560
                || window.StartMinute > 1560 || window.EndMinute < 360)
                error(nameof(definition.Schedule),
                    $"Janela inválida em '{definition.Id}': [{window?.StartMinute}, {window?.EndMinute}).",
                    "minutos no dia jogável 06:00–26:00, início incluído e fim excluído.");
        }
    }

    private static void ValidateClosedValues(CommerceDefinition definition,
        Action<string, string, string> error)
    {
        if (definition.ClosedDays?.Any(day => day is < 0 or > 6) == true)
            error(nameof(definition.ClosedDays), $"Dia fechado inválido em '{definition.Id}'.", "0..6, segunda=0.");
        if (definition.ClosedSeasons?.Any(season => season is < 0 or > 3) == true)
            error(nameof(definition.ClosedSeasons), $"Estação fechada inválida em '{definition.Id}'.", "0..3.");
        if (definition.ClosedYears?.Any(year => year < 1) == true)
            error(nameof(definition.ClosedYears), $"Ano fechado inválido em '{definition.Id}'.", "ano >= 1.");
    }

    private static void ValidateStandard(CommerceDefinition definition, ItemCatalog items, EconomyPricing pricing,
        Action<string, string, string> error)
    {
        var offered = new HashSet<string>(StringComparer.Ordinal);
        foreach (CommerceOfferDefinition offer in definition.Offers ?? [])
        {
            if (offer is null || !IsRealBuyable(offer.ItemId, items, pricing))
            {
                error(nameof(definition.Offers), $"Oferta inválida em '{definition.Id}'.", "item real comprável.");
                continue;
            }
            if (!offered.Add(offer.ItemId))
                error(nameof(definition.Offers), $"Oferta repetida '{offer.ItemId}' em '{definition.Id}'.", "item único.");
            bool infinite = string.Equals(offer.StockRule, "infinite", StringComparison.Ordinal);
            bool daily = string.Equals(offer.StockRule, "daily", StringComparison.Ordinal);
            if (!infinite && !daily)
                error(nameof(offer.StockRule), $"Regra de estoque inválida em '{definition.Id}': '{offer.StockRule}'.", "infinite/daily.");
            if (infinite && offer.Stock != -1 || daily && offer.Stock < 0)
                error(nameof(offer.Stock), $"Estoque inválido em '{definition.Id}' para '{offer.ItemId}'.", "infinito=-1; diário>=0.");
            if (offer.PricePercent is < 1 or > 1000)
                error(nameof(offer.PricePercent), $"Modificador de compra inválido em '{definition.Id}'.", "1..1000.");
            if (offer.MaxPerTransaction < 0)
                error(nameof(offer.MaxPerTransaction), $"Limite de compra inválido em '{definition.Id}'.", ">=0.");
        }
        foreach (CommerceAcceptDefinition accept in definition.Accepts ?? [])
        {
            if (accept is null || (accept.Categories is null or { Length: 0 })
                && (accept.Items is null or { Length: 0 }))
                error(nameof(definition.Accepts), $"Aceite vazio em '{definition.Id}'.", "categorias ou itens explícitos.");
            if (accept is null) continue;
            if (accept.PricePercent is < 1 or > 1000)
                error(nameof(accept.PricePercent), $"Modificador de venda inválido em '{definition.Id}'.", "1..1000.");
            if (accept.MaxPerTransaction < 0)
                error(nameof(accept.MaxPerTransaction), $"Limite de venda inválido em '{definition.Id}'.", ">=0.");
            foreach (string category in accept.Categories ?? [])
                if (!Enum.TryParse<ItemCategory>(category, true, out _))
                    error(nameof(accept.Categories), $"Categoria inválida '{category}' em '{definition.Id}'.", "categoria real de ItemCategory.");
            foreach (string itemId in accept.Items ?? [])
                if (!IsRealSellable(itemId, items, pricing))
                    error(nameof(accept.Items), $"Item aceito inválido '{itemId}' em '{definition.Id}'.", "item real vendável.");
        }
    }

    private static void ValidateItinerant(CommerceDefinition definition, ItemCatalog items, EconomyPricing pricing,
        Action<string, string, string> error)
    {
        string[] pool = definition.ItinerantPool ?? [];
        if (pool.Length == 0 || pool.Distinct(StringComparer.Ordinal).Count() != pool.Length)
            error(nameof(definition.ItinerantPool), $"Oferta do itinerante inválida em '{definition.Id}'.", "itens reais únicos.");
        foreach (string itemId in pool)
            if (!IsRealBuyable(itemId, items, pricing))
                error(nameof(definition.ItinerantPool), $"Item inválido '{itemId}' no itinerante '{definition.Id}'.", "item real comprável.");
        if (definition.ItinerantOfferCount < 1 || definition.ItinerantOfferCount > Math.Max(1, pool.Length))
            error(nameof(definition.ItinerantOfferCount), $"Contagem de ofertas inválida em '{definition.Id}'.", "1..pool.");
        if (definition.ItinerantStock < 1)
            error(nameof(definition.ItinerantStock), $"Estoque do itinerante inválido em '{definition.Id}'.", ">=1.");
        if (definition.ItinerantPriceMinPercent < 1 || definition.ItinerantPriceMaxPercent < definition.ItinerantPriceMinPercent
            || definition.ItinerantPriceMaxPercent > 1000)
            error(nameof(definition.ItinerantPriceMinPercent), $"Faixa de preço inválida em '{definition.Id}'.", "1 <= min <= max <= 1000.");
        if (definition.ItinerantVisitDays is null || definition.ItinerantVisitDays.Length == 0
            || definition.ItinerantVisitDays.Any(day => day is < 0 or > 6)
            || definition.ItinerantVisitDays.Distinct().Count() != definition.ItinerantVisitDays.Length)
            error(nameof(definition.ItinerantVisitDays), $"Calendário semanal inválido em '{definition.Id}'.", "dias 0..6 únicos.");
        if (definition.ItinerantMaxPerTransaction < 0)
            error(nameof(definition.ItinerantMaxPerTransaction), $"Limite do itinerante inválido em '{definition.Id}'.", ">=0.");
    }

    private static bool IsRealBuyable(string itemId, ItemCatalog items, EconomyPricing pricing) =>
        items.TryGet(itemId, out ItemDefinition? item) && item is not null
        && pricing.TryGetItemPrice(itemId, out EconomyItemPrice? price) && price is { Buyable: true };

    private static bool IsRealSellable(string itemId, ItemCatalog items, EconomyPricing pricing) =>
        items.TryGet(itemId, out ItemDefinition? item) && item is not null
        && pricing.TryGetItemPrice(itemId, out EconomyItemPrice? price) && price is { Sellable: true };
}
