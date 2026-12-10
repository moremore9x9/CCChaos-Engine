using System.Text.Json.Serialization;
using CCChaos.Engine.Collision;
using CCChaos.Engine.Entities;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

internal readonly record struct NpcPointState(int X, int Y)
{
    public static NpcPointState From(Point point) => new(point.X, point.Y);
    public Point ToPoint() => new(X, Y);
}

internal sealed record NpcTravelRouteRuntimeState(
    string TransitionName,
    string TargetAreaId,
    string TargetSpawn,
    NpcPointState PortalTile,
    float SpawnX,
    float SpawnY);

internal sealed record NpcRuntimeState(
    int Version,
    string NpcId,
    string AreaId,
    NpcPointState Facing,
    long ResponseRemainingTicks,
    NpcPatrolRuntimeState Navigation,
    NpcScheduleRuntimeState? Schedule,
    NpcTravelRouteRuntimeState? TravelRoute,
    NpcPointState? TravelTarget,
    NpcPointState? PendingDestination,
    NpcPointState? DestinationFacing,
    bool DestinationFacingApplied);

/// <summary>
/// Ator lógico de NPC pertencente ao processo, independente da cena ativa. A posição, a área
/// corrente e o cursor de agenda sobrevivem a transições; a navegação é transitória e recebe
/// a colisão da cena em que o ator está projetado.
/// </summary>
internal sealed class DemoNpc
{
    private readonly MapAssets.Definition _homeArea;
    private readonly MapAssets.NpcDefinition _definition;
    private readonly NpcPatrolNavigator _navigation;
    private readonly NpcScheduleRunner? _schedule;
    private readonly Point _tileSize;
    private readonly float _interactionRange;
    private readonly TimeSpan _responseDuration;
    private TimeSpan _responseRemaining;
    private int _interactionCount;
    private string _areaId;
    private NpcTravelRoute? _travelRoute;
    private Point? _travelTarget;
    private Point? _pendingDestination;
    private Point? _destinationFacing;
    private bool _destinationFacingApplied;

    public DemoCharacter Character { get; }
    public bool ResponseVisible => Character.Entity.IsActive && _responseRemaining > TimeSpan.Zero;
    public string ResponseText => _definition.ResponseText;
    public string DialogueId => _definition.DialogueId;
    public string Id => _definition.Id;
    public string CurrentAreaId => _areaId;
    public MapAssets.Definition HomeArea => _homeArea;
    public MapAssets.NpcDefinition Definition => _definition;
    public NpcScheduleRunner? Schedule => _schedule;
    public CCChaos.Engine.Navigation.GridPathStatus? NavigationStatus => _navigation.LastPathStatus;
    public int NavigationPlans => _navigation.PlanCount;
    public Vector2 Position => Character.Entity.Position;
    public Point CurrentTile => ToTile(Character.Entity.Position);

    public DemoNpc(MapAssets.Definition homeArea, MapAssets.NpcDefinition definition, PlayerAssets assets,
        float interactionRange, TimeSpan responseDuration, ICollisionSource collision,
        NpcScheduleRunner? schedule)
    {
        ArgumentNullException.ThrowIfNull(homeArea);
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(collision);
        _homeArea = homeArea;
        _definition = definition;
        _schedule = schedule;
        _tileSize = homeArea.Map.TileSize;
        _areaId = homeArea.Id;
        _interactionRange = interactionRange;
        _responseDuration = responseDuration;
        Character = new DemoCharacter(definition.Id, definition.Position, assets, Color.LightSkyBlue);
        _navigation = new NpcPatrolNavigator(collision, definition.Position, Character.Entity.Size,
            definition.PatrolDistance);
        SetTarget(false);
    }

