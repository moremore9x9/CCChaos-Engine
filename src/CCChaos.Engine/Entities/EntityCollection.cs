using System.Diagnostics.CodeAnalysis;

namespace CCChaos.Engine.Entities;

/// <summary>
/// Possui o registro ativo, com IDs únicos e ordem de inserção. Não possui recursos gráficos das entidades.
/// O chamador controla as fronteiras de criação/remoção e a ordem dos callbacks do jogo, em um thread.
/// </summary>
public sealed class EntityCollection
{
    private readonly List<Entity> _entities = [];
    private readonly Dictionary<string, Entity> _byId = new(StringComparer.Ordinal);

    public IReadOnlyList<Entity> Items { get; }
    public int Count => _entities.Count;

    public EntityCollection() => Items = _entities.AsReadOnly();

    /// <summary>Transfere o registro somente se aceita; uma instância não pode estar ativa em duas coleções.</summary>
    public void Add(Entity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        if (entity.IsActive) throw new InvalidOperationException("A entidade já está registrada.");
        if (!_byId.TryAdd(entity.Id, entity)) throw new ArgumentException("ID de entidade repetido.", nameof(entity));
        try
        {
            _entities.Add(entity);
        }
        catch
        {
            _byId.Remove(entity.Id);
            throw;
        }
        entity.Owner = this;
    }

    public bool TryGet(string id, [NotNullWhen(true)] out Entity? entity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        return _byId.TryGetValue(id, out entity);
    }

    public bool Remove(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        if (!_byId.Remove(id, out Entity? entity)) return false;
        _entities.Remove(entity);
        entity.Owner = null;
        return true;
    }

    /// <summary>Desativa e libera referências; não descarta assets emprestados nem apaga snapshots do chamador.</summary>
    public void Clear()
    {
        for (int i = 0; i < _entities.Count; i++) _entities[i].Owner = null;
        _entities.Clear();
        _byId.Clear();
    }
}
