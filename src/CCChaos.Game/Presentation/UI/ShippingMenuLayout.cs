using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>Geometria do modal de remessa: um item recuperável e a linha do inventário.</summary>
internal readonly record struct ShippingMenuLayout(Point Size)
{
    public Rectangle Panel
    {
        get
        {
            int width = Math.Min(Size.X - 16, 420);
            int height = Math.Min(Size.Y - 24, 154);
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
    private int InventoryPitch => Math.Clamp((Panel.Width - 24) / Inventory.SlotCount, 12, 28);
    private int InventorySlotSize => Math.Max(8, InventoryPitch - 2);

    public Rectangle InventorySlot(int index)
    {
        if ((uint)index >= Inventory.SlotCount) throw new ArgumentOutOfRangeException(nameof(index));
        return new(Panel.X + 12 + index * InventoryPitch, InventoryY, InventorySlotSize,
            InventorySlotSize);
    }

    public int InventorySlotAt(Point point)
    {
        for (int index = 0; index < Inventory.SlotCount; index++)
            if (InventorySlot(index).Contains(point)) return index;
        return -1;
    }
}
