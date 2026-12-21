using System.Text.Json.Serialization;
using CCChaos.Engine.Randomness;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;

namespace CCChaos.Game.Economy;

internal sealed record CommerceOfferStateSaveData
{
    public required string ItemId { get; init; }
    public required int RemainingStock { get; init; }
}

internal sealed record CommerceShopStateSaveData
{
    public required string Id { get; init; }
    public required long LastRestockDay { get; init; }
    public CommerceOfferStateSaveData[]? Offers { get; init; }
}

internal sealed record CommerceItinerantOfferSaveData
{
    public required string ItemId { get; init; }
    public required int RemainingStock { get; init; }
    public required long UnitPrice { get; init; }
    public int MaxPerTransaction { get; init; }
}

internal sealed record CommerceItinerantStateSaveData
{
    public string? CommerceId { get; init; }
    public required long VisitDay { get; init; }
    public required CommerceItinerantOfferSaveData[] Offers { get; init; }
}

/// <summary>Estado comercial persistido: estoque finito, reposição por data, oferta itinerante e desbloqueios.</summary>
internal sealed record CommerceStateSaveData
{
    public CommerceShopStateSaveData[]? Shops { get; init; }
    public CommerceItinerantStateSaveData? Itinerant { get; init; }
    public string[]? UnlockedFlags { get; init; }

    public void ValidateStructure() => CommerceState.ValidateSaveStructure(this);
}

internal sealed record CommerceShopState(string Id, long LastRestockDay,
    IReadOnlyDictionary<string, int> RemainingStocks);

internal sealed record CommerceItinerantOfferState(string ItemId, int RemainingStock, long UnitPrice,
    int MaxPerTransaction);

internal sealed record CommerceItinerantState(string CommerceId, long VisitDay,
    CommerceItinerantOfferState[] Offers);

/// <summary>
/// Snapshot imutável do estado comercial. Toda mutação devolve uma nova instância com revisão
/// monotônica; reposição e geração itinerante são idempotentes por data e usam RNG local.
/// </summary>
internal sealed class CommerceState
{
    private readonly Dictionary<string, CommerceShopState> _shops;
    private readonly string[] _flags;

    public CommerceItinerantState? Itinerant { get; }
    public long Revision { get; }

    private CommerceState(Dictionary<string, CommerceShopState> shops, CommerceItinerantState? itinerant,
        string[] flags, long revision)
    {
        _shops = shops;
        Itinerant = itinerant;
        _flags = flags;
        Revision = revision;
    }

    public bool HasFlag(string flag) => Array.IndexOf(_flags, flag) >= 0;

    public CommerceState Unlock(string flag)
    {
        if (string.IsNullOrWhiteSpace(flag) || flag.Length > 64 || flag.Any(char.IsControl))
            throw new ArgumentException("Flag de desbloqueio inválida.", nameof(flag));
        if (HasFlag(flag)) return this;
        var flags = new string[_flags.Length + 1];
        Array.Copy(_flags, flags, _flags.Length);
        flags[^1] = flag;
        return new CommerceState(CloneShops(), Itinerant, flags, Revision + 1);
    }

