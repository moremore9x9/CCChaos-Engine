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

    /// <summary>
    /// Delta da roda desde o último poll, nas unidades do MonoGame (120 por entalhe).
    /// Zero quando a fonte está desabilitada.
    /// </summary>
    int WheelDelta { get; }

    /// <summary>Verifica se o botão esquerdo está pressionado.</summary>
    bool IsLeftDown { get; }

    /// <summary>Verifica se o botão direito está pressionado.</summary>
    bool IsRightDown { get; }

    /// <summary>Verdadeiro somente no poll em que o botão esquerdo passou de solto para pressionado.</summary>
    bool WasLeftPressed { get; }

    /// <summary>Verdadeiro somente no poll em que o botão direito passou de solto para pressionado.</summary>
    bool WasRightPressed { get; }

    /// <summary>Verdadeiro somente no poll em que o botão do meio passou de solto para pressionado.</summary>
    bool WasMiddlePressed { get; }
}