using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>
/// Geometria pura do modal de comércio (loja, comprador e itinerante). Desenho e hit testing
/// compartilham estas regiões lógicas; a quantidade de linhas visíveis se adapta ao tamanho
/// lógico sem tocar no estado do jogo.
/// </summary>
internal readonly record struct CommerceMenuLayout(Point Size, int EntryCount, int SelectedIndex, int Page)
{
    public const int RowPitch = 14;
    public const int MaximumRows = 7;

    public Rectangle Panel
    {
        get
        {
            int width = Math.Min(Size.X - 12, 452);
            int height = Math.Min(Size.Y - 12, 244);
            return new((Size.X - width) / 2, (Size.Y - height) / 2, width, height);
        }
    }

    public Rectangle Close => new(Panel.Right - 22, Panel.Y + 5, 17, 17);
    private int ActionY => Panel.Bottom - 60;

    public Point Status => new(Panel.X + 10, Panel.Y + 20);
    public Point DetailFirst => new(Panel.X + 10, ActionY - 28);
    public Point DetailSecond => new(Panel.X + 10, ActionY - 14);
    public Point Feedback => new(Panel.X + 10, Panel.Bottom - 39);
    public Rectangle Minus => new(Panel.X + 10, ActionY, 18, 18);
    public Rectangle Quantity => new(Panel.X + 30, ActionY, 36, 18);
    public Rectangle Plus => new(Panel.X + 68, ActionY, 18, 18);
    public Rectangle Action => new(Panel.Right - 98, ActionY, 88, 18);
    public Rectangle Previous => new(Panel.X + 10, Panel.Bottom - 22, 60, 17);
    public Rectangle Next => new(Panel.X + 74, Panel.Bottom - 22, 60, 17);
    public Rectangle FooterClose => new(Panel.Right - 76, Panel.Bottom - 22, 66, 17);

    private int RowsStart => Panel.Y + 34;
    private int AvailableRowsHeight => Math.Max(0, DetailFirst.Y - 4 - RowsStart);
    public int RowsPerPage => Math.Clamp(AvailableRowsHeight / RowPitch, 2, MaximumRows);
    public int PageCount => Math.Max(1, (Math.Max(0, EntryCount) + RowsPerPage - 1) / RowsPerPage);
    public int CurrentPage => Math.Clamp(Page, 0, PageCount - 1);
    public int FirstEntry => CurrentPage * RowsPerPage;
    public int VisibleEntries => Math.Clamp(EntryCount - FirstEntry, 0, RowsPerPage);
    public bool CanGoPrevious => CurrentPage > 0;
    public bool CanGoNext => CurrentPage < PageCount - 1;

    /// <summary>Sem seleção não há ação comercial; o fechamento fica só no X e no rodapé.</summary>
    public bool HasAction => EntryCount > 0 && (uint)SelectedIndex < (uint)EntryCount;

    /// <summary>Seleção segura ao trocar de página: nunca aponta para uma linha fora da página visível.</summary>
    public int SelectionForPage(int page)
    {
        int target = Math.Clamp(page, 0, PageCount - 1);
        return EntryCount <= 0 ? -1 : Math.Min(target * RowsPerPage, EntryCount - 1);
    }

    public Rectangle Row(int index)
    {
        if ((uint)index >= (uint)RowsPerPage) throw new ArgumentOutOfRangeException(nameof(index));
        return new(Panel.X + 8, RowsStart + index * RowPitch, Panel.Width - 16, RowPitch - 1);
    }

    public int EntryAt(Point point)
    {
        for (int index = 0; index < VisibleEntries; index++)
            if (Row(index).Contains(point)) return FirstEntry + index;
        return -1;
    }
}
