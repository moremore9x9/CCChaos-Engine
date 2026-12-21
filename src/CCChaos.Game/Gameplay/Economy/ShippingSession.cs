using CCChaos.Engine.Containers;
using CCChaos.Game.Farming;

namespace CCChaos.Game.Economy;

/// <summary>
/// Sessão modal da caixa de remessa. O clique prepara em memória as duas metades da operação
/// (inventário e lista de envios), valida a revisão e publica ambas sem cursor intermediário.
/// </summary>
internal sealed class ShippingSession
{
    private readonly ShippingBin _bin;
    private readonly Inventory _inventory;
    private readonly ItemCatalog _catalog;
    private readonly EconomyPricing _pricing;
    private readonly long _currentDay;
    private readonly long _worldTicks;
    private Wallet? _wallet;
    private long _expectedRevision;

    public ShippingSession(ShippingBin bin, Inventory inventory, ItemCatalog catalog,
        EconomyPricing pricing)
        : this(bin, inventory, catalog, pricing, 0, 0, null)
    {
    }

    /// <summary>Sessão completa com dia/relógio canônicos e carteira para o ledger de depósitos.</summary>
    public ShippingSession(ShippingBin bin, Inventory inventory, ItemCatalog catalog,
        EconomyPricing pricing, long currentDay, long worldTicks, Wallet? wallet = null)
    {
        ArgumentNullException.ThrowIfNull(bin);
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(pricing);
        if (currentDay < 0) throw new ArgumentOutOfRangeException(nameof(currentDay));
        if (worldTicks < 0) throw new ArgumentOutOfRangeException(nameof(worldTicks));
        _bin = bin;
        _inventory = inventory;
        _catalog = catalog;
        _pricing = pricing;
        _currentDay = currentDay;
        _worldTicks = worldTicks;
        _wallet = wallet;
        _expectedRevision = inventory.Revision;
    }

    public ItemStack? LastItem => _bin.LastItem;
    public bool HasUnretrievableItems => _bin.HasUnretrievableItems;
    public Wallet? Wallet => _wallet;
    public bool CanRetrieveLast => _bin.LastItem is not null
        && (_bin.LastDepositDay is null || _bin.LastDepositDay == _currentDay);

    public InventorySlot ReadInventory(int index) =>
        (uint)index < Inventory.SlotCount ? _inventory.Slots[index] : InventorySlot.Empty;

    /// <summary>Envia uma unidade ou a pilha inteira de um slot do inventário.</summary>
    public bool Ship(int inventoryIndex, bool single)
    {
        if ((uint)inventoryIndex >= Inventory.SlotCount) return false;
        if (_expectedRevision != _inventory.Revision) _expectedRevision = _inventory.Revision;
        InventorySlot source = _inventory.Slots[inventoryIndex];
        if (source.IsEmpty || !IsSellable(source)) return false;

        int quantity = single ? 1 : source.Quantity;
        var stack = new ItemStack(source.ItemId!, quantity,
            InventoryQuality.ToAttributes(source.Quality));
        InventorySlot[] candidateInventory = _inventory.Slots.ToArray();
        candidateInventory[inventoryIndex] = quantity == source.Quantity
            ? InventorySlot.Empty
            : source with { Quantity = source.Quantity - quantity };
        ShippingBinState candidateBin = _bin.PrepareAppend(stack, _pricing, _catalog, _currentDay,
            _worldTicks);
        Wallet? updatedWallet = _wallet;
        if (_wallet is not null)
        {
            var transaction = new WalletTransaction(
                candidateBin.IdempotencyKeys[^1]!,
                WalletTransactionType.ShippingDeposit,
                "shipping-deposit",
                0,
                _worldTicks,
                ItemId: stack.ItemId,
                Channel: "shipping",
                Quantity: quantity,
                Quality: InventoryQuality.FromAttributes(stack.Attributes),
                UnitPrice: candidateBin.UnitPrices[^1]!.Value,
                TotalPrice: candidateBin.TotalPrices[^1]!.Value);
            WalletTransactionOutcome outcome = _wallet.TryRecord(transaction, out Wallet? next, out _);
            if (outcome != WalletTransactionOutcome.Applied || next is null) return false;
            updatedWallet = next;
        }

        if (!_inventory.PublishMenuEdit(_expectedRevision, candidateInventory)) return false;
        _bin.Publish(candidateBin);
        _wallet = updatedWallet;
        _expectedRevision = _inventory.Revision;
        return true;
    }

