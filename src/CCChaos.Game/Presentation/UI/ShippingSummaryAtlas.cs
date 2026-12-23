using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>
/// Contrato do atlas original do resumo noturno de remessas (Fase 29-B). São 32 células
/// 16×16 (8 colunas × 4 linhas, 128×64 px), com alfa binário e sem texto embutido.
/// </summary>
internal static class ShippingSummaryAtlas
{
    public const string TextureAsset = "Sprites/UI/ShippingSummary";
    public const int TextureWidth = 128;
    public const int TextureHeight = 64;
    public const int CellSize = 16;
    public const int Columns = 8;

    public const int CategoryIconFrame = 0;
    public const int ChevronRight = 7;
    public const int BackArrow = 8;
    public const int ConfirmCheck = 9;
    public const int CloseCross = 10;
    public const int PagePrevious = 11;
    public const int PageNext = 12;
    public const int Moon = 13;
    public const int Coin = 14;
    public const int Sparkle = 15;
    public const int CornerTopLeft = 16;
    public const int CornerTopRight = 17;
    public const int CornerBottomLeft = 18;
    public const int CornerBottomRight = 19;
    public const int HeaderRule = 20;
    public const int RibbonLeft = 21;
    public const int RibbonRight = 22;
    public const int ScrollThumb = 23;
    public const int Calendar = 24;
    public const int Ledger = 25;
    public const int NightTile = 26;
    public const int Crate = 27;
    public const int Barn = 28;
    public const int Wheat = 29;
    public const int StarSmall = 30;
    public const int Seal = 31;

    public static Rectangle Cell(int frame)
    {
        if ((uint)frame >= 32) throw new ArgumentOutOfRangeException(nameof(frame));
        return new Rectangle(frame % Columns * CellSize, frame / Columns * CellSize,
            CellSize, CellSize);
    }
}