    /// <summary>
    /// Atualiza somente quando a entidade está registrada na cena ativa. A agenda pode definir
    /// um destino intra-área ou uma rota até o portal; a navegação continua sendo a BFS existente.
    /// </summary>
    public void Update(TimeSpan elapsed, DemoCharacter player)
    {
        if (elapsed < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(elapsed));
        if (!Character.Entity.IsActive) return;
        _responseRemaining = elapsed >= _responseRemaining ? TimeSpan.Zero : _responseRemaining - elapsed;
        if (ResponseVisible || InteractionQuery.IsWithinRange(player.Entity, Character.Entity, _interactionRange))
        {
            Vector2 towardPlayer = player.Entity.Position - Character.Entity.Position;
            Vector2 facing = MathF.Abs(towardPlayer.X) > MathF.Abs(towardPlayer.Y)
                ? new Vector2(towardPlayer.X, 0) : new Vector2(0, towardPlayer.Y);
            Character.UpdateAnimation(facing, moving: false, elapsed);
            return;
        }

        NpcPatrolAdvance advance = _navigation.Advance(Character.Entity.Position,
            _definition.PatrolSpeed * (float)elapsed.TotalSeconds);
        Character.Entity.Position = advance.Position;
        Vector2 navigationFacing = advance.Facing == Point.Zero ? Vector2.Zero : new Vector2(advance.Facing.X, advance.Facing.Y);
        Character.UpdateAnimation(navigationFacing, advance.Movement != Vector2.Zero, elapsed);
        CompleteTravelIfArrived();
        // A chegada ao portal apenas troca a área; a orientação autorada pertence ao destino
        // final e só é aplicada quando não há mais deslocamento pendente.
        if (_travelRoute is null && _pendingDestination is null && _navigation.HasArrived)
            ApplyDestinationFacing();
    }

    /// <summary>Liga o ator à colisão da cena em que ele está projetado.</summary>
    public void Activate(ICollisionSource collision)
    {
        _navigation.Rebind(collision);
        if (_pendingDestination is not Point pending) return;
        _pendingDestination = null;
        _navigation.GoTo(pending);
    }

    /// <summary>
    /// Remove a projeção sem destruir o ator. Uma viagem pendente termina no destino lógico,
    /// evitando que o NPC reapareça no portal de origem ao reabrir a cena.
    /// </summary>
    public void Deactivate()
    {
        if (_travelRoute is NpcTravelRoute route)
        {
            // A saída da cena de origem conclui a travessia no tile de entrada do destino; a
            // continuação até o alvo ocorre quando o ator for projetado naquela área.
            _areaId = route.TargetAreaId;
            Point target = _travelTarget ?? ToTile(route.SpawnPosition);
            Point spawn = ToTile(route.SpawnPosition);
            Character.Entity.Position = route.SpawnPosition;
            _travelRoute = null;
            _travelTarget = null;
            _pendingDestination = target;
            _navigation.HoldAt(spawn);
            return;
        }

        _navigation.Invalidate();
    }

    /// <summary>
    /// Aplica a última partida vencida. Um update grande pode atravessar vários horários; o
    /// compromisso mais recente define o estado físico, sem repetir caminhos intermediários.
    /// </summary>
    public void ApplyScheduleEntry(NpcScheduleEntry entry, bool active, string activeAreaId,
        IReadOnlyDictionary<string, MapAssets.Definition> areas)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(areas);
        if (!areas.TryGetValue(_areaId, out MapAssets.Definition? currentArea))
            throw new InvalidOperationException($"Área corrente do NPC '{Id}' não registrada: '{_areaId}'.");
        SetDestinationFacing(entry.Facing);

        if (active)
        {
            if (string.Equals(entry.AreaId, _areaId, StringComparison.Ordinal))
            {
                _travelRoute = null;
                _travelTarget = null;
                _pendingDestination = null;
                _navigation.GoTo(entry.Tile);
                return;
            }

            if (!NpcTravelPlanner.TryFindRoute(currentArea, entry.AreaId, CurrentTile, areas,
                    out NpcTravelRoute route))
            {
                throw new InvalidOperationException(
                    $"NPC '{Id}': agenda exige viagem de '{_areaId}' para '{entry.AreaId}', mas não há portal alcançável.");
            }
            _travelRoute = route;
            _travelTarget = entry.Tile;
            _pendingDestination = null;
            _navigation.GoTo(route.PortalTile);
            return;
        }

