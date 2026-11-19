using CCChaos.Engine.UI;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>
/// Estado transitório da UI de apresentação. Não possui recursos gráficos, não é salvo e pode ser
/// testado sem Game. A hotbar usa Wrap e sobrevive à troca de área; o menu usa Clamp, fecha em
/// qualquer rebuild/load e não compartilha seleção com a hotbar.
/// </summary>
internal sealed class DemoUiState
{
    public const int MenuSlotSize = 32;
    public const int MenuGap = 4;
    public const int MenuPadding = 8;
    public const int MenuColumns = 4;
    public const int SleepPromptWidth = 280;
    public const int SleepPromptHeight = 58;

    public DemoHudLayout HudLayout { get; }
    public Point InternalSize => HudLayout.InternalSize;
    public Rectangle InternalBounds => HudLayout.InternalBounds;
    public Rectangle HintStripBounds => HudLayout.HintStripBounds;
    public SlotGridLayout HotbarLayout => HudLayout.HotbarLayout;
    public Rectangle HotbarBounds => HudLayout.HotbarBounds;
    public SlotSelection HotbarSelection { get; }
    public IReadOnlyList<DemoHotbarEntry> HotbarEntries => _entriesView;
    public int HoveredHotbarIndex { get; private set; } = -1;
    public SlotGridLayout MenuLayout { get; }
    public Rectangle MenuBounds { get; }
    public SlotSelection MenuSelection { get; }
    public int HoveredMenuIndex { get; private set; } = -1;
    public bool IsMenuOpen { get; private set; }
    public bool IsSleepPromptOpen { get; private set; }
    public Rectangle SleepPromptBounds { get; }
    public Point? PointerPosition { get; private set; }

    private readonly DemoHotbarEntry[] _entries = new DemoHotbarEntry[DemoHotbarContent.SlotCount];
    private readonly IReadOnlyList<DemoHotbarEntry> _entriesView;
    private Inventory? _inventory;
    private ItemCatalog? _catalog;
    private long _inventoryRevision = -1;

    /// <summary>Índice do slot sob o ponteiro; a origem depende de o menu estar aberto.</summary>
    public int TooltipIndex => IsMenuOpen ? HoveredMenuIndex : HoveredHotbarIndex;

    public DemoUiState(Point internalSize)
    {
        Array.Fill(_entries, DemoHotbarEntry.Empty);
        _entriesView = Array.AsReadOnly(_entries);
        HudLayout = DemoHudLayout.Create(internalSize);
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

        int sleepWidth = Math.Min(SleepPromptWidth, internalSize.X - 16);
        int sleepHeight = SleepPromptHeight;
        SleepPromptBounds = new Rectangle((internalSize.X - sleepWidth) / 2,
            (internalSize.Y - sleepHeight) / 2, sleepWidth, sleepHeight);
    }

    /// <summary>
    /// Reconstrói as entradas apenas quando o inventário ou sua revisão mudam. A lista exposta
    /// mantém a mesma instância durante o draw, sem alocações por frame.
    /// </summary>
    public void RefreshInventory(Inventory inventory, ItemCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(catalog);
        if (ReferenceEquals(_inventory, inventory) && ReferenceEquals(_catalog, catalog)
            && _inventoryRevision == inventory.Revision)
        {
            return;
        }

        for (int index = 0; index < _entries.Length; index++)
            _entries[index] = DemoHotbarContent.Create(inventory.Slots[index], catalog);
        _inventory = inventory;
        _catalog = catalog;
        _inventoryRevision = inventory.Revision;
    }

    public bool MoveHotbar(int delta) => HotbarSelection.Move(delta, SlotSelectionPolicy.Wrap);

    /// <summary>Seleciona diretamente um slot já validado pelo layout da hotbar.</summary>
    public bool SelectHotbar(int index)
    {
        if (index < 0 || index >= HotbarLayout.Count)
        {
            return false;
        }

        return HotbarSelection.Select(index);
    }

    /// <summary>Atualiza o hover da superfície ativa; menu aberto desabilita o hover da hotbar.</summary>
    public void UpdateHover(Point? cursor)
    {
        PointerPosition = cursor;
        if (IsSleepPromptOpen)
        {
            HoveredHotbarIndex = -1;
            HoveredMenuIndex = -1;
        }
        else if (IsMenuOpen)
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
        if (IsMenuOpen || IsSleepPromptOpen || !HotbarBounds.Contains(cursor))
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
        if (IsMenuOpen || IsSleepPromptOpen)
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

    /// <summary>Abre a confirmação de sono; o menu e o sono nunca ficam ativos ao mesmo tempo.</summary>
    public bool OpenSleepPrompt()
    {
        if (IsSleepPromptOpen || IsMenuOpen)
        {
            return false;
        }

        IsSleepPromptOpen = true;
        HoveredHotbarIndex = -1;
        HoveredMenuIndex = -1;
        return true;
    }

    public bool CloseSleepPrompt()
    {
        if (!IsSleepPromptOpen)
        {
            return false;
        }

        IsSleepPromptOpen = false;
        return true;
    }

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
        if (!IsMenuOpen || IsSleepPromptOpen || !MenuBounds.Contains(cursor))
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
