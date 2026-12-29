using System.Globalization;
using CCChaos.Engine.Rendering;
using CCChaos.Game.Farming;
using CCChaos.Game.Calendar;
using CCChaos.Game.Fishing;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace CCChaos.Game;

internal sealed partial class DemoGame
{
    private const int NoMenuTarget = -1;
    private const int CloseMenuTarget = 10;
    private const int OrganizeTarget = 11;
    private const int TrashTarget = 12;
    private const int ScrollUpTarget = 13;
    private const int ScrollDownTarget = 14;
    private const int ConfirmTarget = 15;
    private const int CancelTarget = 16;
    private const int TitleTarget = 17;
    private const int DesktopTarget = 18;
    private const int SlotTarget = 32;
    private const int RowTarget = 80;
    private const int DecreaseTarget = 120;
    private const int IncreaseTarget = 160;

    private static readonly TitleKey[] Options =
    [
        TitleKey.MenuLanguage, TitleKey.MenuSound, TitleKey.MenuMusic, TitleKey.MenuEffects,
        TitleKey.MenuMute, TitleKey.MenuDisplay, TitleKey.MenuScale, TitleKey.MenuZoom,
        TitleKey.MenuSize, TitleKey.MenuHints, TitleKey.MenuFlashes, TitleKey.MenuSnow,
        TitleKey.MenuAutoRun, TitleKey.MenuLockToolbar, TitleKey.MenuControls, TitleKey.MenuBindings,
    ];

    private readonly PlayerMenuState _playerMenu = new();
    private TitleText _interfaceText = null!;
    private Texture2D _playerMenuAtlas = null!;
    private Texture2D _shippingSummaryAtlas = null!;
    private Texture2D _hudCardAtlas = null!;
    private KeyboardState _playerMenuKeys;
    private bool _menuLeftDown;
    private bool _menuWaitForPointerRelease;
    private int _worldZoom;
    private PlayerMenuPreferences? _menuPreferences;
    private string _playerMenuDate = "";
    private long _lastMenuDay = -1;
    private string? _lastMenuLanguage;
    private DemoAudioSettings? _lastMenuAudio;
    private int _lastMenuScale;
    private int _lastMenuZoom;
    private ScalingMode _lastMenuMode;
    private int _lastMenuSnow;
    private bool _lastMenuHints;
    private bool _lastMenuFlashes;
    private bool _lastMenuAutoRun;
    private bool _lastMenuLockToolbar;
    private string? _optionTextCache;
    private readonly string[] _optionValues = new string[Options.Length];
    private bool AutoRunEnabled => _menuPreferences?.AutoRun ?? true;
    private bool LockToolbarEnabled => _menuPreferences?.LockToolbar ?? false;

    internal bool IsPlayerMenuOpen => _uiState.IsMenuOpen;
    internal long MenuWorldTicks => _simulationClock.WorldTicks;
    internal PlayerMenuPage MenuPage => _playerMenu.Page;

    internal bool MenuFixtureHasSave => File.Exists(_saveStore.FilePath);
    internal bool PlayerMenuItemHeld => !_playerMenu.Items.Held.IsEmpty;

