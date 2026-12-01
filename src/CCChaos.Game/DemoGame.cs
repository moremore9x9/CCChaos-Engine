using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using CCChaos.Engine.Diagnostics;
using CCChaos.Engine.Entities;
using CCChaos.Engine.Input;
using CCChaos.Engine.Persistence;
using CCChaos.Engine.Rendering;
using CCChaos.Engine.Scenes;
using CCChaos.Engine.Simulation;
using CCChaos.Engine.UI;
using CCChaos.Engine.World;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;
using CCChaos.Game.Resources;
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
    private string _hintDisplay = string.Empty;
    private string? _hintSource;
    private int _hintWidth = -1;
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
    private ResourceSession? _worldResources;
    private DemoDialogue? _dialogue;
    private DialogueCatalog? _dialogues;
    private NpcScheduleCatalog? _schedules;
    private NpcRoster? _npcRoster;
    private MapAssets[] _maps = [];
    private MapAssets.Transition? _pendingAreaTransition;
    private bool _diagnosticsVisible;
    internal const bool DefaultDiagnosticsVisible = false;
    internal const bool ScriptedDiagnosticsVisible = true;
    private long _intervalStarted;
    private int _lastGen0;
    private int _lastGen1;
    private int _lastGen2;
    private bool _collapseBlocked;
    private bool _transitionInProgress;
    private TimeSpan _collapseRetryRemaining;
    private string _calendarText = string.Empty;
    private long _calendarBlock = -1;
    private string[] _diagnosticsLines = [];
    private int _diagnosticsLineCount;
    private const long DiagnosticBoundaryTicks = TimeSpan.TicksPerHour;
    private static readonly TimeSpan CollapseRetryDelay = TimeSpan.FromSeconds(1);

    /// <summary>Teclas numéricas 1–0 mapeadas para os dez primeiros slots da hotbar, na ordem.</summary>
    private static readonly DemoAction[] SlotActions =
    [
        DemoAction.HotbarSlot1,
        DemoAction.HotbarSlot2,
        DemoAction.HotbarSlot3,
        DemoAction.HotbarSlot4,
        DemoAction.HotbarSlot5,
        DemoAction.HotbarSlot6,
        DemoAction.HotbarSlot7,
        DemoAction.HotbarSlot8,
        DemoAction.HotbarSlot9,
        DemoAction.HotbarSlot10,
    ];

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
        _uiState = new DemoUiState(
            new Point(configuration.Rendering.InternalWidth, configuration.Rendering.InternalHeight),
            configuration.UiScalePercent);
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
        _diagnosticsLineCount = _configuration.Text.DiagnosticsFormat.Split('\n').Length;
        _dialogue = new DemoDialogue(_font, _configuration);
        RebuildUiScale(_configuration.UiScalePercent);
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
        MapAssets.ValidateLinks(_maps, _configuration.InitialSpawn, requireSleepPoint: true);
        ResourceCatalog resourceCatalog = ResourceCatalog.Load();
        IReadOnlyList<ResourceContentError> resourceErrors = ResourceValidator.Validate(resourceCatalog,
            MapDefinitions(), _farmingAssets!.Farmland, _playerAssets!.Sheet.FrameSize.ToVector2(),
            _farmingAssets.Items);
        if (resourceErrors.Count > 0)
        {
            ResourceContentError error = resourceErrors[0];
            throw new InvalidDataException(
                $"Recursos inválidos em 'Data/resources.json' ({error.Name}): {error.Message} Requisito: {error.Requirement}");
        }
        _worldResources = ResourceSession.CreateStarting(resourceCatalog);
        if (_performanceRun is not null)
        {
            // O perfil depende de um cenário fixo; não herda o mapa inicial de jogo novo.
            int profileScene = Array.FindIndex(_maps, map =>
                string.Equals(map.Id, DemoPerformanceRun.StartingAreaId, StringComparison.Ordinal));
            if (profileScene < 0)
            {
                throw new InvalidOperationException(
                    $"A área inicial do perfil '{DemoPerformanceRun.StartingAreaId}' não está registrada.");
            }
            _sceneIndex = profileScene;
        }
        foreach (MapAssets area in _maps)
        {
            foreach (MapAssets.NpcDefinition npc in area.Npcs) _ = _dialogues.Get(npc.DialogueId);
            foreach (MapAssets.PropPlacement prop in area.Props)
                if (prop.DialogueId is string dialogueId) _ = _dialogues.Get(dialogueId);
        }
        _schedules = NpcScheduleCatalog.Load();
        IReadOnlyList<NpcScheduleError> scheduleErrors = NpcScheduleValidator.Validate(_schedules,
            Array.ConvertAll(_maps, map => map.Data), _farmingAssets.Farmland);
        if (scheduleErrors.Count > 0)
        {
            NpcScheduleError error = scheduleErrors[0];
            throw new InvalidDataException(
                $"Agenda inválida em 'Data/schedules.json' ({error.Name}): {error.Message} Requisito: {error.Requirement}");
        }
        _npcRoster = new NpcRoster(MapDefinitions(), _schedules, _playerAssets,
            _configuration.InteractionRange, TimeSpan.FromSeconds(_configuration.InteractionResponseSeconds),
            _simulationClock.WorldTicks);
        _renderer = new SpriteRenderer(GraphicsDevice, _configuration.Rendering);
        _audio = DemoAudio.Load(Content, _configuration.Audio);
        RefreshAudioText();
        Console.WriteLine($"Slot de save: {_saveStore.FilePath}");
        Console.WriteLine($"Overlay de diagnósticos: {(_diagnosticsVisible ? "visível" : "oculto")}; "
            + "F12 alterna; o menu E/Esc também oculta diagnósticos e dicas.");
        // Diagnósticos automatizados usam cenas originais, independente de saves do usuário.
        bool loadedSavedScene = _sceneCheck is null && _performanceRun is null && LoadSavedScene(notifyMissing: false);
        if (!loadedSavedScene) _scenes.RequestChange(CreateScene());
        if (!loadedSavedScene) ResetSimulationScheduler();
        RefreshCalendarText(force: true);
        _diagnosticsText.Append(_configuration.Text.WarmingUp);
        _diagnosticsLines = [_diagnosticsText.ToString()];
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
        if (_input.IsPressed(DemoAction.ToggleDiagnostics) && _uiState.ShowDiagnosticsAndHints)
            _diagnosticsVisible = !_diagnosticsVisible;
        if (_input.IsPressed(DemoAction.ToggleScaling))
            _renderer!.ScalingMode = _renderer.ScalingMode == ScalingMode.Integer ? ScalingMode.Fit : ScalingMode.Integer;

        bool dialogueOpen = _dialogue!.IsOpen;
        bool sceneActive = _scenes.Current is DemoScene;
        bool sleepPromptOpen = _uiState.IsSleepPromptOpen;
        bool menuWasOpen = _uiState.IsMenuOpen;
        if (!dialogueOpen && !sleepPromptOpen && !_collapseBlocked && sceneActive
            && _input.IsPressed(DemoAction.ToggleMenu))
        {
            _uiState.ToggleMenu();
        }
        bool menuOpen = _uiState.IsMenuOpen;
        bool modalActive = dialogueOpen || menuWasOpen || menuOpen || sleepPromptOpen || _collapseBlocked;

        Point cursor = default;
        bool pointerLayoutCurrent = IsPresentationLayoutCurrent();
        bool hasCursor = !dialogueOpen && !sleepPromptOpen && pointerLayoutCurrent
            && TryGetLogicalCursor(out cursor);
        _uiState.UpdateHover(sceneActive && hasCursor ? cursor : null);
        if (sceneActive && !dialogueOpen && !sleepPromptOpen && !_collapseBlocked)
        {
            if (menuOpen)
            {
                if (hasCursor && _mouseSource.WasLeftPressed)
                {
                    // O rodapé de escala consome o clique uma única vez. A nova geometria só é
                    // usada no próximo update; este clique nunca é reinterpretado nem chega ao mundo.
                    if (_uiState.TryGetMenuScaleAction(cursor, out int scaleDelta))
                    {
                        if (scaleDelta != 0) TryAdjustUiScale(scaleDelta);
                    }
                    else if (!_uiState.TryToggleDiagnosticsAndHints(cursor))
                    {
                        _uiState.TrySelectMenu(cursor);
                    }
                }
            }
            else
            {
                if (_input.IsPressed(DemoAction.HotbarPrevious)) _uiState.MoveHotbar(-1);
                if (_input.IsPressed(DemoAction.HotbarNext)) _uiState.MoveHotbar(1);
                for (int index = 0; index < SlotActions.Length; index++)
                {
                    if (_input.IsPressed(SlotActions[index])) _uiState.SelectHotbar(index);
                }

                int wheelSteps = _mouseSource.WheelDelta / 120;
                if (wheelSteps != 0) _uiState.MoveHotbar(-wheelSteps);
                if (hasCursor && _mouseSource.WasLeftPressed) _uiState.TrySelectHotbar(cursor);
            }
        }

        bool gameplayEnabled = _gameplayInput.Update(modalActive, AnyGameplayActionHeld());
        if (gameplayEnabled) _simulationClock.Resume();
        else _simulationClock.Pause();

        bool dayTransitionHandled = false;
        if (sleepPromptOpen)
        {
            if (_input.IsPressed(DemoAction.CancelDialogue))
            {
                _uiState.CloseSleepPrompt();
            }
            else if (_input.IsPressed(DemoAction.CheckAction) || _input.IsPressed(DemoAction.AdvanceDialogue))
            {
                dayTransitionHandled = TryStartDayTransition(voluntarySleep: true);
            }
        }
        else if (_collapseBlocked)
        {
            _collapseRetryRemaining = gameTime.ElapsedGameTime >= _collapseRetryRemaining
                ? TimeSpan.Zero
                : _collapseRetryRemaining - gameTime.ElapsedGameTime;
            if (_collapseRetryRemaining == TimeSpan.Zero)
            {
                dayTransitionHandled = TryStartDayTransition(voluntarySleep: false);
                if (!dayTransitionHandled) _collapseRetryRemaining = CollapseRetryDelay;
            }
        }

        if (dialogueOpen)
        {
            if (_input.IsPressed(DemoAction.CancelDialogue)) _dialogue.Close();
            else if (_input.IsPressed(DemoAction.AdvanceDialogue)
                || _input.IsPressed(DemoAction.CheckAction)
                || _input.IsPressed(DemoAction.UseTool)) _dialogue.Advance();
        }
        else if (menuOpen)
        {
            int horizontal = _input.IsPressed(DemoAction.MoveLeft) ? -1
                : _input.IsPressed(DemoAction.MoveRight) ? 1 : 0;
            int vertical = _input.IsPressed(DemoAction.MoveUp) ? -1
                : _input.IsPressed(DemoAction.MoveDown) ? 1 : 0;
            if (vertical != 0) _uiState.MoveMenu(0, vertical);
            else if (horizontal != 0) _uiState.MoveMenu(horizontal, 0);
        }
        if (gameplayEnabled && !dayTransitionHandled && !_collapseBlocked && !_uiState.IsSleepPromptOpen)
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
            if (DayTransitionPlanner.RequiresCollapse(_simulationClock.WorldTicks))
            {
                _pendingAreaTransition = null;
                dayTransitionHandled = true;
                if (!TryStartDayTransition(voluntarySleep: false))
                {
                    _collapseBlocked = true;
                    _collapseRetryRemaining = CollapseRetryDelay;
                }
            }
            else
            {
                SimulationDispatchResult dispatch = _simulationScheduler.ProcessDue(_simulationClock.WorldTicks);
                if (dispatch.HasMoreDueEvents)
                    throw new InvalidOperationException("Há mais eventos temporais devidos que o limite por update permite processar.");
                _scenes.Update(gameTime.ElapsedGameTime);
                if (_scenes.Current is DemoScene npcScene)
                    _npcRoster!.Advance(_simulationClock.WorldTicks, npcScene.AreaId);
                _uiState.RefreshInventory(_farming!.Inventory, _farming.Items);
                if (_scenes.Current is DemoScene progressScene
                    && DemoTemporalProgression.Reconcile(progressScene.AreaState, _simulationClock.WorldTicks))
                {
                    Notify(_configuration.Text.TemporalMarkerNotification);
                }
                if (!loaded && _sceneCheck is null && !_pendingAreaTransition.HasValue && !dialogueOpen
                    && _input.IsPressed(DemoAction.SaveGame) && _scenes.Current is DemoScene scene)
                {
                    DemoSaveData state = scene.CaptureState(_audio.Settings, _worldState,
                        _simulationClock.CaptureState(), _npcRoster!.CaptureStates(scene.AreaId));
                    _ = state.Validate(_maps, _playerAssets!.Sheet.FrameSize.ToVector2(), _propAssets!,
                        _simulationClock, _farmingAssets!.Farmland, _worldResources!.Catalog);
                    SaveWriteResult result = _saveStore.Save(state);
                    Notify(result.Succeeded ? _configuration.Text.SaveSucceeded : _configuration.Text.SaveFailed, result.Error);
                }
            }
        }
        RefreshCalendarText(force: false);
        int expectedEntities = (_scenes.Current as DemoScene)?.EntityCount ?? 0;
        _sceneCheck?.Observe(_scenes.TransitionCount - 1, _sceneResources, expectedEntities);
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
        DisplayMetrics display = GetDisplayMetrics();
        if (renderer.BeginFrame(display, new Color(20, 24, 32), Color.Black))
        {
            _scenes.Draw();
            renderer.BeginUi(_uiState.UiScale.Scale);
            DemoHudLayout hud = _uiState.HudLayout;
            bool diagnosticsVisible = _uiState.ShowDiagnosticsAndHints && _diagnosticsVisible;
            if (_uiState.ShowDiagnosticsAndHints)
            {
                renderer.DrawRectangle(hud.GetHeaderBounds(diagnosticsVisible), new Color(0, 0, 0, 210));
                DrawHudText(renderer, _configuration.Text.Heading, hud.GetHeaderTextPosition(DemoHudLayout.HeaderTitleOffsetY), Color.White);
                Point instructionsPosition = hud.GetHeaderTextPosition(hud.HeaderInstructionsOffsetY);
                for (int index = 0; index < hud.InstructionLines.Count; index++)
                {
                    DrawHudText(renderer, hud.InstructionLines[index],
                        new Point(instructionsPosition.X, instructionsPosition.Y + index * hud.LineSpacing), Color.LightGray);
                }
                if (hud.ShowAudioLine)
                {
                    DrawHudText(renderer, _audioText, hud.GetHeaderTextPosition(hud.HeaderAudioOffsetY), Color.LightBlue);
                }
                if (diagnosticsVisible && hud.VisibleDiagnosticsLineCount > 0)
                {
                    Point diagnosticsPosition = hud.GetHeaderTextPosition(hud.HeaderDiagnosticsOffsetY);
                    int count = Math.Min(hud.VisibleDiagnosticsLineCount, _diagnosticsLines.Length);
                    for (int index = 0; index < count; index++)
                    {
                        DrawHudText(renderer, _diagnosticsLines[index],
                            new Point(diagnosticsPosition.X, diagnosticsPosition.Y + index * hud.LineSpacing), Color.LightGreen);
                    }
                }
            }

            DrawCalendarText(renderer, hud);

            if (_scenes.Current is DemoScene scene && !_dialogue!.IsOpen)
            {
                if (!_uiState.IsMenuOpen && !_uiState.IsSleepPromptOpen && _uiState.ShowDiagnosticsAndHints)
                {
                    renderer.DrawRectangle(hud.HintStripBounds, new Color(0, 0, 0, 210));
                    string status = _gameplayInput.WaitingForRelease ? _configuration.Text.DialogueReleaseHint
                        : _notificationRemaining > TimeSpan.Zero ? _notification! : scene.StatusText;
                    DrawHintText(renderer, hud, status);
                }
                DemoHotbarView.Draw(renderer, _font!, _uiState, _farmingAssets!.Texture);
                DemoMenuView.Draw(renderer, _font!, _uiState, _farmingAssets.Texture, _configuration.Text);
                DemoTooltipView.Draw(renderer, _font!, _uiState);
                DemoSleepPromptView.Draw(renderer, _font!, _uiState, _configuration.Text);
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

    /// <summary>Desenha data/horário compactos alinhados à direita na linha do título.</summary>
    private void DrawCalendarText(SpriteRenderer renderer, DemoHudLayout hud)
    {
        if (_calendarText.Length == 0) return;
        SpriteFont font = _font!;
        float right = hud.LogicalBounds.Right - DemoHudLayout.EdgeMargin - DemoHudLayout.HeaderTextInsetX;
        float textWidth = font.MeasureString(_calendarText).X;
        float left = right - textWidth;
        Point title = hud.GetHeaderTextPosition(DemoHudLayout.HeaderTitleOffsetY);
        float minimum = title.X + font.MeasureString(_configuration.Text.Heading).X + 8;
        if (!_uiState.ShowDiagnosticsAndHints)
        {
            Rectangle backdrop = new(
                (int)MathF.Round(left) - 4,
                title.Y - 2,
                (int)MathF.Ceiling(textWidth) + 8,
                font.LineSpacing + 4);
            renderer.DrawRectangle(backdrop, new Color(0, 0, 0, 210));
        }
        renderer.DrawText(font, _calendarText,
            new Vector2(MathF.Round(MathF.Max(left, minimum)), title.Y), Color.White);
    }

    /// <summary>
    /// A dica ocupa uma única linha na barra fixa. Em escalas maiores ela é truncada com
    /// reticências uma única vez por mudança de texto/largura, sem medir a cada frame.
    /// </summary>
    private void DrawHintText(SpriteRenderer renderer, DemoHudLayout hud, string text)
    {
        int width = hud.HintStripBounds.Width - DemoHudLayout.HintStripTextInsetX * 2;
        if (!string.Equals(_hintSource, text, StringComparison.Ordinal) || _hintWidth != width)
        {
            _hintSource = text;
            _hintWidth = width;
            _hintDisplay = FitSingleLine(text, width);
        }

        DrawHudText(renderer, _hintDisplay, hud.GetHintStripTextPosition(), Color.White);
    }

    private string FitSingleLine(string text, float maxWidth)
    {
        SpriteFont font = _font!;
        if (string.IsNullOrEmpty(text) || font.MeasureString(text).X <= maxWidth)
        {
            return text;
        }

        const string Ellipsis = "...";
        float ellipsisWidth = font.MeasureString(Ellipsis).X;
        if (maxWidth <= ellipsisWidth)
        {
            return string.Empty;
        }

        int low = 0;
        int high = text.Length;
        while (low < high)
        {
            int middle = (low + high + 1) / 2;
            if (font.MeasureString(text[..middle]).X + ellipsisWidth <= maxWidth) low = middle;
            else high = middle - 1;
        }

        if (low > 0 && low < text.Length && char.IsLowSurrogate(text[low]) && char.IsHighSurrogate(text[low - 1]))
        {
            low--;
        }

        return low == 0 ? Ellipsis : string.Concat(text.AsSpan(0, low), Ellipsis);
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
        _diagnosticsLines = _diagnosticsText.ToString().Split('\n');
        if (_configuration.LogDiagnostics)
        {
            Console.WriteLine(_diagnosticsText.ToString());
        }

        _lastGen0 = gen0;
        _lastGen1 = gen1;
        _lastGen2 = gen2;
        _intervalStarted = now;
    }

    private MapAssets.Definition[] MapDefinitions() => Array.ConvertAll(_maps, map => map.Data);

    private DemoScene CreateScene(string? spawn = null, DemoSaveData? state = null,
        WorldState? worldState = null, int? sceneIndex = null, FarmingSession? farming = null,
        NpcRoster? roster = null, ResourceSession? resources = null)
    {
        _uiState.CloseMenu();
        int index = sceneIndex ?? _sceneIndex;
        WorldState owner = worldState ?? _worldState;
        return new DemoScene(GraphicsDevice, _renderer!, _configuration, _input, _mouseSource,
            GetWindowClientSize, IsMouseInputConsumedByUi, IsPresentationLayoutCurrent,
            _sceneResources, _playerAssets!, _propAssets!,
            roster ?? _npcRoster!, _maps[index], spawn ?? _configuration.InitialSpawn, RequestAreaTransition,
            TryOpenDialogue, RequestSleep, owner.GetOrCreate(_maps[index].Id), _farmingAssets!.Texture,
            _farmingAssets.PlantTexture, farming ?? _farming!, resources ?? _worldResources!,
            GetSelectedItemId, state);
    }

    private string? GetSelectedItemId()
    {
        int index = _uiState.HotbarSelection.Index;
        return index >= 0 && index < _uiState.HotbarEntries.Count
            ? _uiState.HotbarEntries[index].ItemId
            : null;
    }

    /// <summary>
    /// Valida e prepara uma sessão restaurada sem tocar na sessão ativa. Saves legados começam no
    /// dia atual, e um save atrasado aplica apenas os limites de crescimento ainda pendentes.
    /// </summary>
    private FarmingSession RestoreFarming(DemoSaveData data)
    {
        FarmingAssets assets = _farmingAssets!;
        FarmingSession restored = FarmingSession.RestoreForWorldDay(data.Farming, assets.Items, assets.Crops,
            assets.Farmland, assets.Messages, GameCalendar.DayIndex(data.WorldTime.WorldTicks));
        // Saves anteriores ao 18B não tinham machado/picareta; a reconciliação tenta devolvê-los
        // sem recriar o kit inicial e mantém um marcador persistente se não houver slot. Uma
        // pendência já registrada só é consumida por um evento real de capacidade, não pelo load.
        restored.ReconcileLegacyToolsOnLoad();
        return restored;
    }

    /// <summary>
    /// Ponto de sono contextual: só abre o modal quando o gameplay está liberado e o instante é
    /// jogável. A confirmação não cria uma tecla de sono; reutiliza CheckAction/AdvanceDialogue.
    /// </summary>
    private bool RequestSleep()
    {
        if (_sceneCheck is not null || _performanceRun is not null
            || _dialogue!.IsOpen || _uiState.IsMenuOpen || _uiState.IsSleepPromptOpen
            || _collapseBlocked || _pendingAreaTransition.HasValue
            || !DayTransitionPlanner.CanSleep(_simulationClock.WorldTicks))
        {
            return false;
        }

        return _uiState.OpenSleepPrompt();
    }

    /// <summary>
    /// Executa a única transição de fim de dia. Sono e colapso compartilham o mesmo caminho:
    /// prepara um candidato a partir do estado vivo, valida, grava e só então publica relógio,
    /// farming e cena. Falhas preservam o estado vivo e o último save íntegro.
    /// </summary>
    private bool TryStartDayTransition(bool voluntarySleep)
    {
        if (_transitionInProgress) return false;

        long worldTicks = _simulationClock.WorldTicks;
        if (voluntarySleep ? !DayTransitionPlanner.CanSleep(worldTicks)
            : !DayTransitionPlanner.RequiresCollapse(worldTicks))
        {
            return false;
        }

        _transitionInProgress = true;
        try
        {
            var context = new DayTransitionContext(_farming!, _worldResources!, _worldState,
                _simulationClock.CaptureState(), _audio!.Settings,
                _playerAssets!.Sheet.FrameSize.ToVector2(), MapDefinitions(), _propAssets!.Get,
                _simulationClock, _farmingAssets!.Farmland);
            NpcRoster? candidateRoster = null;
            return DayTransitionRunner.TryRun(worldTicks, voluntarySleep, context,
                (wakeMap, wakeTicks) =>
                {
                    candidateRoster = new NpcRoster(MapDefinitions(), _schedules!, _playerAssets!,
                        _configuration.InteractionRange,
                        TimeSpan.FromSeconds(_configuration.InteractionResponseSeconds), wakeTicks);
                    return candidateRoster.CaptureStates(wakeMap.Id);
                },
                (plan, sleepIndex, candidate, candidateFarming) => CreateScene(
                    spawn: MapAssets.WakeSpawnName, state: candidate, sceneIndex: sleepIndex,
                    farming: candidateFarming, roster: candidateRoster, resources: _worldResources),
                _saveStore.Save,
                prepared =>
                {
                    // Publicação somente depois da gravação bem-sucedida. O descarte do scheduler
                    // não altera o estado salvo e é feito antes da troca de cena.
                    _npcRoster = candidateRoster!;
                    _simulationScheduler.DiscardDue(prepared.Plan.DiscardThroughTicks);
                    if (prepared.Plan.DiscardThroughTicks >= DiagnosticBoundaryTicks)
                        _diagnosticBoundaryReached = true;
                    _simulationClock.RestoreState(prepared.Candidate.WorldTime);
                    _farming = prepared.Farming;
                    _sceneIndex = prepared.SleepIndex;
                    _collapseBlocked = false;
                    _collapseRetryRemaining = TimeSpan.Zero;
                    _uiState.CloseSleepPrompt();
                    _uiState.RefreshInventory(prepared.Farming.Inventory, prepared.Farming.Items);
                    PublishWakeScene(prepared.WakeScene);
                    RefreshCalendarText(force: true);
                    Notify(voluntarySleep
                        ? _configuration.Text.SleepSucceeded
                        : _configuration.Text.CollapseSucceeded);
                },
                scene => scene.Dispose(),
                message => Notify(_configuration.Text.SaveInvalid,
                    $"Transição de dia inválida: {message}"),
                result => Notify(_configuration.Text.SaveFailed, result.Error));
        }
        finally
        {
            _transitionInProgress = false;
        }
    }

    /// <summary>
    /// Publica a cena de despertar. Uma troca pedida no mesmo update ainda não ativada é descartada
    /// sem executar a cena antiga: o SceneManager aceita apenas uma transição por vez e o despertar
    /// prevalece. Em seguida a cena nova é ativada com tempo zero; seu primeiro update é ignorado.
    /// </summary>
    private void PublishWakeScene(DemoScene wakeScene)
    {
        _input.SuppressUntilAllReleased();
        _suppressInputUntilRelease = true;
        _scenes.DiscardPendingChange();
        _pendingAreaTransition = null;
        _scenes.RequestChange(wakeScene);
        _scenes.Update(TimeSpan.Zero);
    }

    /// <summary>
    /// Recalcula o texto compacto do cabeçalho apenas quando o bloco exibido muda. O calendário
    /// é derivado do relógio; a apresentação não possui data autoritativa própria.
    /// </summary>
    private void RefreshCalendarText(bool force)
    {
        long block = GameCalendar.DisplayBlockIndex(_simulationClock.WorldTicks);
        if (!force && block == _calendarBlock) return;

        _calendarBlock = block;
        _calendarText = GameCalendar.Format(_simulationClock.WorldTicks, _configuration.Text.SeasonNames,
            _configuration.Text.DateFormat, _configuration.Text.CalendarFormat);
    }

    private bool LoadSavedScene(bool notifyMissing = true)
    {
        SaveLoadResult<DemoSaveData> result = _saveStore.Load();
        if (result.Status == SaveLoadStatus.Loaded)
        {
            int index;
            (SimulationClock Clock, WorldState World) restoredState;
            FarmingSession restoredFarming;
            ResourceSession? restoredResources;
            NpcRoster? restoredRoster = null;
            DemoSaveData data;
            try
            {
                // Migração única do calendário contínuo legado antes de qualquer validação cursorial.
                data = result.Value!.MigrateCalendar();
                index = data.Validate(_maps, _playerAssets!.Sheet.FrameSize.ToVector2(), _propAssets!,
                    _simulationClock, _farmingAssets!.Farmland, _worldResources!.Catalog,
                    out restoredResources);
                restoredState = data.CreateRestoredState(_simulationClock);
                restoredFarming = RestoreFarming(data);
                restoredRoster = new NpcRoster(MapDefinitions(), _schedules!, _playerAssets!,
                    _configuration.InteractionRange,
                    TimeSpan.FromSeconds(_configuration.InteractionResponseSeconds));
                restoredRoster.RestoreStates(data.Npcs, data.AreaId, data.WorldTime.WorldTicks);
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidDataException
                or InvalidOperationException)
            {
                Notify(_configuration.Text.SaveInvalid, $"Save inválido '{_saveStore.FilePath}': {exception.Message}");
                return false;
            }

            // A sessão restaurada só é publicada depois da validação; save legado sem recursos
            // produz uma sessão intacta. A cena nova reidrata a colisão a partir dela. A sessão
            // viva só é substituída depois que a cena candidata foi construída com sucesso.
            ResourceSession nextResources = restoredResources
                ?? throw new InvalidOperationException("O save carregado não produziu uma sessão de recursos.");
            DemoScene nextScene = CreateScene(state: data, worldState: restoredState.World, sceneIndex: index,
                farming: restoredFarming, roster: restoredRoster, resources: nextResources);
            _worldResources = nextResources;
            _scenes.RequestChange(nextScene);
            _sceneIndex = index;
            _worldState = restoredState.World;
            _simulationClock = restoredState.Clock;
            _farming = restoredFarming;
            _npcRoster = restoredRoster;
            ResetSimulationScheduler();
            _pendingAreaTransition = null;
            _uiState.ResetHotbar();
            _uiState.RefreshInventory(restoredFarming.Inventory, restoredFarming.Items);
            _audio!.Apply(data.Audio);
            RefreshAudioText();
            RefreshCalendarText(force: true);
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

    private bool TryOpenDialogue(string dialogueId)
    {
        if (_pendingAreaTransition.HasValue || _dialogue!.IsOpen || _uiState.IsMenuOpen
            || _uiState.IsSleepPromptOpen || _collapseBlocked || _sceneCheck is not null) return false;
        _dialogue.Open(_dialogues!.Get(dialogueId));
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

    private DisplayMetrics GetDisplayMetrics()
    {
        Rectangle clientBounds = Window.ClientBounds;
        if (clientBounds.Width <= 0 || clientBounds.Height <= 0) return default;

        var presentation = GraphicsDevice.PresentationParameters;
        return new DisplayMetrics(presentation.BackBufferWidth, presentation.BackBufferHeight);
    }

    private bool IsPresentationLayoutCurrent() => _renderer!.IsLayoutCurrent(GetDisplayMetrics());

    private bool IsMouseInputConsumedByUi(Vector2 windowPosition, Point windowSize) =>
        DemoUiPointer.IsConsumedByUi(_renderer!.Layout, _uiState.HudLayout, windowPosition, windowSize,
            _dialogue!.IsOpen, _uiState.IsMenuOpen, _diagnosticsVisible, _scenes.Current is DemoScene,
            _uiState.MenuBounds, _uiState.IsSleepPromptOpen, _uiState.UiScale.Scale,
            headerVisible: _uiState.ShowDiagnosticsAndHints);

    /// <summary>
    /// Converte o ponteiro físico para coordenadas lógicas da UI. O mundo continua usando a
    /// conversão interna da câmera; esta escala nunca participa do targeting.
    /// </summary>
    private bool TryGetLogicalCursor(out Point cursor)
    {
        cursor = default;
        if (!_uiState.UiScale.TryWindowToLogical(_renderer!.Layout, _mouseSource.Position, GetWindowClientSize(),
            out Vector2 logicalPosition))
        {
            return false;
        }

        cursor = new Point((int)MathF.Floor(logicalPosition.X), (int)MathF.Floor(logicalPosition.Y));
        return true;
    }

    /// <summary>
    /// Reconstrói toda a geometria dependente da escala: instruções quebradas, HUD, caixa de
    /// diálogo e catálogo. A publicação é feita somente depois de todas as validações passarem.
    /// </summary>
    private void RebuildUiScale(int uiScalePercent)
    {
        if (_dialogue?.IsOpen == true)
        {
            throw new InvalidOperationException("A escala da interface não pode mudar durante uma conversa.");
        }

        UiScaleTransform scale = UiScaleTransform.FromPercent(uiScalePercent);
        var internalSize = new Point(_configuration.Rendering.InternalWidth, _configuration.Rendering.InternalHeight);
        Point logicalSize = scale.GetLogicalSize(internalSize);
        IReadOnlyList<string> instructions = WrapInstructions(logicalSize);
        DemoHudLayout layout = DemoHudLayout.Create(logicalSize, instructions, _font!.LineSpacing, _diagnosticsLineCount);

        var dialogue = new DemoDialogue(_font, _configuration);
        dialogue.RebuildLayout(logicalSize);
        _dialogues?.Relayout(_font, dialogue);
        _dialogue = dialogue;
        _uiState.ApplyLayout(layout, uiScalePercent);
    }

    /// <summary>
    /// Mantém as linhas autoradas em 100% ou em viewports mais largas; abaixo da largura interna,
    /// quebra cada parágrafo pela largura lógica disponível.
    /// </summary>
    private IReadOnlyList<string> WrapInstructions(Point logicalSize)
    {
        string normalized = _configuration.Text.Instructions.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n');
        if (logicalSize.X >= _configuration.Rendering.InternalWidth)
        {
            return normalized.Split('\n');
        }

        float maxWidth = logicalSize.X - DemoHudLayout.EdgeMargin * 2 - DemoHudLayout.HeaderTextInsetX;
        var lines = new List<string>();
        foreach (string paragraph in normalized.Split('\n'))
        {
            lines.AddRange(TextWrapper.Wrap(paragraph, maxWidth, text => _font!.MeasureString(text).X));
        }

        return lines.AsReadOnly();
    }

    private bool TryAdjustUiScale(int delta)
    {
        int next = Math.Clamp(_uiState.UiScalePercent + delta, DemoUiScale.MinPercent, DemoUiScale.MaxPercent);
        if (next == _uiState.UiScalePercent)
        {
            return false;
        }

        RebuildUiScale(next);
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
                    try { _farmingAssets?.Dispose(); _farmingAssets = null; }
                    finally
                    {
                        try { _audio?.Dispose(); _audio = null; }
                        finally { _renderer?.Dispose(); _renderer = null; }
                    }
                }
            }
        }
        finally
        {
            base.Dispose(disposing);
        }
    }
}
