using Microsoft.Xna.Framework;

namespace CCChaos.Game;

internal enum ShippingSummaryViewMode
{
    Overview,
    CategoryDetail,
}

/// <summary>
/// Geometria pura do resumo noturno de remessas. Visão geral e detalhe compartilham o mesmo
/// painel adaptativo; paginação, desenho e hit testing usam exatamente estes retângulos.
/// </summary>
internal readonly record struct ShippingSummaryLayout(
    Point Size, ShippingSummaryViewMode View, int CategoryCount, int LineCount, int Page)
{
    public const int MaximumPanelWidth = 420;
    public const int MaximumPanelHeight = 206;
    public const int OverviewRowHeight = 18;
    public const int OverviewRowPitch = 20;
    public const int DetailRowHeight = 26;
    public const int DetailRowPitch = 29;

    public Rectangle Panel
    {
        get
        {
            int width = Math.Min(Math.Max(Size.X - 12, 1), MaximumPanelWidth);
            int height = Math.Min(Math.Max(Size.Y - 12, 1), MaximumPanelHeight);
            return new((Size.X - width) / 2, (Size.Y - height) / 2, width, height);
        }
    }

    public Rectangle ContentBounds => new(Panel.X + 8, Panel.Y + 25,
        Math.Max(1, Panel.Width - 16), Math.Max(1, Panel.Bottom - 45 - (Panel.Y + 25)));

    public int RowsPerPage => View == ShippingSummaryViewMode.Overview
        ? Math.Clamp(ContentBounds.Height / OverviewRowPitch, 1, 6)
        : Math.Clamp(ContentBounds.Height / DetailRowPitch, 1, 5);

    public int ItemCount => View == ShippingSummaryViewMode.Overview ? CategoryCount : LineCount;
    public int PageCount => Math.Max(1, (Math.Max(0, ItemCount) + RowsPerPage - 1) / RowsPerPage);
    public int CurrentPage => Math.Clamp(Page, 0, PageCount - 1);
    public int FirstIndex => CurrentPage * RowsPerPage;
    public int VisibleRows => Math.Clamp(ItemCount - FirstIndex, 0, RowsPerPage);
    public bool CanGoPrevious => CurrentPage > 0;
    public bool CanGoNext => CurrentPage < PageCount - 1;
    public bool HasBack => View == ShippingSummaryViewMode.CategoryDetail;

    public Rectangle Close => new(Panel.Right - 21, Panel.Y + 4, 16, 16);
    public Rectangle TotalBand => new(Panel.X + 8, Panel.Bottom - 43, Math.Max(1, Panel.Width - 16), 16);
    public Rectangle Previous => new(Panel.X + 8, Panel.Bottom - 22, 18, 18);
    public Rectangle Next => new(Panel.X + 29, Panel.Bottom - 22, 18, 18);
    public Rectangle Back => new(Panel.X + 52, Panel.Bottom - 23, 58, 19);
    public Rectangle Confirm => new(Panel.Right - 102, Panel.Bottom - 23, 94, 19);

    public Rectangle Row(int visibleIndex)
    {
        if ((uint)visibleIndex >= (uint)VisibleRows)
            throw new ArgumentOutOfRangeException(nameof(visibleIndex));
        int height = View == ShippingSummaryViewMode.Overview ? OverviewRowHeight : DetailRowHeight;
        int pitch = View == ShippingSummaryViewMode.Overview ? OverviewRowPitch : DetailRowPitch;
        return new Rectangle(ContentBounds.X, ContentBounds.Y + visibleIndex * pitch,
            ContentBounds.Width, height);
    }

    public Rectangle RowIcon(int visibleIndex)
    {
        Rectangle row = Row(visibleIndex);
        return new Rectangle(row.X + 3, row.Y + (row.Height - 16) / 2, 16, 16);
    }

    public Rectangle RowChevron(int visibleIndex)
    {
        Rectangle row = Row(visibleIndex);
        return new Rectangle(row.Right - 15, row.Y + (row.Height - 12) / 2, 12, 12);
    }

    public int RowAt(Point point)
    {
        if (!ContentBounds.Contains(point)) return -1;
        for (int index = 0; index < VisibleRows; index++)
            if (Row(index).Contains(point)) return index;
        return -1;
    }
}
