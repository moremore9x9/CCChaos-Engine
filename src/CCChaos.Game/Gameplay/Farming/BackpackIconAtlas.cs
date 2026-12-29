using Microsoft.Xna.Framework;

namespace CCChaos.Game.Farming;

/// <summary>
/// Contrato do atlas original provisório dos ícones das mochilas compráveis no Armazém
/// (Mochila Grande e Mochila de Luxo). São 2 células 16×16 (2 colunas × 1 linha, 32×16 px),
/// com alfa binário: frame 0 vermelha e frame 1 azul.
/// </summary>
internal static class BackpackIconAtlas
{
    public const string TextureAsset = "Sprites/UI/BackpackIcons";
    public const int TextureWidth = 32;
    public const int TextureHeight = 16;
    public const int CellSize = 16;
    public const int Columns = 2;
    public const int Rows = 1;
    public const int FrameCount = Columns * Rows;

    public const int LargePackFrame = 0;
    public const int DeluxePackFrame = 1;

    public static bool IsValidFrame(int frame) => (uint)frame < FrameCount;

    public static Rectangle GetCell(int frame)
    {
        if (!IsValidFrame(frame)) throw new ArgumentOutOfRangeException(nameof(frame));
        return new Rectangle(frame % Columns * CellSize, frame / Columns * CellSize,
            CellSize, CellSize);
    }
}