    internal void PreparePlayerMenuSample(int sample)
    {
        switch (sample)
        {
            case 0:
                ChangeTitleTestLayout(150, -157);
                _playerMenu.Reflow(_uiState.LogicalSize);
                _worldZoom = 200;
                ((DemoScene)_scenes.Current!).Camera.Zoom = 2f;
                break;
            case 1:
                _playerMenu.SelectPage(PlayerMenuPage.Inventory);
                ActivateMenuTarget(SlotTarget + 4);
                _playerMenu.Pointer = _playerMenu.Layout.Slot(5).Center;
                break;
            case 3:
                _playerMenu.ResetCapture();
                _playerMenu.Pointer = _playerMenu.Layout.Slot(4).Center;
                break;
            case 4:
                _playerMenu.SelectPage(PlayerMenuPage.Options);
                _playerMenu.Scroll.Move(11, Options.Length, _playerMenu.Layout.VisibleRows);
                break;
            case 5:
                _playerMenu.SelectPage(PlayerMenuPage.Exit);
                ActivateMenuTarget(TitleTarget);
                break;
            case 6:
                ActivateMenuTarget(CancelTarget);
                _playerMenu.SelectPage(PlayerMenuPage.Options);
                AdjustPlayerMenuOption(0, 1);
                _playerMenu.SelectPage(PlayerMenuPage.Inventory);
                break;
            case 7:
                ChangeTitleTestLayout(100, 0);
                _playerMenu.Reflow(_uiState.LogicalSize);
                _worldZoom = _configuration.WorldZoomPercent;
                ((DemoScene)_scenes.Current!).Camera.Zoom = _worldZoom / 100f;
                _playerMenu.SelectPage(PlayerMenuPage.Options);
                AdjustPlayerMenuOption(0, 1);
                _playerMenu.SelectPage(PlayerMenuPage.Inventory);
                break;
        }
    }

    private void LoadPlayerMenu()
    {
        _interfaceText = new TitleText(Path.Combine(AppContext.BaseDirectory, "Content", "Localization", "title-text.json"));
        _interfaceText.ValidateGlyphs(_font!);
        _playerMenuAtlas = Content.Load<Texture2D>("Sprites/UI/PlayerMenu");
        if (_playerMenuAtlas.Width != 192 || _playerMenuAtlas.Height != 160)
            throw new InvalidDataException("Atlas do menu do jogador fora das dimensões esperadas.");
        _shippingSummaryAtlas = Content.Load<Texture2D>(ShippingSummaryAtlas.TextureAsset);
        if (_shippingSummaryAtlas.Width != ShippingSummaryAtlas.TextureWidth
            || _shippingSummaryAtlas.Height != ShippingSummaryAtlas.TextureHeight)
            throw new InvalidDataException("Atlas do resumo de remessas fora das dimensões esperadas.");
        _hudCardAtlas = Content.Load<Texture2D>(HudCardAtlas.TextureAsset);
        if (_hudCardAtlas.Width != HudCardAtlas.TextureWidth
            || _hudCardAtlas.Height != HudCardAtlas.TextureHeight)
            throw new InvalidDataException("Atlas do cartão superior do HUD fora das dimensões esperadas.");
        _worldZoom = _configuration.WorldZoomPercent;
    }

    private void OpenPlayerMenu()
    {
        if (!_uiState.OpenMenu()) return;
        _playerMenu.Open(_uiState.LogicalSize);
        _optionTextCache = null;
        RefreshPlayerMenuDate();
        _menuLeftDown = _mouseSource.IsLeftDown;
        _menuWaitForPointerRelease = _mouseSource.IsLeftDown || _mouseSource.IsRightDown;
        _playerMenuKeys = ReadMenuKeyboard();
        RefreshMenuOptions();
        _audio!.PlayInteraction();
    }

    private void ClosePlayerMenu()
    {
        _playerMenu.ResetCapture();
        _playerMenu.Prompt = PlayerMenuPrompt.None;
        _uiState.CloseMenu();
    }

    private void CancelPlayerMenu()
    {
        if (_playerMenu.Prompt != PlayerMenuPrompt.None)
        {
            _playerMenu.Prompt = PlayerMenuPrompt.None;
            return;
        }
        _audio!.PlayInteraction();
        ClosePlayerMenu();
    }

    private KeyboardState ReadMenuKeyboard() =>
        _titleDiagnostics?.PlayerMenu?.KeyState ?? (_titleDiagnostics is null ? Keyboard.GetState() : default);

    private bool JustPressed(KeyboardState current, Keys key) =>
        current.IsKeyDown(key) && _playerMenuKeys.IsKeyUp(key);

