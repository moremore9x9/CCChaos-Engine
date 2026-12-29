using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>
/// Geometria pura do modal de comércio no estilo PC de Stardew Valley: painel compacto de
/// ofertas sem abas (até quatro linhas visíveis e barra de rolagem lateral) logo acima do
/// inventário completo do jogador, sempre visível no rodapé da tela (12 colunas, uma a três
/// linhas conforme a capacidade), com a caixa de ouro à esquerda. Desenho e hit testing
/// consultam a mesma geometria.
/// </summary>
internal readonly record struct CommerceMenuLayout(Point Size, int EntryCount, int SelectedIndex,
    int ScrollOffset, int InventoryCount = 12)
{
    public const int DefaultInventorySlotCount = 12;
    public const int MaximumInventorySlotCount = 36;
    public const int ScreenMargin = 4;
    public const int PanelGap = 4;
    public const int MaximumPanelWidth = 452;
    public const int MinimumRowPitch = 20;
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
    public const int InventoryPanelPadding = 4;
    public const int MinimumInventoryPitch = 20;
    public const int MaximumInventoryPitch = 28;
    public const int GoldBoxWidth = 58;
    public const int GoldBoxHeight = 18;
    public const int GoldGap = 4;
    public const int HeaderHeight = 24;
    public const int PanelBottomPadding = 4;

    private int PanelWidth => Math.Min(Size.X - 12, MaximumPanelWidth);
    private int AvailableRowsHeight => Math.Max(0, InventoryPanel.Y - PanelGap - ScreenMargin
        - HeaderHeight - PanelBottomPadding);
    private int PanelHeight => HeaderHeight + VisibleRows * RowPitch - 1 + PanelBottomPadding;

    public Rectangle Panel => new((Size.X - PanelWidth) / 2,
        InventoryPanel.Y - PanelGap - PanelHeight, PanelWidth, PanelHeight);

    public Rectangle Close => new(Panel.Right - 22, Panel.Y + 4, 17, 17);
    public Point Title => new(Panel.X + 8, Panel.Y + 7);
    /// <summary>Âncora direita (borda direita do texto) do status do comércio no cabeçalho.</summary>
    public Point Status => new(Panel.Right - 26, Panel.Y + 7);

    public int InventorySlotCount =>
        Math.Clamp(InventoryCount, DefaultInventorySlotCount, MaximumInventorySlotCount);
    public int InventoryRows => (InventorySlotCount + InventoryColumns - 1) / InventoryColumns;
    public int InventoryPitch =>
        Math.Clamp((Size.X - ScreenMargin * 2 - GoldBoxWidth - GoldGap
            - InventoryPanelPadding * 2) / InventoryColumns,
            MinimumInventoryPitch, MaximumInventoryPitch);
    public int InventoryWidth => InventoryColumns * InventoryPitch;
    public int InventoryPanelWidth => InventoryWidth + InventoryPanelPadding * 2;
    public int InventoryPanelHeight => InventoryRows * InventoryPitch + 6;
    private int InventoryClusterX => Math.Max(ScreenMargin,
        (Size.X - (GoldBoxWidth + GoldGap + InventoryPanelWidth)) / 2);

    public Rectangle InventoryPanel => new(
        InventoryClusterX + GoldBoxWidth + GoldGap,
        Size.Y - ScreenMargin - InventoryPanelHeight,
        InventoryPanelWidth, InventoryPanelHeight);

    public Rectangle GoldBox => new(InventoryClusterX,
        InventoryPanel.Y + InventoryPanelPadding
            + Math.Max(0, (InventoryPitch - 2 - GoldBoxHeight) / 2),
        GoldBoxWidth, GoldBoxHeight);

    private int RowsStart => Panel.Y + HeaderHeight;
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
    public bool HasScrollBar => EntryCount > VisibleRows;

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
        for (int index = 0; index < VisibleEntries; index++)
            if (Row(index).Contains(point)) return FirstEntry + index;
        return -1;
    }

    public Rectangle InventorySlot(int index)
    {
        if ((uint)index >= (uint)InventorySlotCount)
            throw new ArgumentOutOfRangeException(nameof(index));
        return new Rectangle(
            InventoryPanel.X + InventoryPanelPadding + index % InventoryColumns * InventoryPitch,
            InventoryPanel.Y + InventoryPanelPadding + index / InventoryColumns * InventoryPitch,
            InventoryPitch - 2, InventoryPitch - 2);
    }

    public int InventorySlotAt(Point point)
    {
        for (int index = 0; index < InventorySlotCount; index++)
            if (InventorySlot(index).Contains(point)) return index;
        return -1;
    }
}
