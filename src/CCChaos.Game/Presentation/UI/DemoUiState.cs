using System.Globalization;
using CCChaos.Engine.Rendering;
using CCChaos.Engine.UI;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>
/// Estado transitório da UI de apresentação. Não possui recursos gráficos, não é salvo e pode ser
/// testado sem Game. A hotbar usa Wrap e sobrevive à troca de área; o menu usa Clamp, fecha em
/// qualquer rebuild/load e não compartilha seleção com a hotbar. A geometria é lógica e é
/// reconstruída quando a escala da interface ou a viewport mudam.
/// </summary>
internal sealed class DemoUiState
{
    public const int MenuSlotSize = 32;
    public const int MenuGap = 4;
    public const int MenuPadding = 8;
    public const int MenuColumns = 4;
    public const int MenuFooterGap = 4;
    public const int MenuScaleButtonSize = 16;
    public const int MenuScaleValueWidth = 32;
    public const int MenuScaleControlGap = 4;
    public const int MenuScaleRowGap = 2;
    public const int MenuToggleGap = 2;
    /// <summary>Largura mínima do conteúdo do rodapé para o rótulo do toggle caber em 150%.</summary>
    public const int MenuToggleMinWidth = 112;
    public const int SleepPromptWidth = 280;
    public const int SleepPromptHeight = 58;

    public DemoHudLayout HudLayout { get; private set; }
    public Point LogicalSize => HudLayout.LogicalSize;
    public Rectangle LogicalBounds => HudLayout.LogicalBounds;
    public Rectangle HintStripBounds => HudLayout.HintStripBounds;
    public SlotGridLayout HotbarLayout => HudLayout.HotbarLayout;
    public Rectangle HotbarBounds => HudLayout.HotbarBounds;
    public int UiScalePercent { get; private set; }
    public UiScaleTransform UiScale { get; private set; }
    public string UiScaleText { get; private set; } = "100%";
    public bool CanDecreaseUiScale => UiScalePercent > DemoUiScale.MinPercent;
    public bool CanIncreaseUiScale => UiScalePercent < DemoUiScale.MaxPercent;
    public SlotSelection HotbarSelection { get; }
    public IReadOnlyList<DemoHotbarEntry> HotbarEntries => _entriesView;
    public int HoveredHotbarIndex { get; private set; } = -1;
    public SlotGridLayout MenuLayout { get; private set; } = null!;
    public Rectangle MenuBounds { get; private set; }
    public Rectangle MenuScaleBounds { get; private set; }
    public Rectangle MenuScaleMinusBounds { get; private set; }
    public Rectangle MenuScalePlusBounds { get; private set; }
    public Rectangle MenuScaleValueBounds { get; private set; }
    public Rectangle FlashOptionBounds { get; private set; }
    public Rectangle SnowOptionBounds { get; private set; }
    public bool LightFlashes { get; private set; }
    public int SnowOpacity { get; private set; } = 65;
    public string SnowOpacityLabel { get; private set; } = "Neve: 65%";

    public bool TryAdjustAtmosphere(Point cursor)
    {
        if (!IsMenuOpen) return false;
        if (FlashOptionBounds.Contains(cursor)) { LightFlashes = !LightFlashes; return true; }
        if (!SnowOptionBounds.Contains(cursor)) return false;
        SnowOpacity = SnowOpacity >= 100 ? 0 : Math.Min(100, SnowOpacity + 10);
        SnowOpacityLabel = $"Neve: {SnowOpacity}%";
        return true;
    }

    public Rectangle MenuToggleBounds { get; private set; }
    public SlotSelection MenuSelection { get; }
    public int HoveredMenuIndex { get; private set; } = -1;
    public bool IsMenuOpen { get; private set; }
    /// <summary>
    /// Preferência transitória da sessão: mostra ou oculta o cabeçalho diagnóstico, a legenda de
    /// controles, a janela de dicas e o overlay de F12. Não altera instrumentação nem o save.
    /// </summary>
    public bool ShowDiagnosticsAndHints { get; private set; } = true;
    public bool IsSleepPromptOpen { get; private set; }
    public Rectangle SleepPromptBounds { get; private set; }
    public Point? PointerPosition { get; private set; }

    private readonly DemoHotbarEntry[] _entries = new DemoHotbarEntry[DemoHotbarContent.SlotCount];
    private readonly IReadOnlyList<DemoHotbarEntry> _entriesView;
    private Inventory? _inventory;
    private ItemCatalog? _catalog;
    private long _inventoryRevision = -1;

    /// <summary>
    /// Índice do item exibido no tooltip. No menu, o hover tem prioridade e a seleção serve de
    /// fallback para teclado; fora do menu, somente o hover da hotbar.
    /// </summary>
    public int TooltipIndex => IsMenuOpen
        ? (HoveredMenuIndex >= 0 ? HoveredMenuIndex : MenuSelection.Index)
        : HoveredHotbarIndex;

