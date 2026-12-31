using CCChaos.Engine.Collision;
using CCChaos.Engine.Containers;
using CCChaos.Engine.Entities;
using CCChaos.Engine.Input;
using CCChaos.Engine.Maps;
using CCChaos.Engine.Navigation;
using CCChaos.Engine.Randomness;
using CCChaos.Engine.Rendering;
using CCChaos.Engine.Simulation;
using CCChaos.Engine.Targeting;
using CCChaos.Engine.UI;
using CCChaos.Engine.World;
using Microsoft.Xna.Framework;

namespace CCChaos.Engine.PortabilitySample;

/// <summary>
/// Sessão de mundo própria da amostra. Não conhece MonoGame.Game, GraphicsDevice nem
/// tipos de CCChaos.Game; usa apenas contratos técnicos de CCChaos.Engine.
/// </summary>
public sealed class SampleWorldSession
{
    private static readonly SampleAction[] AllActions = Enum.GetValues<SampleAction>();
    private static readonly Point[] CardinalFacings = [new(-1, 0), new(1, 0), new(0, -1), new(0, 1)];

    private readonly Dictionary<string, TileMap> _maps;
    private readonly Dictionary<(string Area, string Entry), Point> _entryTiles;
    private readonly AreaGraph _areaGraph;
    private readonly ulong _initialSeed;
    private readonly FixedContainerPolicy _policy;
    private readonly Action<long> _pulseCallback;
    private readonly HashSet<string> _litObjects = new(StringComparer.Ordinal);

    private SimulationClock _clock;
    private FixedStepTimeline _timeline;
    private SimulationScheduler _scheduler;
    private GameplayInputGate _gate = new();
    private DeterministicRandom _random;
    private AreaDestination? _pendingDestination;

    public SampleWorldSession(string contentRoot, ulong seed = SampleRules.DefaultSeed)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(contentRoot);
        _initialSeed = seed == 0 ? SampleRules.DefaultSeed : seed;
        _pulseCallback = HandlePulseDue;
        _maps = new Dictionary<string, TileMap>(StringComparer.Ordinal)
        {
            [SampleRules.CourtyardArea] = LoadMap(contentRoot, SampleRules.CourtyardArea),
            [SampleRules.TerraceArea] = LoadMap(contentRoot, SampleRules.TerraceArea),
        };
        _entryTiles = new Dictionary<(string, string), Point>
        {
            [(SampleRules.CourtyardArea, "start")] = new Point(2, 5),
            [(SampleRules.CourtyardArea, "arch")] = new Point(14, 1),
            [(SampleRules.TerraceArea, "south")] = new Point(2, 7),
            [(SampleRules.TerraceArea, "arch")] = new Point(1, 7),
        };
        _areaGraph = BuildAreaGraph();

        Entities = new EntityCollection();
        _policy = new FixedContainerPolicy(SampleRules.MaxStack,
            acceptedItems: [SampleRules.PebbleId, SampleRules.SparkId]);
        Inventory = new ItemContainer(SampleRules.InventoryCapacity, _policy);
        Chest = new ItemContainer(SampleRules.ChestCapacity, _policy);

        Actor = new Entity(SampleRules.ActorId, Vector2.Zero, new Vector2(SampleRules.ActorSize));
        Keeper = new Entity(SampleRules.KeeperId, Vector2.Zero, new Vector2(SampleRules.ActorSize));
        Entities.Add(Actor);
        Entities.Add(Keeper);

