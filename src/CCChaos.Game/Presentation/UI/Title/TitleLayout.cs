using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>Coordenadas lógicas comuns à apresentação e ao teste de ponteiro do menu.</summary>
internal readonly record struct TitleLayout(Point Size)
{
    private int RowWidth => Math.Min(Size.X - 30, 382);
    private int RowX => (Size.X - RowWidth) / 2;
    private int RowY => Size.Y * 58 / 100;
    private int PanelWidth => Math.Min(Size.X - 20, 406);
    private int PanelHeight => Math.Min(Size.Y - 12, 218);

    public Rectangle Sign => new(RowX, Size.Y * 14 / 100, RowWidth, RowWidth * 98 / 368);
    public static TitleAction MainAction(int index) => index switch
    {
        0 => TitleAction.New, 1 => TitleAction.Load, 2 => TitleAction.Quit,
        _ => throw new ArgumentOutOfRangeException(nameof(index)),
    };

    public Rectangle MainButton(int index) => new(RowX + RowWidth * index / 3 + 2, RowY, RowWidth / 3 - 4, 42);
    public Rectangle UtilityButton(int index) => new(Size.X - 58 + 28 * index, Size.Y - 29, 25, 24);
    public Rectangle Panel => new((Size.X - PanelWidth) / 2, (Size.Y - PanelHeight) / 2, PanelWidth, PanelHeight);
}
