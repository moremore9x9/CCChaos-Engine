using CCChaos.Engine.UI;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>
/// Estado transitório da UI de apresentação. Não possui recursos gráficos, não é salvo e pode ser
/// testado sem Game. A seleção da hotbar usa Wrap e sobrevive à troca de área; o load chama ResetHotbar.
/// </summary>
internal sealed class DemoUiState
{
    public const int HotbarSlotSize = 22;
    public const int HotbarGap = 2;
    public const int HotbarPadding = 4;
    private const int FooterTopOffset = 22;
    private const int HotbarBottomGap = 8;

    public SlotGridLayout HotbarLayout { get; }
    public Rectangle HotbarBounds { get; }
    public SlotSelection HotbarSelection { get; }
    public IReadOnlyList<DemoHotbarEntry> HotbarEntries { get; } = DemoHotbarContent.Entries;
    public int HoveredHotbarIndex { get; private set; } = -1;

    public DemoUiState(Point internalSize)
    {
        if (internalSize.X <= 0 || internalSize.Y <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(internalSize), "A resolução interna deve ser positiva.");
        }

        int width = DemoHotbarContent.SlotCount * HotbarSlotSize
            + (DemoHotbarContent.SlotCount - 1) * HotbarGap;
        int x = (internalSize.X - width) / 2;
        int y = internalSize.Y - FooterTopOffset - HotbarBottomGap - HotbarSlotSize;
        HotbarLayout = new SlotGridLayout(new Point(x, y), new Point(HotbarSlotSize, HotbarSlotSize),
            HotbarGap, DemoHotbarContent.SlotCount, DemoHotbarContent.SlotCount);
        Rectangle grid = HotbarLayout.Bounds;
        HotbarBounds = new Rectangle(grid.X - HotbarPadding, grid.Y - HotbarPadding,
            grid.Width + HotbarPadding * 2, grid.Height + HotbarPadding * 2);
        HotbarSelection = new SlotSelection(DemoHotbarContent.SlotCount);
    }

    public bool MoveHotbar(int delta) => HotbarSelection.Move(delta, SlotSelectionPolicy.Wrap);

    public void UpdateHotbarHover(Point? cursor)
    {
        HoveredHotbarIndex = cursor.HasValue ? HotbarLayout.HitTest(cursor.Value) : -1;
    }

    /// <summary>
    /// Consome qualquer clique dentro da barra; apenas um clique sobre um slot altera a seleção.
    /// Retorna false fora da barra, permitindo que o clique alcance o mundo.
    /// </summary>
    public bool TrySelectHotbar(Point cursor)
    {
        if (!HotbarBounds.Contains(cursor))
        {
            return false;
        }

        int index = HotbarLayout.HitTest(cursor);
        if (index >= 0)
        {
            HotbarSelection.Select(index);
        }

        return true;
    }

    /// <summary>Restaura a seleção inicial; chamado somente pelo caminho de load bem-sucedido.</summary>
    public void ResetHotbar()
    {
        HotbarSelection.Select(0);
        HoveredHotbarIndex = -1;
    }
}
