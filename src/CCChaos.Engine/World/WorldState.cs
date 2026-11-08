using Microsoft.Xna.Framework;

namespace CCChaos.Engine.World;

/// <summary>
/// DTO imutável que representa o estado persistente de um objeto colocado em tempo de execução.
/// Independente de recursos gráficos e seguro para persistência.
/// </summary>
public sealed record PlacedObjectState
{
    public required string Id { get; init; }
    public required string DefinitionId { get; init; }
    public required int TileX { get; init; }
    public required int TileY { get; init; }
}

/// <summary>
/// Estado persistente de uma área específica do mundo.
/// Sobrevive ao descarte de cenas e mantém os objetos colocados pelo jogador indexados por ID e posição.
/// </summary>
public sealed class AreaWorldState
{
    private readonly Dictionary<string, PlacedObjectState> _objectsById = new(StringComparer.Ordinal);
    private readonly Dictionary<Point, PlacedObjectState> _objectsByPosition = new();
    private int _nextSequence;

    public string AreaId { get; }

    public AreaWorldState(string areaId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(areaId);
        AreaId = areaId;
    }

    public int Count => _objectsById.Count;

    public IReadOnlyCollection<PlacedObjectState> GetAll() => _objectsById.Values;

    public bool TryGetAt(Point tilePosition, out PlacedObjectState? state) =>
        _objectsByPosition.TryGetValue(tilePosition, out state);

    public bool ContainsAt(Point tilePosition) => _objectsByPosition.ContainsKey(tilePosition);

    public bool TryAdd(string definitionId, Point tilePosition, out PlacedObjectState? created)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(definitionId);
        if (_objectsByPosition.ContainsKey(tilePosition))
        {
            created = null;
            return false;
        }

        string id = $"placed.{AreaId}.{tilePosition.X}.{tilePosition.Y}.{++_nextSequence}";
        created = new PlacedObjectState
        {
            Id = id,
            DefinitionId = definitionId,
            TileX = tilePosition.X,
            TileY = tilePosition.Y,
        };

        _objectsById.Add(id, created);
        _objectsByPosition.Add(tilePosition, created);
        return true;
    }

    public bool TryRemoveAt(Point tilePosition, out PlacedObjectState? removed)
    {
        if (_objectsByPosition.Remove(tilePosition, out removed))
        {
            _objectsById.Remove(removed.Id);
            return true;
        }

        removed = null;
        return false;
    }

    public void Restore(IEnumerable<PlacedObjectState> objects)
    {
        ArgumentNullException.ThrowIfNull(objects);
        _objectsById.Clear();
        _objectsByPosition.Clear();
        _nextSequence = 0;
        foreach (PlacedObjectState item in objects)
        {
            ArgumentNullException.ThrowIfNull(item);
            _objectsById[item.Id] = item;
            _objectsByPosition[new Point(item.TileX, item.TileY)] = item;

            int lastDot = item.Id.LastIndexOf('.');
            if (lastDot >= 0 && int.TryParse(item.Id.AsSpan(lastDot + 1), out int seq) && seq > _nextSequence)
            {
                _nextSequence = seq;
            }
        }
    }
}

/// <summary>
/// Gerenciador de estado persistente do mundo entre múltiplas áreas.
/// Mantém as modificações autoritativas fora das instâncias descartáveis de cenas.
/// </summary>
public sealed class WorldState
{
    private readonly Dictionary<string, AreaWorldState> _areas = new(StringComparer.Ordinal);

    public AreaWorldState GetOrCreate(string areaId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(areaId);
        if (!_areas.TryGetValue(areaId, out AreaWorldState? areaState))
        {
            areaState = new AreaWorldState(areaId);
            _areas.Add(areaId, areaState);
        }
        return areaState;
    }

    public bool TryGet(string areaId, out AreaWorldState? areaState) =>
        _areas.TryGetValue(areaId, out areaState);

    public IReadOnlyDictionary<string, AreaWorldState> Areas => _areas;

    public void Clear() => _areas.Clear();
}
