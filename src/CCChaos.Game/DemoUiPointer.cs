using CCChaos.Engine.Rendering;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>
/// Regras puras de consumo de ponteiro pelo HUD. Não depende de Game, GraphicsDevice nem de estado mutável.
/// Diálogo, falha de conversão, cabeçalho e rodapé preservam o comportamento anterior; menu e hotbar são
/// regiões adicionais que só existem quando há uma cena ativa. Tooltips não são considerados.
/// </summary>
internal static class DemoUiPointer
{
    /// <summary>Retorna true quando o clique pertence à UI e não deve alcançar o mundo.</summary>
    public static bool IsConsumedByUi(PresentationLayout layout, Vector2 windowPosition, Point windowSize,
        bool dialogueOpen, bool menuOpen, bool diagnosticsVisible, bool sceneActive,
        Rectangle menuBounds, Rectangle hotbarBounds)
    {
        if (dialogueOpen || !layout.TryWindowToInternal(windowPosition, windowSize, out Vector2 internalPosition))
        {
            return true;
        }

        var cursor = new Point((int)MathF.Floor(internalPosition.X), (int)MathF.Floor(internalPosition.Y));
        if (menuOpen && menuBounds.Contains(cursor))
        {
            return true;
        }

        var headerBounds = new Rectangle(4, 4, layout.InternalSize.X - 8, diagnosticsVisible ? 180 : 68);
        if (headerBounds.Contains(cursor))
        {
            return true;
        }

        if (sceneActive && hotbarBounds.Contains(cursor))
        {
            return true;
        }

        if (sceneActive)
        {
            var footerBounds = new Rectangle(4, layout.InternalSize.Y - 22, layout.InternalSize.X - 8, 18);
            if (footerBounds.Contains(cursor))
            {
                return true;
            }
        }

        return false;
    }
}
