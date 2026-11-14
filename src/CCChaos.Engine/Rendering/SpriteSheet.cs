using Microsoft.Xna.Framework;

namespace CCChaos.Engine.Rendering;

/// <summary>Geometria de um atlas regular; não possui nem carrega a textura.</summary>
public sealed class SpriteSheet
{
    public Point TextureSize { get; }
    public Point FrameSize { get; }
    public int Margin { get; }
    public int Spacing { get; }
    public int Columns { get; }
    public int Rows { get; }
    public int FrameCount { get; }

    /// <summary>Exige células completas, margem externa uniforme e espaçamento entre frames.</summary>
    public SpriteSheet(Point textureSize, Point frameSize, int margin = 0, int spacing = 0)
    {
        if (textureSize.X <= 0 || textureSize.Y <= 0) throw new ArgumentOutOfRangeException(nameof(textureSize));
        ValidateFrameGeometry(frameSize, margin, spacing);
        Columns = CountCells(textureSize.X, frameSize.X, margin, spacing);
        Rows = CountCells(textureSize.Y, frameSize.Y, margin, spacing);
        if ((long)Columns * Rows > int.MaxValue) throw new ArgumentOutOfRangeException(nameof(textureSize));
        TextureSize = textureSize;
        FrameSize = frameSize;
        Margin = margin;
        Spacing = spacing;
        FrameCount = Columns * Rows;
    }

    /// <summary>Valida quadro, margem e espaçamento sem exigir textura; reutilizável em validação headless.</summary>
    public static void ValidateFrameGeometry(Point frameSize, int margin, int spacing)
    {
        if (frameSize.X <= 0 || frameSize.Y <= 0) throw new ArgumentOutOfRangeException(nameof(frameSize));
        ArgumentOutOfRangeException.ThrowIfNegative(margin);
        ArgumentOutOfRangeException.ThrowIfNegative(spacing);
    }

    /// <summary>Índice em ordem de linhas, da esquerda para a direita e de cima para baixo.</summary>
    public Rectangle GetFrameRectangle(int frameIndex)
    {
        if ((uint)frameIndex >= (uint)FrameCount) throw new ArgumentOutOfRangeException(nameof(frameIndex));
        int x = (int)(Margin + (long)(frameIndex % Columns) * (FrameSize.X + (long)Spacing));
        int y = (int)(Margin + (long)(frameIndex / Columns) * (FrameSize.Y + (long)Spacing));
        return new Rectangle(x, y, FrameSize.X, FrameSize.Y);
    }

    private static int CountCells(int textureLength, int frameLength, int margin, int spacing)
    {
        long available = textureLength - 2L * margin;
        long stride = frameLength + (long)spacing;
        if (available < frameLength || (available + spacing) % stride != 0)
            throw new ArgumentException("A textura precisa conter células completas com as margens informadas.", nameof(textureLength));
        return (int)((available + spacing) / stride);
    }
}
