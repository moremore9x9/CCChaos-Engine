using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using CCChaos.Engine.Diagnostics;
using CCChaos.Engine.Entities;
using CCChaos.Engine.Input;
using CCChaos.Engine.Maps;
using CCChaos.Engine.Persistence;
using CCChaos.Engine.Rendering;
using CCChaos.Engine.Scenes;
using CCChaos.Engine.Simulation;
using CCChaos.Engine.UI;
using CCChaos.Engine.World;
using CCChaos.Game.Calendar;
using CCChaos.Game.Combat;
using CCChaos.Game.Containers;
using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using CCChaos.Game.Farming.FruitTrees;
using CCChaos.Game.Farming.Greenhouse;
using CCChaos.Game.Fishing;
using CCChaos.Game.Foraging;
using CCChaos.Game.Persistence;
using CCChaos.Game.Resources;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProfileStage = CCChaos.Game.DemoPerformanceRun.Stage;

namespace CCChaos.Game;

internal sealed partial class DemoGame : Microsoft.Xna.Framework.Game
{
    private readonly DemoConfiguration _configuration;
    private readonly int? _frameLimit;
    private readonly FrameDiagnostics _diagnostics = new();
    private readonly StringBuilder _diagnosticsText = new(512);
    private readonly GraphicsDeviceManager _graphics;
    private readonly SceneManager _scenes = new();
    private SimulationScheduler _simulationScheduler = null!;
    private readonly SceneResourceCounts _sceneResources = new();
    private WorldState _worldState = null!;
    private SimulationClock _simulationClock = null!;
    private readonly KeyboardInputSource<DemoAction> _keyboardSource;
    private readonly MouseInputSource<DemoAction> _mouseSource;
    private readonly ActionInput<DemoAction> _input;
    private readonly GameplayInputGate _gameplayInput = new();
    private readonly DemoUiState _uiState;
    private readonly SceneStressCheck? _sceneCheck;
    private readonly DemoPerformanceRun? _performanceRun;
    private bool _combatDemo;
    private readonly bool _developerToolsEnabled;
    private bool _legacyMigrationBackupPending;
    private JsonSaveStore<DemoSaveData> _saveStore;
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
    private EconomyPricing? _economyPricing;
    private CommerceCatalog? _commerceCatalog;
    private CommerceState? _commerceState;
    private Wallet _wallet = null!;
    private Texture2D? _combatTexture;
    private Texture2D? _effectsAtlas;
    private Texture2D? _posesAtlas;
    private ValleyWeather _weather = null!;
    private string[] _damageText = [];
    private readonly PickupNoticeFeed _pickupNotices = new();
    private readonly DemoPickupNoticeView _pickupNoticeView = new();
    private readonly DialogueCatalog.Entry[] _forecasts =
    [
        new("weather.forecast", "Previsão do vale", ["Amanhã: sol."]),
        new("weather.forecast", "Previsão do vale", ["Amanhã: chuva."]),
        new("weather.forecast", "Previsão do vale", ["Amanhã: vento."]),
        new("weather.forecast", "Previsão do vale", ["Amanhã: tempestade."]),
        new("weather.forecast", "Previsão do vale", ["Amanhã: neve."]),
    ];
    private FarmingSession? _farming;
    private GreenhouseState _greenhouse = GreenhouseState.Default;
    private FruitTreeCollection _fruitTrees = FruitTreeCollection.Create();
    private FishingCatalog? _fishingCatalog;
    private FishingWaterResolver? _fishingResolver;
    private FishingState _fishing = FishingState.CreateEmpty();
    private ForagingCatalog? _foragingCatalog;
    private ForagingSession? _foraging;
    private DroppedItemCollection _droppedItems = new();
    private readonly SimulationPauseController<GamePauseDomain> _fishingPause = new();
    private ResourceSession? _worldResources;
    private EnemyCatalog? _enemyCatalog;
    private PlayerCombatState _playerCombat = null!;
    private PlayerEnergyState _playerEnergy = null!;
    private bool _showCombatNotice;
    private ArenaVisit? _arenaVisit;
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
    private bool _energyCollapsePending;
    private readonly ScreenFade _dayFade = new();
    private readonly ScreenFade _areaFade = new();
    private bool _pendingVoluntarySleep;
    private bool _pendingEnergyCollapse;
    private bool _transitionInProgress;
    private TimeSpan _collapseRetryRemaining;
    private long _calendarDateDay = -1;
    private string _calendarDate = string.Empty;
    private string _calendarTime = string.Empty;
    private int _calendarSeason;
    private long _calendarBlock = -1;
    private string[] _diagnosticsLines = [];
    private int _diagnosticsLineCount;
    private const long DiagnosticBoundaryTicks = TimeSpan.TicksPerHour;
    private static readonly TimeSpan CollapseRetryDelay = TimeSpan.FromSeconds(1);