    private void DisarmPlayerMenuPointer()
    {
        if (!_uiState.IsMenuOpen) return;
        _playerMenu.ResetCapture();
        if (_playerMenu.Prompt == PlayerMenuPrompt.Discard) _playerMenu.Prompt = PlayerMenuPrompt.None;
        _menuWaitForPointerRelease = true;
    }

    private void UpdatePlayerMenu(bool opened, Point? cursor, bool active)
    {
        KeyboardState keys = active ? ReadMenuKeyboard() : default;
        if (!active || opened)
        {
            if (!active) DisarmPlayerMenuPointer();
            _playerMenuKeys = keys;
            _menuLeftDown = _mouseSource.IsLeftDown;
            return;
        }

        _playerMenu.Reflow(_uiState.LogicalSize);
        if (_titleDiagnostics?.PlayerMenu?.ShowingSamples != true) _playerMenu.Pointer = cursor;
        bool left = _mouseSource.IsLeftDown;
        if (_menuWaitForPointerRelease)
        {
            _menuWaitForPointerRelease = left || _mouseSource.IsRightDown;
            _menuLeftDown = false;
            if (_menuWaitForPointerRelease) cursor = null;
        }
        int target = cursor is Point point ? MenuTarget(point) : NoMenuTarget;
        if (_mouseSource.WasLeftPressed)
        {
            _menuPressWithHeld = !_playerMenu.Items.Held.IsEmpty;
            _playerMenu.PressButton(target);
            if (IsSlotTarget(target))
            {
                int slot = target - SlotTarget;
                if (!_menuPressWithHeld) _uiState.SelectHotbar(slot);
                _playerMenu.PressSlot(_farming!.Inventory, _farming.Items, slot);
            }
        }
        if (!left && _menuLeftDown)
        {
            int clicked = _playerMenu.ReleaseButton(target);
            bool hadDrag = _playerMenu.Items.Held is { IsEmpty: false };
            bool moved = _playerMenu.ReleaseSlot(_farming!.Inventory, _farming.Items,
                clicked < 0 && IsSlotTarget(target) ? target - SlotTarget : -1);
            if (moved) MenuInventoryChanged();
            else if (clicked >= 0 && (!IsSlotTarget(clicked) || hadDrag && _menuPressWithHeld))
                ActivateMenuTarget(clicked);
            else if (target == TrashTarget && hadDrag && clicked < 0)
                ActivateMenuTarget(TrashTarget);
            else if (hadDrag && _playerMenu.Prompt == PlayerMenuPrompt.None
                && _playerMenu.Layout.IsOutsideMenu(cursor))
                DropHeldItemOutsideMenu();
        }
        if (_mouseSource.WasRightPressed && IsSlotTarget(target))
        {
            int index = target - SlotTarget;
            _playerMenu.Focus = index;
            if (_playerMenu.Items.Transfer(_farming!.Inventory, _farming.Items, index, single: true))
                MenuInventoryChanged();
        }
        _menuLeftDown = left;
        if (_playerMenu.Prompt == PlayerMenuPrompt.None)
        {
            int count = MenuRowCount();
            if (count > 0 && cursor is Point wheelPoint && _playerMenu.Layout.Body.Contains(wheelPoint))
                _playerMenu.Scroll.Move(-_mouseSource.WheelDelta / 120, count, _playerMenu.Layout.VisibleRows);
        }
        if (_showTitle || !_uiState.IsMenuOpen)
        {
            _playerMenuKeys = keys;
            return;
        }
        HandleMenuKeys(keys);
        _playerMenuKeys = keys;
    }
    private bool _menuPressWithHeld;

    private bool IsSlotTarget(int target) =>
        target >= SlotTarget && target < SlotTarget + _farming!.Inventory.Slots.Count;

