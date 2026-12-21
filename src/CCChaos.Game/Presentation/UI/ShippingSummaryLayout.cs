using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>
/// Geometria pura do modal de resumo da remessa. A paginação e o hit testing usam as mesmas
/// coordenadas lógicas do desenho, sem alterar o estado do jogo.
/// </summary>
internal readonly record struct ShippingSummaryLayout(Point Size, int LineCount, int Page)
{
    public const int MaximumRows = 9;
    private const int RowPitch = 13;

    public Rectangle Panel
    {
        get
        {
            int width = Math.Min(Size.X - 16, 420);
            int height = Math.Min(Size.Y - 30, 196);
            return new((Size.X - width) / 2, (Size.Y - height) / 2, width, height);
        }
    }

    /// <summary>Linhas visíveis cabem acima do bloco de totais e saldo, sem sobreposição.</summary>
    public int RowsPerPage => Math.Clamp((Panel.Height - 78) / RowPitch, 2, MaximumRows);

    public int PageCount => Math.Max(1, (Math.Max(0, LineCount) + RowsPerPage - 1) / RowsPerPage);
    public int CurrentPage => Math.Clamp(Page, 0, PageCount - 1);
    public int FirstLine => CurrentPage * RowsPerPage;
    public int VisibleLines => Math.Clamp(LineCount - FirstLine, 0, RowsPerPage);
    public bool CanGoPrevious => CurrentPage > 0;
    public bool CanGoNext => CurrentPage < PageCount - 1;

    public Rectangle Close => new(Panel.Right - 22, Panel.Y + 5, 17, 17);
    public Rectangle Row(int index) => new(
        Panel.X + 10, Panel.Y + 28 + index * RowPitch, Panel.Width - 20, RowPitch - 1);
    public Point SummaryFirst => new(Panel.X + 10, Panel.Bottom - 46);
    public Point SummarySecond => new(Panel.X + 10, Panel.Bottom - 35);
    public Rectangle Previous => new(Panel.X + 10, Panel.Bottom - 24, 62, 18);
    public Rectangle Next => new(Panel.X + 78, Panel.Bottom - 24, 62, 18);
    public Rectangle FooterClose => new(Panel.Right - 72, Panel.Bottom - 24, 62, 18);
}