    // Paleta original do HUD vertical de vida/energia; pixels desenhados em código, sem asset.
    private static readonly Color PlayerMeterOutline = new(44, 31, 25, 255);
    private static readonly Color PlayerMeterFrame = new(172, 101, 45, 255);
    private static readonly Color PlayerMeterHighlight = new(226, 153, 78, 255);
    private static readonly Color PlayerMeterShadow = new(104, 58, 31, 255);
    private static readonly Color PlayerMeterCapField = new(58, 41, 33, 255);
    private static readonly Color PlayerMeterInterior = new(238, 223, 188, 255);
    private static readonly Color PlayerMeterInteriorShadow = new(199, 177, 136, 255);
    private static readonly Color PlayerMeterHitOutline = new(145, 45, 39, 255);
    private static readonly Color PlayerMeterHitInterior = new(244, 213, 198, 255);
    private static readonly Color PlayerMeterEnergyGlyph = new(252, 214, 98, 255);
    private static readonly Color PlayerMeterHealthGlyph = new(248, 158, 128, 255);
    private static readonly Color PlayerMeterGuard = new(148, 210, 252, 255);
    private static readonly Color PlayerMeterGreenFill = new(100, 188, 84, 255);
    private static readonly Color PlayerMeterGreenHighlight = new(148, 218, 114, 255);
    private static readonly Color PlayerMeterGreenShadow = new(56, 128, 58, 255);
    private static readonly Color PlayerMeterYellowFill = new(226, 174, 60, 255);
    private static readonly Color PlayerMeterYellowHighlight = new(250, 214, 108, 255);
    private static readonly Color PlayerMeterYellowShadow = new(156, 108, 36, 255);
    private static readonly Color PlayerMeterRedFill = new(210, 74, 60, 255);
    private static readonly Color PlayerMeterRedHighlight = new(240, 120, 92, 255);
    private static readonly Color PlayerMeterRedShadow = new(142, 42, 42, 255);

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
        IStorageLocation? storageLocation = null, DemoPerformanceRun? performanceRun = null,
        LocalProfiles? profiles = null, TitleDiagnostics? titleDiagnostics = null, bool combatDemo = false,
        bool developerToolsEnabled = false, string? phase28CaptureDirectory = null,
        string? phase29bCaptureDirectory = null, string? phase30CaptureDirectory = null,
        string? phase31CaptureDirectory = null)
    {
        _configuration = configuration;
        _phase28CaptureDirectory = phase28CaptureDirectory;
        _phase29bCaptureDirectory = phase29bCaptureDirectory;
        _phase30CaptureDirectory = phase30CaptureDirectory;
        _phase31CaptureDirectory = phase31CaptureDirectory;
        _combatDemo = combatDemo;
        _developerToolsEnabled = developerToolsEnabled;
        _profiles = profiles;
        _titleDiagnostics = titleDiagnostics;
        _saveStore = new JsonSaveStore<DemoSaveData>(storageLocation ?? new DesktopStorageLocation(), "save.json", version: 1);
        _performanceRun = performanceRun;
        _frameLimit = performanceRun?.FrameLimit ?? frameLimit;
        _keyboardSource = titleDiagnostics?.PlayerMenu is null
            ? new KeyboardInputSource<DemoAction>(configuration.Bindings)
            : new KeyboardInputSource<DemoAction>(configuration.Bindings, ReadMenuKeyboard);
        _mouseSource = new MouseInputSource<DemoAction>(configuration.MouseBindings);
        bool scriptedMode = frameLimit.HasValue || sceneCycles.HasValue || performanceRun is not null
            || phase28CaptureDirectory is not null || phase29bCaptureDirectory is not null
            || phase30CaptureDirectory is not null || phase31CaptureDirectory is not null;
        bool captureMode = phase28CaptureDirectory is not null || phase29bCaptureDirectory is not null
            || phase30CaptureDirectory is not null || phase31CaptureDirectory is not null;
        _uiState = new DemoUiState(
            new Point(configuration.Rendering.InternalWidth, configuration.Rendering.InternalHeight),
            configuration.UiScalePercent,
            showDiagnosticsAndHints: scriptedMode && !captureMode);
        // A fonte alternativa é emprestada e permite exercitar o host com input determinístico, sem simular teclas do desktop.
        var physicalInput = new CompositeInputSource<DemoAction>(_keyboardSource, _mouseSource);
        _input = new ActionInput<DemoAction>(inputSource ?? physicalInput);
        if (sceneCycles.HasValue) _sceneCheck = new SceneStressCheck(sceneCycles.Value);
        _diagnosticsVisible = !captureMode && ResolveDiagnosticsVisible(scriptedMode);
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
        // Perfis e capturas são executados por terminal e podem perder foco sem que a medição
        // fique limitada pelo throttling do compositor da janela inativa.
        if (scriptedMode) InactiveSleepTime = TimeSpan.Zero;
    }

    protected override void Initialize()
    {
        base.Initialize();
        Window.ClientSizeChanged += OnClientSizeChanged;
        Activated += OnGameActivated;
        Deactivated += OnGameDeactivated;
        EnforceMinimumWindowSize();
    }

    protected override void LoadContent()
    {
        _font = Content.Load<SpriteFont>("Fonts/Diagnostics");
        _playerAssets = PlayerAssets.Load(Content);
        LoadPlayerMenu();
        _renderer = new SpriteRenderer(GraphicsDevice, _configuration.Rendering, enableLighting: _profiles is null);
        if (_profiles is not null) OpenInitialTitle();
        else
        {
            LoadWorldContent();
            StartWorld(createNew: _combatDemo);
        }
        base.LoadContent();
    }

    private void LoadWorldContent()
    {
        if (_resourceCatalog is not null) return;
        _diagnosticsLineCount = _configuration.Text.DiagnosticsFormat.Split('\n').Length;
        _dialogue = new DemoDialogue(_font!, _configuration);
        RebuildUiScale(_uiState.UiScalePercent);
        _dialogues = DialogueCatalog.Load(_font!, _dialogue);
        _propAssets ??= PropAssets.Load(Content);
        _farmingAssets ??= FarmingAssets.Load(Content);
        _economyPricing ??= EconomyPricing.Load(_farmingAssets.Items);
        _commerceCatalog ??= CommerceCatalog.Load(_farmingAssets.Items, _economyPricing);
        _effectsAtlas = Content.Load<Texture2D>(EffectArt.ParticleAsset);
        _posesAtlas = Content.Load<Texture2D>(EffectArt.PoseAsset);
        if (_effectsAtlas.Width != 144 || _effectsAtlas.Height != 16 || _posesAtlas.Width != 128 || _posesAtlas.Height != 480)
            throw new InvalidDataException("Dimensões inválidas nos atlas de efeitos ou poses.");
        _damageText = new string[EnemyCatalog.MaximumDamage + 1];
        for (int i = 0; i < _damageText.Length; i++) _damageText[i] = $"-{i}";
        _combatTexture = Content.Load<Texture2D>(CombatAtlas.TextureAsset);
        if (!CombatAtlas.FitsTexture(new Point(_combatTexture.Width, _combatTexture.Height)))
        {
            throw new InvalidDataException(
                $"O atlas '{CombatAtlas.TextureAsset}' mede {_combatTexture.Width}x{_combatTexture.Height}, mas o contrato exige {CombatAtlas.TextureWidth}x{CombatAtlas.TextureHeight}.");
        }
        _maps = new MapAssets[_configuration.MapFiles.Length];
        for (int i = 0; i < _maps.Length; i++)
            _maps[i] = MapAssets.Load(Content, _configuration.MapFiles[i], _configuration.TileSize,
                _playerAssets!.Sheet.FrameSize.ToVector2(), _propAssets);
        MapAssets.ValidateLinks(_maps, _configuration.InitialSpawn, requireSleepPoint: true);
        CommerceCatalog.ValidateBindings(_commerceCatalog, _maps.Select(map => map.Data).ToArray());
        PlayerMenuMap.Validate(MapDefinitions());
        _fishingCatalog = FishingCatalog.Load(_farmingAssets.Items);
        _fishingResolver = FishingWaterResolver.Create(_fishingCatalog,
            _maps.Select(map => (map.Id, map.Map)));
        var fishingMaps = new Dictionary<string, TileMap>(StringComparer.Ordinal);
        foreach (MapAssets map in _maps) fishingMaps[map.Id] = map.Map;
        IReadOnlyList<FishingContentError> fishingErrors =
            FishingContentValidator.Validate(_fishingCatalog, _farmingAssets.Items);
        if (fishingErrors.Count == 0)
            fishingErrors = FishingContentValidator.ValidateRegions(_fishingCatalog, fishingMaps);
        if (fishingErrors.Count > 0)
        {
            FishingContentError error = fishingErrors[0];
            throw new InvalidDataException(
                $"Pesca inválida em '{error.Path}' ({error.Name}): {error.Message} Requisito: {error.Requirement}");
        }
        _foragingCatalog = ForagingCatalog.Load();
        IReadOnlyList<ForagingContentError> foragingErrors =
            ForagingContentValidator.Validate(_foragingCatalog, _farmingAssets.Items, MapDefinitions());
        if (foragingErrors.Count > 0)
        {
            ForagingContentError error = foragingErrors[0];
            throw new InvalidDataException(
                $"Coleta silvestre inválida ({error.Name}): {error.Message}");
        }
        _ = _dialogues.Get(ArenaVisit.SwordOfferDialogueId);
        _enemyCatalog = EnemyCatalog.Load();
        IReadOnlyList<EnemyContentError> enemyErrors = EnemyValidator.Validate(_enemyCatalog,
            MapDefinitions(), _playerAssets!.Sheet.FrameSize.ToVector2(), _farmingAssets.Items);
        if (enemyErrors.Count > 0)
        {
            EnemyContentError error = enemyErrors[0];
            throw new InvalidDataException(
                $"Inimigos inválidos em 'Data/enemies.json' ({error.Name}): {error.Message} Requisito: {error.Requirement}");
        }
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
        foreach (MapAssets area in _maps)
        {
            foreach (MapAssets.NpcDefinition npc in area.Npcs) _ = _dialogues.Get(npc.DialogueId);
            foreach (MapAssets.PropPlacement prop in area.Props)
                if (prop.DialogueId is string dialogueId) _ = _dialogues.Get(dialogueId);
        }
        _schedules = NpcScheduleCatalog.Load();
        IReadOnlyList<NpcScheduleError> scheduleErrors = NpcScheduleValidator.Validate(_schedules,
            MapDefinitions(), _farmingAssets.Farmland);
        if (scheduleErrors.Count > 0)
        {
            NpcScheduleError error = scheduleErrors[0];
            throw new InvalidDataException($"Agenda inválida ({error.Name}): {error.Message}");
        }
        _resourceCatalog = resourceCatalog;
    }

    private void StartWorld(bool loadRequired = false, bool createNew = false)
    {
        ResetDeveloperSession();
        FarmingAssets assets = _farmingAssets!;
        _worldState = new WorldState();
        InitializeWorldAreas(_worldState);
        _simulationClock = new SimulationClock(DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
        _playerCombat = new PlayerCombatState();
        _playerEnergy = new PlayerEnergyState();
        _arenaVisit = null;
        _pendingAreaTransition = null;
        _collapseBlocked = false;
        _energyCollapsePending = false;
        _dayFade.Reset();
        _areaFade.Reset();
        _pendingVoluntarySleep = false;
        _pendingEnergyCollapse = false;
        _collapseRetryRemaining = TimeSpan.Zero;
        _notification = null;
        _pickupNotices.Clear();
        _showCombatNotice = false;
        _notificationRemaining = TimeSpan.Zero;
        _sceneIndex = 0;
        ClosePlayerMenu();
        _droppedItems = new DroppedItemCollection();
        _uiState.CloseSleepPrompt();
        _uiState.ResetHotbar();
        _farming = FarmingSession.CreateStarting(assets.Items, assets.Crops, assets.Farmland, assets.Messages);
        _greenhouse = GreenhouseState.Default;
        _fruitTrees = FruitTreeCollection.Create();
        _fishing = FishingState.CreateEmpty();
        _fishingPause.Clear();
        InitializeChests(assets.Items);
        _wallet = Wallet.Create(_economyPricing!);
        InitializeShipping(assets.Items);
        ResetCommerceModalState();
        _uiState.RefreshInventory(_farming.Inventory, assets.Items);
        _worldResources = ResourceSession.CreateStarting(_resourceCatalog!);
        _weather = ValleyWeather.Create((uint)System.Security.Cryptography.RandomNumberGenerator.GetInt32(1, int.MaxValue));
        if (_performanceRun is not null)
        {
            // O perfil depende de um cenário fixo; não herda o mapa inicial de jogo novo.
            int profileScene = Array.FindIndex(_maps, map =>
                string.Equals(map.Id, _performanceRun.AreaId, StringComparison.Ordinal));
            if (profileScene < 0)
            {
                throw new InvalidOperationException(
                    $"A área inicial do perfil '{_performanceRun.AreaId}' não está registrada.");
            }
            _sceneIndex = profileScene;
        }
        ValleyWeather? fixture = _performanceRun?.Atmosphere?.Fixture;
        if (_sceneCheck is not null) fixture = ValleyWeather.Create(seed: 1, day: 2);
        if (fixture is not null)
        {
            _weather = fixture;
            long fixtureTicks = _weather.Day * GameCalendar.DayLengthTicks + 16 * TimeSpan.TicksPerHour;
            _simulationClock.RestoreState(_simulationClock.CaptureState() with { WorldTicks = fixtureTicks });
            _farming.AdvanceToDay(_weather.Day);
        }
        _foraging = ForagingSession.CreateStarting(_foragingCatalog!, MapDefinitions(), _weather.Seed,
            GameCalendar.DayIndex(_simulationClock.WorldTicks));
        _commerceState = CommerceState.Create(_commerceCatalog!,
            GameCalendar.DayIndex(_simulationClock.WorldTicks)).EnsureItinerantOffer(
                _commerceCatalog!, assets.Items, _economyPricing!, _weather.Seed,
                _simulationClock.WorldTicks);
        _npcRoster = new NpcRoster(MapDefinitions(), _schedules!, _playerAssets!,
            _configuration.InteractionRange, TimeSpan.FromSeconds(_configuration.InteractionResponseSeconds),
            _simulationClock.WorldTicks);
        _audio = DemoAudio.Load(Content, _profiles is null ? _configuration.Audio : _menuAudioSettings);
        Console.WriteLine($"Recursos próprios de iluminação: {_renderer!.OwnedLightingResources}.");
        RefreshAudioText();
        Console.WriteLine($"Slot de save: {_saveStore.FilePath}");
        Console.WriteLine($"Overlay de diagnósticos: {(_diagnosticsVisible ? "visível" : "oculto")}; "
            + "F12 alterna; o menu E/Esc também oculta diagnósticos e dicas.");
        // Diagnósticos automatizados usam cenas originais, independente de saves do usuário.
        bool loadedSavedScene = !createNew && _sceneCheck is null && _performanceRun is null
            && LoadSavedScene(notifyMissing: false);
        if (loadRequired && !loadedSavedScene) throw new InvalidDataException("O slot selecionado não existe mais.");
        if (_combatDemo && !loadedSavedScene)
        {
            // Sessão diagnóstica explícita: começa na clareira de treino, sem herdar saves pessoais.
            _sceneIndex = Array.FindIndex(_maps, map => map.Id == "farm");
            if (_sceneIndex < 0) throw new InvalidDataException("A Fazenda não está registrada.");
        }
        if (!loadedSavedScene)
        {
            DemoScene scene = CreateScene(
                spawn: _combatDemo ? "training" : null,
                initialPosition: _combatDemo || _performanceRun?.UsesArena == true
                    ? new Vector2(84 * 16, 66 * 16)
                    : _performanceRun?.Atmosphere is null ? null : AtmospherePerformanceScenario.StartingPosition);
            if (_profiles is null) PublishScene(scene, _sceneIndex, suppressInput: false);
            else
            {
                try { PrepareSceneActivation(scene); }
                catch { scene.Dispose(); throw; }
                PublishScene(scene, _sceneIndex, alreadyPrepared: true);
            }
        }
        if (!loadedSavedScene) ResetSimulationScheduler();
        RefreshCalendarText(force: true);
        RefreshEconomyHud();
        _diagnosticsText.Clear();
        _diagnosticsText.Append(_configuration.Text.WarmingUp);
        _diagnosticsLines = [_diagnosticsText.ToString()];
        _lastGen0 = GC.CollectionCount(0);
        _lastGen1 = GC.CollectionCount(1);
        _lastGen2 = GC.CollectionCount(2);
        _intervalStarted = Stopwatch.GetTimestamp();
    }

    protected override void Update(GameTime gameTime)
    {
        long started = Stopwatch.GetTimestamp();
        long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

        bool physicalInput = IsActive && _titleDiagnostics is null;
        PlayerMenuDiagnostics? menuTour = _titleDiagnostics?.PlayerMenu;
        menuTour?.BeforeInput(this);
        bool menuInputAllowed = IsActive || menuTour?.Running == true;
        _keyboardSource.Enabled = physicalInput || menuTour?.Running == true;
        _mouseSource.Enabled = physicalInput;
        if (_suppressInputUntilRelease)
        {
            _input.SuppressUntilAllReleased();
            _suppressInputUntilRelease = false;
        }
        _input.Update();
        UpdateDayTransitionFade(gameTime.ElapsedGameTime);
        UpdateAreaTransitionFade(gameTime.ElapsedGameTime);
        if (_showTitle)
        {
            UpdateTitle(gameTime);
            UpdateCount++;
            base.Update(gameTime);
            _titleDiagnostics?.RecordUpdate(GC.GetAllocatedBytesForCurrentThread() - allocatedBefore, IsActive);
            return;
        }
        if (_titleDiagnostics?.ExerciseGameplay(this) == true)
        {
            UpdateCount++;
            base.Update(gameTime);
            return;
        }
        if (_phase28CaptureDirectory is not null)
        {
            UpdatePhase28Capture();
            UpdateCount++;
            base.Update(gameTime);
            return;
        }
        if (_phase29bCaptureDirectory is not null)
        {
            UpdatePhase29bCapture();
            UpdateCount++;
            base.Update(gameTime);
            return;
        }
        if (_phase30CaptureDirectory is not null)
        {
            UpdatePhase30Capture();
            UpdateCount++;
            base.Update(gameTime);
            return;
        }
        if (_phase31CaptureDirectory is not null)
        {
            UpdatePhase31Capture();
            UpdateCount++;
            base.Update(gameTime);
            return;
        }
        if (UpdateDeveloperPanel(gameTime)) return;
        _audio!.SetActive(IsActive);
        bool audioChanged = false;
        if (_input.IsPressed(DemoAction.CycleMusicVolume)) { _audio.CycleMusic(); audioChanged = true; }
        if (_input.IsPressed(DemoAction.CycleEffectsVolume)) { _audio.CycleEffects(); audioChanged = true; }
        if (_input.IsPressed(DemoAction.ToggleMute)) { _audio.ToggleMute(); audioChanged = true; }
        if (audioChanged) RefreshAudioText();
        _notificationRemaining = gameTime.ElapsedGameTime >= _notificationRemaining ? TimeSpan.Zero
            : _notificationRemaining - gameTime.ElapsedGameTime;
        _pickupNotices.Update(gameTime.ElapsedGameTime);
        if (_input.IsPressed(DemoAction.ToggleDiagnostics) && _uiState.ShowDiagnosticsAndHints)
            _diagnosticsVisible = !_diagnosticsVisible;
        bool exerciseScaling = _sceneCheck?.RequestsScaleChange == true;
        if (_input.IsPressed(DemoAction.ToggleScaling) || exerciseScaling)
        {
            _renderer!.ScalingMode = _renderer.ScalingMode == ScalingMode.Integer ? ScalingMode.Fit : ScalingMode.Integer;
            if (exerciseScaling) _sceneCheck!.ScaleChanges++;
        }
        if (_sceneCheck?.RequestsResize == true && !_graphics.IsFullScreen)
        {
            int delta = _sceneCheck.ResizeDelta;
            _graphics.PreferredBackBufferWidth = _configuration.Window.Width + delta;
            _graphics.PreferredBackBufferHeight = _configuration.Window.Height + delta;
            _graphics.ApplyChanges();
            _sceneCheck.Resizes++;
        }

        if (_commerceModal is not null)
        {
            UpdateCommerce(gameTime);
            RefreshCalendarText(force: false);
            UpdateCount++;
            base.Update(gameTime);
            long commerceAllocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
            _diagnostics.RecordUpdate(Stopwatch.GetElapsedTime(started), commerceAllocated);
            return;
        }
        if (HasPendingShippingSummary)
        {
            UpdateShippingSummary();
            RefreshCalendarText(force: false);
            UpdateCount++;
            base.Update(gameTime);
            long summaryAllocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
            _diagnostics.RecordUpdate(Stopwatch.GetElapsedTime(started), summaryAllocated);
            return;
        }
        if (_shippingSession is not null)
        {
            UpdateShipping(gameTime);
            RefreshCalendarText(force: false);
            UpdateCount++;
            base.Update(gameTime);
            long shippingAllocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
            _diagnostics.RecordUpdate(Stopwatch.GetElapsedTime(started), shippingAllocated);
            return;
        }
        if (_chestSession is not null)
        {
            UpdateChest(gameTime);
            RefreshCalendarText(force: false);
            UpdateCount++;
            base.Update(gameTime);
            long chestAllocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
            _diagnostics.RecordUpdate(Stopwatch.GetElapsedTime(started), chestAllocated);
            return;
        }

        bool dialogueOpen = _dialogue!.IsOpen;
        bool sceneActive = _scenes.Current is DemoScene;
        bool fishingActive = _scenes.Current is DemoScene fishingScene && fishingScene.IsFishingActive;
        bool sleepPromptOpen = _uiState.IsSleepPromptOpen;
        bool menuWasOpen = _uiState.IsMenuOpen;
        bool toggledMenu = false;
        if (!dialogueOpen && !sleepPromptOpen && !_collapseBlocked && !_playerCombat.Health.IsDefeated && sceneActive
            && !fishingActive && menuInputAllowed && !_transitionInProgress && !_pendingAreaTransition.HasValue
            && !_areaFade.IsActive && _input.IsPressed(DemoAction.ToggleMenu))
        {
            if (menuWasOpen) CancelPlayerMenu();
            else OpenPlayerMenu();
            toggledMenu = true;
        }
        bool menuOpen = _uiState.IsMenuOpen;
        bool modalActive = dialogueOpen || menuWasOpen || menuOpen || sleepPromptOpen || _collapseBlocked
            || _dayFade.BlocksGameplay || _areaFade.BlocksGameplay
            || _chestSession is not null || _shippingSession is not null
            || HasPendingShippingSummary || _commerceModal is not null
            || _playerCombat.Health.IsDefeated || (!IsActive && _performanceRun is null && _sceneCheck is null && _titleDiagnostics is null);
        if (modalActive && _scenes.Current is DemoScene modalScene)
        {
            modalScene.CancelToolAction();
            _fishingPause.SetPaused(GamePauseDomain.Fishing, modalScene.FishingPausesWorldClock);
        }

        Point cursor = default;
        bool pointerLayoutCurrent = IsPresentationLayoutCurrent();
        bool hasCursor = !dialogueOpen && !sleepPromptOpen && pointerLayoutCurrent
            && TryGetLogicalCursor(out cursor);
        DemoScene? placementScene = _scenes.Current as DemoScene;
        bool placementVisible = placementScene is not null && !dialogueOpen && !menuOpen && !_developerPanel.IsOpen;
        _uiState.UpdateHotbarPlacement(placementVisible ? GetPlayerLogicalBounds(placementScene!) : null,
            LockToolbarEnabled, hintsVisible: _uiState.ShowDiagnosticsAndHints,
            diagnosticsVisible: _uiState.ShowDiagnosticsAndHints && _diagnosticsVisible);
        _uiState.UpdateHover(sceneActive && hasCursor ? cursor : null);
        if (sceneActive && !dialogueOpen && !sleepPromptOpen && !_collapseBlocked && !_playerCombat.Health.IsDefeated)
        {
            if (menuOpen && !toggledMenu)
            {
                if (audioChanged || _input.IsPressed(DemoAction.ToggleScaling)) RefreshMenuOptions();
                UpdatePlayerMenu(!menuWasOpen, hasCursor ? cursor : null, menuInputAllowed && pointerLayoutCurrent);
                if (_showTitle)
                {
                    UpdateCount++;
                    base.Update(gameTime);
                    return;
                }
                menuOpen = _uiState.IsMenuOpen;
            }
            else if (!menuWasOpen && !menuOpen)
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
        if (_playerCombat.Health.IsDefeated)
        {
            bool retryRequested = _input.IsPressed(DemoAction.CheckAction);
            if (_playerCombat.CanAttemptRescue(retryRequested)) TryReturnAfterCombatDefeat(retryRequested);
        }
        else if (sleepPromptOpen)
        {
            if (_input.IsPressed(DemoAction.CancelDialogue))
            {
                _uiState.CloseSleepPrompt();
            }
            else if (_input.IsPressed(DemoAction.CheckAction) || _input.IsPressed(DemoAction.AdvanceDialogue))
            {
                dayTransitionHandled = RequestDayTransition(voluntarySleep: true, energyCollapse: false);
            }
        }
        else if (_collapseBlocked)
        {
            _collapseRetryRemaining = gameTime.ElapsedGameTime >= _collapseRetryRemaining
                ? TimeSpan.Zero
                : _collapseRetryRemaining - gameTime.ElapsedGameTime;
            if (_collapseRetryRemaining == TimeSpan.Zero)
            {
                dayTransitionHandled = RequestDayTransition(voluntarySleep: false,
                    energyCollapse: _energyCollapsePending);
                if (!dayTransitionHandled) _collapseRetryRemaining = CollapseRetryDelay;
            }
        }

        if (dialogueOpen)
        {
            if (_input.IsPressed(DemoAction.CancelDialogue)) _dialogue.Close();
            else if (_input.IsPressed(DemoAction.AdvanceDialogue)
                || _input.IsPressed(DemoAction.CheckAction)
                || _input.IsPressed(DemoAction.UseTool))
            {
                if (_dialogue.EntryId != ArenaVisit.SwordOfferDialogueId)
                    _dialogue.Advance();
                else if (_input.IsPressed(DemoAction.CheckAction) || _input.IsPressed(DemoAction.AdvanceDialogue))
                {
                    _dialogue.Advance();
                    if (!_dialogue.IsOpen) GrantArenaSword();
                }
            }
        }
        if (gameplayEnabled && !dayTransitionHandled && !_collapseBlocked && !_uiState.IsSleepPromptOpen)
            UpdateGameplay(gameTime.ElapsedGameTime);

        RefreshCalendarText(force: false);
        if (_sceneCheck is not null && _scenes.Current is DemoScene checkedScene)
            _sceneCheck.Observe(_scenes.TransitionCount - 1, _sceneResources, checkedScene,
                _renderer!.OwnedLightingResources, _audio.OwnedChannels, _audio.WeatherPlaying);
        UpdateCount++;
        base.Update(gameTime);

        long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
        TimeSpan duration = Stopwatch.GetElapsedTime(started);
        _diagnostics.RecordUpdate(duration, allocatedBytes);
        menuTour?.AfterUpdate(this, allocatedBytes, IsActive);
        if (_performanceRun is not null && _scenes.Current is DemoScene activeScene)
            _performanceRun.RecordUpdate(duration, allocatedBytes, activeScene, dialogueOpen, IsActive, _sceneResources);
    }

    private void UpdateGameplay(TimeSpan elapsed)
    {
        DemoScene? activeScene = _scenes.Current as DemoScene;
        bool fishingActive = activeScene?.IsFishingActive == true;
        bool fishingPaused = activeScene?.FishingPausesWorldClock == true;
        _fishingPause.SetPaused(GamePauseDomain.Fishing, fishingPaused);
        if (!fishingActive && _input.IsHeld(DemoAction.Exit)) Exit();
        if (!fishingActive && _sceneCheck is null && !_pendingAreaTransition.HasValue
            && _input.IsPressed(DemoAction.LoadGame))
        {
            // Um pedido de F9 ocupa o update, inclusive se o candidato for inválido.
            LoadSavedScene();
            return;
        }

        if (!_fishingPause.IsPaused)
        {
            _simulationClock.Advance(elapsed);
            if (!fishingActive && DayTransitionPlanner.RequiresCollapse(_simulationClock.WorldTicks))
            {
                if (!RequestDayTransition(voluntarySleep: false, energyCollapse: false))
                {
                    _collapseBlocked = true;
                    _collapseRetryRemaining = CollapseRetryDelay;
                }
                return;
            }

            SimulationDispatchResult dispatch = _simulationScheduler.ProcessDue(_simulationClock.WorldTicks);
            if (dispatch.HasMoreDueEvents)
                throw new InvalidOperationException("Há mais eventos temporais devidos que o limite por update permite processar.");
        }
        if (!fishingActive)
        {
            if (_sceneCheck is not null ? !_sceneCheck.Completed : _input.IsPressed(DemoAction.SwitchScene))
            {
                int target = (_sceneIndex + 1) % _maps.Length;
                if (string.Equals(_maps[target].Id, GreenhouseDefinition.AreaId, StringComparison.Ordinal)
                    && !GreenhouseRules.CanEnterInterior(_greenhouse))
                {
                    Notify("A estufa está bloqueada até a restauração.");
                    return;
                }
                PublishScene(CreateScene(sceneIndex: target), target);
                return;
            }
        }

        _scenes.Update(elapsed);
        if (_scenes.Current is not DemoScene scene) return;
        _fishingPause.SetPaused(GamePauseDomain.Fishing, scene.FishingPausesWorldClock);
        if (scene.IsFishingActive)
        {
            _uiState.RefreshInventory(_farming!.Inventory, _farming.Items);
            return;
        }
        if (scene.PlayerEnergy.IsCollapsed)
        {
            _energyCollapsePending = true;
            if (!RequestDayTransition(voluntarySleep: false, energyCollapse: true))
            {
                _collapseBlocked = true;
                _collapseRetryRemaining = CollapseRetryDelay;
            }
            return;
        }
        if (scene.ConsumeDefeat())
        {
            _pendingAreaTransition = null;
            NotifyCombat("Você desmaiou durante o treino na Fazenda.");
            return;
        }

        if (!_pendingAreaTransition.HasValue && !_dialogue!.IsOpen && !_uiState.IsSleepPromptOpen)
            scene.CollectArenaPickups();
        _npcRoster!.Advance(_simulationClock.WorldTicks, scene.AreaId);
        _uiState.RefreshInventory(_farming!.Inventory, _farming.Items);
        if (DemoTemporalProgression.Reconcile(scene.AreaState, _simulationClock.WorldTicks))
            Notify(_configuration.Text.TemporalMarkerNotification);

        if (_sceneCheck is null && !_pendingAreaTransition.HasValue && !_dialogue!.IsOpen
            && !_uiState.IsSleepPromptOpen && _input.IsPressed(DemoAction.SaveGame))
            SaveScene(scene);
    }

    private void SaveScene(DemoScene scene)
    {
        try
        {
            DemoSaveData state = CaptureGameState(scene);
            SaveWriteResult result = WriteSave(state);
            Notify(result.Succeeded ? _configuration.Text.SaveSucceeded : _configuration.Text.SaveFailed, result.Error);
            if (result.Succeeded)
            {
                _developerDirty = false;
                _developerStatus = "Save do sandbox gravado explicitamente.";
            }
        }
        catch (Exception exception) when (exception is InvalidDataException or ArgumentException or JsonException)
        {
            Notify(_configuration.Text.SaveInvalid, exception.Message);
        }
    }

    private DemoSaveData CaptureGameState(DemoScene scene, bool allowCollapseClock = false)
    {
        DemoSaveData state;
        SimulationClockState clock = _simulationClock.CaptureState();
        if (allowCollapseClock && !GameCalendar.IsPlayable(clock.WorldTicks))
            clock = clock with { WorldTicks = GameCalendar.LastPlayableTick(clock.WorldTicks) };
        using (Measure(ProfileStage.Capture))
            state = scene.CaptureState(_audio!.Settings, _worldState,
                clock, _npcRoster!.CaptureStates(scene.AreaId)) with
            {
                Weather = _weather,
                ContentRevision = DemoSaveData.CurrentContentRevision,
                Chests = _chestStore!.Capture(),
                Greenhouse = _greenhouse.CaptureState(),
                FruitTrees = _fruitTrees.CaptureState().ToEmbeddedSaveData(),
                Wallet = _wallet.CaptureState(),
                ShippingBin = _shippingBin!.Capture(),
                Commerce = _commerceState!.Capture(),
                Fishing = _fishing.Capture(),
                Foraging = _foraging!.CaptureState(),
            };
        if (_droppedItems.Count > 0) state = state with { DroppedItems = _droppedItems.CaptureState() };
        state = AttachOptionalShippingSummary(state, _shippingSummary);
        if (_playerProfile is not null) state = state with { Profile = _playerProfile };
        using (Measure(ProfileStage.Validate))
        {
            _ = state.Validate(_maps, _playerAssets!.Sheet.FrameSize.ToVector2(), _propAssets!,
                _simulationClock, _farmingAssets!.Farmland, _worldResources!.Catalog);
            scene.ValidateCombatSnapshot(_enemyCatalog!, state.Combat!);
        }
        return state;
    }

    /// <summary>
    /// Anexa o resumo apenas quando existe: ausência é representada pela omissão do campo,
    /// pois o init setter do DTO reserva null explícito para JSON inválido.
    /// </summary>
    internal static DemoSaveData AttachOptionalShippingSummary(DemoSaveData state,
        ShippingSummarySaveData? summary) =>
        summary is null ? state : state with { ShippingSummary = summary };

    private DemoPerformanceRun.Measurement Measure(ProfileStage stage) => new(_performanceRun, stage);

    private SaveWriteResult WriteSave(DemoSaveData state)
    {
        JsonSaveStore<DemoSaveData> store;
        try { store = _selectedSlot is null ? _saveStore : _profiles!.Open(_selectedSlot); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new(false, "O arquivo deste slot está indisponível.");
        }
        if (_newSlot && (File.Exists(store.FilePath) || Directory.Exists(store.FilePath)))
            return new(false, "O destino foi ocupado antes do primeiro save.");
        if (_legacyMigrationBackupPending)
        {
            try
            {
                SaveMigrationGuard.PrepareRecoveryCopy(store.FilePath);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                return new(false, $"Não foi possível preservar a cópia de recuperação: {exception.Message}");
            }
        }
        SaveWriteResult result = store.Save(state, out SaveWriteMetrics metrics);
        if (result.Succeeded) _legacyMigrationBackupPending = false;
        if (result.Succeeded) _newSlot = false;
        _performanceRun?.RecordWrite(metrics);
        return result;
    }

    protected override void Draw(GameTime gameTime)
    {
        long started = Stopwatch.GetTimestamp();
        long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

        if (_showTitle)
        {
            DrawTitle();
            base.Draw(gameTime);
            DrawCount++;
            _titleDiagnostics?.RecordDraw(GC.GetAllocatedBytesForCurrentThread() - allocatedBefore);
            return;
        }

        SpriteRenderer renderer = _renderer!;
        DisplayMetrics display = GetDisplayMetrics();
        DemoScene? active = _scenes.Current as DemoScene;
        Color ambient = Color.White;
        float lightStrength = 0;
        if (active is not null)
        {
            long ambientTicks = _developerClockPreviewOffset is long previewOffset
                ? GameCalendar.DayStart(_simulationClock.WorldTicks) + previewOffset
                : _simulationClock.WorldTicks;
            ambient = ValleyWeather.Ambient(active.Climate, ambientTicks,
                _developerWeatherPreview ?? _weather.Today, out lightStrength, _developerSeasonPreview);
        }
        if (_uiState.LightFlashes && active?.OutdoorWeather == WeatherKind.Storm)
        {
            // Pulso suave e raro, derivado apenas do relógio que pausa com o gameplay.
            double minute = GameCalendar.TicksIntoDay(_simulationClock.WorldTicks) / (double)TimeSpan.TicksPerMinute;
            float pulse = (float)Math.Max(0, 1 - Math.Abs(minute % 29 - 14) / .65);
            ambient = Color.Lerp(ambient, Color.White, pulse * .12f);
        }
        if (renderer.BeginFrame(display, new Color(20, 24, 32), Color.Black, active?.Camera, ambient,
            active?.Lights, lightStrength))
        {
            _scenes.Draw();
            renderer.ComposeLighting();
            active?.DrawAfterLighting(_font!, _uiState.SnowOpacity / 100f, ambient,
                drawAtmosphere: !_developerWeatherPreview.HasValue);
            renderer.BeginUi(_uiState.UiScale.Scale);
            DemoHudLayout hud = _uiState.HudLayout;
            bool diagnosticsVisible = _uiState.ShowDiagnosticsAndHints && _diagnosticsVisible;
            if (_uiState.ShowDiagnosticsAndHints && !_uiState.IsMenuOpen && !_developerPanel.IsOpen)
            {
                renderer.DrawRectangle(hud.GetHeaderBounds(diagnosticsVisible), new Color(0, 0, 0, 210));
                float headerTextScale = DemoHudLayout.HeaderTextScale;
                DrawHudText(renderer, _configuration.Text.Heading,
                    hud.GetHeaderTextPosition(DemoHudLayout.HeaderTitleOffsetY), Color.White, headerTextScale);
                if (diagnosticsVisible && hud.VisibleDiagnosticsLineCount > 0)
                {
                    Point diagnosticsPosition = hud.GetHeaderTextPosition(hud.HeaderDiagnosticsOffsetY);
                    int count = Math.Min(hud.VisibleDiagnosticsLineCount, _diagnosticsLines.Length);
                    for (int index = 0; index < count; index++)
                    {
                        DrawHudText(renderer, _diagnosticsLines[index],
                            new Point(diagnosticsPosition.X,
                                diagnosticsPosition.Y + index * hud.HeaderDiagnosticsLineSpacing),
                            Color.LightGreen, DemoHudLayout.DiagnosticsTextScale);
                    }
                }
                else
                {
                    Point instructionsPosition = hud.GetHeaderTextPosition(hud.HeaderInstructionsOffsetY);
                    for (int index = 0; index < hud.InstructionLines.Count; index++)
                    {
                        DrawHudText(renderer, hud.InstructionLines[index],
                            new Point(instructionsPosition.X,
                                instructionsPosition.Y + index * hud.HeaderLineSpacing),
                            Color.LightGray, headerTextScale);
                    }
                    if (hud.ShowAudioLine)
                    {
                        DrawHudText(renderer, _audioText, hud.GetHeaderTextPosition(hud.HeaderAudioOffsetY),
                            Color.LightBlue, headerTextScale);
                    }
                }
            }

            if (!_uiState.IsMenuOpen && !_developerPanel.IsOpen)
            {
                DrawHudCard(renderer, hud);
            }

            DemoScene? scene = _scenes.Current as DemoScene;
            bool dialogueOpen = _dialogue!.IsOpen;
            bool showHealth = scene?.ShowPlayerHealth == true;
            Rectangle healthBounds = hud.PlayerHealthBounds;
            Rectangle energyBounds = hud.PlayerEnergyBounds;
            Rectangle reservedHudBounds = showHealth ? Rectangle.Union(healthBounds, energyBounds) : energyBounds;
            if (scene is not null && !dialogueOpen)
            {
                if (_uiState.ShouldShowHintStrip(_developerPanel.IsOpen))
                {
                    bool combatNotice = _playerCombat.Health.IsDefeated || (_showCombatNotice && _notificationRemaining > TimeSpan.Zero);
                    renderer.DrawRectangle(hud.HintStripBounds, new Color(0, 0, 0, 210));
                    string status = combatNotice ? _notification! :
                        _gameplayInput.WaitingForRelease ? _configuration.Text.DialogueReleaseHint
                        : _notificationRemaining > TimeSpan.Zero ? _notification!
                            : scene.IsFishingActive ? FishingStatusText(scene) : scene.StatusText;
                    DrawHintText(renderer, hud, status);
                }
                if (!_uiState.IsMenuOpen && !_developerPanel.IsOpen)
                {
                    DemoHotbarView.Draw(renderer, _font!, _uiState, _farmingAssets!.Texture,
                        _farmingAssets.IconTexture, _farmingAssets.FishingIconTexture);
                    DemoTooltipView.Draw(renderer, _font!, _uiState, reservedHudBounds);
                    _pickupNoticeView.Draw(renderer, _font!, _uiState, _pickupNotices, _farmingAssets!);
                    if (scene.IsFishingActive) DrawFishingHud(renderer, hud, scene);
                }
                DemoSleepPromptView.Draw(renderer, _font!, _uiState, _configuration.Text);
            }
            if (scene is not null && !dialogueOpen && !_uiState.IsMenuOpen && !_uiState.IsSleepPromptOpen
                && !_developerPanel.IsOpen)
            {
                DrawPlayerEnergy(renderer, energyBounds, scene);
                if (showHealth) DrawPlayerHealth(renderer, healthBounds, scene);
                DemoPlayerMeterTooltipView.Draw(renderer, _font!, hud, _uiState.PointerPosition,
                    showHealth, scene.PlayerEnergy, scene.PlayerHealth.CurrentHealth);
            }
            _dialogue.Draw(renderer);
            if (_uiState.IsMenuOpen) DrawPlayerMenu(renderer);
            if (_chestSession is not null) DrawChest(renderer);
            if (_shippingSession is not null) DrawShipping(renderer);
            if (HasPendingShippingSummary) DrawShippingSummary(renderer);
            if (_commerceModal is not null) DrawCommerce(renderer);
            if (_developerPanel.IsOpen) DrawDeveloperPanel(renderer);
            float fadeOpacity = Math.Max(_dayFade.Opacity, _areaFade.Opacity);
            if (fadeOpacity > 0)
            {
                renderer.DrawRectangle(new Rectangle(Point.Zero, _uiState.HudLayout.LogicalSize),
                    Color.Black * fadeOpacity);
            }
            DrawPhase28CaptureAnnotation(renderer);
            renderer.EndPass();
            _titleDiagnostics?.PlayerMenu?.Capture(renderer);
            CapturePhase28Frame(renderer);
            CapturePhase29bFrame(renderer);
            CapturePhase30Frame(renderer);
            CapturePhase31Frame(renderer);
            renderer.EndFrame();
        }

        base.Draw(gameTime);
        DrawCount++;

        long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
        long ended = Stopwatch.GetTimestamp();
        TimeSpan duration = Stopwatch.GetElapsedTime(started, ended);
        _diagnostics.RecordDraw(duration, allocatedBytes);
        _titleDiagnostics?.PlayerMenu?.AfterDraw(allocatedBytes);
        _performanceRun?.RecordDraw(duration, allocatedBytes, ended, renderer.VisibleLights);

        // Texto e log são atualizados fora dos trechos medidos; o intervalo real inclui esse custo.
        bool finished = (_frameLimit.HasValue && DrawCount >= _frameLimit.Value) || SceneCheckCompleted
            || Phase28CaptureCompleted || Phase29bCaptureCompleted || Phase30CaptureCompleted
            || Phase31CaptureCompleted;
        RefreshDiagnostics(finished);
        if (finished)
        {
            Exit();
        }
    }

    /// <summary>
    /// HP essencial do jogador em barra vertical original de 12×54, imediatamente à esquerda
    /// da energia e alinhada pela base. Só aparece em área de combate ou com a vida incompleta.
    /// </summary>
    private void DrawPlayerHealth(SpriteRenderer renderer, Rectangle bounds, DemoScene scene)
    {
        int health = Math.Clamp(scene.PlayerHealth.CurrentHealth, 0, PlayerCombatState.MaximumHealth);
        float fillRatio = health / (float)PlayerCombatState.MaximumHealth;
        Color fill, highlight, shadow;
        if (health > PlayerCombatState.MaximumHealth / 2)
        {
            (fill, highlight, shadow) = (PlayerMeterGreenFill, PlayerMeterGreenHighlight, PlayerMeterGreenShadow);
        }
        else if (health > PlayerCombatState.MaximumHealth / 4)
        {
            (fill, highlight, shadow) = (PlayerMeterYellowFill, PlayerMeterYellowHighlight, PlayerMeterYellowShadow);
        }
        else
        {
            (fill, highlight, shadow) = (PlayerMeterRedFill, PlayerMeterRedHighlight, PlayerMeterRedShadow);
        }

        DrawPlayerMeter(renderer, bounds, fillRatio, fill, highlight, shadow,
            energyGlyph: false, hitFlashing: scene.IsPlayerHitFlashing, guarding: scene.IsPlayerGuarding);
    }

    /// <summary>
    /// Energia essencial do jogador em barra vertical no canto inferior direito, como no HUD de
    /// Stardew Valley. Vive no espaço lógico da UI, sem câmera/zoom, e não usa texto numérico.
    /// </summary>
    private void DrawPlayerEnergy(SpriteRenderer renderer, Rectangle bounds, DemoScene scene)
    {
        PlayerEnergyState energyState = scene.PlayerEnergy;
        Color fill, highlight, shadow;
        if (energyState.IsCritical)
        {
            (fill, highlight, shadow) = (PlayerMeterRedFill, PlayerMeterRedHighlight, PlayerMeterRedShadow);
        }
        else if (energyState.IsLow)
        {
            (fill, highlight, shadow) = (PlayerMeterYellowFill, PlayerMeterYellowHighlight, PlayerMeterYellowShadow);
        }
        else
        {
            (fill, highlight, shadow) = (PlayerMeterGreenFill, PlayerMeterGreenHighlight, PlayerMeterGreenShadow);
        }

        DrawPlayerMeter(renderer, bounds, energyState.FillRatio, fill, highlight, shadow,
            energyGlyph: true, hitFlashing: false, guarding: false);
    }

    /// <summary>
    /// Desenha uma barra vertical pixelada com moldura em bisel, placa superior E/H e preenchimento
    /// de baixo para cima. A geometria vem de DemoHudLayout; não há alocação nem textura extra.
    /// </summary>
    private static void DrawPlayerMeter(SpriteRenderer renderer, Rectangle bounds, float fillRatio,
        Color fill, Color highlight, Color shadow, bool energyGlyph, bool hitFlashing, bool guarding)
    {
        const int capOffsetY = 2;
        const int capFieldHeight = 7;
        const int interiorOffsetY = 10;
        const int bottomFrameHeight = 3;
        if (bounds.Width < 8 || bounds.Height < interiorOffsetY + bottomFrameHeight + 4)
        {
            return;
        }

        int x = bounds.X;
        int y = bounds.Y;
        int width = bounds.Width;
        int height = bounds.Height;
        Color outline = hitFlashing ? PlayerMeterHitOutline : PlayerMeterOutline;

        // Silhueta com cantos chanfrados de 1 px lógico.
        renderer.DrawRectangle(new Rectangle(x + 1, y, width - 2, height), outline);
        renderer.DrawRectangle(new Rectangle(x, y + 1, width, height - 2), outline);

        // Moldura âmbar e bisel superior/esquerdo claro, inferior/direito escuro.
        renderer.DrawRectangle(new Rectangle(x + 1, y + 1, width - 2, height - 2), PlayerMeterFrame);
        renderer.DrawRectangle(new Rectangle(x + 1, y + 1, width - 2, 1), guarding ? PlayerMeterGuard : PlayerMeterHighlight);
        renderer.DrawRectangle(new Rectangle(x + 1, y + 2, guarding ? 2 : 1, height - 4),
            guarding ? PlayerMeterGuard : PlayerMeterHighlight);
        renderer.DrawRectangle(new Rectangle(x + width - 2, y + 2, 1, height - 4), PlayerMeterShadow);
        renderer.DrawRectangle(new Rectangle(x + 1, y + height - 2, width - 2, 1), PlayerMeterShadow);

        // Placa da letra, separador e interior de marfim.
        renderer.DrawRectangle(new Rectangle(x + 2, y + capOffsetY, width - 4, capFieldHeight), PlayerMeterCapField);
        renderer.DrawRectangle(new Rectangle(x + 2, y + interiorOffsetY - 1, width - 4, 1), outline);

        int interiorX = x + 3;
        int interiorWidth = width - 6;
        int interiorY = y + interiorOffsetY;
        int interiorHeight = height - interiorOffsetY - bottomFrameHeight;
        renderer.DrawRectangle(new Rectangle(interiorX, interiorY, interiorWidth, interiorHeight),
            hitFlashing ? PlayerMeterHitInterior : PlayerMeterInterior);
        renderer.DrawRectangle(new Rectangle(interiorX, interiorY, interiorWidth, 1), PlayerMeterInteriorShadow);
        renderer.DrawRectangle(new Rectangle(x + 2, y + height - bottomFrameHeight, width - 4, 1), PlayerMeterShadow);

        // Preenchimento de baixo para cima, preservando a proporção contínua do estado.
        int fillHeight = (int)MathF.Round(interiorHeight * Math.Clamp(fillRatio, 0f, 1f),
            MidpointRounding.AwayFromZero);
        if (fillHeight > 0)
        {
            fillHeight = Math.Min(fillHeight, interiorHeight);
            int fillY = interiorY + interiorHeight - fillHeight;
            renderer.DrawRectangle(new Rectangle(interiorX, fillY, interiorWidth, fillHeight), fill);
            if (interiorWidth > 2)
            {
                renderer.DrawRectangle(new Rectangle(interiorX, fillY, 1, fillHeight), highlight);
                renderer.DrawRectangle(new Rectangle(interiorX + interiorWidth - 1, fillY, 1, fillHeight), shadow);
                renderer.DrawRectangle(new Rectangle(interiorX + 1, fillY, interiorWidth - 2, 1), highlight);
            }
        }

        DrawPlayerMeterGlyph(renderer, x + 4, y + capOffsetY + 1, energyGlyph);
    }

    private static void DrawPlayerMeterGlyph(SpriteRenderer renderer, int x, int y, bool energyGlyph)
    {
        Color color = energyGlyph ? PlayerMeterEnergyGlyph : PlayerMeterHealthGlyph;
        if (energyGlyph)
        {
            // "E" 3×5 em pixels lógicos.
            renderer.DrawRectangle(new Rectangle(x, y, 3, 1), color);
            renderer.DrawRectangle(new Rectangle(x, y + 1, 1, 1), color);
            renderer.DrawRectangle(new Rectangle(x, y + 2, 2, 1), color);
            renderer.DrawRectangle(new Rectangle(x, y + 3, 1, 1), color);
            renderer.DrawRectangle(new Rectangle(x, y + 4, 3, 1), color);
            return;
        }

        // "H" 3×5 em pixels lógicos.
        renderer.DrawRectangle(new Rectangle(x, y, 1, 5), color);
        renderer.DrawRectangle(new Rectangle(x + 2, y, 1, 5), color);
        renderer.DrawRectangle(new Rectangle(x, y + 2, 3, 1), color);
    }

    private string FishingStatusText(DemoScene scene) => scene.CurrentFishingPhase switch
    {
        FishingPhase.Waiting => _interfaceText[TitleKey.FishingWaiting],
        FishingPhase.BiteWindow => _interfaceText[TitleKey.FishingBite],
        FishingPhase.Quick => _interfaceText[TitleKey.FishingQuickRetrieve],
        FishingPhase.Minigame => _interfaceText[TitleKey.FishingHoldHint],
        _ => scene.StatusText,
    };

    /// <summary>
    /// HUD de pesca com os ícones provisórios originais do atlas de pesca para boia, espécie e
    /// tesouro; retângulos continuam como fallback para itens sem ícone.
    /// </summary>
    private void DrawFishingHud(SpriteRenderer renderer, DemoHudLayout hud, DemoScene scene)
    {
        const int width = 196;
        const int height = 104;
        int x = (hud.LogicalSize.X - width) / 2;
        Rectangle hotbarBounds = _uiState.HotbarBounds;
        int y = Math.Max(hud.HintStripBounds.Bottom + 4, hotbarBounds.Top - height - 8);
        if (_uiState.IsHotbarRaised)
        {
            int below = hotbarBounds.Bottom + DemoHudLayout.EdgeMargin;
            if (below + height <= hud.LogicalBounds.Bottom) y = below;
            else
            {
                int above = hotbarBounds.Top - height - DemoHudLayout.EdgeMargin;
                if (above >= hud.HintStripBounds.Bottom + 4) y = above;
            }
        }
        var panel = new Rectangle(x, y, width, height);
        renderer.DrawRectangle(panel, new Color(18, 22, 30, 230));
        renderer.DrawRectangle(new Rectangle(panel.X, panel.Y, panel.Width, 1), new Color(228, 166, 97, 230));
        int tx = panel.X + 6;
        int ty = panel.Y + 4;
        DrawHudText(renderer, _interfaceText[TitleKey.FishingTitle], new Point(tx, ty), Color.White);
        ty += _font!.LineSpacing + 1;
        if (scene.CurrentFishingPhase == FishingPhase.Waiting)
        {
            DrawFishingItemIcon(renderer, "bobber", new Rectangle(panel.Right - 24, panel.Y + 4, 16, 16));
            DrawHudText(renderer, _interfaceText[TitleKey.FishingWaiting], new Point(tx, ty), Color.LightGray);
            if (scene.ActiveFishingEncounter is FishingEncounter encounter)
            {
                string regionName = _fishingCatalog is not null
                    && _fishingCatalog.Regions.Any(region => region.Id == encounter.RegionId)
                    ? _fishingCatalog.GetRegion(encounter.RegionId).Name : encounter.RegionId;
                string depth = string.Format(CultureInfo.InvariantCulture,
                    _interfaceText[TitleKey.FishingDepthFormat], encounter.Depth);
                DrawHudText(renderer, string.Format(CultureInfo.InvariantCulture,
                    _interfaceText[TitleKey.FishingCastTargetFormat], regionName, depth),
                    new Point(tx, ty + _font.LineSpacing), Color.LightGray);
            }
            return;
        }
        if (scene.CurrentFishingPhase == FishingPhase.BiteWindow)
        {
            DrawFishingItemIcon(renderer, "bobber", new Rectangle(panel.Right - 24, panel.Y + 4, 16, 16));
            DrawHudText(renderer, _interfaceText[TitleKey.FishingBite], new Point(tx, ty), Color.Gold);
            return;
        }
        if (scene.CurrentFishingPhase == FishingPhase.Quick)
        {
            DrawFishingItemIcon(renderer, "bobber", new Rectangle(panel.Right - 24, panel.Y + 4, 16, 16));
            DrawHudText(renderer, _interfaceText[TitleKey.FishingQuickRetrieve], new Point(tx, ty),
                Color.LightGray);
            return;
        }
        FishingMinigame? minigame = scene.ActiveFishingMinigame;
        if (minigame is null) return;
        _farmingAssets!.Items.TryGet(minigame.ItemId, out ItemDefinition? species);
        DrawFishingItemIcon(renderer, minigame.ItemId, new Rectangle(panel.Right - 40, panel.Y + 4, 16, 16));
        string target = string.Format(CultureInfo.InvariantCulture,
            _interfaceText[TitleKey.FishingTargetFormat], species?.DisplayName ?? minigame.ItemId);
        DrawHudText(renderer, target, new Point(tx, ty), Color.LightGray);
        ty += _font.LineSpacing;
        string progress = string.Format(CultureInfo.InvariantCulture,
            _interfaceText[TitleKey.FishingProgressFormat],
            (int)MathF.Round((float)(minigame.Progress * 100)));
        DrawHudText(renderer, progress, new Point(tx, ty), Color.LightGray);
        int barX = panel.Right - 22;
        int barY = panel.Y + 18;
        int barHeight = panel.Height - 26;
        renderer.DrawRectangle(new Rectangle(barX, barY, 12, barHeight), new Color(32, 36, 44, 240));
        double half = minigame.BarSize * 0.5;
        // Y lógico cresce para baixo, como no BobberBar original (1 = fundo visual).
        int top = barY + (int)MathF.Round((float)(Math.Clamp(minigame.BarY - half, 0, 1) * (barHeight - 2)));
        int bottom = barY + (int)MathF.Round((float)(Math.Clamp(minigame.BarY + half, 0, 1) * (barHeight - 2)));
        renderer.DrawRectangle(new Rectangle(barX + 2, top, 8, Math.Max(2, bottom - top)),
            new Color(92, 204, 108, 210));
        int fishY = barY + (int)MathF.Round((float)(Math.Clamp(minigame.FishY, 0, 1) * (barHeight - 4)));
        if (!DrawFishingItemIcon(renderer, minigame.ItemId,
                new Rectangle(barX + 1, Math.Clamp(fishY - 3, barY, barY + barHeight - 10), 10, 10)))
            renderer.DrawRectangle(new Rectangle(barX + 1, fishY, 10, 4), new Color(235, 190, 64));
        if (minigame.TreasurePresent && !minigame.TreasureCollected)
        {
            int treasureY = barY + (int)MathF.Round((float)(Math.Clamp(minigame.TreasureY, 0, 1) * (barHeight - 4)));
            if (!DrawFishingItemIcon(renderer, "sunkenChest",
                    new Rectangle(barX + 2, Math.Clamp(treasureY - 2, barY, barY + barHeight - 8), 8, 8)))
                renderer.DrawRectangle(new Rectangle(barX + 3, treasureY, 6, 4), new Color(228, 166, 97));
        }
        int progressY = panel.Bottom - 10;
        int progressWidth = panel.Width - 12;
        renderer.DrawRectangle(new Rectangle(panel.X + 6, progressY, progressWidth, 4), new Color(32, 36, 44, 240));
        int fill = (int)MathF.Round(progressWidth * (float)Math.Clamp(minigame.Progress, 0, 1));
        if (fill > 0) renderer.DrawRectangle(new Rectangle(panel.X + 6, progressY, fill, 4), new Color(92, 204, 108));
        DrawHudText(renderer, _interfaceText[TitleKey.FishingHoldHint], new Point(tx, panel.Bottom - 24), Color.LightGray);
    }

    /// <summary>Desenha o ícone de um item de pesca quando o atlas provisório o contém.</summary>
    private bool DrawFishingItemIcon(SpriteRenderer renderer, string itemId, Rectangle destination)
    {
        if (!_farmingAssets!.Items.TryGet(itemId, out ItemDefinition? item) || item is null
            || item.IconFrame is null || item.IconTextureAsset != FishingIconAtlas.TextureAsset)
            return false;
        renderer.DrawSprite(_farmingAssets.GetIconTexture(item), destination, Color.White,
            _farmingAssets.GetIconCell(item));
        return true;
    }

    /// <summary>
    /// Desenha o cartão superior de data, estação, clima, horário e ouro. A geometria deriva do
    /// texto medido e do deslocamento da hotbar; nenhum dado de calendário/economia é mutado aqui.
    /// </summary>
    private void DrawHudCard(SpriteRenderer renderer, DemoHudLayout hud)
    {
        if (string.IsNullOrEmpty(_calendarDate) || string.IsNullOrEmpty(_calendarTime)
            || string.IsNullOrEmpty(_economyHudText)) return;
        SpriteFont font = _font!;
        int dateWidth = (int)MathF.Ceiling(font.MeasureString(_calendarDate).X);
        int goldWidth = (int)MathF.Ceiling(font.MeasureString(_economyHudText).X);
        Rectangle bounds = hud.GetHudCardBounds(dateWidth, goldWidth, _uiState.TopHudOffsetY);
        DemoHudCardView.Draw(renderer, font, bounds, _calendarDate, _calendarTime, _economyHudText,
            HudCardAtlas.SeasonFrame(_calendarSeason), HudCardAtlas.WeatherFrame(_weather.Today),
            _hudCardAtlas);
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
            _hintDisplay = FitSingleLine(text, width, DemoHudLayout.HintStripTextScale);
        }

        DrawHudText(renderer, _hintDisplay, hud.GetHintStripTextPosition(), Color.White,
            DemoHudLayout.HintStripTextScale);
    }

    private string FitSingleLine(string text, float maxWidth, float textScale = 1f)
    {
        SpriteFont font = _font!;
        if (string.IsNullOrEmpty(text)) return text;
        float textWidth = font.MeasureString(text).X * textScale;
        if (textWidth <= maxWidth)
        {
            return text;
        }

        const string Ellipsis = "...";
        float ellipsisWidth = font.MeasureString(Ellipsis).X * textScale;
        if (maxWidth <= ellipsisWidth)
        {
            return string.Empty;
        }

        int low = 0;
        int high = text.Length;
        while (low < high)
        {
            int middle = (low + high + 1) / 2;
            if (font.MeasureString(text[..middle]).X * textScale + ellipsisWidth <= maxWidth) low = middle;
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

    private void DrawHudText(SpriteRenderer renderer, string text, Point position, Color color, float scale) =>
        renderer.DrawText(_font!, text, new Vector2(position.X, position.Y), color, scale);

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

    private bool IsForagingTileOccupied(string mapId, int tileX, int tileY) =>
        _worldState?.GetOrCreate(mapId).TryGetAt(new Point(tileX, tileY), out _) == true;

    private DemoScene CreateScene(string? spawn = null, DemoSaveData? state = null,
        WorldState? worldState = null, int? sceneIndex = null, FarmingSession? farming = null,
        NpcRoster? roster = null, ResourceSession? resources = null, Vector2? initialPosition = null,
        PlayerEnergyState? energy = null, FruitTreeCollection? fruitTrees = null,
        FishingState? fishing = null, ForagingSession? foraging = null,
        DroppedItemCollection? droppedItems = null)
    {
        using var measurement = Measure(ProfileStage.SceneConstruction);
        int index = sceneIndex ?? _sceneIndex;
        WorldState owner = worldState ?? _worldState;
        return new DemoScene(GraphicsDevice, _renderer!, _configuration, _input, _mouseSource,
            GetWindowClientSize, IsMouseInputConsumedByUi, IsPresentationLayoutCurrent,
            _sceneResources, _playerAssets!, _propAssets!,
            roster ?? _npcRoster!, _maps[index], spawn ?? _configuration.InitialSpawn, RequestAreaTransition,
            TryOpenDialogue, RequestSleep, owner.GetOrCreate(_maps[index].Id), _farmingAssets!.Texture,
            _farmingAssets.IconTexture, _farmingAssets.FruitTreeTexture, _farmingAssets.PlantTexture,
            _combatTexture!, _enemyCatalog!, _playerCombat,
            energy ?? _playerEnergy, farming ?? _farming!, resources ?? _worldResources!,
            fruitTrees ?? _fruitTrees, GetSelectedItemId,
            state is null ? _weather : state.Weather ?? ValleyWeather.FromLegacy(GameCalendar.DayIndex(state.WorldTime.WorldTicks)),
            _effectsAtlas!, _posesAtlas!, _damageText,
            droppedItems ?? _droppedItems, _farmingAssets!, state,
            state is null && _maps[index].Id == _arenaVisit?.AreaId ? _arenaVisit : null, initialPosition,
            state is null ? _playerProfile : state.Profile,
            _combatDemo || _performanceRun?.UsesArena == true, TryOpenContainer, () => _greenhouse,
            TryOpenCommerce, fishing ?? _fishing, _fishingCatalog, _fishingResolver,
            () => (int)(GameCalendar.TicksIntoDay(_simulationClock.WorldTicks) / TimeSpan.TicksPerMinute),
            () => GameDate.FromDayIndex(GameCalendar.DayIndex(_simulationClock.WorldTicks)).SeasonIndex,
            () => _weather.Today,
            () => GameCalendar.DayIndex(_simulationClock.WorldTicks),
            key => _interfaceText[key],
            () => (ulong)_weather.Seed,
            foraging ?? _foraging!, _foragingCatalog!,
            _farmingAssets!.ForagingSpriteTexture, _farmingAssets!.ForagingIconTexture,
            () => AutoRunEnabled, OnItemGained);
    }

    private void OnItemGained(string itemId, int quantity)
    {
        if (quantity <= 0 || string.IsNullOrWhiteSpace(itemId)) return;
        string displayName = _farmingAssets!.Items.TryGet(itemId, out ItemDefinition? item) && item is not null
            ? item.DisplayName : itemId;
        _pickupNotices.Add(itemId, displayName, quantity);
    }

    private void InitializeWorldAreas(WorldState world)
    {
        foreach (MapAssets map in _maps) world.GetOrCreate(map.Id);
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
    /// Agenda a transição de dia por um fade de apresentação. A elegibilidade é a mesma do
    /// runner; a transação real só começa quando a tela estiver totalmente preta.
    /// </summary>
    private bool RequestDayTransition(bool voluntarySleep, bool energyCollapse)
    {
        if (_dayFade.IsActive || _areaFade.IsActive || _pendingAreaTransition.HasValue
            || _transitionInProgress || _playerCombat.Health.IsDefeated
            || _scenes.Current is DemoScene { IsFishingActive: true }) return false;
        long worldTicks = _simulationClock.WorldTicks;
        if (voluntarySleep
            ? !DayTransitionPlanner.CanSleep(worldTicks)
            : !energyCollapse && !DayTransitionPlanner.RequiresCollapse(worldTicks))
        {
            return false;
        }

        _pendingVoluntarySleep = voluntarySleep;
        _pendingEnergyCollapse = energyCollapse;
        _energyCollapsePending = energyCollapse;
        _uiState.CloseSleepPrompt();
        _dayFade.Start();
        return true;
    }

    /// <summary>
    /// Avança o fade e executa uma única transação no instante preto. Falhas voltam a clarear a
    /// tela e preservam o retry do colapso; sucessos publicam a cena de despertar sob o preto.
    /// </summary>
    private void UpdateDayTransitionFade(TimeSpan elapsed)
    {
        _dayFade.Update(elapsed);
        if (!_dayFade.ReadyToTransition) return;
        _dayFade.ConsumeTransitionReady();

        bool voluntarySleep = _pendingVoluntarySleep;
        bool energyCollapse = _pendingEnergyCollapse;
        bool succeeded = TryStartDayTransition(voluntarySleep, energyCollapse);
        _dayFade.FadeIn();
        _pendingVoluntarySleep = false;
        _pendingEnergyCollapse = false;
        if (succeeded) return;
        if (energyCollapse)
        {
            _collapseBlocked = true;
            _collapseRetryRemaining = CollapseRetryDelay;
        }
    }

    /// <summary>
    /// Avança o fade de saída/entrada de área e publica a cena de destino somente no instante
    /// preto. Enquanto o fade bloqueia o gameplay, relógio e cenas permanecem congelados; o
    /// input só é liberado depois que as ações físicas são soltas.
    /// </summary>
    private void UpdateAreaTransitionFade(TimeSpan elapsed)
    {
        _areaFade.Update(elapsed);
        if (!_areaFade.ReadyToTransition) return;
        _areaFade.ConsumeTransitionReady();
        if (_pendingAreaTransition is not MapAssets.Transition transition)
        {
            _areaFade.FadeIn();
            return;
        }
        _pendingAreaTransition = null;
        int target = FindMapIndex(transition.TargetMap);
        if (target < 0)
            throw new InvalidOperationException("O destino validado não está mais registrado.");
        if (string.Equals(transition.TargetMap, GreenhouseDefinition.AreaId, StringComparison.Ordinal)
            && !GreenhouseRules.CanEnterInterior(_greenhouse))
        {
            Notify("A estufa está bloqueada até a restauração.");
            _areaFade.FadeIn();
            return;
        }

        DemoScene scene;
        try
        {
            scene = CreateScene(transition.TargetSpawn, sceneIndex: target);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidDataException
            or InvalidOperationException)
        {
            Notify("Transição de área falhou.", exception.Message);
            _areaFade.FadeIn();
            return;
        }
        PublishScene(scene, target);
        _areaFade.FadeIn();
    }

    private int FindMapIndex(string mapId)
    {
        for (int index = 0; index < _maps.Length; index++)
            if (string.Equals(_maps[index].Id, mapId, StringComparison.Ordinal)) return index;
        return -1;
    }

    /// <summary>
    /// Ponto de sono contextual: só abre o modal quando o gameplay está liberado e o instante é
    /// jogável. A confirmação não cria uma tecla de sono; reutiliza CheckAction/AdvanceDialogue.
    /// </summary>
    private bool RequestSleep()
    {
        if (_sceneCheck is not null || _performanceRun is not null
            || _dialogue!.IsOpen || _uiState.IsMenuOpen || _uiState.IsSleepPromptOpen
            || _collapseBlocked || _pendingAreaTransition.HasValue || _areaFade.IsActive
            || _scenes.Current is DemoScene { IsFishingActive: true }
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
    private bool TryStartDayTransition(bool voluntarySleep, bool energyCollapse = false)
    {
        if (_transitionInProgress || _playerCombat.Health.IsDefeated
            || _scenes.Current is DemoScene { IsFishingActive: true }) return false;

        DeveloperTransitionSnapshotAttempt snapshotAttempt = CaptureDeveloperTransitionSnapshot(
            _developerToolsEnabled, CaptureDeveloperSnapshot);
        if (snapshotAttempt.BlocksTransition(voluntarySleep))
        {
            Notify("Transição bloqueada: snapshot de desenvolvimento incompleto.", snapshotAttempt.Failure!);
            return false;
        }
        DeveloperSnapshot? developerSnapshot = snapshotAttempt.Snapshot;

        long worldTicks = _simulationClock.WorldTicks;
        if (voluntarySleep
            ? !DayTransitionPlanner.CanSleep(worldTicks)
            : !energyCollapse && !DayTransitionPlanner.RequiresCollapse(worldTicks))
        {
            return false;
        }

        _transitionInProgress = true;
        try
        {
            var context = new DayTransitionContext(_farming!, _worldResources!, _worldState,
                _simulationClock.CaptureState(), _audio!.Settings,
                _playerAssets!.Sheet.FrameSize.ToVector2(), MapDefinitions(), _propAssets!.Get,
                _simulationClock, _farmingAssets!.Farmland, _playerCombat.Health.CurrentHealth,
                _playerEnergy.CurrentEnergy, _playerEnergy.MaximumEnergy, _playerEnergy.IsExhausted,
                _weather, _playerProfile, Chests: _chestStore!.Capture(),
                Greenhouse: _greenhouse, FruitTrees: _fruitTrees, Wallet: _wallet.CaptureState(),
                ShippingBin: _shippingBin!.Capture(), Pricing: _economyPricing!,
                Commerce: _commerceState, CommerceCatalog: _commerceCatalog,
                Fishing: _fishing, FishingCatalog: _fishingCatalog,
                FishingWorldSeed: (ulong?)_weather.Seed,
                Foraging: _foraging, ForagingCatalog: _foragingCatalog,
                ForagingOccupied: IsForagingTileOccupied);
            NpcRoster? candidateRoster = null;
            bool transitioned = DayTransitionRunner.TryRun(worldTicks, voluntarySleep, context,
                (wakeMap, wakeTicks) =>
                {
                    candidateRoster = new NpcRoster(MapDefinitions(), _schedules!, _playerAssets!,
                        _configuration.InteractionRange,
                        TimeSpan.FromSeconds(_configuration.InteractionResponseSeconds), wakeTicks);
                    return candidateRoster.CaptureStates(wakeMap.Id);
                },
                (plan, sleepIndex, candidate, candidateFarming, candidateFruitTrees) => CreateScene(
                    spawn: MapAssets.WakeSpawnName, state: candidate, sceneIndex: sleepIndex,
                    farming: candidateFarming, roster: candidateRoster, resources: _worldResources,
                    fruitTrees: candidateFruitTrees,
                    fishing: FishingState.Restore(candidate.Fishing, _fishingCatalog!,
                        _fishingResolver!, _farmingAssets!.Items),
                    foraging: ForagingSession.Restore(_foragingCatalog!, MapDefinitions(),
                        candidate.Foraging, candidate.Weather?.Seed ?? _weather.Seed, plan.FarmingDay,
                        _farmingAssets!.Items)),
                WriteSave,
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
                    _greenhouse = prepared.Greenhouse;
                    _fruitTrees = prepared.FruitTrees;
                    _fishing = prepared.Fishing ?? _fishing;
                    _foraging = prepared.Foraging ?? _foraging;
                    _weather = prepared.Candidate.Weather!;
                    _playerEnergy.RestoreState(prepared.Candidate.SavedPlayerEnergy,
                        prepared.Candidate.SavedPlayerMaximumEnergy, prepared.Candidate.SavedPlayerExhausted);
                    _wallet = Wallet.Restore(prepared.Candidate.Wallet, _economyPricing!);
                    _shippingBin = ShippingBin.Restore(prepared.Candidate.ShippingBin,
                        _farmingAssets!.Items, _economyPricing!);
                    SetShippingSummary(prepared.Candidate.ShippingSummary);
                    _commerceState = CommerceState.Restore(prepared.Candidate.Commerce,
                        _commerceCatalog!, _economyPricing!, _farmingAssets!.Items,
                        GameCalendar.DayIndex(prepared.Candidate.WorldTime.WorldTicks));
                    ResetShippingModalState();
                    ResetCommerceModalState();
                    _collapseBlocked = false;
                    _energyCollapsePending = false;
                    _collapseRetryRemaining = TimeSpan.Zero;
                    _uiState.CloseSleepPrompt();
                    _uiState.RefreshInventory(prepared.Farming.Inventory, prepared.Farming.Items);
                    PublishScene(prepared.WakeScene, prepared.SleepIndex, prepared.Candidate.SavedPlayerHealth,
                        alreadyPrepared: true);
                    RefreshCalendarText(force: true);
                    RefreshEconomyHud();
                    Notify(voluntarySleep
                        ? _configuration.Text.SleepSucceeded
                        : _configuration.Text.CollapseSucceeded);
                },
                scene =>
                {
                    if (!_scenes.DiscardPendingChange()) scene.Dispose();
                },
                message => Notify(_configuration.Text.SaveInvalid,
                    $"Transição de dia inválida: {message}"),
                result => Notify(_configuration.Text.SaveFailed, result.Error),
                PrepareSceneActivation, energyCollapse);
            if (transitioned && _developerToolsEnabled)
            {
                bool snapshotAdded = false;
                if (developerSnapshot is not null)
                {
                    snapshotAdded = true;
                    try { _developerSnapshots.Add(developerSnapshot); }
                    catch (Exception exception) when (exception is ArgumentException or InvalidDataException
                        or InvalidOperationException)
                    {
                        snapshotAdded = false;
                        _developerStatus = $"Transição canônica concluída; rewind indisponível: {exception.Message}";
                    }
                }
                else if (snapshotAttempt.Failure is string snapshotFailure)
                {
                    _developerStatus = $"Transição canônica concluída; rewind indisponível: {snapshotFailure}";
                }
                _developerDirty = false;
                if (snapshotAdded)
                    _developerStatus = "Transição canônica concluída; snapshot anterior disponível para rewind.";
                _developerOverrideUnsimulated = false;
            }
            if (transitioned) _developerWeatherCheckpoint = null;
            return transitioned;
        }
        finally
        {
            _transitionInProgress = false;
        }
    }

    private void TryReturnAfterCombatDefeat(bool retryRequested)
    {
        int farmIndex = Array.FindIndex(_maps, map => map.Id == "farm");
        NpcRoster? roster = null;
        if (_playerCombat.TryRescue(retryRequested,
            () =>
            {
                if (farmIndex < 0 || !_maps[farmIndex].Spawns.ContainsKey("start"))
                    throw new InvalidDataException("A Fazenda precisa do spawn seguro 'start'.");
                string source = _maps[_sceneIndex].Id;
                roster = new NpcRoster(MapDefinitions(), _schedules!, _playerAssets!,
                    _configuration.InteractionRange, TimeSpan.FromSeconds(_configuration.InteractionResponseSeconds));
                roster.RestoreStates(_npcRoster!.CaptureStates(source), source, _simulationClock.WorldTicks);
                return CreateScene("start", sceneIndex: farmIndex, roster: roster);
            },
            scene =>
            {
                scene.ValidateRescueSpawn();
                PrepareSceneActivation(scene);
            },
            scene =>
            {
                PublishScene(scene, farmIndex, alreadyPrepared: true);
                _npcRoster = roster!;
            },
            scene =>
            {
                if (!_scenes.DiscardPendingChange()) scene.Dispose();
            },
            error => NotifyCombat("Resgate bloqueado. X ou clique direito tenta de novo.", error)))
        {
            NotifyCombat("Você desmaiou e voltou à Fazenda com 10 HP.");
        }
    }

    private void PrepareSceneActivation(DemoScene scene)
    {
        using var measurement = Measure(ProfileStage.SceneActivation);
        _scenes.PrepareChange(scene);
    }

    /// <summary>Publica a cena sem executar gameplay neste update.</summary>
    private void PublishScene(DemoScene scene, int index, int? health = null, bool suppressInput = true,
        bool alreadyPrepared = false)
    {
        using var measurement = Measure(ProfileStage.ScenePublication);
        if (suppressInput)
        {
            _input.SuppressUntilAllReleased();
            _suppressInputUntilRelease = true;
        }
        _pendingAreaTransition = null;
        if (alreadyPrepared) _scenes.CommitPreparedChange();
        else
        {
            _scenes.RequestChange(scene);
            _scenes.Update(TimeSpan.Zero);
        }
        _sceneIndex = index;
        scene.Camera.Zoom = _worldZoom / 100f;
        ApplyDeveloperVisualState(scene);
        _arenaVisit = scene.Visit;
        _audio!.SetWeather(scene.OutdoorWeather);
        if (health is int value) _playerCombat.Restore(value);
        else _playerCombat.ClearTransient();
        if (scene.HasCombatArea) _playerCombat.ProtectArenaEntry();
        _fishingPause.Clear();
        ClosePlayerMenu();
    }

    /// <summary>
    /// Recalcula o texto compacto do cabeçalho apenas quando o bloco exibido muda. O calendário
    /// é derivado do relógio; a apresentação não possui data autoritativa própria.
    /// </summary>
    private void RefreshCalendarText(bool force)
    {
        long block = GameCalendar.DisplayBlockIndex(_simulationClock.WorldTicks);
        if (!force && block == _calendarBlock) return;

        using var measurement = Measure(ProfileStage.Calendar);
        _calendarBlock = block;
        long day = block / GameCalendar.DisplayBlocksPerDay;
        if (day != _calendarDateDay)
        {
            _calendarDateDay = day;
            _calendarDate = GameCalendar.FormatDate(_simulationClock.WorldTicks,
                _configuration.Text.SeasonNames, _configuration.Text.DateFormat);
            _calendarSeason = GameDate.FromDayIndex(day).SeasonIndex;
        }
        _calendarTime = GameCalendar.DisplayBlockText((int)(block % GameCalendar.DisplayBlocksPerDay));
    }

    private bool LoadSavedScene(bool notifyMissing = true)
    {
        SaveLoadResult<DemoSaveData> result;
        try
        {
            using (Measure(ProfileStage.Read))
                result = (_selectedSlot is null ? _saveStore : _profiles!.Open(_selectedSlot)).Load();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            result = new(SaveLoadStatus.IoError, Error: "O arquivo deste slot está indisponível.");
        }
        if (result.Status == SaveLoadStatus.Loaded)
            return RestoreLoadedData(result.Value!, notifyMissing, clearDeveloperHistory: true);
        if (!notifyMissing && result.Status != SaveLoadStatus.Missing)
            throw new InvalidDataException(result.Error ?? $"Não foi possível carregar '{_saveStore.FilePath}'.");
        if (notifyMissing)
            Notify(result.Status switch
            {
                SaveLoadStatus.Missing => _configuration.Text.SaveMissing,
                SaveLoadStatus.UnsupportedVersion => _configuration.Text.SaveUnsupported,
                SaveLoadStatus.IoError => _configuration.Text.SaveReadFailed,
                _ => _configuration.Text.SaveInvalid,
            }, result.Error);
        return false;
    }

    private bool RestoreLoadedData(DemoSaveData source, bool notifyInvalid, bool clearDeveloperHistory,
        int? hotbarIndex = null, NpcRuntimeState[]? npcRuntimeStates = null, bool useSavedAudio = false)
    {
        int index;
        (SimulationClock Clock, WorldState World) restoredState;
        FarmingSession restoredFarming;
        ResourceSession? restoredResources;
        NpcRoster restoredRoster;
        DemoSaveData data;
        ChestStore restoredChests;
        PlayerEnergyState restoredEnergy;
        Wallet restoredWallet;
        ShippingBin restoredShipping;
        CommerceState restoredCommerce;
        ValleyWeather restoredWeather;
        GreenhouseState restoredGreenhouse;
        FruitTreeCollection restoredFruitTrees;
        FishingState restoredFishing;
        ForagingSession restoredForaging;
        DroppedItemCollection restoredDroppedItems;
        bool legacyContent;
        DemoScene? nextScene = null;
        try
        {
            // O candidato migra e valida antes de adquirir recursos de cena.
            using (Measure(ProfileStage.Validate))
            {
                data = source.MigrateCalendar();
                legacyContent = SaveMigrationGuard.IsLegacyRevision(data.ContentRevision);
                SaveMigrationGuard.ValidateRevision(data.ContentRevision, data.Chests is not null);
                Vector2 restoredPlayerSize = _playerAssets!.Sheet.FrameSize.ToVector2();
                data = data.MigrateLegacyContent(_maps.Select(map => map.Data).ToArray(),
                    _worldResources!.Catalog, restoredPlayerSize, _propAssets!.Get);
                data = data.MigrateContentRevision(_maps.Select(map => map.Data).ToArray(),
                    restoredPlayerSize, _propAssets!.Get);
                restoredChests = ChestStore.Restore(data.Chests, _farmingAssets!.Items);
                ValidateChestDeclarations(restoredChests, requireAll: !legacyContent);
                index = data.Validate(_maps, _playerAssets!.Sheet.FrameSize.ToVector2(), _propAssets!,
                    _simulationClock, _farmingAssets!.Farmland, _worldResources!.Catalog,
                    out restoredResources);
                restoredWallet = Wallet.Restore(data.Wallet, _economyPricing!);
                restoredShipping = ShippingBin.Restore(data.ShippingBin, _farmingAssets!.Items,
                    _economyPricing!);
                data.ShippingSummary?.Validate(_economyPricing!, _farmingAssets!.Items);
            }
            using (Measure(ProfileStage.Restore))
            {
                restoredState = data.CreateRestoredState(_simulationClock);
                InitializeWorldAreas(restoredState.World);
                restoredWeather = data.Weather
                    ?? ValleyWeather.FromLegacy(GameCalendar.DayIndex(data.WorldTime.WorldTicks));
                restoredCommerce = CommerceState.Restore(data.Commerce, _commerceCatalog!,
                    _economyPricing!, _farmingAssets!.Items,
                    GameCalendar.DayIndex(data.WorldTime.WorldTicks)).EnsureItinerantOffer(
                        _commerceCatalog!, _farmingAssets!.Items, _economyPricing!,
                        restoredWeather.Seed, data.WorldTime.WorldTicks);
                restoredFarming = RestoreFarming(data);
                restoredRoster = new NpcRoster(MapDefinitions(), _schedules!, _playerAssets!,
                    _configuration.InteractionRange,
                    TimeSpan.FromSeconds(_configuration.InteractionResponseSeconds));
                restoredRoster.RestoreStates(data.Npcs, data.AreaId, data.WorldTime.WorldTicks);
                // O proprietário autorizou o acesso normal pela porta; saves antigos que
                // persistiram Unrestored são promovidos ao estado restaurado no carregamento,
                // sem mudar o DTO nem definir narrativa de restauração.
                restoredGreenhouse = GreenhouseState.FromNormalPlaySave(data.Greenhouse);
                restoredFruitTrees = FruitTreeCollectionSaveData.RestoreOrEmpty(
                    data.FruitTrees is null ? null : FruitTreeCollectionSaveData.FromEmbeddedSaveData(data.FruitTrees));
                restoredEnergy = new PlayerEnergyState();
                restoredEnergy.RestoreState(data.SavedPlayerEnergy, data.SavedPlayerMaximumEnergy,
                    data.SavedPlayerExhausted);
                restoredFishing = FishingState.Restore(data.Fishing, _fishingCatalog!, _fishingResolver!,
                    _farmingAssets!.Items);
                restoredForaging = ForagingSession.Restore(_foragingCatalog!, MapDefinitions(),
                    data.Foraging, restoredWeather.Seed,
                    GameCalendar.DayIndex(data.WorldTime.WorldTicks), _farmingAssets!.Items);
                restoredDroppedItems = DroppedItemCollection.Restore(data.DroppedItems, MapDefinitions(),
                    _farmingAssets!.Items);
            }
            nextScene = CreateScene(state: data, worldState: restoredState.World, sceneIndex: index,
                farming: restoredFarming, roster: restoredRoster, resources: restoredResources!,
                energy: restoredEnergy, fruitTrees: restoredFruitTrees, fishing: restoredFishing,
                foraging: restoredForaging, droppedItems: restoredDroppedItems);
            PrepareSceneActivation(nextScene);
            // A cena candidata já rebindou a navegação à colisão correta. Restaurar o estado
            // transitório depois do Enter e antes de publicar evita perder o cursor BFS capturado.
            if (npcRuntimeStates is not null) restoredRoster.RestoreRuntimeStates(npcRuntimeStates);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidDataException
            or InvalidOperationException or JsonException)
        {
            if (nextScene is not null)
            {
                if (!_scenes.DiscardPendingChange()) nextScene.Dispose();
            }
            string reason = $"Save inválido '{_saveStore.FilePath}': {exception.Message}";
            if (!notifyInvalid) throw new InvalidDataException(reason, exception);
            Notify(_configuration.Text.SaveInvalid, reason);
            return false;
        }

        PublishScene(nextScene, index, data.SavedPlayerHealth, alreadyPrepared: true);
        _playerEnergy = restoredEnergy;
        _wallet = restoredWallet;
        _shippingBin = restoredShipping;
        SetShippingSummary(data.ShippingSummary);
        _commerceState = restoredCommerce;
        ResetShippingModalState();
        ResetCommerceModalState();
        _worldResources = restoredResources;
        _chestStore = restoredChests;
        _legacyMigrationBackupPending = legacyContent;
        _worldState = restoredState.World;
        _simulationClock = restoredState.Clock;
        _farming = restoredFarming;
        _greenhouse = restoredGreenhouse;
        _fruitTrees = restoredFruitTrees;
        _fishing = restoredFishing;
        _foraging = restoredForaging;
        _droppedItems = restoredDroppedItems;
        _pickupNotices.Clear();
        _weather = restoredWeather;
        _playerProfile = data.Profile;
        _npcRoster = restoredRoster;
        ResetSimulationScheduler();
        _pendingAreaTransition = null;
        _uiState.ResetHotbar();
        _uiState.RefreshInventory(restoredFarming.Inventory, restoredFarming.Items);
        if (hotbarIndex is int selected) _uiState.SelectHotbar(selected);
        _audio!.Apply(useSavedAudio ? data.Audio : _menuPreferences?.Audio ?? data.Audio);
        RefreshAudioText();
        RefreshCalendarText(force: true);
        RefreshEconomyHud();
        ApplyDeveloperVisualState(nextScene);
        if (clearDeveloperHistory)
        {
            _developerSessionId = Guid.NewGuid();
            _developerSnapshots.Clear();
            _developerCheckpoint = null;
            _developerWeatherCheckpoint = null;
            _developerDirty = false;
            _developerOverrideUnsimulated = false;
            _developerStatus = "Save carregado; histórico de rewind limpo.";
        }
        if (nextScene.HasCombatArea && restoredFarming.Inventory.Count(FarmingItemIds.StarterSword) == 0)
            NotifyCombat("Sem espada? O suporte de ferramentas fica perto da casa.");
        else Notify(_configuration.Text.LoadSucceeded);
        return true;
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
        _showCombatNotice = false;
        _notification = text;
        _notificationRemaining = TimeSpan.FromSeconds(3);
        if (error is not null) Console.Error.WriteLine(error);
        else Console.WriteLine(text);
    }

    private void NotifyCombat(string text, string? error = null)
    {
        Notify(text, error);
        _showCombatNotice = true;
    }

    private void GrantArenaSword()
    {
        FarmingSession farming = _farming!;
        SwordGrantResult result = ArenaVisit.GrantSword(farming.Inventory, farming.Items);
        if (result == SwordGrantResult.Granted)
        {
            _uiState.RefreshInventory(farming.Inventory, farming.Items);
            NotifyCombat("Espada Simples recebida. Selecione-a na hotbar.");
        }
        else if (result == SwordGrantResult.InventoryFull)
            NotifyCombat("Inventário cheio. Libere um slot e volte à placa.");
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
            || _uiState.IsSleepPromptOpen || _collapseBlocked || _sceneCheck is not null
            || _scenes.Current is DemoScene { IsFishingActive: true }) return false;
        if (dialogueId == ArenaVisit.EntryDialogueId && _farming!.Inventory.Count(FarmingItemIds.StarterSword) == 0)
            dialogueId = ArenaVisit.SwordOfferDialogueId;
        _dialogue.Open(dialogueId == "weather.forecast" ? _forecasts[(int)_weather.Tomorrow]
            : _dialogues!.Get(dialogueId));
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

    /// <summary>
    /// Retângulo lógico ocupado pelo sprite atual do jogador, usando a mesma projeção quantizada
    /// da câmera e a escala da UI. Serve à hotbar móvel e nunca participa de colisão ou alvo.
    /// </summary>
    private Rectangle GetPlayerLogicalBounds(DemoScene scene)
    {
        Vector2 internalPosition = scene.Camera.WorldToInternal(scene.PlayerPosition);
        internalPosition = new Vector2(
            MathF.Round(internalPosition.X, MidpointRounding.AwayFromZero),
            MathF.Round(internalPosition.Y, MidpointRounding.AwayFromZero));
        Vector2 internalSize = scene.PlayerSize * scene.Camera.Zoom;
        Vector2 topLeft = _uiState.UiScale.ToLogical(internalPosition);
        Vector2 bottomRight = _uiState.UiScale.ToLogical(internalPosition + internalSize);
        int left = (int)MathF.Floor(topLeft.X);
        int top = (int)MathF.Floor(topLeft.Y);
        int right = (int)MathF.Ceiling(bottomRight.X);
        int bottom = (int)MathF.Ceiling(bottomRight.Y);
        return new Rectangle(left, top, Math.Max(1, right - left), Math.Max(1, bottom - top));
    }

    private bool IsMouseInputConsumedByUi(Vector2 windowPosition, Point windowSize) =>
        DemoUiPointer.IsConsumedByUi(_renderer!.Layout, _uiState.HudLayout, windowPosition, windowSize,
            _dialogue!.IsOpen, _uiState.IsMenuOpen, _diagnosticsVisible, _scenes.Current is DemoScene,
            _uiState.MenuBounds, _uiState.IsSleepPromptOpen, _uiState.UiScale.Scale,
            headerVisible: _uiState.ShowDiagnosticsAndHints, hotbarBounds: _uiState.HotbarBounds);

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

    private void RequestAreaTransition(MapAssets.Transition transition)
    {
        if (_pendingAreaTransition.HasValue || _areaFade.IsActive)
            throw new InvalidOperationException("Já existe uma transição de área em andamento.");
        if (_dayFade.IsActive || _transitionInProgress) return;
        int target = FindMapIndex(transition.TargetMap);
        if (target < 0)
            throw new InvalidOperationException("O destino validado não está mais registrado.");
        if (string.Equals(transition.TargetMap, GreenhouseDefinition.AreaId, StringComparison.Ordinal)
            && !GreenhouseRules.CanEnterInterior(_greenhouse))
        {
            Notify("A estufa está bloqueada até a restauração.");
            return;
        }
        _pendingAreaTransition = transition;
        _areaFade.Start();
    }

    private void OnClientSizeChanged(object? sender, EventArgs e)
    {
        if (_performanceRun is null) _input.SuppressUntilAllReleased();
        DisarmPlayerMenuPointer();
        EnforceMinimumWindowSize();
    }

    private void OnGameActivated(object? sender, EventArgs e)
    {
        // A entrada simulada já fornece solturas deliberadas, independentes do foco do desktop.
        if (_performanceRun is null) _suppressInputUntilRelease = true;
    }

    private void OnGameDeactivated(object? sender, EventArgs e)
    {
        if (_titleDiagnostics?.PlayerMenu?.Running != true) DisarmPlayerMenuPointer();
        if (_scenes.Current is DemoScene scene) scene.HandleFocusLost();
        _fishingPause.Clear();
    }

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
                ResetDeveloperSession();
                Window.ClientSizeChanged -= OnClientSizeChanged;
                Activated -= OnGameActivated;
                Deactivated -= OnGameDeactivated;
                DetachTitleInput();
                _titleAudio?.Dispose();
                int disposedTitleChannels = _titleAudio?.OwnedChannels ?? 0;
                _titleAudio = null;
                try
                {
                    _dialogue?.Close();
                    _scenes.Dispose();
                    _titleDiagnostics?.OnDispose(_sceneResources, _textInputAttached, disposedTitleChannels);
                    if (_sceneResources.ActiveScenes != 0 || _sceneResources.Textures != 0 || _sceneResources.Entities != 0)
                        throw new InvalidOperationException("Restaram recursos de cena após o descarte.");
                    Console.WriteLine("Recursos de cena após descarte: cenas=0; texturas=0; entidades=0.");
                }
                finally
                {
                    try { _farmingAssets?.Dispose(); _farmingAssets = null; }
                    finally
                    {
                        try
                        {
                            _audio?.Dispose();
                            if (_sceneCheck is not null && _audio is not null)
                                Console.WriteLine($"Canais de áudio após descarte: {_audio.OwnedChannels}.");
                            _audio = null;
                        }
                        finally
                        {
                            _renderer?.Dispose();
                            if (_renderer is not null)
                                Console.WriteLine($"Recursos de iluminação após descarte: {_renderer!.OwnedLightingResources}.");
                            _renderer = null;
                        }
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