        _clock = new SimulationClock();
        _timeline = new FixedStepTimeline(SampleRules.FixedStepTicks);
        _scheduler = new SimulationScheduler();
        _random = new DeterministicRandom(_initialSeed);
        ResetToNewGame();
    }

    public WorldState World { get; } = new();
    public EntityCollection Entities { get; }
    public Entity Actor { get; }
    public Entity Keeper { get; }
    public ItemContainer Inventory { get; }
    public ItemContainer Chest { get; }
    public SimulationPauseController<SamplePauseDomain> Pauses { get; } = new();
    public DialogueSession Dialogue { get; } = new();
    public ScreenFade Fade { get; } = new();
    public Camera2D Camera { get; } = new() { Zoom = SampleRules.CameraZoom };
    public SimulationClock Clock => _clock;
    public FixedStepTimeline Timeline => _timeline;
    public SimulationScheduler Scheduler => _scheduler;
    public string ActiveAreaId { get; private set; } = SampleRules.CourtyardArea;
    public Point Facing { get; private set; } = new(-1, 0);
    public DynamicObstacleGrid Collision { get; private set; } = null!;
    public TargetResolver Targets { get; private set; } = null!;
    public AreaWorldState ActiveArea =>
        World.TryGet(ActiveAreaId, out AreaWorldState? state) ? state! : throw new InvalidOperationException("Área ativa ausente.");
    public TileMap ActiveMap => _maps[ActiveAreaId];
    public ulong RandomState => _random.State;
    public int PulseCount { get; private set; }
    public int AmbientPaletteIndex { get; private set; }
    public float AmbientPhase { get; private set; }
    public bool IsSimulationPaused => Pauses.IsPaused || Dialogue.IsOpen || Fade.BlocksGameplay;

    public TileMap GetMap(string areaId) => _maps[areaId];

    public bool IsBeaconLit(string placedObjectId) => _litObjects.Contains(placedObjectId);

    public IReadOnlyCollection<string> LitObjectIds => _litObjects;

    public GridPathResult PlanRoute(Point destinationTile)
    {
        Vector2 center = Actor.Position + Actor.Size * 0.5f;
        var start = new Point((int)MathF.Floor(center.X / SampleRules.TileSize),
            (int)MathF.Floor(center.Y / SampleRules.TileSize));
        return GridPathfinder.FindPath(Collision, start, destinationTile);
    }

    public void ResetToNewGame()
    {
        World.Clear();
        _litObjects.Clear();
        foreach ((string areaId, TileMap map) in _maps)
        {
            AreaWorldState state = World.GetOrCreate(areaId);
            foreach (MapObject mapObject in map.Objects)
            {
                if (!IsKnownDefinition(mapObject.Type))
                    throw new InvalidDataException($"Mapa '{areaId}' contém tipo de objeto desconhecido: '{mapObject.Type}'.");
                var tile = new Point((int)MathF.Floor(mapObject.Position.X / SampleRules.TileSize),
                    (int)MathF.Floor(mapObject.Position.Y / SampleRules.TileSize));
                if (!state.TryAdd(mapObject.Type, tile, out _))
                    throw new InvalidDataException($"Mapa '{areaId}' contém objetos sobrepostos em {tile}.");
            }
        }

        Inventory.Restore(new ItemStack?[SampleRules.InventoryCapacity]);
        Chest.Restore([new ItemStack(SampleRules.PebbleId, 3), null, null, null]);
        _clock = new SimulationClock();
        _timeline = new FixedStepTimeline(SampleRules.FixedStepTicks);
        _scheduler = new SimulationScheduler(_clock.WorldTicks);
        _random = new DeterministicRandom(_initialSeed);
        _gate = new GameplayInputGate();
        _pendingDestination = null;
        Pauses.Clear();
        Dialogue.Close();
        Fade.Reset();
        PulseCount = 0;
        AmbientPaletteIndex = 0;
        AmbientPhase = 0f;

        Point startTile = EntryTile(SampleRules.CourtyardArea, "start");
        ActiveAreaId = SampleRules.CourtyardArea;
        Facing = new Point(-1, 0);
        ActivateArea(SampleRules.CourtyardArea, TileActorPosition(startTile));
        _scheduler.Schedule(SampleRules.PulseIntervalTicks, _pulseCallback);
    }

    public void Update(TimeSpan elapsed, ActionInput<SampleAction> input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (elapsed < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(elapsed));

        Fade.Update(elapsed);
        if (Fade.ConsumeTransitionReady() && _pendingDestination is AreaDestination destination)
            CompleteAreaTransition(destination);

        bool dialogueWasOpen = Dialogue.IsOpen;
        if (!dialogueWasOpen && !Fade.BlocksGameplay && input.IsPressed(SampleAction.PauseGame))
        {
            bool pause = !Pauses.IsPausedFor(SamplePauseDomain.Menu);
            Pauses.SetPaused(SamplePauseDomain.Menu, pause);
            if (pause) _clock.Pause(); else _clock.Resume();
        }

        bool modal = Dialogue.IsOpen || Fade.BlocksGameplay || Pauses.IsPaused;
        bool gameplayAllowed = _gate.Update(modal, AnyActionHeld(input));

        if (dialogueWasOpen)
        {
            if (input.IsPressed(SampleAction.Confirm) || input.IsPressed(SampleAction.Interact))
                Dialogue.Advance();
            return;
        }

        if (Pauses.IsPaused)
        {
            FocusCamera();
            return;
        }

        if (gameplayAllowed && input.IsPressed(SampleAction.Interact))
        {
            HandleInteract();
            if (Dialogue.IsOpen || Fade.IsActive)
            {
                FocusCamera();
                return;
            }
        }

        if (gameplayAllowed && !Dialogue.IsOpen && !Fade.BlocksGameplay)
        {
            Vector2 direction = input.GetMovement(SampleAction.MoveLeft, SampleAction.MoveRight,
                SampleAction.MoveUp, SampleAction.MoveDown);
            if (direction != Vector2.Zero)
            {
                Facing = MathF.Abs(direction.X) >= MathF.Abs(direction.Y)
                    ? new Point(Math.Sign(direction.X), 0)
                    : new Point(0, Math.Sign(direction.Y));
            }

            int steps = _timeline.Advance(elapsed);
            for (int step = 0; step < steps; step++) AdvanceFixedStep(direction);
            long advanced = _clock.Advance(elapsed);
            if (advanced > 0) ActiveArea.RecordTemporalProgress(_clock.WorldTicks);
            _scheduler.ProcessDue(_clock.WorldTicks);
        }

        FocusCamera();
    }

    public SampleSaveData CaptureSave()
    {
        SimulationClockState clockState = _clock.CaptureState();
        FixedStepState timelineState = _timeline.CaptureState();
        var areas = new List<SampleAreaSave>();
        foreach (string areaId in _maps.Keys.OrderBy(id => id, StringComparer.Ordinal))
        {
            AreaWorldState area = World.GetOrCreate(areaId);
            var objects = new List<SamplePlacedSave>();
            foreach (PlacedObjectState placed in area.Enumerate())
            {
                objects.Add(new SamplePlacedSave
                {
                    Id = placed.Id,
                    DefinitionId = placed.DefinitionId,
                    TileX = placed.TileX,
                    TileY = placed.TileY,
                });
            }
            objects.Sort((left, right) => string.CompareOrdinal(left.Id, right.Id));
            areas.Add(new SampleAreaSave
            {
                AreaId = areaId,
                LastProcessedWorldTicks = area.LastProcessedWorldTicks,
                Objects = objects,
            });
        }

        var lit = _litObjects.ToList();
        lit.Sort(StringComparer.Ordinal);
        return new SampleSaveData
        {
            AreaId = ActiveAreaId,
            ActorX = Actor.Position.X,
            ActorY = Actor.Position.Y,
            FacingX = Facing.X,
            FacingY = Facing.Y,
            Areas = areas,
            Inventory = CaptureSlots(Inventory),
            Chest = CaptureSlots(Chest),
            LitObjectIds = lit,
            ClockTicks = clockState.WorldTicks,
            ClockRateRemainder = clockState.RateRemainder,
            TimelineAccumulatorTicks = timelineState.AccumulatorTicks,
            TimelineTotalSteps = timelineState.TotalSteps,
            RandomState = _random.State,
            Pulses = PulseCount,
            AmbientPaletteIndex = AmbientPaletteIndex,
            AmbientPhase = AmbientPhase,
        };
    }

    public void Restore(SampleSaveData save)
    {
        ArgumentNullException.ThrowIfNull(save);
        try
        {
            ValidateAndApply(save);
        }
        catch (InvalidDataException)
        {
            throw;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            throw new InvalidDataException($"Estado da amostra inválido: {exception.Message}", exception);
        }
    }

    private void ValidateAndApply(SampleSaveData save)
    {
        if (!_maps.ContainsKey(save.AreaId)) throw new InvalidDataException("Área ativa desconhecida.");
        if (!float.IsFinite(save.ActorX) || !float.IsFinite(save.ActorY)) throw new InvalidDataException("Posição do ator inválida.");
        var facing = new Point(save.FacingX, save.FacingY);
        if (!CardinalFacings.Contains(facing)) throw new InvalidDataException("Direção do ator inválida.");
        if (save.ClockTicks < 0 || save.TimelineTotalSteps < 0 || save.Pulses < 0)
            throw new InvalidDataException("Contadores temporais negativos.");
        Int128 previousPulse = (Int128)save.Pulses * SampleRules.PulseIntervalTicks;
        Int128 nextPulse = ((Int128)save.Pulses + 1) * SampleRules.PulseIntervalTicks;
        if (previousPulse > save.ClockTicks || nextPulse <= save.ClockTicks)
            throw new InvalidDataException("Contagem de pulsos inconsistente com o relógio.");
        if (save.AmbientPaletteIndex is < 0 or > 3 || !float.IsFinite(save.AmbientPhase))
            throw new InvalidDataException("Estado ambiente inválido.");

        var clockCandidate = new SimulationClock();
        clockCandidate.RestoreState(new SimulationClockState(save.ClockTicks, save.ClockRateRemainder, 1, 1));
        var timelineCandidate = new FixedStepTimeline(SampleRules.FixedStepTicks);
        timelineCandidate.RestoreState(new FixedStepState(save.TimelineAccumulatorTicks, save.TimelineTotalSteps));

        if (save.Areas is null || save.Areas.Count != _maps.Count) throw new InvalidDataException("Lista de áreas incompleta.");
        var candidateAreas = new Dictionary<string, AreaWorldState>(StringComparer.Ordinal);
        foreach (SampleAreaSave savedArea in save.Areas)
        {
            if (savedArea is null || string.IsNullOrWhiteSpace(savedArea.AreaId) || !_maps.ContainsKey(savedArea.AreaId))
                throw new InvalidDataException("Área salva desconhecida.");
            if (candidateAreas.ContainsKey(savedArea.AreaId)) throw new InvalidDataException("Área salva repetida.");
            if (savedArea.LastProcessedWorldTicks < 0 || savedArea.LastProcessedWorldTicks > save.ClockTicks)
                throw new InvalidDataException("Progresso temporal da área fora do intervalo.");
            if (savedArea.Objects is null) throw new InvalidDataException("Objetos da área ausentes.");
            TileMap map = _maps[savedArea.AreaId];
            var placed = new List<PlacedObjectState>();
            foreach (SamplePlacedSave saved in savedArea.Objects)
            {
                if (saved is null || string.IsNullOrWhiteSpace(saved.Id) || !IsKnownDefinition(saved.DefinitionId))
                    throw new InvalidDataException("Objeto colocado inválido.");
                if (saved.TileX < 0 || saved.TileY < 0 || saved.TileX >= map.Width || saved.TileY >= map.Height)
                    throw new InvalidDataException("Objeto colocado fora do mapa.");
                placed.Add(new PlacedObjectState
                {
                    Id = saved.Id,
                    DefinitionId = saved.DefinitionId,
                    TileX = saved.TileX,
                    TileY = saved.TileY,
                });
            }
            var candidate = new AreaWorldState(savedArea.AreaId);
            candidate.Restore(placed, savedArea.LastProcessedWorldTicks);
            candidateAreas.Add(savedArea.AreaId, candidate);
        }

        var inventoryCandidate = new ItemContainer(SampleRules.InventoryCapacity, _policy);
        inventoryCandidate.Restore(ConvertSlots(save.Inventory, SampleRules.InventoryCapacity));
        var chestCandidate = new ItemContainer(SampleRules.ChestCapacity, _policy);
        chestCandidate.Restore(ConvertSlots(save.Chest, SampleRules.ChestCapacity));

        if (save.LitObjectIds is null) throw new InvalidDataException("Lista de faróis ausente.");
        var lit = new HashSet<string>(StringComparer.Ordinal);
        foreach (string id in save.LitObjectIds)
        {
            if (string.IsNullOrWhiteSpace(id) || !lit.Add(id)) throw new InvalidDataException("ID de farol inválido ou duplicado.");
            bool found = false;
            foreach (AreaWorldState areaCandidate in candidateAreas.Values)
            {
                if (areaCandidate.TryGetAt(TileOf(areaCandidate, id), out _) || ContainsId(areaCandidate, id))
                {
                    found = true;
                    break;
                }
            }
            if (!found) throw new InvalidDataException("Farol salvo não existe no mundo.");
        }

        foreach (string litId in lit)
        {
            PlacedObjectState? beacon = FindPlaced(candidateAreas.Values, litId);
            if (beacon is null || beacon.DefinitionId != SampleRules.BeaconId)
                throw new InvalidDataException("Farol salvo não corresponde a um farol colocado.");
        }

        DynamicObstacleGrid candidateCollision = BuildCollision(save.AreaId, candidateAreas[save.AreaId]);
        var actorPosition = new Vector2(save.ActorX, save.ActorY);
        if (TileCollision.IsBlocked(candidateCollision, actorPosition, new Vector2(SampleRules.ActorSize)))
            throw new InvalidDataException("Ator salvo está bloqueado.");

        World.Clear();
        foreach ((string areaId, AreaWorldState candidate) in candidateAreas)
        {
            var restored = new List<PlacedObjectState>();
            foreach (PlacedObjectState placed in candidate.Enumerate()) restored.Add(placed);
            World.GetOrCreate(areaId).Restore(restored, candidate.LastProcessedWorldTicks);
        }
        Inventory.Restore(inventoryCandidate.Slots);
        Chest.Restore(chestCandidate.Slots);
        _litObjects.Clear();
        foreach (string id in lit) _litObjects.Add(id);

        _clock = clockCandidate;
        _timeline = timelineCandidate;
        _random = DeterministicRandom.Restore(save.RandomState);
        PulseCount = save.Pulses;
        AmbientPaletteIndex = save.AmbientPaletteIndex;
        AmbientPhase = save.AmbientPhase;
        if (nextPulse > long.MaxValue)
            throw new InvalidDataException("Agendamento de pulso fora do intervalo representável.");
        _scheduler = new SimulationScheduler(_clock.WorldTicks);
        _scheduler.Schedule((long)nextPulse, _pulseCallback);
        _gate = new GameplayInputGate();
        _pendingDestination = null;
        Pauses.Clear();
        Dialogue.Close();
        Fade.Reset();
        ActiveAreaId = save.AreaId;
        Facing = facing;
        ActivateArea(ActiveAreaId, actorPosition);
    }

    private static bool ContainsId(AreaWorldState area, string id)
    {
        foreach (PlacedObjectState placed in area.Enumerate())
            if (string.Equals(placed.Id, id, StringComparison.Ordinal)) return true;
        return false;
    }

    private static Point TileOf(AreaWorldState area, string id)
    {
        foreach (PlacedObjectState placed in area.Enumerate())
            if (string.Equals(placed.Id, id, StringComparison.Ordinal)) return new Point(placed.TileX, placed.TileY);
        return new Point(-1, -1);
    }

    private static PlacedObjectState? FindPlaced(IEnumerable<AreaWorldState> areas, string id)
    {
        foreach (AreaWorldState area in areas)
            foreach (PlacedObjectState placed in area.Enumerate())
                if (string.Equals(placed.Id, id, StringComparison.Ordinal)) return placed;
        return null;
    }

    private static IReadOnlyList<ItemStack?> ConvertSlots(List<SampleSlotSave> slots, int capacity)
    {
        if (slots is null || slots.Count != capacity) throw new InvalidDataException("Quantidade de slots inválida.");
        var result = new ItemStack?[capacity];
        for (int index = 0; index < capacity; index++)
        {
            SampleSlotSave slot = slots[index] ?? throw new InvalidDataException("Slot salvo nulo.");
            if (string.IsNullOrEmpty(slot.ItemId))
            {
                if (slot.Quantity != 0) throw new InvalidDataException("Slot vazio com quantidade.");
                result[index] = null;
            }
            else
            {
                result[index] = new ItemStack(slot.ItemId, slot.Quantity);
            }
        }
        return result;
    }

    private static List<SampleSlotSave> CaptureSlots(ItemContainer container)
    {
        var slots = new List<SampleSlotSave>(container.Capacity);
        for (int index = 0; index < container.Capacity; index++)
        {
            ItemStack? stack = container.Slots[index];
            slots.Add(new SampleSlotSave { ItemId = stack?.ItemId, Quantity = stack?.Quantity ?? 0 });
        }
        return slots;
    }

    private void ActivateArea(string areaId, Vector2 actorPosition)
    {
        AreaWorldState area = World.GetOrCreate(areaId);
        DynamicObstacleGrid collision = BuildCollision(areaId, area);
        Collision = collision;
        Actor.Position = actorPosition;
        if (TileCollision.IsBlocked(collision, Actor.Position, Actor.Size))
            throw new InvalidOperationException("A posição de entrada está bloqueada.");
        Keeper.Position = TileActorPosition(new Point(4, 3));
        if (TileCollision.IsBlocked(collision, Keeper.Position, Keeper.Size))
            throw new InvalidOperationException("A posição do guardião está bloqueada.");
        Targets = new TargetResolver(collision, area, Entities.Items, SampleRules.TileSize, SampleRules.InteractionRange);
        ValidateAreaNavigation(areaId, collision, actorPosition);
        FocusCamera();
    }

    private DynamicObstacleGrid BuildCollision(string areaId, AreaWorldState area)
    {
        var collision = new DynamicObstacleGrid(_maps[areaId]);
        foreach (PlacedObjectState placed in area.Enumerate())
        {
            if (placed.DefinitionId == SampleRules.ChestId)
                collision.AddObstacle(placed.TileX, placed.TileY);
        }
        return collision;
    }

    private void ValidateAreaNavigation(string areaId, ICollisionSource collision, Vector2 actorPosition)
    {
        var start = new Point((int)MathF.Floor(actorPosition.X / SampleRules.TileSize),
            (int)MathF.Floor((actorPosition.Y + SampleRules.ActorSize * 0.5f) / SampleRules.TileSize));
        Point destination = areaId == SampleRules.CourtyardArea ? new Point(14, 1) : new Point(1, 7);
        GridPathResult route = GridPathfinder.FindPath(collision, start, destination);
        if (route.Status is not (GridPathStatus.Found or GridPathStatus.AlreadyAtDestination))
            throw new InvalidDataException($"Área '{areaId}' sem rota navegável até o portal ({route.Status}).");
    }

    private void CompleteAreaTransition(AreaDestination destination)
    {
        _pendingDestination = null;
        ActiveAreaId = destination.AreaId;
        ActivateArea(destination.AreaId, TileActorPosition(EntryTile(destination.AreaId, destination.EntryPoint)));
        Fade.FadeIn();
    }

    private void AdvanceFixedStep(Vector2 direction)
    {
        if (direction == Vector2.Zero) return;
        float stepSeconds = SampleRules.FixedStepTicks / (float)TimeSpan.TicksPerSecond;
        Vector2 displacement = direction * (SampleRules.MoveSpeedPixelsPerSecond * stepSeconds);
        Actor.Position = TileCollision.Move(Collision, Actor.Position, Actor.Size, displacement);
    }

    private void HandleInteract()
    {
        TileTarget? target = Targets.GetDirectionalTarget(Actor, Facing);
        if (target is not TileTarget hit || !hit.HasInteractable) return;
        if (hit.Entity is not null && !ReferenceEquals(hit.Entity, Actor))
        {
            Dialogue.Open(["THE KEEPER OF LANTERNS NODS QUIETLY."]);
            return;
        }
        PlacedObjectState? placed = hit.PlacedObject;
        if (placed is null) return;
        switch (placed.DefinitionId)
        {
            case SampleRules.ChestId:
                HandleChest();
                break;
            case SampleRules.BeaconId:
                HandleBeacon(placed);
                break;
            case SampleRules.PortalId:
                _pendingDestination = _areaGraph.Resolve(ActiveAreaId, SampleRules.ArchPortal);
                Fade.Start();
                break;
        }
    }

    private void HandleChest()
    {
        int sourceIndex = -1;
        for (int index = 0; index < Chest.Capacity; index++)
            if (Chest.Slots[index] is not null) { sourceIndex = index; break; }
        if (sourceIndex < 0)
        {
            Dialogue.Open(["THE CHEST IS EMPTY."]);
            return;
        }

        ItemStack source = Chest.Slots[sourceIndex]!;
        int destinationIndex = -1;
        for (int index = 0; index < Inventory.Capacity; index++)
        {
            ItemStack? slot = Inventory.Slots[index];
            if (slot is null) { destinationIndex = index; break; }
            if (slot.HasSameKindAs(source) && slot.Quantity < Inventory.Policy.MaxStack(slot.ItemId)
                && Inventory.Policy.CanStack(slot, source))
            {
                destinationIndex = index;
                break;
            }
        }
        if (destinationIndex < 0)
        {
            Dialogue.Open(["YOUR PACK IS FULL."]);
            return;
        }

        ContainerTransaction transaction = ContainerTransaction.Begin();
        ContainerOperationResult transfer = transaction.Transfer(Chest, sourceIndex, Inventory, destinationIndex, 1);
        ContainerCommitResult commit = transfer.Succeeded ? transaction.Commit() : new ContainerCommitResult(transfer.Failure, 0);
        Dialogue.Open([commit.Succeeded
            ? "A SMOOTH PEBBLE DROPS INTO YOUR PACK."
            : "THE CHEST REFUSES TO OPEN."]);
    }

    private void HandleBeacon(PlacedObjectState placed)
    {
        if (_litObjects.Contains(placed.Id))
        {
            Dialogue.Open(["THE BEACON BURNS STEADILY."]);
            return;
        }

        ContainerTransaction transaction = ContainerTransaction.Begin();
        ContainerOperationResult added = transaction.Add(Inventory, new ItemStack(SampleRules.SparkId, 1));
        if (!added.Succeeded)
        {
            Dialogue.Open(["THE BEACON HUMS, BUT YOUR PACK IS FULL."]);
            return;
        }
        ContainerCommitResult commit = transaction.Commit();
        if (!commit.Succeeded)
        {
            Dialogue.Open(["THE BEACON FALLS SILENT."]);
            return;
        }
        _litObjects.Add(placed.Id);
        Dialogue.Open(["THE BEACON WAKES WITH A WARM HUM.", "A SMALL SPARK SETTLES INTO YOUR PACK."]);
    }

    private void HandlePulseDue(long dueTick)
    {
        long current = _scheduler.CurrentTimeTicks;
        Int128 next = dueTick;
        do
        {
            PulseCount++;
            AmbientPaletteIndex = _random.NextInt(0, 4);
            AmbientPhase = _random.NextSingle() * MathF.Tau;
            next += SampleRules.PulseIntervalTicks;
        }
        while (next <= current);
        if (next > long.MaxValue) throw new InvalidOperationException("O relógio excedeu o intervalo dos pulsos.");
        _scheduler.Schedule((long)next, _pulseCallback);
    }

    private void FocusCamera()
    {
        var internalSize = new Point(SampleRules.InternalWidth, SampleRules.InternalHeight);
        Vector2 visible = Camera.GetVisibleWorldSize(internalSize);
        Vector2 target = Actor.Position + Actor.Size * 0.5f - visible * 0.5f;
        Camera.Position = target;
        Camera.ClampToWorld(ActiveMap.PixelSize.ToVector2(), internalSize);
    }

    private Vector2 TileActorPosition(Point tile) => new(
        tile.X * SampleRules.TileSize + SampleRules.ActorInset,
        tile.Y * SampleRules.TileSize + SampleRules.ActorInset);

    private Point EntryTile(string areaId, string entryPoint) =>
        _entryTiles.TryGetValue((areaId, entryPoint), out Point tile)
            ? tile
            : throw new InvalidDataException($"Entrada '{entryPoint}' desconhecida na área '{areaId}'.");

    private static bool AnyActionHeld(ActionInput<SampleAction> input)
    {
        for (int index = 0; index < AllActions.Length; index++)
            if (input.IsHeld(AllActions[index])) return true;
        return false;
    }

    private static bool IsKnownDefinition(string definitionId) =>
        definitionId is SampleRules.ChestId or SampleRules.BeaconId or SampleRules.PortalId;

    private static TileMap LoadMap(string contentRoot, string areaId)
    {
        string path = Path.Combine(contentRoot, "Maps", areaId + ".json");
        return TiledMapReader.Load(path);
    }

    private static AreaGraph BuildAreaGraph()
    {
        var graph = new AreaGraph();
        graph.Register(new AreaNode(SampleRules.CourtyardArea, "start", "arch"));
        graph.Register(new AreaNode(SampleRules.TerraceArea, "south", "arch"));
        graph.Connect(SampleRules.CourtyardArea, new AreaLink(SampleRules.ArchPortal, SampleRules.TerraceArea, "south"));
        graph.Connect(SampleRules.TerraceArea, new AreaLink(SampleRules.ArchPortal, SampleRules.CourtyardArea, "start"));
        graph.ValidateReachable(SampleRules.CourtyardArea, "start");
        return graph;
    }
}
