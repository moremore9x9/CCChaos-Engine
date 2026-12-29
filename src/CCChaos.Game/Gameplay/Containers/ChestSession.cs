using CCChaos.Engine.Containers;
using CCChaos.Game.Farming;

namespace CCChaos.Game.Containers;

internal enum ChestSide { Inventory, Chest }

internal readonly record struct ChestOrigin(ChestSide Side, int Index);

/// <summary>
/// Sessão modal de transferência entre o inventário real e um baú. Cada operação nasce como
/// um plano transacional da Engine, é validada antes do commit e só publica o inventário
/// depois de conferir a revisão esperada; em falha, os contêineres reais são compensados.
/// </summary>
internal sealed class ChestSession
{
    private readonly Inventory _inventory;
    private readonly ItemCatalog _catalog;
    private readonly ItemContainer _chest;
    private readonly ItemContainer _held;
    private readonly ItemCatalogContainerPolicy _policy;
    private ChestOrigin? _origin;

    public ChestSession(ItemContainer chest, Inventory inventory, ItemCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(chest);
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(catalog);
        if (chest.Capacity != ChestStore.SlotCount)
            throw new ArgumentException("O contêiner precisa ter 36 slots.", nameof(chest));
        _inventory = inventory;
        _catalog = catalog;
        _policy = new ItemCatalogContainerPolicy(catalog);
        _chest = chest;
        _held = new ItemContainer(1, _policy);
    }

    public ItemContainer Chest => _chest;
    public ItemStack? Held => _held.Slots[0];
    public bool IsHolding => Held is not null;
    public Inventory Inventory => _inventory;
    public ItemCatalog Catalog => _catalog;

    public InventorySlot ReadInventory(int index) =>
        (uint)index < _inventory.Slots.Count ? _inventory.Slots[index] : default;

    public ItemStack? ReadChest(int index) =>
        (uint)index < _chest.Capacity ? _chest.Slots[index] : null;

    public bool Take(ChestSide side, int index, bool single)
    {
        if (IsHolding && !single) return false;
        ItemContainer source = side == ChestSide.Inventory ? BuildInventory() : _chest;
        if ((uint)index >= (uint)source.Capacity) return false;
        ItemStack? stack = source.Slots[index];
        if (stack is null) return false;
        if (Held is ItemStack held
            && (!_policy.CanStack(held, stack) || held.Quantity >= _policy.MaxStack(held.ItemId)))
            return false;

        int quantity = single ? 1 : stack.Quantity;
        var transaction = ContainerTransaction.Begin();
        if (!transaction.Remove(source, index, quantity, out ItemStack? removed).Succeeded)
            return false;
        if (!transaction.Add(_held, removed!).Succeeded) return false;
        long expectedInventoryRevision = _inventory.Revision;
        if (!TryCommit(transaction, side == ChestSide.Inventory ? source : null,
                expectedInventoryRevision))
            return false;
        if (_origin is null) _origin = new ChestOrigin(side, index);
        return true;
    }

    public bool Place(ChestSide side, int index)
    {
        if (Held is not ItemStack held) return false;
        ItemContainer destination = side == ChestSide.Inventory ? BuildInventory() : _chest;
        if ((uint)index >= (uint)destination.Capacity) return false;
        long expectedInventoryRevision = _inventory.Revision;
        ItemContainer? inventoryCandidate = side == ChestSide.Inventory ? destination : null;
        ItemStack? target = destination.Slots[index];
        var transaction = ContainerTransaction.Begin();

        // Troca quando o destino tem outro tipo/qualidade não empilhável. A pilha anterior
        // passa ao cursor dentro do mesmo plano transacional.
        if (target is not null && !_policy.CanStack(target, held))
        {
            if (!CanCarry(target)) return false;
            if (!transaction.Remove(destination, index, target.Quantity, out ItemStack? removedTarget).Succeeded)
                return false;
            ContainerOperationResult placed = transaction.Transfer(_held, 0, destination, index,
                held.Quantity);
            if (!placed.Succeeded || placed.Quantity != held.Quantity) return false;
            if (!transaction.Add(_held, removedTarget!).Succeeded) return false;
            if (!TryCommit(transaction, inventoryCandidate, expectedInventoryRevision)) return false;
            _origin = new ChestOrigin(side, index);
            return true;
        }

        ContainerOperationResult result = transaction.Transfer(_held, 0, destination, index, held.Quantity);
        if (!result.Succeeded || result.Quantity <= 0) return false;
        if (!TryCommit(transaction, inventoryCandidate, expectedInventoryRevision)) return false;
        if (Held is null) _origin = null;
        return true;
    }

