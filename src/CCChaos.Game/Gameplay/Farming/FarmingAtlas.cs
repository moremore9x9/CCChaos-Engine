using Microsoft.Xna.Framework;

namespace CCChaos.Game.Farming;

/// <summary>
/// Layout do atlas original de farming e ferramentas. O PNG tem 128x64 px, com 32 células
/// de 16x16 organizadas em 8 colunas e 4 linhas. Não depende de GraphicsDevice.
/// </summary>
internal static class FarmingAtlas
{
    public const int CellSize = 16;
    public const int Columns = 8;
    public const int Rows = 4;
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

    // Ferramentas de recurso no início da quarta linha.
    public const int AxeFrame = 24;
    public const int PickaxeFrame = 25;

    // Materiais obtidos de recursos; reaproveitam células reservadas da quarta linha.
    public const int WoodFrame = 26;
    public const int StoneFrame = 27;

    // Ícone da arma inicial; usa a primeira célula reservada depois dos materiais.
    public const int StarterSwordFrame = 28;
    public const int SlimeFrame = 29;

    // Fases visuais dos cultivos.
    public const int CropASeedlingFrame = 2;
    public const int CropAMatureFrame = 4;
    public const int CropBSeedlingFrame = 8;
    public const int CropBMatureFrame = 10;
    public const int CropBRegrowFrame = 11;

    public static bool IsValidFrame(int frame) => frame >= 0 && frame < FrameCount;

    /// <summary>
    /// Frames de cultivo autorados em <c>crops.json</c>. Todos compartilham o mesmo fundo de
    /// solo seco do frame <see cref="TilledDryFrame"/>; a camada derivada remove apenas esse fundo.
    /// </summary>
    public static bool IsCropFrame(int frame) => frame is
        CropASeedlingFrame or 3 or CropAMatureFrame or
        CropBSeedlingFrame or 9 or CropBMatureFrame or CropBRegrowFrame;

    /// <summary>
    /// Deriva uma camada de cultivo sem o solo seco embutido na arte original. Pixels idênticos
    /// ao frame de solo seco tornam-se transparentes; o solo úmido/seco continua sendo desenhado
    /// por baixo pela cena. A textura de origem não é alterada.
    /// </summary>
    public static Color[] CreatePlantLayer(Color[] source)
    {
        ArgumentNullException.ThrowIfNull(source);
        int expected = TextureWidth * TextureHeight;
        if (source.Length != expected)
        {
            throw new ArgumentException(
                $"A camada de cultivo exige {expected} pixels, mas recebeu {source.Length}.", nameof(source));
        }

        var layer = (Color[])source.Clone();
        int baseOffset = FrameOffset(TilledDryFrame);
        for (int frame = 0; frame < FrameCount; frame++)
        {
            if (!IsCropFrame(frame)) continue;
            int frameOffset = FrameOffset(frame);
            for (int row = 0; row < CellSize; row++)
            {
                int frameRow = frameOffset + row * TextureWidth;
                int baseRow = baseOffset + row * TextureWidth;
                for (int column = 0; column < CellSize; column++)
                {
                    if (source[frameRow + column] == source[baseRow + column])
                        layer[frameRow + column] = Color.Transparent;
                }
            }
        }

        return layer;
    }

    private static int FrameOffset(int frame) => GetCell(frame).Y * TextureWidth + GetCell(frame).X;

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