    private void HandleMenuKeys(KeyboardState keys)
    {
        bool enter = JustPressed(keys, Keys.Enter);
        bool right = JustPressed(keys, Keys.Right), left = JustPressed(keys, Keys.Left);
        bool down = JustPressed(keys, Keys.Down), up = JustPressed(keys, Keys.Up);
        if (_playerMenu.Prompt != PlayerMenuPrompt.None)
        {
            if (left || right || JustPressed(keys, Keys.Tab)) _playerMenu.Focus = _playerMenu.Focus == 0 ? 1 : 0;
            if (enter) ActivateMenuTarget(_playerMenu.Focus == 0 ? ConfirmTarget : CancelTarget);
            return;
        }
        if (JustPressed(keys, Keys.Tab))
        {
            _playerMenu.StepPage(keys.IsKeyDown(Keys.LeftShift) || keys.IsKeyDown(Keys.RightShift) ? -1 : 1);
            _audio!.PlayInteraction();
            return;
        }

        int delta = down || right ? 1 : up || left ? -1 : 0;
        int count = MenuRowCount();
        switch (_playerMenu.Page)
        {
            case PlayerMenuPage.Inventory:
                int selected = _playerMenu.Focus >= 0 ? _playerMenu.Focus : _uiState.HotbarSelection.Index;
                if (left || right) _playerMenu.Focus = Math.Clamp(selected + delta, 0, _farming!.Inventory.Slots.Count - 1);
                if (enter) _uiState.SelectHotbar(selected);
                if (JustPressed(keys, Keys.Space)) ActivateMenuTarget(SlotTarget + selected);
                break;
            case PlayerMenuPage.Options:
                if (left || right)
                {
                    if (_playerMenu.Focus >= 0) AdjustPlayerMenuOption(_playerMenu.Focus, delta);
                }
                else if (enter && _playerMenu.Focus >= 0) AdjustPlayerMenuOption(_playerMenu.Focus, 1);
                else if (delta != 0) FocusMenuRow(delta, count);
                break;
            case PlayerMenuPage.Exit:
                if (delta != 0) _playerMenu.Focus = _playerMenu.Focus == 0 ? 1 : 0;
                if (enter && _playerMenu.Focus >= 0) ActivateMenuTarget(_playerMenu.Focus == 0 ? TitleTarget : DesktopTarget);
                break;
            case PlayerMenuPage.Map:
                if (delta != 0) _playerMenu.Focus = Math.Clamp(_playerMenu.Focus + delta, 0, PlayerMenuMap.Landmarks.Length - 1);
                break;
            default:
                if (count > 0 && delta != 0) FocusMenuRow(delta, count);
                if (_playerMenu.Page == PlayerMenuPage.Collections && enter && _playerMenu.Focus >= 0)
                    _playerMenu.Category = _playerMenu.Focus;
                break;
        }
    }

    private void FocusMenuRow(int delta, int count)
    {
        _playerMenu.Focus = Math.Clamp(_playerMenu.Focus + delta, 0, count - 1);
        _playerMenu.Scroll.Reveal(_playerMenu.Focus, count, _playerMenu.Layout.VisibleRows);
    }

    private int MenuRowCount() => _playerMenu.Page switch
    {
        PlayerMenuPage.Social => _npcRoster?.Actors.Count ?? 0,
        PlayerMenuPage.Collections => 8,
        PlayerMenuPage.Options => Options.Length,
        _ => 0,
    };

