using System.Diagnostics;
using System.Globalization;
using System.Text;
using CCChaos.Engine.Diagnostics;
using CCChaos.Engine.Input;
using CCChaos.Engine.Persistence;
using CCChaos.Engine.Rendering;
using CCChaos.Engine.Scenes;
using CCChaos.Engine.Simulation;
using CCChaos.Engine.World;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CCChaos.Game;

internal sealed class DemoGame : Microsoft.Xna.Framework.Game
{
    private readonly DemoConfiguration _configuration;
    private readonly int? _frameLimit;
    private readonly FrameDiagnostics _diagnostics = new();
    private readonly StringBuilder _diagnosticsText = new(512);
    private readonly GraphicsDeviceManager _graphics;
    private readonly SceneManager _scenes = new();
    private SimulationScheduler _simulationScheduler = new();
    private readonly SceneResourceCounts _sceneResources = new();
    private WorldState _worldState = new();
    private SimulationClock _simulationClock = new(
        rateNumerator: DemoSaveData.SimulationRateNumerator,
        rateDenominator: DemoSaveData.SimulationRateDenominator);
    private readonly KeyboardInputSource<DemoAction> _keyboardSource;
    private readonly MouseInputSource<DemoAction> _mouseSource;
    private readonly ActionInput<DemoAction> _input;
    private readonly GameplayInputGate _gameplayInput = new();
    private readonly DemoUiState _uiState;
    private readonly SceneStressCheck? _sceneCheck;
    private readonly DemoPerformanceRun? _performanceRun;
    private readonly JsonSaveStore<DemoSaveData> _saveStore;
    private DemoAudio? _audio;
    private string _audioText = string.Empty;
    private string? _notification;
    private TimeSpan _notificationRemaining;
    private bool _diagnosticBoundaryReached;
    private int _sceneIndex;
    private SpriteRenderer? _renderer;
    private bool _resizing;
    private bool _suppressInputUntilRelease;
    private SpriteFont? _font;
    private PlayerAssets? _playerAssets;
    private PropAssets? _propAssets;
    private FarmingAssets? _farmingAssets;
    private FarmingSession? _farming;
    private DemoDialogue? _dialogue;
    private DialogueCatalog? _dialogues;
    private MapAssets[] _maps = [];
    private MapAssets.Transition? _pendingAreaTransition;
    private bool _diagnosticsVisible;
    internal const bool DefaultDiagnosticsVisible = false;
    internal const bool ScriptedDiagnosticsVisible = true;
    private long _intervalStarted;
    private int _lastGen0;
    private int _lastGen1;
    private int _lastGen2;
    private const long DiagnosticBoundaryTicks = TimeSpan.TicksPerHour;

    public long DrawCount { get; private set; }
    public long UpdateCount { get; private set; }
    public bool SceneCheckCompleted => _sceneCheck?.Completed ?? false;

    /// <summary>
    /// Visibilidade inicial: interativo começa oculto; os modos scripted preservam explicitamente a
    /// baseline da Fase 16E e continuam medindo com o overlay visível. Uma variável de ambiente opcional
    /// permite forçar o overlay para medição pontual do caso oculto nos modos scripted.
    /// </summary>
    internal static bool ResolveDiagnosticsVisible(bool scriptedMode)
    {
        string? env = Environment.GetEnvironmentVariable("CCCHAOS_OVERLAY_VISIBLE");
        if (bool.TryParse(env, out bool overrideValue))
        {
            return overrideValue;
        }

        return scriptedMode ? ScriptedDiagnosticsVisible : DefaultDiagnosticsVisible;
    }

