using Microsoft.Xna.Framework;

namespace CCChaos.Game.Farming.FruitTrees;

/// <summary>
/// Layout do atlas provisório de árvores. Cada espécie é uma linha de 32x48 e cada coluna
/// representa um dos quatro estágios já definidos por <see cref="FruitTreeState.Stage"/>.
/// </summary>
internal static class FruitTreeAtlas
{
    public const int FrameWidth = 32;
    public const int FrameHeight = 48;
    public const int Stages = 4;
    public const int SpeciesCount = 8;
    public const int TextureWidth = Stages * FrameWidth;
    public const int TextureHeight = SpeciesCount * FrameHeight;

    private static readonly string[] SpeciesIds =
    [
        "apricot", "cherry", "banana", "mango", "orange", "peach", "apple", "pomegranate",
    ];

    public static bool TryGetRow(string? speciesId, out int row)
    {
        for (int index = 0; index < SpeciesIds.Length; index++)
        {
            if (!string.Equals(SpeciesIds[index], speciesId, StringComparison.Ordinal)) continue;
            row = index;
            return true;
        }
        row = -1;
        return false;
    }

    public static Rectangle GetFrame(string speciesId, int stage)
    {
        if (!TryGetRow(speciesId, out int row))
            throw new ArgumentOutOfRangeException(nameof(speciesId), speciesId, "Espécie de árvore sem sprite.");
        if (stage is < 0 or >= Stages)
            throw new ArgumentOutOfRangeException(nameof(stage), stage, "O estágio deve estar entre 0 e 3.");
        return new Rectangle(stage * FrameWidth, row * FrameHeight, FrameWidth, FrameHeight);
    }
}
