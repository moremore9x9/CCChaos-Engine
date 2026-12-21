using System.Text.Json;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;

namespace CCChaos.Game.Economy;

/// <summary>Finalidade econômica de um lançamento confirmado no histórico da carteira.</summary>
internal enum WalletTransactionType
{
    StartingCapital,
    Purchase,
    DirectSale,
    ShippingDeposit,
    ShippingPayment,
    ReversalRecovery,
    AdministrativeAdjustment,
}

internal enum WalletTransactionDirection
{
    None,
    Debit,
    Credit,
}

internal enum WalletTransactionOutcome
{
    Applied,
    Duplicate,
    Invalid,
}

/// <summary>
/// Lançamento imutável do histórico financeiro. Campos novos são opcionais para que saves
/// anteriores à Fase 29 (somente Sequence/Delta/BalanceAfter/Reason) continuem carregáveis;
/// a restauração preenche a procedência determinística dos lançamentos legados.
/// </summary>
internal sealed record WalletEntrySaveData
{
    public required long Sequence { get; init; }
    public required long Delta { get; init; }
    public required long BalanceAfter { get; init; }
    public required string Reason { get; init; }

    public string? Id { get; init; }
    public WalletTransactionType? Type { get; init; }
    public WalletTransactionDirection? Direction { get; init; }
    public long? BalanceBefore { get; init; }
    public long? Day { get; init; }
    public long? WorldTicks { get; init; }
    public string? ItemId { get; init; }
    public string? ShopId { get; init; }
    public string? Channel { get; init; }
    public int? Quantity { get; init; }
    public CropQuality? Quality { get; init; }
    public string? Metadata { get; init; }
    public long? UnitPrice { get; init; }
    public long? TotalPrice { get; init; }
    public string? IdempotencyKey { get; init; }
}

/// <summary>Estado persistente da carteira, ganhos e histórico limitado.</summary>
internal sealed record WalletSaveData
{
    public required long Gold { get; init; }
    public required long Revision { get; init; }
    public required WalletEntrySaveData[] Entries { get; init; }

    /// <summary>Ganhos brutos acumulados creditados (vendas diretas e pagamentos de remessa).</summary>
    public long? LifetimeEarnings { get; init; }

    /// <summary>Chaves idempotentes recentes, persistidas para impedir crédito/débito duplicado.</summary>
    public string[]? ProcessedKeys { get; init; }

    public void Validate() => Wallet.ValidateStructure(this);
}

/// <summary>Transação estruturada apresentada à carteira antes de qualquer publicação.</summary>
internal sealed record WalletTransaction(
    string IdempotencyKey,
    WalletTransactionType Type,
    string Reason,
    long Delta,
    long WorldTicks = 0,
    string? ItemId = null,
    string? ShopId = null,
    string? Channel = null,
    int Quantity = 0,
    CropQuality? Quality = null,
    string? Metadata = null,
    long UnitPrice = 0,
    long TotalPrice = 0);

/// <summary>
/// Carteira de ouro do jogo, imutável e auditável. Cada alteração gera uma nova instância
/// com revisão monotônica, saldo nunca negativo e histórico encadeado; o save nunca recebe
/// uma mutação parcial. O limite de ouro evita overflow silencioso e segue o teto inteiro
/// de Stardew Valley (2.147.483.647).
/// </summary>
internal sealed class Wallet
{
    public const int MaxLedgerEntries = 64;
    public const int MaxReasonLength = 64;
    public const int MaxIdempotencyKeyLength = 128;
    public const int MaxIdempotencyKeys = 256;
    public const int MaxMetadataLength = 256;
    public const int MaxContextIdLength = 64;
    /// <summary>ID do lançamento deriva de "txn:" + chave idempotente (até 128), sem truncar.</summary>
    public const int MaxEntryIdLength = 4 + MaxIdempotencyKeyLength;
    public const long MaximumSupportedGold = EconomyPricing.MaximumGold;

    private readonly WalletEntrySaveData[] _entries;
    private readonly string[] _processedKeys;

    public long Gold { get; }
    public long Revision { get; }
    public long MaximumGold { get; }
    public long LifetimeEarnings { get; }
    public IReadOnlyList<WalletEntrySaveData> Entries { get; }
    public IReadOnlyList<string> ProcessedKeys { get; }