        if (string.Equals(entry.AreaId, _areaId, StringComparison.Ordinal))
        {
            Teleport(entry.AreaId, entry.Tile);
            ApplyDestinationFacing();
            return;
        }

        if (!NpcTravelPlanner.TryFindRoute(currentArea, entry.AreaId, CurrentTile, areas,
                out NpcTravelRoute travel))
        {
            throw new InvalidOperationException(
                $"NPC '{Id}': agenda exige viagem de '{_areaId}' para '{entry.AreaId}', mas não há portal alcançável.");
        }

        if (string.Equals(entry.AreaId, activeAreaId, StringComparison.Ordinal))
        {
            // A chegada acontece fora da tela; ao entrar na cena ativa, o ator continua do spawn
            // do portal até o alvo usando a navegação normal.
            _areaId = entry.AreaId;
            Character.Entity.Position = travel.SpawnPosition;
            _travelRoute = null;
            _travelTarget = null;
            _pendingDestination = entry.Tile;
            _navigation.ClearDestination();
        }
        else
        {
            Teleport(entry.AreaId, entry.Tile);
            ApplyDestinationFacing();
        }
    }

    /// <summary>
    /// Posiciona o cursor de agenda no instante salvo sem repetir partidas passadas. Se o save
    /// foi gravado no meio de uma travessia, reconcilia a área lógica com o compromisso corrente;
    /// fora isso, a posição restaurada continua sendo a autoridade até a próxima partida.
    /// </summary>
    public void SyncSchedule(long worldTicks, string savedAreaId,
        IReadOnlyDictionary<string, MapAssets.Definition> areas, bool hasSavedState)
    {
        if (_schedule is null) return;
        NpcScheduleEntry? current = _schedule.Initialize(worldTicks);
        ArgumentNullException.ThrowIfNull(areas);
        if (!hasSavedState || current is not NpcScheduleEntry entry) return;
        if (string.Equals(entry.AreaId, _areaId, StringComparison.Ordinal)) return;
        ApplyScheduleEntry(entry, Character.Entity.IsActive, savedAreaId, areas);
    }

    /// <summary>Reinicia a agenda no começo do dia e posiciona o ator na primeira presença.</summary>
    public void ResetForNewDay(long worldTicks)
    {
        _interactionCount = 0;
        _responseRemaining = TimeSpan.Zero;
        _travelRoute = null;
        _travelTarget = null;
        _pendingDestination = null;
        _destinationFacing = null;
        _destinationFacingApplied = true;
        _navigation.Reset();
        SetTarget(false);

        if (_schedule is null)
        {
            // Sem agenda autorada, a presença inicial e a patrulha legada continuam valendo.
            // Reset (sem HoldAt) deixa o navegador planejar a próxima perna normalmente.
            _areaId = _homeArea.Id;
            Character.Entity.Position = _definition.Position;
            Character.Face(new Point(0, 1));
            return;
        }

        IReadOnlyList<NpcScheduleEntry> due = _schedule.Restart(worldTicks);
        if (due.Count == 0) return;
        NpcScheduleEntry first = due[due.Count - 1];
        SetDestinationFacing(first.Facing);
        Teleport(first.AreaId, first.Tile);
        ApplyDestinationFacing();
    }

    /// <summary>Descarta a rota após uma mudança P/X; a próxima atualização replaneja sob demanda.</summary>
    public void InvalidateNavigation() => _navigation.Invalidate();

    // A cena decide a elegibilidade; não existe event bus ou dependência do NPC na fonte de input.
    public void Interact()
    {
        if (!Character.Entity.IsActive) throw new InvalidOperationException("NPC inativo não pode interagir.");
        // O contador persistido satura: um valor válido no limite não deve impedir uma nova conversa.
        if (_interactionCount < int.MaxValue) _interactionCount++;
        _responseRemaining = _responseDuration;
    }

    public void SetTarget(bool selected) => Character.OutlineColor = ResponseVisible ? Color.Gold
        : selected ? Color.Yellow : Color.CornflowerBlue;

    /// <summary>Captura a área somente quando ela difere da área ativa do save (compatibilidade).</summary>
    public State CaptureState(string savedAreaId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(savedAreaId);
        return new State(Character.Entity.CaptureState(), _interactionCount)
        {
            AreaId = string.Equals(_areaId, savedAreaId, StringComparison.Ordinal) ? null : _areaId,
        };
    }

    public NpcRuntimeState CaptureRuntimeState() => new(1, Id, _areaId,
        NpcPointState.From(Character.FacingDirection), _responseRemaining.Ticks, _navigation.CaptureRuntimeState(),
        _schedule?.CaptureRuntimeState(), _travelRoute is NpcTravelRoute route
            ? new NpcTravelRouteRuntimeState(route.Transition.Region.Name, route.TargetAreaId,
                route.Transition.TargetSpawn, NpcPointState.From(route.PortalTile), route.SpawnPosition.X, route.SpawnPosition.Y)
            : null,
        _travelTarget is Point travelTarget ? NpcPointState.From(travelTarget) : null,
        _pendingDestination is Point pending ? NpcPointState.From(pending) : null,
        _destinationFacing is Point facing ? NpcPointState.From(facing) : null,
        _destinationFacingApplied);

    public void RestoreRuntimeState(NpcRuntimeState state,
        IReadOnlyDictionary<string, MapAssets.Definition> areas)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(areas);
        if (state.Version != 1 || state.NpcId != Id || state.AreaId != _areaId
            || state.ResponseRemainingTicks < 0 || state.ResponseRemainingTicks > _responseDuration.Ticks
            || !IsFacing(state.Facing.ToPoint())
            || (state.DestinationFacing is NpcPointState facing && !IsFacing(facing.ToPoint()))
            || (_schedule is null) != (state.Schedule is null)
            || (state.TravelRoute is not null) != (state.TravelTarget is not null))
            throw new InvalidDataException($"Snapshot de runtime do NPC '{Id}' inválido.");

        NpcTravelRoute? route = null;
        if (state.TravelRoute is NpcTravelRouteRuntimeState travel)
        {
            if (!float.IsFinite(travel.SpawnX) || !float.IsFinite(travel.SpawnY)
                || !areas.TryGetValue(travel.TargetAreaId, out MapAssets.Definition? targetArea)
                || !targetArea.Spawns.TryGetValue(travel.TargetSpawn, out Vector2 spawn)
                || spawn != new Vector2(travel.SpawnX, travel.SpawnY)
                || !areas.TryGetValue(_areaId, out MapAssets.Definition? sourceArea))
                throw new InvalidDataException($"Rota transitória inválida para o NPC '{Id}'.");

            bool found = false;
            foreach (MapAssets.Transition transition in sourceArea.Transitions)
            {
                if (transition.Region.Name != travel.TransitionName
                    || transition.TargetMap != travel.TargetAreaId
                    || transition.TargetSpawn != travel.TargetSpawn) continue;
                route = new NpcTravelRoute(transition, travel.PortalTile.ToPoint(), spawn);
                found = true;
                break;
            }
            if (!found) throw new InvalidDataException($"Portal da rota do NPC '{Id}' não existe mais.");
        }

        _navigation.RestoreRuntimeState(state.Navigation);
        if (_schedule is not null) _schedule.RestoreRuntimeState(state.Schedule!);
        Character.Face(state.Facing.ToPoint());
        _responseRemaining = TimeSpan.FromTicks(state.ResponseRemainingTicks);
        _travelRoute = route;
        _travelTarget = state.TravelTarget?.ToPoint();
        _pendingDestination = state.PendingDestination?.ToPoint();
        _destinationFacing = state.DestinationFacing?.ToPoint();
        _destinationFacingApplied = state.DestinationFacingApplied;
        SetTarget(false);
    }

    public void RestoreState(State state, string savedAreaId,
        IReadOnlyDictionary<string, MapAssets.Definition> areas)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(state.Entity);
        ArgumentNullException.ThrowIfNull(areas);
        if (state.InteractionCount < 0) throw new ArgumentOutOfRangeException(nameof(state));
        if (state.Entity.Id != Character.Entity.Id) throw new ArgumentException("Estado de outro NPC.", nameof(state));
        string areaId = state.AreaId ?? savedAreaId;
        ArgumentException.ThrowIfNullOrWhiteSpace(areaId);
        if (!areas.TryGetValue(areaId, out MapAssets.Definition? area))
            throw new InvalidDataException($"Área do NPC salvo não existe: '{areaId}'.");
        if (TileCollision.IsBlocked(area.Map, new Vector2(state.Entity.X, state.Entity.Y), Character.Entity.Size))
            throw new ArgumentException("Posição restaurada do NPC está obstruída.", nameof(state));

        _areaId = areaId;
        Character.RestoreState(state.Entity);
        _interactionCount = state.InteractionCount;
        // Temporizador, orientação, rota e progresso da animação são transitórios, sem recursos no snapshot.
        _responseRemaining = TimeSpan.Zero;
        _travelRoute = null;
        _travelTarget = null;
        _pendingDestination = null;
        _destinationFacing = null;
        _destinationFacingApplied = true;
        _navigation.Reset();
        if (_schedule is not null) _navigation.HoldAt(CurrentTile);
        SetTarget(false);
    }

    /// <summary>Presença padrão de um save legado que não continha o ator inativo.</summary>
    public void ResetToAuthoredPosition()
    {
        _areaId = _homeArea.Id;
        Character.Entity.Position = _definition.Position;
        _interactionCount = 0;
        _responseRemaining = TimeSpan.Zero;
        _travelRoute = null;
        _travelTarget = null;
        _pendingDestination = null;
        _destinationFacing = null;
        _destinationFacingApplied = true;
        _navigation.Reset();
        if (_schedule is not null)
        {
            _navigation.HoldAt(ToTile(_definition.Position));
        }
        Character.Face(new Point(0, 1));
        SetTarget(false);
    }

    private void CompleteTravelIfArrived()
    {
        if (_travelRoute is not NpcTravelRoute route || !_navigation.HasArrived) return;
        _areaId = route.TargetAreaId;
        Point target = _travelTarget ?? ToTile(route.SpawnPosition);
        Character.Entity.Position = route.SpawnPosition;
        _travelRoute = null;
        _travelTarget = null;
        _pendingDestination = target;
        _navigation.HoldAt(ToTile(route.SpawnPosition));
    }

    private void Teleport(string areaId, Point tile)
    {
        _areaId = areaId;
        Character.Entity.Position = ToPixels(tile);
        _travelRoute = null;
        _travelTarget = null;
        _pendingDestination = null;
        _navigation.HoldAt(tile);
    }

    private void SetDestinationFacing(Point facing)
    {
        _destinationFacing = facing;
        _destinationFacingApplied = false;
    }

    private void ApplyDestinationFacing()
    {
        if (_destinationFacing is not Point facing || _destinationFacingApplied) return;
        Character.Face(facing);
        _destinationFacingApplied = true;
    }

    private Vector2 ToPixels(Point tile) => new(tile.X * (float)_tileSize.X, tile.Y * (float)_tileSize.Y);

    private Point ToTile(Vector2 position) => new(
        (int)MathF.Floor(position.X / _tileSize.X),
        (int)MathF.Floor(position.Y / _tileSize.Y));

    private static bool IsFacing(Point direction) => direction is { X: 0, Y: -1 or 1 }
        or { X: -1 or 1, Y: 0 };

    internal sealed record State(EntityState Entity, int InteractionCount)
    {
        /// <summary>Nulo quando o ator está na área ativa do save; preserva o formato anterior.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? AreaId { get; init; }
    }
}
