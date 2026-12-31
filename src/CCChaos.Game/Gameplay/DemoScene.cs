using System.Globalization;
using CCChaos.Engine.Collision;
using CCChaos.Engine.Combat;
using CCChaos.Engine.Entities;
using CCChaos.Engine.Input;
using CCChaos.Engine.Maps;
using CCChaos.Engine.Rendering;
using CCChaos.Engine.Scenes;
using CCChaos.Engine.Simulation;
using CCChaos.Engine.Targeting;
using CCChaos.Engine.World;
using CCChaos.Game.Combat;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;
using CCChaos.Game.Farming.FruitTrees;
using CCChaos.Game.Farming.Greenhouse;
using CCChaos.Game.Fishing;
using CCChaos.Game.Foraging;
using CCChaos.Game.Resources;
using CCChaos.Game.Tools;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CCChaos.Game;

internal sealed class DemoScene : IScene
{
    private readonly GraphicsDevice _graphicsDevice;
    private readonly SpriteRenderer _renderer;
    private readonly DemoConfiguration _configuration;
    private readonly ActionInput<DemoAction> _input;
    private readonly Func<bool> _isAutoRun;
    private readonly IMouseInputState _mouseInput;
    private readonly Func<Point> _getWindowSize;
    private readonly Func<Vector2, Point, bool> _isMouseInputConsumed;
    private readonly Func<bool> _isPointerInputCurrent;
    private readonly SceneResourceCounts _resources;
    private readonly MapAssets _area;
    private readonly NpcRoster _roster;
    private readonly Action<MapAssets.Transition> _requestTransition;
    private readonly Func<string, bool> _tryOpenDialogue;
    private readonly Func<bool> _requestSleep;
    private readonly Func<MapAssets.PropPlacement, bool>? _openContainer;
    private readonly Func<string, bool>? _openCommerce;
    private readonly EntityCollection _entities = new();
    private readonly DemoCharacter _player;
    private readonly DemoNpc[] _npcs;
    private readonly Entity[] _npcEntities;
    private readonly PropAssets _propAssets;
    private readonly AreaWorldState _areaState;
    private readonly DynamicObstacleGrid _collisionGrid;
    private readonly ResourceCollisionHydrator _resourceCollision;
    private readonly ResourceActionExecutor _resourceActions;
    private readonly TargetResolver _targetResolver;
    private readonly FarmingSession _farming;
    private readonly FarmingAssets _farmingAssets;
    private readonly DroppedItemCollection _droppedItems;
    private readonly Action<string, int>? _itemGained;
    private readonly ResourceSession _worldResources;
    private readonly FruitTreeCollection _fruitTrees;
    private readonly Texture2D _farmingTexture;
    private readonly Texture2D _farmingIconTexture;
    private readonly Texture2D _fruitTreeTexture;
    private readonly Texture2D _farmingPlantTexture;
    private readonly Texture2D _combatTexture;
    private readonly Func<GreenhouseState>? _getGreenhouse;
    private readonly TrainingDummy? _trainingDummy;
    private readonly GreenGel[] _enemies;
    private ValleyWeather _weather;
    private readonly int _season;
    private TileMapRenderer _mapRenderer;
    private readonly Texture2D _effectsAtlas;
    private readonly Texture2D _posesAtlas;
    private readonly SceneEffects _effects;
    private readonly FallingTree[] _falling = new FallingTree[4];
    private int _fallingCount;
    private readonly FallingWildTree[] _fallingWild = new FallingWildTree[4];
    private int _fallingWildCount;
    private MapAssets.DepthElement? _shakingTree;
    private string? _shakingWildTreeId;
    private float _shakeRemaining;
    private readonly Point _viewSize;
    private readonly Func<Vector2, bool> _supportsFootstep;
    private Rectangle? _playerPose;

    public AreaClimate Climate => _area.Climate;
    public Light2D[] Lights => _area.Lights;
    public int ActiveParticles => _effects.Count;
    public int PeakParticles => _effects.Peak;
    public long DroppedParticles => _effects.Dropped;
    public int VisualEvents => _effects.Events;
    public int TreeFalls { get; private set; }
    public ResourceStage ResourceStageOf(string id) => _worldResources.Get(id).Stage;
    public bool IsSoilTilled(int x, int y) => _farming.State.GetTile(AreaId, x, y).IsTilled;
    public bool IsSoilWet(int x, int y) => _farming.State.GetTile(AreaId, x, y).IsWatered;
    public int FarmingEffects { get; private set; }
    public int Season => _season;
    public WeatherKind OutdoorWeather => Climate == AreaClimate.Outdoor ? _weather.Today : WeatherKind.Sunny;

    public void SetWeather(ValleyWeather weather)
    {
        ArgumentNullException.ThrowIfNull(weather);
        if (weather.Day != _weather.Day)
            throw new InvalidOperationException("O clima da cena precisa corresponder ao dia atual.");
        _weather = weather;
    }

    private readonly ArenaEnemyCollision? _enemyCollision;
    private readonly bool _diagnosticCombat;
    public ArenaVisit? Visit { get; }
    private readonly PlayerCombatState _playerCombat;
    private readonly PlayerEnergyState _playerEnergy;
    private readonly CombatActionExecutor _combat;
    private readonly ToolActionState _toolAction = new();
    private readonly ToolUseHold _toolHold = new();
    private readonly Func<string?> _getSelectedItemId;
    private readonly FishingState _fishing;
    private readonly FishingCatalog? _fishingCatalog;
    private readonly FishingWaterResolver? _fishingResolver;
    private readonly Func<int> _getMinuteOfDay;
    private readonly Func<int> _getSeasonIndex;
    private readonly Func<WeatherKind> _getWeather;
    private readonly Func<long> _getDay;
    private readonly Func<ulong>? _getWorldSeed;
    private readonly Func<TitleKey, string>? _getText;
    private readonly ForagingSession _foraging;
    private readonly ForagingCatalog _foragingCatalog;
    private readonly Texture2D _foragingSprites;
    private readonly Texture2D _foragingIcons;
    private readonly Texture2D _farmPropsTexture;
    private readonly HashSet<Point> _foragingBlockedCells = [];
    private readonly HoldInputTracker<DemoAction> _holdInput = new();
    private FishingPhase _fishingPhase = FishingPhase.Idle;
    private FishingEncounter? _fishingEncounter;
    private FishingMinigame? _fishingMinigame;
    private TimeSpan _fishingTimer;
    private double _fishingBarSizeBonus;
    private double _fishingEscapePenaltyMultiplier = 1.0;
    private double _fishingTreasureChanceBonus;
    private TimeSpan _fishingCastElapsed;
    private float _fishingCastPower;
    private string? _fishingCastRodItemId;
    private Point _fishingCastDirection = new(0, 1);
    private double _fishingBiteTimeMultiplier = 1.0;
    private long _fishingMissedBites;
    private TimeSpan _fishingVisualElapsed;
    private bool _defeatPending;
    private readonly FarmSlot[] _farmSlots;
    private readonly DrawItem[] _farmDrawOrder;
    private DrawItem[] _drawOrder;
    private DrawItem[] _staticDrawOrder;
    private int _staticDrawCount;
    private int _drawCount;
    private int _farmDrawCount;
    private DemoNpc? _interactionTarget;
    private DemoNpc? _respondingNpc;
    private TileTarget? _selectedTarget;
    private TileTarget? _farmTarget;
    private string? _selectedTargetStatusText;
    private string? _farmingStatusText;

    private string? ActionFeedback
    {
        set => _farmingStatusText = value;
    }
    private bool _entered;
    private bool _disposed;
    private bool _nearBed;
    private bool _collisionOverlay;

    public Camera2D Camera { get; } = new();
    public bool FreeCamera { get; private set; }
    public string AreaId => _area.Id;
    public Vector2 PlayerPosition => _player.Entity.Position;
    public Vector2 PlayerSize => _player.Entity.Size;
    public int EntityCount => _entities.Count;
    public TileTarget? SelectedTarget => _selectedTarget;
    public HealthState PlayerHealth => _playerCombat.Health;
    public PlayerEnergyState PlayerEnergy => _playerEnergy;
    public bool HasCombatArea => Visit is not null;
    public int? TrainingDummyHealth => _trainingDummy?.Health.CurrentHealth;
    public int? TrainingDummyMaximumHealth => _trainingDummy?.Health.MaximumHealth;
    public bool CanCaptureDeveloperSnapshot => _enemies.All(enemy => enemy.IsDefeated)
        && (_trainingDummy is null || _trainingDummy.Health.CurrentHealth == TrainingDummy.MaximumHealth);
    public Vector2 PlayerCenter => _player.Entity.Position + _player.Entity.Size * 0.5f;
    public GreenGel? FirstEnemy => _enemies.Length > 0 ? _enemies[0] : null;
    public bool IsPlayerAttacking => _combat.IsAttacking;
    public bool IsPlayerRecoiling => _playerCombat.IsRecoiling;
    public bool IsFishingActive => _fishingPhase != FishingPhase.Idle;
    public bool FishingPausesWorldClock => _fishingPhase == FishingPhase.Minigame;
    public FishingPhase CurrentFishingPhase => _fishingPhase;
    public FishingEncounter? ActiveFishingEncounter => _fishingPhase is FishingPhase.Idle or FishingPhase.Casting
        ? null : _fishingEncounter;
    public FishingMinigame? ActiveFishingMinigame => _fishingPhase == FishingPhase.Minigame ? _fishingMinigame : null;
    public TimeSpan FishingTimerRemaining => _fishingPhase == FishingPhase.BiteWindow ? _fishingTimer : TimeSpan.Zero;
    public float FishingCastPower => _fishingPhase == FishingPhase.Casting ? _fishingCastPower : 0f;
    internal FishingState FishingState => _fishing;
    public int SlimeCount => _farming.Inventory.Count(FarmingItemIds.Slime);
    public int EnemyChases { get; private set; }
    public int EnemyLunges { get; private set; }
    public int SwordHits { get; private set; }
    public int GuardBlocks { get; private set; }
    public int AcceptedContacts { get; private set; }
    public int EnemyDefeats { get; private set; }
    public int PickupsCollected { get; private set; }

    public void SetSeasonPreview(int? season)
    {
        if (season is < 0 or >= GameCalendar.SeasonsPerYear)
            throw new ArgumentOutOfRangeException(nameof(season));
        _mapRenderer = _area.RendererForSeason(season ?? _season);
    }

    public void SetCollisionOverlay(bool enabled) => _collisionOverlay = enabled;

    public bool ShowPlayerHealth => _playerCombat.ShouldShowHealth(HasCombatArea);
    public bool IsPlayerGuarding => _playerCombat.IsGuarding;
    public Point PlayerFacing => _player.FacingDirection;
    public bool IsPlayerHitFlashing => _playerCombat.IsHitFlashing;
    internal AreaWorldState AreaState => _areaState;
    public string StatusText
    {
        get
        {
            if (_farmingStatusText is string farmingText) return farmingText;
            if (_selectedTargetStatusText is string selectionText) return selectionText;

            if (_respondingNpc is { ResponseVisible: true }) return _respondingNpc.ResponseText;
            if (_playerCombat.IsGuarding) return "Guarda frontal.";
            if (_interactionTarget is not null) return _configuration.Text.InteractionHint;
            if (_nearBed) return _configuration.Text.SleepHint;
            if (string.Equals(_areaState.AreaId, DemoTemporalProgression.MarkerAreaId, StringComparison.Ordinal))
                return DemoTemporalProgression.IsMarkerReached(_areaState)
                    ? _configuration.Text.TemporalMarkerReached
                    : _configuration.Text.TemporalMarkerPending;
            if (_foraging.ActiveEventView is ForagingEventView activeEvent)
                return $"{activeEvent.DisplayName}: {activeEvent.Description}";
            return _configuration.Text.NoInteractionHint;
        }
    }

    public DemoScene(GraphicsDevice graphicsDevice, SpriteRenderer renderer, DemoConfiguration configuration,
        ActionInput<DemoAction> input, IMouseInputState mouseInput, Func<Point> getWindowSize,
        Func<Vector2, Point, bool> isMouseInputConsumed, Func<bool> isPointerInputCurrent,
        SceneResourceCounts resources, PlayerAssets playerAssets, PropAssets propAssets, NpcRoster roster,
        MapAssets area, string spawn, Action<MapAssets.Transition> requestTransition, Func<string, bool> tryOpenDialogue,
        Func<bool> requestSleep, AreaWorldState areaState, Texture2D farmingTexture,
        Texture2D iconTexture, Texture2D fruitTreeTexture, Texture2D farmingPlantTexture,
        Texture2D combatTexture, EnemyCatalog enemyCatalog, PlayerCombatState playerCombat,
        PlayerEnergyState playerEnergy, FarmingSession farming, ResourceSession worldResources,
        FruitTreeCollection fruitTrees, Func<string?> getSelectedItemId, ValleyWeather weather, Texture2D effectsAtlas, Texture2D posesAtlas,
        string[] damageText, DroppedItemCollection droppedItems,
        FarmingAssets farmingAssets, DemoSaveData? state = null, ArenaVisit? retainedVisit = null,
        Vector2? initialPosition = null, PlayerProfile? profile = null, bool diagnosticCombat = false,
        Func<MapAssets.PropPlacement, bool>? openContainer = null, Func<GreenhouseState>? greenhouseState = null,
        Func<string, bool>? openCommerce = null, FishingState? fishing = null,
        FishingCatalog? fishingCatalog = null, FishingWaterResolver? fishingResolver = null,
        Func<int>? getMinuteOfDay = null, Func<int>? getSeasonIndex = null,
        Func<WeatherKind>? getWeather = null, Func<long>? getDay = null,
        Func<TitleKey, string>? getText = null, Func<ulong>? getWorldSeed = null,
        ForagingSession? foraging = null, ForagingCatalog? foragingCatalog = null,
        Texture2D? foragingSpriteTexture = null, Texture2D? foragingIconTexture = null,
        Func<bool>? isAutoRun = null, Action<string, int>? itemGained = null,
        Texture2D? farmPropsTexture = null)
    {
        _graphicsDevice = graphicsDevice;
        _renderer = renderer;
        _configuration = configuration;
        _input = input;
        _isAutoRun = isAutoRun ?? (() => true);
        _mouseInput = mouseInput;
        _getWindowSize = getWindowSize;
        _isMouseInputConsumed = isMouseInputConsumed;
        _isPointerInputCurrent = isPointerInputCurrent;
        _resources = resources;
        _area = area;
        _weather = weather;
        _season = GameDate.FromDayIndex(weather.Day).SeasonIndex;
        _mapRenderer = area.RendererForSeason(_season);
        _effectsAtlas = effectsAtlas;
        _posesAtlas = posesAtlas;
        _supportsFootstep = area.SupportsFootstep;
        _viewSize = new Point(configuration.Rendering.InternalWidth, configuration.Rendering.InternalHeight);
        _effects = new SceneEffects(configuration.WorldParticleCapacity, configuration.AtmosphereParticleCapacity,
            damageText);
        _itemGained = itemGained;
        _roster = roster;
        _propAssets = propAssets;
        _requestTransition = requestTransition;
        _tryOpenDialogue = tryOpenDialogue;
        _requestSleep = requestSleep;
        _diagnosticCombat = diagnosticCombat;
        _openContainer = openContainer;
        _openCommerce = openCommerce;
        _areaState = areaState;
        _farmingTexture = farmingTexture;
        _farmingIconTexture = iconTexture;
        _fruitTreeTexture = fruitTreeTexture;
        _farmingPlantTexture = farmingPlantTexture;
        _combatTexture = combatTexture;
        _getGreenhouse = greenhouseState;
        _playerCombat = playerCombat ?? throw new ArgumentNullException(nameof(playerCombat));
        _playerEnergy = playerEnergy ?? throw new ArgumentNullException(nameof(playerEnergy));
        ArgumentNullException.ThrowIfNull(enemyCatalog);
        _farming = farming;
        _farmingAssets = farmingAssets ?? throw new ArgumentNullException(nameof(farmingAssets));
        _droppedItems = droppedItems ?? throw new ArgumentNullException(nameof(droppedItems));
        _worldResources = worldResources;
        _fruitTrees = fruitTrees ?? throw new ArgumentNullException(nameof(fruitTrees));
        _getSelectedItemId = getSelectedItemId;
        _fishing = fishing ?? FishingState.CreateEmpty();
        _fishingCatalog = fishingCatalog;
        _fishingResolver = fishingResolver;
        _getMinuteOfDay = getMinuteOfDay ?? (() => 0);
        _getSeasonIndex = getSeasonIndex ?? (() => _season);
        _getWeather = getWeather ?? (() => OutdoorWeather);
        _getDay = getDay ?? (() => _weather.Day);
        _getWorldSeed = getWorldSeed;
        _getText = getText;
        _foraging = foraging ?? throw new ArgumentNullException(nameof(foraging));
        _foragingCatalog = foragingCatalog ?? throw new ArgumentNullException(nameof(foragingCatalog));
        _foragingSprites = foragingSpriteTexture ?? throw new ArgumentNullException(nameof(foragingSpriteTexture));
        _foragingIcons = foragingIconTexture ?? throw new ArgumentNullException(nameof(foragingIconTexture));
        _farmPropsTexture = farmPropsTexture ?? throw new ArgumentNullException(nameof(farmPropsTexture));
        _farmSlots = CreateFarmSlots(farming.Farmland, area.Id, configuration.TileSize);
        _farmDrawOrder = new DrawItem[Math.Max(1, _farmSlots.Length)];
        _collisionGrid = new DynamicObstacleGrid(_area.Map);
        _resourceCollision = new ResourceCollisionHydrator(_collisionGrid);
        _trainingDummy = area.TrainingDummy is MapAssets.TrainingDummyPlacement placement
            ? new TrainingDummy(placement)
            : null;
        _resourceActions = new ResourceActionExecutor(_worldResources, _farming, _resourceCollision,
            area.Id, InvalidateNpcNavigation, OnWorldChanged);
        _targetResolver = new TargetResolver(_collisionGrid, _areaState, _entities.Items,
            _configuration.TileSize, _configuration.InteractionRange);
        Camera.Zoom = _configuration.WorldZoomPercent / 100f;

        foreach (PlacedObjectState placed in _areaState.Enumerate())
        {
            PropAssets.PropDefinition def = _propAssets.Get(placed.DefinitionId);
            int tilesX = (int)(def.FootprintSize.X / _configuration.TileSize);
            int tilesY = (int)(def.FootprintSize.Y / _configuration.TileSize);
            _collisionGrid.AddObstacle(new Point(placed.TileX, placed.TileY), new Point(tilesX, tilesY));
        }
        // O mapa autorado deixa as células conversíveis livres; a cena restaura a colisão
        // inicial a partir do estado da sessão, que sobrevive às transições de área.
        _resourceCollision.Apply(_worldResources, area.Id);
        SyncForagingCollision();

        Vector2 spawnPosition = initialPosition ?? area.GetSpawn(spawn);
        if (initialPosition.HasValue && TileCollision.IsBlocked(_collisionGrid, spawnPosition, playerAssets.Sheet.FrameSize.ToVector2()))
            throw new InvalidDataException("A posição inicial do perfil está obstruída.");
        _player = new DemoCharacter("player", spawnPosition, playerAssets, PlayerProfile.Tint(profile?.Appearance ?? 0));
        if (diagnosticCombat && area.Id == ArenaVisit.EncounterAreaId)
        {
            _enemyCollision = new ArenaEnemyCollision(_collisionGrid, area.Spawns.Values, _player.Entity.Size);
            Visit = retainedVisit ?? ArenaVisit.Restore(enemyCatalog, state?.Combat?.Arena, _enemyCollision);
            _enemies = new GreenGel[Visit.Enemies.Count];
            for (int i = 0; i < _enemies.Length; i++)
                _enemies[i] = new GreenGel(Visit.Enemies[i], _enemyCollision);
        }
        else _enemies = [];

        var combatTargets = new ICombatTarget[(_trainingDummy is null ? 0 : 1) + _enemies.Length];
        int combatTargetCount = 0;
        if (_trainingDummy is TrainingDummy trainingDummy) combatTargets[combatTargetCount++] = trainingDummy;
        for (int i = 0; i < _enemies.Length; i++) combatTargets[combatTargetCount++] = _enemies[i];
        _combat = new CombatActionExecutor(_collisionGrid, combatTargets, RecordEnemyDefeat, OnSwordHit);
        _npcs = _roster.Actors.ToArray();
        _npcEntities = new Entity[_npcs.Length];

        _drawOrder = new DrawItem[16];
        _staticDrawOrder = new DrawItem[16];
        for (int i = 0; i < _npcs.Length; i++) _npcEntities[i] = _npcs[i].Character.Entity;
        // Itens estáticos ficam numa lista própria; o desenho copia essa faixa e acrescenta
        // somente atores ativos. A ordenação in-place nunca corrompe o conjunto estático.
        RebuildStaticDrawItems();

        if (state is not null) _player.RestoreState(state.Player);
        FollowPlayer();
    }

