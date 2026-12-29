using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>Geometria do modal de remessa: um item recuperável e as linhas do inventário.</summary>
internal readonly record struct ShippingMenuLayout(Point Size, int InventoryCount = Inventory.SlotCount)
{
    public const int Columns = 12;
    public int InventorySlotCount =>
        Math.Clamp(InventoryCount, Inventory.SlotCount, Inventory.MaxSlotCount);
    public int InventoryRows => (InventorySlotCount + Columns - 1) / Columns;

    public Rectangle Panel
    {
        get
        {
            int width = Math.Min(Size.X - 16, 420);
            int baseHeight = 154 + (InventoryRows - 1) * 28;
            int height = Math.Min(Size.Y - 24, baseHeight);
            return new((Size.X - width) / 2, (Size.Y - height) / 2, width, height);
        }
    }

    public Rectangle Close => new(Panel.Right - 22, Panel.Y + 5, 17, 17);
    public Rectangle LastItemSlot => new(Panel.X + 12, Panel.Y + 34, 30, 30);
    public Point LastItemLabel => new(LastItemSlot.Right + 8, LastItemSlot.Y + 1);
    public Point LastItemHint => new(LastItemSlot.Right + 8, LastItemSlot.Y + 15);
    public Point LastValue => new(Panel.X + 12, Panel.Y + 66);
    public Point InventoryLabel => new(Panel.X + 12, Panel.Y + 82);
    private int InventoryY => Panel.Y + 99;
    private int InventoryPitch => Math.Clamp((Panel.Width - 24) / Columns, 12, 28);
    private int InventorySlotSize => Math.Max(8, InventoryPitch - 2);

    public Rectangle InventorySlot(int index)
    {
        if ((uint)index >= (uint)InventorySlotCount) throw new ArgumentOutOfRangeException(nameof(index));
        return new(Panel.X + 12 + index % Columns * InventoryPitch,
            InventoryY + index / Columns * (InventoryPitch + 1),
            InventorySlotSize, InventorySlotSize);
    }

    public int InventorySlotAt(Point point)
    {
        for (int index = 0; index < InventorySlotCount; index++)
            if (InventorySlot(index).Contains(point)) return index;
        return -1;
    }
}
