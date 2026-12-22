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
    private MapAssets.DepthElement? _shakingTree;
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
    private readonly Func<string?> _getSelectedItemId;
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
    private TimeSpan _feedbackRemaining;
    public string? EssentialFeedback => _feedbackRemaining > TimeSpan.Zero ? _farmingStatusText : null;

    private string? ActionFeedback
    {
        set
        {
            _farmingStatusText = value;
            _feedbackRemaining = value is null ? TimeSpan.Zero : TimeSpan.FromSeconds(2);
        }
    }
    private Texture2D? _markerTexture;
    private bool _markerInvalid;
    private bool _entered;
    private bool _disposed;
    private bool _nearBed;
    private bool _collisionOverlay;

    public Camera2D Camera { get; } = new();
    public bool FreeCamera { get; private set; }
    /// <summary>Oculta somente os marcadores visuais demonstrativos durante capturas de evidência.</summary>
    internal bool HideDemoMarkers { get; set; }
    public string AreaId => _area.Id;
    public Vector2 PlayerPosition => _player.Entity.Position;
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
        string[] damageText, string[] pickupText, DemoSaveData? state = null, ArenaVisit? retainedVisit = null,
        Vector2? initialPosition = null, PlayerProfile? profile = null, bool diagnosticCombat = false,
        Func<MapAssets.PropPlacement, bool>? openContainer = null, Func<GreenhouseState>? greenhouseState = null,
        Func<string, bool>? openCommerce = null)
    {
        _graphicsDevice = graphicsDevice;
        _renderer = renderer;
        _configuration = configuration;
        _input = input;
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
            damageText, pickupText);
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
        _worldResources = worldResources;
        _fruitTrees = fruitTrees ?? throw new ArgumentNullException(nameof(fruitTrees));
        _getSelectedItemId = getSelectedItemId;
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

        foreach (PlacedObjectState placed in _areaState.GetAll())
        {
            PropAssets.PropDefinition def = _propAssets.Get(placed.DefinitionId);
            int tilesX = (int)(def.FootprintSize.X / _configuration.TileSize);
            int tilesY = (int)(def.FootprintSize.Y / _configuration.TileSize);
            _collisionGrid.AddObstacle(new Point(placed.TileX, placed.TileY), new Point(tilesX, tilesY));
        }
        // O mapa autorado deixa as células conversíveis livres; a cena restaura a colisão
        // inicial a partir do estado da sessão, que sobrevive às transições de área.
        _resourceCollision.Apply(_worldResources, area.Id);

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
        RecreateMarkerTexture();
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
            _graphicsDevice.DeviceReset += OnDeviceReset;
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
        _graphicsDevice.DeviceReset -= OnDeviceReset;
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
        _effects.Clear();
        _fallingCount = 0;
        _shakingTree = null;
        _defeatPending = false;
        _entered = false;
        _resources.SceneExited();
    }

    public void Update(TimeSpan elapsed)
    {
        if (!_entered) throw new InvalidOperationException("A cena precisa estar ativa para atualizar.");
        if (elapsed == TimeSpan.Zero || _playerCombat.Health.IsDefeated) return;
        _feedbackRemaining = elapsed >= _feedbackRemaining ? TimeSpan.Zero : _feedbackRemaining - elapsed;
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
        if (selectedItem is not { IsWeapon: true }) _playerCombat.CancelGuard();
        _combat.CancelIfSelectionChanged(selectedItem);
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
        float moveSpeed = _configuration.PlayerSpeed
            * (_input.IsHeld(DemoAction.Sprint) ? _configuration.RunSpeedMultiplier : 1f)
            * _playerEnergy.MovementSpeedMultiplier;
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
        else if (!_combat.IsAttacking && !_playerCombat.IsGuarding && !_toolAction.IsActive)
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
                if (!transition.RequiresInteraction
                    && transition.Region.Intersects(_player.Entity.Position, _player.Entity.Size))
                {
                    _requestTransition(transition);
                    return;
                }
            }
        }

        UpdateEnemies(elapsed);
        if (_defeatPending) return;

        _player.UpdateAnimation(
            FreeCamera || _combat.IsAttacking || _playerCombat.IsGuarding || _toolAction.IsActive
                ? Vector2.Zero : direction,
            !FreeCamera && !_combat.IsAttacking && !_playerCombat.IsGuarding && !_toolAction.IsActive
                && direction != Vector2.Zero,
            elapsed);
        _nearBed = !FreeCamera && IsNearSleepPoint();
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

            if (_input.IsPressed(DemoAction.PlaceObject) || _input.IsPressed(DemoAction.RemoveObject))
            {
                if (directionalTarget is TileTarget resolved)
                {
                    if (_input.IsPressed(DemoAction.PlaceObject)) TryPlaceObject(resolved.TilePosition);
                    else if (resolved.PlacedObject is not null) TryRemoveObject(resolved);
                }
            }

            bool mouseUse = _mouseInput.WasLeftPressed;
            if (!_defeatPending && _input.IsPressed(DemoAction.UseTool) && !(mouseUse && pointerConsumed)
                && !_playerCombat.IsGuarding)
            {
                if (selectedItem is { IsWeapon: true })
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
                    StartToolAction(selectedItem, mouseUse ? cursorTarget : directionalTarget);
                }
            }

            // O realce segue o cursor quando ele está no mundo; teclado usa o tile à frente.
            TileTarget? farmPreview = pointerConsumed ? directionalTarget : cursorTarget;
            if (farmPreview is TileTarget farmCandidate && IsFarmingTarget(farmCandidate.TilePosition))
            {
                _farmTarget = farmCandidate;
            }
        }

        if ((_input.IsPressed(DemoAction.InspectTarget) || _mouseInput.WasMiddlePressed) && !pointerConsumed)
        {
            TileTarget? inspectTarget = cursorTarget
                ?? (_mouseInput.WasMiddlePressed ? null : directionalTarget);
            _selectedTarget = inspectTarget is TileTarget candidate && candidate.HasInteractable ? candidate : null;
            _selectedTargetStatusText = _selectedTarget is TileTarget selected ? FormatTargetStatus(selected) : null;
        }

        // Update segue a ordem dos dados; ordenar o draw não muda a ordem dos comportamentos.
        for (int i = 0; i < _npcs.Length; i++) _npcs[i].Update(elapsed, _player);
        // Uma viagem concluída muda a área lógica no mesmo update; a projeção antiga sai antes do alvo/interação.
        SyncNpcActivation(updateResources: true);
        Entity? target = FreeCamera ? null : InteractionQuery.FindNearest(_player.Entity, _npcEntities, _configuration.InteractionRange);
        _interactionTarget = null;
        for (int i = 0; i < _npcs.Length; i++)
            if (ReferenceEquals(_npcs[i].Character.Entity, target)) _interactionTarget = _npcs[i];

        bool mouseCheck = _mouseInput.WasRightPressed;
        if (!_defeatPending && _input.IsPressed(DemoAction.CheckAction)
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
        _effects.Pickup(center, collected);
        if (collected > 0) ActionFeedback = "Gosma coletada.";
        return collected;
    }

    /// <summary>Devolve true uma única vez após o jogador chegar a zero de HP nesta cena.</summary>
    /// <summary>Cancela uma ação transitória sem aplicar impacto ou custo quando um modal assume o controle.</summary>
    public void CancelToolAction()
    {
        _toolAction.Cancel();
        _effects.CancelPose();
        _playerPose = null;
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
    /// durante a linha de tempo é ignorado; não há fila de golpes.
    /// </summary>
    private void StartToolAction(ItemDefinition? selectedItem, TileTarget? actionTarget)
    {
        if (_toolAction.IsActive) return;
        if (selectedItem is null || !FarmingActions.AcceptsToolAction(selectedItem.Category))
        {
            ActionFeedback = _farming.Messages.NotFarmland;
            return;
        }

        Point facing = actionTarget is TileTarget target && target.WorldCenter != PlayerCenter
            ? FacingTarget(target.WorldCenter)
            : _player.FacingDirection;
        if (!_toolAction.Begin(selectedItem.Id, facing, actionTarget?.TilePosition, _playerEnergy.IsExhausted))
            return;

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
                else if (ResourceTargeting.TryGet(_worldResources, _area.Id, tile, facing, itemId,
                        out ResourceState? resource)
                    && resource is not null)
                {
                    succeeded = ExecuteResourceHit(resource, itemId, facing);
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
                _farming.Items.TryGet(produceId, out ItemDefinition? produce);
                ActionFeedback = $"Colhido: {produce?.DisplayName ?? collected.ProduceItemId} x{collected.Quantity}";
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

        // Portas com requiresInteraction nunca disparam por contato: entram/saem só por CheckAction,
        // e apenas quando o jogador está sobre o vão ou mirando o tile autorado da porta.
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
        foreach (PlacedObjectState placed in _areaState.GetAll())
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
            + _effects.StepCapacity;
        if (workingCapacity > _drawOrder.Length)
            Array.Resize(ref _drawOrder, Math.Max(_drawOrder.Length * 2, workingCapacity));
    }

    public void Draw()
    {
        if (!_entered) throw new InvalidOperationException("A cena precisa estar ativa para desenhar.");
        if (_markerInvalid) RecreateMarkerTexture();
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
        if (!HideDemoMarkers)
        {
            _renderer.DrawSprite(_markerTexture!, new Vector2(tileSize * 5 + 4, tileSize * 12 + 4), Color.White);
            _renderer.DrawSprite(_markerTexture!, new Vector2(tileSize * 15 + 4, tileSize * 13 + 4), Color.White);
            _renderer.DrawSprite(_markerTexture!, new Vector2(tileSize * 25 + 4, tileSize * 12 + 4), Color.White);
        }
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
        for (int i = 0; i < _fallingCount; i++) _drawOrder[_drawCount++] = new DrawItem(_falling[i]);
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
                _posesAtlas, _playerPose, _shakingTree, _shakeRemaining);
            else _farmDrawOrder[farmIndex++].Draw(_renderer, Camera, _effectsAtlas, _propAssets.Texture,
                _farmingPlantTexture, _combatTexture, _farmingTexture, _farmingIconTexture, _mapRenderer, worldView, _player,
                _posesAtlas, _playerPose, _shakingTree, _shakeRemaining);
        }
        _effects.DrawWorld(_renderer, _effectsAtlas, worldView);
        if (_area.Data.ForecastPoint is Vector2 forecast)
            _renderer.DrawSprite(_effectsAtlas, forecast - new Vector2(8), Color.White,
                EffectArt.ParticleFrame(EffectFrame.ForecastBoard));
        _renderer.EndPass();
        _renderer.BeginWorld(Camera, RenderLayer.Foreground);
        _mapRenderer.DrawLayer(_renderer, Camera, viewport, RenderLayer.Foreground);
        if (!HideDemoMarkers)
            _renderer.DrawRectangle(new Rectangle(tileSize * 5 + 8, tileSize * 11, 1, tileSize * 3), Color.Yellow);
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
        _effects.DrawLabels(_renderer, font, view);
        _renderer.EndPass();
    }

    private void UpdatePose(string? selection)
    {
        if (_playerCombat.IsGuarding || _playerCombat.IsRecoiling || FreeCamera)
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
        if (_shakeRemaining == 0) _shakingTree = null;
        int alive = 0;
        for (int i = 0; i < _fallingCount; i++)
        {
            FallingTree tree = _falling[i] with { Age = _falling[i].Age + dt };
            if (tree.Age < .54f) _falling[alive++] = tree;
        }
        _fallingCount = alive;
    }

    private readonly record struct FallingTree(MapAssets.DepthElement Depth, Vector2 Pivot, int Direction, int FirstStumpRow, float Age);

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
        OnWorldChanged();
        return true;
    }

    private void DrawPlaceables()
    {
        int tileSize = _configuration.TileSize;
        foreach (PlacedObjectState placed in _areaState.GetAll())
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
        }
        OnWorldChanged();
        return true;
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
        return string.Format(CultureInfo.InvariantCulture, _configuration.Text.TargetInspectionFormat,
            target.TilePosition.X, target.TilePosition.Y, entityId, objectId);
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
        public readonly FallingTree? Fall;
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

        public DrawItem(ArenaPickup pickup, int frame)
        {
            Pickup = pickup;
            FarmFrame = frame;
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
            Rectangle? pose, MapAssets.DepthElement? shaking, float shakeRemaining)
        {
            if (Step is Particle step)
            {
                SceneEffects.DrawFootstep(renderer, effectsTexture, step, camera, worldView);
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

    private void OnDeviceReset(object? sender, EventArgs e) => _markerInvalid = true;

    private void RecreateMarkerTexture()
    {
        var texture = new Texture2D(_graphicsDevice, 8, 8);
        try
        {
            var pixels = new Color[64];
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                    pixels[y * 8 + x] = ((x + y) & 1) == 0 ? Color.OrangeRed : Color.White;
            texture.SetData(pixels);
        }
        catch
        {
            texture.Dispose();
            throw;
        }

        _resources.TextureCreated();
        if (_markerTexture is not null)
        {
            _markerTexture.Dispose();
            _resources.TextureDisposed();
        }
        _markerTexture = texture;
        _markerInvalid = false;
    }

    public void Dispose()
    {
        if (_disposed) return;
        Exit();
        if (_markerTexture is not null)
        {
            _markerTexture.Dispose();
            _markerTexture = null;
            _resources.TextureDisposed();
        }
        _disposed = true;
    }
}