    /// <summary>Devolve todo o grupo do último tipo/qualidade enviado; os anteriores ficam bloqueados.</summary>
    public bool RetrieveLast()
    {
        ItemStack? last = _bin.LastItem;
        if (last is null) return false;
        if (_bin.LastDepositDay is long depositDay && depositDay != _currentDay) return false;
        if (_expectedRevision != _inventory.Revision) _expectedRevision = _inventory.Revision;

        var candidateInventory = _inventory.Slots.ToArray();
        if (!TryAdd(candidateInventory, last)) return false;
        Wallet? updatedWallet = _wallet;
        if (_wallet is not null)
        {
            long unit = _bin.LastUnitPrice ?? _pricing.GetSellPrice(_catalog, last.ItemId,
                InventoryQuality.FromAttributes(last.Attributes));
            long total = _bin.LastTotalPrice ?? checked(unit * last.Quantity);
            string key = $"shipping-recovery:{_currentDay}:{_worldTicks}:{_bin.Items.Count}:{last.ItemId}";
            if (key.Length > 128) key = key[..128];
            var transaction = new WalletTransaction(
                key,
                WalletTransactionType.ReversalRecovery,
                "shipping-recovery",
                0,
                _worldTicks,
                ItemId: last.ItemId,
                Channel: "shipping",
                Quantity: last.Quantity,
                Quality: InventoryQuality.FromAttributes(last.Attributes),
                UnitPrice: unit,
                TotalPrice: total);
            WalletTransactionOutcome outcome = _wallet.TryRecord(transaction, out Wallet? next, out _);
            if (outcome != WalletTransactionOutcome.Applied || next is null) return false;
            updatedWallet = next;
        }
        ShippingBinState candidateBin = _bin.PrepareRemoveLast();
        if (!_inventory.PublishMenuEdit(_expectedRevision, candidateInventory)) return false;
        _bin.Publish(candidateBin);
        _wallet = updatedWallet;
        _expectedRevision = _inventory.Revision;
        return true;
    }

    private bool IsSellable(InventorySlot slot)
    {
        if (slot.ItemId is not string itemId
            || !_pricing.TryGetItemPrice(itemId, out EconomyItemPrice? price)
            || price is null || !price.Sellable) return false;
        return slot.Quality == CropQuality.Normal
            || _catalog.Get(itemId).Category == ItemCategory.Produce;
    }

    private bool TryAdd(InventorySlot[] candidate, ItemStack stack)
    {
        ItemDefinition item = _catalog.Get(stack.ItemId);
        CropQuality quality = InventoryQuality.FromAttributes(stack.Attributes);
        if (item.UsesSingleSlot)
        {
            if (candidate.Any(slot => slot.ItemId == item.Id)) return false;
            int empty = Array.FindIndex(candidate, slot => slot.IsEmpty);
            if (empty < 0) return false;
            candidate[empty] = new InventorySlot(item.Id, stack.Quantity, quality);
            return true;
        }

        int remaining = stack.Quantity;
        for (int index = 0; index < candidate.Length && remaining > 0; index++)
        {
            InventorySlot slot = candidate[index];
            if (slot.ItemId != item.Id || slot.Quality != quality || slot.Quantity >= item.MaxStack)
                continue;
            int moved = Math.Min(remaining, item.MaxStack - slot.Quantity);
            candidate[index] = slot with { Quantity = slot.Quantity + moved };
            remaining -= moved;
        }
        for (int index = 0; index < candidate.Length && remaining > 0; index++)
        {
            if (!candidate[index].IsEmpty) continue;
            int moved = Math.Min(remaining, item.MaxStack);
            candidate[index] = new InventorySlot(item.Id, moved, quality);
            remaining -= moved;
        }
        return remaining == 0;
    }
}
