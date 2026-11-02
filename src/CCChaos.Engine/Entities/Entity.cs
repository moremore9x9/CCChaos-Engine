using Microsoft.Xna.Framework;

namespace CCChaos.Engine.Entities;

/// <summary>Identidade estável e área no mundo; comportamento e recursos são compostos pelo jogo.</summary>
public sealed class Entity
{
    private Vector2 _position;
    internal EntityCollection? Owner { get; set; }

    public string Id { get; }
    public Vector2 Size { get; }
    /// <summary>Ativa enquanto registrada em uma coleção; remoção não destrói o estado da entidade.</summary>
    public bool IsActive => Owner is not null;
    /// <summary>Canto superior esquerdo em pixels; não aplica colisão ou regras de movimento implicitamente.</summary>
    public Vector2 Position
    {
        get => _position;
        set
        {
            if (!float.IsFinite(value.X) || !float.IsFinite(value.Y)) throw new ArgumentOutOfRangeException(nameof(value));
            _position = value;
        }
    }

    /// <summary>Size pertence à definição do tipo; não é alterado ao restaurar um snapshot de posição.</summary>
    public Entity(string id, Vector2 position, Vector2 size)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        if (!float.IsFinite(size.X) || !float.IsFinite(size.Y) || size.X <= 0 || size.Y <= 0)
            throw new ArgumentOutOfRangeException(nameof(size));
        Id = id;
        Size = size;
        Position = position;
    }

    /// <summary>Aloca somente quando solicitado, fora dos caminhos normais de update/draw.</summary>
    public EntityState CaptureState() => new(Id, Position.X, Position.Y);

    /// <summary>Exige a mesma identidade; não altera ativação, tamanho ou estado transitório do jogo.</summary>
    public void RestoreState(EntityState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (!string.Equals(Id, state.Id, StringComparison.Ordinal))
            throw new ArgumentException("O snapshot pertence a outra entidade.", nameof(state));
        Position = new Vector2(state.X, state.Y);
    }
}