    private int MenuTarget(Point point)
    {
        PlayerMenuLayout layout = _playerMenu.Layout;
        if (_playerMenu.Prompt != PlayerMenuPrompt.None)
        {
            if (layout.Confirm(0).Contains(point)) return ConfirmTarget;
            if (layout.Confirm(1).Contains(point) || layout.Close.Contains(point)) return CancelTarget;
            return NoMenuTarget;
        }
        if (layout.Close.Contains(point)) return CloseMenuTarget;
        for (int i = 0; i < PlayerMenuLayout.PageCount; i++)
            if (layout.Tab(i).Contains(point)) return i;
        if (_playerMenu.Page == PlayerMenuPage.Inventory)
        {
            int slot = layout.SlotAt(point);
            if (slot >= 0 && slot < _farming!.Inventory.Slots.Count) return SlotTarget + slot;
            if (layout.Organize.Contains(point)) return OrganizeTarget;
            if (layout.Trash.Contains(point)) return TrashTarget;
        }
        if (_playerMenu.Page == PlayerMenuPage.Exit)
        {
            if (layout.ExitButton(0).Contains(point)) return TitleTarget;
            if (layout.ExitButton(1).Contains(point)) return DesktopTarget;
        }

        int count = MenuRowCount();
        if (count <= 0) return NoMenuTarget;
        if (layout.ScrollUp.Contains(point)) return ScrollUpTarget;
        if (layout.ScrollDown.Contains(point)) return ScrollDownTarget;
        for (int i = 0; i < layout.VisibleRows && _playerMenu.Scroll.First + i < count; i++)
        {
            Rectangle row = layout.ListRow(i);
            if (!row.Contains(point)) continue;
            int index = _playerMenu.Scroll.First + i;
            if (_playerMenu.Page == PlayerMenuPage.Options)
            {
                if (point.X >= row.Right - 19) return IncreaseTarget + index;
                if (point.X >= row.Right - 94 && point.X < row.Right - 74) return DecreaseTarget + index;
            }
            return RowTarget + index;
        }
        return NoMenuTarget;
    }

    private void ActivateMenuTarget(int target)
    {
        if ((uint)target < PlayerMenuLayout.PageCount)
        {
            _playerMenu.SelectPage((PlayerMenuPage)target);
            _audio!.PlayInteraction();
            return;
        }
        if (IsSlotTarget(target))
        {
            int index = target - SlotTarget;
            _playerMenu.Focus = index;
            if (_playerMenu.Items.Held.IsEmpty && TryHandleFishingEquipmentSlot(index)) return;
            if (_playerMenu.Items.Transfer(_farming!.Inventory, _farming.Items, index, single: false))
                MenuInventoryChanged();
            else if (_playerMenu.Items.Held.IsEmpty) _uiState.SelectHotbar(index);
            return;
        }
        switch (target)
        {
            case CloseMenuTarget: CancelPlayerMenu(); return;
            case OrganizeTarget:
                if (_playerMenu.Items.Organize(_farming!.Inventory, _farming.Items)) MenuInventoryChanged();
                return;
            case TrashTarget:
                if (_playerMenu.Items.Held.IsEmpty) return;
                _playerMenu.ProtectedItem = _farming!.Items.Get(_playerMenu.Items.Held.ItemId!).UsesSingleSlot;
                if (!_playerMenu.ProtectedItem) OpenMenuPrompt(PlayerMenuPrompt.Discard);
                return;
            case ScrollUpTarget:
            case ScrollDownTarget:
                _playerMenu.Scroll.Move(target == ScrollUpTarget ? -1 : 1, MenuRowCount(), _playerMenu.Layout.VisibleRows);
                return;
            case TitleTarget when _profiles is not null: OpenMenuPrompt(PlayerMenuPrompt.Title); return;
            case DesktopTarget: OpenMenuPrompt(PlayerMenuPrompt.Desktop); return;
            case CancelTarget: _playerMenu.Prompt = PlayerMenuPrompt.None; return;
            case ConfirmTarget:
                PlayerMenuPrompt prompt = _playerMenu.Prompt;
                _playerMenu.Prompt = PlayerMenuPrompt.None;
                if (prompt == PlayerMenuPrompt.Title) _playerMenu.Error = !ReturnToTitle();
                else if (prompt == PlayerMenuPrompt.Desktop) { ClosePlayerMenu(); Exit(); }
                else if (prompt == PlayerMenuPrompt.Discard && _playerMenu.Items.Discard(_farming!.Items)) MenuInventoryChanged();
                return;
        }
        if (target >= IncreaseTarget) AdjustPlayerMenuOption(target - IncreaseTarget, 1);
        else if (target >= DecreaseTarget) AdjustPlayerMenuOption(target - DecreaseTarget, -1);
        else if (target >= RowTarget)
        {
            _playerMenu.Focus = target - RowTarget;
            if (_playerMenu.Page == PlayerMenuPage.Collections) _playerMenu.Category = _playerMenu.Focus;
            if (_playerMenu.Page == PlayerMenuPage.Options) AdjustPlayerMenuOption(_playerMenu.Focus, 1);
        }
    }

