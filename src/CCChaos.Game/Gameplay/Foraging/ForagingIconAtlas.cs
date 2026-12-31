using Microsoft.Xna.Framework;

namespace CCChaos.Game.Foraging;

/// <summary>Layout do atlas de ícones de itens de coleta silvestre (Fase 31).</summary>
internal static class ForagingIconAtlas
{
    public const string TextureAsset = "Sprites/Foraging/ForagingIcons";
    public const int CellSize = 16;
    public const int Columns = 8;
    public const int Rows = 4;
    public const int FrameCount = Columns * Rows;
    public const int TextureWidth = Columns * CellSize;
    public const int TextureHeight = Rows * CellSize;

    public static bool IsValidFrame(int frame) => frame >= 0 && frame < FrameCount;

    public static Rectangle GetCell(int frame)
    {
        if (!IsValidFrame(frame)) throw new ArgumentOutOfRangeException(nameof(frame));
        return new Rectangle(frame % Columns * CellSize, frame / Columns * CellSize, CellSize, CellSize);
    }
}

/// <summary>Layout dos sprites de mundo da ecologia (arbustos, musgo e floração).</summary>
internal static class ForagingSpriteAtlas
{
    public const string TextureAsset = "Sprites/Foraging/ForagingSprites";
    public const int CellSize = 32;
    public const int Columns = 8;
    public const int Rows = 4;
    public const int TextureWidth = Columns * CellSize;
    public const int TextureHeight = Rows * CellSize;

    // Frames 0..11 (linhas 0 e início da 1) eram as árvores provisórias da Fase 31; o
    // runtime usa WildTreeAtlas sobre FarmProps.png e não consome mais esses frames.
    // Linha 1: arbustos (12..15) e sobreposições de evento.
    // Linha 2: floração de âmbar e marcadores de musgo (17/19).
    public static bool IsValidFrame(int frame) => frame >= 0 && frame < Columns * Rows;

    public static Rectangle GetCell(int frame)
    {
        if (!IsValidFrame(frame)) throw new ArgumentOutOfRangeException(nameof(frame));
        return new Rectangle(frame % Columns * CellSize, frame / Columns * CellSize, CellSize, CellSize);
    }
}
