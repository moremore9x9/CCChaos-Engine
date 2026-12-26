using System.Globalization;
using CCChaos.Game.Farming;

namespace CCChaos.Game;

/// <summary>
/// Entrada de apresentação derivada de um slot real do inventário. Não é um item nem estado
/// persistente: nome e quantidade são formatados apenas quando o inventário muda. O nome completo
/// é exibido somente no tooltip contextual, nunca sob cada slot do menu.
/// </summary>
internal readonly record struct DemoHotbarEntry(
    string? ItemId,
    string DisplayName,
    string Quantity,
    int? AtlasFrame,
    string QualityLabel,
    int? IconFrame = null,
    string? IconTextureAsset = null)
{
    public bool IsEmpty => ItemId is null;
    public static DemoHotbarEntry Empty => new(null, string.Empty, "0", null, string.Empty);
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
            slot.Quantity.ToString(CultureInfo.InvariantCulture),
            item.AtlasFrame >= 0 ? item.AtlasFrame : null,
            QualityLabel(slot.Quality), item.IconFrame, item.IconTextureAsset);
    }

    /// <summary>Rótulo textual da qualidade; Normal não adiciona ruído à interface.</summary>
    public static string QualityLabel(CropQuality quality) => quality switch
    {
        CropQuality.Normal => string.Empty,
        CropQuality.Silver => "Prata",
        CropQuality.Gold => "Ouro",
        CropQuality.Iridium => "Irídio",
        _ => throw new ArgumentOutOfRangeException(nameof(quality)),
    };
}