    private void OpenMenuPrompt(PlayerMenuPrompt prompt)
    {
        _playerMenu.Prompt = prompt;
        _playerMenu.Focus = 1;
        if (prompt != PlayerMenuPrompt.Discard) _playerMenu.ResetCapture();
    }

    /// <summary>
    /// Ação contextual de inventário para equipamento de pesca: equipa a vara selecionada ou
    /// acopla/desacopla isca e acessório compatíveis sem consumir o item. Retorna false para
    /// itens comuns, preservando a transferência normal entre slots.
    /// </summary>
    private bool TryHandleFishingEquipmentSlot(int index)
    {
        if (_fishingCatalog is null || index < 0 || index >= _farming!.Inventory.Slots.Count) return false;
        InventorySlot slot = _playerMenu.Items.Read(_farming!.Inventory, index);
        if (slot.IsEmpty || !_farming.Items.TryGet(slot.ItemId!, out ItemDefinition? item) || item is null)
            return false;
        switch (item.Category)
        {
            case ItemCategory.FishingRod:
            {
                if (!_fishingCatalog.TryGetRod(item.Id, out FishingRodDefinition? rod) || rod is null)
                {
                    Notify(_interfaceText[TitleKey.FishingNoRod]);
                    return true;
                }
                if (!_fishing.TryEquipRod(item.Id, _fishingCatalog))
                {
                    Notify(_interfaceText[TitleKey.FishingEquipmentIncompatible]);
                    return true;
                }
                Notify(string.Format(CultureInfo.InvariantCulture,
                    _interfaceText[TitleKey.FishingEquippedRodFormat], item.DisplayName));
                MenuInventoryChanged();
                return true;
            }
            case ItemCategory.Bait:
            {
                if (!_fishingCatalog.TryGetBait(item.Id, out FishingBaitDefinition? bait) || bait is null)
                    return false;
                if (string.Equals(_fishing.AttachedBaitItemId, item.Id, StringComparison.Ordinal))
                {
                    _fishing.DetachBait();
                    Notify(_interfaceText[TitleKey.FishingEquipmentDetached]);
                    MenuInventoryChanged();
                    return true;
                }
                if (!_fishing.TryAttachBait(item.Id, _fishingCatalog))
                {
                    Notify(_interfaceText[TitleKey.FishingEquipmentIncompatible]);
                    return true;
                }
                Notify(string.Format(CultureInfo.InvariantCulture,
                    _interfaceText[TitleKey.FishingBaitAttachedFormat], item.DisplayName));
                MenuInventoryChanged();
                return true;
            }
            case ItemCategory.FishingTackle:
            {
                if (!_fishingCatalog.TryGetTackle(item.Id, out FishingTackleDefinition? tackle)
                    || tackle is null) return false;
                if (string.Equals(_fishing.AttachedTackleItemId, item.Id, StringComparison.Ordinal))
                {
                    _fishing.DetachTackle();
                    Notify(_interfaceText[TitleKey.FishingEquipmentDetached]);
                    MenuInventoryChanged();
                    return true;
                }
                if (!_fishing.TryAttachTackle(item.Id, _fishingCatalog))
                {
                    Notify(_interfaceText[TitleKey.FishingEquipmentIncompatible]);
                    return true;
                }
                Notify(string.Format(CultureInfo.InvariantCulture,
                    _interfaceText[TitleKey.FishingTackleAttachedFormat], item.DisplayName));
                MenuInventoryChanged();
                return true;
            }
            default:
                return false;
        }
    }