    public DemoSaveData CaptureState(DemoAudioSettings audio, WorldState worldState,
        SimulationClockState worldTime, DemoNpc.State[] npcs)
    {
        return DemoSaveData.Capture(_area.Id, _player.Entity.CaptureState(), npcs, audio, worldState, worldTime,
            _farming.State.CaptureState(), _worldResources.CaptureState(),
            DemoSaveData.CurrentCalendarVersion) with
        {
            Combat = CombatSaveData.Capture(_playerCombat.Health.CurrentHealth, Visit),
            Energy = EnergySaveData.Capture(_playerEnergy),
        };
    }

    public void Enter()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_entered) throw new InvalidOperationException("A cena já está ativa.");
        try
        {
            _entities.Add(_player.Entity);
            SyncNpcActivation(updateResources: false);
        }
        catch
        {
            _entities.Clear();
            throw;
        }
        _resources.EntitiesAdded(_entities.Count);
        _entered = true;
        _resources.SceneEntered();
    }

    public void ValidateCombatSnapshot(EnemyCatalog catalog, CombatSaveData snapshot)
    {
        snapshot.Validate(AreaId);
        if (_enemyCollision is not null) _ = ArenaVisit.Restore(catalog, snapshot.Arena, _enemyCollision);
    }

    public void ValidateRescueSpawn()
    {
        Vector2 position = _player.Entity.Position;
        Vector2 size = _player.Entity.Size;
        CombatBox footprint = CombatBox.FromPosition(position, size);
        if (TileCollision.IsBlocked(_collisionGrid, position, size)
            || _area.Transitions.Any(portal => portal.Region.Intersects(position, size))
            || _area.Props.Any(prop => footprint.Intersects(
                CombatBox.FromPosition(prop.Position, prop.Definition.FootprintSize)))
            || _npcs.Any(npc => npc.CurrentAreaId == AreaId && footprint.Intersects(
                CombatBox.FromPosition(npc.Character.Entity.Position, npc.Character.Entity.Size))))
            throw new InvalidDataException("O ponto de resgate na Fazenda está obstruído.");
    }

    private void RecordEnemyDefeat(GreenGel enemy)
    {
        if (!_entered || _playerCombat.Health.IsDefeated || Visit is null) return;
        Visit.RecordDefeat(enemy);
        EnemyDefeats++;
    }

    public void Exit()
    {
        if (!_entered) return;
        for (int index = 0; index < _npcs.Length; index++)
        {
            DemoNpc npc = _npcs[index];
            if (_entities.TryGet(npc.Id, out Entity? entity)
                && ReferenceEquals(entity, npc.Character.Entity)) npc.Deactivate();
        }
        _resources.EntitiesRemoved(_entities.Count);
        _entities.Clear();
        _interactionTarget = null;
        _respondingNpc = null;
        _selectedTarget = null;
        _selectedTargetStatusText = null;
        _combat.Cancel();
        _toolAction.Cancel();
        _toolHold.Reset();
        ResetFishing();
        _holdInput.Reset();
        _effects.Clear();
        _fallingCount = 0;
        _fallingWildCount = 0;
        _shakingTree = null;
        _shakingWildTreeId = null;
        _defeatPending = false;
        _entered = false;
        _resources.SceneExited();
    }

    /// <summary>
    /// Com Auto Run ativo, correr é o padrão e segurar Sprint reduz para caminhada; desativado,
    /// Sprint volta a multiplicar a velocidade. A exaustão continua escalando ambos os modos.
    /// </summary>
    internal static float CalculateMoveSpeed(float playerSpeed, float runSpeedMultiplier,
        float energyMultiplier, bool autoRun, bool sprintHeld)
    {
        bool running = autoRun != sprintHeld;
        return playerSpeed * (running ? runSpeedMultiplier : 1f) * energyMultiplier;
    }

    public void Update(TimeSpan elapsed)
    {
        if (!_entered) throw new InvalidOperationException("A cena precisa estar ativa para atualizar.");
        if (elapsed == TimeSpan.Zero || _playerCombat.Health.IsDefeated) return;
        _effects.Update(elapsed, OutdoorWeather, _season, Camera.GetVisibleWorldBounds(_viewSize), Camera.Zoom,
            _supportsFootstep);
        UpdateTrees((float)elapsed.TotalSeconds);
        SyncNpcActivation(updateResources: true);
        // Uma alteração de estado de recurso atualiza a colisão antes de mover atores.
        _resourceCollision.Apply(_worldResources, _area.Id);
        ItemDefinition? selectedItem = null;
        if (_getSelectedItemId() is string selectedItemId)
            _farming.Items.TryGet(selectedItemId, out selectedItem);
        _playerCombat.Update(elapsed);
        _holdInput.Update(elapsed, _input);
        bool fishingActiveAtStart = IsFishingActive;
        UpdateFishing(elapsed);
        if (!IsFishingActive && _fishing.PendingCatches.Count > 0) DeliverPendingCatches();
        if (selectedItem is not { IsWeapon: true }) _playerCombat.CancelGuard();
        _combat.CancelIfSelectionChanged(selectedItem);
        _toolHold.Observe(_input.IsHeld(DemoAction.UseTool), selectedItem?.Id);
        _toolAction.CancelIfSelectionChanged(selectedItem?.Id);
        ToolActionAdvance toolAdvance = _toolAction.Advance(elapsed);
        if (toolAdvance.Impact) ResolveToolImpact();
        CombatUpdateResult combatUpdate = _combat.Advance(elapsed);
        SwordHits += combatUpdate.HitCount;
        if (combatUpdate.Message is string combatMessage) ActionFeedback = combatMessage;
        _trainingDummy?.Update(elapsed);
        _player.OutlineColor = _playerCombat.IsHitFlashing ? new Color(255, 120, 100) : null;
        if (_input.IsPressed(DemoAction.ToggleCamera)) FreeCamera = !FreeCamera;
        Vector2 direction = _input.GetMovement(DemoAction.MoveLeft, DemoAction.MoveRight, DemoAction.MoveUp, DemoAction.MoveDown);
        float moveSpeed = CalculateMoveSpeed(_configuration.PlayerSpeed, _configuration.RunSpeedMultiplier,
            _playerEnergy.MovementSpeedMultiplier, _isAutoRun(), _input.IsHeld(DemoAction.Sprint));
        Point internalSize = GetInternalSize();
        if (FreeCamera)
        {
            Camera.Position += direction * _configuration.CameraSpeed * (float)elapsed.TotalSeconds;
            Camera.ClampToWorld(_area.Map.PixelSize.ToVector2(), internalSize);
        }
        else if (_playerCombat.IsRecoiling)
        {
            _player.Entity.Position = _playerCombat.AdvanceRecoil(_player.Entity.Position,
                _player.Entity.Size, _collisionGrid, elapsed);
            FollowPlayer();
        }
        else if (!_combat.IsAttacking && !_playerCombat.IsGuarding && !_toolAction.IsActive && !IsFishingActive)
        {
            Vector2 previous = _player.Entity.Position;
            _player.Move(_collisionGrid, direction * moveSpeed * (float)elapsed.TotalSeconds);
            if (Climate == AreaClimate.Outdoor && previous != _player.Entity.Position)
            {
                Vector2 feet = PlayerCenter + new Vector2(0, _player.Entity.Size.Y / 2 - 1);
                if (_area.SupportsFootstep(feet))
                    _effects.Walk(feet - (_player.Entity.Position - previous), feet, _weather.IsRainy);
            }
            FollowPlayer();
            for (int i = 0; i < _area.Transitions.Count; i++)
            {
                MapAssets.Transition transition = _area.Transitions[i];
                if (TransitionInteraction.TriggersOnContact(transition, _player.Entity.Position,
                    _player.Entity.Size))
                {
                    _requestTransition(transition);
                    return;
                }
            }
        }

        UpdateEnemies(elapsed);
        if (_defeatPending) return;
        UpdateDroppedItems((float)elapsed.TotalSeconds);

        _player.UpdateAnimation(
            FreeCamera || _combat.IsAttacking || _playerCombat.IsGuarding || _toolAction.IsActive || IsFishingActive
                ? Vector2.Zero : direction,
            !FreeCamera && !_combat.IsAttacking && !_playerCombat.IsGuarding && !_toolAction.IsActive
                && !IsFishingActive && direction != Vector2.Zero,
            elapsed);
        _nearBed = !FreeCamera && !IsFishingActive && IsNearSleepPoint();
        _farmTarget = null;
        Point windowSize = _getWindowSize();
        // Enquanto o draw não publicou o layout atual, nenhum clique usa uma transformação defasada.
        bool pointerConsumed = !_isPointerInputCurrent()
            || _isMouseInputConsumed(_mouseInput.Position, windowSize);
        TileTarget? cursorTarget = pointerConsumed
            ? null
            : _targetResolver.GetCursorTarget(_mouseInput.Position, windowSize, Camera, _renderer.Layout,
                _player.Entity);
        TileTarget? directionalTarget = null;
        if (!FreeCamera)
        {
            directionalTarget = _targetResolver.GetDirectionalTarget(_player.Entity, _player.FacingDirection);

            if (!IsFishingActive
                && (_input.IsPressed(DemoAction.PlaceObject) || _input.IsPressed(DemoAction.RemoveObject)))
            {
                if (directionalTarget is TileTarget resolved)
                {
                    if (_input.IsPressed(DemoAction.PlaceObject)) TryPlaceObject(resolved.TilePosition);
                    else if (!TryRemoveCrabPotAt(resolved) && resolved.PlacedObject is not null)
                        TryRemoveObject(resolved);
                }
            }

            bool mouseUse = _mouseInput.WasLeftPressed;
            bool usePressed = _input.IsPressed(DemoAction.UseTool);
            if (!_defeatPending && !IsFishingActive && !fishingActiveAtStart
                && !_playerCombat.IsGuarding)
            {
                if (usePressed && !(mouseUse && pointerConsumed))
                {
                    if (selectedItem is { Category: ItemCategory.FishingRod })
                    {
                        BeginFishingCharge(selectedItem, mouseUse ? cursorTarget : directionalTarget);
                    }
                    else if (selectedItem is { Category: ItemCategory.CrabPot })
                    {
                        TryPlaceCrabPot(selectedItem, mouseUse ? cursorTarget : directionalTarget);
                    }
                    else if (selectedItem is { IsWeapon: true })
                    {
                        Vector2? pointerWorld = null;
                        if (mouseUse
                            && _targetResolver.TryCursorToWorld(_mouseInput.Position, windowSize, Camera,
                                _renderer.Layout, out Vector2 world))
                            pointerWorld = world;
                        if (_combat.TryBegin(selectedItem, _player.Entity.Position, _player.Entity.Size,
                                _player.FacingDirection, pointerWorld))
                        {
                            _player.Face(_combat.Direction);
                            ActionFeedback = null;
                        }
                    }
                    else
                    {
                        StartToolAction(selectedItem, mouseUse ? cursorTarget : directionalTarget, mouseUse);
                    }
                }
                else if (!usePressed && _toolHold.WantsRepeat(_toolAction.IsActive, pointerConsumed,
                             cursorTarget is not null, directionalTarget is not null))
                {
                    StartToolAction(selectedItem, _toolHold.UsesMouse ? cursorTarget : directionalTarget,
                        _toolHold.UsesMouse);
                }
            }

            // O realce segue o cursor quando ele está no mundo; teclado usa o tile à frente.
            TileTarget? farmPreview = pointerConsumed ? directionalTarget : cursorTarget;
            if (farmPreview is TileTarget farmCandidate && IsFarmingTarget(farmCandidate.TilePosition))
            {
                _farmTarget = farmCandidate;
            }
        }

        if (!IsFishingActive
            && (_input.IsPressed(DemoAction.InspectTarget) || _mouseInput.WasMiddlePressed) && !pointerConsumed)
        {
            TileTarget? inspectTarget = cursorTarget
                ?? (_mouseInput.WasMiddlePressed ? null : directionalTarget);
            _selectedTarget = inspectTarget is TileTarget candidate && candidate.HasInteractable ? candidate : null;
            _selectedTargetStatusText = _selectedTarget is TileTarget selected ? FormatTargetStatus(selected) : null;
        }

        // Update segue a ordem dos dados; ordenar o draw não muda a ordem dos comportamentos.
        if (!FishingPausesWorldClock)
            for (int i = 0; i < _npcs.Length; i++) _npcs[i].Update(elapsed, _player);
        // Uma viagem concluída muda a área lógica no mesmo update; a projeção antiga sai antes do alvo/interação.
        SyncNpcActivation(updateResources: true);
        Entity? target = FreeCamera ? null : InteractionQuery.FindNearest(_player.Entity, _npcEntities, _configuration.InteractionRange);
        _interactionTarget = null;
        for (int i = 0; i < _npcs.Length; i++)
            if (ReferenceEquals(_npcs[i].Character.Entity, target)) _interactionTarget = _npcs[i];

        bool mouseCheck = _mouseInput.WasRightPressed;
        if (!_defeatPending && !IsFishingActive && _input.IsPressed(DemoAction.CheckAction)
            && !(mouseCheck && pointerConsumed))
            TryCheckAction(mouseCheck ? cursorTarget : directionalTarget, mouseCheck);

        for (int i = 0; i < _npcs.Length; i++) _npcs[i].SetTarget(ReferenceEquals(_npcs[i], _interactionTarget));
        RevalidateSelectedTarget();
        UpdatePose(selectedItem?.Id);
    }

    public int CollectArenaPickups()
    {
        if (Visit is null || !_entered || FreeCamera || _playerCombat.Health.IsDefeated) return 0;
        Vector2 center = _player.Entity.Position + _player.Entity.Size * 0.5f;
        int collected = Visit.Collect(center, _collisionGrid, _farming.Inventory, _farming.Items);
        PickupsCollected += collected;
        if (collected > 0)
        {
            _effects.Pickup(center);
            ActionFeedback = "Gosma coletada.";
            NotifyItemGained(FarmingItemIds.Slime, collected);
        }
        return collected;
    }

    /// <summary>Devolve true uma única vez após o jogador chegar a zero de HP nesta cena.</summary>
    /// <summary>Cancela uma ação transitória sem aplicar impacto ou custo quando um modal assume o controle.</summary>
    public void CancelToolAction()
    {
        _toolAction.Cancel();
        _toolHold.Reset();
        _effects.CancelPose();
        _playerPose = null;
        if (_fishingPhase != FishingPhase.Idle)
        {
            ActionFeedback = FishingText(TitleKey.FishingCastCancelled, "Lançamento cancelado.");
            ResetFishing();
            _holdInput.Reset();
        }
    }

    /// <summary>Libera sessão e input contínuo quando a janela perde foco, sem registrar fuga.</summary>
    public void HandleFocusLost()
    {
        CancelToolAction();
        _combat.Cancel();
        _holdInput.Reset();
    }

    private string FishingText(TitleKey key, string fallback) => _getText?.Invoke(key) ?? fallback;

    internal bool TryFindDropTile(out Point tile)
    {
        int tileSize = _configuration.TileSize;
        return DroppedItemCollection.TryChooseDropTile(_area.Map.Width, _area.Map.Height, PlayerTile,
            PlayerFacing,
            (x, y) => _collisionGrid.IsSolid(x, y) || _droppedItems.OccupiesTile(_area.Id, x, y, tileSize),
            out tile);
    }

    internal DroppedItem SpawnDroppedItem(Point tile, InventorySlot slot)
    {
        if (slot.IsEmpty) throw new ArgumentException("A pilha vazia não pode ser largada no chão.", nameof(slot));
        int tileSize = _configuration.TileSize;
        int x = tile.X * tileSize + tileSize / 2;
        int y = tile.Y * tileSize + tileSize / 2;
        return _droppedItems.Add(_area.Id, slot.ItemId!, slot.Quantity, slot.Quality, x, y);
    }

    private void UpdateDroppedItems(float seconds)
    {
        _droppedItems.Advance(seconds, _area.Id);
        if (FreeCamera) return;
        DroppedPickupResult pickup = _droppedItems.CollectNear(_area.Id, PlayerCenter,
            DroppedItemCollection.PickupRadius, _farming.Inventory, _farming.Items);
        if (pickup.InventoryFull)
        {
            ActionFeedback = _farming.Messages.InventoryFull;
            return;
        }
        if (!pickup.Collected || pickup.ItemId is null) return;
        _effects.Pickup(PlayerCenter);
        string name = _farming.Items.TryGet(pickup.ItemId, out ItemDefinition? item) && item is not null
            ? item.DisplayName : pickup.ItemId;
        ActionFeedback = $"{name} +{pickup.Quantity}";
        NotifyItemGained(pickup.ItemId, pickup.Quantity);
    }

    private void NotifyItemGained(string? itemId, int quantity)
    {
        if (quantity <= 0 || string.IsNullOrWhiteSpace(itemId)) return;
        _itemGained?.Invoke(itemId!, quantity);
    }

    private void NotifyForageGain(ForageActionOutcome outcome)
    {
        if (outcome.Rewards is { Count: > 0 } rewards)
        {
            foreach (ForageReward reward in rewards)
                NotifyItemGained(reward.ItemId, reward.Quantity);
            return;
        }
        if (outcome.ItemId is string itemId && outcome.Quantity > 0)
            NotifyItemGained(itemId, outcome.Quantity);
    }

    private Point PlayerTile => new(
        (int)MathF.Floor(PlayerCenter.X / _configuration.TileSize),
        (int)MathF.Floor(PlayerCenter.Y / _configuration.TileSize));

    private void ResetFishing()
    {
        _fishingPhase = FishingPhase.Idle;
        _fishingEncounter = null;
        _fishingMinigame = null;
        _fishingTimer = TimeSpan.Zero;
        _fishingBarSizeBonus = 0;
        _fishingEscapePenaltyMultiplier = 1.0;
        _fishingTreasureChanceBonus = 0;
        _fishingCastElapsed = TimeSpan.Zero;
        _fishingCastPower = 0f;
        _fishingCastRodItemId = null;
        _fishingCastDirection = new Point(0, 1);
        _fishingBiteTimeMultiplier = 1.0;
        _fishingMissedBites = 0;
        _fishingVisualElapsed = TimeSpan.Zero;
    }

    private void UpdateFishing(TimeSpan elapsed)
    {
        if (_fishingPhase == FishingPhase.Idle) return;
        if (_fishingCatalog is null || _fishingResolver is null)
        {
            ResetFishing();
            return;
        }
        _fishingVisualElapsed += elapsed;
        if (_fishingPhase == FishingPhase.Casting)
        {
            _fishingCastElapsed += elapsed;
            _fishingCastPower = FishingCastRules.EvaluatePower(_fishingCastElapsed);
            if (_input.IsReleased(DemoAction.UseTool)) ReleaseFishingCast(_fishingCastPower);
            return;
        }
        if (_fishingEncounter is null)
        {
            ResetFishing();
            return;
        }
        switch (_fishingPhase)
        {
            case FishingPhase.Waiting:
                if (_input.IsPressed(DemoAction.UseTool))
                {
                    ActionFeedback = FishingText(TitleKey.FishingCastCancelled, "Lançamento cancelado.");
                    ResetFishing();
                    _holdInput.Reset();
                    return;
                }
                _fishingTimer -= elapsed;
                if (_fishingTimer <= TimeSpan.Zero)
                {
                    _fishingPhase = FishingPhase.BiteWindow;
                    _fishingTimer = TimeSpan.FromSeconds(_fishingCatalog.Minigame.BiteWindowSeconds);
                    ActionFeedback = FishingText(TitleKey.FishingBite, "Mordida! Pressione para fisgar!");
                }
                break;
            case FishingPhase.BiteWindow:
                if (_input.IsPressed(DemoAction.UseTool))
                {
                    if (_fishingEncounter.RequiresMinigame)
                    {
                        _fishingMinigame = new FishingMinigame(_fishingEncounter.Seed,
                            _fishingCatalog.Minigame, _fishingEncounter.Species, _fishingBarSizeBonus,
                            _fishingEscapePenaltyMultiplier,
                            _fishingCatalog.GetBehavior(_fishingEncounter.Species.Behavior),
                            _fishingTreasureChanceBonus, firstCatch: _fishing.Records.Count == 0);
                        _fishingPhase = FishingPhase.Minigame;
                        _fishingTimer = TimeSpan.Zero;
                        ActionFeedback = null;
                    }
                    else
                    {
                        _fishingPhase = FishingPhase.Quick;
                        _fishingTimer = TimeSpan.FromSeconds(
                            Math.Max(0.15, _fishingCatalog.Minigame.CastSeconds));
                        ActionFeedback = FishingText(TitleKey.FishingQuickRetrieve,
                            "Recolhendo a captura...");
                    }
                }
                else
                {
                    _fishingTimer -= elapsed;
                    if (_fishingTimer <= TimeSpan.Zero)
                    {
                        // Como no Stardew Valley, perder a janela de mordida não solta o peixe:
                        // ele permanece na linha e volta a morder após uma nova espera determinística.
                        _fishingMissedBites++;
                        double nextBite = FishingEncounterRules.RollRecurringBiteSeconds(
                            _fishingCatalog.Minigame, _fishingEncounter.Seed, _fishingMissedBites,
                            _fishingBiteTimeMultiplier);
                        _fishingEncounter = _fishingEncounter with { BiteSeconds = nextBite };
                        _fishingPhase = FishingPhase.Waiting;
                        _fishingTimer = TimeSpan.FromSeconds(nextBite);
                        ActionFeedback = null;
                    }
                }
                break;
            case FishingPhase.Quick:
                _fishingTimer -= elapsed;
                if (_fishingTimer <= TimeSpan.Zero)
                    CompleteCatch(perfect: false, treasureCollected: false, fromMinigame: false);
                break;
            case FishingPhase.Minigame:
                if (_fishingMinigame is null)
                {
                    ResetFishing();
                    return;
                }
                _fishingMinigame.Update(elapsed, _holdInput);
                if (_fishingMinigame.IsFinished) CompleteFishingMinigame();
                break;
        }
    }

    private void CompleteFishingMinigame()
    {
        FishingMinigame minigame = _fishingMinigame!;
        if (!minigame.Captured)
        {
            _fishing.RecordEscape();
            ActionFeedback = FishingText(TitleKey.FishingEscaped, "O peixe escapou.");
            ResetFishing();
            return;
        }
        CompleteCatch(minigame.Perfect, minigame.TreasureCollected, fromMinigame: true);
    }

    /// <summary>
    /// Conclui uma captura ativa ou de recolhimento rápido. O registro da coleção ocorre uma
    /// única vez na captura válida; se o inventário estiver cheio, o resultado fica pendente
    /// em <see cref="FishingState.PendingCatches"/> e é entregue depois sem duplicar o registro.
    /// </summary>
    private void CompleteCatch(bool perfect, bool treasureCollected, bool fromMinigame)
    {
        FishingEncounter encounter = _fishingEncounter!;
        CropQuality quality = fromMinigame
            ? FishingEncounterRules.ComputeQuality(perfect, encounter.SizeCm, encounter.Species)
            : FishingEncounterRules.ComputeBaseQuality(encounter.SizeCm, encounter.Species);
        string? treasureId = null;
        if (fromMinigame && treasureCollected)
        {
            treasureId = FishingEncounterRules.SelectTreasure(_fishingCatalog!, encounter.SeasonIndex,
                encounter.Weather, encounter.Seed);
        }
        var grants = new List<FishingGrant> { new(encounter.ItemId, 1, quality) };
        if (treasureId is not null) grants.Add(new FishingGrant(treasureId, 1));
        if (FishingTransaction.TryGrant(_farming.Inventory, _farming.Items, grants))
        {
            FishingCatchUpdate? update = encounter.IsCatch
                ? _fishing.RecordCatch(encounter.ItemId, encounter.SizeCm, quality,
                    encounter.RegionId, encounter.Day, FishingCatchMethod.Rod)
                : null;
            ActionFeedback = BuildCatchFeedback(encounter, quality, update, perfect, treasureId);
            foreach (FishingGrant grant in grants)
                NotifyItemGained(grant.ItemId, grant.Quantity);
            ResetFishing();
            return;
        }
        var pending = new FishingPendingCatch(encounter.ItemId, encounter.SizeCm, quality, perfect,
            encounter.RegionId, encounter.Day, FishingCatchMethod.Rod, treasureId);
        if (_fishing.AddPendingCatch(pending))
        {
            FishingCatchUpdate? update = encounter.IsCatch
                ? _fishing.RecordCatch(encounter.ItemId, encounter.SizeCm, quality,
                    encounter.RegionId, encounter.Day, FishingCatchMethod.Rod)
                : null;
            ActionFeedback = FormatCatchFeedback(encounter.ItemId, encounter.SizeCm, quality, update,
                perfect, treasureId, encounter.IsCatch) + " " + FishingText(TitleKey.FishingPendingStored,
                "Sem espaço: captura guardada para entrega posterior.");
        }
        else
        {
            ActionFeedback = FishingText(TitleKey.FishingNoSpace, "Sem espaço na mochila.");
        }
        ResetFishing();
    }

    /// <summary>Entrega capturas guardadas por falta de espaço quando o inventário volta a ter lugar.</summary>
    private void DeliverPendingCatches()
    {
        if (_fishingCatalog is null) return;
        int index = 0;
        int attempts = 0;
        while (index < _fishing.PendingCatches.Count && attempts < FishingState.MaximumPendingCatches)
        {
            attempts++;
            FishingPendingCatch pending = _fishing.PendingCatches[index];
            var grants = new List<FishingGrant> { new(pending.SpeciesItemId, 1, pending.Quality) };
            if (pending.TreasureItemId is not null) grants.Add(new FishingGrant(pending.TreasureItemId, 1));
            if (!FishingTransaction.TryGrant(_farming.Inventory, _farming.Items, grants))
            {
                index++;
                continue;
            }
            _fishing.RemovePendingCatchAt(index);
            foreach (FishingGrant grant in grants)
                NotifyItemGained(grant.ItemId, grant.Quantity);
            _farming.Items.TryGet(pending.SpeciesItemId, out ItemDefinition? definition);
            string name = definition?.DisplayName ?? pending.SpeciesItemId;
            ActionFeedback = string.Format(CultureInfo.InvariantCulture,
                FishingText(TitleKey.FishingPendingDeliveredFormat, "Captura pendente entregue: {0}"),
                name);
        }
    }

    private string BuildCatchFeedback(FishingEncounter encounter, CropQuality quality,
        FishingCatchUpdate? update, bool perfect, string? treasureId) =>
        FormatCatchFeedback(encounter.ItemId, encounter.SizeCm, quality, update, perfect, treasureId,
            detailed: encounter.IsCatch);

    private string BuildCrabPotFeedback(CrabPotState pot, FishingCatchUpdate? update)
    {
        string itemId = pot.PendingItemId!;
        if (update is not null)
            return FormatCatchFeedback(itemId, pot.PendingSizeCm, pot.PendingQuality, update,
                perfect: false, treasureId: null, detailed: true);
        _farming.Items.TryGet(itemId, out ItemDefinition? definition);
        string name = definition?.DisplayName ?? itemId;
        return string.Format(CultureInfo.InvariantCulture,
            FishingText(TitleKey.FishingCrabPotCollectedFormat, "Covo coletado: {0}"), name);
    }

    private string FormatCatchFeedback(string itemId, double sizeCm, CropQuality quality,
        FishingCatchUpdate? update, bool perfect, string? treasureId, bool detailed)
    {
        _farming.Items.TryGet(itemId, out ItemDefinition? definition);
        string name = definition?.DisplayName ?? itemId;
        string message = detailed
            ? string.Format(CultureInfo.InvariantCulture,
                FishingText(TitleKey.FishingCaughtDetailFormat,
                    "Você capturou {0} ({1:0.0} cm, {2})!"), name, sizeCm, QualityText(quality))
            : string.Format(CultureInfo.InvariantCulture,
                FishingText(TitleKey.FishingCaughtFormat, "Você capturou {0}!"), name);
        if (perfect)
            message += " " + FishingText(TitleKey.FishingPerfect, "Captura perfeita!");
        if (update is { FirstCatch: true })
            message += " " + FishingText(TitleKey.FishingFirstCatch, "Primeira captura!");
        else if (update is { NewSizeRecord: true } or { NewQualityRecord: true })
            message += " " + FishingText(TitleKey.FishingNewRecord, "Novo recorde!");
        if (treasureId is not null)
        {
            _farming.Items.TryGet(treasureId, out ItemDefinition? treasure);
            string treasureName = treasure?.DisplayName ?? treasureId;
            message += " " + FishingText(TitleKey.FishingTreasureFound, "Tesouro encontrado!")
                + " (" + treasureName + ")";
        }
        return message;
    }

    private string QualityText(CropQuality quality) => quality switch
    {
        CropQuality.Normal => FishingText(TitleKey.QualityNormal, "Comum"),
        CropQuality.Silver => FishingText(TitleKey.QualitySilver, "Prata"),
        CropQuality.Gold => FishingText(TitleKey.QualityGold, "Ouro"),
        CropQuality.Iridium => FishingText(TitleKey.QualityIridium, "Irídio"),
        _ => FishingText(TitleKey.QualityNormal, "Comum"),
    };

    private bool TryResolveCrabPotTarget(TileTarget? preferred, out FishingWaterTarget water)
    {
        water = default;
        if (_fishingResolver is null) return false;
        Point playerTile = PlayerTile;
        if (preferred is TileTarget target)
        {
            Point tile = target.TilePosition;
            if (Math.Abs(tile.X - playerTile.X) <= 1 && Math.Abs(tile.Y - playerTile.Y) <= 1
                && _fishingResolver.TryResolve(AreaId, tile.X, tile.Y, out water) && water.Depth <= 1)
                return true;
        }
        Point facing = _player.FacingDirection;
        int fx = playerTile.X + facing.X;
        int fy = playerTile.Y + facing.Y;
        return _fishingResolver.TryResolve(AreaId, fx, fy, out water) && water.Depth <= 1;
    }

    private void BeginFishingCharge(ItemDefinition selected, TileTarget? target)
    {
        if (_fishingCatalog is null || _fishingResolver is null) return;
        if (!_fishingCatalog.TryGetRod(selected.Id, out FishingRodDefinition? rod) || rod is null
            || _farming.Inventory.Count(selected.Id) < 1)
        {
            ActionFeedback = FishingText(TitleKey.FishingNoRod, "Selecione uma vara de pesca.");
            return;
        }
        Point playerTile = PlayerTile;
        Point facing = _player.FacingDirection;
        if (!_fishingResolver.TryResolveCastDirection(AreaId, playerTile.X, playerTile.Y,
                facing.X, facing.Y, target?.TilePosition.X, target?.TilePosition.Y, rod.Reach,
                out Point direction))
        {
            ActionFeedback = FishingText(TitleKey.FishingCastFailed, "Não há água ao alcance.");
            return;
        }
        _toolAction.Cancel();
        _combat.Cancel();
        _effects.CancelPose();
        _playerPose = null;
        ResetFishing();
        _fishingPhase = FishingPhase.Casting;
        _fishingCastRodItemId = selected.Id;
        _fishingCastDirection = direction;
        ActionFeedback = null;
        _holdInput.Reset();
        _player.Face(direction);
    }

    private void ReleaseFishingCast(float power)
    {
        string? rodId = _fishingCastRodItemId;
        Point direction = _fishingCastDirection;
        ResetFishing();
        _holdInput.Reset();
        if (_fishingCatalog is null || _fishingResolver is null) return;
        if (rodId is null || !_fishingCatalog.TryGetRod(rodId, out FishingRodDefinition? rod)
            || rod is null || _farming.Inventory.Count(rodId) < 1)
        {
            ActionFeedback = FishingText(TitleKey.FishingNoRod, "Selecione uma vara de pesca.");
            return;
        }
        // Como no nível 0 de Stardew, todo lançamento consome 8 de energia, inclusive ao falhar.
        _playerEnergy.Spend(FishingCatalog.RodCastEnergyCost);
        Point playerTile = PlayerTile;
        if (!_fishingResolver.TryResolvePowerCast(AreaId, playerTile.X, playerTile.Y,
                direction.X, direction.Y, power, rod.Reach, out FishingWaterTarget water))
        {
            ActionFeedback = FishingText(TitleKey.FishingCastFailed, "Não há água ao alcance.");
            return;
        }
        if (!string.Equals(_fishing.EquippedRodItemId, rodId, StringComparison.Ordinal))
            _fishing.TryEquipRod(rodId, _fishingCatalog);
        if (_fishing.EquippedRodItemId is null
            || !_fishingCatalog.TryGetRod(_fishing.EquippedRodItemId, out FishingRodDefinition? equippedRod)
            || equippedRod is null)
        {
            ActionFeedback = FishingText(TitleKey.FishingNoRod, "Selecione uma vara de pesca.");
            return;
        }
        rod = equippedRod;
        FishingBaitDefinition? bait = null;
        if (_fishing.AttachedBaitItemId is string attachedBaitId)
        {
            if (!_fishingCatalog.TryGetBait(attachedBaitId, out bait) || bait is null
                || !rod.AllowsBait
                || (rod.AllowedBaits.Length > 0
                    && Array.IndexOf(rod.AllowedBaits, attachedBaitId) < 0)
                || _farming.Inventory.Count(attachedBaitId) <= 0)
            {
                _fishing.DetachBait();
                bait = null;
            }
        }
        FishingTackleDefinition? tackle = null;
        if (_fishing.AttachedTackleItemId is string attachedTackleId)
        {
            if (!_fishingCatalog.TryGetTackle(attachedTackleId, out tackle) || tackle is null
                || rod.TackleSlots <= 0 || _farming.Inventory.Count(attachedTackleId) <= 0)
            {
                _fishing.DetachTackle();
                tackle = null;
            }
        }
        double biteMultiplier = rod.BiteTimeMultiplier
            * (bait?.BiteTimeMultiplier ?? 1.0)
            * (tackle?.BiteTimeMultiplier ?? 1.0);
        double barBonus = rod.BarSizeBonus + (tackle?.BarSizeBonus ?? 0);
        double escapePenalty = tackle?.EscapePenaltyMultiplier ?? 1.0;
        double treasureChanceBonus = (bait?.TreasureChanceBonus ?? 0)
            + (tackle?.TreasureChanceBonus ?? 0);
        long day = _getDay();
        int seasonIndex = _getSeasonIndex();
        int minuteOfDay = _getMinuteOfDay();
        WeatherKind weather = _getWeather();
        ulong worldSeed = _getWorldSeed?.Invoke() ?? _fishingCatalog.WorldSeed;
        long counter = _fishing.PeekNextEncounterCounter;
        ulong seed = FishingEncounterRules.CreateSeed(worldSeed, day, counter);
        FishingSpeciesDefinition species;
        try
        {
            species = FishingEncounterRules.SelectSpecies(_fishingCatalog, water.RegionId, water.Depth,
                seasonIndex, minuteOfDay, weather, seed, bait);
        }
        catch (InvalidOperationException)
        {
            ActionFeedback = FishingText(TitleKey.FishingCastFailed, "Não há água ao alcance.");
            return;
        }
        double biteSeconds = FishingEncounterRules.RollBiteSeconds(_fishingCatalog.Minigame, seed,
            biteMultiplier);
        double sizeCm = FishingEncounterRules.RollSize(species, seed);
        if (bait is not null)
        {
            if (!FishingTransaction.TryConsume(_farming.Inventory, _farming.Items, bait.ItemId, 1))
            {
                ActionFeedback = FishingText(TitleKey.FishingBaitMissing, "A isca acoplada acabou.");
                return;
            }
            if (_farming.Inventory.Count(bait.ItemId) <= 0) _fishing.DetachBait();
        }
        _fishing.CommitNextEncounter();
        _fishing.RecordAttempt();
        _fishingEncounter = new FishingEncounter(seed, counter, water.RegionId, water.TileX, water.TileY,
            water.Depth, species, biteSeconds, sizeCm, day, seasonIndex, minuteOfDay, weather);
        _fishingBarSizeBonus = barBonus;
        _fishingEscapePenaltyMultiplier = escapePenalty;
        _fishingTreasureChanceBonus = treasureChanceBonus;
        _fishingBiteTimeMultiplier = biteMultiplier;
        _fishingMissedBites = 0;
        _fishingPhase = FishingPhase.Waiting;
        _fishingTimer = TimeSpan.FromSeconds(biteSeconds);
        _toolAction.Cancel();
        _combat.Cancel();
        _effects.CancelPose();
        _playerPose = null;
        _holdInput.Reset();
        _player.Face(FacingTarget(new Vector2(
            (water.TileX + 0.5f) * _configuration.TileSize,
            (water.TileY + 0.5f) * _configuration.TileSize)));
        ActionFeedback = null;
    }

    private void TryPlaceCrabPot(ItemDefinition selected, TileTarget? target)
    {
        if (_fishingCatalog is null || _fishingResolver is null) return;
        if (!string.Equals(selected.Id, _fishingCatalog.CrabPot.ItemId, StringComparison.Ordinal)
            || !TryResolveCrabPotTarget(target, out FishingWaterTarget water)
            || _fishing.FindPot(AreaId, water.TileX, water.TileY) is not null
            || _fishing.CrabPots.Count >= FishingSaveData.MaximumCrabPots
            || _farming.Inventory.Count(selected.Id) < 1
            || !_fishingResolver.CanPlaceCrabPot(AreaId, water.TileX, water.TileY,
                (x, y) => _fishing.FindPot(AreaId, x, y) is not null
                    || _areaState.ContainsAt(new Point(x, y))
                    || _collisionGrid.IsOccupied(x, y)
                    || IsNpcOnTile(x, y)))
        {
            ActionFeedback = FishingText(TitleKey.FishingCrabPotInvalid, "Use o covo em água rasa adjacente.");
            return;
        }
        if (!FishingTransaction.TryConsume(_farming.Inventory, _farming.Items, selected.Id, 1))
        {
            ActionFeedback = FishingText(TitleKey.FishingNoSpace, "Sem espaço na mochila.");
            return;
        }
        if (!_fishing.TryAddCrabPot(AreaId, water.TileX, water.TileY, water.RegionId, water.Depth, out _))
        {
            FishingTransaction.TryGrant(_farming.Inventory, _farming.Items, [new FishingGrant(selected.Id, 1)]);
            ActionFeedback = FishingText(TitleKey.FishingCrabPotInvalid, "Use o covo em água rasa adjacente.");
            return;
        }
        ActionFeedback = FishingText(TitleKey.FishingCrabPotPlaced, "Covo colocado na água.");
    }

    private bool IsNpcOnTile(int tileX, int tileY)
    {
        int tileSize = _configuration.TileSize;
        var tileBounds = new Rectangle(tileX * tileSize, tileY * tileSize, tileSize, tileSize);
        for (int index = 0; index < _npcs.Length; index++)
        {
            Entity entity = _npcs[index].Character.Entity;
            if (!entity.IsActive
                || !string.Equals(_npcs[index].CurrentAreaId, AreaId, StringComparison.Ordinal)) continue;
            var bounds = new Rectangle((int)entity.Position.X, (int)entity.Position.Y,
                (int)entity.Size.X, (int)entity.Size.Y);
            if (bounds.Intersects(tileBounds)) return true;
        }
        return false;
    }

    private bool TryFindCrabPot(TileTarget? target, out Point point, out CrabPotState? pot)
    {
        point = default;
        pot = null;
        if (target is TileTarget resolved)
        {
            Point tile = resolved.TilePosition;
            if (_fishing.FindPot(AreaId, tile.X, tile.Y) is CrabPotState direct)
            {
                point = tile;
                pot = direct;
                return true;
            }
            return false;
        }
        Point facing = _player.FacingDirection;
        Point playerTile = PlayerTile;
        Point front = new(playerTile.X + facing.X, playerTile.Y + facing.Y);
        if (_fishing.FindPot(AreaId, front.X, front.Y) is CrabPotState found)
        {
            point = front;
            pot = found;
            return true;
        }
        return false;
    }

    private bool TryInteractCrabPot(TileTarget? actionTarget)
    {
        if (_fishingCatalog is null) return false;
        if (!TryFindCrabPot(actionTarget, out Point point, out CrabPotState? pot) || pot is null)
            return false;
        switch (pot.Phase)
        {
            case CrabPotPhase.Ready:
                if (pot.PendingItemId is null)
                {
                    ActionFeedback = FishingText(TitleKey.FishingCrabPotEmpty, "O covo ainda está vazio.");
                    return true;
                }
                int quantity = pot.PendingQuantity > 0 ? pot.PendingQuantity : 1;
                if (!FishingTransaction.TryGrant(_farming.Inventory, _farming.Items,
                        [new FishingGrant(pot.PendingItemId, quantity, pot.PendingQuality)]))
                {
                    ActionFeedback = FishingText(TitleKey.FishingNoSpace, "Sem espaço na mochila.");
                    return true;
                }
                _fishing.ClearPotPending(AreaId, point.X, point.Y);
                NotifyItemGained(pot.PendingItemId, quantity);
                FishingCatchUpdate? update = null;
                if (_fishingCatalog.TryGetSpecies(pot.PendingItemId, out FishingSpeciesDefinition? species)
                    && species is { IsCatch: true })
                {
                    update = _fishing.RecordCatch(pot.PendingItemId, pot.PendingSizeCm, pot.PendingQuality,
                        pot.RegionId, _getDay(), FishingCatchMethod.CrabPot);
                }
                ActionFeedback = BuildCrabPotFeedback(pot, update);
                return true;
            case CrabPotPhase.Waiting:
                ActionFeedback = FishingText(TitleKey.FishingCrabPotWaiting,
                    "Covo iscado aguardando o próximo dia.");
                return true;
        }
        string? selectedId = _getSelectedItemId();
        if (selectedId is null || !_fishingCatalog.TryGetBait(selectedId, out FishingBaitDefinition? bait)
            || bait is null)
        {
            ActionFeedback = FishingText(TitleKey.FishingCrabPotNoBait,
                "Selecione uma isca para o covo vazio.");
            return true;
        }
        if (!FishingTransaction.TryConsume(_farming.Inventory, _farming.Items, selectedId, 1))
        {
            ActionFeedback = FishingText(TitleKey.FishingBaitMissing, "A isca acoplada acabou.");
            return true;
        }
        if (!_fishing.TryBaitCrabPot(AreaId, point.X, point.Y, selectedId, _fishingCatalog))
        {
            FishingTransaction.TryGrant(_farming.Inventory, _farming.Items,
                [new FishingGrant(selectedId, 1)]);
            ActionFeedback = FishingText(TitleKey.FishingCrabPotEmpty, "O covo ainda está vazio.");
            return true;
        }
        ActionFeedback = FishingText(TitleKey.FishingCrabPotBaited, "Isca colocada no covo.");
        return true;
    }

    /// <summary>
    /// Remove um covo de forma transacional: só altera o estado depois de confirmar espaço
    /// para devolver o covo, a isca instalada e o resultado pendente, sem perda nem duplicação.
    /// </summary>
    private bool TryRemoveCrabPotAt(TileTarget? target)
    {
        if (_fishingCatalog is null) return false;
        if (!TryFindCrabPot(target, out Point point, out CrabPotState? pot) || pot is null) return false;
        var grants = new List<FishingGrant> { new(_fishingCatalog.CrabPot.ItemId, 1) };
        if (pot.Phase == CrabPotPhase.Waiting && pot.BaitItemId is not null)
            grants.Add(new FishingGrant(pot.BaitItemId, 1));
        if (pot.Phase == CrabPotPhase.Ready && pot.PendingItemId is not null)
            grants.Add(new FishingGrant(pot.PendingItemId, pot.PendingQuantity > 0 ? pot.PendingQuantity : 1,
                pot.PendingQuality));
        if (!FishingTransaction.CanGrant(_farming.Inventory, _farming.Items, grants))
        {
            ActionFeedback = FishingText(TitleKey.FishingCrabPotRemoveFailed,
                "Sem espaço para recolher o covo e seu conteúdo.");
            return true;
        }
        if (!_fishing.TryRemoveCrabPot(AreaId, point.X, point.Y, out CrabPotState? removed)
            || removed is null) return true;
        if (!FishingTransaction.TryGrant(_farming.Inventory, _farming.Items, grants))
        {
            ActionFeedback = FishingText(TitleKey.FishingCrabPotRemoveFailed,
                "Sem espaço para recolher o covo e seu conteúdo.");
            return true;
        }
        foreach (FishingGrant grant in grants)
            NotifyItemGained(grant.ItemId, grant.Quantity);
        string feedback = FishingText(TitleKey.FishingCrabPotRemoved,
            "Covo removido e devolvido à mochila.");
        if (removed.Phase == CrabPotPhase.Ready && removed.PendingItemId is not null
            && _fishingCatalog.TryGetSpecies(removed.PendingItemId, out FishingSpeciesDefinition? species)
            && species is { IsCatch: true })
        {
            FishingCatchUpdate update = _fishing.RecordCatch(removed.PendingItemId, removed.PendingSizeCm,
                removed.PendingQuality, removed.RegionId, _getDay(), FishingCatchMethod.CrabPot);
            feedback += " " + FormatCatchFeedback(removed.PendingItemId, removed.PendingSizeCm,
                removed.PendingQuality, update, perfect: false, treasureId: null, detailed: true);
        }
        ActionFeedback = feedback;
        return true;
    }

    public bool ConsumeDefeat()
    {
        if (!_defeatPending) return false;
        _defeatPending = false;
        return true;
    }

    private void UpdateEnemies(TimeSpan elapsed)
    {
        Vector2 playerCenter = _player.Entity.Position + _player.Entity.Size * 0.5f;
        for (int index = 0; index < _enemies.Length; index++)
        {
            GreenGel enemy = _enemies[index];
            if (enemy.IsDefeated) continue;
            GreenGelState before = enemy.State;
            enemy.Update(elapsed, playerCenter, HasLineOfSight(enemy.Hurtbox.Center, playerCenter));
            if (before != enemy.State)
            {
                if (enemy.State == GreenGelState.Chase) EnemyChases++;
                if (enemy.State == GreenGelState.Lunge) EnemyLunges++;
            }
            if (!enemy.CanDealContact) continue;
            if (!enemy.Hurtbox.Intersects(CombatBox.FromPosition(_player.Entity.Position,
                    _player.Entity.Size))) continue;
            if (!HasLineOfSight(enemy.Hurtbox.Center, playerCenter)) continue;

            PlayerContactResult contact = _playerCombat.ResolveContact(
                enemy.Definition.ContactDamage, PlayerCombatState.Defense,
                enemy.Hurtbox.Center, playerCenter);
            enemy.ResolveContact();
            if (contact.Accepted)
            {
                AcceptedContacts++;
                _toolAction.Cancel();
                _effects.CancelPose();
                _effects.Damage(playerCenter, contact.AppliedDamage, player: true, contact.Defeated);
            }
            if (contact.GuardBlocked)
            {
                GuardBlocks++;
                _toolAction.Cancel();
                _effects.Guard(playerCenter);
            }
            if (contact.Accepted || contact.GuardBlocked) _combat.Cancel();
            if (!contact.Defeated) continue;
            _defeatPending = true;
            _playerPose = null;
            _playerCombat.CancelGuard();
            _combat.Cancel();
            break;
        }
    }

    private bool HasLineOfSight(Vector2 from, Vector2 to) =>
        TileCollision.HasLineOfSight(_collisionGrid, from, to);

    private void InvalidateEnemyNavigation()
    {
        for (int index = 0; index < _enemies.Length; index++) _enemies[index].InvalidateNavigation();
    }

    private void OnWorldChanged()
    {
        InvalidateEnemyNavigation();
        RebuildStaticDrawItems();
    }

    /// <summary>
    /// Aceita uma ação de ferramenta e trava item, direção e tile até o impacto. O input
    /// durante a linha de tempo não é enfileirado; após um impacto repetível, a mesma
    /// pressão contínua pode iniciar o próximo golpe quando a ação terminar.
    /// </summary>
    private void StartToolAction(ItemDefinition? selectedItem, TileTarget? actionTarget, bool usesMouse)
    {
        if (_toolAction.IsActive) return;
        bool wildSeed = selectedItem is not null
            && _foragingCatalog.FindTreeSpeciesForSeed(selectedItem.Id) is not null;
        if (selectedItem is null
            || (!FarmingActions.AcceptsToolAction(selectedItem.Category) && !wildSeed))
        {
            ActionFeedback = _farming.Messages.NotFarmland;
            return;
        }

        Point facing = actionTarget is TileTarget target && target.WorldCenter != PlayerCenter
            ? FacingTarget(target.WorldCenter)
            : _player.FacingDirection;
        if (!_toolAction.Begin(selectedItem.Id, facing, actionTarget?.TilePosition, _playerEnergy.IsExhausted))
            return;

        _toolHold.Arm(selectedItem.Id, usesMouse);
        _player.Face(facing);
        _effects.CancelPose();
        ActionFeedback = null;
    }

    /// <summary>
    /// Resolve uma única vez o impacto da ferramenta. O alvo é revalidado no tile travado,
    /// mas a direção visual e o item aceitos permanecem os mesmos.
    /// </summary>
    private void ResolveToolImpact()
    {
        string? itemId = _toolAction.ItemId;
        Point facing = _toolAction.Facing;
        ItemDefinition? item = null;
        if (itemId is not null) _farming.Items.TryGet(itemId, out item);

        bool succeeded = false;
        bool repeatable = false;
        if (itemId is null || item is null)
        {
            ActionFeedback = _farming.Messages.SelectTool;
        }
        else
        {
            TileTarget? target = ResolveToolTarget(_toolAction.Tile);
            if (target is not TileTarget actionTarget)
            {
                ActionFeedback = _farming.Messages.NotFarmland;
            }
            else
            {
                Point tile = actionTarget.TilePosition;
                if (actionTarget.PlacedObject is PlacedObjectState placed
                    && PlaceableCatalog.IsSprinkler(placed.DefinitionId)
                    && (itemId == FarmingItemIds.Pickaxe || itemId == FarmingItemIds.Axe))
                {
                    succeeded = TryRemovePlaceable(actionTarget);
                    ActionFeedback = succeeded ? "Aspersor removido." : _farming.Messages.Blocked;
                }
                else if (item.Category == ItemCategory.Sprinkler)
                {
                    succeeded = TryPlaceSprinkler(tile, itemId);
                    ActionFeedback = succeeded ? "Aspersor colocado." : "Não é possível colocar o aspersor aqui.";
                }
                else if (item.Category == ItemCategory.Sapling)
                {
                    succeeded = TryPlantFruitTree(tile, itemId);
                    ActionFeedback = succeeded ? "Muda plantada." : "Não é possível plantar a muda aqui.";
                }
                else if ((itemId == FarmingItemIds.Axe || itemId == FarmingItemIds.Pickaxe)
                    && _fruitTrees.FindAt(_area.Id, tile.X, tile.Y) is FruitTreeState fruitTree)
                {
                    succeeded = TryRemoveFruitTree(fruitTree, itemId);
                    ActionFeedback = succeeded ? "Árvore frutífera removida." : _farming.Messages.Blocked;
                }
                else if (_foragingCatalog.FindTreeSpeciesForSeed(itemId) is not null)
                {
                    ForageActionOutcome outcome = _foraging.PlantWildSeed(_area.Id, tile.X, tile.Y,
                        itemId, _getDay(), _farming.Inventory, _farming.Items, IsForagingPlantTileOccupied);
                    succeeded = outcome.Result == ForageActionResult.Planted;
                    ActionFeedback = outcome.Message;
                    if (succeeded)
                    {
                        SyncForagingCollision();
                        OnWorldChanged();
                    }
                }
                else if (itemId == FarmingItemIds.Axe && HasWildTreeNear(tile))
                {
                    WildTreeView? hitTree = _foraging.FindTreeNearView(_area.Id, tile.X, tile.Y);
                    ForageActionOutcome outcome = _foraging.ChopWildTree(_area.Id, tile.X, tile.Y,
                        itemId, _farming.Inventory, _farming.Items);
                    succeeded = outcome.Result is ForageActionResult.Damaged or ForageActionResult.Chopped;
                    repeatable = outcome.Result == ForageActionResult.Damaged;
                    ActionFeedback = outcome.Message;
                    if (succeeded && hitTree is not null)
                    {
                        Vector2 pivot = WildTreeAtlas.GetBasePivot(hitTree.TileX, hitTree.TileY,
                            _configuration.TileSize);
                        _effects.WildTree(outcome.Result, itemId, pivot, facing, startPose: false);
                        if (outcome.Result == ForageActionResult.Damaged)
                        {
                            _shakingTree = null;
                            _shakingWildTreeId = hitTree.EntityId;
                            _shakeRemaining = .17f;
                        }
                        else if (outcome.Result == ForageActionResult.Chopped)
                        {
                            if (string.Equals(_shakingWildTreeId, hitTree.EntityId, StringComparison.Ordinal))
                                _shakingWildTreeId = null;
                            if (_fallingWildCount < _fallingWild.Length)
                            {
                                int direction = Math.Sign(pivot.X - PlayerCenter.X);
                                if (direction == 0) direction = facing.X < 0 ? -1 : 1;
                                _fallingWild[_fallingWildCount++] = new FallingWildTree(hitTree, pivot,
                                    direction, 0);
                                TreeFalls++;
                            }
                        }
                    }
                    if (outcome.Result == ForageActionResult.Chopped)
                    {
                        SyncForagingCollision();
                        OnWorldChanged();
                        NotifyForageGain(outcome);
                    }
                }
                else if (ResourceTargeting.TryGet(_worldResources, _area.Id, tile, facing, itemId,
                        out ResourceState? resource)
                    && resource is not null)
                {
                    succeeded = ExecuteResourceHit(resource, itemId, facing);
                    repeatable = succeeded && resource.Blocks;
                }
                else if (!IsFarmingTarget(tile))
                {
                    ActionFeedback = _farming.Messages.NotFarmland;
                }
                else if (actionTarget.Entity is not null || actionTarget.PlacedObject is not null)
                {
                    ActionFeedback = _farming.Messages.Blocked;
                }
                else
                {
                    FarmingActionResult result = item.Category switch
                    {
                        ItemCategory.Seed => PlantSeed(tile, itemId),
                        ItemCategory.Fertilizer => _farming.ApplyFertilizer(_area.Id, tile.X, tile.Y, itemId),
                        _ => _farming.UseTool(_area.Id, tile.X, tile.Y, itemId,
                            OutdoorWeather is WeatherKind.Rain or WeatherKind.Storm),
                    };
                    _effects.Farming(result, itemId, actionTarget.WorldCenter, facing, startPose: false);
                    if (result.Succeeded) FarmingEffects++;
                    succeeded = result.Succeeded;
                    ActionFeedback = result.SecondaryMessage is null
                        ? result.Message
                        : $"{result.Message} {result.SecondaryMessage}";
                }
            }
        }

        _toolHold.MarkImpact(repeatable);
        float cost = ToolActionState.EnergyCost(itemId, succeeded);
        if (cost > 0) _playerEnergy.Spend(cost);
    }

    private TileTarget? ResolveToolTarget(Point? tile)
    {
        if (tile is not Point point) return null;
        return _targetResolver.GetWorldTarget(new Vector2((point.X + .5f) * _configuration.TileSize,
            (point.Y + .5f) * _configuration.TileSize), _player.Entity);
    }

    /// <summary>
    /// Aplica o acerto na sessão de recursos e atualiza colisão, navegação e desenho somente
    /// quando o estágio realmente muda. Ferramenta errada e alvo já removido não mutam nada.
    /// </summary>
    private bool ExecuteResourceHit(ResourceState resource, string? item, Point facing)
    {
        ResourceActionResult result = _resourceActions.Execute(resource, item);
        ActionFeedback = result.Message;
        if (result.Reward is ResourceRewardDefinition reward)
            NotifyItemGained(reward.ItemId, reward.Quantity);
        Rectangle footprint = resource.Instance.Visual.ToPixelBounds(_configuration.TileSize);
        Vector2 pivot = new(footprint.Center.X, footprint.Bottom - resource.Instance.Visual.StumpRows * _configuration.TileSize);
        bool tree = resource.Type.HasStump;
        bool falls = _effects.Resource(result, tree, item, pivot, facing, startPose: false);
        if (!tree || !result.Accepted) return result.Accepted;
        foreach (MapAssets.DepthElement depth in _area.DepthElements)
        {
            if (depth.Layer.Name != resource.Instance.Visual.LayerId) continue;
            if (falls && _fallingCount < _falling.Length)
            {
                int direction = Math.Sign(pivot.X - PlayerCenter.X);
                if (direction == 0) direction = facing.X < 0 ? -1 : 1;
                _falling[_fallingCount++] = new FallingTree(depth, pivot, direction,
                    resource.Instance.Visual.TileY + resource.Instance.Visual.StumpMinimumRow, 0);
                TreeFalls++;
            }
            else if (resource.Stage == ResourceStage.Intact)
            {
                _shakingTree = depth;
                _shakingWildTreeId = null;
                _shakeRemaining = .17f;
            }
            break;
        }
        return result.Accepted;
    }

    /// <summary>
    /// Resolve a ação de checagem por contexto: NPC inicia diálogo, cultivo maduro é colhido.
    /// Objetos persistentes não são removidos por esta ação; remoção continua sendo um controle de desenvolvimento.
    /// </summary>
    private void TryCheckAction(TileTarget? actionTarget, bool fromMouse)
    {
        if (TryInteractCrabPot(actionTarget)) return;
        if (actionTarget is TileTarget target)
        {
            for (int i = 0; i < _npcs.Length; i++)
            {
                if (!ReferenceEquals(_npcs[i].Character.Entity, target.Entity)) continue;
                if (_npcs[i].Definition.CommerceId is string npcCommerceId
                    && _openCommerce?.Invoke(npcCommerceId) == true)
                {
                    _npcs[i].Interact();
                    return;
                }
                if (_tryOpenDialogue(_npcs[i].DialogueId))
                {
                    _npcs[i].Interact();
                    _respondingNpc = _npcs[i];
                }
                return;
            }

            FruitTreeCollectResult collected = _fruitTrees.CollectAt(_area.Id,
                target.TilePosition.X, target.TilePosition.Y);
            if (collected.Succeeded)
            {
                string produceId = collected.ProduceItemId
                    ?? throw new InvalidOperationException("A coleta de fruta não informou o item produzido.");
                if (!_farming.Inventory.CanAdd(produceId, collected.Quantity,
                        _farming.Items, collected.Quality))
                {
                    ActionFeedback = _farming.Messages.InventoryFull;
                    return;
                }
                _farming.Inventory.Add(produceId, collected.Quantity,
                    _farming.Items, collected.Quality);
                NotifyItemGained(produceId, collected.Quantity);
                _farming.Items.TryGet(produceId, out ItemDefinition? produce);
                ActionFeedback = $"Colhido: {produce?.DisplayName ?? collected.ProduceItemId} x{collected.Quantity}";
                return;
            }

            if (HasForageSourceAt(target.TilePosition))
            {
                CollectForageAt(target.TilePosition);
                return;
            }

            if (_farming.IsFarmland(_area.Id, target.TilePosition.X, target.TilePosition.Y))
            {
                FarmTileState tile = _farming.State.GetTile(_area.Id, target.TilePosition.X, target.TilePosition.Y);
                if (tile.Crop is null) return;
                if (tile.IsMature(_farming.Crops))
                {
                    FarmingActionResult result = _farming.Harvest(_area.Id, target.TilePosition.X, target.TilePosition.Y);
                    _effects.Farming(result, null, target.WorldCenter, _player.FacingDirection, harvest: true);
                    if (result.Succeeded) FarmingEffects++;
                    if (result.Succeeded && result.ItemId is string harvestedId && result.Quantity > 0)
                        NotifyItemGained(harvestedId, result.Quantity);
                    ActionFeedback = result.SecondaryMessage is null
                        ? result.Message
                        : $"{result.Message} {result.SecondaryMessage}";
                }
                return;
            }

            // Props comerciais, contêiner e caixa de remessa abrem o modal próprio antes do diálogo.
            if (_area.FindPropAt(target.TilePosition) is MapAssets.PropPlacement actionProp)
            {
                if (actionProp.CommerceId is string commerceId && _openCommerce?.Invoke(commerceId) == true)
                    return;
                if ((actionProp.ContainerId is not null || actionProp.ShippingBinId is not null)
                    && _openContainer?.Invoke(actionProp) == true)
                    return;
            }

            // Placas e outros props autorados usam o mesmo alvo de tile do TargetResolver.
            if (_area.FindPropAt(target.TilePosition)?.DialogueId is string dialogueId
                && _tryOpenDialogue(dialogueId))
            {
                return;
            }
        }

        // Portas externas com requiresInteraction entram só por CheckAction, quando o jogador
        // está sobre o vão ou mirando o tile autorado da porta. Saídas internas sem a flag são
        // disparadas por contato no Update, com o mesmo fade de área.
        if (!FreeCamera && !_toolAction.IsActive
            && TransitionInteraction.Find(_area.Data, _player.Entity.Position, _player.Entity.Size,
                actionTarget?.TilePosition) is MapAssets.Transition interactiveTransition)
        {
            _requestTransition(interactiveTransition);
            return;
        }

        if (!FreeCamera && _area.Data.ForecastPoint is Vector2 forecast
            && Vector2.DistanceSquared(PlayerCenter, forecast) <= 28 * 28
            && TileCollision.HasLineOfSight(_collisionGrid, PlayerCenter, forecast,
                allowSolidTarget: true)
            && (!fromMouse || actionTarget is TileTarget at && Vector2.DistanceSquared(at.WorldCenter, forecast) <= 16 * 16)
            && _tryOpenDialogue("weather.forecast")) return;

        // A proximidade da cama usa o mesmo CheckAction contextual, sem criar uma tecla de dormir.
        // Uma timeline de ferramenta ainda ativa não pode abrir o modal de sono.
        if (!_toolAction.IsActive && _nearBed && _requestSleep()) return;

        // Teclado preserva a conversa com o NPC mais próximo mesmo sem mirar exatamente nele.
        if (!fromMouse && _interactionTarget is not null)
        {
            if (_interactionTarget.Definition.CommerceId is string nearbyCommerceId
                && _openCommerce?.Invoke(nearbyCommerceId) == true)
            {
                _interactionTarget.Interact();
                return;
            }
            if (_tryOpenDialogue(_interactionTarget.DialogueId))
            {
                _interactionTarget.Interact();
                _respondingNpc = _interactionTarget;
                return;
            }
        }

        if (_defeatPending || !HasCombatArea || _combat.IsAttacking || _playerCombat.IsRecoiling
            || _playerCombat.Health.IsDefeated) return;
        if (_getSelectedItemId() is not string guardItemId
            || !_farming.Items.TryGet(guardItemId, out ItemDefinition? guardItem)
            || guardItem is not { IsWeapon: true }) return;

        Point guardDirection = _player.FacingDirection;
        if (fromMouse && _targetResolver.TryCursorToWorld(_mouseInput.Position, _getWindowSize(),
                Camera, _renderer.Layout, out Vector2 pointerWorld))
        {
            Vector2 delta = pointerWorld - (_player.Entity.Position + _player.Entity.Size * 0.5f);
            if (delta.LengthSquared() > 0.0001f)
                guardDirection = MathF.Abs(delta.X) >= MathF.Abs(delta.Y)
                    ? new Point(MathF.Sign(delta.X), 0)
                    : new Point(0, MathF.Sign(delta.Y));
        }

        if (_playerCombat.TryStartGuard(guardDirection, eligible: true))
        {
            _player.Face(guardDirection);
            ActionFeedback = null;
        }
    }

    /// <summary>Região autorada e terreno farmável precisam concordar; o save antigo continua colhível.</summary>
    private bool IsFarmingTarget(Point tile) =>
        _farming.IsFarmland(_area.Id, tile.X, tile.Y)
        && TerrainSemantics.IsFarmable(_area.Map, tile.X, tile.Y);

    private static FarmSlot[] CreateFarmSlots(FarmlandCatalog farmland, string areaId, int tileSize)
    {
        var slots = new List<FarmSlot>();
        foreach (FarmRegionDefinition region in farmland.Regions)
        {
            if (!string.Equals(region.AreaId, areaId, StringComparison.Ordinal)) continue;
            for (int y = region.TileY; y < region.TileY + region.Height; y++)
            {
                for (int x = region.TileX; x < region.TileX + region.Width; x++)
                {
                    var tile = new Point(x, y);
                    var position = new Vector2(x * tileSize, y * tileSize);
                    string id = string.Create(CultureInfo.InvariantCulture, $"farm:{x},{y}");
                    slots.Add(new FarmSlot(tile, position, id, (y + 1) * tileSize));
                }
            }
        }

        return slots.ToArray();
    }

    /// <summary>
    /// Reconstrói somente a faixa estática: jogador, props autorados, objetos persistidos e
    /// composições condicionais do mapa. Chamado no carregamento e após mutações de objetos;
    /// o desenho seguinte copia essa faixa e acrescenta os NPCs ativos.
    /// </summary>
    private void RebuildStaticDrawItems()
    {
        int required = 1 + (_trainingDummy is null ? 0 : 1) + _enemies.Length
            + _area.Props.Count + _areaState.Count + _area.DepthElements.Count;
        if (required > _staticDrawOrder.Length)
            Array.Resize(ref _staticDrawOrder, Math.Max(_staticDrawOrder.Length * 2, required));

        var resourcesByLayer = new Dictionary<string, ResourceState>(StringComparer.Ordinal);
        foreach (ResourceState resource in _worldResources.ForArea(_area.Id))
            resourcesByLayer[resource.Instance.Visual.LayerId] = resource;

        int staticIndex = 0;
        _staticDrawOrder[staticIndex++] = new DrawItem(_player, null);
        if (_trainingDummy is TrainingDummy dummy)
            _staticDrawOrder[staticIndex++] = new DrawItem(dummy);
        for (int i = 0; i < _enemies.Length; i++)
            _staticDrawOrder[staticIndex++] = new DrawItem(_enemies[i]);
        for (int i = 0; i < _area.Props.Count; i++)
            _staticDrawOrder[staticIndex++] = new DrawItem(null, _area.Props[i]);
        foreach (PlacedObjectState placed in _areaState.Enumerate())
        {
            // Aspersores são placeables desenhados por DrawPlaceables com o atlas de farming;
            // não pertencem ao catálogo de props autorados e não entram na faixa estática.
            if (PlaceableCatalog.IsSprinkler(placed.DefinitionId)) continue;
            PropAssets.PropDefinition def = _propAssets.Get(placed.DefinitionId);
            Vector2 pixelPos = new Vector2(placed.TileX * _configuration.TileSize,
                placed.TileY * _configuration.TileSize);
            _staticDrawOrder[staticIndex++] = new DrawItem(null, new MapAssets.PropPlacement(placed.Id, pixelPos, def));
        }
        for (int i = 0; i < _area.DepthElements.Count; i++)
        {
            MapAssets.DepthElement depth = _area.DepthElements[i];
            if (resourcesByLayer.TryGetValue(depth.Layer.Name, out ResourceState? resource))
            {
                if (resource.VisibleMinimumRow is not int minimumRow) continue;
                _staticDrawOrder[staticIndex++] = new DrawItem(depth, resource.Instance.Visual,
                    ResourcePresentation.AbsoluteMinimumRow(resource.Instance.Visual, minimumRow),
                    ResourcePresentation.Divisor(resource));
            }
            else
            {
                _staticDrawOrder[staticIndex++] = new DrawItem(depth);
            }
        }
        _staticDrawCount = staticIndex;

        int workingCapacity = _staticDrawCount + _npcs.Length + _enemies.Length + _falling.Length
            + _fallingWild.Length + _effects.StepCapacity + _droppedItems.ForArea(_area.Id).Count;
        if (workingCapacity > _drawOrder.Length)
            Array.Resize(ref _drawOrder, Math.Max(_drawOrder.Length * 2, workingCapacity));
    }

    public void Draw()
    {
        if (!_entered) throw new InvalidOperationException("A cena precisa estar ativa para desenhar.");
        IReadOnlyList<DroppedItem> droppedItems = _droppedItems.ForArea(_area.Id);
        IReadOnlyList<WildTreeView> wildTrees = _foraging.TreesForMap(_area.Id);
        int workingCapacity = _staticDrawCount + _npcs.Length + _enemies.Length + _falling.Length
            + _fallingWild.Length + wildTrees.Count + _effects.StepCapacity + droppedItems.Count;
        if (workingCapacity > _drawOrder.Length)
            Array.Resize(ref _drawOrder, Math.Max(_drawOrder.Length * 2, workingCapacity));
        int tileSize = _configuration.TileSize;
        var viewport = new Point(_configuration.Rendering.InternalWidth, _configuration.Rendering.InternalHeight);
        _renderer.BeginWorld(Camera, RenderLayer.Background);
        _mapRenderer.DrawLayer(_renderer, Camera, viewport, RenderLayer.Background);
        _renderer.EndPass();
        _renderer.BeginWorld(Camera, RenderLayer.World);
        _mapRenderer.DrawLayer(_renderer, Camera, viewport, RenderLayer.World);
        DrawFarmSoil();
        DrawFarmSelection();
        DrawPlaceables();
        DrawFruitTrees();
        DrawForaging();
        _drawCount = _staticDrawCount;
        Array.Copy(_staticDrawOrder, _drawOrder, _staticDrawCount);
        for (int i = 0; i < _npcs.Length; i++)
        {
            if (!_npcs[i].Character.Entity.IsActive) continue;
            _drawOrder[_drawCount++] = new DrawItem(_npcs[i].Character, null);
        }
        if (Visit is not null)
        {
            for (int i = 0; i < Visit.Enemies.Count; i++)
            {
                if (Visit.Enemies[i].Pickup is not ArenaPickup pickup) continue;
                _drawOrder[_drawCount++] = new DrawItem(pickup, _farming.Items.Get(pickup.ItemId).AtlasFrame);
            }
        }
        for (int i = 0; i < droppedItems.Count; i++)
        {
            DroppedItem dropped = droppedItems[i];
            if (!_farming.Items.TryGet(dropped.ItemId, out ItemDefinition? definition) || definition is null)
                continue;
            Texture2D texture;
            Rectangle source;
            if (definition.IconFrame is not null)
            {
                texture = _farmingAssets.GetIconTexture(definition);
                source = _farmingAssets.GetIconCell(definition);
            }
            else if (definition.AtlasFrame >= 0)
            {
                FarmAtlasCell cell = FarmingAtlas.GetCell(definition.AtlasFrame);
                texture = _farmingTexture;
                source = new Rectangle(cell.X, cell.Y, cell.Width, cell.Height);
            }
            else continue;
            _drawOrder[_drawCount++] = new DrawItem(dropped, texture, source);
        }
        for (int i = 0; i < _fallingCount; i++) _drawOrder[_drawCount++] = new DrawItem(_falling[i]);
        for (int i = 0; i < _fallingWildCount; i++)
            _drawOrder[_drawCount++] = new DrawItem(_fallingWild[i], tileSize);
        for (int i = 0; i < wildTrees.Count; i++)
            _drawOrder[_drawCount++] = new DrawItem(wildTrees[i], tileSize);
        ReadOnlySpan<Particle> steps = _effects.StepParticles;
        for (int i = 0; i < steps.Length; i++) _drawOrder[_drawCount++] = new DrawItem(steps[i]);
        for (int i = 0; i < _drawCount; i++) _drawOrder[i].RefreshKey(i);
        Array.Sort(_drawOrder, 0, _drawCount);
        Rectangle worldView = Camera.GetVisibleWorldBounds(viewport);
        PrepareFarmDrawOrder();
        int propIndex = 0;
        int farmIndex = 0;
        while (propIndex < _drawCount || farmIndex < _farmDrawCount)
        {
            bool drawProp = farmIndex >= _farmDrawCount
                || (propIndex < _drawCount
                    && _drawOrder[propIndex].CompareTo(_farmDrawOrder[farmIndex]) <= 0);
            if (drawProp) _drawOrder[propIndex++].Draw(_renderer, Camera, _effectsAtlas, _propAssets.Texture,
                _farmingPlantTexture, _combatTexture, _farmingTexture, _farmingIconTexture, _mapRenderer, worldView, _player,
                _posesAtlas, _playerPose, _shakingTree, _shakeRemaining, _farmPropsTexture, _foragingSprites,
                _shakingWildTreeId);
            else _farmDrawOrder[farmIndex++].Draw(_renderer, Camera, _effectsAtlas, _propAssets.Texture,
                _farmingPlantTexture, _combatTexture, _farmingTexture, _farmingIconTexture, _mapRenderer, worldView, _player,
                _posesAtlas, _playerPose, _shakingTree, _shakeRemaining, _farmPropsTexture, _foragingSprites,
                _shakingWildTreeId);
        }
        _effects.DrawWorld(_renderer, _effectsAtlas, worldView);
        if (_area.Data.ForecastPoint is Vector2 forecast)
            _renderer.DrawSprite(_effectsAtlas, forecast - new Vector2(8), Color.White,
                EffectArt.ParticleFrame(EffectFrame.ForecastBoard));
        _renderer.EndPass();
        _renderer.BeginWorld(Camera, RenderLayer.Foreground);
        _mapRenderer.DrawLayer(_renderer, Camera, viewport, RenderLayer.Foreground);
        if (_collisionOverlay) DrawCollisionOverlay(tileSize, Camera.GetVisibleWorldBounds(viewport));
        _renderer.EndPass();
    }

    private void DrawCollisionOverlay(int tileSize, Rectangle visible)
    {
        int left = Math.Max(0, visible.Left / tileSize);
        int top = Math.Max(0, visible.Top / tileSize);
        int right = Math.Min(_area.Map.Width - 1, Math.Max(0, visible.Right / tileSize));
        int bottom = Math.Min(_area.Map.Height - 1, Math.Max(0, visible.Bottom / tileSize));
        Color tint = new(204, 56, 48, 105);
        for (int y = top; y <= bottom; y++)
        {
            for (int x = left; x <= right; x++)
            {
                if (_collisionGrid.IsSolid(x, y))
                    _renderer.DrawRectangle(new Rectangle(x * tileSize, y * tileSize, tileSize, tileSize), tint);
            }
        }
    }

    public void DrawAfterLighting(SpriteFont font, float snowOpacity, Color ambient, bool drawAtmosphere = true)
    {
        Rectangle view = Camera.GetVisibleWorldBounds(_viewSize);
        _renderer.BeginOverlay();
        if (drawAtmosphere)
            _effects.DrawAir(_renderer, _effectsAtlas, Camera, new Rectangle(Point.Zero, _viewSize),
                snowOpacity, Color.Lerp(ambient, Color.White, .54f));
        _renderer.EndPass();
        _renderer.BeginOverlay(Camera);
        DrawTrainingDummyHealthBar(view);
        DrawEnemyHealthBars(view);
        DrawActiveAttack(view);
        DrawPlayerGuard();
        DrawFishing(font);
        _effects.DrawLabels(_renderer, font, view);
        _renderer.EndPass();
    }

    /// <summary>
    /// Desenha os elementos mundiais da pesca no estilo Stardew: barra de força sobre a cabeça
    /// durante o carregamento, linha e boia na água, tremor na mordida e exclamação sobre o jogador.
    /// Tudo usa retângulos procedurais e o ícone provisório já existente da boia, sem novos assets.
    /// </summary>
    private void DrawFishing(SpriteFont font)
    {
        if (_fishingPhase == FishingPhase.Idle) return;
        if (_fishingPhase == FishingPhase.Casting)
        {
            DrawFishingCastMeter(font);
            return;
        }
        if (_fishingEncounter is not FishingEncounter encounter) return;
        int tileSize = _configuration.TileSize;
        int bobberX = (int)MathF.Round((encounter.TileX + 0.5f) * tileSize);
        int bobberY = (int)MathF.Round((encounter.TileY + 0.5f) * tileSize);
        if (_fishingPhase == FishingPhase.BiteWindow)
        {
            double window = _fishingCatalog?.Minigame.BiteWindowSeconds ?? 0.8;
            TimeSpan biteElapsed = TimeSpan.FromSeconds(Math.Max(0.0,
                window - (_fishingTimer > TimeSpan.Zero ? _fishingTimer.TotalSeconds : 0)));
            Point shake = FishingCastRules.BobberShakeOffset(biteElapsed);
            bobberX += shake.X * 2;
            bobberY += shake.Y * 2;
        }
        else
        {
            int bob = (int)MathF.Round(MathF.Sin((float)_fishingVisualElapsed.TotalSeconds * 2.6f) * 1.0f);
            bobberY += bob;
        }
        Point facing = PlayerFacing;
        int handX = (int)MathF.Round(PlayerCenter.X + facing.X * 5 - facing.Y * 2);
        int handY = (int)MathF.Round(PlayerCenter.Y - 1 + facing.Y * 2);
        DrawFishingLine(handX, handY, bobberX, bobberY);
        if (!DrawFishingBobber(bobberX, bobberY))
        {
            _renderer.DrawRectangle(new Rectangle(bobberX - 2, bobberY - 2, 4, 2),
                new Color(214, 73, 61));
            _renderer.DrawRectangle(new Rectangle(bobberX - 2, bobberY, 4, 2),
                new Color(238, 234, 224));
            _renderer.DrawRectangle(new Rectangle(bobberX - 1, bobberY + 2, 2, 1),
                new Color(40, 42, 48));
        }
        if (_fishingPhase == FishingPhase.BiteWindow) DrawFishingBiteMark();
    }

    private void DrawFishingCastMeter(SpriteFont font)
    {
        float power = Math.Clamp(_fishingCastPower, 0f, 1f);
        const int width = 38;
        const int height = 9;
        int x = (int)MathF.Round(PlayerCenter.X) - width / 2;
        int y = (int)MathF.Round(_player.Entity.Position.Y) - 15;
        _renderer.DrawRectangle(new Rectangle(x, y, width, height), new Color(16, 16, 20, 230));
        _renderer.DrawRectangle(new Rectangle(x + 1, y + 1, width - 2, height - 2),
            new Color(34, 34, 40, 235));
        _renderer.DrawRectangle(new Rectangle(x + 2, y + 2, width - 4, height - 4),
            new Color(78, 70, 58, 235));
        int innerWidth = width - 4;
        int fill = (int)MathF.Round(innerWidth * power);
        if (fill > 0)
        {
            Color low = new Color(224, 75, 57);
            Color mid = new Color(241, 205, 76);
            Color high = new Color(102, 197, 90);
            Color fillColor = power < 0.5f
                ? Color.Lerp(low, mid, power * 2f)
                : Color.Lerp(mid, high, (power - 0.5f) * 2f);
            _renderer.DrawRectangle(new Rectangle(x + 2, y + 2, fill, height - 4), fillColor);
        }
        if (!FishingCastRules.IsMaxPower(power)) return;
        string text = FishingText(TitleKey.FishingCastMax, "Max");
        Vector2 size = font.MeasureString(text);
        var position = new Vector2((int)MathF.Round(x + (width - size.X) / 2f), y - font.LineSpacing - 1);
        _renderer.DrawText(font, text, position + new Vector2(1, 1), new Color(16, 16, 20, 230));
        _renderer.DrawText(font, text, position, new Color(255, 226, 120));
    }

    private void DrawFishingLine(int startX, int startY, int endX, int endY)
    {
        int steps = Math.Max(Math.Abs(endX - startX), Math.Abs(endY - startY));
        Color color = new Color(235, 243, 248, 190);
        if (steps == 0)
        {
            _renderer.DrawRectangle(new Rectangle(startX, startY, 1, 1), color);
            return;
        }
        for (int index = 0; index <= steps; index++)
        {
            float t = index / (float)steps;
            int x = (int)MathF.Round(startX + (endX - startX) * t);
            int sag = (int)MathF.Round(3f * t * (1f - t));
            int y = (int)MathF.Round(startY + (endY - startY) * t) + sag;
            _renderer.DrawRectangle(new Rectangle(x, y, 1, 1), color);
        }
    }

    private bool DrawFishingBobber(int centerX, int centerY)
    {
        if (!_farmingAssets.Items.TryGet("bobber", out ItemDefinition? item) || item is null
            || item.IconFrame is null || item.IconTextureAsset != FishingIconAtlas.TextureAsset)
            return false;
        _renderer.DrawSprite(_farmingAssets.GetIconTexture(item),
            new Rectangle(centerX - 4, centerY - 4, 8, 8), Color.White,
            _farmingAssets.GetIconCell(item));
        return true;
    }

    private void DrawFishingBiteMark()
    {
        int bounce = (int)MathF.Round(MathF.Sin((float)_fishingVisualElapsed.TotalSeconds * 14f) * 1f);
        int centerX = (int)MathF.Round(PlayerCenter.X);
        int top = (int)MathF.Round(_player.Entity.Position.Y) - 17 - bounce;
        Color fill = new Color(255, 214, 86);
        Color outline = new Color(34, 24, 20);
        _renderer.DrawRectangle(new Rectangle(centerX - 2, top - 1, 5, 8), outline);
        _renderer.DrawRectangle(new Rectangle(centerX - 2, top + 6, 5, 5), outline);
        _renderer.DrawRectangle(new Rectangle(centerX - 1, top, 3, 6), fill);
        _renderer.DrawRectangle(new Rectangle(centerX - 1, top + 7, 3, 3), fill);
    }

    private void UpdatePose(string? selection)
    {
        if (IsFishingActive)
        {
            _toolAction.Cancel();
            _effects.CancelPose();
            _playerPose = null;
        }
        else if (_playerCombat.IsGuarding || _playerCombat.IsRecoiling || FreeCamera)
        {
            _toolAction.Cancel();
            _effects.CancelPose();
            _playerPose = null;
        }
        else if (_toolAction.IsActive)
        {
            _effects.CancelPose();
            _playerPose = EffectArt.ForItem(_toolAction.ItemId) is ToolPose pose
                ? EffectArt.PoseFrame(pose, _toolAction.PosePhase, _toolAction.Facing)
                : null;
        }
        else if (_combat.IsAttacking)
        {
            _effects.CancelPose();
            int phase = _combat.Phase switch { AttackPhase.Active => 1, AttackPhase.Recovery => 2, _ => 0 };
            _playerPose = EffectArt.PoseFrame(ToolPose.Sword, phase, _combat.Direction);
        }
        else _playerPose = _effects.Pose(selection);
    }

    private Point FacingTarget(Vector2 target)
    {
        Vector2 direction = target - PlayerCenter;
        if (direction.LengthSquared() < 1) return _player.FacingDirection;
        return Math.Abs(direction.X) > Math.Abs(direction.Y)
            ? new Point(Math.Sign(direction.X), 0) : new Point(0, Math.Sign(direction.Y));
    }

    private void OnSwordHit(Vector2 position, CombatHitResult hit) =>
        _effects.Damage(position, hit.AppliedDamage, player: false, hit.DefeatedNow);

    private void UpdateTrees(float dt)
    {
        _shakeRemaining = Math.Max(0, _shakeRemaining - dt);
        if (_shakeRemaining == 0)
        {
            _shakingTree = null;
            _shakingWildTreeId = null;
        }
        int alive = 0;
        for (int i = 0; i < _fallingCount; i++)
        {
            FallingTree tree = _falling[i] with { Age = _falling[i].Age + dt };
            if (tree.Age < .54f) _falling[alive++] = tree;
        }
        _fallingCount = alive;
        int wildAlive = 0;
        for (int i = 0; i < _fallingWildCount; i++)
        {
            FallingWildTree tree = _fallingWild[i] with { Age = _fallingWild[i].Age + dt };
            if (tree.Age < .54f) _fallingWild[wildAlive++] = tree;
        }
        _fallingWildCount = wildAlive;
    }

    private readonly record struct FallingTree(MapAssets.DepthElement Depth, Vector2 Pivot, int Direction, int FirstStumpRow, float Age);

    private readonly record struct FallingWildTree(WildTreeView Tree, Vector2 Pivot, int Direction, float Age);

    private void DrawFarmSoil()
    {
        for (int i = 0; i < _farmSlots.Length; i++)
        {
            FarmSlot slot = _farmSlots[i];
            FarmTileState tile = _farming.State.GetTile(_area.Id, slot.Tile.X, slot.Tile.Y);
            if (!tile.IsTilled) continue;
            FarmAtlasCell cell = FarmingAtlas.GetCell(FarmingVisuals.SoilFrame(tile));
            _renderer.DrawSprite(_farmingTexture, slot.Position, Color.White,
                new Rectangle(cell.X, cell.Y, cell.Width, cell.Height));
        }
    }

    private void DrawFarmSelection()
    {
        if (_farmTarget is not TileTarget target) return;
        FarmAtlasCell cell = FarmingAtlas.GetCell(FarmingAtlas.SelectionFrame);
        var position = new Vector2(target.TilePosition.X * _configuration.TileSize,
            target.TilePosition.Y * _configuration.TileSize);
        _renderer.DrawSprite(_farmingTexture, position, Color.White,
            new Rectangle(cell.X, cell.Y, cell.Width, cell.Height));
    }

    private void DrawTrainingDummyHealthBar(Rectangle worldView)
    {
        if (_trainingDummy is not TrainingDummy dummy) return;
        int x = (int)MathF.Round(dummy.Position.X, MidpointRounding.AwayFromZero);
        int y = (int)MathF.Round(dummy.Position.Y + TrainingDummy.VisualOffsetY - 5f, MidpointRounding.AwayFromZero);
        var frame = new Rectangle(x, y, TrainingDummy.FrameWidth, 3);
        if (!frame.Intersects(worldView)) return;

        _renderer.DrawRectangle(frame, new Color(16, 16, 20, 230));
        if (dummy.Health.CurrentHealth <= 0) return;

        int innerWidth = TrainingDummy.FrameWidth - 2;
        int fillWidth = Math.Max(1,
            (int)MathF.Round(innerWidth * (dummy.Health.CurrentHealth / (float)dummy.Health.MaximumHealth),
                MidpointRounding.AwayFromZero));
        Color fillColor = dummy.Health.CurrentHealth > 6 ? new Color(92, 204, 108)
            : dummy.Health.CurrentHealth > 3 ? new Color(235, 190, 64)
            : new Color(224, 82, 74);
        _renderer.DrawRectangle(new Rectangle(x + 1, y + 1, fillWidth, 1), fillColor);
    }

    private void DrawEnemyHealthBars(Rectangle worldView)
    {
        for (int index = 0; index < _enemies.Length; index++)
        {
            GreenGel enemy = _enemies[index];
            if (enemy.Health.CurrentHealth >= enemy.Health.MaximumHealth) continue;
            Rectangle visual = enemy.VisualBounds;
            var frame = new Rectangle(visual.X + (visual.Width - 24) / 2, visual.Y - 5, 24, 3);
            if (!frame.Intersects(worldView)) continue;
            _renderer.DrawRectangle(frame, new Color(16, 16, 20, 230));
            if (enemy.IsDefeated) continue;
            int innerWidth = 22;
            int fillWidth = Math.Max(1, (int)MathF.Round(innerWidth
                * (enemy.Health.CurrentHealth / (float)enemy.Health.MaximumHealth),
                MidpointRounding.AwayFromZero));
            Color fill = enemy.Health.CurrentHealth > enemy.Health.MaximumHealth / 2
                ? new Color(96, 214, 112)
                : enemy.Health.CurrentHealth > enemy.Health.MaximumHealth / 4
                    ? new Color(235, 190, 64)
                    : new Color(224, 82, 74);
            _renderer.DrawRectangle(new Rectangle(frame.X + 1, frame.Y + 1, fillWidth, 1), fill);
        }
    }

    private void DrawPlayerGuard()
    {
        if (!_playerCombat.IsGuarding) return;
        Point direction = _playerCombat.GuardDirection;
        Vector2 center = _player.Entity.Position + _player.Entity.Size * 0.5f;
        int x = (int)MathF.Round(center.X + direction.X * 8f);
        int y = (int)MathF.Round(center.Y + direction.Y * 8f);
        Rectangle line = direction.X != 0
            ? new Rectangle(x - 1, y - 6, 2, 12)
            : new Rectangle(x - 6, y - 1, 12, 2);
        _renderer.DrawRectangle(line, new Color(235, 245, 255, 210));
    }

    private void DrawActiveAttack(Rectangle worldView)
    {
        if (!_combat.IsAttacking || _combat.Hitbox is not CombatBox hitbox) return;
        Point direction = _combat.Direction;
        if (!CombatGeometry.IsCardinal(direction)) return;

        Rectangle source = CombatAtlas.GetSwingRect(direction);
        AttackPhase phase = _combat.Phase;
        float pullback = phase == AttackPhase.Preparation ? 4f : 0f;
        var position = new Vector2(
            MathF.Round(hitbox.X - direction.X * pullback, MidpointRounding.AwayFromZero),
            MathF.Round(hitbox.Y - direction.Y * pullback, MidpointRounding.AwayFromZero));
        var drawBounds = new Rectangle((int)position.X, (int)position.Y, source.Width, source.Height);
        if (!drawBounds.Intersects(worldView)) return;

        Color tint = phase switch
        {
            AttackPhase.Preparation => new Color(220, 230, 255, 150),
            AttackPhase.Active => Color.White,
            AttackPhase.Recovery => new Color(200, 215, 230, 110),
            _ => Color.Transparent,
        };
        if (tint.A == 0) return;
        _renderer.DrawSprite(_combatTexture, position, tint, source);
    }

    private void PrepareFarmDrawOrder()
    {
        _farmDrawCount = 0;
        for (int i = 0; i < _farmSlots.Length; i++)
        {
            FarmSlot slot = _farmSlots[i];
            FarmTileState tile = _farming.State.GetTile(_area.Id, slot.Tile.X, slot.Tile.Y);
            if (tile.Crop is null) continue;
            if (tile.Crop.IsDead)
            {
                _farmDrawOrder[_farmDrawCount++] = new DrawItem(slot, 0, isDeadFarm: true);
                continue;
            }
            int frame = FarmingVisuals.CropFrame(tile.Crop, _farming.Crops);
            _farmDrawOrder[_farmDrawCount++] = new DrawItem(slot, frame);
        }

        for (int i = 0; i < _farmDrawCount; i++) _farmDrawOrder[i].RefreshKey(i);
        Array.Sort(_farmDrawOrder, 0, _farmDrawCount);
    }

    internal bool CaptureTryPlaceSprinkler(Point tile, string itemId) =>
        TryPlaceSprinkler(tile, itemId);

    internal bool CaptureTryPlantFruitTree(Point tile, string saplingItemId) =>
        TryPlantFruitTree(tile, saplingItemId);

    internal FarmingActionResult CapturePlantSeed(Point tile, string itemId) =>
        PlantSeed(tile, itemId);

    internal bool CaptureTryRemoveFruitTree(FruitTreeState tree, string toolItemId) =>
        TryRemoveFruitTree(tree, toolItemId);

    internal bool CaptureIsSolid(int tileX, int tileY) => _collisionGrid.IsSolid(tileX, tileY);

    internal bool CaptureIsOccupied(int tileX, int tileY) => _collisionGrid.IsOccupied(tileX, tileY);

    internal bool CaptureCanPlace(Point tile, Point footprint) =>
        _collisionGrid.CanPlace(tile, footprint);

    internal FarmTileState CaptureGetTile(int tileX, int tileY) =>
        _farming.State.GetTile(_area.Id, tileX, tileY);

    internal void CaptureLookAt(Vector2 worldCenter, float anchorY = 150f)
    {
        Point internalSize = GetInternalSize();
        Camera.Position = worldCenter - new Vector2(internalSize.X * 0.5f, anchorY) / Camera.Zoom;
        Camera.ClampToWorld(_area.Map.PixelSize.ToVector2(), internalSize);
    }

    /// <summary>
    /// Aquece apenas efeitos visuais (chuva, neve, folhas) em capturas, sem mover câmera
    /// nem atores, para que o clima real apareça no frame gravado.
    /// </summary>
    internal void CaptureWarmVisuals(TimeSpan step, int steps)
    {
        for (int i = 0; i < steps; i++)
            _effects.Update(step, OutdoorWeather, _season,
                Camera.GetVisibleWorldBounds(_viewSize), Camera.Zoom, _supportsFootstep);
    }

    /// <summary>Injeta uma fixture visual de pesca no modo de captura, sem executar gameplay.</summary>
    /// <summary>Executa a coleta real e devolve o resultado para asserts da captura.</summary>
    internal ForageActionOutcome CaptureCollectForage(Point tile) => CollectForageAt(tile);

    internal void CaptureSetFishing(FishingPhase phase, FishingEncounter? encounter,
        FishingMinigame? minigame, TimeSpan timer, Point? facing = null, float castPower = 0f)
    {
        ResetFishing();
        _fishingPhase = phase;
        _fishingEncounter = encounter;
        _fishingMinigame = minigame;
        _fishingTimer = timer;
        if (facing is Point direction)
        {
            _player.Face(direction);
            _fishingCastDirection = direction;
        }
        if (phase == FishingPhase.Casting)
        {
            _fishingCastPower = Math.Clamp(castPower, 0f, 1f);
            _fishingCastElapsed = TimeSpan.FromSeconds(
                FishingCastRules.PowerOneWaySeconds * _fishingCastPower);
        }
    }

    private bool TryPlaceSprinkler(Point targetTile, string itemId)
    {
        if (!PlaceableCatalog.TryGetByItemId(itemId, out PlaceableDefinition? definition) || definition is null)
            return false;
        if (_areaState.ContainsAt(targetTile)) return false;
        if (_farming.Inventory.Count(itemId) < 1) return false;
        if (_farming.State.GetTile(_area.Id, targetTile.X, targetTile.Y).Crop is not null) return false;
        if (!_collisionGrid.CanPlace(targetTile, definition.FootprintTiles)) return false;

        int tileSize = _configuration.TileSize;
        var targetRect = new Rectangle(targetTile.X * tileSize, targetTile.Y * tileSize,
            definition.FootprintTiles.X * tileSize, definition.FootprintTiles.Y * tileSize);
        var playerRect = new Rectangle((int)_player.Entity.Position.X, (int)_player.Entity.Position.Y,
            (int)_player.Entity.Size.X, (int)_player.Entity.Size.Y);
        if (targetRect.Intersects(playerRect)) return false;
        for (int i = 0; i < _area.Transitions.Count; i++)
            if (_area.Transitions[i].Region.Intersects(new Vector2(targetRect.X, targetRect.Y),
                    new Vector2(targetRect.Width, targetRect.Height))) return false;
        foreach (Vector2 spawn in _area.Spawns.Values)
            if (targetRect.Intersects(new Rectangle((int)spawn.X, (int)spawn.Y, tileSize, tileSize)))
                return false;

        if (!_areaState.TryAdd(definition.PlacedId, targetTile, out _)) return false;
        _collisionGrid.AddObstacle(targetTile, definition.FootprintTiles);
        _farming.Inventory.Remove(itemId, 1, _farming.Items);
        OnWorldChanged();
        return true;
    }

    private bool TryRemovePlaceable(TileTarget target)
    {
        if (target.PlacedObject is not PlacedObjectState expected
            || !_areaState.TryGetAt(target.TilePosition, out PlacedObjectState? current)
            || current is null || !string.Equals(current.Id, expected.Id, StringComparison.Ordinal)
            || !PlaceableCatalog.TryGetByPlacedId(current.DefinitionId, out PlaceableDefinition? definition)
            || definition is null) return false;
        if (!_farming.Inventory.CanAdd(definition.ItemId, 1, _farming.Items)) return false;
        if (!_areaState.TryRemoveAt(target.TilePosition, out _)) return false;
        _collisionGrid.RemoveObstacle(target.TilePosition, definition.FootprintTiles);
        _farming.Inventory.Add(definition.ItemId, 1, _farming.Items);
        NotifyItemGained(definition.ItemId, 1);
        OnWorldChanged();
        return true;
    }

    private void DrawPlaceables()
    {
        int tileSize = _configuration.TileSize;
        foreach (PlacedObjectState placed in _areaState.Enumerate())
        {
            if (!PlaceableCatalog.TryGetByPlacedId(placed.DefinitionId, out PlaceableDefinition? definition)
                || definition?.Sprinkler is not SprinklerKind kind) continue;
            int x = placed.TileX * tileSize;
            int y = placed.TileY * tileSize;
            _renderer.DrawSprite(_farmingIconTexture, new Vector2(x, y), Color.White,
                FarmingIconAtlas.GetCell(FarmingIconAtlas.SprinklerWorldFrame(kind)));
        }
    }

    private FarmingActionResult PlantSeed(Point tile, string itemId)
    {
        if (!string.Equals(_area.Id, GreenhouseDefinition.AreaId, StringComparison.Ordinal))
            return _farming.Plant(_area.Id, tile.X, tile.Y, itemId);

        GreenhouseState state = _getGreenhouse?.Invoke() ?? GreenhouseState.Default;
        FarmRegionDefinition? region = _farming.Farmland.FindRegion(_area.Id, tile.X, tile.Y);
        if (region is null
            || !GreenhouseRules.CanPlantCrop(state, tile.X - region.TileX, tile.Y - region.TileY))
        {
            string message = state.IsRestored
                ? _farming.Messages.NotFarmland
                : "A estufa está bloqueada até a restauração.";
            return new FarmingActionResult(FarmingActionStatus.NotFarmland,
                _farming.State.GetTile(_area.Id, tile.X, tile.Y), message);
        }
        return _farming.Plant(_area.Id, tile.X, tile.Y, itemId);
    }

    private bool TryPlantFruitTree(Point targetTile, string saplingItemId)
    {
        FruitTreeDefinition? definition = null;
        foreach (FruitTreeDefinition candidate in FruitTreeCatalog.Default.All)
            if (string.Equals(candidate.SaplingItemId, saplingItemId, StringComparison.Ordinal))
            {
                definition = candidate;
                break;
            }
        if (definition is null) return false;

        bool greenhouse = string.Equals(_area.Id, GreenhouseDefinition.AreaId, StringComparison.Ordinal);
        GreenhouseState state = _getGreenhouse?.Invoke() ?? GreenhouseState.Default;
        // Na estufa, as posições periféricas ficam sobre a estrutura do mapa; por isso o
        // plantio ignora a colisão estática das paredes, mas respeita bloqueadores dinâmicos.
        Func<int, int, bool> isBlocked = greenhouse
            ? (x, y) => x >= 0 && y >= 0 && x < _area.Map.Width && y < _area.Map.Height
                && _collisionGrid.IsOccupied(x, y)
            : (x, y) => _collisionGrid.IsSolid(x, y);
        if (!FruitTreePlanting.TryPlant(_farming, _fruitTrees, definition, _area.Id, targetTile,
            greenhouse, state, isBlocked)) return false;
        OnWorldChanged();
        return true;
    }

    private bool TryRemoveFruitTree(FruitTreeState tree, string toolItemId)
    {
        FruitTreeRemovalAttempt attempt = _fruitTrees.RemoveAt(_area.Id, tree.TileX, tree.TileY, toolItemId);
        if (!attempt.Succeeded) return false;
        foreach (FruitTreeItemReward reward in attempt.Rewards)
        {
            if (!_farming.Inventory.CanAdd(reward.ItemId, reward.Quantity, _farming.Items, reward.Quality))
            {
                ActionFeedback = _farming.Messages.InventoryFull;
                continue;
            }
            _farming.Inventory.Add(reward.ItemId, reward.Quantity, _farming.Items, reward.Quality);
            NotifyItemGained(reward.ItemId, reward.Quantity);
        }
        OnWorldChanged();
        return true;
    }

    private bool IsForagingPlantTileOccupied(string mapId, int tileX, int tileY)
    {
        if (!string.Equals(mapId, _area.Id, StringComparison.Ordinal)) return false;
        var tile = new Point(tileX, tileY);
        if (_areaState.TryGetAt(tile, out _)) return true;
        if (_worldResources.TryGetAt(mapId, tileX, tileY, out _)) return true;
        if (_fruitTrees.FindAt(mapId, tileX, tileY) is not null) return true;
        if (_collisionGrid.IsSolid(tileX, tileY)) return true;
        foreach (DemoNpc npc in _npcs)
            if (npc.CurrentAreaId == mapId && npc.CurrentTile == tile) return true;
        return PlayerTile == tile;
    }

    private bool HasWildTreeNear(Point tile)
    {
        foreach (WildTreeView tree in _foraging.TreesForMap(_area.Id))
        {
            int distance = Math.Abs(tree.TileX - tile.X) + Math.Abs(tree.TileY - tile.Y);
            if (distance <= 1) return true;
        }
        return false;
    }

    private bool HasForageSourceAt(Point tile)
    {
        foreach (ActiveForageView active in _foraging.ActiveForMap(_area.Id))
            if (active.TileX == tile.X && active.TileY == tile.Y) return true;
        foreach (ForageBushView bush in _foraging.BushesForMap(_area.Id, _getDay()))
            if (bush.TileX == tile.X && bush.TileY == tile.Y) return true;
        return HasWildTreeNear(tile);
    }

    /// <summary>
    /// Caminho único de coleta por CheckAction: usado pelo jogo e pelas capturas para que
    /// feedback e mutação reais nunca divirjam.
    /// </summary>
    private ForageActionOutcome CollectForageAt(Point tile)
    {
        ForageActionOutcome outcome = _foraging.CollectAt(_area.Id, tile.X, tile.Y, _getDay(),
            _farming.Inventory, _farming.Items);
        ActionFeedback = outcome.Message;
        NotifyForageGain(outcome);
        return outcome;
    }

    /// <summary>
    /// Mantém na grade dinâmica as células ocupadas por árvores silvestres já enraizadas e por
    /// arbustos persistentes. A colisão de recursos continua sob posse exclusiva do
    /// ResourceCollisionHydrator.
    /// </summary>
    private void SyncForagingCollision()
    {
        HashSet<Point> desired = ForagingCollisionCells(
            _foraging.TreesForMap(_area.Id),
            _foraging.BushesForMap(_area.Id, _getDay()));
        var removed = new List<Point>();
        foreach (Point cell in _foragingBlockedCells)
            if (!desired.Contains(cell)) removed.Add(cell);
        foreach (Point cell in removed)
        {
            _foragingBlockedCells.Remove(cell);
            _collisionGrid.RemoveObstacle(cell.X, cell.Y);
        }
        foreach (Point cell in desired)
            if (_foragingBlockedCells.Add(cell)) _collisionGrid.AddObstacle(cell.X, cell.Y);
    }

    internal static HashSet<Point> ForagingCollisionCells(
        IEnumerable<WildTreeView> trees, IEnumerable<ForageBushView> bushes)
    {
        var cells = new HashSet<Point>();
        foreach (WildTreeView tree in trees)
            if (tree.Stage >= 1) cells.Add(new Point(tree.TileX, tree.TileY));
        foreach (ForageBushView bush in bushes)
            cells.Add(new Point(bush.TileX, bush.TileY));
        return cells;
    }

    private void DrawForaging()
    {
        int tileSize = _configuration.TileSize;
        var viewport = new Point(_configuration.Rendering.InternalWidth, _configuration.Rendering.InternalHeight);
        Rectangle visible = Camera.GetVisibleWorldBounds(viewport);
        visible.Inflate(32, 32);
        bool eventActive = _foraging.IsEventActive(_getDay());

        // Floração de âmbar: sobreposições esparsas na zona de evento autorada.
        if (eventActive)
        {
            foreach (MapAssets.ForageZoneDefinition zone in _area.Data.ForageZones)
            {
                if (!string.Equals(zone.ZoneKind, "event", StringComparison.Ordinal)) continue;
                Rectangle bounds = zone.TileBounds;
                for (int y = bounds.Top; y < bounds.Bottom; y++)
                {
                    for (int x = bounds.Left; x < bounds.Right; x++)
                    {
                        if (((x + y) % 5) != 0) continue;
                        var cellRect = new Rectangle(x * tileSize, y * tileSize, tileSize, tileSize);
                        if (!cellRect.Intersects(visible)) continue;
                        int frame = 16 + ((x + y) % 4) * 2;
                        _renderer.DrawSprite(_foragingSprites,
                            new Vector2(x * tileSize - 8, y * tileSize - 16), Color.White,
                            ForagingSpriteAtlas.GetCell(frame));
                    }
                }
            }
        }

        foreach (ActiveForageView active in _foraging.ActiveForMap(_area.Id))
        {
            var cellRect = new Rectangle(active.TileX * tileSize, active.TileY * tileSize, tileSize, tileSize);
            if (!cellRect.Intersects(visible)) continue;
            if (!_farming.Items.TryGet(active.ItemId, out ItemDefinition? item)) continue;
            if (item is not null
                && string.Equals(item.IconTextureAsset, ForagingIconAtlas.TextureAsset, StringComparison.Ordinal))
            {
                int frame = item.IconFrame ?? 0;
                if (!ForagingIconAtlas.IsValidFrame(frame)) continue;
                if (active.EventOnly)
                    _renderer.DrawRectangle(new Rectangle(cellRect.X + 1, cellRect.Y + 13, tileSize - 2, 3),
                        new Color(236, 174, 64, 150));
                _renderer.DrawSprite(_foragingIcons, new Vector2(cellRect.X, cellRect.Y), Color.White,
                    ForagingIconAtlas.GetCell(frame));
            }
        }

        foreach (ForageBushView bush in _foraging.BushesForMap(_area.Id, _getDay()))
        {
            var cellRect = new Rectangle(bush.TileX * tileSize, bush.TileY * tileSize, tileSize, tileSize);
            if (!cellRect.Intersects(visible)) continue;
            int speciesIndex = 0;
            for (int i = 0; i < _foragingCatalog.BushSpecies.Count; i++)
                if (string.Equals(_foragingCatalog.BushSpecies[i].Id, bush.SpeciesId, StringComparison.Ordinal))
                {
                    speciesIndex = i;
                    break;
                }
            int frame = bush.InSeason && !bush.HarvestedToday ? 12 + Math.Min(speciesIndex, 2) : 15;
            Color tint = bush.InSeason ? Color.White : new Color(176, 184, 172);
            _renderer.DrawSprite(_foragingSprites,
                new Vector2(cellRect.X - 8, cellRect.Y - 16), tint,
                ForagingSpriteAtlas.GetCell(frame));
        }

    }

    private void DrawFruitTrees()
    {
        int tileSize = _configuration.TileSize;
        foreach (FruitTreeState tree in _fruitTrees.Trees)
        {
            if (!string.Equals(tree.AreaId, _area.Id, StringComparison.Ordinal)) continue;
            int x = tree.TileX * tileSize;
            int y = tree.TileY * tileSize;
            var position = new Vector2(
                x - (FruitTreeAtlas.FrameWidth - tileSize) / 2f,
                y + tileSize - FruitTreeAtlas.FrameHeight);
            _renderer.DrawSprite(_fruitTreeTexture, position, Color.White,
                FruitTreeAtlas.GetFrame(tree.SpeciesId, tree.Stage));
        }
    }

    private bool TryPlaceObject(Point targetTile)
    {
        int tileSize = _configuration.TileSize;
        const string definitionId = "tree";
        PropAssets.PropDefinition def = _propAssets.Get(definitionId);
        int tilesX = (int)(def.FootprintSize.X / tileSize);
        int tilesY = (int)(def.FootprintSize.Y / tileSize);
        Point footprintTiles = new Point(tilesX, tilesY);

        // 0. Farmland é reservado para solo e cultivos; props dinâmicos não podem ocupá-lo.
        if (_farming.OverlapsFarmland(_area.Id, targetTile.X, targetTile.Y, tilesX, tilesY)) return false;

        // 1. Validar limites e colisão estática/dinâmica
        if (!_collisionGrid.CanPlace(targetTile, footprintTiles)) return false;

        // 2. Validar contra a AABB do jogador (evita prender o jogador no objeto)
        var targetPixelRect = new Rectangle(targetTile.X * tileSize, targetTile.Y * tileSize,
            (int)def.FootprintSize.X, (int)def.FootprintSize.Y);
        var playerPixelRect = new Rectangle((int)_player.Entity.Position.X, (int)_player.Entity.Position.Y,
            (int)_player.Entity.Size.X, (int)_player.Entity.Size.Y);
        if (targetPixelRect.Intersects(playerPixelRect)) return false;

        // Protege a posição lógica dos géis e das recompensas contra props colocados.
        CombatBox footprint = CombatBox.FromPosition(new Vector2(targetPixelRect.X, targetPixelRect.Y),
            new Vector2(targetPixelRect.Width, targetPixelRect.Height));
        if (Visit is not null)
        {
            foreach (ArenaEnemyLife enemy in Visit.Enemies)
            {
                var authored = new Vector2(enemy.Spawn.X, enemy.Spawn.Y);
                if (footprint.Intersects(CombatBox.FromPosition(authored, enemy.Definition.FootprintSize))
                    || footprint.Intersects(CombatBox.FromPosition(enemy.Position, enemy.Definition.FootprintSize)))
                    return false;
            }
        }

        // 3. Validar contra NPCs: o corredor autorado continua protegido mesmo quando o ator
        // está em outra área; atores viajantes protegem também a AABB atual nesta cena.
        var npcSize = new Vector2(_configuration.TileSize, _configuration.TileSize);
        foreach (MapAssets.NpcDefinition authored in _area.Npcs)
        {
            if (NpcPlacementProtection.IntersectsProtectedArea(authored, authored.Position, npcSize, targetPixelRect))
                return false;
        }
        for (int i = 0; i < _npcs.Length; i++)
        {
            DemoNpc npc = _npcs[i];
            if (!npc.Character.Entity.IsActive
                || !string.Equals(npc.CurrentAreaId, _area.Id, StringComparison.Ordinal)) continue;
            var npcBounds = new Rectangle((int)npc.Character.Entity.Position.X,
                (int)npc.Character.Entity.Position.Y, (int)npc.Character.Entity.Size.X,
                (int)npc.Character.Entity.Size.Y);
            if (targetPixelRect.Intersects(npcBounds)) return false;
        }

        // 4. Validar contra transições de área (portais)
        for (int i = 0; i < _area.Transitions.Count; i++)
        {
            MapAssets.Transition transition = _area.Transitions[i];
            if (transition.Region.Intersects(new Vector2(targetPixelRect.X, targetPixelRect.Y),
                new Vector2(targetPixelRect.Width, targetPixelRect.Height)))
                return false;
        }

        // 5. Validar contra pontos de spawn protegidos
        foreach (Vector2 spawnPos in _area.Spawns.Values)
        {
            var spawnRect = new Rectangle((int)spawnPos.X, (int)spawnPos.Y, tileSize, tileSize);
            if (targetPixelRect.Intersects(spawnRect)) return false;
        }

        // 6. Persistir no estado autoritativo
        if (!_areaState.TryAdd(definitionId, targetTile, out _)) return false;

        // 7. Atualizar colisão imediata
        _collisionGrid.AddObstacle(targetTile, footprintTiles);
        InvalidateNpcNavigation();
        InvalidateEnemyNavigation();

        // 8. Atualizar a faixa estática a partir do estado autoritativo
        RebuildStaticDrawItems();

        return true;
    }

    private bool TryRemoveObject(TileTarget target)
    {
        int tileSize = _configuration.TileSize;
        if (target.PlacedObject is not PlacedObjectState expected
            || !_areaState.TryGetAt(target.TilePosition, out PlacedObjectState? current)
            || current is null || !string.Equals(current.Id, expected.Id, StringComparison.Ordinal))
        {
            return false;
        }

        if (!_areaState.TryRemoveAt(target.TilePosition, out PlacedObjectState? removed)) return false;

        PropAssets.PropDefinition def = _propAssets.Get(removed!.DefinitionId);
        int tilesX = (int)(def.FootprintSize.X / tileSize);
        int tilesY = (int)(def.FootprintSize.Y / tileSize);
        Point footprintTiles = new Point(tilesX, tilesY);

        _collisionGrid.RemoveObstacle(target.TilePosition, footprintTiles);
        InvalidateNpcNavigation();
        InvalidateEnemyNavigation();
        RebuildStaticDrawItems();

        return true;
    }

    private bool IsNearSleepPoint() => BedInteraction.CanInteract(_area.Data, PlayerCenter,
        _player.Entity.Size, _configuration.TileSize, _configuration.InteractionRange, HasLineOfSight);

    private void InvalidateNpcNavigation()
    {
        for (int i = 0; i < _npcs.Length; i++) _npcs[i].InvalidateNavigation();
    }

    /// <summary>
    /// Projeta no registro da cena somente os atores cuja área lógica é esta. A entidade é a
    /// mesma do roster; ativar/desativar não cria uma segunda cópia do NPC.
    /// </summary>
    private void SyncNpcActivation(bool updateResources)
    {
        for (int index = 0; index < _npcs.Length; index++)
        {
            DemoNpc npc = _npcs[index];
            bool inArea = string.Equals(npc.CurrentAreaId, _area.Id, StringComparison.Ordinal);
            bool active = npc.Character.Entity.IsActive;
            if (inArea && !active)
            {
                npc.Activate(_collisionGrid);
                _entities.Add(npc.Character.Entity);
                if (updateResources) _resources.EntitiesAdded(1);
            }
            else if (!inArea && active)
            {
                npc.Deactivate();
                if (_entities.Remove(npc.Character.Entity.Id) && updateResources)
                    _resources.EntitiesRemoved(1);
            }
        }
    }

    private void RevalidateSelectedTarget()
    {
        if (_selectedTarget is not TileTarget selected) return;

        TileTarget? current = _targetResolver.GetWorldTarget(selected.WorldCenter, _player.Entity);
        if (current is not TileTarget resolved
            || !ReferenceEquals(selected.Entity, resolved.Entity)
            || selected.PlacedObject?.Id != resolved.PlacedObject?.Id)
        {
            _selectedTarget = null;
            _selectedTargetStatusText = null;
            return;
        }

        _selectedTarget = resolved;
    }

    private string FormatTargetStatus(TileTarget target)
    {
        string entityId = target.Entity?.Id ?? _configuration.Text.NoTargetLabel;
        string objectId = target.PlacedObject is PlacedObjectState placed
            ? string.Format(CultureInfo.InvariantCulture, _configuration.Text.PlacedObjectIdentityFormat,
                placed.DefinitionId, placed.Id)
            : _configuration.Text.NoTargetLabel;
        string status = string.Format(CultureInfo.InvariantCulture, _configuration.Text.TargetInspectionFormat,
            target.TilePosition.X, target.TilePosition.Y, entityId, objectId);
        if (_fishingCatalog is not null
            && _fishing.FindPot(AreaId, target.TilePosition.X, target.TilePosition.Y) is CrabPotState pot)
        {
            (TitleKey key, string fallback) = pot.Phase switch
            {
                CrabPotPhase.Waiting => (TitleKey.FishingCrabPotWaiting, "Covo iscado aguardando o próximo dia."),
                CrabPotPhase.Ready => (TitleKey.FishingCrabPotReady, "Covo pronto para coleta."),
                _ => (TitleKey.FishingCrabPotEmpty, "O covo ainda está vazio."),
            };
            status += " · " + string.Format(CultureInfo.InvariantCulture,
                FishingText(TitleKey.FishingCrabPotStateFormat, "Covo: {0}"), FishingText(key, fallback));
        }
        return status;
    }

    private readonly struct FarmSlot
    {
        public Point Tile { get; }
        public Vector2 Position { get; }
        public string Id { get; }
        public int FeetY { get; }

        public FarmSlot(Point tile, Vector2 position, string id, int feetY)
        {
            Tile = tile;
            Position = position;
            Id = id;
            FeetY = feetY;
        }
    }

    private struct DrawItem : IComparable<DrawItem>
    {
        public DepthSortKey Key;
        public readonly DemoCharacter? Character;
        public readonly TrainingDummy? Dummy;
        public readonly GreenGel? Enemy;
        public readonly ArenaPickup? Pickup;
        public readonly DroppedItem? Dropped;
        public readonly Texture2D? DroppedTexture;
        public readonly Rectangle DroppedSource;
        public readonly FallingTree? Fall;
        public readonly WildTreeView? WildTree;
        public readonly FallingWildTree? FallWild;
        public readonly int WildTreeTileSize;
        public readonly MapAssets.PropPlacement? Prop;
        public readonly MapAssets.DepthElement? Depth;
        public readonly Particle? Step;
        public readonly FarmSlot Farm;
        public readonly int FarmFrame;
        public readonly bool IsFarm;
        public readonly bool IsDeadFarm;
        public readonly int MinimumRow;
        public readonly ResourceVisual? Visual;
        public readonly int RenderDivisor;

        public DrawItem(DemoCharacter? character, MapAssets.PropPlacement? prop)
        {
            Key = default;
            Character = character;
            Dummy = null;
            Enemy = null;
            Prop = prop;
            Depth = null;
            Farm = default;
            FarmFrame = -1;
            IsFarm = false;
            MinimumRow = 0;
        }

        public DrawItem(TrainingDummy dummy)
        {
            Key = default;
            Character = null;
            Dummy = dummy;
            Enemy = null;
            Prop = null;
            Depth = null;
            Farm = default;
            FarmFrame = -1;
            IsFarm = false;
            MinimumRow = 0;
        }

        public DrawItem(GreenGel enemy)
        {
            Key = default;
            Character = null;
            Dummy = null;
            Enemy = enemy;
            Prop = null;
            Depth = null;
            Farm = default;
            FarmFrame = -1;
            IsFarm = false;
            MinimumRow = 0;
        }

        public DrawItem(FallingTree fall)
        {
            Fall = fall;
        }

        public DrawItem(WildTreeView tree, int tileSize)
        {
            Key = default;
            WildTree = tree;
            WildTreeTileSize = tileSize;
        }

        public DrawItem(FallingWildTree fall, int tileSize)
        {
            Key = default;
            FallWild = fall;
            WildTreeTileSize = tileSize;
        }

        public DrawItem(ArenaPickup pickup, int frame)
        {
            Pickup = pickup;
            FarmFrame = frame;
        }

        public DrawItem(DroppedItem dropped, Texture2D texture, Rectangle source)
        {
            Dropped = dropped;
            DroppedTexture = texture;
            DroppedSource = source;
        }

        public DrawItem(MapAssets.DepthElement depth) : this(depth, minimumRow: 0)
        {
        }

        public DrawItem(MapAssets.DepthElement depth, int minimumRow)
        {
            Key = default;
            Character = null;
            Dummy = null;
            Enemy = null;
            Prop = null;
            Depth = depth;
            Farm = default;
            FarmFrame = -1;
            IsFarm = false;
            MinimumRow = minimumRow;
            Visual = null;
            RenderDivisor = 1;
        }

        /// <summary>Cópia de uma camada de recurso com recorte absoluto e escala compacta opcional.</summary>
        public DrawItem(MapAssets.DepthElement depth, ResourceVisual visual, int minimumRow, int renderDivisor)
        {
            Key = default;
            Character = null;
            Dummy = null;
            Enemy = null;
            Prop = null;
            Depth = depth;
            Farm = default;
            FarmFrame = -1;
            IsFarm = false;
            MinimumRow = minimumRow;
            Visual = visual;
            RenderDivisor = renderDivisor;
        }

        public DrawItem(FarmSlot farm, int frame, bool isDeadFarm = false)
        {
            Key = default;
            Character = null;
            Dummy = null;
            Enemy = null;
            Prop = null;
            Depth = null;
            Farm = farm;
            FarmFrame = frame;
            IsFarm = true;
            IsDeadFarm = isDeadFarm;
            MinimumRow = 0;
        }

        public DrawItem(in Particle step)
        {
            Step = step;
        }

        public void RefreshKey(int sequence)
        {
            if (Dropped is DroppedItem dropped)
            {
                Key = new DepthSortKey(dropped.Y + DroppedItemCollection.VisualSize / 2, dropped.Id,
                    partIndex: 1, sequence: sequence);
                return;
            }
            if (Step is Particle step)
            {
                Key = SceneEffects.FootstepSortKey(step, sequence);
                return;
            }
            if (Fall is FallingTree fall)
            {
                Key = new DepthSortKey(fall.Pivot.Y, fall.Depth.Id, partIndex: 1, sequence: sequence);
                return;
            }
            if (FallWild is FallingWildTree fallingWild)
            {
                Key = new DepthSortKey(fallingWild.Pivot.Y, fallingWild.Tree.EntityId, partIndex: 1, sequence: sequence);
                return;
            }
            if (WildTree is WildTreeView wildTree)
            {
                Key = new DepthSortKey(WildTreeAtlas.GetFeetY(wildTree.TileY, WildTreeTileSize),
                    wildTree.EntityId, sequence: sequence);
                return;
            }
            if (IsFarm)
            {
                Key = new DepthSortKey(Farm.FeetY, Farm.Id, sequence: sequence);
                return;
            }

            if (Dummy is TrainingDummy dummy)
            {
                Key = new DepthSortKey(dummy.Position.Y + dummy.Size.Y, dummy.Id, sequence: sequence);
                return;
            }

            if (Pickup is ArenaPickup pickup)
            {
                Key = new DepthSortKey(pickup.Center.Y + ArenaPickup.Size, pickup.EnemyId, partIndex: 1,
                    sequence: sequence);
                return;
            }

            if (Enemy is GreenGel enemy)
            {
                Key = new DepthSortKey(enemy.Position.Y + enemy.FootprintSize.Y, enemy.Id, sequence: sequence);
                return;
            }

            if (Depth is not null)
            {
                // A camada inteira é uma unidade: a base fica no fim da linha mais baixa,
                // independente do topo da imagem ou do zoom.
                Key = new DepthSortKey(Depth.FeetY, Depth.Id, sequence: sequence);
                return;
            }

            if (Character is not null)
            {
                Key = new DepthSortKey(Character.Entity.Position.Y + Character.Entity.Size.Y, Character.Entity.Id,
                    sequence: sequence);
                return;
            }

            MapAssets.PropPlacement prop = Prop!;
            Key = new DepthSortKey(prop.Position.Y + prop.Definition.FootprintSize.Y, prop.Id, sequence: sequence);
        }

        public readonly int CompareTo(DrawItem other) => DepthSort.Compare(Key, other.Key);

        public readonly void Draw(SpriteRenderer renderer, Camera2D camera, Texture2D effectsTexture,
            Texture2D propTexture, Texture2D farmTexture, Texture2D combatTexture, Texture2D itemTexture,
            Texture2D iconTexture, TileMapRenderer mapRenderer, Rectangle worldView, DemoCharacter player, Texture2D poses,
            Rectangle? pose, MapAssets.DepthElement? shaking, float shakeRemaining,
            Texture2D farmPropsTexture, Texture2D foragingSpritesTexture, string? shakingWildTreeId)
        {
            if (Dropped is DroppedItem dropped)
            {
                if (new Rectangle(dropped.X - 4, dropped.Y - 8, 8, 16).Intersects(worldView) is false) return;
                float progress = Math.Clamp(dropped.Age / .30f, 0f, 1f);
                int bounce = (int)MathF.Round(-MathF.Sin(progress * MathF.PI) * 3f,
                    MidpointRounding.AwayFromZero);
                var shadow = new Rectangle(dropped.X - 3, dropped.Y + 2, 6, 2);
                var destination = new Rectangle(dropped.X - DroppedItemCollection.VisualSize / 2,
                    dropped.Y - DroppedItemCollection.VisualSize / 2 - bounce,
                    DroppedItemCollection.VisualSize, DroppedItemCollection.VisualSize);
                renderer.DrawRectangle(shadow, new Color(24, 28, 20, 90));
                renderer.DrawSprite(DroppedTexture!, destination, Color.White, DroppedSource);
                return;
            }
            if (Step is Particle step)
            {
                SceneEffects.DrawFootstep(renderer, effectsTexture, step, camera, worldView);
                return;
            }
            if (FallWild is FallingWildTree fallWild)
            {
                float progress = fallWild.Age / .54f;
                float angle = fallWild.Direction * MathHelper.PiOver2 * progress * progress;
                float opacity = Math.Min(1, (1 - progress) * 5);
                Rectangle cull = worldView;
                cull.Inflate(80, 80);
                if (!cull.Contains(fallWild.Pivot)) return;
                DrawWildTreeVisual(renderer, farmPropsTexture, foragingSpritesTexture, fallWild.Tree,
                    WildTreeTileSize, fallWild.Pivot, Vector2.Zero, angle, opacity);
                return;
            }
            if (WildTree is WildTreeView wildTree)
            {
                int tileSize = WildTreeTileSize;
                var cellRect = new Rectangle(wildTree.TileX * tileSize, wildTree.TileY * tileSize,
                    tileSize, tileSize);
                Rectangle destination = WildTreeAtlas.GetDestination(wildTree.TileX, wildTree.TileY,
                    wildTree.Stage, tileSize);
                if (!cellRect.Intersects(worldView) && !destination.Intersects(worldView)) return;
                Vector2 pivot = WildTreeAtlas.GetBasePivot(wildTree.TileX, wildTree.TileY, tileSize);
                Vector2 offset = shakeRemaining > 0
                    && string.Equals(wildTree.EntityId, shakingWildTreeId, StringComparison.Ordinal)
                    ? new Vector2(MathF.Sin(shakeRemaining * 48f) * 2f, 0f)
                    : Vector2.Zero;
                DrawWildTreeVisual(renderer, farmPropsTexture, foragingSpritesTexture, wildTree,
                    tileSize, pivot, offset, 0f, 1f);
                return;
            }
            if (Fall is FallingTree fall)
            {
                float progress = fall.Age / .54f;
                float angle = fall.Direction * MathHelper.PiOver2 * progress * progress;
                float opacity = Math.Min(1, (1 - progress) * 5);
                Rectangle cull = worldView;
                cull.Inflate(80, 80);
                if (!cull.Contains(fall.Pivot)) return;
                for (int i = 0; i < fall.Depth.Cells.Count; i++)
                {
                    MapAssets.DepthCell cell = fall.Depth.Cells[i];
                    if (cell.Row < fall.FirstStumpRow)
                        mapRenderer.DrawRotatedCell(renderer, fall.Depth.Layer, cell.Column, cell.Row,
                            fall.Pivot, Vector2.Zero, angle, Color.White * opacity);
                }
                return;
            }
            if (IsFarm)
            {
                if (IsDeadFarm)
                {
                    renderer.DrawSprite(iconTexture, Farm.Position, Color.White,
                        FarmingIconAtlas.GetCell(FarmingIconAtlas.DeadCropFrame));
                    return;
                }
                FarmAtlasCell cell = FarmingAtlas.GetCell(FarmFrame);
                renderer.DrawSprite(farmTexture, Farm.Position, Color.White,
                    new Rectangle(cell.X, cell.Y, cell.Width, cell.Height));
                return;
            }

            if (Dummy is TrainingDummy dummy)
            {
                var visualBounds = new Rectangle(
                    (int)MathF.Floor(dummy.Position.X),
                    (int)MathF.Floor(dummy.Position.Y + TrainingDummy.VisualOffsetY),
                    TrainingDummy.FrameWidth,
                    TrainingDummy.FrameHeight);
                if (!visualBounds.Intersects(worldView)) return;
                Rectangle source = dummy.IsDefeated ? CombatAtlas.DummyDefeatedRect : CombatAtlas.DummyIntactRect;
                Color tint = dummy.IsFlashing ? new Color(255, 140, 120, 255) : Color.White;
                var drawPosition = new Vector2(
                    MathF.Round(dummy.Position.X, MidpointRounding.AwayFromZero),
                    MathF.Round(dummy.Position.Y + TrainingDummy.VisualOffsetY, MidpointRounding.AwayFromZero));
                renderer.DrawSprite(combatTexture, drawPosition, tint, source);
                return;
            }

            if (Pickup is ArenaPickup pickup)
            {
                var bounds = new Rectangle((int)MathF.Round(pickup.Position.X),
                    (int)MathF.Round(pickup.Position.Y), ArenaPickup.Size, ArenaPickup.Size);
                if (!bounds.Intersects(worldView)) return;
                FarmAtlasCell cell = FarmingAtlas.GetCell(FarmFrame);
                Vector2 drawPosition = bounds.Location.ToVector2() - new Vector2((cell.Width - ArenaPickup.Size) / 2);
                renderer.DrawSprite(itemTexture, drawPosition, Color.White,
                    new Rectangle(cell.X, cell.Y, cell.Width, cell.Height));
                return;
            }

            if (Enemy is GreenGel enemy)
            {
                Rectangle visual = enemy.VisualBounds;
                if (!visual.Intersects(worldView)) return;
                Rectangle source = CombatAtlas.GetGelRect(enemy.State);
                Color tint = enemy.IsFlashing ? new Color(255, 150, 135, 255) : Color.White;
                Vector2 drawPosition = camera.SnapWorldPosition(enemy.Position + enemy.VisualOffset);
                renderer.DrawSprite(combatTexture, drawPosition, tint, source);
                return;
            }

            if (Depth is MapAssets.DepthElement depth)
            {
                // Pedras comuns preservam o autorado 2x2, mas são apresentadas em escala inteira
                // menor, apoiadas na única célula sólida. O atlas e a colisão não mudam.
                if (Visual is ResourceVisual compact && RenderDivisor > 1)
                {
                    int tileSize = mapRenderer.TileSize.X;
                    Rectangle compactBounds = ResourcePresentation.CompactBounds(compact, tileSize);
                    if (!compactBounds.Intersects(worldView)) return;
                    for (int i = 0; i < depth.Cells.Count; i++)
                    {
                        MapAssets.DepthCell cell = depth.Cells[i];
                        if (cell.Row < MinimumRow) continue;
                        Rectangle destination = ResourcePresentation.CellDestination(compact,
                            cell.Column, cell.Row, tileSize, RenderDivisor);
                        if (destination.Intersects(worldView))
                            mapRenderer.DrawTileCell(renderer, depth.Layer, cell.Column, cell.Row, destination);
                    }
                    return;
                }

                // Culling pela área visual completa: a copa pode continuar visível com a
                // base fora da viewport. Células fora da área não são enviadas ao batch.
                if (!depth.IsVisible(worldView)) return;
                for (int i = 0; i < depth.Cells.Count; i++)
                {
                    MapAssets.DepthCell cell = depth.Cells[i];
                    if (cell.Row < MinimumRow) continue;
                    if (cell.Bounds.Intersects(worldView))
                    {
                        if (ReferenceEquals(depth, shaking) && i < depth.Cells.Count * 3 / 4)
                            mapRenderer.DrawRotatedCell(renderer, depth.Layer, cell.Column, cell.Row,
                                cell.Bounds.Location.ToVector2(), new Vector2(MathF.Sin(shakeRemaining * 48) * 2f, 0), 0, Color.White);
                        else mapRenderer.DrawTileCell(renderer, depth.Layer, cell.Column, cell.Row);
                    }
                }
                return;
            }

            if (Character is not null)
            {
                if (ReferenceEquals(Character, player) && pose is Rectangle action)
                    Character.Draw(renderer, camera, poses, action);
                else Character.Draw(renderer, camera);
                return;
            }

            MapAssets.PropPlacement prop = Prop!;
            Vector2 position = prop.Position + prop.Definition.VisualOffset;
            position = new Vector2(MathF.Round(position.X, MidpointRounding.AwayFromZero),
                MathF.Round(position.Y, MidpointRounding.AwayFromZero));
            renderer.DrawSprite(propTexture, position, Color.White, prop.Definition.SourceRectangle);
        }

        private static void DrawWildTreeVisual(SpriteRenderer renderer, Texture2D farmPropsTexture,
            Texture2D foragingSpritesTexture, WildTreeView tree, int tileSize, Vector2 pivot,
            Vector2 offset, float rotation, float opacity)
        {
            Rectangle destination = WildTreeAtlas.GetDestination(tree.TileX, tree.TileY, tree.Stage, tileSize);
            Rectangle source = WildTreeAtlas.GetSource(tree.SpeciesId);
            Vector2 scale = new(destination.Width / (float)WildTreeAtlas.FrameWidth,
                destination.Height / (float)WildTreeAtlas.FrameHeight);
            Vector2 origin = new(WildTreeAtlas.FrameWidth / 2f, WildTreeAtlas.FrameHeight);
            Vector2 position = pivot + offset;
            Color tint = Color.White * opacity;
            renderer.DrawTransformedSprite(farmPropsTexture, position, source, tint, rotation, origin, scale);
            if (tree.MossLevel > 0)
            {
                Vector2 mossPosition = new(tree.TileX * tileSize - 8, tree.TileY * tileSize - 16);
                Rectangle mossSource = ForagingSpriteAtlas.GetCell(tree.MossLevel >= 2 ? 19 : 17);
                renderer.DrawTransformedSprite(foragingSpritesTexture, position, mossSource, tint,
                    rotation, pivot - mossPosition, Vector2.One);
            }
        }
    }

    private void FollowPlayer()
    {
        // Mantém o personagem abaixo do painel sem alterar o contrato de câmera da engine.
        Point internalSize = GetInternalSize();
        Vector2 visible = Camera.GetVisibleWorldSize(internalSize);
        var anchor = new Vector2(visible.X * 0.5f, visible.Y * 0.8f);
        Camera.Position = _player.Entity.Position - anchor;
        Camera.ClampToWorld(_area.Map.PixelSize.ToVector2(), internalSize);
    }

    private Point GetInternalSize() =>
        new(_configuration.Rendering.InternalWidth, _configuration.Rendering.InternalHeight);

    public void Dispose()
    {
        if (_disposed) return;
        Exit();
        _disposed = true;
    }
}
