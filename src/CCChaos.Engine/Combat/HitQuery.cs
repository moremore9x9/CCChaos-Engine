namespace CCChaos.Engine.Combat;

/// <summary>
/// Deduplicação de alvos por golpe. O chamador resolve alvos em ordem estável e consulta
/// esta instância antes de aplicar dano; o conjunto é reiniciado ao começar outro golpe.
/// </summary>
public sealed class HitQuery
{
    private readonly HashSet<string> _hitIds = new(StringComparer.Ordinal);

    public int Count => _hitIds.Count;

    public void BeginAttack()
    {
        _hitIds.Clear();
    }

    /// <summary>Retorna true somente na primeira vez que o alvo participa deste golpe.</summary>
    public bool TryRegisterHit(string targetId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(targetId);
        return _hitIds.Add(targetId);
    }

    public bool HasHit(string targetId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(targetId);
        return _hitIds.Contains(targetId);
    }

    public void Reset()
    {
        _hitIds.Clear();
    }
}
