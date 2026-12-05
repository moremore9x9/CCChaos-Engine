using Microsoft.Xna.Framework.Input;

namespace CCChaos.Engine.Input;

/// <summary>
/// Mapeia uma ou mais teclas para cada ação. Copia os bindings recebidos para preservar a amostra.
/// O host pode desabilitar a captura quando perder foco; ações sem binding permanecem soltas.
/// </summary>
public sealed class KeyboardInputSource<TAction> : IInputSource<TAction> where TAction : struct, Enum
{
    private readonly Dictionary<TAction, Keys[]> _bindings = new();
    private KeyboardState _state;
    private readonly Func<KeyboardState> _readState;

    public bool Enabled { get; set; } = true;

    public KeyboardInputSource(IReadOnlyDictionary<TAction, Keys[]> bindings)
        : this(bindings, static () => Keyboard.GetState())
    {
    }

    public KeyboardInputSource(IReadOnlyDictionary<TAction, Keys[]> bindings, Func<KeyboardState> readState)
    {
        ArgumentNullException.ThrowIfNull(readState);
        _readState = readState;
        ValidateBindings(bindings);
        foreach ((TAction action, Keys[] keys) in bindings)
        {
            _bindings.Add(action, (Keys[])keys.Clone());
        }
    }

    public static void ValidateBindings(IReadOnlyDictionary<TAction, Keys[]> bindings)
    {
        ArgumentNullException.ThrowIfNull(bindings);
        foreach ((TAction action, Keys[] keys) in bindings)
        {
            if (!Enum.IsDefined(action) || keys is null || keys.Length == 0)
            {
                throw new ArgumentException("Cada binding deve ter uma ação válida e ao menos uma tecla.", nameof(bindings));
            }

            foreach (Keys key in keys)
            {
                if (key == Keys.None || !Enum.IsDefined(key))
                {
                    throw new ArgumentException("O binding contém uma tecla inválida.", nameof(bindings));
                }
            }
        }
    }

    public void Poll() => _state = Enabled ? _readState() : default;

    public bool IsDown(TAction action)
    {
        if (_bindings.TryGetValue(action, out Keys[]? keys))
        {
            foreach (Keys key in keys)
            {
                if (_state.IsKeyDown(key))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
