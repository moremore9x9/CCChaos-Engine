namespace CCChaos.Engine.Simulation;

/// <summary>
/// Pausa cooperativa por domínio. Cada consumidor liga/desliga seu próprio motivo sem apagar
/// os motivos alheios; a simulação só deve avançar quando <see cref="IsPaused"/> for falso.
/// </summary>
public sealed class SimulationPauseController<TDomain> where TDomain : struct, Enum
{
    private readonly TDomain[] _domains = Enum.GetValues<TDomain>();
    private readonly Dictionary<TDomain, int> _indices = new();
    private readonly bool[] _paused;

    public SimulationPauseController()
    {
        _paused = new bool[_domains.Length];
        for (int index = 0; index < _domains.Length; index++)
        {
            if (!_indices.TryAdd(_domains[index], index))
                throw new ArgumentException("O enum de domínios não pode conter aliases.");
        }
    }

    public bool IsPaused
    {
        get
        {
            for (int index = 0; index < _paused.Length; index++)
                if (_paused[index]) return true;
            return false;
        }
    }

    public void SetPaused(TDomain domain, bool paused) => _paused[Index(domain)] = paused;

    public bool IsPausedFor(TDomain domain) => _paused[Index(domain)];

    public void Clear() => Array.Clear(_paused);

    public IReadOnlyList<TDomain> ActiveDomains
    {
        get
        {
            var active = new List<TDomain>();
            for (int index = 0; index < _paused.Length; index++)
                if (_paused[index]) active.Add(_domains[index]);
            return active;
        }
    }

    private int Index(TDomain domain) => _indices.TryGetValue(domain, out int index)
        ? index
        : throw new ArgumentOutOfRangeException(nameof(domain), "Domínio desconhecido.");
}
