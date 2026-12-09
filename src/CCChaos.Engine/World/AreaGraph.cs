namespace CCChaos.Engine.World;

/// <summary>
/// Área registrável sem quantidade fixa. O chamador fornece IDs e pontos de entrada estáveis.
/// </summary>
public sealed record AreaNode(string Id, IReadOnlyList<string> EntryPoints)
{
    public AreaNode(string id, params string[] entryPoints) : this(id, (IReadOnlyList<string>)entryPoints)
    {
    }
}

/// <summary>Ligação nomeada entre duas áreas, resolvida por ID de portal/gatilho.</summary>
public sealed record AreaLink(string PortalId, string TargetAreaId, string TargetEntryPoint);

public readonly record struct AreaDestination(string AreaId, string EntryPoint);

/// <summary>
/// Catálogo genérico de áreas e navegação por portais. Não conhece mapas, texturas ou regras
/// de agricultura; valida IDs, destinos e alcançabilidade antes de expor uma transição.
/// </summary>
public sealed class AreaGraph
{
    private readonly Dictionary<string, AreaNode> _nodes = new(StringComparer.Ordinal);
    private readonly Dictionary<(string AreaId, string PortalId), AreaLink> _links = new();

    public IReadOnlyDictionary<string, AreaNode> Areas => _nodes;

    public void Register(AreaNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentException.ThrowIfNullOrWhiteSpace(node.Id);
        if (node.EntryPoints is null || node.EntryPoints.Count == 0)
            throw new ArgumentException("Uma área precisa de ao menos um ponto de entrada.", nameof(node));
        var entries = new HashSet<string>(StringComparer.Ordinal);
        foreach (string entry in node.EntryPoints)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(entry);
            if (!entries.Add(entry))
                throw new ArgumentException($"A área '{node.Id}' repete o ponto de entrada '{entry}'.", nameof(node));
        }
        if (!_nodes.TryAdd(node.Id, node with { EntryPoints = entries.ToArray() }))
            throw new ArgumentException($"A área '{node.Id}' já está registrada.", nameof(node));
    }

    public bool TryGet(string areaId, out AreaNode? node) => _nodes.TryGetValue(areaId, out node);

    /// <summary>Conecta um portal de uma área existente a um destino existente.</summary>
    public void Connect(string areaId, AreaLink link)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(areaId);
        ArgumentNullException.ThrowIfNull(link);
        if (!_nodes.TryGetValue(areaId, out AreaNode? node))
            throw new ArgumentException($"A área de origem '{areaId}' não está registrada.", nameof(areaId));
        if (string.IsNullOrWhiteSpace(link.PortalId))
            throw new ArgumentException("O portal precisa de um ID.", nameof(link));
        if (!_nodes.TryGetValue(link.TargetAreaId, out AreaNode? target))
            throw new ArgumentException($"A área de destino '{link.TargetAreaId}' não está registrada.", nameof(link));
        if (!target.EntryPoints.Contains(link.TargetEntryPoint, StringComparer.Ordinal))
            throw new ArgumentException($"A área '{target.Id}' não possui o ponto de entrada '{link.TargetEntryPoint}'.", nameof(link));
        if (!_links.TryAdd((node.Id, link.PortalId), link))
            throw new ArgumentException($"O portal '{link.PortalId}' já existe na área '{node.Id}'.", nameof(link));
    }

    public bool TryResolve(string areaId, string portalId, out AreaDestination destination)
    {
        if (_links.TryGetValue((areaId, portalId), out AreaLink? link))
        {
            destination = new AreaDestination(link.TargetAreaId, link.TargetEntryPoint);
            return true;
        }
        destination = default;
        return false;
    }

    public AreaDestination Resolve(string areaId, string portalId) =>
        TryResolve(areaId, portalId, out AreaDestination destination)
            ? destination
            : throw new KeyNotFoundException($"A área '{areaId}' não possui o portal '{portalId}'.");

    /// <summary>Garante que todas as áreas são alcançáveis a partir da entrada inicial.</summary>
    public void ValidateReachable(string initialAreaId, string initialEntryPoint)
    {
        if (!_nodes.TryGetValue(initialAreaId, out AreaNode? initial))
            throw new InvalidDataException($"A área inicial '{initialAreaId}' não está registrada.");
        if (!initial.EntryPoints.Contains(initialEntryPoint, StringComparer.Ordinal))
            throw new InvalidDataException($"A área inicial não possui o ponto '{initialEntryPoint}'.");

        var visited = new HashSet<string>(StringComparer.Ordinal) { initialAreaId };
        var queue = new Queue<string>();
        queue.Enqueue(initialAreaId);
        while (queue.Count > 0)
        {
            string current = queue.Dequeue();
            foreach (((string areaId, _), AreaLink link) in _links)
            {
                if (!string.Equals(areaId, current, StringComparison.Ordinal)) continue;
                if (visited.Add(link.TargetAreaId)) queue.Enqueue(link.TargetAreaId);
            }
        }

        string[] unreachable = _nodes.Keys.Where(id => !visited.Contains(id)).OrderBy(id => id, StringComparer.Ordinal).ToArray();
        if (unreachable.Length > 0)
            throw new InvalidDataException($"Áreas inalcançáveis a partir de '{initialAreaId}': {string.Join(", ", unreachable)}.");
    }
}
