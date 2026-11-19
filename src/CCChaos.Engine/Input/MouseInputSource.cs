using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace CCChaos.Engine.Input;

/// <summary>
/// Fonte de input que mapeia botões do mouse para ações do jogo.
/// Suporta botão esquerdo e direito, com detecção de press, hold e release.
/// </summary>
public sealed class MouseInputSource<TAction> : IInputSource<TAction>, IMouseInputState where TAction : struct, Enum
{
    private readonly Dictionary<TAction, MouseButton> _bindings = new();
    private readonly Func<MouseState> _readState;
    private MouseState _current;
    private MouseState _previous;
    private int _wheelDelta;

    public bool Enabled { get; set; } = true;

    public MouseInputSource(IReadOnlyDictionary<TAction, MouseButton> bindings)
        : this(bindings, static () => Mouse.GetState())
    {
    }

    /// <summary>
    /// Permite ao host fornecer uma leitura determinística ou específica de plataforma.
    /// O delegado é chamado exatamente uma vez por <see cref="Poll"/> enquanto a fonte está habilitada.
    /// </summary>
    public MouseInputSource(IReadOnlyDictionary<TAction, MouseButton> bindings, Func<MouseState> readState)
    {
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(readState);
        ValidateBindings(bindings);
        foreach (var (action, button) in bindings)
        {
            _bindings.Add(action, button);
        }

        _readState = readState;
    }

    public static void ValidateBindings(IReadOnlyDictionary<TAction, MouseButton> bindings)
    {
        ArgumentNullException.ThrowIfNull(bindings);
        foreach (var (action, button) in bindings)
        {
            if (!Enum.IsDefined(action))
                throw new ArgumentException($"Ação inválida: {action}", nameof(bindings));
            if (!Enum.IsDefined(button))
                throw new ArgumentException($"Botão inválido: {button}", nameof(bindings));
        }
    }

    public void Poll()
    {
        _previous = _current;
        _current = Enabled ? _readState() : default;
        _wheelDelta = Enabled ? _current.ScrollWheelValue - _previous.ScrollWheelValue : 0;
    }

    public bool IsDown(TAction action)
    {
        if (_bindings.TryGetValue(action, out MouseButton button))
        {
            return IsButtonDown(button);
        }
        return false;
    }

    public Vector2 GetPosition() => new(_current.X, _current.Y);

    public Vector2 GetDelta() => new(_current.X - _previous.X, _current.Y - _previous.Y);

    private bool IsButtonDown(MouseButton button) => button switch
    {
        MouseButton.Left => _current.LeftButton == ButtonState.Pressed,
        MouseButton.Right => _current.RightButton == ButtonState.Pressed,
        MouseButton.Middle => _current.MiddleButton == ButtonState.Pressed,
        _ => false
    };

    // Implementação de IMouseInputState
    public Vector2 Position => new(_current.X, _current.Y);

    public Vector2 Delta => new(_current.X - _previous.X, _current.Y - _previous.Y);

    public int WheelDelta => _wheelDelta;

    public bool IsLeftDown => _current.LeftButton == ButtonState.Pressed;

    public bool IsRightDown => _current.RightButton == ButtonState.Pressed;

    public bool WasLeftPressed => IsPressed(_current.LeftButton, _previous.LeftButton);

    public bool WasRightPressed => IsPressed(_current.RightButton, _previous.RightButton);

    public bool WasMiddlePressed => IsPressed(_current.MiddleButton, _previous.MiddleButton);

    private static bool IsPressed(ButtonState current, ButtonState previous) =>
        current == ButtonState.Pressed && previous == ButtonState.Released;
}

/// <summary>
/// Botões do mouse suportados pelo sistema de input.
/// </summary>
public enum MouseButton
{
    Left,
    Right,
    Middle
}