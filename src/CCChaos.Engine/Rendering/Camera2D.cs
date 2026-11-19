using Microsoft.Xna.Framework;

namespace CCChaos.Engine.Rendering;

/// <summary>
/// Position é o canto superior esquerdo da visão, em pixels do mundo.
/// A posição contínua é preservada; desenho e conversões usam o mesmo arredondamento.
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

    public Vector2 DrawPosition => new(
        MathF.Round(_position.X, MidpointRounding.AwayFromZero),
        MathF.Round(_position.Y, MidpointRounding.AwayFromZero));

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
            ClampAxis(_position.X, worldSize.X, visible.X),
            ClampAxis(_position.Y, worldSize.Y, visible.Y));
    }

    public Matrix GetViewMatrix()
    {
        Vector2 drawPosition = DrawPosition;
        return Matrix.CreateTranslation(-drawPosition.X, -drawPosition.Y, 0) * Matrix.CreateScale(_zoom);
    }

    public Vector2 WorldToInternal(Vector2 worldPosition) => (worldPosition - DrawPosition) * _zoom;

    public Vector2 InternalToWorld(Vector2 internalPosition) => internalPosition / _zoom + DrawPosition;

    private static float ClampAxis(float position, float worldSize, float visibleSize)
    {
        if (worldSize <= visibleSize) return (worldSize - visibleSize) * 0.5f;
        return Math.Clamp(position, 0, worldSize - visibleSize);
    }
}
