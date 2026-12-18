using Microsoft.Xna.Framework;

namespace CCChaos.Engine.Rendering;

/// <summary>
/// Position é o canto superior esquerdo da visão, em pixels do mundo.
/// A posição contínua é preservada; o ponto de origem desenhado é alinhado ao pixel interno
/// depois do zoom, e desenho/conversões usam exatamente a mesma origem.
/// Zoom amplia somente o mundo: a área visível é a viewport interna dividida por ele.
/// </summary>
public sealed class Camera2D
{
    private Vector2 _position;
    private float _zoom = 1f;

    public Vector2 Position
    {
        get => _position;
        set
        {
            if (!float.IsFinite(value.X) || !float.IsFinite(value.Y))
            {
                throw new ArgumentOutOfRangeException(nameof(value), "A posição da câmera deve ser finita.");
            }

            _position = value;
        }
    }

    /// <summary>Fator uniforme do mundo; 1 equivale a 100% e não altera a área visível.</summary>
    public float Zoom
    {
        get => _zoom;
        set
        {
            if (!float.IsFinite(value) || value <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "O zoom da câmera deve ser finito e positivo.");
            }

            _zoom = value;
        }
    }

    private Vector2 DrawOriginPixels => new(
        SnapInternal(_position.X * _zoom),
        SnapInternal(_position.Y * _zoom));

    /// <summary>Origem mundial correspondente a um pixel inteiro da viewport após o zoom.</summary>
    public Vector2 DrawPosition => DrawOriginPixels / _zoom;

    /// <summary>Tamanho da região do mundo coberta pela viewport interna no zoom atual.</summary>
    public Vector2 GetVisibleWorldSize(Point internalSize)
    {
        if (internalSize.X <= 0 || internalSize.Y <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(internalSize), "A viewport interna deve ser positiva.");
        }

        return new Vector2(internalSize.X / _zoom, internalSize.Y / _zoom);
    }

    /// <summary>
    /// Retângulo conservador em pixels do mundo que cobre a área efetivamente visível.
    /// Bordas fracionárias são expandidas para fora, de modo que um sprite parcialmente
    /// visível nunca seja descartado pelo culling de itens de desenho.
    /// </summary>
    public Rectangle GetVisibleWorldBounds(Point internalSize)
    {
        Vector2 visible = GetVisibleWorldSize(internalSize);
        Vector2 origin = DrawPosition;
        int left = (int)origin.X;
        int top = (int)origin.Y;
        int right = (int)MathF.Ceiling(origin.X + visible.X);
        int bottom = (int)MathF.Ceiling(origin.Y + visible.Y);
        return new Rectangle(left, top, right - left, bottom - top);
    }

    /// <summary>
    /// Ajusta a posição aos limites do mundo. Mapas menores que a área visível são centralizados;
    /// mapas maiores impedem a exposição das bordas quando o clamp é possível.
    /// </summary>
    public void ClampToWorld(Vector2 worldSize, Point internalSize)
    {
        if (!float.IsFinite(worldSize.X) || !float.IsFinite(worldSize.Y)
            || worldSize.X < 0 || worldSize.Y < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(worldSize), "O tamanho do mundo deve ser finito e não negativo.");
        }

        Vector2 visible = GetVisibleWorldSize(internalSize);
        _position = new Vector2(
            ClampAxis(_position.X, worldSize.X, visible.X, _zoom),
            ClampAxis(_position.Y, worldSize.Y, visible.Y, _zoom));
    }

    public Matrix GetViewMatrix()
    {
        Vector2 originPixels = DrawOriginPixels;
        return Matrix.CreateScale(_zoom) * Matrix.CreateTranslation(-originPixels.X, -originPixels.Y, 0);
    }

    /// <summary>
    /// Matriz do mundo para o raster de apresentação: preserva a origem alinhada da câmera e
    /// compõe a escala física do destino depois do zoom.
    /// </summary>
    public Matrix GetRasterViewMatrix(Vector2 pixelScale)
    {
        if (!float.IsFinite(pixelScale.X) || !float.IsFinite(pixelScale.Y)
            || pixelScale.X <= 0f || pixelScale.Y <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(pixelScale),
                "A escala de rasterização deve ser finita e positiva.");
        }

        return GetViewMatrix() * Matrix.CreateScale(pixelScale.X, pixelScale.Y, 1f);
    }

    public Vector2 WorldToInternal(Vector2 worldPosition) => worldPosition * _zoom - DrawOriginPixels;

    public Vector2 InternalToWorld(Vector2 internalPosition) =>
        (internalPosition + DrawOriginPixels) / _zoom;

    /// <summary>
    /// Devolve a posição mundial cuja projeção cai exatamente em um pixel interno inteiro.
    /// É usada por sprites móveis para quantizar somente depois da câmera, sem alterar a
    /// posição autoritativa de física/colisão nem introduzir uma segunda transformação.
    /// </summary>
    public Vector2 SnapWorldPosition(Vector2 worldPosition)
    {
        if (!float.IsFinite(worldPosition.X) || !float.IsFinite(worldPosition.Y))
            throw new ArgumentOutOfRangeException(nameof(worldPosition), "A posição mundial deve ser finita.");

        Vector2 projected = WorldToInternal(worldPosition);
        return InternalToWorld(new Vector2(SnapInternal(projected.X), SnapInternal(projected.Y)));
    }

    private static float ClampAxis(float position, float worldSize, float visibleSize, float zoom)
    {
        if (worldSize <= visibleSize) return (worldSize - visibleSize) * 0.5f;
        float maximum = worldSize - visibleSize;
        float clamped = Math.Clamp(position, 0, maximum);
        if (SnapInternal(clamped * zoom) / zoom > maximum)
            return MathF.Floor(maximum * zoom) / zoom;
        return clamped;
    }

    private static float SnapInternal(float position) =>
        MathF.Round(position, MidpointRounding.AwayFromZero);
}