    private Wallet(long gold, long revision, long maximumGold, long lifetimeEarnings,
        WalletEntrySaveData[] entries, string[] processedKeys)
    {
        Gold = gold;
        Revision = revision;
        MaximumGold = maximumGold;
        LifetimeEarnings = lifetimeEarnings;
        _entries = entries;
        _processedKeys = processedKeys;
        Entries = Array.AsReadOnly(entries);
        ProcessedKeys = Array.AsReadOnly(processedKeys);
    }

    public static Wallet Create(EconomyPricing pricing)
    {
        ArgumentNullException.ThrowIfNull(pricing);
        return new Wallet(pricing.StartingGold, 0, pricing.MaxGold, 0, [], []);
    }

    /// <summary>
    /// Restaura o DTO; ausência de carteira (save legado) cria a carteira inicial. Um estado
    /// presente precisa ser integralmente coerente com os dados autorais de ouro.
    /// </summary>
    public static Wallet Restore(WalletSaveData? data, EconomyPricing pricing)
    {
        ArgumentNullException.ThrowIfNull(pricing);
        if (data is null) return Create(pricing);
        ValidateStructure(data);
        if (data.Gold > pricing.MaxGold)
            throw new InvalidDataException($"O ouro salvo excede o máximo da economia ({pricing.MaxGold}).");
        if (data.Revision == 0)
        {
            if (data.Gold != pricing.StartingGold)
                throw new InvalidDataException(
                    $"Carteira sem histórico deve ter o ouro inicial {pricing.StartingGold}.");
            if (data.LifetimeEarnings is > 0)
                throw new InvalidDataException("Carteira sem histórico não pode ter ganhos acumulados.");
            return new Wallet(data.Gold, 0, pricing.MaxGold, data.LifetimeEarnings ?? 0, [],
                NormalizeProcessedKeys(data.ProcessedKeys, []));
        }

        var entries = new WalletEntrySaveData[data.Entries.Length];
        long previousBalance = pricing.StartingGold;
        bool previousKnown = false;
        for (int index = 0; index < data.Entries.Length; index++)
        {
            WalletEntrySaveData entry = data.Entries[index];
            if (index == 0 && entry.Sequence == 1)
            {
                long expected;
                try
                {
                    expected = checked(pricing.StartingGold + entry.Delta);
                }
                catch (OverflowException)
                {
                    throw new InvalidDataException("O primeiro lançamento da carteira estourou o saldo inteiro.");
                }
                if (expected != entry.BalanceAfter)
                    throw new InvalidDataException("O primeiro lançamento da carteira não parte do ouro inicial.");
                if (entry.BalanceBefore is long before && before != pricing.StartingGold)
                    throw new InvalidDataException("O saldo anterior do primeiro lançamento não é o ouro inicial.");
                previousBalance = entry.BalanceAfter;
                previousKnown = true;
            }
            else if (entry.BalanceBefore is long before && previousKnown && before != previousBalance)
            {
                throw new InvalidDataException(
                    $"O saldo anterior do lançamento {entry.Sequence} não encadeia com o histórico.");
            }
            entries[index] = NormalizeEntry(entry, index == 0 ? null : entries[index - 1],
                index == 0, pricing.StartingGold);
            previousBalance = entry.BalanceAfter;
            previousKnown = true;
        }
        long lifetime = data.LifetimeEarnings ?? DeriveLifetimeEarnings(entries);
        var encodedKeys = new List<string>();
        foreach (WalletEntrySaveData entry in entries)
            if (entry.IdempotencyKey is string key) encodedKeys.Add(key);
        return new Wallet(data.Gold, data.Revision, pricing.MaxGold, lifetime, entries,
            NormalizeProcessedKeys(data.ProcessedKeys, encodedKeys));
    }

