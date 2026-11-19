namespace CCChaos.Engine.Simulation;

/// <summary>Resultado limitado de um despacho de eventos devidos.</summary>
public readonly record struct SimulationDispatchResult(int DispatchedCount, bool HasMoreDueEvents);

/// <summary>
/// Fila runtime one-shot ordenada por tempo devido e sequência de registro.
/// Eventos cobrem o intervalo (tempo anterior, tempo atual], sem persistir callbacks.
/// O processamento é limitado por chamada e a fila rejeita excesso de eventos pendentes.
/// </summary>
public sealed class SimulationScheduler
{
    public const int MaximumCallbacksPerProcess = 256;
    public const int MaximumPendingEvents = 4096;

    private readonly PriorityQueue<ScheduledEvent, EventPriority> _events = new();
    private long _nextSequence;
    private bool _processing;

    public long CurrentTimeTicks { get; private set; }
    public int PendingCount => _events.Count;

    public SimulationScheduler(long initialTimeTicks = 0)
    {
        if (initialTimeTicks < 0)
            throw new ArgumentOutOfRangeException(nameof(initialTimeTicks), "O tempo inicial não pode ser negativo.");
        CurrentTimeTicks = initialTimeTicks;
    }

    /// <summary>
    /// Agenda um callback futuro; o callback recebe o tick devido, não o tick atual do despacho.
    /// O evento só é removido quando vence e a capacidade pendente é limitada.
    /// </summary>
    public void Schedule(long dueTimeTicks, Action<long> callback)
    {
        ArgumentNullException.ThrowIfNull(callback);
        if (dueTimeTicks <= CurrentTimeTicks)
            throw new ArgumentOutOfRangeException(nameof(dueTimeTicks), "O evento deve vencer depois do tempo atual.");
        if (_events.Count >= MaximumPendingEvents)
            throw new InvalidOperationException("A capacidade da fila de eventos temporais foi atingida.");
        if (_nextSequence == long.MaxValue)
            throw new InvalidOperationException("A sequência de eventos temporais excedeu o limite.");

        long sequence = _nextSequence++;
        var scheduled = new ScheduledEvent(dueTimeTicks, callback);
        _events.Enqueue(scheduled, new EventPriority(dueTimeTicks, sequence));
    }

    /// <summary>
    /// Descarta eventos vencidos sem executar callbacks e avança o cursor. Eventos futuros permanecem
    /// na fila, permitindo atravessar um período pulado (como dormir) sem disparar efeitos atrasados.
    /// </summary>
    public int DiscardDue(long currentTimeTicks)
    {
        if (currentTimeTicks < 0)
            throw new ArgumentOutOfRangeException(nameof(currentTimeTicks), "O tempo atual não pode ser negativo.");
        if (currentTimeTicks < CurrentTimeTicks)
            throw new ArgumentOutOfRangeException(nameof(currentTimeTicks), "O tempo do scheduler não pode retroceder.");
        if (_processing)
            throw new InvalidOperationException("O scheduler não aceita descarte reentrante.");

        CurrentTimeTicks = currentTimeTicks;
        int discarded = 0;
        while (_events.TryPeek(out _, out EventPriority priority)
            && priority.DueTimeTicks <= currentTimeTicks)
        {
            _events.Dequeue();
            discarded++;
        }
        return discarded;
    }

    /// <summary>
    /// Avança o cursor do scheduler e dispara eventos vencidos. No máximo
    /// <see cref="MaximumCallbacksPerProcess"/> callbacks são executados por chamada; o restante permanece pendente.
    /// O callback é removido antes da execução. Exceções propagam; eventos seguintes continuam na fila.
    /// </summary>
    public SimulationDispatchResult ProcessDue(long currentTimeTicks)
    {
        if (currentTimeTicks < 0)
            throw new ArgumentOutOfRangeException(nameof(currentTimeTicks), "O tempo atual não pode ser negativo.");
        if (currentTimeTicks < CurrentTimeTicks)
            throw new ArgumentOutOfRangeException(nameof(currentTimeTicks), "O tempo do scheduler não pode retroceder.");
        if (_processing)
            throw new InvalidOperationException("O scheduler não aceita processamento reentrante.");

        CurrentTimeTicks = currentTimeTicks;
        int dispatched = 0;
        _processing = true;
        try
        {
            while (dispatched < MaximumCallbacksPerProcess
                && _events.TryPeek(out _, out EventPriority priority)
                && priority.DueTimeTicks <= currentTimeTicks)
            {
                ScheduledEvent scheduled = _events.Dequeue();
                dispatched++;
                scheduled.Callback(scheduled.DueTimeTicks);
            }
        }
        finally
        {
            _processing = false;
        }

        bool hasMoreDue = _events.TryPeek(out _, out EventPriority next)
            && next.DueTimeTicks <= currentTimeTicks;
        return new SimulationDispatchResult(dispatched, hasMoreDue);
    }

    private readonly record struct ScheduledEvent(long DueTimeTicks, Action<long> Callback);

    private readonly record struct EventPriority(long DueTimeTicks, long Sequence) : IComparable<EventPriority>
    {
        public int CompareTo(EventPriority other)
        {
            int timeComparison = DueTimeTicks.CompareTo(other.DueTimeTicks);
            return timeComparison != 0 ? timeComparison : Sequence.CompareTo(other.Sequence);
        }
    }
}
