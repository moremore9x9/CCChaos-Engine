using CCChaos.Engine.Containers;
using CCChaos.Game.Farming;

namespace CCChaos.Game.Containers;

internal enum ChestSide { Inventory, Chest }

internal readonly record struct ChestOrigin(ChestSide Side, int Index);

/// <summary>
/// Sessão modal de transferência entre o inventário real e um baú. Cada operação usa a
/// transferência atômica da Engine; o cursor é a única autoridade de item em trânsito.
/// </summary>
internal sealed class ChestSession
{
    private readonly Inventory _inventory;
    private readonly ItemCatalog _catalog;
    private readonly ItemContainer _chest;
    private readonly ItemCatalogContainerPolicy _policy;
    private readonly ContainerCursor _cursor;
    private long _inventoryRevision;
    private ChestOrigin? _origin;

    public ChestSession(ItemContainer chest, Inventory inventory, ItemCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(chest);
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(catalog);
        if (chest.Capacity != ChestStore.SlotCount)
            throw new ArgumentException("O baú precisa ter 36 slots.", nameof(chest));
        _inventory = inventory;
        _catalog = catalog;
        _policy = new ItemCatalogContainerPolicy(catalog);
        _chest = chest;
        _cursor = new ContainerCursor(_policy);
    }

    public ItemContainer Chest => _chest;
    public ItemStack? Held => _cursor.Held;
    public bool IsHolding => Held is not null;
    public Inventory Inventory => _inventory;
    public ItemCatalog Catalog => _catalog;

    public InventorySlot ReadInventory(int index) =>
        (uint)index < Inventory.SlotCount ? _inventory.Slots[index] : default;

    public ItemStack? ReadChest(int index) =>
        (uint)index < _chest.Capacity ? _chest.Slots[index] : null;

    public bool Take(ChestSide side, int index, bool single)
    {
        if (IsHolding && !single) return false;
        ItemContainer source = side == ChestSide.Inventory ? BuildInventory() : CloneChest();
        if ((uint)index >= (uint)source.Capacity) return false;
        _inventoryRevision = _inventory.Revision;
        ItemStack? stack = source.Slots[index];
        if (stack is null) return false;
        var cursor = new ContainerCursor(_policy);
        cursor.Restore(Held);
        if (!cursor.TryPickup(source, index, single ? 1 : stack.Quantity)) return false;
        if (side == ChestSide.Inventory)
        {
            if (!ApplyInventory(source)) return false;
        }
        else
        {
            _chest.Restore(source.Slots);
        }
        _cursor.Restore(cursor.Held);
        if (_origin is null) _origin = new ChestOrigin(side, index);
        return true;
    }

    public bool Place(ChestSide side, int index)
    {
        if (Held is not ItemStack held) return false;
        ItemContainer destination = side == ChestSide.Inventory ? BuildInventory() : CloneChest();
        if ((uint)index >= (uint)destination.Capacity) return false;
        _inventoryRevision = _inventory.Revision;
        ItemStack? target = destination.Slots[index];

        // Troca quando o destino tem outro tipo não empilhável. A pilha anterior passa ao cursor.
        if (target is not null && !_catalogContainerPolicyCanStack(target, held))
        {
            if (!CanCarry(target, index, side)) return false;
            if (!destination.TrySet(index, held)) return false;
            if (side == ChestSide.Inventory)
            {
                if (!ApplyInventory(destination)) return false;
            }
            else
            {
                _chest.Restore(destination.Slots);
            }
            _cursor.Restore(target);
            _origin = new ChestOrigin(side, index);
            return true;
        }

        ItemContainer cursorClone = CloneCursor();
        TransferResult result = ContainerTransfer.Transfer(cursorClone, 0, destination, index, held.Quantity);
        if (!result.Changed) return false;
        if (side == ChestSide.Inventory)
        {
            if (!ApplyInventory(destination)) return false;
        }
        else _chest.Restore(destination.Slots);
        _cursor.Restore(cursorClone.Slots[0]);
        if (_cursor.Held is null) _origin = null;
        return true;
    }

    /// <summary>Devolve o cursor à origem ou a qualquer espaço livre, sem criar ou descartar itens.</summary>
    public bool Resolve()
    {
        if (!IsHolding) return true;
        if (_origin is ChestOrigin origin)
        {
            _inventoryRevision = _inventory.Revision;
            if (TryResolveInto(origin.Side, origin.Index)) return true;
        }
        for (int i = 0; i < Inventory.SlotCount && IsHolding; i++)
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
        ItemContainer destination = side == ChestSide.Inventory ? BuildInventory() : CloneChest();
        ItemContainer cursorClone = CloneCursor();
        TransferResult result = ContainerTransfer.Transfer(cursorClone, 0, destination, index,
            cursorClone.Slots[0]?.Quantity ?? 0);
        if (!result.Changed) return false;
        if (side == ChestSide.Inventory)
        {
            if (!ApplyInventory(destination)) return false;
        }
        else _chest.Restore(destination.Slots);
        _cursor.Restore(cursorClone.Slots[0]);
        if (_cursor.Held is null) _origin = null;
        return true;
    }

    private bool CanCarry(ItemStack stack, int index, ChestSide side)
    {
        return stack.Quantity <= _policy.MaxStack(stack.ItemId)
            && _catalog.TryGet(stack.ItemId, out _);
    }

    private bool _catalogContainerPolicyCanStack(ItemStack target, ItemStack held) =>
        _policy.CanStack(target, held);

    private ItemContainer BuildInventory()
    {
        var container = new ItemContainer(Inventory.SlotCount, _policy);
        var stacks = new ItemStack?[Inventory.SlotCount];
        for (int i = 0; i < Inventory.SlotCount; i++)
        {
            InventorySlot slot = _inventory.Slots[i];
            if (!slot.IsEmpty)
                stacks[i] = new ItemStack(slot.ItemId!, slot.Quantity,
                    InventoryQuality.ToAttributes(slot.Quality));
        }
        container.Restore(stacks);
        return container;
    }

    private ItemContainer CloneChest() => new(_chest.Capacity, _policy, _chest.Slots);
    private ItemContainer CloneCursor()
    {
        var container = new ItemContainer(1, _policy);
        if (_cursor.Held is ItemStack held) container.TrySet(0, held);
        return container;
    }

    private bool ApplyInventory(ItemContainer candidate)
    {
        var slots = new InventorySlot[Inventory.SlotCount];
        for (int i = 0; i < Inventory.SlotCount; i++)
        {
            ItemStack? stack = candidate.Slots[i];
            slots[i] = stack is null
                ? InventorySlot.Empty
                : new InventorySlot(stack.ItemId, stack.Quantity,
                    InventoryQuality.FromAttributes(stack.Attributes));
        }
        return _inventory.PublishMenuEdit(_inventoryRevision, slots);
    }
}
