namespace CCChaos.Game;

/// <summary>
/// Fonte lógica única dos NPCs do processo. A cena ativa apenas projeta os atores cuja área
/// corrente coincide com o mapa; trocar de cena não cria, duplica nem descarta o ator.
/// </summary>
internal sealed class NpcRoster
{
    private readonly DemoNpc[] _actors;
    private readonly Dictionary<string, MapAssets.Definition> _areas;

    public IReadOnlyList<DemoNpc> Actors => _actors;
    internal IReadOnlyDictionary<string, MapAssets.Definition> Areas => _areas;

    public NpcRoster(IReadOnlyList<MapAssets.Definition> maps, NpcScheduleCatalog schedules, PlayerAssets assets,
        float interactionRange, TimeSpan responseDuration, long? resetWorldTicks = null)
    {
        ArgumentNullException.ThrowIfNull(maps);
        ArgumentNullException.ThrowIfNull(schedules);
        ArgumentNullException.ThrowIfNull(assets);

        var areas = new Dictionary<string, MapAssets.Definition>(StringComparer.Ordinal);
        var actors = new List<DemoNpc>();
        foreach (MapAssets.Definition map in maps)
        {
            ArgumentNullException.ThrowIfNull(map);
            if (!areas.TryAdd(map.Id, map))
                throw new InvalidDataException($"Área de NPC repetida: '{map.Id}'.");
            foreach (MapAssets.NpcDefinition definition in map.Npcs)
            {
                // Agenda é opcional: um NPC sem definição preserva a patrulha legada e continua
                // no roster lógico para manter identidade e posição independentes da cena.
                NpcScheduleRunner? runner = schedules.TryGet(definition.Id, out _)
                    ? new NpcScheduleRunner(definition.Id, schedules)
                    : null;
                actors.Add(new DemoNpc(map, definition, assets, interactionRange, responseDuration,
                    map.Map, runner));
            }
        }

        _areas = areas;
        _actors = actors.ToArray();
        if (!resetWorldTicks.HasValue) return;
        foreach (DemoNpc actor in _actors) actor.ResetForNewDay(resetWorldTicks.Value);
    }

    /// <summary>
    /// Aplica todas as partidas atravessadas, na ordem da agenda. Assim um update grande não
    /// perde eventos; quando várias mudanças vencem juntas, o último compromisso define o
    /// estado físico final sem manter rotas intermediárias obsoletas.
    /// </summary>
    public void Advance(long worldTicks, string activeAreaId)
    {
        if (worldTicks < 0) throw new ArgumentOutOfRangeException(nameof(worldTicks));
        ArgumentNullException.ThrowIfNull(activeAreaId);
        foreach (DemoNpc actor in _actors)
        {
            if (actor.Schedule is not NpcScheduleRunner schedule) continue;
            IReadOnlyList<NpcScheduleEntry> due = schedule.Advance(worldTicks);
            for (int index = 0; index < due.Count; index++)
                actor.ApplyScheduleEntry(due[index], actor.Character.Entity.IsActive, activeAreaId, _areas);
        }
    }

    public DemoNpc.State[] CaptureStates(string savedAreaId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(savedAreaId);
        var states = new DemoNpc.State[_actors.Length];
        for (int index = 0; index < _actors.Length; index++)
            states[index] = _actors[index].CaptureState(savedAreaId);
        return states;
    }

    public NpcRuntimeState[] CaptureRuntimeStates()
    {
        var states = new NpcRuntimeState[_actors.Length];
        for (int index = 0; index < _actors.Length; index++)
            states[index] = _actors[index].CaptureRuntimeState();
        return states;
    }

    public void RestoreRuntimeStates(NpcRuntimeState[] states)
    {
        ArgumentNullException.ThrowIfNull(states);
        if (states.Length != _actors.Length)
            throw new InvalidDataException("O snapshot de runtime não contém o roster completo de NPCs.");
        var byId = new Dictionary<string, NpcRuntimeState>(StringComparer.Ordinal);
        foreach (NpcRuntimeState state in states)
        {
            if (state is null || !byId.TryAdd(state.NpcId, state))
                throw new InvalidDataException("O snapshot de runtime contém NPC nulo ou duplicado.");
        }
        foreach (DemoNpc actor in _actors)
        {
            if (!byId.TryGetValue(actor.Id, out NpcRuntimeState? state))
                throw new InvalidDataException($"Snapshot de runtime não contém o NPC '{actor.Id}'.");
            actor.RestoreRuntimeState(state, _areas);
        }
    }

    /// <summary>
    /// Restaura os atores do save. Estados ausentes (saves anteriores ao roster) voltam à
    /// posição autorada e são reconciliados com a agenda do dia; estados presentes preservam
    /// a área gravada, inclusive quando ela não é a área ativa.
    /// </summary>
    public void RestoreStates(DemoNpc.State[] states, string savedAreaId, long worldTicks)
    {
        ArgumentNullException.ThrowIfNull(states);
        ArgumentException.ThrowIfNullOrWhiteSpace(savedAreaId);
        var byId = new Dictionary<string, DemoNpc.State>(StringComparer.Ordinal);
        foreach (DemoNpc.State state in states)
        {
            ArgumentNullException.ThrowIfNull(state);
            ArgumentNullException.ThrowIfNull(state.Entity);
            if (!byId.TryAdd(state.Entity.Id, state))
                throw new InvalidDataException($"Estado de NPC repetido no save: '{state.Entity.Id}'.");
        }

        var knownIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (DemoNpc actor in _actors) knownIds.Add(actor.Id);
        foreach (string id in byId.Keys)
        {
            if (!knownIds.Contains(id))
                throw new InvalidDataException($"Estado de NPC desconhecido no save: '{id}'.");
        }

        foreach (DemoNpc actor in _actors)
        {
            if (byId.TryGetValue(actor.Id, out DemoNpc.State? state))
            {
                actor.RestoreState(state, savedAreaId, _areas);
                actor.SyncSchedule(worldTicks, savedAreaId, _areas, hasSavedState: true);
            }
            else
            {
                actor.ResetToAuthoredPosition();
                actor.SyncSchedule(worldTicks, savedAreaId, _areas, hasSavedState: false);
            }
        }
    }
}