    /// <summary>Devolve o cursor à origem ou a qualquer espaço livre, sem criar ou descartar itens.</summary>
    public bool Resolve()
    {
        if (!IsHolding) return true;
        if (_origin is ChestOrigin origin)
        {
            if (TryResolveInto(origin.Side, origin.Index) && !IsHolding) return true;
        }
        for (int i = 0; i < _inventory.Slots.Count && IsHolding; i++)
        {
            if (_inventory.Slots[i].IsEmpty) TryResolveInto(ChestSide.Inventory, i);
        }
        for (int i = 0; i < _chest.Capacity && IsHolding; i++)
        {
            if (_chest.Slots[i] is null) TryResolveInto(ChestSide.Chest, i);
        }
        return !IsHolding;
    }

    public bool Organize()
    {
        if (IsHolding) return false;
        var sorted = _chest.Slots.Where(stack => stack is not null).Select(stack => stack!).ToArray();
        var candidate = new ItemContainer(_chest.Capacity, _policy);
        int target = 0;
        foreach (IGrouping<string, ItemStack> group in sorted.GroupBy(stack => stack.ItemId, StringComparer.Ordinal))
        {
            int remaining = group.Sum(stack => stack.Quantity);
            foreach (ItemStack sample in group)
            {
                int maximum = _policy.MaxStack(sample.ItemId);
                while (remaining > 0)
                {
                    if (target >= _chest.Capacity) return false;
                    int quantity = Math.Min(remaining, maximum);
                    candidate.TrySet(target++, sample.WithQuantity(quantity));
                    remaining -= quantity;
                }
                break;
            }
        }
        _chest.Restore(candidate.Slots);
        return true;
    }

    private bool TryResolveInto(ChestSide side, int index)
    {
        if (Held is not ItemStack held) return false;
        ItemContainer destination = side == ChestSide.Inventory ? BuildInventory() : _chest;
        if ((uint)index >= (uint)destination.Capacity) return false;
        long expectedInventoryRevision = _inventory.Revision;
        var transaction = ContainerTransaction.Begin();
        ContainerOperationResult result = transaction.Transfer(_held, 0, destination, index, held.Quantity);
        if (!result.Succeeded || result.Quantity <= 0) return false;
        if (!TryCommit(transaction, side == ChestSide.Inventory ? destination : null,
                expectedInventoryRevision))
            return false;
        if (Held is null) _origin = null;
        return true;
    }

    private bool CanCarry(ItemStack stack) =>
        _catalog.TryGet(stack.ItemId, out ItemDefinition? item)
        && item is not null
        && stack.Quantity <= (item.UsesSingleSlot ? 1 : item.MaxStack);

    private ItemContainer BuildInventory()
    {
        int count = _inventory.Slots.Count;
        var container = new ItemContainer(count, _policy);
        var stacks = new ItemStack?[count];
        for (int i = 0; i < count; i++)
        {
            InventorySlot slot = _inventory.Slots[i];
            if (!slot.IsEmpty)
                stacks[i] = new ItemStack(slot.ItemId!, slot.Quantity,
                    InventoryQuality.ToAttributes(slot.Quality));
        }
        container.Restore(stacks);
        return container;
    }

    private bool TryCommit(ContainerTransaction transaction, ItemContainer? inventoryCandidate,
        long expectedInventoryRevision)
    {
        if (inventoryCandidate is not null && _inventory.Revision != expectedInventoryRevision)
            return false;
        bool chestAffected = transaction.HasChangesFor(_chest);
        bool heldAffected = transaction.HasChangesFor(_held);
        ItemStack?[]? chestBefore = chestAffected ? _chest.Slots.ToArray() : null;
        ItemStack?[]? heldBefore = heldAffected ? _held.Slots.ToArray() : null;
        ContainerCommitResult result = transaction.Commit();
        if (!result.Succeeded) return false;
        if (inventoryCandidate is null) return true;
        int count = _inventory.Slots.Count;
        var slots = new InventorySlot[count];
        for (int i = 0; i < count; i++)
        {
            ItemStack? stack = inventoryCandidate.Slots[i];
            slots[i] = stack is null
                ? InventorySlot.Empty
                : new InventorySlot(stack.ItemId, stack.Quantity,
                    InventoryQuality.FromAttributes(stack.Attributes));
        }
        if (_inventory.PublishMenuEdit(expectedInventoryRevision, slots)) return true;
        if (chestBefore is not null) _chest.Restore(chestBefore);
        if (heldBefore is not null) _held.Restore(heldBefore);
        return false;
    }
}
