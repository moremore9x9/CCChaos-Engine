using Microsoft.Xna.Framework;

namespace CCChaos.Game;

internal readonly record struct ChestMenuLayout(Point Size)
{
    public const int Columns = 12;
    public const int ChestRows = 3;
    public const int ChestSlots = Columns * ChestRows;

    public Rectangle Panel
    {
        get
        {
            int width = Math.Min(Size.X - 16, 420);
            int height = Math.Min(Size.Y - 30, 196);
            return new((Size.X - width) / 2, (Size.Y - height) / 2, width, height);
        }
    }

    public Rectangle Body => new(Panel.X + 10, Panel.Y + 24, Panel.Width - 20, Panel.Height - 34);
    public Rectangle Close => new(Panel.Right - 22, Panel.Y + 5, 17, 17);
    private int Pitch => Math.Max(20, Math.Min(28, (Body.Width - 8) / Columns));
    public Rectangle ChestSlot(int index) => new(
        Body.X + index % Columns * Pitch,
        Body.Y + index / Columns * (Pitch + 1) + 12,
        Pitch - 2,
        Pitch - 2);
    public Rectangle InventorySlot(int index) => new(
        Body.X + index % Columns * Pitch,
        Body.Bottom - Pitch,
        Pitch - 2,
        Pitch - 2);
    public Rectangle Organize => new(Panel.Right - 74, Body.Bottom - Pitch - 1, 62, Pitch - 2);

    public int ChestSlotAt(Point point)
    {
        for (int i = 0; i < ChestSlots; i++)
            if (ChestSlot(i).Contains(point)) return i;
        return -1;
    }

    public int InventorySlotAt(Point point)
    {
        for (int i = 0; i < 12; i++)
            if (InventorySlot(i).Contains(point)) return i;
        return -1;
    }
}
