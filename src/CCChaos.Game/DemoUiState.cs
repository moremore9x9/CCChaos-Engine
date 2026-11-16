using CCChaos.Engine.UI;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>
/// Estado transitório da UI de apresentação. Não possui recursos gráficos, não é salvo e pode ser
/// testado sem Game. A hotbar usa Wrap e sobrevive à troca de área; o menu usa Clamp, fecha em
/// qualquer rebuild/load e não compartilha seleção com a hotbar.
/// </summary>
internal sealed class DemoUiState
{
    public const int HotbarSlotSize = 22;
    public const int HotbarGap = 2;
    public const int HotbarPadding = 4;
    public const int MenuSlotSize = 32;
    public const int MenuGap = 4;
    public const int MenuPadding = 8;
    public const int MenuColumns = 4;
    private const int FooterTopOffset = 22;
    private const int HotbarBottomGap = 8;

    public Point InternalSize { get; }
    public Rectangle InternalBounds => new(Point.Zero, InternalSize);
    public SlotGridLayout HotbarLayout { get; }
    public Rectangle HotbarBounds { get; }
    public SlotSelection HotbarSelection { get; }
    public IReadOnlyList<DemoHotbarEntry> HotbarEntries { get; } = DemoHotbarContent.Entries;
    public int HoveredHotbarIndex { get; private set; } = -1;
    public SlotGridLayout MenuLayout { get; }
    public Rectangle MenuBounds { get; }
    public SlotSelection MenuSelection { get; }
    public int HoveredMenuIndex { get; private set; } = -1;
    public bool IsMenuOpen { get; private set; }
    public Point? PointerPosition { get; private set; }

    /// <summary>Índice do slot sob o ponteiro; a origem depende de o menu estar aberto.</summary>
    public int TooltipIndex => IsMenuOpen ? HoveredMenuIndex : HoveredHotbarIndex;

    public DemoUiState(Point internalSize)
    {
        if (internalSize.X <= 0 || internalSize.Y <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(internalSize), "A resolução interna deve ser positiva.");
        }

        InternalSize = internalSize;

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

        int menuRows = (DemoHotbarContent.SlotCount + MenuColumns - 1) / MenuColumns;
        int menuWidth = MenuColumns * MenuSlotSize + (MenuColumns - 1) * MenuGap;
        int menuHeight = menuRows * MenuSlotSize + (menuRows - 1) * MenuGap;
        int panelWidth = menuWidth + MenuPadding * 2;
        int panelHeight = menuHeight + MenuPadding * 2;
        int panelX = (internalSize.X - panelWidth) / 2;
        int panelY = (internalSize.Y - panelHeight) / 2;
        MenuLayout = new SlotGridLayout(new Point(panelX + MenuPadding, panelY + MenuPadding),
            new Point(MenuSlotSize, MenuSlotSize), MenuGap, MenuColumns, DemoHotbarContent.SlotCount);
        MenuBounds = new Rectangle(panelX, panelY, panelWidth, panelHeight);
        MenuSelection = new SlotSelection(DemoHotbarContent.SlotCount);
    }

    public bool MoveHotbar(int delta) => HotbarSelection.Move(delta, SlotSelectionPolicy.Wrap);

    /// <summary>Atualiza o hover da superfície ativa; menu aberto desabilita o hover da hotbar.</summary>
    public void UpdateHover(Point? cursor)
    {
        PointerPosition = cursor;
        if (IsMenuOpen)
        {
            HoveredHotbarIndex = -1;
            HoveredMenuIndex = cursor.HasValue ? MenuLayout.HitTest(cursor.Value) : -1;
        }
        else
        {
            HoveredHotbarIndex = cursor.HasValue ? HotbarLayout.HitTest(cursor.Value) : -1;
            HoveredMenuIndex = -1;
        }
    }

    /// <summary>Mantém o hover restrito à hotbar para consumidores que não usam menu.</summary>
    public void UpdateHotbarHover(Point? cursor)
    {
        PointerPosition = cursor;
        HoveredHotbarIndex = cursor.HasValue ? HotbarLayout.HitTest(cursor.Value) : -1;
        HoveredMenuIndex = -1;
    }

    /// <summary>
    /// Consome qualquer clique dentro da barra; apenas um clique sobre um slot altera a seleção.
    /// Retorna false fora da barra ou quando o menu modal está aberto.
    /// </summary>
    public bool TrySelectHotbar(Point cursor)
    {
        if (IsMenuOpen || !HotbarBounds.Contains(cursor))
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

    /// <summary>Abre o menu no primeiro slot; a seleção do menu não é persistente entre aberturas.</summary>
    public bool OpenMenu()
    {
        if (IsMenuOpen)
        {
            return false;
        }

        IsMenuOpen = true;
        MenuSelection.Select(0);
        HoveredHotbarIndex = -1;
        HoveredMenuIndex = -1;
        return true;
    }

    /// <summary>Fecha o menu sem alterar a seleção da hotbar.</summary>
    public bool CloseMenu()
    {
        if (!IsMenuOpen)
        {
            return false;
        }

        IsMenuOpen = false;
        HoveredMenuIndex = -1;
        return true;
    }

    public bool ToggleMenu() => IsMenuOpen ? CloseMenu() : OpenMenu();

    /// <summary>
    /// Move a seleção do menu em uma direção. O horizontal para na borda da linha e o vertical
    /// permanece na coluna, sem wrap e sem atravessar linhas.
    /// </summary>
    public bool MoveMenu(int horizontal, int vertical)
    {
        if (!IsMenuOpen || (horizontal == 0 && vertical == 0))
        {
            return false;
        }

        int index = MenuSelection.Index;
        if (index < 0)
        {
            return false;
        }

        int columns = MenuLayout.Columns;
        int row = index / columns;
        int column = index % columns;
        if (vertical != 0)
        {
            int targetRow = row + Math.Sign(vertical);
            if (targetRow < 0 || targetRow >= MenuLayout.Rows)
            {
                return false;
            }

            int lastInRow = Math.Min(MenuLayout.Count - 1, targetRow * columns + columns - 1);
            int target = Math.Min(targetRow * columns + column, lastInRow);
            return MenuSelection.Select(target);
        }

        int targetColumn = Math.Clamp(column + Math.Sign(horizontal), 0, columns - 1);
        int lastInCurrentRow = Math.Min(MenuLayout.Count - 1, row * columns + columns - 1);
        int targetIndex = Math.Min(row * columns + targetColumn, lastInCurrentRow);
        return MenuSelection.Select(targetIndex);
    }

    /// <summary>
    /// Consome cliques no painel do menu, incluindo slots, gaps e padding. Apenas um slot seleciona.
    /// Retorna false fora do painel ou quando o menu está fechado.
    /// </summary>
    public bool TrySelectMenu(Point cursor)
    {
        if (!IsMenuOpen || !MenuBounds.Contains(cursor))
        {
            return false;
        }

        int index = MenuLayout.HitTest(cursor);
        if (index >= 0)
        {
            MenuSelection.Select(index);
        }

        return true;
    }
}
