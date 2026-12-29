using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

internal readonly record struct ChestMenuLayout(Point Size, int InventoryCount = Inventory.SlotCount)
{
    public const int Columns = 12;
    public const int ChestRows = 3;
    public const int ChestSlots = Columns * ChestRows;
    public const int MaximumInventorySlots = Inventory.MaxSlotCount;

    public int InventorySlotCount =>
        Math.Clamp(InventoryCount, Inventory.SlotCount, MaximumInventorySlots);
    public int InventoryRows => (InventorySlotCount + Columns - 1) / Columns;

    public Rectangle Panel
    {
        get
        {
            int width = Math.Min(Size.X - 16, 420);
            int baseHeight = 196 + (InventoryRows - 1) * 29;
            int maxHeight = Size.Y - (InventoryRows > 1 ? 8 : 30);
            int height = Math.Min(maxHeight, baseHeight);
            return new((Size.X - width) / 2, (Size.Y - height) / 2, width, height);
        }
    }

    public Rectangle Body => new(Panel.X + 10, Panel.Y + 24, Panel.Width - 20, Panel.Height - 34);
    public Rectangle Close => new(Panel.Right - 22, Panel.Y + 5, 17, 17);
    private int Pitch
    {
        get
        {
            int horizontal = Math.Max(20, Math.Min(28, (Body.Width - 8) / Columns));
            int vertical = (Body.Height - InventoryRows - 11 - 16) / (InventoryRows + 3);
            return Math.Max(16, Math.Min(horizontal, vertical));
        }
    }
    public Point InventoryLabel
    {
        get
        {
            Rectangle topRow = InventorySlot(InventorySlotCount - 1);
            return new Point(Body.X, topRow.Top - 13);
        }
    }
    public Rectangle ChestSlot(int index) => new(
        Body.X + index % Columns * Pitch,
        Body.Y + index / Columns * (Pitch + 1) + 12,
        Pitch - 2,
        Pitch - 2);
    public Rectangle InventorySlot(int index)
    {
        if ((uint)index >= (uint)InventorySlotCount)
            throw new ArgumentOutOfRangeException(nameof(index));
        return new Rectangle(
            Body.X + index % Columns * Pitch,
            Body.Bottom - Pitch - index / Columns * (Pitch + 1),
            Pitch - 2,
            Pitch - 2);
    }
    public Rectangle Organize => new(Panel.Right - 74, Body.Bottom - Pitch - 1, 62, Pitch - 2);

    public int ChestSlotAt(Point point)
    {
        for (int i = 0; i < ChestSlots; i++)
            if (ChestSlot(i).Contains(point)) return i;
        return -1;
    }

    public int InventorySlotAt(Point point)
    {
        for (int i = 0; i < InventorySlotCount; i++)
            if (InventorySlot(i).Contains(point)) return i;
        return -1;
    }
}