    public DemoGame(DemoConfiguration configuration, int? frameLimit, int? sceneCycles, IInputSource<DemoAction>? inputSource = null,
        IStorageLocation? storageLocation = null, DemoPerformanceRun? performanceRun = null)
    {
        _configuration = configuration;
        _saveStore = new JsonSaveStore<DemoSaveData>(storageLocation ?? new DesktopStorageLocation(), "save.json", version: 1);
        _performanceRun = performanceRun;
        _frameLimit = performanceRun?.FrameLimit ?? frameLimit;
        _keyboardSource = new KeyboardInputSource<DemoAction>(configuration.Bindings);
        _mouseSource = new MouseInputSource<DemoAction>(configuration.MouseBindings);
        _uiState = new DemoUiState(new Point(configuration.Rendering.InternalWidth, configuration.Rendering.InternalHeight));
        // A fonte alternativa é emprestada e permite exercitar o host com input determinístico, sem simular teclas do desktop.
        var physicalInput = new CompositeInputSource<DemoAction>(_keyboardSource, _mouseSource);
        _input = new ActionInput<DemoAction>(inputSource ?? physicalInput);
        if (sceneCycles.HasValue) _sceneCheck = new SceneStressCheck(sceneCycles.Value);
        bool scriptedMode = frameLimit.HasValue || sceneCycles.HasValue || performanceRun is not null;
        _diagnosticsVisible = ResolveDiagnosticsVisible(scriptedMode);
        // Game possui o manager registrado em seus serviços e o descarta ao encerrar.
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = configuration.Window.Width,
            PreferredBackBufferHeight = configuration.Window.Height,
            IsFullScreen = configuration.Window.Fullscreen,
            SynchronizeWithVerticalRetrace = configuration.Window.VSync,
        };

