using CCChaos.Engine.Containers;
using CCChaos.Game.Containers;
using CCChaos.Game.Farming;

namespace CCChaos.Game.Economy;

/// <summary>
/// Sessão pura do cursor no modal de comércio. O cursor só carrega itens comprados (não
/// recolhe itens da mochila); clicar na mochila com item carregado move/empilha e nunca vende.
/// A compra continua sendo confirmada por CommerceService antes de a pilha comprada ser
/// extraída para o cursor; o fechamento só é liberado quando toda a pilha cabe de volta.
/// </summary>
internal sealed class CommerceSession
{
    private readonly Inventory _inventory;
    private readonly ItemCatalog _catalog;
    private readonly ItemCatalogContainerPolicy _policy;
    private readonly ItemContainer _held;

    public CommerceSession(Inventory inventory, ItemCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(catalog);
        _inventory = inventory;
        _catalog = catalog;
        _policy = new ItemCatalogContainerPolicy(catalog);
        _held = new ItemContainer(1, _policy);
    }

    public Inventory Inventory => _inventory;
    public ItemCatalog Catalog => _catalog;
    public ItemStack? Held => _held.Slots[0];
    public bool IsHolding => Held is not null;
    public long HeldRevision => _held.Revision;

    public InventorySlot HeldSlot
    {
        get
        {
            if (Held is not ItemStack held) return InventorySlot.Empty;
            return new InventorySlot(held.ItemId, held.Quantity,
                InventoryQuality.FromAttributes(held.Attributes));
        }
    }

    /// <summary>
    /// Capacidade atual da mochila para uma pilha Normal do item: espaço em pilhas compatíveis
    /// mais slots vazios. Para item de slot único vale uma unidade e somente se ainda não existe.
    /// </summary>
    public int InventoryCapacityFor(string itemId, CropQuality quality = CropQuality.Normal)
    {
        ItemDefinition item = _catalog.Get(itemId);
        if (item.IsBackpack) return 0;
        CropQuality normalized = item.AllowsQuality ? quality : CropQuality.Normal;
        if (item.UsesSingleSlot)
        {
            if (_inventory.Count(itemId) > 0) return 0;
            foreach (InventorySlot slot in _inventory.Slots)
                if (slot.IsEmpty) return 1;
            return 0;
        }
        long capacity = 0;
        foreach (InventorySlot slot in _inventory.Slots)
        {
            if (slot.IsEmpty) capacity += item.MaxStack;
            else if (slot.ItemId == itemId && slot.Quality == normalized)
                capacity += item.MaxStack - slot.Quantity;
        }
        return capacity > int.MaxValue ? int.MaxValue : (int)capacity;
    }

