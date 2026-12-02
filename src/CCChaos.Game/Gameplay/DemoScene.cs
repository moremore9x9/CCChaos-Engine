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
using CCChaos.Game.Farming;
using CCChaos.Game.Resources;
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
    private readonly Texture2D _farmingTexture;
    private readonly Texture2D _farmingPlantTexture;
    private readonly Texture2D _combatTexture;
    private readonly TrainingDummy? _trainingDummy;
    private readonly GreenGel[] _enemies;
    private readonly ArenaEnemyCollision? _enemyCollision;
    public ArenaVisit? Visit { get; }
    private readonly PlayerCombatState _playerCombat;
    private readonly CombatActionExecutor _combat;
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
    private Texture2D? _markerTexture;
    private bool _markerInvalid;
    private bool _entered;
    private bool _disposed;
    private bool _nearSleepPoint;

    public Camera2D Camera { get; } = new();
    public bool FreeCamera { get; private set; }
    public string AreaId => _area.Id;
    public Vector2 PlayerPosition => _player.Entity.Position;
    public int EntityCount => _entities.Count;
    public TileTarget? SelectedTarget => _selectedTarget;
    public HealthState PlayerHealth => _playerCombat.Health;
    public bool HasCombatArea => Visit is not null;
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

    public bool ShowPlayerHealth => _playerCombat.ShouldShowHealth(HasCombatArea);
    public bool IsPlayerGuarding => _playerCombat.IsGuarding;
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
            if (_nearSleepPoint) return _configuration.Text.SleepHint;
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
        Func<bool> requestSleep, AreaWorldState areaState, Texture2D farmingTexture, Texture2D farmingPlantTexture,
        Texture2D combatTexture, EnemyCatalog enemyCatalog, PlayerCombatState playerCombat,
        FarmingSession farming, ResourceSession worldResources,
        Func<string?> getSelectedItemId, DemoSaveData? state = null, ArenaVisit? retainedVisit = null)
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
        _roster = roster;
        _propAssets = propAssets;
        _requestTransition = requestTransition;
        _tryOpenDialogue = tryOpenDialogue;
        _requestSleep = requestSleep;
        _areaState = areaState;
        _farmingTexture = farmingTexture;
        _farmingPlantTexture = farmingPlantTexture;
        _combatTexture = combatTexture;
        _playerCombat = playerCombat ?? throw new ArgumentNullException(nameof(playerCombat));
        ArgumentNullException.ThrowIfNull(enemyCatalog);
        _farming = farming;
        _worldResources = worldResources;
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

        _player = new DemoCharacter("player", area.GetSpawn(spawn), playerAssets, Color.White);
        if (area.Id == ArenaVisit.ArenaAreaId)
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
        _combat = new CombatActionExecutor(_collisionGrid, combatTargets, RecordEnemyDefeat);
        _npcs = _roster.Actors.ToArray();
        _npcEntities = new Entity[_npcs.Length];

        _drawOrder = new DrawItem[16];
        _staticDrawOrder = new DrawItem[16];
        for (int i = 0; i < _npcs.Length; i++) _npcEntities[i] = _npcs[i].Character.Entity;
        // Itens estáticos ficam numa lista própria; o desenho copia essa faixa e acrescenta
        // somente atores ativos. A ordenação in-place nunca corrompe o conjunto estático.
        RebuildStaticDrawItems();

        if (state is not null)
        {
            _player.RestoreState(state.Player);
            FollowPlayer();
        }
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
        if (HasCombatArea) _playerCombat.ProtectArenaEntry();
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
            throw new InvalidDataException("O ponto de resgate no pátio está obstruído.");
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
            if (_npcs[index].Character.Entity.IsActive) _npcs[index].Deactivate();
        }
        _resources.EntitiesRemoved(_entities.Count);
        _entities.Clear();
        _interactionTarget = null;
        _respondingNpc = null;
        _selectedTarget = null;
        _selectedTargetStatusText = null;
        _combat.Cancel();
        _playerCombat.ClearTransient();
        _defeatPending = false;
        _entered = false;
        _resources.SceneExited();
    }

    public void Update(TimeSpan elapsed)
    {
        if (!_entered) throw new InvalidOperationException("A cena precisa estar ativa para atualizar.");
        if (elapsed == TimeSpan.Zero || _playerCombat.Health.IsDefeated) return;
        SyncNpcActivation(updateResources: true);
        // Uma alteração de estado de recurso atualiza a colisão antes de mover atores.
        _resourceCollision.Apply(_worldResources, _area.Id);
        ItemDefinition? selectedItem = null;
        if (_getSelectedItemId() is string selectedItemId)
            _farming.Items.TryGet(selectedItemId, out selectedItem);
        _playerCombat.Update(elapsed);
        if (selectedItem is not { IsWeapon: true }) _playerCombat.CancelGuard();
        _combat.CancelIfSelectionChanged(selectedItem);
        CombatUpdateResult combatUpdate = _combat.Advance(elapsed);
        SwordHits += combatUpdate.HitCount;
        if (combatUpdate.Message is string combatMessage) _farmingStatusText = combatMessage;
        _trainingDummy?.Update(elapsed);
        _player.OutlineColor = _playerCombat.IsHitFlashing ? new Color(255, 120, 100) : null;
        if (_input.IsPressed(DemoAction.ToggleCamera)) FreeCamera = !FreeCamera;
        Vector2 direction = _input.GetMovement(DemoAction.MoveLeft, DemoAction.MoveRight, DemoAction.MoveUp, DemoAction.MoveDown);
        float moveSpeed = _configuration.PlayerSpeed
            * (_input.IsHeld(DemoAction.Sprint) ? _configuration.RunSpeedMultiplier : 1f);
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
        else if (!_combat.IsAttacking && !_playerCombat.IsGuarding)
        {
            _player.Move(_collisionGrid, direction * moveSpeed * (float)elapsed.TotalSeconds);
            FollowPlayer();
            for (int i = 0; i < _area.Transitions.Count; i++)
            {
                MapAssets.Transition transition = _area.Transitions[i];
                if (transition.Region.Intersects(_player.Entity.Position, _player.Entity.Size))
                {
                    _requestTransition(transition);
                    return;
                }
            }
        }

        UpdateEnemies(elapsed);
        if (_defeatPending) return;

        _player.UpdateAnimation(
            FreeCamera || _combat.IsAttacking || _playerCombat.IsGuarding ? Vector2.Zero : direction,
            !FreeCamera && !_combat.IsAttacking && !_playerCombat.IsGuarding && direction != Vector2.Zero,
            elapsed);
        _nearSleepPoint = !FreeCamera && IsNearSleepPoint();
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
                        _farmingStatusText = null;
                    }
                }
                else
                {
                    ExecuteToolAction(mouseUse ? cursorTarget : directionalTarget);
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
    }

    public int CollectArenaPickups()
    {
        if (Visit is null || !_entered || FreeCamera || _playerCombat.Health.IsDefeated) return 0;
        Vector2 center = _player.Entity.Position + _player.Entity.Size * 0.5f;
        int collected = Visit.Collect(center, _collisionGrid, _farming.Inventory, _farming.Items);
        PickupsCollected += collected;
        if (collected > 0) _farmingStatusText = "Gosma coletada.";
        return collected;
    }

    /// <summary>Devolve true uma única vez após o jogador chegar a zero de HP nesta cena.</summary>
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
            if (contact.Accepted) AcceptedContacts++;
            if (contact.GuardBlocked) GuardBlocks++;
            if (contact.Accepted || contact.GuardBlocked) _combat.Cancel();
            if (!contact.Defeated) continue;
            _defeatPending = true;
            _playerCombat.CancelGuard();
            _combat.Cancel();
            break;
        }
    }

    private bool HasLineOfSight(Vector2 from, Vector2 to) =>
        CombatActionExecutor.HasLineOfSight(_collisionGrid, from, to);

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
    /// Resolve a ação contextual de uso: recurso bloqueante recebe a ferramenta autorada;
    /// caso contrário, ferramenta de farming prepara/rega e semente planta. Um item de outra
    /// categoria mantém a mensagem de seleção sem mutar o mundo.
    /// </summary>
    private void ExecuteToolAction(TileTarget? actionTarget)
    {
        if (actionTarget is not TileTarget target)
        {
            _farmingStatusText = _farming.Messages.NotFarmland;
            return;
        }

        Point tile = target.TilePosition;
        if (_worldResources.TryGetAt(_area.Id, tile.X, tile.Y, out ResourceState? resource)
            && resource is not null)
        {
            ExecuteResourceHit(resource);
            return;
        }

        if (!IsFarmingTarget(tile))
        {
            _farmingStatusText = _farming.Messages.NotFarmland;
            return;
        }

        if (target.Entity is not null || target.PlacedObject is not null)
        {
            _farmingStatusText = _farming.Messages.Blocked;
            return;
        }

        string? selectedItemId = _getSelectedItemId();
        ItemDefinition? item = null;
        if (selectedItemId is not null) _farming.Items.TryGet(selectedItemId, out item);
        FarmingActionResult result = item?.Category == ItemCategory.Seed
            ? _farming.Plant(_area.Id, tile.X, tile.Y, selectedItemId)
            : _farming.UseTool(_area.Id, tile.X, tile.Y, selectedItemId);
        _farmingStatusText = result.SecondaryMessage is null
            ? result.Message
            : $"{result.Message} {result.SecondaryMessage}";
    }

    /// <summary>
    /// Aplica o acerto na sessão de recursos e atualiza colisão, navegação e desenho somente
    /// quando o estágio realmente muda. Ferramenta errada e alvo já removido não mutam nada.
    /// </summary>
    private void ExecuteResourceHit(ResourceState resource)
    {
        ResourceActionResult result = _resourceActions.Execute(resource, _getSelectedItemId());
        _farmingStatusText = result.Message;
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
                if (_tryOpenDialogue(_npcs[i].DialogueId))
                {
                    _npcs[i].Interact();
                    _respondingNpc = _npcs[i];
                }
                return;
            }

            if (_farming.IsFarmland(_area.Id, target.TilePosition.X, target.TilePosition.Y))
            {
                FarmTileState tile = _farming.State.GetTile(_area.Id, target.TilePosition.X, target.TilePosition.Y);
                if (tile.Crop is null) return;
                if (tile.IsMature(_farming.Crops))
                {
                    FarmingActionResult result = _farming.Harvest(_area.Id, target.TilePosition.X, target.TilePosition.Y);
                    _farmingStatusText = result.SecondaryMessage is null
                        ? result.Message
                        : $"{result.Message} {result.SecondaryMessage}";
                }
                return;
            }

            // Placas e outros props autorados usam o mesmo alvo de tile do TargetResolver.
            if (_area.FindPropAt(target.TilePosition)?.DialogueId is string dialogueId
                && _tryOpenDialogue(dialogueId))
            {
                return;
            }
        }

        // A proximidade da cama usa o mesmo CheckAction contextual, sem criar uma tecla de dormir.
        if (_nearSleepPoint && _requestSleep()) return;

        // Teclado preserva a conversa com o NPC mais próximo mesmo sem mirar exatamente nele.
        if (!fromMouse && _interactionTarget is not null && _tryOpenDialogue(_interactionTarget.DialogueId))
        {
            _interactionTarget.Interact();
            _respondingNpc = _interactionTarget;
            return;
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
            _farmingStatusText = null;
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
                _staticDrawOrder[staticIndex++] = new DrawItem(depth, minimumRow);
            }
            else
            {
                _staticDrawOrder[staticIndex++] = new DrawItem(depth);
            }
        }
        _staticDrawCount = staticIndex;

        int workingCapacity = _staticDrawCount + _npcs.Length + _enemies.Length;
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
        _area.Renderer.DrawLayer(_renderer, Camera, viewport, RenderLayer.Background);
        _renderer.EndPass();
        _renderer.BeginWorld(Camera, RenderLayer.World);
        _area.Renderer.DrawLayer(_renderer, Camera, viewport, RenderLayer.World);
        DrawFarmSoil();
        DrawFarmSelection();
        _renderer.DrawSprite(_markerTexture!, new Vector2(tileSize * 5 + 4, tileSize * 12 + 4), Color.White);
        _renderer.DrawSprite(_markerTexture!, new Vector2(tileSize * 15 + 4, tileSize * 13 + 4), Color.White);
        _renderer.DrawSprite(_markerTexture!, new Vector2(tileSize * 25 + 4, tileSize * 12 + 4), Color.White);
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
            if (drawProp) _drawOrder[propIndex++].Draw(_renderer, _propAssets.Texture, _farmingPlantTexture,
                _combatTexture, _farmingTexture, _area.Renderer, worldView);
            else _farmDrawOrder[farmIndex++].Draw(_renderer, _propAssets.Texture, _farmingPlantTexture,
                _combatTexture, _farmingTexture, _area.Renderer, worldView);
        }
        DrawTrainingDummyHealthBar(worldView);
        DrawEnemyHealthBars(worldView);
        DrawActiveAttack(worldView);
        DrawPlayerGuard();
        _renderer.EndPass();
        _renderer.BeginWorld(Camera, RenderLayer.Foreground);
        _area.Renderer.DrawLayer(_renderer, Camera, viewport, RenderLayer.Foreground);
        _renderer.DrawRectangle(new Rectangle(tileSize * 5 + 8, tileSize * 11, 1, tileSize * 3), Color.Yellow);
        _renderer.EndPass();
    }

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
            int frame = FarmingVisuals.CropFrame(tile.Crop, _farming.Crops);
            _farmDrawOrder[_farmDrawCount++] = new DrawItem(slot, frame);
        }

        for (int i = 0; i < _farmDrawCount; i++) _farmDrawOrder[i].RefreshKey(i);
        Array.Sort(_farmDrawOrder, 0, _farmDrawCount);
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

    private bool IsNearSleepPoint()
    {
        if (_area.SleepPoint is not Vector2 sleepPoint) return false;
        Vector2 playerCenter = _player.Entity.Position + _player.Entity.Size * 0.5f;
        Vector2 sleepCenter = sleepPoint + new Vector2(_configuration.TileSize * 0.5f);
        float range = _configuration.InteractionRange;
        return Vector2.DistanceSquared(playerCenter, sleepCenter) <= range * range;
    }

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
        public readonly MapAssets.PropPlacement? Prop;
        public readonly MapAssets.DepthElement? Depth;
        public readonly FarmSlot Farm;
        public readonly int FarmFrame;
        public readonly bool IsFarm;
        public readonly int MinimumRow;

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
        }

        public DrawItem(FarmSlot farm, int frame)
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
            MinimumRow = 0;
        }

        public void RefreshKey(int sequence)
        {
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

        public readonly void Draw(SpriteRenderer renderer, Texture2D propTexture, Texture2D farmTexture,
            Texture2D combatTexture, Texture2D itemTexture, TileMapRenderer mapRenderer, Rectangle worldView)
        {
            if (IsFarm)
            {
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
                Vector2 drawPosition = enemy.Position + enemy.VisualOffset;
                drawPosition = new Vector2(MathF.Round(drawPosition.X, MidpointRounding.AwayFromZero),
                    MathF.Round(drawPosition.Y, MidpointRounding.AwayFromZero));
                renderer.DrawSprite(combatTexture, drawPosition, tint, source);
                return;
            }

            if (Depth is MapAssets.DepthElement depth)
            {
                // Culling pela área visual completa: a copa pode continuar visível com a
                // base fora da viewport. Células fora da área não são enviadas ao batch.
                if (!depth.IsVisible(worldView)) return;
                for (int i = 0; i < depth.Cells.Count; i++)
                {
                    MapAssets.DepthCell cell = depth.Cells[i];
                    if (cell.Row < MinimumRow) continue;
                    if (cell.Bounds.Intersects(worldView))
                        mapRenderer.DrawTileCell(renderer, depth.Layer, cell.Column, cell.Row);
                }
                return;
            }

            if (Character is not null)
            {
                Character.Draw(renderer);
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
