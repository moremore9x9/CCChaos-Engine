namespace CCChaos.Game.Farming;

/// <summary>
/// Layout do atlas original de farming. O PNG tem 128x48 px, com 24 células de 16x16
/// organizadas em 8 colunas e 3 linhas. Não depende de GraphicsDevice.
/// </summary>
internal static class FarmingAtlas
{
    public const int CellSize = 16;
    public const int Columns = 8;
    public const int Rows = 3;
    public const int FrameCount = Columns * Rows;
    public const int TextureWidth = Columns * CellSize;
    public const int TextureHeight = Rows * CellSize;

    // Frames de solo e apresentação.
    public const int TilledDryFrame = 0;
    public const int TilledWetFrame = 1;
    public const int SelectionFrame = 6;
    public const int WaterOverlayFrame = 7;
    public const int EmptySlotFrame = 12;
    public const int LockedSlotFrame = 13;

    // Fases visuais dos cultivos.
    public const int CropASeedlingFrame = 2;
    public const int CropAMatureFrame = 4;
    public const int CropBSeedlingFrame = 8;
    public const int CropBMatureFrame = 10;
    public const int CropBRegrowFrame = 11;

    public static bool IsValidFrame(int frame) => frame >= 0 && frame < FrameCount;

    public static FarmAtlasCell GetCell(int frame)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(frame);
        if (frame >= FrameCount) throw new ArgumentOutOfRangeException(nameof(frame));
        return new FarmAtlasCell(frame % Columns, frame / Columns, CellSize, CellSize);
    }
}

/// <summary>Célula calculada do atlas; coordenadas em pixels independentes de MonoGame.</summary>
internal readonly record struct FarmAtlasCell(int Column, int Row, int Width, int Height)
{
    public int X => Column * Width;
    public int Y => Row * Height;
}
