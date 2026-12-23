using System.Text.Json;
using System.Text.Json.Serialization;
using CCChaos.Engine.Containers;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;

namespace CCChaos.Game.Economy;

/// <summary>Formato legado de um dos 36 slots usados pela primeira versão da remessa.</summary>
internal sealed record ShippingSlotSaveData
{
    public string? ItemId { get; init; }
    public int Quantity { get; init; }
    public Dictionary<string, string>? Attributes { get; init; }
}

/// <summary>Uma pilha enviada, mantida em ordem para permitir desfazer somente a última.</summary>
internal sealed record ShippingItemSaveData
{
    public required string ItemId { get; init; }
    public required int Quantity { get; init; }
    public Dictionary<string, string>? Attributes { get; init; }

    /// <summary>Preço unitário fixado no depósito; ausente apenas em saves anteriores à fixação.</summary>
    public long? UnitPrice { get; init; }
    public long? TotalPrice { get; init; }
    public long? DepositDay { get; init; }
    public string? IdempotencyKey { get; init; }
}

/// <summary>
/// Conteúdo pendente da caixa. Saves anteriores usam Slots; saves atuais usam Items, uma lista
/// ordenada sem capacidade fixa. Restore migra Slots para Items em memória.
/// </summary>
internal sealed record ShippingBinSaveData
{
    private readonly int? _retrievableCount;

    public ShippingItemSaveData[]? Items { get; init; }

    /// <summary>
    /// Quantidade de entradas finais que formam o último grupo recuperável. Ausente em saves
    /// anteriores ao D096; nulo explícito é inválido. Capture sempre grava um valor, inclusive 0.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? RetrievableCount
    {
        get => _retrievableCount;
        init => _retrievableCount = value
            ?? throw new JsonException("O contador recuperável da remessa presente não pode ser nulo.");
    }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ShippingSlotSaveData[]? Slots { get; init; }

    public void ValidateStructure() => ShippingBin.ValidateBinStructure(this);
}

internal enum ShippingSummaryPresentationState
{
    Pending = 0,
    Dismissed = 1,
}

/// <summary>Linha agregada do resumo de uma remessa vendida (item, qualidade e preço).</summary>
internal sealed record ShippingSummaryLineSaveData
{
    public required string ItemId { get; init; }
    public required int Quantity { get; init; }
    public required CropQuality Quality { get; init; }
    public required long UnitPrice { get; init; }
    public required long TotalPrice { get; init; }

    /// <summary>Categoria fixada na liquidação; ausente apenas em saves anteriores à 29-B.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? CategoryId { get; init; }
}

internal sealed record ShippingSummaryCategorySaveData
{
    public required string CategoryId { get; init; }
    public required long TotalGold { get; init; }
}