    /// <summary>
    /// Ponto de ancoragem do tooltip. O ponteiro é usado quando há hover; com seleção por teclado,
    /// o centro do slot selecionado mantém o painel próximo ao item. Nulo sem item ativo.
    /// </summary>
    public Point? TooltipAnchor
    {
        get
        {
            int index = TooltipIndex;
            if (index < 0)
            {
                return null;
            }

            if (!IsMenuOpen)
            {
                return PointerPosition;
            }

            if (HoveredMenuIndex >= 0 && PointerPosition is Point pointer)
            {
                return pointer;
            }

            Rectangle slot = MenuLayout.GetBounds(index);
            return new Point(slot.X + slot.Width / 2, slot.Y + slot.Height / 2);
        }
    }

    public DemoUiState(Point internalSize) : this(internalSize, 100)
    {
    }

    /// <summary>
    /// Cria o estado na escala informada. As linhas de instrução opcionais permitem reconstruir a
    /// geometria depois que a fonte real estiver disponível; sem elas, usa três linhas históricas.
    /// </summary>
    public DemoUiState(Point internalSize, int uiScalePercent, IReadOnlyList<string>? instructionLines = null,
        int lineSpacing = 12, int diagnosticsLineCount = 7)
    {
        if (!DemoUiScale.IsValid(uiScalePercent))
        {
            throw new ArgumentOutOfRangeException(nameof(uiScalePercent),
                "A escala da interface deve estar entre 75 e 150, em passos de 5.");
        }

        Array.Fill(_entries, DemoHotbarEntry.Empty);
        _entriesView = Array.AsReadOnly(_entries);
        HotbarSelection = new SlotSelection(DemoHotbarContent.SlotCount);
        MenuSelection = new SlotSelection(DemoHotbarContent.SlotCount);
        UiScale = UiScaleTransform.FromPercent(uiScalePercent);
        UiScalePercent = uiScalePercent;
        UiScaleText = FormatScale(uiScalePercent);
        Point logicalSize = UiScale.GetLogicalSize(internalSize);
        HudLayout = instructionLines is null
            ? DemoHudLayout.Create(logicalSize)
            : DemoHudLayout.Create(logicalSize, instructionLines, lineSpacing, diagnosticsLineCount);
        RebuildPanels();
    }

