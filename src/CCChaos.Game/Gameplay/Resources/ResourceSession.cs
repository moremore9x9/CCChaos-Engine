namespace CCChaos.Game.Resources;

/// <summary>Resultado puro de um acerto; não concede item nem altera a apresentação.</summary>
internal enum ResourceHitResult
{
    Unchanged,
    WrongTool,
    Damaged,
    BecameStump,
    Removed,
    InventoryFull,
}

/// <summary>Resultado de um acerto com a recompensa eventualmente concedida.</summary>
internal readonly record struct ResourceHitOutcome(ResourceHitResult Result, ResourceRewardDefinition? Reward);

/// <summary>Estado persistido de uma instância; a ausência no save significa o estado autoral inicial.</summary>
internal sealed record ResourceInstanceSaveData
{
    public required string AreaId { get; init; }
    public required string InstanceId { get; init; }
    public required string Stage { get; init; }
    public required int RemainingHits { get; init; }
}

/// <summary>Estado persistido apenas dos recursos que deixaram o estado autoral inicial.</summary>
internal sealed record ResourceSaveData
{
    public required ResourceInstanceSaveData[] Instances { get; init; }
}

/// <summary>Estado mutável de uma instância. A definição e o tipo permanecem imutáveis no catálogo.</summary>
internal sealed class ResourceState
{
    public ResourceInstanceDefinition Instance { get; }
    public ResourceTypeDefinition Type { get; }
    public ResourceStage Stage { get; private set; }
    public int RemainingHits { get; private set; }

    internal ResourceState(ResourceInstanceDefinition instance, ResourceTypeDefinition type)
    {
        Instance = instance;
        Type = type;
        Stage = ResourceStage.Intact;
        RemainingHits = type.IntactHits;
    }

    public bool Blocks => Stage != ResourceStage.Removed;

    /// <summary>
    /// Primeira linha visível da composição de profundidade: zero inteiro, a linha do toco no
    /// estágio stump e nenhuma no removido. A cena usa o valor para montar a faixa estática.
    /// </summary>
    public int? VisibleMinimumRow => Stage switch
    {
        ResourceStage.Removed => null,
        ResourceStage.Stump => Instance.Visual.StumpMinimumRow,
        _ => 0,
    };

    /// <summary>Recompensa da próxima transição concluída; golpes intermediários não a recebem.</summary>
    public ResourceRewardDefinition? NextReward => Stage switch
    {
        ResourceStage.Intact => Type.IntactReward,
        ResourceStage.Stump => Type.StumpReward,
        _ => null,
    };

    /// <summary>Restaura um estado já validado pelo snapshot; não é usado durante gameplay.</summary>
    internal void RestoreState(ResourceStage stage, int remainingHits)
    {
        Stage = stage;
        RemainingHits = remainingHits;
    }

    internal ResourceHitResult ApplyHit()
    {
        if (Stage == ResourceStage.Removed) return ResourceHitResult.Unchanged;

        RemainingHits--;
        if (RemainingHits > 0) return ResourceHitResult.Damaged;

        if (Stage == ResourceStage.Intact && Type.HasStump)
        {
            Stage = ResourceStage.Stump;
            RemainingHits = Type.StumpHits;
            return ResourceHitResult.BecameStump;
        }

        Stage = ResourceStage.Removed;
        RemainingHits = 0;
        return ResourceHitResult.Removed;
    }
}

/// <summary>
/// Sessão Game-owned acima da cena: o estado sobrevive a transições de área durante a sessão e
/// pode ser capturado/restaurado pelo save principal sem depender de cena ou apresentação.
/// </summary>
internal sealed class ResourceSession
{
    public const string IntactStage = "intact";
    public const string StumpStage = "stump";
    public const string RemovedStage = "removed";

    private readonly ResourceState[] _statesByCatalogIndex;
    private readonly Dictionary<string, ResourceState> _statesById;

    public ResourceCatalog Catalog { get; }
    public int Version { get; private set; }
    public IReadOnlyList<ResourceState> States { get; }

