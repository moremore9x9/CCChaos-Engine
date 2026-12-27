using System.Text.Json.Serialization;

namespace CCChaos.Game.Foraging;

internal sealed record ForagingBudgetSaveData(string MapId, long WeekIndex, int Spent);

internal sealed record ForagingActiveSaveData(
    string Id,
    string MapId,
    int TileX,
    int TileY,
    string ItemId,
    int Quantity,
    string SourceKind,
    long SpawnedDay,
    long ExpiresDay,
    int SpawnSeason,
    bool EventOnly);

internal sealed record ForagingBushSaveData(string EntityId, string MapId, long LastHarvestDay);

internal sealed record ForagingTreeSaveData(
    string EntityId,
    string MapId,
    string SpeciesId,
    int TileX,
    int TileY,
    int Stage,
    int GrowthDays,
    int RemainingHits,
    int MossLevel,
    long LastShakeDay,
    bool Planted);

internal sealed record ForagingEventSaveData(string EventId, long StartDay, long EndDay);

/// <summary>
/// Estado persistente da coleta silvestre. Bloco opcional do save: ausência em saves antigos
/// inicializa o sistema sem gerar itens retroativos.
/// </summary>
internal sealed record ForagingSaveData
{
    public const int CurrentVersion = 1;

    public int Version { get; init; } = CurrentVersion;
    public required long LastProcessedDay { get; init; }
    public ForagingBudgetSaveData[] Budgets { get; init; } = [];
    public ForagingActiveSaveData[] Active { get; init; } = [];
    public ForagingBushSaveData[] Bushes { get; init; } = [];
    public ForagingTreeSaveData[] Trees { get; init; } = [];
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ForagingEventSaveData? ActiveEvent { get; init; }

    public static ForagingSaveData Empty(long day) => new() { LastProcessedDay = day };

    /// <summary>Validação estrutural independente de catálogo, usada antes de restaurar a sessão.</summary>
    public void ValidateStructure()
    {
        if (Version != CurrentVersion)
            throw new InvalidDataException($"Versão de forragem não suportada: {Version}.");
        if (LastProcessedDay < 0)
            throw new InvalidDataException("LastProcessedDay de forragem não pode ser negativo.");
        if (Budgets is null || Active is null || Bushes is null || Trees is null)
            throw new InvalidDataException("Listas de forragem não podem ser nulas.");
        if (Budgets.Length > ForagingCatalog.MaximumMaps || Active.Length > ForagingSession.MaximumActive
            || Bushes.Length > 256 || Trees.Length > ForagingSession.MaximumTrees)
            throw new InvalidDataException("Limites de estado de forragem excedidos.");
        if (Budgets.Any(budget => budget is null) || Active.Any(active => active is null)
            || Bushes.Any(bush => bush is null) || Trees.Any(tree => tree is null))
            throw new InvalidDataException("Entrada nula no estado de forragem.");
        if (ActiveEvent is not null && (string.IsNullOrWhiteSpace(ActiveEvent.EventId)
            || ActiveEvent.StartDay < 0 || ActiveEvent.EndDay < ActiveEvent.StartDay))
            throw new InvalidDataException("Evento ecológico persistido inválido.");
    }
}
