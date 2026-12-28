using System.Globalization;
using CCChaos.Engine.Rendering;
using CCChaos.Engine.UI;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>
/// Estado transitório do HUD, seleção da hotbar e exclusão entre os modais de menu e sono.
/// </summary>
internal sealed class DemoUiState
{
    public const int SleepPromptWidth = 280;
    public const int SleepPromptHeight = 58;

    public DemoHudLayout HudLayout { get; private set; }
    public Point LogicalSize => HudLayout.LogicalSize;
    public Rectangle LogicalBounds => HudLayout.LogicalBounds;
    public Rectangle HintStripBounds => HudLayout.HintStripBounds;
    public SlotGridLayout HotbarLayout { get; private set; } = null!;
    public Rectangle HotbarBounds { get; private set; }
    public bool IsHotbarRaised { get; private set; }
    public float HotbarOpacity { get; private set; } = 1f;
    /// <summary>Deslocamento vertical do HUD de data/horário/clima/ouro para liberar o topo.</summary>
    public int TopHudOffsetY => DemoHotbarPlacement.TopHudOffsetY(HudLayout, HotbarBounds, IsHotbarRaised);
    public int UiScalePercent { get; private set; }
    public UiScaleTransform UiScale { get; private set; }
    public string UiScaleText { get; private set; } = "100%";
    public SlotSelection HotbarSelection { get; }
    public IReadOnlyList<DemoHotbarEntry> HotbarEntries => _entriesView;
    public int HoveredHotbarIndex { get; private set; } = -1;
    public Rectangle MenuBounds => new PlayerMenuLayout(LogicalSize).Panel;
    public bool LightFlashes { get; private set; }
    public int SnowOpacity { get; private set; } = 65;

    public void ApplyMenuPreferences(bool hints, bool flashes, int snowOpacity)
    {
        ShowDiagnosticsAndHints = hints;
        LightFlashes = flashes;
        SnowOpacity = snowOpacity;
    }

    public bool IsMenuOpen { get; private set; }
    /// <summary>
    /// Preferência de apresentação: mostra ou oculta o cabeçalho diagnóstico, a legenda de
    /// controles, a janela de dicas e o overlay de F12. Inicia desativada por padrão; não altera
    /// instrumentação nem o save.
    /// </summary>
    public bool ShowDiagnosticsAndHints { get; private set; }
    public bool ShouldShowHintStrip(bool developerPanelOpen) =>
        ShowDiagnosticsAndHints && !IsMenuOpen && !IsSleepPromptOpen && !developerPanelOpen;
    public bool IsSleepPromptOpen { get; private set; }
    public Rectangle SleepPromptBounds { get; private set; }
    public Point? PointerPosition { get; private set; }

    private readonly DemoHotbarEntry[] _entries = new DemoHotbarEntry[DemoHotbarContent.SlotCount];
    private readonly IReadOnlyList<DemoHotbarEntry> _entriesView;
    private Inventory? _inventory;
    private ItemCatalog? _catalog;
    private long _inventoryRevision = -1;
    private SlotGridLayout? _raisedHotbarLayout;
    private Rectangle _raisedHotbarBounds;

    public int TooltipIndex => IsMenuOpen || IsSleepPromptOpen ? -1 : HoveredHotbarIndex;
    public Point? TooltipAnchor => TooltipIndex < 0 ? null : PointerPosition;

    public DemoUiState(Point internalSize) : this(internalSize, 100)
    {
    }

    /// <summary>
    /// Cria o estado na escala informada. As linhas de instrução opcionais permitem reconstruir a
    /// geometria depois que a fonte real estiver disponível; sem elas, usa três linhas históricas.
    /// </summary>
    public DemoUiState(Point internalSize, int uiScalePercent, IReadOnlyList<string>? instructionLines = null,
        int lineSpacing = 12, int diagnosticsLineCount = 7, bool showDiagnosticsAndHints = false)
    {
        if (!DemoUiScale.IsValid(uiScalePercent))
        {
            throw new ArgumentOutOfRangeException(nameof(uiScalePercent),
                "A escala da interface deve estar entre 75 e 150, em passos de 5.");
        }

        ShowDiagnosticsAndHints = showDiagnosticsAndHints;
        Array.Fill(_entries, DemoHotbarEntry.Empty);
        _entriesView = Array.AsReadOnly(_entries);
        HotbarSelection = new SlotSelection(DemoHotbarContent.SlotCount);
        UiScale = UiScaleTransform.FromPercent(uiScalePercent);
        UiScalePercent = uiScalePercent;
        UiScaleText = FormatScale(uiScalePercent);
        Point logicalSize = UiScale.GetLogicalSize(internalSize);
        HudLayout = instructionLines is null
            ? DemoHudLayout.Create(logicalSize)
            : DemoHudLayout.Create(logicalSize, instructionLines, lineSpacing, diagnosticsLineCount);
        ResetHotbarPlacementCore();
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
        PointerPosition = null;
        ResetHotbarPlacementCore();
        RebuildPanels();
    }

