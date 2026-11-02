namespace CCChaos.Engine.Input;

/// <summary>Suspende gameplay por foco modal e impede que teclas mantidas atravessem o fechamento da UI.</summary>
public sealed class GameplayInputGate
{
    public bool WaitingForRelease { get; private set; }

    /// <summary>
    /// Chamar uma vez por update com o foco no início do frame, antes de processar ações da UI.
    /// O frame que libera todas as ações ainda pertence à barreira; gameplay retoma no próximo update.
    /// </summary>
    public bool Update(bool modalActive, bool anyGameplayActionHeld)
    {
        if (modalActive) { WaitingForRelease = true; return false; }
        if (WaitingForRelease)
        {
            if (!anyGameplayActionHeld) WaitingForRelease = false;
            return false;
        }
        return true;
    }
}