    private ResourceSession(ResourceCatalog catalog, ResourceState[] states)
    {
        Catalog = catalog;
        _statesByCatalogIndex = states;
        States = Array.AsReadOnly(states);
        _statesById = new Dictionary<string, ResourceState>(StringComparer.Ordinal);
        foreach (ResourceState state in states) _statesById.Add(state.Instance.Id, state);
    }

    public static ResourceSession CreateStarting(ResourceCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        var states = new ResourceState[catalog.Instances.Count];
        for (int index = 0; index < states.Length; index++)
        {
            ResourceInstanceDefinition instance = catalog.Instances[index];
            states[index] = new ResourceState(instance, catalog.GetType(instance.TypeId));
        }
        return new ResourceSession(catalog, states);
    }

    public ResourceState Get(string id) => _statesById.TryGetValue(id, out ResourceState? state)
        ? state
        : throw new InvalidDataException($"Recurso não definido: '{id}'.");

    public bool TryGet(string id, out ResourceState? state) => _statesById.TryGetValue(id, out state);

    /// <summary>
    /// Aplica um acerto somente com a ferramenta autorada para o tipo. Ferramenta errada e
    /// recurso removido não alteram o estado nem a versão usada pela colisão. Antes de concluir
    /// uma transição, <paramref name="canAcceptReward"/> valida a recompensa inteira; se ela não
    /// couber, nada é mutado e o resultado é <see cref="ResourceHitResult.InventoryFull"/>.
    /// O chamador concede a recompensa devolvida somente após um resultado de transição.
    /// </summary>
    public ResourceHitOutcome ApplyHit(string id, string? selectedItemId,
        Func<ResourceRewardDefinition, bool>? canAcceptReward = null)
    {
        ResourceState state = Get(id);
        if (state.Stage == ResourceStage.Removed) return new(ResourceHitResult.Unchanged, null);
        if (!string.Equals(selectedItemId, state.Type.ToolItemId, StringComparison.Ordinal))
            return new(ResourceHitResult.WrongTool, null);

        bool completesTransition = state.RemainingHits == 1;
        ResourceRewardDefinition? reward = completesTransition ? state.NextReward : null;
        if (completesTransition && reward is not null && canAcceptReward is not null
            && !canAcceptReward(reward))
        {
            return new(ResourceHitResult.InventoryFull, null);
        }

        ResourceHitResult result = state.ApplyHit();
        if (result == ResourceHitResult.Unchanged) return new(result, null);
        Version++;
        return new(result, completesTransition ? reward : null);
    }

    /// <summary>Captura somente os recursos que não estão no estado autoral inicial.</summary>
    public ResourceSaveData CaptureState()
    {
        var changed = new List<ResourceInstanceSaveData>();
        foreach (ResourceState state in _statesByCatalogIndex)
        {
            bool initial = state.Stage == ResourceStage.Intact
                && state.RemainingHits == state.Type.IntactHits;
            if (initial) continue;
            changed.Add(new ResourceInstanceSaveData
            {
                AreaId = state.Instance.AreaId,
                InstanceId = state.Instance.Id,
                Stage = ToSaveStage(state.Stage),
                RemainingHits = state.RemainingHits,
            });
        }

        return new ResourceSaveData { Instances = changed.ToArray() };
    }

    /// <summary>
    /// Valida o DTO completo antes de construir uma sessão substituta. Um save legado sem
    /// recursos restaura todas as instâncias intactas; IDs e área precisam coincidir com o catálogo.
    /// </summary>
    public static ResourceSession Restore(ResourceCatalog catalog, ResourceSaveData? data)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ResourceSession session = CreateStarting(catalog);
        if (data is null) return session;
        if (data.Instances is null)
            throw new InvalidDataException("O save de recursos não declarou a coleção de instâncias.");
        if (data.Instances.Length > catalog.Instances.Count)
            throw new InvalidDataException(
                $"O save de recursos excede as {catalog.Instances.Count} instâncias do catálogo.");

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (ResourceInstanceSaveData entry in data.Instances)
        {
            if (entry is null) throw new InvalidDataException("O save de recursos contém uma instância nula.");
            ArgumentException.ThrowIfNullOrWhiteSpace(entry.AreaId);
            ArgumentException.ThrowIfNullOrWhiteSpace(entry.InstanceId);
            if (!seen.Add(entry.InstanceId))
                throw new InvalidDataException($"Instância repetida no save de recursos: '{entry.InstanceId}'.");
            if (!catalog.TryGetInstance(entry.InstanceId, out ResourceInstanceDefinition? instance)
                || instance is null)
            {
                throw new InvalidDataException(
                    $"O save de recursos referencia a instância desconhecida '{entry.InstanceId}'.");
            }
            if (!string.Equals(instance.AreaId, entry.AreaId, StringComparison.Ordinal))
                throw new InvalidDataException(
                    $"A instância '{entry.InstanceId}' pertence à área '{instance.AreaId}', não a '{entry.AreaId}'.");

            ResourceState state = session.Get(entry.InstanceId);
            ResourceStage stage = ParseSaveStage(entry.Stage, entry.InstanceId);
            ValidateSavedHits(state.Type, stage, entry.RemainingHits, entry.InstanceId);
            state.RestoreState(stage, entry.RemainingHits);
        }

