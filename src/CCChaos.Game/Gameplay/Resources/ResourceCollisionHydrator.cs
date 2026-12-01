using CCChaos.Engine.Collision;
using Microsoft.Xna.Framework;

namespace CCChaos.Game.Resources;

/// <summary>
/// Reidrata a colisão dos recursos na grade dinâmica da cena. Mantém apenas as células que o
/// próprio hidratador adicionou, remove exatamente uma contribuição por célula e nunca toca na
/// colisão estática do mapa ou nos blockers de props.
/// </summary>
internal sealed class ResourceCollisionHydrator
{
    private readonly DynamicObstacleGrid _grid;
    private readonly HashSet<Point> _blockedCells = new();

    private int _appliedVersion = -1;
    private string? _appliedAreaId;
    private IReadOnlySet<Point> _blockedView = null!;

    public ResourceCollisionHydrator(DynamicObstacleGrid grid)
    {
        ArgumentNullException.ThrowIfNull(grid);
        _grid = grid;
        _blockedView = _blockedCells;
    }

    /// <summary>Células atualmente mantidas por recursos; útil para testes e diagnóstico.</summary>
    public IReadOnlySet<Point> BlockedCells => _blockedView;

    /// <summary>Sincroniza a área ativa apenas quando a sessão ou a área muda.</summary>
    public void Apply(ResourceSession session, string areaId)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentException.ThrowIfNullOrWhiteSpace(areaId);
        if (_appliedVersion == session.Version && string.Equals(_appliedAreaId, areaId, StringComparison.Ordinal))
            return;

        var expected = new HashSet<Point>();
        foreach (ResourceState state in session.ForArea(areaId))
        {
            if (!state.Blocks) continue;
            foreach (ResourceCell cell in state.Instance.BlockingCells)
                expected.Add(new Point(cell.X, cell.Y));
        }

        foreach (Point cell in _blockedCells)
        {
            if (expected.Contains(cell)) continue;
            if (!_grid.RemoveObstacle(cell.X, cell.Y))
                throw new InvalidOperationException(
                    $"A célula ({cell.X}, {cell.Y}) perdeu o blocker dinâmico do recurso antes da remoção.");
        }
        foreach (Point cell in expected)
        {
            if (_blockedCells.Contains(cell)) continue;
            _grid.AddObstacle(cell.X, cell.Y);
        }

        _blockedCells.Clear();
        _blockedCells.UnionWith(expected);
        _blockedView = _blockedCells;
        _appliedVersion = session.Version;
        _appliedAreaId = areaId;
    }
}
