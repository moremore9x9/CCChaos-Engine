using Microsoft.Xna.Framework;

namespace CCChaos.Engine.Rendering;

/// <summary>
/// Position é o canto superior esquerdo da visão, em pixels do mundo.
/// A posição contínua é preservada; desenho e conversões usam o mesmo arredondamento.
/// </summary>
public sealed class Camera2D
{
    private Vector2 _position;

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

    public Vector2 DrawPosition => new(
        MathF.Round(_position.X, MidpointRounding.AwayFromZero),
        MathF.Round(_position.Y, MidpointRounding.AwayFromZero));

    public Matrix GetViewMatrix()
    {
        Vector2 drawPosition = DrawPosition;
        return Matrix.CreateTranslation(-drawPosition.X, -drawPosition.Y, 0);
    }

    public Vector2 WorldToInternal(Vector2 worldPosition) => worldPosition - DrawPosition;

    public Vector2 InternalToWorld(Vector2 internalPosition) => internalPosition + DrawPosition;
}