    /// <summary>
    /// Larga a pilha segurada numa célula livre próxima ao jogador. A remoção do inventário só
    /// é publicada depois de encontrar o destino e confirmar a retirada; se algo falhar, a pilha
    /// permanece no cursor.
    /// </summary>
    private bool DropHeldItemOutsideMenu()
    {
        InventorySlot held = _playerMenu.Items.Held;
        if (held.IsEmpty || _farming is null) return false;
        ItemDefinition item = _farming.Items.Get(held.ItemId!);
        if (item.UsesSingleSlot || item.IsBackpack)
        {
            _playerMenu.ProtectedItem = true;
            return false;
        }
        if (_scenes.Current is not DemoScene scene || !scene.TryFindDropTile(out Point tile)) return false;
        if (!_playerMenu.Items.TryTakeHeldForDrop(_farming.Items, out InventorySlot dropped)) return false;
        scene.SpawnDroppedItem(tile, dropped);
        MenuInventoryChanged();
        return true;
    }

    private void MenuInventoryChanged()
    {
        _playerMenu.ProtectedItem = false;
        if (_playerMenu.Items.Held.IsEmpty && _farming!.Inventory.ToolReconciliationPending)
            _farming.ReconcileLegacyTools();
        _uiState.RefreshInventory(_farming!.Inventory, _farming.Items);
        _audio!.PlayInteraction();
    }

    private void AdjustPlayerMenuOption(int index, int direction)
    {
        if ((uint)index >= Options.Length) return;
        _playerMenu.Focus = index;
        var current = new PlayerMenuPreferences(_uiState.UiScalePercent, _worldZoom, _renderer!.ScalingMode,
            _uiState.ShowDiagnosticsAndHints, _uiState.LightFlashes, _uiState.SnowOpacity, _menuPreferences?.Audio)
        {
            AutoRun = AutoRunEnabled,
            LockToolbar = LockToolbarEnabled,
        };
        DemoAudioSettings audio = _audio!.Settings;
        string language = _interfaceText.Language;
        PlayerMenuPreferences next = Options[index] switch
        {
            TitleKey.MenuMusic => current with { Audio = audio with { MusicVolume = Math.Clamp(audio.MusicVolume + .1f * direction, 0, 1) } },
            TitleKey.MenuEffects => current with { Audio = audio with { EffectsVolume = Math.Clamp(audio.EffectsVolume + .1f * direction, 0, 1) } },
            TitleKey.MenuMute => current with { Audio = audio with { Muted = !audio.Muted } },
            TitleKey.MenuScale => current with { UiScale = Math.Clamp(current.UiScale + direction * DemoUiScale.Step, 75, 150) },
            TitleKey.MenuZoom => current with { Zoom = Math.Clamp(current.Zoom + 5 * direction, 75, 200) },
            TitleKey.MenuSize => current with { Presentation = current.Presentation == ScalingMode.Integer ? ScalingMode.Fit : ScalingMode.Integer },
            TitleKey.MenuHints => current with { Hints = !current.Hints },
            TitleKey.MenuFlashes => current with { Flashes = !current.Flashes },
            TitleKey.MenuSnow => current with { SnowOpacity = Math.Clamp(current.SnowOpacity + direction * 10, 0, 100) },
            TitleKey.MenuAutoRun => current with { AutoRun = !current.AutoRun },
            TitleKey.MenuLockToolbar => current with { LockToolbar = !current.LockToolbar },
            _ => current,
        };
        if (Options[index] == TitleKey.MenuLanguage) language = language == "en" ? "pt-BR" : "en";
        if (current == next && language == _interfaceText.Language) return;
        try
        {
            if (_profiles?.SavePreferences(new LocalProfiles.Preferences(language) { Menu = next }) == false)
                throw new IOException("Preferências indisponíveis.");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _optionTextCache = _interfaceText[TitleKey.MenuPreferencesFailed];
            return;
        }

        _menuPreferences = next;
        _interfaceText.SetLanguage(language);
        RefreshPlayerMenuDate();
        RefreshEconomyHud();
        ApplyMenuPreferences(next);
        if (audio != next.Audio && next.Audio is not null && current.Audio != next.Audio) _audio.Apply(next.Audio);
        _optionTextCache = null;
        RefreshMenuOptions();
        RefreshAudioText();
        _audio.PlayInteraction();
    }