    public static CommerceState Create(CommerceCatalog catalog, long currentDay)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        if (currentDay < 0) throw new ArgumentOutOfRangeException(nameof(currentDay));
        var shops = new Dictionary<string, CommerceShopState>(StringComparer.Ordinal);
        foreach (CommerceDefinition definition in catalog.All.Values)
        {
            if (CommerceCatalog.KindOf(definition) == CommerceKind.Itinerant) continue;
            shops.Add(definition.Id, InitialShop(definition, currentDay));
        }
        return new CommerceState(shops, null, [], 0);
    }

    public static CommerceState Restore(CommerceStateSaveData? data, CommerceCatalog catalog,
        EconomyPricing pricing, ItemCatalog items, long currentDay)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(pricing);
        ArgumentNullException.ThrowIfNull(items);
        if (currentDay < 0) throw new ArgumentOutOfRangeException(nameof(currentDay));
        if (data is null) return Create(catalog, currentDay);
        ValidateSaveStructure(data);

        var shops = new Dictionary<string, CommerceShopState>(StringComparer.Ordinal);
        foreach (CommerceShopStateSaveData saved in data.Shops ?? [])
        {
            if (!catalog.TryGet(saved.Id, out CommerceDefinition? definition) || definition is null)
                throw new InvalidDataException($"O save comercial referencia loja desconhecida '{saved.Id}'.");
            if (CommerceCatalog.KindOf(definition) == CommerceKind.Itinerant)
                throw new InvalidDataException($"O save comercial tratou o itinerante '{saved.Id}' como loja fixa.");
            var configured = (definition.Offers ?? []).Where(offer =>
                string.Equals(offer.StockRule, "daily", StringComparison.Ordinal))
                .ToDictionary(offer => offer.ItemId, StringComparer.Ordinal);
            var remaining = new Dictionary<string, int>(StringComparer.Ordinal);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (CommerceOfferStateSaveData offer in saved.Offers ?? [])
            {
                if (offer is null) throw new InvalidDataException($"Oferta nula na loja '{saved.Id}'.");
                if (!configured.TryGetValue(offer.ItemId, out CommerceOfferDefinition? config))
                    throw new InvalidDataException(
                        $"A loja '{saved.Id}' guarda estoque de oferta desconhecida '{offer.ItemId}'.");
                if (!seen.Add(offer.ItemId))
                    throw new InvalidDataException($"Oferta repetida '{offer.ItemId}' na loja '{saved.Id}'.");
                if (offer.RemainingStock < 0 || offer.RemainingStock > config.Stock)
                    throw new InvalidDataException(
                        $"Estoque fora dos limites para '{offer.ItemId}' na loja '{saved.Id}'.");
                remaining.Add(offer.ItemId, offer.RemainingStock);
            }
            foreach ((string itemId, CommerceOfferDefinition config) in configured)
                if (!remaining.ContainsKey(itemId)) remaining.Add(itemId, config.Stock);
            if (saved.LastRestockDay < 0)
                throw new InvalidDataException($"Dia de reposição inválido na loja '{saved.Id}'.");
            shops.Add(saved.Id, new CommerceShopState(saved.Id, saved.LastRestockDay, remaining));
        }
        foreach (CommerceDefinition definition in catalog.All.Values)
        {
            if (CommerceCatalog.KindOf(definition) == CommerceKind.Itinerant) continue;
            if (!shops.ContainsKey(definition.Id))
                shops.Add(definition.Id, InitialShop(definition, currentDay));
        }

        CommerceItinerantState? itinerant = null;
        if (data.Itinerant is CommerceItinerantStateSaveData savedItinerant)
        {
            CommerceDefinition? definition = savedItinerant.CommerceId is string commerceId
                ? catalog.TryGet(commerceId, out CommerceDefinition? found) ? found : null
                : catalog.All.Values.FirstOrDefault(entry => CommerceCatalog.KindOf(entry) == CommerceKind.Itinerant);
            if (definition is null || CommerceCatalog.KindOf(definition) != CommerceKind.Itinerant)
                throw new InvalidDataException("O save comercial referencia comerciante itinerante desconhecido.");
            if (savedItinerant.VisitDay < 0)
                throw new InvalidDataException("O dia da visita itinerante é inválido.");
            if (savedItinerant.Offers is null || savedItinerant.Offers.Length == 0
                || savedItinerant.Offers.Length > definition.ItinerantOfferCount)
                throw new InvalidDataException("A oferta itinerante salva tem quantidade inválida.");
            var pool = new HashSet<string>(definition.ItinerantPool ?? [], StringComparer.Ordinal);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var offers = new CommerceItinerantOfferState[savedItinerant.Offers.Length];
            for (int index = 0; index < offers.Length; index++)
            {
                CommerceItinerantOfferSaveData offer = savedItinerant.Offers[index]
                    ?? throw new InvalidDataException($"Oferta itinerante {index} é nula.");
                if (!pool.Contains(offer.ItemId))
                    throw new InvalidDataException($"Item '{offer.ItemId}' não pertence ao pool itinerante.");
                if (!seen.Add(offer.ItemId))
                    throw new InvalidDataException($"Item itinerante repetido '{offer.ItemId}'.");
                if (offer.RemainingStock < 0 || offer.RemainingStock > definition.ItinerantStock)
                    throw new InvalidDataException($"Estoque itinerante inválido para '{offer.ItemId}'.");
                if (offer.UnitPrice < 1 || offer.UnitPrice > EconomyPricing.MaximumGold)
                    throw new InvalidDataException($"Preço itinerante inválido para '{offer.ItemId}'.");
                long minimum = pricing.GetSellPrice(items, offer.ItemId, CropQuality.Normal,
                    definition.ItinerantPriceMinPercent);
                long maximum = pricing.GetSellPrice(items, offer.ItemId, CropQuality.Normal,
                    definition.ItinerantPriceMaxPercent);
                if (offer.UnitPrice < minimum || offer.UnitPrice > maximum)
                    throw new InvalidDataException(
                        $"Preço itinerante fora da faixa auditável para '{offer.ItemId}'.");
                int maxPer = offer.MaxPerTransaction;
                int configuredMax = definition.ItinerantMaxPerTransaction;
                if (maxPer < 0 || maxPer > definition.ItinerantStock
                    || (configuredMax > 0 && maxPer > configuredMax))
                    throw new InvalidDataException(
                        $"Limite por transação inválido para a oferta itinerante '{offer.ItemId}'.");
                offers[index] = new CommerceItinerantOfferState(offer.ItemId, offer.RemainingStock,
                    offer.UnitPrice, maxPer);
            }
            itinerant = new CommerceItinerantState(definition.Id, savedItinerant.VisitDay, offers);
        }
        return new CommerceState(shops, itinerant, data.UnlockedFlags is null ? [] : (string[])data.UnlockedFlags.Clone(), 0);
    }

    public CommerceStateSaveData Capture()
    {
        var shops = _shops.Values.OrderBy(entry => entry.Id, StringComparer.Ordinal)
            .Select(entry => new CommerceShopStateSaveData
            {
                Id = entry.Id,
                LastRestockDay = entry.LastRestockDay,
                Offers = entry.RemainingStocks.OrderBy(pair => pair.Key, StringComparer.Ordinal)
                    .Select(pair => new CommerceOfferStateSaveData
                    {
                        ItemId = pair.Key,
                        RemainingStock = pair.Value,
                    }).ToArray(),
            }).ToArray();
        CommerceItinerantStateSaveData? itinerant = Itinerant is null ? null : new CommerceItinerantStateSaveData
        {
            CommerceId = Itinerant.CommerceId,
            VisitDay = Itinerant.VisitDay,
            Offers = Itinerant.Offers.Select(offer => new CommerceItinerantOfferSaveData
            {
                ItemId = offer.ItemId,
                RemainingStock = offer.RemainingStock,
                UnitPrice = offer.UnitPrice,
                MaxPerTransaction = offer.MaxPerTransaction,
            }).ToArray(),
        };
        return new CommerceStateSaveData
        {
            Shops = shops,
            Itinerant = itinerant,
            UnlockedFlags = _flags.Length == 0 ? null : (string[])_flags.Clone(),
        };
    }

    /// <summary>Reposição canônica por data: uma única aplicação por dia, idempotente em reload.</summary>
    public CommerceState Restock(CommerceCatalog catalog, long day)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        if (day < 0) throw new ArgumentOutOfRangeException(nameof(day));
        bool changed = false;
        var shops = new Dictionary<string, CommerceShopState>(StringComparer.Ordinal);
        foreach (CommerceShopState current in _shops.Values)
        {
            CommerceDefinition definition = catalog.Get(current.Id);
            if (day <= current.LastRestockDay)
            {
                shops.Add(current.Id, current);
                continue;
            }
            var remaining = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (CommerceOfferDefinition offer in definition.Offers ?? [])
                if (string.Equals(offer.StockRule, "daily", StringComparison.Ordinal))
                    remaining.Add(offer.ItemId, offer.Stock);
            shops.Add(current.Id, new CommerceShopState(current.Id, day, remaining));
            changed = true;
        }
        return changed ? new CommerceState(shops, Itinerant, _flags, Revision + 1) : this;
    }

    /// <summary>
    /// Gera a oferta da visita usando somente seed + dia + identidade do comércio, sem tocar no
    /// RNG global. Repetir no mesmo dia devolve a mesma oferta; o consumo fica no snapshot.
    /// </summary>
    public CommerceState EnsureItinerantOffer(CommerceCatalog catalog, ItemCatalog items,
        EconomyPricing pricing, uint seed, long worldTicks)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(pricing);
        if (worldTicks < 0) throw new ArgumentOutOfRangeException(nameof(worldTicks));
        long day = GameCalendar.DayIndex(worldTicks);
        CommerceDefinition? definition = catalog.All.Values
            .FirstOrDefault(entry => CommerceCatalog.KindOf(entry) == CommerceKind.Itinerant);
        if (definition is null) return this;
        int weekday = (int)(day % 7);
        if (definition.ItinerantVisitDays?.Contains(weekday) != true) return this;
        if (Itinerant is not null && Itinerant.CommerceId == definition.Id && Itinerant.VisitDay == day
            && Itinerant.Offers.Length > 0)
            return this;
        string[] pool = (definition.ItinerantPool ?? []).ToArray();
        ulong state = (ulong)seed ^ (ulong)day * 0x9E3779B97F4A7C15UL ^ StableHash(definition.Id);
        var rng = new DeterministicRandom(state == 0 ? 0xD1B54A32D192ED03UL : state);
        for (int index = pool.Length - 1; index > 0; index--)
        {
            int swap = rng.NextBounded(index + 1);
            (pool[index], pool[swap]) = (pool[swap], pool[index]);
        }
        var offers = new CommerceItinerantOfferState[definition.ItinerantOfferCount];
        int span = definition.ItinerantPriceMaxPercent - definition.ItinerantPriceMinPercent + 1;
        for (int index = 0; index < offers.Length; index++)
        {
            string itemId = pool[index];
            int percent = definition.ItinerantPriceMinPercent + rng.NextBounded(span);
            long unitPrice = pricing.GetSellPrice(items, itemId, CropQuality.Normal, percent);
            int limit = definition.ItinerantMaxPerTransaction > 0
                ? definition.ItinerantMaxPerTransaction
                : definition.ItinerantStock;
            offers[index] = new CommerceItinerantOfferState(itemId, definition.ItinerantStock, unitPrice, limit);
        }
        return new CommerceState(CloneShops(), new CommerceItinerantState(definition.Id, day, offers),
            _flags, Revision + 1);
    }

    public int RemainingShopStock(CommerceCatalog catalog, string commerceId, string itemId)
    {
        CommerceDefinition definition = catalog.Get(commerceId);
        CommerceOfferDefinition? offer = definition.Offers?.FirstOrDefault(entry => entry.ItemId == itemId);
        if (offer is null) return 0;
        if (string.Equals(offer.StockRule, "infinite", StringComparison.Ordinal)) return -1;
        return _shops.TryGetValue(commerceId, out CommerceShopState? state)
            ? state.RemainingStocks.GetValueOrDefault(itemId)
            : offer.Stock;
    }

    public bool TryConsumeOffer(CommerceCatalog catalog, string commerceId, string itemId, int quantity,
        out CommerceState? updated)
    {
        updated = null;
        if (quantity < 1) return false;
        CommerceDefinition definition = catalog.Get(commerceId);
        if (CommerceCatalog.KindOf(definition) == CommerceKind.Itinerant)
        {
            if (Itinerant is null || Itinerant.CommerceId != commerceId) return false;
            int index = Array.FindIndex(Itinerant.Offers,
                offer => string.Equals(offer.ItemId, itemId, StringComparison.Ordinal));
            if (index < 0 || Itinerant.Offers[index].RemainingStock < quantity) return false;
            var offers = (CommerceItinerantOfferState[])Itinerant.Offers.Clone();
            offers[index] = offers[index] with
            {
                RemainingStock = offers[index].RemainingStock - quantity,
            };
            updated = new CommerceState(CloneShops(), Itinerant with { Offers = offers }, _flags, Revision + 1);
            return true;
        }
        CommerceOfferDefinition? offer = definition.Offers?.FirstOrDefault(entry => entry.ItemId == itemId);
        if (offer is null) return false;
        if (string.Equals(offer.StockRule, "infinite", StringComparison.Ordinal))
        {
            updated = this;
            return true;
        }
        if (!_shops.TryGetValue(commerceId, out CommerceShopState? shop)) return false;
        int remaining = shop.RemainingStocks.GetValueOrDefault(itemId);
        if (remaining < quantity) return false;
        var stocks = new Dictionary<string, int>(shop.RemainingStocks, StringComparer.Ordinal)
        {
            [itemId] = remaining - quantity,
        };
        var shops = new Dictionary<string, CommerceShopState>(_shops, StringComparer.Ordinal)
        {
            [commerceId] = shop with { RemainingStocks = stocks },
        };
        updated = new CommerceState(shops, Itinerant, _flags, Revision + 1);
        return true;
    }

    internal static void ValidateSaveStructure(CommerceStateSaveData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        var shopIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (CommerceShopStateSaveData shop in data.Shops ?? [])
        {
            if (shop is null) throw new InvalidDataException("Loja salva nula.");
            if (string.IsNullOrWhiteSpace(shop.Id) || !shopIds.Add(shop.Id))
                throw new InvalidDataException($"ID de loja salvo inválido ou repetido '{shop.Id}'.");
            if (shop.LastRestockDay < 0)
                throw new InvalidDataException($"Dia de reposição negativo na loja '{shop.Id}'.");
            var items = new HashSet<string>(StringComparer.Ordinal);
            foreach (CommerceOfferStateSaveData offer in shop.Offers ?? [])
            {
                if (offer is null || string.IsNullOrWhiteSpace(offer.ItemId) || !items.Add(offer.ItemId))
                    throw new InvalidDataException($"Oferta salva inválida ou repetida na loja '{shop.Id}'.");
                if (offer.RemainingStock < 0)
                    throw new InvalidDataException($"Estoque negativo salvo em '{shop.Id}/{offer.ItemId}'.");
            }
        }
        if (data.Itinerant is CommerceItinerantStateSaveData itinerant)
        {
            if (itinerant.VisitDay < 0)
                throw new InvalidDataException("Dia de visita itinerante negativo.");
            if (itinerant.Offers is null || itinerant.Offers.Length == 0)
                throw new InvalidDataException("Oferta itinerante salva vazia.");
            var items = new HashSet<string>(StringComparer.Ordinal);
            foreach (CommerceItinerantOfferSaveData offer in itinerant.Offers)
            {
                if (offer is null || string.IsNullOrWhiteSpace(offer.ItemId) || !items.Add(offer.ItemId))
                    throw new InvalidDataException("Oferta itinerante salva inválida ou repetida.");
                if (offer.RemainingStock < 0 || offer.UnitPrice < 1 || offer.MaxPerTransaction < 0)
                    throw new InvalidDataException($"Valores itinerantes salvos inválidos para '{offer.ItemId}'.");
            }
        }
        var flags = new HashSet<string>(StringComparer.Ordinal);
        foreach (string flag in data.UnlockedFlags ?? [])
        {
            if (string.IsNullOrWhiteSpace(flag) || flag.Length > 64 || flag.Any(char.IsControl) || !flags.Add(flag))
                throw new InvalidDataException("Flag de desbloqueio salva inválida ou repetida.");
        }
    }

    private static CommerceShopState InitialShop(CommerceDefinition definition, long day)
    {
        var remaining = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (CommerceOfferDefinition offer in definition.Offers ?? [])
            if (string.Equals(offer.StockRule, "daily", StringComparison.Ordinal))
                remaining.Add(offer.ItemId, offer.Stock);
        return new CommerceShopState(definition.Id, day, remaining);
    }

    private Dictionary<string, CommerceShopState> CloneShops() =>
        new(_shops, StringComparer.Ordinal);

    private static ulong StableHash(string text)
    {
        ulong hash = 14695981039346656037UL;
        foreach (char character in text)
        {
            hash ^= character;
            hash *= 1099511628211UL;
        }
        return hash;
    }

}