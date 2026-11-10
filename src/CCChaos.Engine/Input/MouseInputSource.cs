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
    private MouseState _current;
    private MouseState _previous;

    public bool Enabled { get; set; } = true;

    public MouseInputSource(IReadOnlyDictionary<TAction, MouseButton> bindings)
    {
        ArgumentNullException.ThrowIfNull(bindings);
        ValidateBindings(bindings);
        foreach (var (action, button) in bindings)
        {
            _bindings.Add(action, button);
        }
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
        _current = Enabled ? Mouse.GetState() : default;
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

    public bool IsLeftDown => _current.LeftButton == ButtonState.Pressed;

    public bool IsRightDown => _current.RightButton == ButtonState.Pressed;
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