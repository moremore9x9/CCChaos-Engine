using Microsoft.Xna.Framework;

namespace CCChaos.Game.Farming;

/// <summary>Recortes do atlas provisório de itens e estados agrícolas da Fase 28.</summary>
internal static class FarmingIconAtlas
{
    public const int CellSize = 16;
    public const int Columns = 8;
    public const int Rows = 4;
    public const int FrameCount = Columns * Rows;
    public const int TextureWidth = Columns * CellSize;
    public const int TextureHeight = Rows * CellSize;
    public const int DeadCropFrame = 31;

    public static bool IsValidFrame(int frame) => frame >= 0 && frame < FrameCount;

    public static Rectangle GetCell(int frame)
    {
        if (!IsValidFrame(frame))
            throw new ArgumentOutOfRangeException(nameof(frame), frame,
                $"O frame deve estar entre 0 e {FrameCount - 1}.");
        return new Rectangle(frame % Columns * CellSize, frame / Columns * CellSize, CellSize, CellSize);
    }

    public static int SprinklerWorldFrame(SprinklerKind kind) => 28 + (int)kind;
}