    public bool TryApply(long delta, string reason, out Wallet? updated)
    {
        WalletTransactionType type = reason switch
        {
            "buy" => WalletTransactionType.Purchase,
            "sell" => WalletTransactionType.DirectSale,
            "shipping" => WalletTransactionType.ShippingPayment,
            _ => WalletTransactionType.AdministrativeAdjustment,
        };
        long nextRevision = Revision == long.MaxValue ? Revision : Revision + 1;
        string key = $"auto:{nextRevision}";
        var transaction = new WalletTransaction(key, type, reason, delta, 0);
        WalletTransactionOutcome outcome = RecordCore(transaction, allowLegacyShortForm: true,
            out updated, out _);
        return outcome == WalletTransactionOutcome.Applied;
    }

    /// <summary>
    /// Registra uma transação estruturada. A chave idempotente é verificada antes de qualquer
    /// cálculo; repetir a mesma chave devolve Duplicate e preserva a carteira sem novo crédito.
    /// </summary>
    public WalletTransactionOutcome TryRecord(WalletTransaction transaction, out Wallet? updated,
        out WalletEntrySaveData? recorded)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        return RecordCore(transaction, allowLegacyShortForm: false, out updated, out recorded);
    }

    private WalletTransactionOutcome RecordCore(WalletTransaction transaction, bool allowLegacyShortForm,
        out Wallet? updated, out WalletEntrySaveData? recorded)
    {
        updated = null;
        recorded = null;
        if (!IsValidTransaction(transaction, allowLegacyShortForm))
            return WalletTransactionOutcome.Invalid;
        if (ContainsKey(transaction.IdempotencyKey))
        {
            updated = this;
            recorded = _entries.FirstOrDefault(entry =>
                string.Equals(entry.IdempotencyKey, transaction.IdempotencyKey, StringComparison.Ordinal));
            return WalletTransactionOutcome.Duplicate;
        }
        if (Revision == long.MaxValue)
            return WalletTransactionOutcome.Invalid;

        Int128 nextGold = (Int128)Gold + transaction.Delta;
        if (nextGold < 0 || nextGold > MaximumGold)
            return WalletTransactionOutcome.Invalid;
        Int128 nextLifetime = LifetimeEarnings;
        if (transaction.Type is WalletTransactionType.DirectSale or WalletTransactionType.ShippingPayment
            && transaction.Delta > 0)
            nextLifetime += transaction.Delta;
        if (nextLifetime > long.MaxValue)
            return WalletTransactionOutcome.Invalid;
        long nextRevision = Revision + 1;
        long day = GameCalendar.DayIndex(transaction.WorldTicks);
        var entry = new WalletEntrySaveData
        {
            Sequence = nextRevision,
            Delta = transaction.Delta,
            BalanceAfter = (long)nextGold,
            Reason = transaction.Reason,
            Id = $"txn:{transaction.IdempotencyKey}",
            Type = transaction.Type,
            Direction = transaction.Delta > 0 ? WalletTransactionDirection.Credit
                : transaction.Delta < 0 ? WalletTransactionDirection.Debit
                : WalletTransactionDirection.None,
            BalanceBefore = Gold,
            Day = day,
            WorldTicks = transaction.WorldTicks,
            ItemId = transaction.ItemId,
            ShopId = transaction.ShopId,
            Channel = transaction.Channel,
            Quantity = transaction.Quantity,
            Quality = transaction.Quality,
            Metadata = transaction.Metadata,
            UnitPrice = transaction.UnitPrice,
            TotalPrice = transaction.TotalPrice,
            IdempotencyKey = transaction.IdempotencyKey,
        };
        int total = checked(_entries.Length + 1);
        int kept = Math.Min(total, MaxLedgerEntries);
        var entries = new WalletEntrySaveData[kept];
        int existingKept = Math.Min(_entries.Length, kept - 1);
        if (existingKept > 0)
            Array.Copy(_entries, _entries.Length - existingKept, entries, 0, existingKept);
        entries[kept - 1] = entry;

        int keysKept = Math.Min(_processedKeys.Length + 1, MaxIdempotencyKeys);
        var keys = new string[keysKept];
        int existingKeysKept = Math.Min(_processedKeys.Length, keysKept - 1);
        if (existingKeysKept > 0)
            Array.Copy(_processedKeys, _processedKeys.Length - existingKeysKept, keys, 0, existingKeysKept);
        keys[^1] = transaction.IdempotencyKey;

        updated = new Wallet((long)nextGold, nextRevision, MaximumGold, (long)nextLifetime, entries, keys);
        recorded = entry;
        return WalletTransactionOutcome.Applied;
    }

    public WalletSaveData CaptureState()
    {
        var entries = new WalletEntrySaveData[_entries.Length];
        Array.Copy(_entries, entries, _entries.Length);
        var keys = new string[_processedKeys.Length];
        Array.Copy(_processedKeys, keys, _processedKeys.Length);
        return new WalletSaveData
        {
            Gold = Gold,
            Revision = Revision,
            Entries = entries,
            LifetimeEarnings = LifetimeEarnings,
            ProcessedKeys = keys,
        };
    }

    internal static void ValidateStructure(WalletSaveData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.Gold < 0 || data.Gold > MaximumSupportedGold)
            throw new InvalidDataException($"O ouro salvo deve estar entre 0 e {MaximumSupportedGold}.");
        if (data.Revision < 0)
            throw new InvalidDataException("A revisão da carteira não pode ser negativa.");
        if (data.Entries is null)
            throw new InvalidDataException("O histórico da carteira não pode ser nulo.");
        if (data.Entries.Length > MaxLedgerEntries)
            throw new InvalidDataException($"O histórico da carteira excede {MaxLedgerEntries} lançamentos.");
        if (data.LifetimeEarnings is < 0)
            throw new InvalidDataException("Os ganhos acumulados não podem ser negativos.");
        ValidateProcessedKeys(data.ProcessedKeys);
        if (data.Revision == 0)
        {
            if (data.Entries.Length != 0)
                throw new InvalidDataException("A carteira sem revisão não pode conter lançamentos.");
            return;
        }
        if (data.Entries.Length == 0)
            throw new InvalidDataException("A carteira com revisão positiva precisa de histórico.");
        long previousSequence = 0;
        long previousBalance = 0;
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var keys = new HashSet<string>(StringComparer.Ordinal);
        for (int index = 0; index < data.Entries.Length; index++)
        {
            WalletEntrySaveData entry = data.Entries[index]
                ?? throw new InvalidDataException($"O lançamento {index} da carteira é nulo.");
            if (entry.Sequence < 1)
                throw new InvalidDataException($"O lançamento {index} tem sequência inválida.");
            if (entry.Delta == 0
                && !((entry.Type is WalletTransactionType.ShippingDeposit or WalletTransactionType.ReversalRecovery)
                    && entry.UnitPrice > 0 && entry.TotalPrice > 0 && entry.Quantity > 0))
                throw new InvalidDataException($"O lançamento {entry.Sequence} tem delta zero.");
            if (entry.BalanceAfter < 0 || entry.BalanceAfter > MaximumSupportedGold)
                throw new InvalidDataException($"O saldo do lançamento {entry.Sequence} está fora dos limites.");
            if (!IsValidReason(entry.Reason))
                throw new InvalidDataException($"O lançamento {entry.Sequence} tem motivo inválido.");
            if (entry.Type is WalletTransactionType type)
            {
                if (!Enum.IsDefined(type))
                    throw new InvalidDataException($"O lançamento {entry.Sequence} tem tipo inválido.");
                if (type is WalletTransactionType.ShippingDeposit or WalletTransactionType.ReversalRecovery)
                {
                    if (entry.Delta != 0)
                        throw new InvalidDataException(
                            $"O lançamento {entry.Sequence} do tipo {type} não pode movimentar ouro.");
                    if (entry.ItemId is null || entry.Quantity is not > 0
                        || entry.UnitPrice is not > 0 || entry.TotalPrice is not > 0)
                        throw new InvalidDataException(
                            $"O lançamento {entry.Sequence} do tipo {type} precisa do contexto comercial.");
                }
                else if (entry.Delta == 0)
                {
                    throw new InvalidDataException(
                        $"O lançamento {entry.Sequence} do tipo {type} precisa movimentar ouro.");
                }
            }
            if (entry.Direction is WalletTransactionDirection direction)
            {
                if (!Enum.IsDefined(direction))
                    throw new InvalidDataException($"O lançamento {entry.Sequence} tem direção inválida.");
                WalletTransactionDirection expected = entry.Delta > 0 ? WalletTransactionDirection.Credit
                    : entry.Delta < 0 ? WalletTransactionDirection.Debit
                    : WalletTransactionDirection.None;
                if (direction != expected)
                    throw new InvalidDataException(
                        $"A direção do lançamento {entry.Sequence} diverge do delta.");
            }
            if (entry.BalanceBefore is long before)
            {
                if (before < 0 || before > MaximumSupportedGold)
                    throw new InvalidDataException(
                        $"O saldo anterior do lançamento {entry.Sequence} está fora dos limites.");
                long computed;
                try
                {
                    computed = checked(before + entry.Delta);
                }
                catch (OverflowException)
                {
                    throw new InvalidDataException("O lançamento da carteira estourou o saldo inteiro.");
                }
                if (computed != entry.BalanceAfter)
                    throw new InvalidDataException(
                        $"O saldo anterior do lançamento {entry.Sequence} não produz o saldo atual.");
                if (index > 0 && before != previousBalance)
                    throw new InvalidDataException(
                        $"O saldo anterior do lançamento {entry.Sequence} não encadeia com o histórico.");
            }
            if (entry.Day is < 0)
                throw new InvalidDataException($"O dia do lançamento {entry.Sequence} é inválido.");
            if (entry.WorldTicks is < 0)
                throw new InvalidDataException($"O instante do lançamento {entry.Sequence} é inválido.");
            if (entry.Day is long day && entry.WorldTicks is long ticks
                && GameCalendar.DayIndex(ticks) != day)
                throw new InvalidDataException(
                    $"O dia do lançamento {entry.Sequence} diverge do relógio canônico.");
            if (entry.ItemId is string itemId && !FarmingIdentifier.IsValid(itemId))
                throw new InvalidDataException($"O lançamento {entry.Sequence} tem item inválido.");
            if (entry.ShopId is string shopId && !IsValidContextId(shopId))
                throw new InvalidDataException($"O lançamento {entry.Sequence} tem loja inválida.");
            if (entry.Channel is string channel && !IsValidContextId(channel))
                throw new InvalidDataException($"O lançamento {entry.Sequence} tem canal inválido.");
            if (entry.Quantity is < 0)
                throw new InvalidDataException($"O lançamento {entry.Sequence} tem quantidade negativa.");
            if (entry.Quality is CropQuality quality
                && (quality < CropQuality.Normal || quality > CropQuality.Iridium))
                throw new InvalidDataException($"O lançamento {entry.Sequence} tem qualidade inválida.");
            if (entry.UnitPrice is < 0 || entry.TotalPrice is < 0)
                throw new InvalidDataException($"O lançamento {entry.Sequence} tem preço negativo.");
            if (entry.Metadata is string metadata && metadata.Length > MaxMetadataLength)
                throw new InvalidDataException($"O metadado do lançamento {entry.Sequence} é longo demais.");
            if (entry.Id is string id)
            {
                if (!IsValidEntryId(id) || !ids.Add(id))
                    throw new InvalidDataException($"O ID do lançamento {entry.Sequence} é inválido ou repetido.");
            }
            if (entry.IdempotencyKey is string key)
            {
                if (!IsValidIdempotencyKey(key) || !keys.Add(key))
                    throw new InvalidDataException(
                        $"A chave idempotente do lançamento {entry.Sequence} é inválida ou repetida.");
            }
            if (entry.Quantity is int quantity && entry.UnitPrice is long unit && entry.TotalPrice is long total
                && quantity > 0 && (Int128)unit * quantity != total)
                throw new InvalidDataException(
                    $"O total do lançamento {entry.Sequence} não corresponde a unitário x quantidade.");
            if (index == 0)
            {
                if (entry.Sequence > data.Revision)
                    throw new InvalidDataException("A sequência inicial do histórico excede a revisão da carteira.");
            }
            else
            {
                if (entry.Sequence != previousSequence + 1)
                    throw new InvalidDataException("A sequência do histórico da carteira não é contígua.");
                long computed;
                try
                {
                    computed = checked(previousBalance + entry.Delta);
                }
                catch (OverflowException)
                {
                    throw new InvalidDataException("O histórico da carteira estourou o saldo inteiro.");
                }
                if (computed != entry.BalanceAfter)
                    throw new InvalidDataException(
                        $"O lançamento {entry.Sequence} não encadeia com o saldo anterior.");
            }
            previousSequence = entry.Sequence;
            previousBalance = entry.BalanceAfter;
        }
        if (previousSequence != data.Revision)
            throw new InvalidDataException("O último lançamento não corresponde à revisão da carteira.");
        if (data.Gold != previousBalance)
            throw new InvalidDataException("O ouro da carteira diverge do último saldo do histórico.");
    }

    private static WalletEntrySaveData NormalizeEntry(WalletEntrySaveData entry, WalletEntrySaveData? previous,
        bool first, long startingGold)
    {
        WalletTransactionType type = entry.Type ?? InferType(entry.Reason);
        long balanceBefore = entry.BalanceBefore ?? (first && entry.Sequence == 1
            ? startingGold
            : previous?.BalanceAfter ?? checked(entry.BalanceAfter - entry.Delta));
        long worldTicks = entry.WorldTicks ?? 0;
        long day = entry.Day ?? GameCalendar.DayIndex(worldTicks);
        return entry with
        {
            Id = entry.Id ?? $"legacy:{entry.Sequence}",
            Type = type,
            Direction = entry.Direction ?? (entry.Delta > 0 ? WalletTransactionDirection.Credit
                : entry.Delta < 0 ? WalletTransactionDirection.Debit
                : WalletTransactionDirection.None),
            BalanceBefore = balanceBefore,
            Day = day,
            WorldTicks = worldTicks,
            IdempotencyKey = entry.IdempotencyKey ?? $"legacy-key:{entry.Sequence}:{entry.Reason}",
        };
    }

    private static long DeriveLifetimeEarnings(WalletEntrySaveData[] entries)
    {
        Int128 total = 0;
        foreach (WalletEntrySaveData entry in entries)
        {
            WalletTransactionType type = entry.Type ?? InferType(entry.Reason);
            if (type is WalletTransactionType.DirectSale or WalletTransactionType.ShippingPayment
                && entry.Delta > 0)
                total += entry.Delta;
        }
        return total > long.MaxValue ? long.MaxValue : (long)total;
    }

    private static WalletTransactionType InferType(string reason) => reason switch
    {
        "buy" => WalletTransactionType.Purchase,
        "sell" => WalletTransactionType.DirectSale,
        "shipping" => WalletTransactionType.ShippingPayment,
        _ => WalletTransactionType.AdministrativeAdjustment,
    };

    private static bool IsValidTransaction(WalletTransaction transaction, bool allowLegacyShortForm)
    {
        if (!IsValidIdempotencyKey(transaction.IdempotencyKey)) return false;
        if (!IsValidReason(transaction.Reason)) return false;
        if (!Enum.IsDefined(transaction.Type)) return false;
        if (transaction.WorldTicks < 0) return false;
        if (transaction.Quantity < 0) return false;
        if (transaction.UnitPrice < 0 || transaction.TotalPrice < 0) return false;
        if (transaction.Metadata is string metadata && metadata.Length > MaxMetadataLength) return false;
        if (transaction.ItemId is string itemId && !FarmingIdentifier.IsValid(itemId)) return false;
        if (transaction.ShopId is string shopId && !IsValidContextId(shopId)) return false;
        if (transaction.Channel is string channel && !IsValidContextId(channel)) return false;
        if (transaction.Quality is CropQuality quality
            && (quality < CropQuality.Normal || quality > CropQuality.Iridium)) return false;

        bool hasCommercialContext = transaction.ItemId is not null || transaction.Quantity > 0
            || transaction.UnitPrice > 0 || transaction.TotalPrice > 0;
        bool aggregatePayment = transaction.Type == WalletTransactionType.ShippingPayment
            && transaction.ItemId is null && transaction.Quantity == 0
            && transaction.UnitPrice > 0 && transaction.TotalPrice > 0
            && transaction.UnitPrice == transaction.TotalPrice;
        if (allowLegacyShortForm && transaction.Type is WalletTransactionType.Purchase
            or WalletTransactionType.DirectSale or WalletTransactionType.ShippingPayment)
        {
            // Compatibilidade com o overload legado TryApply(delta, reason): os valores
            // comerciais são preenchidos pelo chamador legado antes de chegar aqui.
            if (transaction.Delta == 0) return false;
            if (transaction.Type is WalletTransactionType.Purchase && transaction.Delta > 0) return false;
            if (transaction.Type is WalletTransactionType.DirectSale or WalletTransactionType.ShippingPayment
                && transaction.Delta < 0) return false;
            return true;
        }
        if (transaction.Type is WalletTransactionType.ShippingDeposit or WalletTransactionType.ReversalRecovery)
        {
            if (transaction.Delta != 0 || !hasCommercialContext) return false;
        }
        else
        {
            if (transaction.Delta == 0) return false;
            if (transaction.Type == WalletTransactionType.Purchase && transaction.Delta > 0) return false;
            if (transaction.Type is WalletTransactionType.DirectSale or WalletTransactionType.ShippingPayment
                && transaction.Delta < 0) return false;
        }
        if (aggregatePayment)
        {
            if (transaction.Delta != transaction.TotalPrice) return false;
        }
        else if (hasCommercialContext || transaction.Type is WalletTransactionType.Purchase
            or WalletTransactionType.DirectSale or WalletTransactionType.ShippingDeposit
            or WalletTransactionType.ShippingPayment or WalletTransactionType.ReversalRecovery)
        {
            if (transaction.ItemId is null || transaction.Quantity < 1
                || transaction.UnitPrice < 1 || transaction.TotalPrice < 1)
                return false;
            if ((Int128)transaction.UnitPrice * transaction.Quantity != transaction.TotalPrice)
                return false;
        }
        if (transaction.Type == WalletTransactionType.Purchase && transaction.Delta != -transaction.TotalPrice)
            return false;
        if (transaction.Type is WalletTransactionType.DirectSale or WalletTransactionType.ShippingPayment
            && transaction.Delta != transaction.TotalPrice)
            return false;
        if (transaction.Type == WalletTransactionType.ShippingPayment
            && string.IsNullOrWhiteSpace(transaction.Channel))
            return false;
        if (transaction.Type is WalletTransactionType.ShippingDeposit or WalletTransactionType.ReversalRecovery
            && string.IsNullOrWhiteSpace(transaction.Channel))
            return false;
        return true;
    }

    private bool ContainsKey(string key) => Array.IndexOf(_processedKeys, key) >= 0;

    private static string[] NormalizeProcessedKeys(string[]? stored, IReadOnlyList<string> derived)
    {
        var result = new List<string>(MaxIdempotencyKeys);
        if (stored is not null)
        {
            foreach (string key in stored)
                if (IsValidIdempotencyKey(key) && !result.Contains(key, StringComparer.Ordinal))
                    result.Add(key);
        }
        foreach (string key in derived)
            if (IsValidIdempotencyKey(key) && !result.Contains(key, StringComparer.Ordinal))
                result.Add(key);
        if (result.Count > MaxIdempotencyKeys)
            result.RemoveRange(0, result.Count - MaxIdempotencyKeys);
        return result.ToArray();
    }

    private static void ValidateProcessedKeys(string[]? keys)
    {
        if (keys is null) return;
        if (keys.Length > MaxIdempotencyKeys)
            throw new InvalidDataException(
                $"A carteira excede {MaxIdempotencyKeys} chaves idempotentes retidas.");
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (string? key in keys)
        {
            if (!IsValidIdempotencyKey(key))
                throw new InvalidDataException("A carteira contém chave idempotente inválida.");
            if (!seen.Add(key!))
                throw new InvalidDataException("A carteira contém chave idempotente repetida.");
        }
    }

    private static bool IsValidIdempotencyKey(string? key) =>
        !string.IsNullOrWhiteSpace(key) && key.Length <= MaxIdempotencyKeyLength
        && key.All(character => !char.IsControl(character));

    private static bool IsValidContextId(string value) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= MaxContextIdLength
        && value.All(character => !char.IsControl(character));

    private static bool IsValidEntryId(string value) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= MaxEntryIdLength
        && value.All(character => !char.IsControl(character));

    private static bool IsValidReason(string? reason) =>
        !string.IsNullOrWhiteSpace(reason) && reason.Length <= MaxReasonLength;
}
