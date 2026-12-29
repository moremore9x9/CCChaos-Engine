using Microsoft.Xna.Framework;

namespace CCChaos.Game;

internal enum PlayerMenuPage
{
    Inventory, Skills, Social, Map, Crafting, Animals, Powers, Collections, Options, Exit,
}

internal readonly record struct PlayerMenuLayout(Point Size)
{
    public const int PageCount = 10;
    public const int Columns = 12;
    public const int VisualSlots = 36;
    public const int RowHeight = 18;

    public Rectangle Panel
    {
        get
        {
            int width = Math.Min(Size.X - 16, 418);
            int height = Math.Min(Size.Y - 40, 194);
            return new((Size.X - width) / 2, (Size.Y - height) / 2 + 7, width, height);
        }
    }

    public Rectangle Body => Inset(Panel, 10, 24, 10, 9);
    public Rectangle Close => new(Panel.Right - 20, Panel.Top - 17, 19, 19);
    public Rectangle Tab(int index) => new(Panel.Left + 8 + index * TabPitch, Panel.Top - 19, TabPitch - 2, 21);
    private int TabPitch => Math.Min(33, (Panel.Width - 34) / PageCount);
    private int SlotPitch => Math.Min(29, (Body.Width - 28) / Columns);
    private int GridHeight => Math.Min(24, SlotPitch);
    public Rectangle Slot(int index) => new(Body.X + index % Columns * SlotPitch, Body.Y + index / Columns * GridHeight,
        SlotPitch - 2, GridHeight - 2);
    public Rectangle Trash => new(Body.Right - 23, Body.Top + GridHeight + 5, 22, 22);
    public Rectangle Organize => new(Trash.X, Trash.Bottom + 3, 22, 19);
    public Rectangle InventoryDetails => new(Body.X, Body.Y + GridHeight * 3 + 4, Body.Width, Body.Height - GridHeight * 3 - 4);
    public Rectangle ListRow(int visible) => new(Body.X, Body.Y + visible * RowHeight, Body.Width - 23, RowHeight - 2);
    public int VisibleRows => Math.Max(1, Body.Height / RowHeight);
    public Rectangle ScrollUp => new(Body.Right - 18, Body.Top, 17, 16);
    public Rectangle ScrollDown => new(Body.Right - 18, Body.Bottom - 16, 17, 16);
    public Rectangle ExitButton(int index) => new(Body.Center.X - 95, Body.Top + 8 + index * 31, 190, 25);
    public Rectangle Prompt => new(Panel.Center.X - 135, Panel.Center.Y - 33, 270, 66);
    public Rectangle Confirm(int index) => new(Prompt.X + 14 + index * 128, Prompt.Bottom - 27, 114, 20);

    public int SlotAt(Point point)
    {
        for (int i = 0; i < VisualSlots; i++)
            if (Slot(i).Contains(point)) return i;
        return -1;
    }

    /// <summary>
    /// Indica que o ponteiro está fora do painel, das abas e do botão de fechar. Ponteiro nulo
    /// (cursor sobre a moldura/fora da apresentação) também conta como fora do menu.
    /// </summary>
    public bool IsOutsideMenu(Point? point)
    {
        if (point is not Point cursor) return true;
        if (Panel.Contains(cursor) || Close.Contains(cursor)) return false;
        for (int i = 0; i < PageCount; i++)
            if (Tab(i).Contains(cursor)) return false;
        return true;
    }

    private static Rectangle Inset(Rectangle rect, int left, int top, int right, int bottom) =>
        new(rect.X + left, rect.Y + top, rect.Width - left - right, rect.Height - top - bottom);
}
