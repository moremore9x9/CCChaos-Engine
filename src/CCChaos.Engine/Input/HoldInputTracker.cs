namespace CCChaos.Engine.Input;

/// <summary>Duração contínua e bordas de uma ação desde o último Update.</summary>
public readonly record struct HoldInputSample(TimeSpan Held, bool Pressed, bool Released, bool IsHeld);

/// <summary>
/// Rastreia há quanto tempo cada ação lógica permanece pressionada. O tempo é acumulado em
/// ticks a partir do elapsed, sem relógio global, e pode alimentar ações contínuas como segurar
/// um botão de pesca ou carregar uma ferramenta.
/// </summary>
public sealed class HoldInputTracker<TAction> where TAction : struct, Enum
{
    private readonly TAction[] _actions = Enum.GetValues<TAction>();
    private readonly Dictionary<TAction, int> _indices = new();
    private readonly TimeSpan[] _held;
    private readonly bool[] _wasHeld;

    public HoldInputTracker()
    {
        _held = new TimeSpan[_actions.Length];
        _wasHeld = new bool[_actions.Length];
        for (int index = 0; index < _actions.Length; index++)
        {
            if (!_indices.TryAdd(_actions[index], index))
                throw new ArgumentException("O enum de ações não pode conter aliases.");
        }
    }

    public void Update(TimeSpan elapsed, ActionInput<TAction> input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (elapsed < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(elapsed), "O tempo decorrido não pode ser negativo.");
        for (int index = 0; index < _actions.Length; index++)
        {
            TAction action = _actions[index];
            bool held = input.IsHeld(action);
            _wasHeld[index] = _held[index] > TimeSpan.Zero;
            _held[index] = held ? _held[index] + elapsed : TimeSpan.Zero;
        }
    }

    /// <summary>Atualiza explicitamente uma única ação, útil para consumidores com um só botão.</summary>
    public TimeSpan Update(TAction action, TimeSpan elapsed, bool held)
    {
        if (elapsed < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(elapsed), "O tempo decorrido não pode ser negativo.");
        int index = Index(action);
        _wasHeld[index] = _held[index] > TimeSpan.Zero;
        _held[index] = held ? _held[index] + elapsed : TimeSpan.Zero;
        return _held[index];
    }

    public TimeSpan HeldDuration(TAction action) => _held[Index(action)];
    public bool IsHeld(TAction action) => _held[Index(action)] > TimeSpan.Zero;
    public bool IsHeldFor(TAction action, TimeSpan minimum) =>
        minimum < TimeSpan.Zero ? throw new ArgumentOutOfRangeException(nameof(minimum))
            : _held[Index(action)] >= minimum;

    /// <summary>
    /// Devolve duração e bordas calculadas contra o estado do Update anterior. Pressed aparece
    /// no primeiro update com duração positiva e Released no primeiro update sem pressão após
    /// um período segurado; updates com elapsed zero não seguram a ação.
    /// </summary>
    public HoldInputSample Sample(TAction action)
    {
        int index = Index(action);
        bool held = _held[index] > TimeSpan.Zero;
        bool pressed = held && !_wasHeld[index];
        bool released = !held && _wasHeld[index];
        return new HoldInputSample(_held[index], pressed, released, held);
    }

    public void Reset(TAction action)
    {
        int index = Index(action);
        _wasHeld[index] = false;
        _held[index] = TimeSpan.Zero;
    }

    public void Reset()
    {
        Array.Clear(_held);
        Array.Clear(_wasHeld);
    }

    private int Index(TAction action) => _indices.TryGetValue(action, out int index)
        ? index
        : throw new ArgumentOutOfRangeException(nameof(action), "Ação desconhecida.");
}
