using Microsoft.Xna.Framework;

namespace CCChaos.Engine.Input;

/// <summary>
/// Mantém amostras atual/anterior por ação. Update deve ocorrer uma vez antes da lógica de cada update do jogo.
/// A fonte é emprestada; o estado pertence a esta instância e não é compartilhado globalmente.
/// </summary>
public sealed class ActionInput<TAction> where TAction : struct, Enum
{
    private readonly IInputSource<TAction> _source;
    private readonly TAction[] _actions = Enum.GetValues<TAction>();
    private readonly Dictionary<TAction, int> _indices = new();
    private readonly bool[] _current;
    private readonly bool[] _previous;
    private bool _suppressUntilAllReleased;

    public ActionInput(IInputSource<TAction> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        _source = source;
        _current = new bool[_actions.Length];
        _previous = new bool[_actions.Length];
        for (int index = 0; index < _actions.Length; index++)
        {
            if (!_indices.TryAdd(_actions[index], index))
            {
                throw new ArgumentException("O enum de ações não pode conter aliases.");
            }
        }
    }

    public void Update()
    {
        _source.Poll();
        bool anyHeld = false;
        for (int index = 0; index < _actions.Length; index++)
        {
            _previous[index] = _current[index];
            _current[index] = _source.IsDown(_actions[index]);
            anyHeld |= _current[index];
        }

        if (_suppressUntilAllReleased)
        {
            Array.Clear(_current);
            Array.Clear(_previous);
            if (!anyHeld) _suppressUntilAllReleased = false;
        }
    }

    /// <summary>Ignora bordas de todas as ações até que todas as fontes físicas sejam soltas.</summary>
    public void SuppressUntilAllReleased() => _suppressUntilAllReleased = true;

    public bool IsHeld(TAction action) => _current[GetIndex(action)];
    public bool WasHeld(TAction action) => _previous[GetIndex(action)];

    public bool IsPressed(TAction action)
    {
        int index = GetIndex(action);
        return _current[index] && !_previous[index];
    }

    public bool IsReleased(TAction action)
    {
        int index = GetIndex(action);
        return !_current[index] && _previous[index];
    }

    /// <summary>
    /// Produz direção com comprimento máximo 1; ações opostas se cancelam e a diagonal é normalizada.
    /// Velocidade e integração temporal pertencem ao jogo.
    /// </summary>
    public Vector2 GetMovement(TAction left, TAction right, TAction up, TAction down)
    {
        var direction = new Vector2((IsHeld(right) ? 1 : 0) - (IsHeld(left) ? 1 : 0),
            (IsHeld(down) ? 1 : 0) - (IsHeld(up) ? 1 : 0));
        if (direction.LengthSquared() > 1)
        {
            direction.Normalize();
        }

        return direction;
    }

    private int GetIndex(TAction action) => _indices.TryGetValue(action, out int index)
        ? index
        : throw new ArgumentOutOfRangeException(nameof(action), "Ação desconhecida.");
}
