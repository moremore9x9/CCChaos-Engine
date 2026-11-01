namespace CCChaos.Engine.Input;

/// <summary>
/// Captura uma amostra e informa ações mantidas. O jogo define o enum de ações;
/// teclado, gamepad e touch podem implementar o mesmo contrato sem mudar a lógica consumidora.
/// </summary>
public interface IInputSource<TAction> where TAction : struct, Enum
{
    void Poll();
    bool IsDown(TAction action);
}
