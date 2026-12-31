using Microsoft.Xna.Framework;

namespace CCChaos.Game.Foraging;

/// <summary>
/// Mapeia árvores silvestres para o sprite de árvore já existente em FarmProps.png.
/// Cada variante ocupa 3x4 tiles (48x64 px) e os estágios 0..4 reutilizam o mesmo
/// recorte apenas escalando a ancoragem inferior central, sem criar nova arte.
/// </summary>
internal static class WildTreeAtlas
{
    public const string TextureAsset = "Sprites/Objects/FarmProps";
    public const int TextureWidth = 256;
    public const int TextureHeight = 128;
    public const int CellSize = 16;
    public const int FrameColumns = 3;
    public const int FrameRows = 4;
    public const int FrameWidth = FrameColumns * CellSize;
    public const int FrameHeight = FrameRows * CellSize;
    public const int VariantCount = 3;
    public const int MatureStage = 4;

    private static readonly float[] StageScales = [0.375f, 0.5f, 0.675f, 0.825f, 1f];

    public static int VariantIndex(string? speciesId) => speciesId switch
    {
        "sunwillow" => 0,
        "ironoak" => 1,
        "mistpine" => 2,
        _ => 0,
    };

    public static Rectangle GetSource(string? speciesId) => GetSourceByVariant(VariantIndex(speciesId));

    public static Rectangle GetSourceByVariant(int variant)
    {
        if ((uint)variant >= VariantCount)
            throw new ArgumentOutOfRangeException(nameof(variant));
        return new Rectangle(variant * FrameWidth, 0, FrameWidth, FrameHeight);
    }

    public static Rectangle GetDestination(int tileX, int tileY, int stage, int tileSize = CellSize)
    {
        if (tileSize <= 0) throw new ArgumentOutOfRangeException(nameof(tileSize));
        int clampedStage = Math.Clamp(stage, 0, MatureStage);
        float scale = StageScales[clampedStage];
        int width = Math.Max(8, (int)MathF.Round(FrameWidth * scale));
        int height = Math.Max(8, (int)MathF.Round(FrameHeight * scale));
        int centerX = tileX * tileSize + tileSize / 2;
        int bottom = GetFeetY(tileY, tileSize);
        return new Rectangle(centerX - width / 2, bottom - height, width, height);
    }

    /// <summary>Linha dos pés da árvore, usada pela ordenação por profundidade.</summary>
    public static int GetFeetY(int tileY, int tileSize = CellSize)
    {
        if (tileSize <= 0) throw new ArgumentOutOfRangeException(nameof(tileSize));
        return (tileY + 1) * tileSize;
    }

    /// <summary>Pivô de rotação/queda na base central do tronco.</summary>
    public static Vector2 GetBasePivot(int tileX, int tileY, int tileSize = CellSize)
    {
        if (tileSize <= 0) throw new ArgumentOutOfRangeException(nameof(tileSize));
        return new Vector2(tileX * tileSize + tileSize / 2f, GetFeetY(tileY, tileSize));
    }
}
