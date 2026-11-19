using CCChaos.Engine.Rendering;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>
/// Regras puras de consumo de ponteiro pelo HUD. Não depende de Game, GraphicsDevice nem de estado mutável.
/// Diálogo, falha de conversão, cabeçalho, hotbar e barra de dicas preservam o comportamento anterior; menu é
/// uma região adicional que só existe com uma cena ativa. Tooltips não são considerados.
/// </summary>
internal static class DemoUiPointer
{
    /// <summary>Retorna true quando o clique pertence à UI e não deve alcançar o mundo.</summary>
    public static bool IsConsumedByUi(PresentationLayout layout, DemoHudLayout hudLayout, Vector2 windowPosition,
        Point windowSize, bool dialogueOpen, bool menuOpen, bool diagnosticsVisible, bool sceneActive,
        Rectangle menuBounds, bool sleepPromptOpen = false)
    {
        if (dialogueOpen || sleepPromptOpen
            || !layout.TryWindowToInternal(windowPosition, windowSize, out Vector2 internalPosition))
        {
            return true;
        }

        var cursor = new Point((int)MathF.Floor(internalPosition.X), (int)MathF.Floor(internalPosition.Y));
        if (menuOpen && menuBounds.Contains(cursor))
        {
            return true;
        }

        if (hudLayout.GetHeaderBounds(diagnosticsVisible).Contains(cursor))
        {
            return true;
        }

        if (sceneActive && hudLayout.HotbarBounds.Contains(cursor))
        {
            return true;
        }

        if (sceneActive && hudLayout.HintStripBounds.Contains(cursor))
        {
            return true;
        }

        return false;
    }
}
