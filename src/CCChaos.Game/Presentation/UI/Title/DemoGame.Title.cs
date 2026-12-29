using CCChaos.Engine.Rendering;
using CCChaos.Engine.Persistence;
using CCChaos.Game.Combat;
using CCChaos.Game.Resources;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Input;

namespace CCChaos.Game;

internal sealed partial class DemoGame
{
    private readonly LocalProfiles? _profiles;
    private readonly TitleDiagnostics? _titleDiagnostics;
    private TitleScreen? _title;
    private DemoAudio? _titleAudio;
    private DemoAudioSettings _menuAudioSettings = null!;
    private LocalProfiles.Slot? _selectedSlot;
    private PlayerProfile? _playerProfile;
    private ResourceCatalog? _resourceCatalog;
    private bool _newSlot;
    private bool _showTitle;
    private bool _textInputAttached;
    private Action? _titleFeedback;

    private Point InternalSize => new(_configuration.Rendering.InternalWidth, _configuration.Rendering.InternalHeight);

    private void OpenInitialTitle()
    {
        TitleText text = _interfaceText;
        try
        {
            LocalProfiles.Preferences? preferences = _profiles!.ReadPreferences(ignoreCorrupt: true);
            text.SetLanguage(preferences?.Language);
            _menuPreferences = preferences?.Menu;
            if (_menuPreferences is not null) ApplyMenuPreferences(_menuPreferences);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        _title = new TitleScreen(Content, _font!, _playerAssets!, _profiles!, text);
        _menuAudioSettings = _menuPreferences?.Audio ?? _configuration.Audio;
        _titleAudio = DemoAudio.Load(Content, _menuAudioSettings, titleOnly: true);
        _titleFeedback = () => _titleAudio!.PlayInteraction();
        _showTitle = true;
        _title.Reset();
        AttachTitleInput();
    }

    private void AttachTitleInput()
    {
        if (_textInputAttached) return;
        Window.TextInput += OnTitleTextInput;
        _textInputAttached = true;
    }

    private void DetachTitleInput()
    {
        if (!_textInputAttached) return;
        Window.TextInput -= OnTitleTextInput;
        _textInputAttached = false;
    }

    private void OnTitleTextInput(object? sender, TextInputEventArgs args)
    {
        if (_showTitle && IsActive && _titleDiagnostics is null) _title!.TextInput(args.Character);
    }

    private void UpdateTitle(GameTime time)
    {
        TitleScreen title = _title!;
        _titleAudio!.SetActive(IsActive);
        KeyboardState keys = IsActive && _titleDiagnostics is null ? Keyboard.GetState() : default;
        if (JustPressed(keys, Keys.F2))
            _renderer!.ScalingMode = _renderer.ScalingMode == ScalingMode.Integer ? ScalingMode.Fit : ScalingMode.Integer;
        if (IsActive) UpdateTitleAudio(keys);
        _playerMenuKeys = keys;
        if (title.LoadingDrawn && title.Pending is TitleRequest request)
        {
            StartTitleGame(request);
            return;
        }

        Point logicalSize = _uiState.UiScale.GetLogicalSize(InternalSize);
        Point? cursor = IsPresentationLayoutCurrent() && TryGetLogicalCursor(out Point point) ? point : null;
        title.Update(time.ElapsedGameTime, logicalSize, keys, cursor, _mouseSource.IsLeftDown,
            _mouseSource.WheelDelta, IsActive, _titleFeedback!);
        _titleDiagnostics?.ExerciseTitle(this, title);
        if (title.ExitRequested) Exit();
    }

    private void UpdateTitleAudio(KeyboardState keys)
    {
        if (Pressed(DemoAction.CycleMusicVolume)) _titleAudio!.CycleMusic();
        if (Pressed(DemoAction.CycleEffectsVolume)) _titleAudio!.CycleEffects();
        if (Pressed(DemoAction.ToggleMute)) _titleAudio!.ToggleMute();
        _menuAudioSettings = _titleAudio!.Settings;

        bool Pressed(DemoAction action)
        {
            if (!_configuration.Bindings.TryGetValue(action, out Keys[]? bindings)) return false;
            foreach (Keys key in bindings)
                if (JustPressed(keys, key)) return true;
            return false;
        }
    }

    private void StartTitleGame(TitleRequest request)
    {
        SpriteRenderer original = _renderer!;
        SpriteRenderer? candidate = null;
        try
        {
            _selectedSlot = request.Slot;
            _saveStore = _profiles!.Open(request.Slot);
            _newSlot = request.IsNew;
            _playerProfile = request.Profile;
            if (request.IsNew && _saveStore.Load().Status != SaveLoadStatus.Missing)
                throw new IOException("O destino foi ocupado.");
            LoadWorldContent();
            candidate = MakeRenderer(enableLighting: true);
            _renderer = candidate;
            StartWorld(loadRequired: !request.IsNew, createNew: request.IsNew);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException
            or ArgumentException or InvalidOperationException or ContentLoadException or System.Text.Json.JsonException
            or KeyNotFoundException or OverflowException)
        {
            if (_scenes.Current is not null) _scenes.ClearCurrent();
            _scenes.DiscardPendingChange();
            _renderer = original;
            candidate?.Dispose();
            DisposeGameplay();
            _title!.FailStart();
            Console.Error.WriteLine($"Entrada de jogo recusada ({ex.GetType().Name}): {ex.Message}");
            return;
        }

        original.Dispose();
        DetachTitleInput();
        _titleAudio!.Dispose();
        if (_titleAudio.OwnedChannels != 0) throw new InvalidOperationException("Canais de título retidos.");
        _titleAudio = null;
        _showTitle = false;
        _playerMenuKeys = Keyboard.GetState();
        _gameplayInput.Update(modalActive: true, anyGameplayActionHeld: false);
        _input.SuppressUntilAllReleased();
        _suppressInputUntilRelease = true;
        _titleDiagnostics?.EnteredGameplay(_sceneResources, _textInputAttached, _audio!.OwnedChannels);
    }

    private SpriteRenderer MakeRenderer(bool enableLighting)
    {
        var renderer = new SpriteRenderer(GraphicsDevice, _configuration.Rendering, enableLighting);
        renderer.ScalingMode = _renderer!.ScalingMode;
        return renderer;
    }

    private void DrawTitle()
    {
        SpriteRenderer renderer = _renderer!;
        if (!renderer.BeginFrame(GetDisplayMetrics(), new Color(55, 102, 151), Color.Black)) return;
        _title!.Draw(renderer, InternalSize, _uiState.UiScale.GetLogicalSize(InternalSize), _uiState.UiScale.Scale);
        _titleDiagnostics?.Capture(renderer, _title);
        renderer.EndFrame();
    }

    internal bool ReturnToTitle()
    {
        SpriteRenderer? nextRenderer = null;
        DemoAudio? nextAudio = null;
        try
        {
            nextRenderer = MakeRenderer(enableLighting: false);
            _menuAudioSettings = _audio!.Settings;
            nextAudio = DemoAudio.Load(Content, _menuAudioSettings, titleOnly: true);
        }
        catch (Exception ex) when (ex is InvalidOperationException or ContentLoadException or ArgumentException)
        {
            nextRenderer?.Dispose();
            nextAudio?.Dispose();
            return false;
        }

        _scenes.ClearCurrent();
        DisposeGameplay();
        _renderer!.Dispose();
        _renderer = nextRenderer;
        _titleAudio = nextAudio;
        _showTitle = true;
        _title!.Reset();
        AttachTitleInput();
        _titleDiagnostics?.ReturnedToTitle(_sceneResources, _textInputAttached, _renderer.OwnedLightingResources, _titleAudio.OwnedChannels);
        return true;
    }

    private void DisposeGameplay()
    {
        ResetDeveloperSession();
        _pendingAreaTransition = null;
        _dayFade.Reset();
        _areaFade.Reset();
        _dialogue?.Close();
        ClosePlayerMenu();
        _uiState.CloseSleepPrompt();
        _uiState.ClearInventory();
        _audio?.Dispose();
        _audio = null;
        _farming = null;
        _worldResources = null;
        _worldState = null!;
        _simulationClock = null!;
        _simulationScheduler = null!;
        _weather = null!;
        _playerCombat = null!;
        _npcRoster = null;
        _arenaVisit = null;
        _combatDemo = false;
        _playerProfile = null;
        _selectedSlot = null;
        _newSlot = false;
        _pendingAreaTransition = null;
        _notification = null;
        _pickupNotices.Clear();
        _calendarBlock = -1;
        _calendarDateDay = -1;
        _calendarDate = string.Empty;
        _calendarTime = string.Empty;
        _calendarSeason = 0;
    }

    internal void ChangeTitleTestLayout(int percent, int delta)
    {
        if (_resourceCatalog is null)
        {
            Point logical = UiScaleTransform.FromPercent(percent).GetLogicalSize(InternalSize);
            _uiState.ApplyLayout(DemoHudLayout.Create(logical, [], _font!.LineSpacing, 0), percent);
        }
        else RebuildUiScale(percent);
        _graphics.PreferredBackBufferWidth = _configuration.Window.Width + delta;
        _graphics.PreferredBackBufferHeight = _configuration.Window.Height - (delta == 0 ? 0 : 53);
        if (!_graphics.IsFullScreen) _graphics.ApplyChanges();
        DisplayMetrics metrics = GetDisplayMetrics();
        Console.WriteLine($"Layout do título: UI {percent}%, cliente {Window.ClientBounds.Width}x{Window.ClientBounds.Height}, "
            + $"backbuffer {metrics.BackBufferWidth}x{metrics.BackBufferHeight}.");
        _renderer!.ScalingMode = _renderer.ScalingMode == ScalingMode.Integer ? ScalingMode.Fit : ScalingMode.Integer;
    }

    internal void ExerciseFreshTitleGame(string name, int appearance)
    {
        if (_playerProfile?.Name != name || _playerProfile.Appearance != appearance
            || _simulationClock.WorldTicks != 0 || _playerCombat.Health.CurrentHealth != 100 || _arenaVisit is not null
            || _weather.Day != 0 || _farming!.Inventory.Count(FarmingItemIds.StarterSword) != 1
            || _scenes.Current is not DemoScene scene || scene.AreaId != "farm")
            throw new InvalidOperationException(
                $"Estado inicial da partida inconsistente: perfil={_playerProfile?.Name}/{_playerProfile?.Appearance}, "
                + $"ticks={_simulationClock.WorldTicks}, hp={_playerCombat.Health.CurrentHealth}, "
                + $"arena={_arenaVisit is not null}, dia={_weather.Day}, espadas={_farming?.Inventory.Count(FarmingItemIds.StarterSword)}, "
                + $"cena={_scenes.Current?.GetType().Name ?? "nula"}, área={( _scenes.Current as DemoScene)?.AreaId ?? "n/d"}.");
        if (!_farming.UseTool("farm", 9, 20, FarmingItemIds.Hoe).Succeeded
            || !_farming.Plant("farm", 9, 20, FarmingItemIds.CropASeed).Succeeded
            || !_farming.UseTool("farm", 9, 20, FarmingItemIds.WateringCan).Succeeded)
            throw new InvalidOperationException("As ações de agricultura do roteiro falharam.");
    }

    internal void CheckReloadedTitleGame(string name, bool firstSlept = false)
    {
        bool alternateAppearance = name == "Lúcia";
        bool overnight = alternateAppearance || firstSlept;
        FarmTileState soil = _farming!.State.GetTile("farm", 9, 20);
        if (_playerProfile?.Name != name || _playerProfile.Appearance != (alternateAppearance ? 1 : 0)
            || soil.IsWatered == overnight || soil.Crop?.CropId != "cropA"
            || _farming.LastProcessedDay != (overnight ? 1 : 0)
            || (_scenes.Current as DemoScene)?.AreaId != (overnight ? "farmhouse" : "farm")
            || _playerCombat.Health.CurrentHealth != 100 || _arenaVisit is not null)
            throw new InvalidOperationException("A partida restaurada difere do snapshot selecionado.");
    }

    internal bool TitleArenaContactObserved => _arenaVisit is not null
        && _playerCombat.Health.CurrentHealth < PlayerCombatState.MaximumHealth;

    internal void ExerciseTitleArena()
    {
        int index = Array.FindIndex(_maps, map => map.Id == ArenaVisit.EncounterAreaId);
        _combatDemo = true;
        PublishScene(CreateScene(spawn: "training", sceneIndex: index,
            initialPosition: new Vector2(84 * 16, 66 * 16)), index);
    }

    internal void ExerciseTitleSaveRetry(bool overnight)
    {
        const int x = 10;
        const int y = 20;
        if (overnight)
        {
            if (!TryStartDayTransition(voluntarySleep: true))
                throw new InvalidOperationException("O runner recusou a noite no slot selecionado.");
        }
        else
        {
            if (!_farming!.UseTool("farm", x, y, FarmingItemIds.Hoe).Succeeded)
                throw new InvalidOperationException("A alteração descartável não foi aplicada.");
            OpenPlayerMenu();
            _playerMenu.SelectPage(PlayerMenuPage.Exit);
            ActivateMenuTarget(TitleTarget);
            ActivateMenuTarget(CancelTarget);
            ClosePlayerMenu();
            if (!_farming.State.GetTile("farm", x, y).IsTilled || !LoadSavedScene()
                || _farming!.State.GetTile("farm", x, y).IsTilled)
                throw new InvalidOperationException("Cancelar saída ou restaurar o slot perdeu o contrato.");
            if (!_farming!.UseTool("farm", x, y, FarmingItemIds.Hoe).Succeeded)
                throw new InvalidOperationException("Não houve alteração para descartar no retorno.");
        }
    }

    internal bool ExitGameplayViaPlayerMenu()
    {
        OpenPlayerMenu();
        _playerMenu.SelectPage(PlayerMenuPage.Exit);
        ActivateMenuTarget(TitleTarget);
        ActivateMenuTarget(ConfirmTarget);
        return _showTitle;
    }

    internal void ExercisePlayerMenuSave()
    {
        OpenPlayerMenu();
        ActivateMenuTarget(SlotTarget);
        ActivateMenuTarget(SlotTarget + 7);
        _playerMenu.Focus = 7;
        HandleMenuKeys(new KeyboardState(Keys.Enter));
        ClosePlayerMenu();
        if (_uiState.HotbarSelection.Index != 7 || _farming!.Inventory.Slots[7].ItemId != FarmingItemIds.Hoe)
            throw new InvalidOperationException("O menu e a hotbar divergiram na ferramenta selecionada.");

        if (!_farming.UseTool("farm", 11, 20, _farming.Inventory.Slots[_uiState.HotbarSelection.Index].ItemId).Succeeded)
            throw new InvalidOperationException("A ferramenta movida pelo menu não arou o solo.");
        SaveTitleTestGame();
        OpenPlayerMenu();
        ActivateMenuTarget(SlotTarget + 7);
        ClosePlayerMenu();
        if (!LoadSavedScene() || _uiState.HotbarSelection.Index != 0
            || _farming!.Inventory.Slots[7].ItemId != FarmingItemIds.Hoe || _farming.Inventory.Count(FarmingItemIds.Hoe) != 1)
            throw new InvalidOperationException("O reload não conservou a ordem publicada do inventário.");
    }

    internal void SaveTitleTestGame()
    {
        if (_scenes.Current is not DemoScene current) throw new InvalidOperationException("Sessão ausente.");
        SaveScene(current);
    }

    internal bool HasTitleTestWorld => _simulationClock is not null || _farming is not null || _npcRoster is not null
        || _scenes.Current is not null || _audio is not null;
}
