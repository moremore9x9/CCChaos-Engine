using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>
/// Geometria pura do modal de comércio em duas vistas: Comprar exibe até quatro ofertas
/// do comerciante com barra de rolagem lateral (sem botões de próxima/anterior, quantidade
/// ou ação) e Inventário exibe a mochila completa em uma linha de 12 slots, no mesmo desenho
/// do baú, em uma a três linhas conforme a capacidade da mochila. Desenho e hit testing
/// consultam a mesma vista.
/// </summary>
internal readonly record struct CommerceMenuLayout(Point Size, int EntryCount, int SelectedIndex,
    int ScrollOffset, bool Selling = false, int InventoryCount = 12)
{
    public const int DefaultInventorySlotCount = 12;
    public const int MaximumInventorySlotCount = 36;
    public const int MinimumRowPitch = 28;
    public const int MaximumRowPitch = 34;
    public const int MaximumVisibleOffers = 4;
    public const int MinimumVisibleOffers = 2;
    public const int MinimumOfferIconSize = 19;
    public const int MaximumOfferIconSize = 32;
    public const int OfferIconPadding = 2;
    public const int OfferTextGap = 6;
    public const int RowInset = 8;
    public const int ScrollRailWidth = 12;
    public const int ScrollArrowSize = 12;
    public const int MinimumScrollThumbHeight = 4;
    public const int InventoryColumns = 12;
    public const int TabWidth = 62;
    public const int TabHeight = 16;
    public const int TabGap = 4;
    public const int BuyTabIndex = 0;
    public const int SellTabIndex = 1;

    public Rectangle Panel
    {
        get
        {
            int width = Math.Min(Size.X - 12, 452);
            int height = Math.Min(Size.Y - 12, 264);
            return new((Size.X - width) / 2, (Size.Y - height) / 2, width, height);
        }
    }

    public Rectangle Close => new(Panel.Right - 22, Panel.Y + 5, 17, 17);
    public Rectangle BuyTab => new(Panel.X + 10, Panel.Y + 19, TabWidth, TabHeight);
    public Rectangle SellTab => new(BuyTab.Right + TabGap, BuyTab.Y, TabWidth, TabHeight);

    public Point Status => new(SellTab.Right + 8, Panel.Y + 22);
    public Point Feedback => new(Panel.X + 10, Panel.Bottom - 39);
    public Point DetailFirst => new(Panel.X + 10, Feedback.Y - 28);
    public Point DetailSecond => new(Panel.X + 10, Feedback.Y - 14);
    public Rectangle FooterClose => new(Panel.Right - 76, Panel.Bottom - 22, 66, 17);

    public int InventorySlotCount =>
        Math.Clamp(InventoryCount, DefaultInventorySlotCount, MaximumInventorySlotCount);
    public int InventoryRows => (InventorySlotCount + InventoryColumns - 1) / InventoryColumns;
    public int InventoryPitch =>
        Math.Clamp((Panel.Width - 20 - 8) / InventoryColumns, 20, 28);
    public int InventoryWidth => InventoryColumns * InventoryPitch;
    private int InventoryX => Panel.X + (Panel.Width - InventoryWidth) / 2;
    private int InventorySlotsY => Panel.Y + (InventoryRows > 1 ? 49 : 55);
    public Point InventoryLabel => new(InventoryX, Panel.Y + (InventoryRows > 1 ? 36 : 41));

    private int RowsStart => Panel.Y + 36;
    private int AvailableRowsHeight => Math.Max(0, DetailFirst.Y - 4 - RowsStart);
    public int VisibleRows => Math.Clamp(AvailableRowsHeight / MinimumRowPitch,
        MinimumVisibleOffers, MaximumVisibleOffers);
    public int RowPitch => Math.Clamp(AvailableRowsHeight / VisibleRows,
        MinimumRowPitch, MaximumRowPitch);
    public int RowHeight => RowPitch - 1;
    public int OfferIconSize => Math.Clamp(RowHeight, MinimumOfferIconSize, MaximumOfferIconSize);
    public int OfferTextOffset => OfferIconPadding + OfferIconSize + OfferTextGap;
    public float OfferTextScale => Panel.Width >= 400 ? 1.5f : 1.25f;
    public int MaxScroll => Math.Max(0, Math.Max(0, EntryCount) - VisibleRows);
    public int CurrentScroll => Math.Clamp(ScrollOffset, 0, MaxScroll);
    public int FirstEntry => CurrentScroll;
    public int VisibleEntries => Math.Clamp(EntryCount - FirstEntry, 0, VisibleRows);
    public bool CanScrollUp => CurrentScroll > 0;
    public bool CanScrollDown => CurrentScroll < MaxScroll;
    public bool HasScrollBar => !Selling && EntryCount > VisibleRows;

    public int TabAt(Point point)
    {
        if (BuyTab.Contains(point)) return BuyTabIndex;
        if (SellTab.Contains(point)) return SellTabIndex;
        return -1;
    }

    public Rectangle Row(int index)
    {
        if ((uint)index >= (uint)VisibleRows) throw new ArgumentOutOfRangeException(nameof(index));
        return new(Panel.X + RowInset, RowsStart + index * RowPitch,
            Panel.Width - 32, RowHeight);
    }

    /// <summary>Moldura quadrada à esquerda da linha onde o sprite do item é desenhado.</summary>
    public Rectangle OfferIcon(int index)
    {
        Rectangle row = Row(index);
        int size = OfferIconSize;
        return new Rectangle(row.X + OfferIconPadding, row.Y + (row.Height - size) / 2,
            size, size);
    }

    private int ScrollRailX => Panel.Right - 20;
    public Rectangle ScrollUp => new(ScrollRailX, RowsStart, ScrollRailWidth, ScrollArrowSize);
    public Rectangle ScrollDown
    {
        get
        {
            int rowsHeight = VisibleRows * RowPitch - 1;
            return new(ScrollRailX, RowsStart + rowsHeight - ScrollArrowSize,
                ScrollRailWidth, ScrollArrowSize);
        }
    }
    public Rectangle ScrollRunner => new(ScrollRailX + 2, ScrollUp.Bottom + 2,
        ScrollRailWidth - 4, Math.Max(0, ScrollDown.Top - 2 - (ScrollUp.Bottom + 2)));

    public int ScrollThumbHeight
    {
        get
        {
            int runnerHeight = Math.Max(1, ScrollRunner.Height);
            int entries = Math.Max(VisibleRows, EntryCount);
            return Math.Clamp(runnerHeight * VisibleRows / entries,
                Math.Min(MinimumScrollThumbHeight, runnerHeight), runnerHeight);
        }
    }

    public Rectangle ScrollThumbFor(int offset)
    {
        Rectangle runner = ScrollRunner;
        int thumbHeight = ScrollThumbHeight;
        int travel = Math.Max(0, runner.Height - thumbHeight);
        int scroll = Math.Clamp(offset, 0, MaxScroll);
        int thumbY = runner.Y + (MaxScroll <= 0 || travel == 0
            ? 0 : (int)(((long)travel * scroll + MaxScroll / 2) / MaxScroll));
        return new Rectangle(runner.X - 1, thumbY, runner.Width + 2, thumbHeight);
    }

    public Rectangle ScrollThumb => ScrollThumbFor(CurrentScroll);

    /// <summary>Converte a posição vertical do topo do polegar em um deslocamento da lista.</summary>
    public int ScrollForThumbTop(int thumbTop)
    {
        if (MaxScroll <= 0) return 0;
        Rectangle runner = ScrollRunner;
        int travel = Math.Max(0, runner.Height - ScrollThumbHeight);
        if (travel <= 0) return 0;
        int top = Math.Clamp(thumbTop, runner.Top, runner.Bottom - ScrollThumbHeight);
        return (int)(((long)(top - runner.Top) * MaxScroll + travel / 2) / travel);
    }

    public int ScrollForThumbCenter(int pointerY) =>
        ScrollForThumbTop(pointerY - ScrollThumbHeight / 2);

    public int EntryAt(Point point)
    {
        if (Selling) return -1;
        for (int index = 0; index < VisibleEntries; index++)
            if (Row(index).Contains(point)) return FirstEntry + index;
        return -1;
    }

    public Rectangle InventorySlot(int index)
    {
        if ((uint)index >= (uint)InventorySlotCount)
            throw new ArgumentOutOfRangeException(nameof(index));
        return new Rectangle(
            InventoryX + index % InventoryColumns * InventoryPitch,
            InventorySlotsY + index / InventoryColumns * InventoryPitch,
            InventoryPitch - 2, InventoryPitch - 2);
    }

    public int InventorySlotAt(Point point)
    {
        if (!Selling) return -1;
        for (int index = 0; index < InventorySlotCount; index++)
            if (InventorySlot(index).Contains(point)) return index;
        return -1;
    }
}
