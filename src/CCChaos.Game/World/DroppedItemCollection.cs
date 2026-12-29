using System.Globalization;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

internal sealed record DroppedItemSaveData
{
    public required string Id { get; init; }
    public required string AreaId { get; init; }
    public required string ItemId { get; init; }
    public int Quantity { get; init; }
    public CropQuality Quality { get; init; } = CropQuality.Normal;
    public int X { get; init; }
    public int Y { get; init; }
}

internal sealed record DroppedItemsSaveData
{
    public required DroppedItemSaveData[] Items { get; init; }
}

internal sealed class DroppedItem
{
    public required string Id { get; init; }
    public required string AreaId { get; init; }
    public required string ItemId { get; init; }
    public required int Quantity { get; set; }
    public required CropQuality Quality { get; init; }
    public required int X { get; init; }
    public required int Y { get; init; }
    public float Age { get; set; }
    public bool PickupArmed { get; set; }
    public bool FullNoticeShown { get; set; }
}

internal readonly record struct DroppedPickupResult(int Quantity, string? ItemId, bool InventoryFull)
{
    public bool Collected => Quantity > 0;
}

/// <summary>
/// Itens largados no chão por área. O estado persistente guarda somente identidade, pilha,
/// qualidade e posição; a idade usada para a animação e o atraso de coleta é transitória.
/// </summary>
internal sealed class DroppedItemCollection
{
    public const float PickupDelay = 0.35f;
    public const float PickupRadius = 11f;
    public const int VisualSize = 8;
    private static readonly DroppedItem[] NoItems = [];

    private readonly List<DroppedItem> _items = new();
    private readonly Dictionary<string, List<DroppedItem>> _byArea = new(StringComparer.Ordinal);
    private readonly HashSet<string> _ids = new(StringComparer.Ordinal);
    private int _nextSequence;

    public int Count => _items.Count;

    public IReadOnlyList<DroppedItem> ForArea(string areaId) =>
        _byArea.TryGetValue(areaId, out List<DroppedItem>? items) ? items : NoItems;

