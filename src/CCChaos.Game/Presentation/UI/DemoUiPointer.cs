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
    /// <summary>
    /// Retorna true quando o clique pertence à UI e não deve alcançar o mundo. A posição física é
    /// convertida para interno pela apresentação e somente então para lógico pela escala da UI.
    /// </summary>
    public static bool IsConsumedByUi(PresentationLayout layout, DemoHudLayout hudLayout, Vector2 windowPosition,
        Point windowSize, bool dialogueOpen, bool menuOpen, bool diagnosticsVisible, bool sceneActive,
        Rectangle menuBounds, bool sleepPromptOpen = false, float uiScale = 1f, bool headerVisible = true,
        Rectangle? hotbarBounds = null)
    {
        if (dialogueOpen || sleepPromptOpen || !float.IsFinite(uiScale) || uiScale <= 0f)
        {
            return true;
        }

        // A mesma transformação do desenho converte janela → interno → lógico. O mundo nunca
        // recebe esta posição; ele continua usando a inversa da câmera.
        var scale = new UiScaleTransform(uiScale);
        if (!scale.TryWindowToLogical(layout, windowPosition, windowSize, out Vector2 logicalPosition))
        {
            return true;
        }

        var cursor = new Point((int)MathF.Floor(logicalPosition.X), (int)MathF.Floor(logicalPosition.Y));
        if (menuOpen && menuBounds.Contains(cursor))
        {
            return true;
        }

        if (headerVisible && hudLayout.GetHeaderBounds(diagnosticsVisible).Contains(cursor))
        {
            return true;
        }

        if (sceneActive && (hotbarBounds ?? hudLayout.HotbarBounds).Contains(cursor))
        {
            return true;
        }

        if (headerVisible && sceneActive && hudLayout.HintStripBounds.Contains(cursor))
        {
            return true;
        }

        return false;
    }
}