    /// <summary>
    /// Publica uma nova geometria lógica preservando seleções, inventário e modais abertos.
    /// Deve ser chamado fora do draw, depois de o conteúdo textual ser re-quebrado.
    /// </summary>
    public void ApplyLayout(DemoHudLayout layout, int uiScalePercent)
    {
        ArgumentNullException.ThrowIfNull(layout);
        if (!DemoUiScale.IsValid(uiScalePercent))
        {
            throw new ArgumentOutOfRangeException(nameof(uiScalePercent),
                "A escala da interface deve estar entre 75 e 150, em passos de 5.");
        }

        HudLayout = layout;
        UiScale = UiScaleTransform.FromPercent(uiScalePercent);
        UiScalePercent = uiScalePercent;
        UiScaleText = FormatScale(uiScalePercent);
        HoveredHotbarIndex = -1;
        HoveredMenuIndex = -1;
        PointerPosition = null;
        RebuildPanels();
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

    /// <summary>Inverte a apresentação de diagnósticos/dicas no menu; não mexe no estado salvo.</summary>
    public bool ToggleDiagnosticsAndHints()
    {
        ShowDiagnosticsAndHints = !ShowDiagnosticsAndHints;
        return ShowDiagnosticsAndHints;
    }

    /// <summary>
    /// Consome um clique no toggle do rodapé do menu. Fora da região, retorna false para que o
    /// clique siga a seleção normal do painel ou o mundo, sem repetição.
    /// </summary>
    public bool TryToggleDiagnosticsAndHints(Point cursor)
    {
        if (!IsMenuOpen || IsSleepPromptOpen || !MenuToggleBounds.Contains(cursor))
        {
            return false;
        }

        ToggleDiagnosticsAndHints();
        return true;
    }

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
    /// Consome cliques no painel do menu, incluindo slots, gaps, padding e o rodapé de escala.
    /// Apenas um slot seleciona. Retorna false fora do painel ou quando o menu está fechado.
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

    /// <summary>
    /// Consome um clique no rodapé de escala. Fora dos botões, retorna true com delta zero para
    /// que o clique não alcance o mundo. Botões desabilitados também são consumidos sem alteração.
    /// </summary>
    public bool TryGetMenuScaleAction(Point cursor, out int delta)
    {
        delta = 0;
        if (!IsMenuOpen || IsSleepPromptOpen || !MenuScaleBounds.Contains(cursor))
        {
            return false;
        }

        if (CanDecreaseUiScale && MenuScaleMinusBounds.Contains(cursor))
        {
            delta = -DemoUiScale.Step;
        }
        else if (CanIncreaseUiScale && MenuScalePlusBounds.Contains(cursor))
        {
            delta = DemoUiScale.Step;
        }

        return true;
    }

    private void RebuildPanels()
    {
        Point size = HudLayout.LogicalSize;
        int menuRows = (DemoHotbarContent.SlotCount + MenuColumns - 1) / MenuColumns;
        int scaleFooterHeight = HudLayout.LineSpacing + MenuScaleRowGap + MenuScaleButtonSize;
        int footerHeight = scaleFooterHeight + MenuToggleGap + HudLayout.LineSpacing;
        // O rodapé precisa caber entre o cabeçalho e a hotbar. Em 100% a geometria histórica
        // é mantida; em escalas maiores a grade 4×3 é compactada, nunca deslocada para fora.
        int maxPanelHeight = HudLayout.HotbarBounds.Top - DemoHudLayout.EdgeMargin - HudLayout.HeaderTop;
        (int slotSize, int gap, int padding) = ResolveMenuMetrics(menuRows, footerHeight, maxPanelHeight);
        int menuWidth = MenuColumns * slotSize + (MenuColumns - 1) * gap;
        int menuHeight = menuRows * slotSize + (menuRows - 1) * gap;
        int contentWidth = Math.Max(menuWidth, MenuToggleMinWidth);
        int panelWidth = contentWidth + padding * 2;
        int panelHeight = menuHeight + padding * 2 + MenuFooterGap + footerHeight;
        int panelX = (size.X - panelWidth) / 2;
        int centeredGridTop = (size.Y - (menuHeight + padding * 2)) / 2;
        int lowestTop = HudLayout.HotbarBounds.Top - panelHeight - DemoHudLayout.EdgeMargin;
        int panelY = Math.Max(HudLayout.HeaderTop, Math.Min(centeredGridTop, lowestTop));
        int gridX = panelX + padding + (contentWidth - menuWidth) / 2;
        MenuLayout = new SlotGridLayout(new Point(gridX, panelY + padding),
            new Point(slotSize, slotSize), gap, MenuColumns, DemoHotbarContent.SlotCount);
        MenuBounds = new Rectangle(panelX, panelY, panelWidth, panelHeight);

        int footerY = panelY + padding + menuHeight + MenuFooterGap;
        MenuScaleBounds = new Rectangle(panelX + padding, footerY, contentWidth, scaleFooterHeight);
        int controlsY = footerY + HudLayout.LineSpacing + MenuScaleRowGap;
        int controlsWidth = MenuScaleButtonSize * 2 + MenuScaleValueWidth + MenuScaleControlGap * 2;
        int controlsX = panelX + padding + (contentWidth - controlsWidth) / 2;
        MenuScaleMinusBounds = new Rectangle(controlsX, controlsY, MenuScaleButtonSize, MenuScaleButtonSize);
        MenuScaleValueBounds = new Rectangle(controlsX + MenuScaleButtonSize + MenuScaleControlGap, controlsY,
            MenuScaleValueWidth, MenuScaleButtonSize);
        MenuScalePlusBounds = new Rectangle(MenuScaleValueBounds.Right + MenuScaleControlGap, controlsY,
            MenuScaleButtonSize, MenuScaleButtonSize);
        int toggleY = controlsY + MenuScaleButtonSize + MenuToggleGap;
        MenuToggleBounds = new Rectangle(panelX + padding, toggleY, contentWidth, HudLayout.LineSpacing);

        int optionWidth = Math.Min(126, size.X - MenuBounds.Right - 10);
        FlashOptionBounds = new Rectangle(MenuBounds.Right + 4, MenuBounds.Top, optionWidth, 32);
        SnowOptionBounds = new Rectangle(FlashOptionBounds.X, FlashOptionBounds.Bottom + 4, optionWidth, 18);

        int sleepWidth = Math.Min(SleepPromptWidth, size.X - 16);
        SleepPromptBounds = new Rectangle((size.X - sleepWidth) / 2,
            (size.Y - SleepPromptHeight) / 2, sleepWidth, SleepPromptHeight);
    }

    /// <summary>
    /// Mantém a grade 4×3 histórica quando há espaço e compacta slot/gap/padding somente o
    /// necessário para o painel continuar acima da hotbar em viewports lógicas menores.
    /// </summary>
    private static (int SlotSize, int Gap, int Padding) ResolveMenuMetrics(int rows, int footerHeight,
        int maxPanelHeight)
    {
        ReadOnlySpan<int> candidates = [32, 30, 28, 26, 24, 22, 20, 18];
        foreach (int slotSize in candidates)
        {
            int gap = slotSize >= 28 ? MenuGap : 2;
            int padding = slotSize >= 28 ? MenuPadding : 4;
            int height = rows * slotSize + (rows - 1) * gap + padding * 2 + MenuFooterGap + footerHeight;
            if (height <= maxPanelHeight)
            {
                return (slotSize, gap, padding);
            }
        }

        return (18, 2, 4);
    }

    private static string FormatScale(int percent) =>
        string.Create(CultureInfo.InvariantCulture, $"{percent}%");
}
