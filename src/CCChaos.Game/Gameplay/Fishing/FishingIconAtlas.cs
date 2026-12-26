using Microsoft.Xna.Framework;

namespace CCChaos.Game.Fishing;

/// <summary>
/// Recortes do atlas provisório de ícones da Fase 30 — Pesca. Os frames 0..29 pertencem aos
/// itens de pesca; os dois últimos ficam reservados e transparentes.
/// </summary>
internal static class FishingIconAtlas
{
    public const string TextureAsset = "Sprites/Fishing/FishingIcons";
    public const int CellSize = 16;
    public const int Columns = 8;
    public const int Rows = 4;
    public const int FrameCount = Columns * Rows;
    public const int ItemFrameCount = 30;
    public const int TextureWidth = Columns * CellSize;
    public const int TextureHeight = Rows * CellSize;

    public static bool IsValidFrame(int frame) => frame >= 0 && frame < FrameCount;

    public static bool IsValidItemFrame(int frame) => frame >= 0 && frame < ItemFrameCount;

    public static Rectangle GetCell(int frame)
    {
        if (!IsValidFrame(frame))
            throw new ArgumentOutOfRangeException(nameof(frame), frame,
                $"O frame deve estar entre 0 e {FrameCount - 1}.");
        return new Rectangle(frame % Columns * CellSize, frame / Columns * CellSize, CellSize, CellSize);
    }
}