/// <summary>Resumo persistido da remessa paga no início do dia indicado.</summary>
internal sealed record ShippingSummarySaveData
{
    /// <summary>Dia de apresentação/manhã seguinte (compatível com o campo histórico Day).</summary>
    public required long Day { get; init; }
    public required long TotalGold { get; init; }
    public required ShippingSummaryLineSaveData[] Items { get; init; }
    public long? BalanceBefore { get; init; }
    public long? BalanceAfter { get; init; }
    public long? DirectSaleGold { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? SummaryId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? ShipmentDate { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? PresentationDate { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? SettlementTransactionId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ShippingSummaryCategorySaveData[]? Categories { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public ShippingSummaryPresentationState PresentationState { get; init; }

    public bool IsPendingPresentation => PresentationState == ShippingSummaryPresentationState.Pending;
    public long ResolvePresentationDate() => PresentationDate ?? Day;
    public long ResolveShipmentDate() => ShipmentDate ?? Math.Max(0, ResolvePresentationDate() - 1);
    public string ResolveSummaryId() => SummaryId ?? $"shipping-summary:{ResolvePresentationDate()}";
    public string ResolveSettlementTransactionId() =>
        SettlementTransactionId ?? $"shipping-payment:{ResolvePresentationDate()}";

    public void ValidateStructure() => ShippingBin.ValidateSummaryStructure(this);

    public void Validate(EconomyPricing pricing, ItemCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(pricing);
        ArgumentNullException.ThrowIfNull(catalog);
        ValidateStructure();
        foreach (ShippingSummaryLineSaveData line in Items)
        {
            ItemDefinition item = catalog.Get(line.ItemId);
            if (!pricing.TryGetItemPrice(line.ItemId, out EconomyItemPrice? price)
                || price is null || !price.Sellable)
                throw new InvalidDataException(
                    $"O resumo de remessa referencia item não vendável '{line.ItemId}'.");
            if (line.Quality != CropQuality.Normal && item.Category != ItemCategory.Produce)
                throw new InvalidDataException(
                    $"O resumo de remessa atribui qualidade a item não produzido '{line.ItemId}'.");
        }
    }
}

/// <summary>Resultado da venda integral da remessa: carteira, caixa limpa e resumo opcional.</summary>
internal sealed record ShippingSale(Wallet Wallet, ShippingBinSaveData ClearedBin,
    ShippingSummarySaveData? Summary);

/// <summary>Candidato imutável de mudança da caixa, publicado somente após validar o inventário.</summary>
internal sealed record ShippingBinState(ItemStack[] Items, int RetrievableCount,
    long?[] UnitPrices, long?[] TotalPrices, long?[] DepositDays, string?[] IdempotencyKeys);

/// <summary>
/// Remessa ordenada e sem grade de armazenamento. Cada interação acrescenta uma pilha e somente
/// o grupo do último tipo/qualidade enviado pode voltar ao inventário antes da venda diária;
/// envios anteriores permanecem pendentes de pagamento, mas irrecuperáveis.
/// </summary>
internal sealed class ShippingBin
{
    // Mantido para reconhecer e migrar o formato de save anterior; não limita a remessa atual.
    public const int SlotCount = 36;
    public const string WalletReason = "shipping";

    private ItemStack[] _items;
    private long?[] _unitPrices;
    private long?[] _totalPrices;
    private long?[] _depositDays;
    private string?[] _keys;
    private int _retrievableCount;

    private ShippingBin(ItemStack[] items, int retrievableCount, long?[]? unitPrices = null,
        long?[]? totalPrices = null, long?[]? depositDays = null, string?[]? keys = null)
    {
        int length = items.Length;
        _items = items;
        _retrievableCount = retrievableCount;
        _unitPrices = ResizeMetadata(unitPrices, length);
        _totalPrices = ResizeMetadata(totalPrices, length);
        _depositDays = ResizeMetadata(depositDays, length);
        _keys = ResizeKeys(keys, length);
    }

    private static long?[] ResizeMetadata(long?[]? values, int length)
    {
        var result = new long?[length];
        if (values is not null) Array.Copy(values, result, Math.Min(values.Length, length));
        return result;
    }

    private static string?[] ResizeKeys(string?[]? values, int length)
    {
        var result = new string?[length];
        if (values is not null) Array.Copy(values, result, Math.Min(values.Length, length));
        return result;
    }

    public IReadOnlyList<ItemStack> Items => _items;

    /// <summary>
    /// Agrega o grupo recuperável atual (o último tipo/qualidade enviado). Envios anteriores
    /// continuam pendentes para a venda diária, mas não são devolvidos.
    /// </summary>
    public ItemStack? LastItem
    {
        get
        {
            if (_retrievableCount == 0) return null;
            int start = _items.Length - _retrievableCount;
            ItemStack first = _items[start];
            int quantity = 0;
            for (int index = start; index < _items.Length; index++)
            {
                if (!SameGroup(first, _items[index]))
                    throw new InvalidOperationException("O grupo recuperável da remessa está inconsistente.");
                try
                {
                    quantity = checked(quantity + _items[index].Quantity);
                }
                catch (OverflowException)
                {
                    throw new InvalidDataException(
                        $"A quantidade recuperável de '{first.ItemId}' excede o limite inteiro.");
                }
            }
            return new ItemStack(first.ItemId, quantity, CopyAttributes(first.Attributes));
        }
    }

    public bool IsEmpty => _items.Length == 0;
    public bool HasUnretrievableItems => _items.Length > _retrievableCount;
    public int RetrievableCount => _retrievableCount;
    public long? LastDepositDay => _retrievableCount > 0 ? _depositDays[^1] : null;
    public long? LastUnitPrice => _retrievableCount > 0 ? _unitPrices[^1] : null;
    public long? LastTotalPrice => _retrievableCount > 0 ? _totalPrices[^1] : null;
    public string? LastIdempotencyKey => _retrievableCount > 0 ? _keys[^1] : null;

    /// <summary>
    /// Valor que a venda diária pagaria pela caixa atual, respeitando preços já fixados no
    /// depósito. É apenas leitura para relatórios/HUD; não liquida nem altera a remessa.
    /// </summary>
    public long ExpectedGold(EconomyPricing pricing, ItemCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(pricing);
        ArgumentNullException.ThrowIfNull(catalog);
        Int128 total = 0;
        for (int index = 0; index < _items.Length; index++)
        {
            ItemStack stack = _items[index];
            CropQuality quality = InventoryQuality.FromAttributes(stack.Attributes);
            long unitPrice;
            if (_unitPrices[index] is long fixedUnit)
            {
                unitPrice = fixedUnit;
            }
            else
            {
                if (!catalog.TryGet(stack.ItemId, out ItemDefinition? item) || item is null
                    || !pricing.TryGetItemPrice(stack.ItemId, out EconomyItemPrice? price)
                    || price is null || !price.Sellable)
                    continue;
                unitPrice = pricing.GetSellPrice(item.Category, stack.ItemId, quality);
            }
            if (unitPrice < 1) continue;
            total += (Int128)unitPrice * stack.Quantity;
            if (total > EconomyPricing.MaximumGold) return EconomyPricing.MaximumGold;
        }
        return (long)total;
    }

    public static ShippingBin Create(ItemCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        return new ShippingBin([], 0);
    }

    public static ShippingBin Restore(ShippingBinSaveData? data, ItemCatalog catalog, EconomyPricing pricing)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(pricing);
        if (data is null) return Create(catalog);
        ValidateBinStructure(data);

        ShippingItemSaveData[] entries = data.Items ?? ConvertLegacySlots(data.Slots!);
        int retrievableCount = ResolveRetrievableCount(data, entries);
        var stacks = new ItemStack[entries.Length];
        var unitPrices = new long?[entries.Length];
        var totalPrices = new long?[entries.Length];
        var depositDays = new long?[entries.Length];
        var keys = new string?[entries.Length];
        for (int index = 0; index < entries.Length; index++)
        {
            ShippingItemSaveData entry = entries[index];
            if (!catalog.TryGet(entry.ItemId, out ItemDefinition? item) || item is null)
                throw new InvalidDataException($"A remessa referencia item desconhecido '{entry.ItemId}'.");
            if (!pricing.TryGetItemPrice(entry.ItemId, out EconomyItemPrice? price)
                || price is null || !price.Sellable)
                throw new InvalidDataException($"A remessa contém item não vendável '{entry.ItemId}'.");
            CropQuality quality = InventoryQuality.FromAttributes(entry.Attributes);
            if (quality != CropQuality.Normal && item.Category != ItemCategory.Produce)
                throw new InvalidDataException(
                    $"A remessa atribui qualidade a item não produzido '{entry.ItemId}'.");
            int maximum = item.UsesSingleSlot ? 1 : item.MaxStack;
            if (entry.Quantity < 1 || entry.Quantity > maximum)
                throw new InvalidDataException(
                    $"Quantidade inválida ({entry.Quantity}) para '{entry.ItemId}' na remessa.");
            if (entry.UnitPrice is long unit || entry.TotalPrice is long || entry.DepositDay is long
                || entry.IdempotencyKey is not null)
            {
                if (entry.UnitPrice is not > 0 || entry.TotalPrice is not > 0
                    || entry.DepositDay is not >= 0 || string.IsNullOrWhiteSpace(entry.IdempotencyKey))
                    throw new InvalidDataException(
                        $"O envio {index} da remessa tem preço, dia ou chave fixados incompletos.");
                if ((Int128)entry.UnitPrice.Value * entry.Quantity != entry.TotalPrice.Value)
                    throw new InvalidDataException(
                        $"O total fixado do envio {index} da remessa é inconsistente.");
                if (entry.IdempotencyKey.Length > 128
                    || entry.IdempotencyKey.Any(char.IsControl))
                    throw new InvalidDataException(
                        $"A chave idempotente do envio {index} da remessa é inválida.");
                if (entry.UnitPrice.Value > EconomyPricing.MaximumGold || entry.TotalPrice.Value > EconomyPricing.MaximumGold)
                    throw new InvalidDataException(
                        $"O preço fixado do envio {index} da remessa excede o limite inteiro.");
            }
            stacks[index] = new ItemStack(entry.ItemId, entry.Quantity, CopyAttributes(entry.Attributes));
            unitPrices[index] = entry.UnitPrice;
            totalPrices[index] = entry.TotalPrice;
            depositDays[index] = entry.DepositDay;
            keys[index] = entry.IdempotencyKey;
        }
        return new ShippingBin(stacks, retrievableCount, unitPrices, totalPrices, depositDays, keys);
    }

    public ShippingBinSaveData Capture()
    {
        var entries = new ShippingItemSaveData[_items.Length];
        for (int index = 0; index < _items.Length; index++)
        {
            ItemStack stack = _items[index];
            entries[index] = new ShippingItemSaveData
            {
                ItemId = stack.ItemId,
                Quantity = stack.Quantity,
                Attributes = CopyAttributes(stack.Attributes),
                UnitPrice = _unitPrices[index],
                TotalPrice = _totalPrices[index],
                DepositDay = _depositDays[index],
                IdempotencyKey = _keys[index],
            };
        }
        return new ShippingBinSaveData
        {
            Items = entries,
            RetrievableCount = _retrievableCount,
        };
    }

    internal ShippingBinState PrepareAppend(ItemStack stack)
    {
        ArgumentNullException.ThrowIfNull(stack);
        return AppendCore(stack, null, null, null, null);
    }

    /// <summary>
    /// Prepara o depósito fixando preço unitário, total, dia e chave idempotente. O preço
    /// consultado aqui permanece persistido e não acompanha mudanças posteriores de catálogo.
    /// </summary>
    internal ShippingBinState PrepareAppend(ItemStack stack, EconomyPricing pricing, ItemCatalog catalog,
        long day, long worldTicks = 0, string? idempotencyKey = null)
    {
        ArgumentNullException.ThrowIfNull(stack);
        ArgumentNullException.ThrowIfNull(pricing);
        ArgumentNullException.ThrowIfNull(catalog);
        if (day < 0) throw new ArgumentOutOfRangeException(nameof(day));
        if (worldTicks < 0) throw new ArgumentOutOfRangeException(nameof(worldTicks));
        if (!catalog.TryGet(stack.ItemId, out ItemDefinition? item) || item is null)
            throw new InvalidDataException($"A remessa referencia item desconhecido '{stack.ItemId}'.");
        if (!pricing.TryGetItemPrice(stack.ItemId, out EconomyItemPrice? price)
            || price is null || !price.Sellable)
            throw new InvalidDataException($"A remessa contém item não vendável '{stack.ItemId}'.");
        CropQuality quality = InventoryQuality.FromAttributes(stack.Attributes);
        if (quality != CropQuality.Normal && item.Category != ItemCategory.Produce)
            throw new InvalidDataException(
                $"A remessa atribui qualidade a item não produzido '{stack.ItemId}'.");
        int maximum = item.UsesSingleSlot ? 1 : item.MaxStack;
        if (stack.Quantity < 1 || stack.Quantity > maximum)
            throw new InvalidDataException(
                $"Quantidade inválida ({stack.Quantity}) para '{stack.ItemId}' na remessa.");
        long unitPrice = pricing.GetSellPrice(catalog, stack.ItemId, quality);
        if (unitPrice < 1)
            throw new InvalidDataException($"Preço de venda inválido para '{stack.ItemId}'.");
        Int128 total = (Int128)unitPrice * stack.Quantity;
        if (total > EconomyPricing.MaximumGold)
            throw new InvalidDataException(
                $"O total fixado de '{stack.ItemId}' excede o limite inteiro.");
        string key = idempotencyKey ?? NextDepositKey(day, worldTicks, stack);
        if (string.IsNullOrWhiteSpace(key) || key.Length > 128 || key.Any(char.IsControl))
            throw new InvalidDataException("A chave idempotente do depósito de remessa é inválida.");
        return AppendCore(stack, unitPrice, (long)total, day, key);
    }

    private string NextDepositKey(long day, long worldTicks, ItemStack stack)
    {
        string baseKey = $"shipping-deposit:{day}:{worldTicks}:{_items.Length}:{stack.ItemId}:{stack.Quantity}";
        if (baseKey.Length > 100) baseKey = baseKey[..100];
        string candidate = baseKey;
        int suffix = 0;
        while (Array.IndexOf(_keys, candidate) >= 0) candidate = $"{baseKey}:{++suffix}";
        return candidate;
    }

    private ShippingBinState AppendCore(ItemStack stack, long? unitPrice, long? totalPrice,
        long? depositDay, string? key)
    {
        int length = _items.Length;
        var candidate = new ItemStack[length + 1];
        Array.Copy(_items, candidate, length);
        candidate[^1] = CopyStack(stack);
        var unitPrices = ResizeMetadata(_unitPrices, length + 1);
        var totalPrices = ResizeMetadata(_totalPrices, length + 1);
        var depositDays = ResizeMetadata(_depositDays, length + 1);
        var keys = ResizeKeys(_keys, length + 1);
        unitPrices[^1] = unitPrice;
        totalPrices[^1] = totalPrice;
        depositDays[^1] = depositDay;
        keys[^1] = key;
        int retrievableCount = _retrievableCount > 0 && SameGroup(_items[^1], stack)
            ? _retrievableCount + 1
            : 1;
        return new ShippingBinState(candidate, retrievableCount, unitPrices, totalPrices, depositDays, keys);
    }

    internal void Append(ItemStack stack) => Publish(PrepareAppend(stack));

    internal ShippingBinState PrepareRemoveLast()
    {
        if (_retrievableCount == 0)
            return new ShippingBinState(_items, 0, _unitPrices, _totalPrices, _depositDays, _keys);
        int keep = _items.Length - _retrievableCount;
        var candidate = new ItemStack[keep];
        Array.Copy(_items, candidate, keep);
        var unitPrices = new long?[keep];
        var totalPrices = new long?[keep];
        var depositDays = new long?[keep];
        var keys = new string?[keep];
        Array.Copy(_unitPrices, unitPrices, keep);
        Array.Copy(_totalPrices, totalPrices, keep);
        Array.Copy(_depositDays, depositDays, keep);
        Array.Copy(_keys, keys, keep);
        return new ShippingBinState(candidate, 0, unitPrices, totalPrices, depositDays, keys);
    }

    internal void Publish(ShippingBinState candidate)
    {
        if (candidate.Items is null)
            throw new ArgumentNullException(nameof(candidate));
        if ((uint)candidate.RetrievableCount > (uint)candidate.Items.Length)
            throw new ArgumentOutOfRangeException(nameof(candidate));
        if (candidate.UnitPrices.Length != candidate.Items.Length
            || candidate.TotalPrices.Length != candidate.Items.Length
            || candidate.DepositDays.Length != candidate.Items.Length
            || candidate.IdempotencyKeys.Length != candidate.Items.Length)
            throw new ArgumentOutOfRangeException(nameof(candidate));
        _items = candidate.Items;
        _retrievableCount = candidate.RetrievableCount;
        _unitPrices = candidate.UnitPrices;
        _totalPrices = candidate.TotalPrices;
        _depositDays = candidate.DepositDays;
        _keys = candidate.IdempotencyKeys;
    }

    /// <summary>
    /// Vende todos os envios sobre a carteira informada. A caixa e a carteira de origem
    /// permanecem intactas; falhas de preço, overflow ou limite não publicam estado parcial.
    /// </summary>
    public static ShippingSale SellAll(ShippingBin bin, Wallet wallet, EconomyPricing pricing,
        ItemCatalog catalog, long day)
    {
        ArgumentNullException.ThrowIfNull(bin);
        ArgumentNullException.ThrowIfNull(wallet);
        ArgumentNullException.ThrowIfNull(pricing);
        ArgumentNullException.ThrowIfNull(catalog);
        if (day < 0)
            throw new ArgumentOutOfRangeException(nameof(day), "O dia da remessa não pode ser negativo.");

        var quantities = new Dictionary<(string ItemId, CropQuality Quality, long UnitPrice), int>();
        for (int index = 0; index < bin._items.Length; index++)
        {
            ItemStack stack = bin._items[index];
            if (!catalog.TryGet(stack.ItemId, out ItemDefinition? item) || item is null)
                throw new InvalidDataException($"A remessa contém item desconhecido '{stack.ItemId}'.");
            if (!pricing.TryGetItemPrice(stack.ItemId, out EconomyItemPrice? price)
                || price is null || !price.Sellable)
                throw new InvalidDataException(
                    $"A remessa contém item não vendável '{stack.ItemId}'.");
            CropQuality quality = InventoryQuality.FromAttributes(stack.Attributes);
            if (quality != CropQuality.Normal && item.Category != ItemCategory.Produce)
                throw new InvalidDataException(
                    $"A remessa atribui qualidade a item não produzido '{stack.ItemId}'.");
            long unitPrice = bin._unitPrices[index] ?? pricing.GetSellPrice(catalog, stack.ItemId, quality);
            if (unitPrice < 1)
                throw new InvalidDataException($"Preço de venda inválido para '{stack.ItemId}'.");
            if (bin._totalPrices[index] is long fixedTotal
                && (Int128)unitPrice * stack.Quantity != fixedTotal)
                throw new InvalidDataException(
                    $"O total fixado do envio {index} de '{stack.ItemId}' está inconsistente.");
            var key = (stack.ItemId, quality, unitPrice);
            int combined;
            try
            {
                combined = checked(quantities.GetValueOrDefault(key) + stack.Quantity);
            }
            catch (OverflowException)
            {
                throw new InvalidDataException(
                    $"A quantidade de '{stack.ItemId}' na remessa excede o limite inteiro.");
            }
            quantities[key] = combined;
        }

        var keys = quantities.Keys
            .OrderBy(key => key.ItemId, StringComparer.Ordinal)
            .ThenBy(key => key.Quality)
            .ThenBy(key => key.UnitPrice)
            .ToArray();
        if (keys.Length == 0)
            return new ShippingSale(wallet, EmptyState(), null);

        var lines = new ShippingSummaryLineSaveData[keys.Length];
        var categoryTotals = new Dictionary<string, long>(StringComparer.Ordinal);
        Int128 totalGold = 0;
        for (int index = 0; index < keys.Length; index++)
        {
            (string itemId, CropQuality quality, long unitPrice) = keys[index];
            int quantity = quantities[keys[index]];
            Int128 lineTotal = (Int128)unitPrice * quantity;
            if (lineTotal > wallet.MaximumGold)
                throw new InvalidDataException(
                    $"O total da linha de remessa de '{itemId}' excede o limite inteiro.");
            string categoryId = ShippingCategoryCatalog.Classify(catalog.Get(itemId)).Id;
            lines[index] = new ShippingSummaryLineSaveData
            {
                ItemId = itemId,
                Quantity = quantity,
                Quality = quality,
                UnitPrice = unitPrice,
                TotalPrice = (long)lineTotal,
                CategoryId = categoryId,
            };
            categoryTotals.TryGetValue(categoryId, out long categoryTotal);
            categoryTotals[categoryId] = checked(categoryTotal + (long)lineTotal);
            totalGold += lineTotal;
        }
        if (totalGold > wallet.MaximumGold)
            throw new InvalidDataException(
                $"A remessa excede o limite de ouro da carteira ({wallet.MaximumGold}).");
        long payment = (long)totalGold;
        long worldTicks;
        try
        {
            worldTicks = checked(day * GameCalendar.DayLengthTicks);
        }
        catch (OverflowException)
        {
            throw new InvalidDataException("O dia da remessa excede o intervalo de tempo suportado.");
        }
        string idempotencyKey = $"shipping-payment:{day}";
        var transaction = new WalletTransaction(
            idempotencyKey,
            WalletTransactionType.ShippingPayment,
            WalletReason,
            payment,
            worldTicks,
            Channel: "shipping",
            Metadata: $"shipping:{day}:{lines.Length}",
            UnitPrice: payment,
            TotalPrice: payment);
        WalletTransactionOutcome outcome = wallet.TryRecord(transaction, out Wallet? updated, out _);
        if (outcome == WalletTransactionOutcome.Duplicate)
            return new ShippingSale(wallet, EmptyState(), null);
        if (outcome != WalletTransactionOutcome.Applied || updated is null)
            throw new InvalidDataException("Não foi possível creditar o pagamento da remessa.");

        long directSaleGold = 0;
        foreach (WalletEntrySaveData entry in wallet.Entries)
        {
            if (entry.Type == WalletTransactionType.DirectSale && entry.Delta > 0
                && entry.Day == day - 1)
            {
                if (entry.Delta > long.MaxValue - directSaleGold) directSaleGold = long.MaxValue;
                else directSaleGold += entry.Delta;
            }
        }
        var categories = ShippingCategoryCatalog.Ordered
            .Where(definition => categoryTotals.ContainsKey(definition.Id))
            .Select(definition => new ShippingSummaryCategorySaveData
            {
                CategoryId = definition.Id,
                TotalGold = categoryTotals[definition.Id],
            })
            .ToArray();
        var summary = new ShippingSummarySaveData
        {
            Day = day,
            TotalGold = payment,
            Items = lines,
            BalanceBefore = wallet.Gold,
            BalanceAfter = updated.Gold,
            DirectSaleGold = directSaleGold,
            SummaryId = $"shipping-summary:{day}",
            ShipmentDate = Math.Max(0, day - 1),
            PresentationDate = day,
            SettlementTransactionId = idempotencyKey,
            Categories = categories,
            PresentationState = ShippingSummaryPresentationState.Pending,
        };
        return new ShippingSale(updated, EmptyState(), summary);
    }

    internal static void ValidateBinStructure(ShippingBinSaveData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.Items is not null && data.Slots is not null)
            throw new InvalidDataException("A remessa não pode misturar o formato atual e os slots legados.");
        if (data.Items is not null)
        {
            for (int index = 0; index < data.Items.Length; index++)
            {
                ShippingItemSaveData? entry = data.Items[index];
                if (entry is null)
                    throw new InvalidDataException($"O envio {index} da remessa é nulo.");
                ValidateEntry(entry.ItemId, entry.Quantity, entry.Attributes, index);
                ValidateEntryMetadata(entry, index);
            }
            int count = data.RetrievableCount ?? InferRetrievableCount(data.Items);
            ValidateRetrievableCount(data.Items, count);
            return;
        }

        if (data.Slots is null)
            throw new InvalidDataException("A remessa precisa declarar os envios ou os slots legados.");
        if (data.RetrievableCount is not null)
            throw new InvalidDataException(
                "A remessa legada em slots não pode declarar contagem recuperável.");
        if (data.Slots.Length != SlotCount)
            throw new InvalidDataException($"A remessa legada precisa ter exatamente {SlotCount} slots.");
        for (int index = 0; index < data.Slots.Length; index++)
        {
            ShippingSlotSaveData? slot = data.Slots[index];
            if (slot is null)
                throw new InvalidDataException($"O slot legado {index} da remessa é nulo.");
            if (slot.ItemId is null)
            {
                if (slot.Quantity != 0 || slot.Attributes is not null)
                    throw new InvalidDataException(
                        $"O slot legado vazio {index} possui quantidade ou atributos.");
                continue;
            }
            ValidateEntry(slot.ItemId, slot.Quantity, slot.Attributes, index);
        }
    }

    internal static void ValidateSummaryStructure(ShippingSummarySaveData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.Day < 0)
            throw new InvalidDataException("O resumo de remessa tem dia negativo.");
        if (data.Items is null || data.Items.Length == 0)
            throw new InvalidDataException("O resumo de remessa precisa conter ao menos uma linha.");
        if (data.TotalGold < 1 || data.TotalGold > int.MaxValue)
            throw new InvalidDataException("O total do resumo de remessa está fora dos limites.");
        if ((data.BalanceBefore is null) != (data.BalanceAfter is null))
            throw new InvalidDataException("O resumo de remessa tem saldo anterior/novo incompleto.");
        if (data.BalanceBefore is long before)
        {
            long after = data.BalanceAfter!.Value;
            if (before < 0 || before > EconomyPricing.MaximumGold || after < 0
                || after > EconomyPricing.MaximumGold || after != before + data.TotalGold)
                throw new InvalidDataException("O resumo de remessa tem saldos inconsistentes com o total.");
        }
        if (data.DirectSaleGold is < 0)
            throw new InvalidDataException("O resumo de remessa tem venda direta negativa.");
        if (data.PresentationState is not (ShippingSummaryPresentationState.Pending
            or ShippingSummaryPresentationState.Dismissed))
            throw new InvalidDataException("O resumo de remessa tem estado de apresentação inválido.");
        if (data.SummaryId is not null && !IsValidMetadataId(data.SummaryId))
            throw new InvalidDataException("O resumo de remessa tem identificador inválido.");
        if (data.SettlementTransactionId is not null && !IsValidMetadataId(data.SettlementTransactionId))
            throw new InvalidDataException("O resumo de remessa tem identificador de liquidação inválido.");
        if (data.PresentationDate is long presentationDate
            && (presentationDate < 0 || presentationDate != data.Day))
            throw new InvalidDataException("A data de apresentação do resumo não corresponde ao dia.");
        if (data.ShipmentDate is long shipmentDate
            && (shipmentDate < 0 || shipmentDate != Math.Max(0, data.Day - 1)))
            throw new InvalidDataException("A data de envio do resumo não corresponde ao dia anterior.");
        var seen = new HashSet<(string, CropQuality, long)>();
        var lineCategoryTotals = new Dictionary<string, long>(StringComparer.Ordinal);
        Int128 total = 0;
        for (int index = 0; index < data.Items.Length; index++)
        {
            ShippingSummaryLineSaveData? line = data.Items[index];
            if (line is null)
                throw new InvalidDataException($"A linha {index} do resumo de remessa é nula.");
            if (!FarmingIdentifier.IsValid(line.ItemId))
                throw new InvalidDataException($"A linha {index} do resumo tem item inválido.");
            if (line.Quantity < 1)
                throw new InvalidDataException($"A linha {index} do resumo tem quantidade inválida.");
            if (line.Quality is < CropQuality.Normal or > CropQuality.Iridium)
                throw new InvalidDataException($"A linha {index} do resumo tem qualidade inválida.");
            if (line.UnitPrice < 1 || line.TotalPrice < 1)
                throw new InvalidDataException($"A linha {index} do resumo tem preço inválido.");
            if ((Int128)line.UnitPrice * line.Quantity != line.TotalPrice)
                throw new InvalidDataException($"A linha {index} do resumo tem total inconsistente.");
            if (!seen.Add((line.ItemId, line.Quality, line.UnitPrice)))
                throw new InvalidDataException($"A linha {index} do resumo está duplicada.");
            if (line.CategoryId is not null)
            {
                if (!ShippingCategoryCatalog.IsKnown(line.CategoryId))
                    throw new InvalidDataException($"A linha {index} do resumo tem categoria inválida.");
                lineCategoryTotals.TryGetValue(line.CategoryId, out long categoryTotal);
                lineCategoryTotals[line.CategoryId] = checked(categoryTotal + line.TotalPrice);
            }
            total += line.TotalPrice;
        }
        if (total != data.TotalGold)
            throw new InvalidDataException("O total do resumo de remessa não corresponde às linhas.");
        if (data.Categories is not null)
        {
            if (data.Categories.Length == 0)
                throw new InvalidDataException("O resumo de remessa não pode declarar categorias vazias.");
            var categories = new HashSet<string>(StringComparer.Ordinal);
            Int128 categorySum = 0;
            foreach (ShippingSummaryCategorySaveData? category in data.Categories)
            {
                if (category is null)
                    throw new InvalidDataException("O resumo de remessa contém categoria nula.");
                if (!ShippingCategoryCatalog.IsKnown(category.CategoryId))
                    throw new InvalidDataException("O resumo de remessa contém categoria desconhecida.");
                if (!categories.Add(category.CategoryId))
                    throw new InvalidDataException("O resumo de remessa contém categoria duplicada.");
                if (category.TotalGold < 1 || category.TotalGold > int.MaxValue)
                    throw new InvalidDataException("O resumo de remessa contém total de categoria inválido.");
                if (!lineCategoryTotals.TryGetValue(category.CategoryId, out long expected)
                    || expected != category.TotalGold)
                    throw new InvalidDataException(
                        "O total da categoria não corresponde às linhas do resumo.");
                categorySum += category.TotalGold;
            }
            if (lineCategoryTotals.Count != categories.Count)
                throw new InvalidDataException("O resumo de remessa tem linhas sem categoria declarada.");
            if (categorySum != data.TotalGold)
                throw new InvalidDataException("As categorias do resumo não reconciliam com o total.");
        }
    }

    private static bool IsValidMetadataId(string value) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= 128 && !value.Any(char.IsControl);

    private static int ResolveRetrievableCount(ShippingBinSaveData data,
        ShippingItemSaveData[] entries)
    {
        if (data.Items is null) return entries.Length == 0 ? 0 : 1;
        return data.RetrievableCount ?? InferRetrievableCount(entries);
    }

    private static int InferRetrievableCount(ShippingItemSaveData[] entries)
    {
        if (entries.Length == 0) return 0;
        ShippingItemSaveData last = entries[^1];
        CropQuality quality = InventoryQuality.FromAttributes(last.Attributes);
        int count = 1;
        for (int index = entries.Length - 2; index >= 0; index--)
        {
            ShippingItemSaveData entry = entries[index];
            if (!SameGroup(entry.ItemId, InventoryQuality.FromAttributes(entry.Attributes),
                    last.ItemId, quality))
                break;
            count++;
        }
        return count;
    }

    private static void ValidateRetrievableCount(ShippingItemSaveData[] entries, int count)
    {
        if (count < 0 || count > entries.Length)
            throw new InvalidDataException(
                $"A contagem recuperável ({count}) da remessa está fora dos envios existentes.");
        if (count <= 1) return;
        int start = entries.Length - count;
        ShippingItemSaveData first = entries[start];
        CropQuality quality = InventoryQuality.FromAttributes(first.Attributes);
        for (int index = start + 1; index < entries.Length; index++)
        {
            ShippingItemSaveData entry = entries[index];
            if (!SameGroup(first.ItemId, quality,
                    entry.ItemId, InventoryQuality.FromAttributes(entry.Attributes)))
                throw new InvalidDataException(
                    "O grupo recuperável da remessa contém itens ou qualidades diferentes.");
        }
    }

    private static bool SameGroup(ItemStack left, ItemStack right) =>
        SameGroup(left.ItemId, InventoryQuality.FromAttributes(left.Attributes),
            right.ItemId, InventoryQuality.FromAttributes(right.Attributes));

    private static bool SameGroup(string leftItemId, CropQuality leftQuality,
        string rightItemId, CropQuality rightQuality) =>
        string.Equals(leftItemId, rightItemId, StringComparison.Ordinal)
        && leftQuality == rightQuality;

    private static ShippingItemSaveData[] ConvertLegacySlots(ShippingSlotSaveData[] slots)
    {
        var entries = new List<ShippingItemSaveData>(slots.Length);
        foreach (ShippingSlotSaveData slot in slots)
        {
            if (slot.ItemId is null) continue;
            entries.Add(new ShippingItemSaveData
            {
                ItemId = slot.ItemId,
                Quantity = slot.Quantity,
                Attributes = CopyAttributes(slot.Attributes),
            });
        }
        return entries.ToArray();
    }

    private static void ValidateEntry(string? itemId, int quantity,
        IReadOnlyDictionary<string, string>? attributes, int index)
    {
        if (!FarmingIdentifier.IsValid(itemId))
            throw new InvalidDataException($"O envio {index} da remessa tem item inválido.");
        if (quantity < 1)
            throw new InvalidDataException($"O envio {index} da remessa tem quantidade inválida.");
        ValidateAttributes(attributes, index);
    }

    private static void ValidateEntryMetadata(ShippingItemSaveData entry, int index)
    {
        bool any = entry.UnitPrice is not null || entry.TotalPrice is not null
            || entry.DepositDay is not null || entry.IdempotencyKey is not null;
        if (!any) return;
        if (entry.UnitPrice is not > 0 || entry.TotalPrice is not > 0
            || entry.DepositDay is not >= 0 || string.IsNullOrWhiteSpace(entry.IdempotencyKey))
            throw new InvalidDataException(
                $"O envio {index} da remessa tem preço, dia ou chave fixados incompletos.");
        if ((Int128)entry.UnitPrice.Value * entry.Quantity != entry.TotalPrice.Value)
            throw new InvalidDataException(
                $"O total fixado do envio {index} da remessa é inconsistente.");
        if (entry.IdempotencyKey.Length > 128 || entry.IdempotencyKey.Any(char.IsControl))
            throw new InvalidDataException(
                $"A chave idempotente do envio {index} da remessa é inválida.");
    }

    private static void ValidateAttributes(IReadOnlyDictionary<string, string>? attributes, int index)
    {
        if (attributes is null) return;
        foreach ((string key, string value) in attributes)
        {
            if (string.IsNullOrWhiteSpace(key) || value is null)
                throw new InvalidDataException($"O envio {index} da remessa tem atributo inválido.");
        }
        _ = InventoryQuality.FromAttributes(attributes);
    }

    private static Dictionary<string, string>? CopyAttributes(IReadOnlyDictionary<string, string>? attributes)
    {
        if (attributes is null || attributes.Count == 0) return null;
        var copy = new Dictionary<string, string>(attributes.Count, StringComparer.Ordinal);
        foreach ((string key, string value) in attributes) copy.Add(key, value);
        return copy;
    }

    private static ItemStack CopyStack(ItemStack stack) =>
        new(stack.ItemId, stack.Quantity, CopyAttributes(stack.Attributes));

    private static ShippingBinSaveData EmptyState() => new() { Items = [], RetrievableCount = 0 };

    internal static ShippingBinSaveData EmptyBinState => EmptyState();
}
