using Microsoft.Xna.Framework;

namespace CCChaos.Engine.Rendering;

/// <summary>
/// Alinha a geometria lógica da UI ao raster interno do render target. A escala da interface
/// continua sendo a única transformação geométrica; este tipo apenas arredonda as bordas
/// desenhadas para pixels internos inteiros, evitando linhas de 1 px que desaparecem e
/// amostragem irregular de ícones em escalas fracionárias. A escala 1 preserva as coordenadas
/// históricas sem arredondamento adicional.
/// </summary>
public static class UiRasterSnap
{
    /// <summary>Arredonda uma posição lógica para o pixel interno mais próximo e a devolve lógica.</summary>
    public static Vector2 SnapPosition(Vector2 logicalPosition, float scale)
    {
        ValidateScale(scale);
        if (scale == 1f)
        {
            return logicalPosition;
        }

        return new Vector2(
            MathF.Round(logicalPosition.X * scale, MidpointRounding.AwayFromZero) / scale,
            MathF.Round(logicalPosition.Y * scale, MidpointRounding.AwayFromZero) / scale);
    }

    /// <summary>
    /// Arredonda um tamanho lógico para pixels internos inteiros. Tamanhos positivos nunca
    /// desaparecem: o mínimo é 1 pixel interno. Tamanhos nulos ou negativos permanecem nulos.
    /// </summary>
    public static Vector2 SnapSize(Vector2 logicalSize, float scale)
    {
        ValidateScale(scale);
        if (logicalSize.X <= 0f || logicalSize.Y <= 0f)
        {
            return Vector2.Zero;
        }

        if (scale == 1f)
        {
            return logicalSize;
        }

        return new Vector2(
            Math.Max(1f, MathF.Round(logicalSize.X * scale, MidpointRounding.AwayFromZero)),
            Math.Max(1f, MathF.Round(logicalSize.Y * scale, MidpointRounding.AwayFromZero)));
    }

    /// <summary>
    /// Calcula a escala de desenho lógica de um sprite para que ocupe o tamanho snapped em
    /// pixels internos. A escala da UI já é aplicada pela transformação do passe; esta escala
    /// desconta o próprio fator para não duplicá-lo.
    /// </summary>
    public static Vector2 SnapDrawScale(Vector2 sourceSize, float scale)
    {
        ValidateScale(scale);
        if (sourceSize.X <= 0f || sourceSize.Y <= 0f)
        {
            return Vector2.Zero;
        }

        Vector2 target = SnapSize(sourceSize, scale);
        return new Vector2(
            target.X / (sourceSize.X * scale),
            target.Y / (sourceSize.Y * scale));
    }

    /// <summary>
    /// Converte um retângulo lógico em bordas internas inteiras. Bordas opostas são arredondadas
    /// independentemente, então retângulos vizinhos que compartilham uma coordenada continuam
    /// encostados, sem sobreposição ou fresta.
    /// </summary>
    public static UiRasterRect Snap(Rectangle logicalBounds, float scale)
    {
        ValidateScale(scale);
        if (logicalBounds.Width <= 0 || logicalBounds.Height <= 0)
        {
            return default;
        }

        if (scale == 1f)
        {
            return new UiRasterRect(logicalBounds.X, logicalBounds.Y, logicalBounds.Width, logicalBounds.Height);
        }

        int left = SnapEdge(logicalBounds.Left, scale);
        int top = SnapEdge(logicalBounds.Top, scale);
        int right = SnapEdge(logicalBounds.Right, scale);
        int bottom = SnapEdge(logicalBounds.Bottom, scale);
        return new UiRasterRect(left, top, Math.Max(1, right - left), Math.Max(1, bottom - top));
    }

    private static int SnapEdge(int logicalEdge, float scale) =>
        (int)MathF.Round(logicalEdge * scale, MidpointRounding.AwayFromZero);

    private static void ValidateScale(float scale)
    {
        if (!float.IsFinite(scale) || scale <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(scale), "A escala da UI deve ser finita e positiva.");
        }
    }
}

/// <summary>
/// Retângulo alinhado ao raster interno. As coordenadas são pixels inteiros do render target;
/// a conversão de volta para lógica usa a mesma escala do desenho.
/// </summary>
public readonly record struct UiRasterRect(int Left, int Top, int Width, int Height)
{
    public Vector2 LogicalPosition(float scale) => new(Left / scale, Top / scale);

    public Vector2 LogicalSize(float scale) => new(Width / scale, Height / scale);
}