    /// <summary>
    /// Pré-valida uma compra antes de chamar CommerceService: o cursor precisa ser vazio ou
    /// compatível com a pilha Normal comprada e a mochila precisa comportar cursor + compra
    /// (garantindo que o fechamento posterior consiga devolver tudo sem perder itens).
    /// </summary>
    public bool CanReceivePurchase(ItemDefinition item, int quantity)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.IsBackpack) return false;
        if (quantity < 1) return false;
        int maxStack = _policy.MaxStack(item.Id);
        if (maxStack < 1) return false;
        var incoming = new ItemStack(item.Id, quantity);
        int cursorQuantity;
        if (Held is ItemStack held)
        {
            if (!_policy.CanStack(held, incoming)) return false;
            cursorQuantity = held.Quantity;
        }
        else
        {
            cursorQuantity = 0;
        }
        if ((long)cursorQuantity + quantity > maxStack) return false;
        return (long)cursorQuantity + quantity
            <= InventoryCapacityFor(item.Id, CropQuality.Normal);
    }

    /// <summary>
    /// Extrai do inventário real exatamente a quantidade comprada para o cursor após o commit
    /// econômico de CommerceService. A mochila e o cursor são publicados na mesma transação.
    /// </summary>
    public bool TakePurchased(string itemId, int quantity)
    {
        if (quantity < 1) return false;
        if (!_catalog.TryGet(itemId, out ItemDefinition? item) || item is null) return false;
        if (item.IsBackpack) return false;
        if (item.UsesSingleSlot && quantity != 1) return false;
        var incoming = new ItemStack(itemId, quantity);
        if (Held is ItemStack held)
        {
            if (!_policy.CanStack(held, incoming)
                || (long)held.Quantity + quantity > _policy.MaxStack(itemId))
                return false;
        }

        ItemContainer candidate = BuildInventory();
        var transaction = ContainerTransaction.Begin();
        int remaining = quantity;
        for (int index = 0; index < _inventory.Slots.Count && remaining > 0; index++)
        {
            InventorySlot slot = _inventory.Slots[index];
            if (slot.IsEmpty || slot.ItemId != itemId || slot.Quality != CropQuality.Normal) continue;
            int wanted = Math.Min(slot.Quantity, remaining);
            ContainerOperationResult moved = transaction.Transfer(candidate, index, _held, 0, wanted);
            if (!moved.Succeeded || moved.Quantity <= 0) return false;
            remaining -= moved.Quantity;
        }
        if (remaining != 0) return false;
        return TryCommit(transaction, candidate, _inventory.Revision);
    }

    public bool CanPlaceHeld(int slotIndex)
    {
        if (Held is not ItemStack held) return false;
        if ((uint)slotIndex >= (uint)_inventory.Slots.Count) return false;
        InventorySlot slot = _inventory.Slots[slotIndex];
        if (slot.IsEmpty) return _policy.Accepts(held.ItemId);
        ItemStack existing = ToStack(slot);
        return _policy.CanStack(existing, held)
            && existing.Quantity < _policy.MaxStack(existing.ItemId);
    }

    /// <summary>Move/empilha o item carregado no slot real clicado. Nunca chama venda nem crédito.</summary>
    public bool PlaceHeld(int slotIndex)
    {
        if (Held is not ItemStack held || !CanPlaceHeld(slotIndex)) return false;
        ItemContainer candidate = BuildInventory();
        var transaction = ContainerTransaction.Begin();
        ContainerOperationResult moved = transaction.Transfer(_held, 0, candidate, slotIndex,
            held.Quantity);
        if (!moved.Succeeded || moved.Quantity <= 0) return false;
        return TryCommit(transaction, candidate, _inventory.Revision);
    }

    /// <summary>
    /// Devolve todo o cursor à mochila em uma única transação (primeiro pilhas compatíveis,
    /// depois slots vazios). Sem capacidade suficiente, nada é alterado e retorna false.
    /// </summary>
    public bool Resolve()
    {
        if (!IsHolding) return true;
        if (Held is not ItemStack held) return true;
        ItemContainer candidate = BuildInventory();
        var transaction = ContainerTransaction.Begin();
        int remaining = held.Quantity;

        for (int index = 0; index < _inventory.Slots.Count && remaining > 0; index++)
        {
            InventorySlot slot = _inventory.Slots[index];
            if (slot.IsEmpty) continue;
            ItemStack existing = ToStack(slot);
            if (!_policy.CanStack(existing, held)) continue;
            int room = _policy.MaxStack(existing.ItemId) - existing.Quantity;
            if (room <= 0) continue;
            int wanted = Math.Min(room, remaining);
            ContainerOperationResult moved = transaction.Transfer(_held, 0, candidate, index, wanted);
            if (!moved.Succeeded || moved.Quantity <= 0) return false;
            remaining -= moved.Quantity;
        }

        int maximum = _policy.MaxStack(held.ItemId);
        for (int index = 0; index < _inventory.Slots.Count && remaining > 0; index++)
        {
            if (!_inventory.Slots[index].IsEmpty) continue;
            int wanted = Math.Min(maximum, remaining);
            ContainerOperationResult moved = transaction.Transfer(_held, 0, candidate, index, wanted);
            if (!moved.Succeeded || moved.Quantity <= 0) return false;
            remaining -= moved.Quantity;
        }

        if (remaining != 0) return false;
        return TryCommit(transaction, candidate, _inventory.Revision) && !IsHolding;
    }

    private ItemContainer BuildInventory()
    {
        int count = _inventory.Slots.Count;
        var container = new ItemContainer(count, _policy);
        var stacks = new ItemStack?[count];
        for (int index = 0; index < count; index++)
        {
            InventorySlot slot = _inventory.Slots[index];
            if (!slot.IsEmpty) stacks[index] = ToStack(slot);
        }
        container.Restore(stacks);
        return container;
    }

    private static ItemStack ToStack(InventorySlot slot) =>
        new(slot.ItemId!, slot.Quantity, InventoryQuality.ToAttributes(slot.Quality));

    private bool TryCommit(ContainerTransaction transaction, ItemContainer inventoryCandidate,
        long expectedInventoryRevision)
    {
        if (_inventory.Revision != expectedInventoryRevision) return false;
        bool heldAffected = transaction.HasChangesFor(_held);
        ItemStack?[]? heldBefore = heldAffected ? _held.Slots.ToArray() : null;
        ContainerCommitResult result = transaction.Commit();
        if (!result.Succeeded) return false;
        int count = _inventory.Slots.Count;
        var slots = new InventorySlot[count];
        for (int index = 0; index < count; index++)
        {
            ItemStack? stack = inventoryCandidate.Slots[index];
            slots[index] = stack is null
                ? InventorySlot.Empty
                : new InventorySlot(stack.ItemId, stack.Quantity,
                    InventoryQuality.FromAttributes(stack.Attributes));
        }
        if (_inventory.PublishMenuEdit(expectedInventoryRevision, slots)) return true;
        if (heldBefore is not null) _held.Restore(heldBefore);
        return false;
    }
}
