using System.Text.Json;
using Microsoft.Xna.Framework;

namespace CCChaos.Engine.Maps;

/// <summary>Ponto ou retângulo de dados do Tiled; sua interpretação pertence ao jogo.</summary>
public sealed class MapObject
{
    public int Id { get; }
    public string Name { get; }
    public string Type { get; }
    public Vector2 Position { get; }
    public Vector2 Size { get; }
    public bool IsPoint { get; }
    public bool Visible { get; }
    public IReadOnlyDictionary<string, JsonElement> Properties { get; }

    internal MapObject(int id, string name, string type, Vector2 position, Vector2 size, bool isPoint,
        bool visible, IReadOnlyDictionary<string, JsonElement> properties)
    {
        Id = id;
        Name = name;
        Type = type;
        Position = position;
        Size = size;
        IsPoint = isPoint;
        Visible = visible;
        Properties = properties;
    }

    /// <summary>Interseção com área positiva; pontos e o mero contato de bordas não disparam gatilhos.</summary>
    public bool Intersects(Vector2 position, Vector2 size)
    {
        if (!float.IsFinite(position.X) || !float.IsFinite(position.Y)) throw new ArgumentOutOfRangeException(nameof(position));
        if (!float.IsFinite(size.X) || !float.IsFinite(size.Y) || size.X <= 0 || size.Y <= 0)
            throw new ArgumentOutOfRangeException(nameof(size));
        return !IsPoint
            && position.X < (double)Position.X + Size.X && (double)position.X + size.X > Position.X
            && position.Y < (double)Position.Y + Size.Y && (double)position.Y + size.Y > Position.Y;
    }
}