    /// <summary>
    /// Recalcula a posição e a opacidade da hotbar para o estado atual da cena. Fora do jogo
    /// (sem jogador visível) ou com a barra travada, ela permanece na base. A escolha de subir
    /// usa histerese para não oscilar no limiar; a geometria levantada fica no topo da tela
    /// (ou logo abaixo do cabeçalho de dicas/diagnósticos quando visível).
    /// </summary>
    public void UpdateHotbarPlacement(Rectangle? playerLogicalBounds, bool lockToolbar,
        bool hintsVisible, bool diagnosticsVisible)
    {
        Rectangle baseBounds = HudLayout.HotbarBounds;
        SlotGridLayout baseLayout = HudLayout.HotbarLayout;
        if (playerLogicalBounds is not Rectangle player)
        {
            SetHotbarPlacement(baseBounds, baseLayout, raised: false, opacity: 1f);
            return;
        }

        if (lockToolbar)
        {
            float opacity = DemoHotbarPlacement.Opacity(player, baseBounds, lockToolbar: true);
            SetHotbarPlacement(baseBounds, baseLayout, raised: false, opacity: opacity);
            return;
        }

        bool raise = DemoHotbarPlacement.ShouldRaise(player, baseBounds, lockToolbar: false, IsHotbarRaised);
        if (!raise)
        {
            SetHotbarPlacement(baseBounds, baseLayout, raised: false, opacity: 1f);
            return;
        }

        Rectangle raisedBounds = DemoHotbarPlacement.RaisedBounds(HudLayout, hintsVisible, diagnosticsVisible);
        if (raisedBounds == baseBounds)
        {
            SetHotbarPlacement(baseBounds, baseLayout, raised: false, opacity: 1f);
            return;
        }

        if (_raisedHotbarLayout is null || _raisedHotbarBounds != raisedBounds)
        {
            _raisedHotbarBounds = raisedBounds;
            _raisedHotbarLayout = new SlotGridLayout(
                new Point(raisedBounds.X + DemoHudLayout.HotbarPadding, raisedBounds.Y + DemoHudLayout.HotbarPadding),
                baseLayout.SlotSize, baseLayout.Gap, baseLayout.Columns, baseLayout.Count);
        }

        SetHotbarPlacement(raisedBounds, _raisedHotbarLayout, raised: true, opacity: 1f);
    }

    private void ResetHotbarPlacementCore()
    {
        HotbarLayout = HudLayout.HotbarLayout;
        HotbarBounds = HudLayout.HotbarBounds;
        IsHotbarRaised = false;
        HotbarOpacity = 1f;
        _raisedHotbarLayout = null;
        _raisedHotbarBounds = default;
    }

    private void SetHotbarPlacement(Rectangle bounds, SlotGridLayout layout, bool raised, float opacity)
    {
        bool changed = HotbarBounds != bounds || !ReferenceEquals(HotbarLayout, layout) || IsHotbarRaised != raised;
        HotbarBounds = bounds;
        HotbarLayout = layout;
        IsHotbarRaised = raised;
        HotbarOpacity = opacity;
        if (changed) HoveredHotbarIndex = -1;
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

    public void ClearInventory()
    {
        for (int i = 0; i < _entries.Length; i++) _entries[i] = default;
        _inventory = null;
        _catalog = null;
        _inventoryRevision = -1;
        UpdateHover(null);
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
        HoveredHotbarIndex = IsSleepPromptOpen || IsMenuOpen || cursor is null
            ? -1 : HotbarLayout.HitTest(cursor.Value);
    }

    /// <summary>Mantém o hover restrito à hotbar para consumidores que não usam menu.</summary>
    public void UpdateHotbarHover(Point? cursor)
    {
        PointerPosition = cursor;
        HoveredHotbarIndex = cursor.HasValue ? HotbarLayout.HitTest(cursor.Value) : -1;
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

    /// <summary>Reserva a interação modal para o menu do jogador.</summary>
    public bool OpenMenu()
    {
        if (IsMenuOpen || IsSleepPromptOpen)
        {
            return false;
        }

        IsMenuOpen = true;
        HoveredHotbarIndex = -1;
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
        return true;
    }

    /// <summary>Inverte a apresentação de diagnósticos/dicas no menu; não mexe no estado salvo.</summary>
    public bool ToggleDiagnosticsAndHints()
    {
        ShowDiagnosticsAndHints = !ShowDiagnosticsAndHints;
        return ShowDiagnosticsAndHints;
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

    private void RebuildPanels()
    {
        Point size = HudLayout.LogicalSize;
        int sleepWidth = Math.Min(SleepPromptWidth, size.X - 16);
        SleepPromptBounds = new Rectangle((size.X - sleepWidth) / 2,
            (size.Y - SleepPromptHeight) / 2, sleepWidth, SleepPromptHeight);
    }

    private static string FormatScale(int percent) =>
        string.Create(CultureInfo.InvariantCulture, $"{percent}%");
}
