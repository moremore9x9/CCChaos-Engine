using System.Globalization;
using CCChaos.Game.Farming;

namespace CCChaos.Game;

/// <summary>
/// Entrada de apresentação derivada de um slot real do inventário. Não é um item nem estado
/// persistente: rótulo e quantidade são formatados apenas quando o inventário muda.
/// </summary>
internal readonly record struct DemoHotbarEntry(
    string? ItemId,
    string DisplayName,
    string Label,
    string Quantity,
    int? AtlasFrame)
{
    public bool IsEmpty => ItemId is null;
    public static DemoHotbarEntry Empty => new(null, string.Empty, string.Empty, "0", null);
}

/// <summary>Converte slots do inventário game-owned em entradas de apresentação da hotbar/menu.</summary>
internal static class DemoHotbarContent
{
    public const int SlotCount = Inventory.SlotCount;

    public static DemoHotbarEntry Create(InventorySlot slot, ItemCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        if (slot.ItemId is null) return DemoHotbarEntry.Empty;

        ItemDefinition item = catalog.Get(slot.ItemId);
        return new DemoHotbarEntry(
            item.Id,
            item.DisplayName,
            CompactLabel(item.DisplayName),
            slot.Quantity.ToString(CultureInfo.InvariantCulture),
            item.AtlasFrame);
    }

    private static string CompactLabel(string displayName) =>
        displayName.Length <= 4 ? displayName : displayName[..4];
}
