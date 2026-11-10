using Microsoft.Xna.Framework;

namespace CCChaos.Engine.Input;

/// <summary>
/// Interface para obter estado do mouse: posição e botões.
/// Implementada por MouseInputSource para ser acessada pelo jogo.
/// </summary>
public interface IMouseInputState
{
    /// <summary>Posição atual do mouse em pixels da janela.</summary>
    Vector2 Position { get; }

    /// <summary>Movimento desde o último poll (delta).</summary>
    Vector2 Delta { get; }

    /// <summary>Verifica se o botão esquerdo está pressionado.</summary>
    bool IsLeftDown { get; }

    /// <summary>Verifica se o botão direito está pressionado.</summary>
    bool IsRightDown { get; }
}