    private void ApplyMenuPreferences(PlayerMenuPreferences preferences)
    {
        _worldZoom = preferences.Zoom;
        _renderer!.ScalingMode = preferences.Presentation;
        _uiState.ApplyMenuPreferences(preferences.Hints, preferences.Flashes, preferences.SnowOpacity);
        if (_uiState.UiScalePercent != preferences.UiScale)
        {
            if (_resourceCatalog is not null) RebuildUiScale(preferences.UiScale);
            else
            {
                Point logical = UiScaleTransform.FromPercent(preferences.UiScale).GetLogicalSize(InternalSize);
                _uiState.ApplyLayout(DemoHudLayout.Create(logical, [], _font!.LineSpacing, 0), preferences.UiScale);
            }
            _playerMenu.Reflow(_uiState.LogicalSize);
        }
        if (_scenes.Current is DemoScene scene) scene.Camera.Zoom = _worldZoom / 100f;
    }

    private void RefreshPlayerMenuDate()
    {
        long day = GameCalendar.DayIndex(_simulationClock.WorldTicks);
        if (_lastMenuDay == day && _lastMenuLanguage == _interfaceText.Language) return;
        _lastMenuDay = day;
        _lastMenuLanguage = _interfaceText.Language;
        _playerMenuDate = _interfaceText.Date(GameDate.FromDayIndex(day));
    }

    private void RefreshMenuOptions()
    {
        DemoAudioSettings settings = _audio!.Settings;
        if (_optionValues[0] == _interfaceText.Language && _lastMenuAudio == settings && _lastMenuScale == _uiState.UiScalePercent
            && _lastMenuZoom == _worldZoom && _lastMenuMode == _renderer!.ScalingMode && _lastMenuSnow == _uiState.SnowOpacity
            && _lastMenuHints == _uiState.ShowDiagnosticsAndHints && _lastMenuFlashes == _uiState.LightFlashes
            && _lastMenuAutoRun == AutoRunEnabled && _lastMenuLockToolbar == LockToolbarEnabled)
            return;

        _lastMenuAudio = settings;
        _lastMenuScale = _uiState.UiScalePercent;
        _lastMenuZoom = _worldZoom;
        _lastMenuMode = _renderer!.ScalingMode;
        _lastMenuSnow = _uiState.SnowOpacity;
        _lastMenuHints = _uiState.ShowDiagnosticsAndHints;
        _lastMenuFlashes = _uiState.LightFlashes;
        _lastMenuAutoRun = AutoRunEnabled;
        _lastMenuLockToolbar = LockToolbarEnabled;
        _optionValues[0] = _interfaceText.Language;
        _optionValues[2] = FormattableString.Invariant($"{settings.MusicVolume:P0}");
        _optionValues[3] = FormattableString.Invariant($"{settings.EffectsVolume:P0}");
        _optionValues[4] = MenuToggle(settings.Muted);
        _optionValues[6] = _uiState.UiScaleText;
        _optionValues[7] = FormattableString.Invariant($"{_worldZoom}%");
        _optionValues[8] = _interfaceText[_renderer!.ScalingMode == ScalingMode.Integer ? TitleKey.MenuInteger : TitleKey.MenuFit];
        _optionValues[9] = MenuToggle(_uiState.ShowDiagnosticsAndHints);
        _optionValues[10] = MenuToggle(_uiState.LightFlashes);
        _optionValues[11] = FormattableString.Invariant($"{_uiState.SnowOpacity}%");
        _optionValues[12] = MenuToggle(AutoRunEnabled);
        _optionValues[13] = MenuToggle(LockToolbarEnabled);
    }

    private string MenuToggle(bool value) => _interfaceText[value ? TitleKey.MenuOn : TitleKey.MenuOff];
}