        Window.Title = configuration.Window.Title;
        Window.AllowUserResizing = configuration.Window.Resizable;
        Content.RootDirectory = Path.Combine(AppContext.BaseDirectory, "Content");
        IsMouseVisible = true;
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1.0 / 60.0);
    }

    protected override void Initialize()
    {
        base.Initialize();
        Window.ClientSizeChanged += OnClientSizeChanged;
        Activated += OnGameActivated;
        EnforceMinimumWindowSize();
    }

    protected override void LoadContent()
    {
        // Content possui fonte e atlas compartilhados; as cenas apenas os emprestam e possuem sua textura procedural.
        _font = Content.Load<SpriteFont>("Fonts/Diagnostics");
        _dialogue = new DemoDialogue(_font, _configuration);
        _dialogues = DialogueCatalog.Load(_font, _dialogue);
        _playerAssets = PlayerAssets.Load(Content);
        _propAssets = PropAssets.Load(Content);
        _farmingAssets = FarmingAssets.Load(Content);
        _farming = FarmingSession.CreateStarting(_farmingAssets.Items, _farmingAssets.Crops,
            _farmingAssets.Farmland, _farmingAssets.Messages);
        _uiState.RefreshInventory(_farming.Inventory, _farming.Items);
        _maps = new MapAssets[_configuration.MapFiles.Length];
        for (int i = 0; i < _maps.Length; i++)
            _maps[i] = MapAssets.Load(Content, _configuration.MapFiles[i], _configuration.TileSize,
                _playerAssets.Sheet.FrameSize.ToVector2(), _propAssets);
        MapAssets.ValidateLinks(_maps, _configuration.InitialSpawn);
        foreach (MapAssets area in _maps)
            foreach (MapAssets.NpcDefinition npc in area.Npcs) _ = _dialogues.Get(npc.DialogueId);
        _renderer = new SpriteRenderer(GraphicsDevice, _configuration.Rendering);
        _audio = DemoAudio.Load(Content, _configuration.Audio);
        RefreshAudioText();
        Console.WriteLine($"Slot de save: {_saveStore.FilePath}");
        Console.WriteLine($"Overlay de diagnósticos: {(_diagnosticsVisible ? "visível" : "oculto")}; F12 alterna.");
        // Diagnósticos automatizados usam cenas originais, independente de saves do usuário.
        bool loadedSavedScene = _sceneCheck is null && _performanceRun is null && LoadSavedScene(notifyMissing: false);
        if (!loadedSavedScene) _scenes.RequestChange(CreateScene());
        if (!loadedSavedScene) ResetSimulationScheduler();
        _diagnosticsText.Append(_configuration.Text.WarmingUp);
        _lastGen0 = GC.CollectionCount(0);
        _lastGen1 = GC.CollectionCount(1);
        _lastGen2 = GC.CollectionCount(2);
        _intervalStarted = Stopwatch.GetTimestamp();
        base.LoadContent();
    }

    protected override void Update(GameTime gameTime)
    {
        long started = Stopwatch.GetTimestamp();
        long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

        _keyboardSource.Enabled = IsActive;
        _mouseSource.Enabled = IsActive;
        if (_suppressInputUntilRelease)
        {
            _input.SuppressUntilAllReleased();
            _suppressInputUntilRelease = false;
        }
        _input.Update();
        _audio!.SetActive(IsActive);
        bool audioChanged = false;
        if (_input.IsPressed(DemoAction.CycleMusicVolume)) { _audio.CycleMusic(); audioChanged = true; }
        if (_input.IsPressed(DemoAction.CycleEffectsVolume)) { _audio.CycleEffects(); audioChanged = true; }
        if (_input.IsPressed(DemoAction.ToggleMute)) { _audio.ToggleMute(); audioChanged = true; }
        if (audioChanged) RefreshAudioText();
        _notificationRemaining = gameTime.ElapsedGameTime >= _notificationRemaining ? TimeSpan.Zero
            : _notificationRemaining - gameTime.ElapsedGameTime;
        if (_input.IsPressed(DemoAction.ToggleDiagnostics)) _diagnosticsVisible = !_diagnosticsVisible;
        if (_input.IsPressed(DemoAction.ToggleScaling))
            _renderer!.ScalingMode = _renderer.ScalingMode == ScalingMode.Integer ? ScalingMode.Fit : ScalingMode.Integer;

        bool dialogueOpen = _dialogue!.IsOpen;
        bool sceneActive = _scenes.Current is DemoScene;
        bool menuWasOpen = _uiState.IsMenuOpen;
        if (!dialogueOpen && sceneActive && _input.IsPressed(DemoAction.ToggleMenu))
            _uiState.ToggleMenu();
        bool menuOpen = _uiState.IsMenuOpen;
        bool modalActive = dialogueOpen || menuWasOpen || menuOpen;

        Point cursor = default;
        bool hasCursor = !dialogueOpen && TryGetInternalCursor(out cursor);
        _uiState.UpdateHover(sceneActive && hasCursor ? cursor : null);
        if (sceneActive && !dialogueOpen)
        {
            if (menuOpen)
            {
                if (hasCursor && _input.IsPressed(DemoAction.SelectTarget)) _uiState.TrySelectMenu(cursor);
            }
            else
            {
                if (_input.IsPressed(DemoAction.HotbarPrevious)) _uiState.MoveHotbar(-1);
                if (_input.IsPressed(DemoAction.HotbarNext)) _uiState.MoveHotbar(1);
                if (hasCursor && _input.IsPressed(DemoAction.SelectTarget)) _uiState.TrySelectHotbar(cursor);
            }
        }

        bool gameplayEnabled = _gameplayInput.Update(modalActive, AnyGameplayActionHeld());
        if (gameplayEnabled) _simulationClock.Resume();
        else _simulationClock.Pause();
        if (dialogueOpen)
        {
            if (_input.IsPressed(DemoAction.Exit)) _dialogue.Close();
            else if (_input.IsPressed(DemoAction.AdvanceDialogue)) _dialogue.Advance();
        }
        else if (menuOpen)
        {
            if (_input.IsPressed(DemoAction.Exit))
            {
                _uiState.CloseMenu();
            }
            else
            {
                int horizontal = _input.IsPressed(DemoAction.MoveLeft) ? -1
                    : _input.IsPressed(DemoAction.MoveRight) ? 1 : 0;
                int vertical = _input.IsPressed(DemoAction.MoveUp) ? -1
                    : _input.IsPressed(DemoAction.MoveDown) ? 1 : 0;
                if (vertical != 0) _uiState.MoveMenu(0, vertical);
                else if (horizontal != 0) _uiState.MoveMenu(horizontal, 0);
            }
        }
        if (gameplayEnabled)
        {
            if (_input.IsHeld(DemoAction.Exit)) Exit();
            bool loaded = _sceneCheck is null && _scenes.Current is not null
                && _input.IsPressed(DemoAction.LoadGame) && LoadSavedScene();
            if (!loaded && _scenes.Current is not null && (_sceneCheck is not null
                ? !_sceneCheck.Completed : _input.IsPressed(DemoAction.SwitchScene)))
            {
                _pendingAreaTransition = null;
                _sceneIndex = (_sceneIndex + 1) % _configuration.Text.SceneNames.Length;
                _scenes.RequestChange(CreateScene());
            }
            else if (!loaded && _pendingAreaTransition is MapAssets.Transition transition)
            {
                _pendingAreaTransition = null;
                _sceneIndex = 0;
                while (_sceneIndex < _maps.Length && _maps[_sceneIndex].Id != transition.TargetMap) _sceneIndex++;
                if (_sceneIndex == _maps.Length) throw new InvalidOperationException("O destino validado não está mais registrado.");
                _scenes.RequestChange(CreateScene(transition.TargetSpawn));
            }
            _simulationClock.Advance(gameTime.ElapsedGameTime);
            AdvanceFarmingDay();
            SimulationDispatchResult dispatch = _simulationScheduler.ProcessDue(_simulationClock.WorldTicks);
            if (dispatch.HasMoreDueEvents)
                throw new InvalidOperationException("Há mais eventos temporais devidos que o limite por update permite processar.");
            _scenes.Update(gameTime.ElapsedGameTime);
            _uiState.RefreshInventory(_farming!.Inventory, _farming.Items);
            if (_scenes.Current is DemoScene progressScene
                && DemoTemporalProgression.Reconcile(progressScene.AreaState, _simulationClock.WorldTicks))
            {
                Notify(_configuration.Text.TemporalMarkerNotification);
            }
            if (!loaded && _sceneCheck is null && !_pendingAreaTransition.HasValue && !dialogueOpen
                && _input.IsPressed(DemoAction.SaveGame) && _scenes.Current is DemoScene scene)
            {
                DemoSaveData state = scene.CaptureState(_audio.Settings, _worldState, _simulationClock.CaptureState());
                _ = state.Validate(_maps, _playerAssets!.Sheet.FrameSize.ToVector2(), _propAssets!,
                    _simulationClock, _farmingAssets!.Farmland);
                SaveWriteResult result = _saveStore.Save(state);
                Notify(result.Succeeded ? _configuration.Text.SaveSucceeded : _configuration.Text.SaveFailed, result.Error);
            }
        }
        _sceneCheck?.Observe(_scenes.TransitionCount - 1, _sceneResources, _maps[_sceneIndex].Npcs.Count + 1);
        UpdateCount++;
        base.Update(gameTime);

        long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
        TimeSpan duration = Stopwatch.GetElapsedTime(started);
        _diagnostics.RecordUpdate(duration, allocatedBytes);
        if (_performanceRun is not null && _scenes.Current is DemoScene activeScene)
            _performanceRun.RecordUpdate(duration, allocatedBytes, activeScene, dialogueOpen, IsActive, _sceneResources);
    }

    protected override void Draw(GameTime gameTime)
    {
        long started = Stopwatch.GetTimestamp();
        long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

        SpriteRenderer renderer = _renderer!;
        var presentation = GraphicsDevice.PresentationParameters;
        Rectangle clientBounds = Window.ClientBounds;
        var display = clientBounds.Width <= 0 || clientBounds.Height <= 0
            ? default
            : new DisplayMetrics(presentation.BackBufferWidth, presentation.BackBufferHeight);
        if (renderer.BeginFrame(display, new Color(20, 24, 32), Color.Black))
        {
            _scenes.Draw();
            renderer.BeginUi();
            DemoHudLayout hud = _uiState.HudLayout;
            renderer.DrawRectangle(hud.GetHeaderBounds(_diagnosticsVisible), new Color(0, 0, 0, 210));
            DrawHudText(renderer, _configuration.Text.Heading, hud.GetHeaderTextPosition(DemoHudLayout.HeaderTitleOffsetY), Color.White);
            DrawHudText(renderer, _configuration.Text.Instructions, hud.GetHeaderTextPosition(DemoHudLayout.HeaderInstructionsOffsetY), Color.LightGray);
            DrawHudText(renderer, _audioText, hud.GetHeaderTextPosition(DemoHudLayout.HeaderAudioOffsetY), Color.LightBlue);
            if (_diagnosticsVisible)
            {
                DrawHudText(renderer, _diagnosticsText, hud.GetHeaderTextPosition(DemoHudLayout.HeaderDiagnosticsOffsetY), Color.LightGreen);
            }

            if (_scenes.Current is DemoScene scene && !_dialogue!.IsOpen)
            {
                if (!_uiState.IsMenuOpen)
                {
                    renderer.DrawRectangle(hud.HintStripBounds, new Color(0, 0, 0, 210));
                    string status = _gameplayInput.WaitingForRelease ? _configuration.Text.DialogueReleaseHint
                        : _notificationRemaining > TimeSpan.Zero ? _notification! : scene.StatusText;
                    DrawHudText(renderer, status, hud.GetHintStripTextPosition(), Color.White);
                }
                DemoHotbarView.Draw(renderer, _font!, _uiState, _farmingAssets!.Texture);
                DemoMenuView.Draw(renderer, _font!, _uiState, _farmingAssets.Texture);
                DemoTooltipView.Draw(renderer, _font!, _uiState);
            }
            _dialogue!.Draw(renderer);
            renderer.EndPass();
            renderer.EndFrame();
        }

        base.Draw(gameTime);
        DrawCount++;

        long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
        long ended = Stopwatch.GetTimestamp();
        TimeSpan duration = Stopwatch.GetElapsedTime(started, ended);
        _diagnostics.RecordDraw(duration, allocatedBytes);
        _performanceRun?.RecordDraw(duration, allocatedBytes, ended);

        // Texto e log são atualizados fora dos trechos medidos; o intervalo real inclui esse custo.
        bool finished = (_frameLimit.HasValue && DrawCount >= _frameLimit.Value) || SceneCheckCompleted;
        RefreshDiagnostics(finished);
        if (finished)
        {
            Exit();
        }
    }

    private void DrawHudText(SpriteRenderer renderer, string text, Point position, Color color) =>
        renderer.DrawText(_font!, text, new Vector2(position.X, position.Y), color);

    private void DrawHudText(SpriteRenderer renderer, StringBuilder text, Point position, Color color) =>
        renderer.DrawText(_font!, text, new Vector2(position.X, position.Y), color);

    private void RefreshDiagnostics(bool force)
    {
        long now = Stopwatch.GetTimestamp();
        TimeSpan elapsed = Stopwatch.GetElapsedTime(_intervalStarted, now);
        if (elapsed <= TimeSpan.Zero || (!force && elapsed < TimeSpan.FromSeconds(1)))
        {
            return;
        }

        DiagnosticsSnapshot snapshot = _diagnostics.TakeSnapshot(elapsed);
        int gen0 = GC.CollectionCount(0);
        int gen1 = GC.CollectionCount(1);
        int gen2 = GC.CollectionCount(2);
        var activeScene = _scenes.Current as DemoScene;
        Vector2 cameraPosition = activeScene?.Camera.DrawPosition ?? Vector2.Zero;
        _diagnosticsText.Clear();
        _diagnosticsText.AppendFormat(CultureInfo.InvariantCulture, _configuration.Text.DiagnosticsFormat,
            snapshot.FramesPerSecond, snapshot.UpdatesPerSecond, snapshot.FrameIntervalMilliseconds,
            snapshot.UpdateMilliseconds, snapshot.DrawMilliseconds,
            snapshot.UpdateAllocatedBytes, snapshot.DrawAllocatedBytes,
            gen0 - _lastGen0, gen1 - _lastGen1, gen2 - _lastGen2,
            cameraPosition.X, cameraPosition.Y,
            _renderer!.ScalingMode == ScalingMode.Integer ? _configuration.Text.IntegerScaleLabel : _configuration.Text.FitScaleLabel,
            _configuration.Text.SceneNames[_sceneIndex], _sceneResources.ActiveScenes, _sceneResources.Textures,
            _scenes.TransitionCount - 1,
            activeScene?.FreeCamera == true ? _configuration.Text.FreeCameraLabel : _configuration.Text.FollowCameraLabel, _sceneResources.Entities);
        if (_configuration.LogDiagnostics)
        {
            Console.WriteLine(_diagnosticsText.ToString());
        }

        _lastGen0 = gen0;
        _lastGen1 = gen1;
        _lastGen2 = gen2;
        _intervalStarted = now;
    }

    private DemoScene CreateScene(string? spawn = null, DemoSaveData? state = null,
        WorldState? worldState = null, int? sceneIndex = null, FarmingSession? farming = null)
    {
        _uiState.CloseMenu();
        int index = sceneIndex ?? _sceneIndex;
        WorldState owner = worldState ?? _worldState;
        return new DemoScene(GraphicsDevice, _renderer!, _configuration, _input, _mouseSource,
            GetWindowClientSize, IsMouseInputConsumedByUi, _sceneResources, _playerAssets!, _propAssets!,
            _maps[index], spawn ?? _configuration.InitialSpawn, RequestAreaTransition, TryOpenDialogue,
            owner.GetOrCreate(_maps[index].Id), _farmingAssets!.Texture, farming ?? _farming!,
            GetSelectedItemId, state);
    }

    private string? GetSelectedItemId()
    {
        int index = _uiState.HotbarSelection.Index;
        return index >= 0 && index < _uiState.HotbarEntries.Count
            ? _uiState.HotbarEntries[index].ItemId
            : null;
    }

    private void AdvanceFarmingDay()
    {
        FarmingSession farming = _farming!;
        long day = FarmingCalendar.DayIndex(_simulationClock.WorldTicks, farming.Farmland.DayLengthWorldTicks);
        if (day <= farming.LastProcessedDay) return;

        farming.AdvanceToDay(day);
        _uiState.RefreshInventory(farming.Inventory, farming.Items);
        Notify(string.Format(CultureInfo.InvariantCulture, _configuration.Text.FarmingDayNotification,
            day + 1));
    }

    /// <summary>
    /// Valida e prepara uma sessão restaurada sem tocar na sessão ativa. Saves legados começam no
    /// dia atual, e um save atrasado aplica apenas os limites de crescimento ainda pendentes.
    /// </summary>
    private FarmingSession RestoreFarming(DemoSaveData data)
    {
        FarmingAssets assets = _farmingAssets!;
        long day = FarmingCalendar.DayIndex(data.WorldTime.WorldTicks, assets.Farmland.DayLengthWorldTicks);
        return FarmingSession.RestoreForWorldDay(data.Farming, assets.Items, assets.Crops,
            assets.Farmland, assets.Messages, day);
    }

    private bool LoadSavedScene(bool notifyMissing = true)
    {
        SaveLoadResult<DemoSaveData> result = _saveStore.Load();
        if (result.Status == SaveLoadStatus.Loaded)
        {
            int index;
            (SimulationClock Clock, WorldState World) restoredState;
            FarmingSession restoredFarming;
            try
            {
                index = result.Value!.Validate(_maps, _playerAssets!.Sheet.FrameSize.ToVector2(), _propAssets!,
                    _simulationClock, _farmingAssets!.Farmland);
                restoredState = result.Value.CreateRestoredState(_simulationClock);
                restoredFarming = RestoreFarming(result.Value);
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidDataException)
            {
                Notify(_configuration.Text.SaveInvalid, $"Save inválido '{_saveStore.FilePath}': {exception.Message}");
                return false;
            }

            DemoScene nextScene = CreateScene(state: result.Value, worldState: restoredState.World, sceneIndex: index,
                farming: restoredFarming);
            _scenes.RequestChange(nextScene);
            _sceneIndex = index;
            _worldState = restoredState.World;
            _simulationClock = restoredState.Clock;
            _farming = restoredFarming;
            ResetSimulationScheduler();
            _pendingAreaTransition = null;
            _uiState.ResetHotbar();
            _uiState.RefreshInventory(restoredFarming.Inventory, restoredFarming.Items);
            _audio!.Apply(result.Value!.Audio);
            RefreshAudioText();
            Notify(_configuration.Text.LoadSucceeded);
            return true;
        }
        if (notifyMissing || result.Status != SaveLoadStatus.Missing)
            Notify(result.Status switch
            {
                SaveLoadStatus.Missing => _configuration.Text.SaveMissing,
                SaveLoadStatus.UnsupportedVersion => _configuration.Text.SaveUnsupported,
                SaveLoadStatus.IoError => _configuration.Text.SaveReadFailed,
                _ => _configuration.Text.SaveInvalid,
            }, result.Error);
        return false;
    }

    private void ResetSimulationScheduler()
    {
        _simulationScheduler = new SimulationScheduler(_simulationClock.WorldTicks);
        _diagnosticBoundaryReached = _simulationClock.WorldTicks >= DiagnosticBoundaryTicks;
        if (!_diagnosticBoundaryReached)
            _simulationScheduler.Schedule(DiagnosticBoundaryTicks, OnDiagnosticBoundaryReached);
    }

    private void Notify(string text, string? error = null)
    {
        _notification = text;
        _notificationRemaining = TimeSpan.FromSeconds(3);
        if (error is not null) Console.Error.WriteLine(error);
        else Console.WriteLine(text);
    }

    private void OnDiagnosticBoundaryReached(long dueTimeTicks)
    {
        if (dueTimeTicks != DiagnosticBoundaryTicks || _diagnosticBoundaryReached)
            throw new InvalidOperationException("O limite temporal de diagnóstico foi processado em estado inválido.");

        _diagnosticBoundaryReached = true;
        Notify(_configuration.Text.SimulationBoundaryReached);
    }

    private void RefreshAudioText() => _audioText = string.Format(CultureInfo.InvariantCulture, _configuration.Text.AudioFormat,
        _audio!.Settings.MusicVolume, _audio.Settings.EffectsVolume, !_audio.IsAvailable ? _configuration.Text.AudioUnavailable
            : _audio.Settings.Muted ? _configuration.Text.AudioMuted : _configuration.Text.AudioActive);

    private bool TryOpenDialogue(DemoNpc npc)
    {
        if (_pendingAreaTransition.HasValue || _dialogue!.IsOpen || _uiState.IsMenuOpen || _sceneCheck is not null) return false;
        _dialogue.Open(_dialogues!.Get(npc.DialogueId));
        _audio!.PlayInteraction();
        return true;
    }

    private bool AnyGameplayActionHeld()
    {
        foreach (DemoAction action in DemoGameplayBarrier.HeldActions)
        {
            if (_input.IsHeld(action)) return true;
        }

        return false;
    }

    private Point GetWindowClientSize()
    {
        Rectangle bounds = Window.ClientBounds;
        return new Point(bounds.Width, bounds.Height);
    }

    private bool IsMouseInputConsumedByUi(Vector2 windowPosition, Point windowSize) =>
        DemoUiPointer.IsConsumedByUi(_renderer!.Layout, _uiState.HudLayout, windowPosition, windowSize,
            _dialogue!.IsOpen, _uiState.IsMenuOpen, _diagnosticsVisible, _scenes.Current is DemoScene,
            _uiState.MenuBounds);

    private bool TryGetInternalCursor(out Point cursor)
    {
        cursor = default;
        if (!_renderer!.Layout.TryWindowToInternal(_mouseSource.Position, GetWindowClientSize(), out Vector2 internalPosition))
        {
            return false;
        }

        cursor = new Point((int)MathF.Floor(internalPosition.X), (int)MathF.Floor(internalPosition.Y));
        return true;
    }

    private void RequestAreaTransition(MapAssets.Transition transition)
    {
        if (_pendingAreaTransition.HasValue) throw new InvalidOperationException("Já existe uma transição de área pendente.");
        _pendingAreaTransition = transition;
    }

    private void OnClientSizeChanged(object? sender, EventArgs e)
    {
        _input.SuppressUntilAllReleased();
        EnforceMinimumWindowSize();
    }

    private void OnGameActivated(object? sender, EventArgs e) => _suppressInputUntilRelease = true;

    private void EnforceMinimumWindowSize()
    {
        Rectangle bounds = Window.ClientBounds;
        if (_resizing || bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        int minimumWidth = _configuration.Rendering.InternalWidth;
        int minimumHeight = _configuration.Rendering.InternalHeight;
        if (bounds.Width >= minimumWidth && bounds.Height >= minimumHeight)
        {
            return;
        }

        if (_graphics.IsFullScreen)
        {
            throw new NotSupportedException("O display não comporta a resolução interna configurada.");
        }

        _resizing = true;
        try
        {
            _graphics.PreferredBackBufferWidth = Math.Max(minimumWidth, bounds.Width);
            _graphics.PreferredBackBufferHeight = Math.Max(minimumHeight, bounds.Height);
            _graphics.ApplyChanges();
        }
        finally
        {
            _resizing = false;
        }
    }

    protected override void Dispose(bool disposing)
    {
        try
        {
            if (disposing)
            {
                Window.ClientSizeChanged -= OnClientSizeChanged;
                Activated -= OnGameActivated;
                try
                {
                    _dialogue?.Close();
                    _scenes.Dispose();
                    if (_sceneResources.ActiveScenes != 0 || _sceneResources.Textures != 0 || _sceneResources.Entities != 0)
                        throw new InvalidOperationException("Restaram recursos de cena após o descarte.");
                    Console.WriteLine("Recursos de cena após descarte: cenas=0; texturas=0; entidades=0.");
                }
                finally
                {
                    try { _audio?.Dispose(); _audio = null; }
                    finally { _renderer?.Dispose(); _renderer = null; }
                }
            }
        }
        finally
        {
            base.Dispose(disposing);
        }
    }
}
