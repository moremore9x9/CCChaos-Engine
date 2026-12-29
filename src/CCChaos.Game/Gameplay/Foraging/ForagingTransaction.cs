using CCChaos.Engine.Containers;
using CCChaos.Game.Containers;
using CCChaos.Game.Farming;

namespace CCChaos.Game.Foraging;

/// <summary>
/// Operações atômicas de inventário da coleta silvestre. Usa a transação genérica de
/// contêineres da Engine sobre uma cópia de preparo; o inventário real só é publicado após
/// o commit, garantindo que uma fonte nunca seja consumida sem entrega.
/// </summary>
internal static class ForagingTransaction
{
    public static bool TryGrant(Inventory inventory, ItemCatalog catalog, IReadOnlyList<ForageReward> rewards)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(rewards);
        if (rewards.Count == 0) return true;
        long expectedRevision = inventory.Revision;
        ItemContainer staging = BuildStaging(inventory, catalog);
        ContainerTransaction transaction = ContainerTransaction.Begin();
        foreach (ForageReward reward in rewards)
        {
            if (string.IsNullOrWhiteSpace(reward.ItemId) || reward.Quantity <= 0) return false;
            var stack = new ItemStack(reward.ItemId, reward.Quantity);
            if (!transaction.Add(staging, stack).Succeeded) return false;
        }
        if (!transaction.Commit().Succeeded) return false;
        return inventory.PublishMenuEdit(expectedRevision, ReadStaging(staging));
    }

    public static bool TryConsume(Inventory inventory, ItemCatalog catalog, string itemId, int quantity)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentException.ThrowIfNullOrWhiteSpace(itemId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        if (!catalog.TryGet(itemId, out _) || inventory.Count(itemId) < quantity) return false;
        long expectedRevision = inventory.Revision;
        ItemContainer staging = BuildStaging(inventory, catalog);
        ContainerTransaction transaction = ContainerTransaction.Begin();
        int remaining = quantity;
        for (int index = 0; index < staging.Capacity && remaining > 0; index++)
        {
            ItemStack? stack = staging.Slots[index];
            if (stack is null || !string.Equals(stack.ItemId, itemId, StringComparison.Ordinal)) continue;
            int take = Math.Min(remaining, stack.Quantity);
            if (!transaction.Remove(staging, index, take, out _).Succeeded) return false;
            remaining -= take;
        }
        if (remaining > 0) return false;
        if (!transaction.Commit().Succeeded) return false;
        return inventory.PublishMenuEdit(expectedRevision, ReadStaging(staging));
    }

    private static ItemContainer BuildStaging(Inventory inventory, ItemCatalog catalog)
    {
        var stacks = new ItemStack?[inventory.Slots.Count];
        for (int index = 0; index < stacks.Length; index++)
        {
            InventorySlot slot = inventory.Slots[index];
            stacks[index] = slot.IsEmpty
                ? null
                : new ItemStack(slot.ItemId!, slot.Quantity, InventoryQuality.ToAttributes(slot.Quality));
        }
        return new ItemContainer(inventory.Slots.Count, new ItemCatalogContainerPolicy(catalog), stacks);
    }

    private static InventorySlot[] ReadStaging(ItemContainer staging)
    {
        var slots = new InventorySlot[staging.Slots.Count];
        for (int index = 0; index < slots.Length; index++)
        {
            ItemStack? stack = staging.Slots[index];
            slots[index] = stack is null
                ? InventorySlot.Empty
                : new InventorySlot(stack.ItemId, stack.Quantity,
                    InventoryQuality.FromAttributes(stack.Attributes));
        }
        return slots;
    }
}