    /// <summary>Indica se alguma pilha no chão da área ocupa a célula informada.</summary>
    public bool OccupiesTile(string areaId, int tileX, int tileY, int tileSize)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(areaId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tileSize);
        if (!_byArea.TryGetValue(areaId, out List<DroppedItem>? items)) return false;
        int left = tileX * tileSize;
        int top = tileY * tileSize;
        for (int index = 0; index < items.Count; index++)
        {
            DroppedItem item = items[index];
            if (item.X >= left && item.X < left + tileSize && item.Y >= top && item.Y < top + tileSize)
                return true;
        }
        return false;
    }

    public DroppedItem Add(string areaId, string itemId, int quantity, CropQuality quality, int x, int y,
        float age = 0f)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(areaId);
        ArgumentException.ThrowIfNullOrWhiteSpace(itemId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        if (quality is < CropQuality.Normal or > CropQuality.Iridium)
            throw new ArgumentOutOfRangeException(nameof(quality));

        if (!_byArea.TryGetValue(areaId, out List<DroppedItem>? areaItems))
        {
            areaItems = new List<DroppedItem>();
            _byArea.Add(areaId, areaItems);
        }

        string id;
        do
        {
            id = string.Create(CultureInfo.InvariantCulture, $"dropped.{++_nextSequence}");
        } while (!_ids.Add(id));

        var item = new DroppedItem
        {
            Id = id,
            AreaId = areaId,
            ItemId = itemId,
            Quantity = quantity,
            Quality = quality,
            X = x,
            Y = y,
            Age = age,
            PickupArmed = age >= PickupDelay,
        };
        _items.Add(item);
        areaItems.Add(item);
        return item;
    }

    public bool Remove(DroppedItem item)
    {
        if (item is null || !_ids.Remove(item.Id)) return false;
        _items.Remove(item);
        if (_byArea.TryGetValue(item.AreaId, out List<DroppedItem>? areaItems))
        {
            areaItems.Remove(item);
            if (areaItems.Count == 0) _byArea.Remove(item.AreaId);
        }
        return true;
    }

    public void Advance(float seconds, string areaId)
    {
        if (seconds <= 0f) return;
        if (!_byArea.TryGetValue(areaId, out List<DroppedItem>? items)) return;
        for (int index = 0; index < items.Count; index++) items[index].Age += seconds;
    }

    /// <summary>
    /// Tenta coletar um único item elegível próximo ao centro informado. Devolve a quantidade
    /// adicionada ao inventário e deixa o restante no chão quando a capacidade é parcial.
    /// </summary>
    public DroppedPickupResult CollectNear(string areaId, Vector2 center, float radius,
        Inventory inventory, ItemCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(catalog);
        if (!_byArea.TryGetValue(areaId, out List<DroppedItem>? items)) return default;
        float radiusSquared = radius * radius;
        string? fullItemId = null;
        for (int index = 0; index < items.Count; index++)
        {
            DroppedItem item = items[index];
            if (item.Age < PickupDelay) continue;
            float dx = item.X - center.X;
            float dy = item.Y - center.Y;
            bool inside = dx * dx + dy * dy <= radiusSquared;
            if (!item.PickupArmed)
            {
                // Um item largado sob o jogador só fica coletável depois que ele se afasta;
                // assim a pilha não volta ao inventário enquanto ele permanece parado.
                if (inside) continue;
                item.PickupArmed = true;
                continue;
            }
            if (!inside) continue;

            int added = inventory.Add(item.ItemId, item.Quantity, catalog, item.Quality);
            if (added <= 0)
            {
                if (!item.FullNoticeShown)
                {
                    item.FullNoticeShown = true;
                    fullItemId ??= item.ItemId;
                }
                continue;
            }

            item.Quantity -= added;
            item.FullNoticeShown = false;
            if (item.Quantity <= 0) Remove(item);
            return new DroppedPickupResult(added, item.ItemId, InventoryFull: false);
        }
        return fullItemId is null ? default : new DroppedPickupResult(0, fullItemId, InventoryFull: true);
    }

    public DroppedItemsSaveData CaptureState()
    {
        var items = new DroppedItemSaveData[_items.Count];
        for (int index = 0; index < _items.Count; index++)
        {
            DroppedItem item = _items[index];
            items[index] = new DroppedItemSaveData
            {
                Id = item.Id,
                AreaId = item.AreaId,
                ItemId = item.ItemId,
                Quantity = item.Quantity,
                Quality = item.Quality,
                X = item.X,
                Y = item.Y,
            };
        }
        return new DroppedItemsSaveData { Items = items };
    }

    public static DroppedItemCollection Restore(DroppedItemsSaveData? data,
        IReadOnlyList<MapAssets.Definition> maps, ItemCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(maps);
        ArgumentNullException.ThrowIfNull(catalog);
        var collection = new DroppedItemCollection();
        if (data is null) return collection;
        ValidateSaveStructure(data, maps);

        foreach (DroppedItemSaveData saved in data.Items)
        {
            if (!catalog.TryGet(saved.ItemId, out ItemDefinition? definition) || definition is null)
                throw new InvalidDataException($"Item de chão desconhecido no save: '{saved.ItemId}'.");
            if (definition.IsBackpack || definition.UsesSingleSlot)
                throw new InvalidDataException($"Item '{saved.ItemId}' não pode estar no chão.");
            if (saved.Quantity > definition.MaxStack)
                throw new InvalidDataException($"Quantidade inválida para item de chão '{saved.ItemId}'.");
            if (saved.Quality != CropQuality.Normal && !definition.AllowsQuality)
                throw new InvalidDataException($"Qualidade inválida para item de chão '{saved.ItemId}'.");

            if (!collection._byArea.TryGetValue(saved.AreaId, out List<DroppedItem>? areaItems))
            {
                areaItems = new List<DroppedItem>();
                collection._byArea.Add(saved.AreaId, areaItems);
            }
            var item = new DroppedItem
            {
                Id = saved.Id,
                AreaId = saved.AreaId,
                ItemId = saved.ItemId,
                Quantity = saved.Quantity,
                Quality = saved.Quality,
                X = saved.X,
                Y = saved.Y,
                Age = PickupDelay,
                PickupArmed = true,
            };
            collection._items.Add(item);
            areaItems.Add(item);
            collection._ids.Add(item.Id);
            collection.AdvanceSequence(saved.Id);
        }
        return collection;
    }

    public static void ValidateSaveStructure(DroppedItemsSaveData? data,
        IReadOnlyList<MapAssets.Definition> maps)
    {
        ArgumentNullException.ThrowIfNull(maps);
        if (data is null) return;
        if (data.Items is null) throw new InvalidDataException("Coleção de itens no chão nula.");

        var mapsById = new Dictionary<string, MapAssets.Definition>(StringComparer.Ordinal);
        foreach (MapAssets.Definition map in maps)
        {
            ArgumentNullException.ThrowIfNull(map);
            mapsById.TryAdd(map.Id, map);
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (DroppedItemSaveData? item in data.Items)
        {
            if (item is null) throw new InvalidDataException("Item de chão nulo no save.");
            if (string.IsNullOrWhiteSpace(item.Id))
                throw new InvalidDataException("Item de chão sem ID.");
            if (!ids.Add(item.Id))
                throw new InvalidDataException($"ID de item no chão repetido: '{item.Id}'.");
            if (string.IsNullOrWhiteSpace(item.ItemId))
                throw new InvalidDataException($"Item de chão sem itemId: '{item.Id}'.");
            if (item.Quantity <= 0 || item.Quantity > ItemCatalog.MaximumStack)
                throw new InvalidDataException($"Quantidade inválida para item de chão '{item.Id}'.");
            if (item.Quality is < CropQuality.Normal or > CropQuality.Iridium)
                throw new InvalidDataException($"Qualidade inválida para item de chão '{item.Id}'.");
            if (string.IsNullOrWhiteSpace(item.AreaId) || !mapsById.TryGetValue(item.AreaId, out MapAssets.Definition? map))
                throw new InvalidDataException($"Área de item no chão não existe: '{item.AreaId}'.");
            if (item.X < 0 || item.Y < 0 || item.X >= map.Map.PixelSize.X || item.Y >= map.Map.PixelSize.Y)
                throw new InvalidDataException(
                    $"Item de chão '{item.Id}' fora dos limites da área '{item.AreaId}'.");
        }
    }

    /// <summary>
    /// Escolhe deterministicamente uma célula livre nas imediações do jogador, começando à
    /// frente da direção em que ele olha. Devolve falso se nenhuma célula livre existir.
    /// </summary>
    public static bool TryChooseDropTile(int width, int height, Point playerTile, Point facing,
        Func<int, int, bool> isBlocked, out Point tile)
    {
        ArgumentNullException.ThrowIfNull(isBlocked);
        tile = default;
        if (width <= 0 || height <= 0) return false;

        Point forward = facing == default ? new Point(0, 1) : facing;
        if (forward.X != 0 && forward.Y != 0) forward = new Point(Math.Sign(forward.X), 0);
        var side = new Point(-forward.Y, forward.X);
        var back = new Point(-forward.X, -forward.Y);
        var opposite = new Point(-side.X, -side.Y);
        var forward2 = new Point(forward.X * 2, forward.Y * 2);
        var back2 = new Point(back.X * 2, back.Y * 2);
        var side2 = new Point(side.X * 2, side.Y * 2);
        var opposite2 = new Point(opposite.X * 2, opposite.Y * 2);

        Span<Point> offsets = stackalloc Point[16]
        {
            forward,
            forward + side,
            forward + opposite,
            side,
            opposite,
            back,
            back + side,
            back + opposite,
            forward2,
            forward2 + side,
            forward2 + opposite,
            side2,
            opposite2,
            back2,
            back2 + side,
            back2 + opposite,
        };
        for (int index = 0; index < offsets.Length; index++)
        {
            Point candidate = new(playerTile.X + offsets[index].X, playerTile.Y + offsets[index].Y);
            if (candidate.X < 0 || candidate.Y < 0 || candidate.X >= width || candidate.Y >= height) continue;
            if (isBlocked(candidate.X, candidate.Y)) continue;
            tile = candidate;
            return true;
        }
        return false;
    }

    private void AdvanceSequence(string id)
    {
        const string prefix = "dropped.";
        if (!id.StartsWith(prefix, StringComparison.Ordinal)) return;
        if (int.TryParse(id.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture,
                out int sequence) && sequence > _nextSequence)
            _nextSequence = sequence;
    }
}