        return session;
    }

    /// <summary>Consulta a colisão do estado restaurado, usada pela validação do save.</summary>
    public bool BlocksCell(string areaId, int tileX, int tileY)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(areaId);
        foreach (ResourceState state in _statesByCatalogIndex)
        {
            if (!state.Blocks
                || !string.Equals(state.Instance.AreaId, areaId, StringComparison.Ordinal)
                || !state.Instance.Blocks(tileX, tileY)) continue;
            return true;
        }

        return false;
    }

    private static string ToSaveStage(ResourceStage stage) => stage switch
    {
        ResourceStage.Intact => IntactStage,
        ResourceStage.Stump => StumpStage,
        ResourceStage.Removed => RemovedStage,
        _ => throw new InvalidOperationException($"Estágio de recurso desconhecido: {stage}."),
    };

    private static ResourceStage ParseSaveStage(string stage, string instanceId) => stage switch
    {
        IntactStage => ResourceStage.Intact,
        StumpStage => ResourceStage.Stump,
        RemovedStage => ResourceStage.Removed,
        _ => throw new InvalidDataException(
            $"O recurso '{instanceId}' tem estágio salvo desconhecido: '{stage}'."),
    };

    private static void ValidateSavedHits(ResourceTypeDefinition type, ResourceStage stage, int remainingHits,
        string instanceId)
    {
        switch (stage)
        {
            case ResourceStage.Intact:
                if (remainingHits is < 1 || remainingHits > type.IntactHits)
                    throw new InvalidDataException(
                        $"O recurso '{instanceId}' tem {remainingHits} acertos intactos fora de 1..{type.IntactHits}.");
                break;
            case ResourceStage.Stump:
                if (!type.HasStump)
                    throw new InvalidDataException(
                        $"O recurso '{instanceId}' não possui toco, mas foi salvo nesse estágio.");
                if (remainingHits is < 1 || remainingHits > type.StumpHits)
                    throw new InvalidDataException(
                        $"O recurso '{instanceId}' tem {remainingHits} acertos de toco fora de 1..{type.StumpHits}.");
                break;
            case ResourceStage.Removed:
                if (remainingHits != 0)
                    throw new InvalidDataException(
                        $"O recurso removido '{instanceId}' precisa ter zero acertos restantes.");
                break;
            default:
                throw new InvalidDataException($"Estágio de recurso inválido no save: {stage}.");
        }
    }

    /// <summary>Localiza o recurso bloqueante na célula; copas e células livres não são alvo.</summary>
    public bool TryGetAt(string areaId, int tileX, int tileY, out ResourceState? state)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(areaId);
        foreach (ResourceState candidate in _statesByCatalogIndex)
        {
            if (!string.Equals(candidate.Instance.AreaId, areaId, StringComparison.Ordinal)
                || !candidate.Blocks
                || !candidate.Instance.Blocks(tileX, tileY)) continue;
            state = candidate;
            return true;
        }

        state = null;
        return false;
    }

    public IReadOnlyList<ResourceState> ForArea(string areaId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(areaId);
        var result = new List<ResourceState>();
        foreach (ResourceState state in _statesByCatalogIndex)
            if (string.Equals(state.Instance.AreaId, areaId, StringComparison.Ordinal)) result.Add(state);
        return result;
    }
}
