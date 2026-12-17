namespace CCChaos.Game.Farming;

/// <summary>Família funcional de um fertilizante de solo.</summary>
internal enum FertilizerKind
{
    Quality,
    Speed,
    Retaining,
}

/// <summary>Nível autoral dentro de uma família de fertilizante.</summary>
internal enum FertilizerLevel
{
    Basic,
    Quality,
    Deluxe,
}

/// <summary>Definição data-driven de um fertilizante de solo.</summary>
internal sealed record FertilizerDefinition(
    string Id,
    string DisplayName,
    FertilizerKind Kind,
    FertilizerLevel Level,
    int Percent)
{
    public bool IsSpeed => Kind == FertilizerKind.Speed;
    public bool IsRetaining => Kind == FertilizerKind.Retaining;

    /// <summary>Nível de qualidade de colheita (0 = sem bônus, 1..3 = Basic..Deluxe).</summary>
    public int QualityLevel => Kind == FertilizerKind.Quality ? (int)Level + 1 : 0;
}

/// <summary>
/// Catálogo fixo dos nove fertilizantes de solo da Fase 28. Os IDs são também IDs de item
/// (camelCase, sem pontos) e não podem ser renomeados sem migração de save.
/// </summary>
internal static class FertilizerCatalog
{
    private static readonly FertilizerDefinition[] Definitions =
    [
        new("fertilizerQualityBasic", "Fertilizante de Qualidade Básico", FertilizerKind.Quality, FertilizerLevel.Basic, 0),
        new("fertilizerQualityQuality", "Fertilizante de Qualidade", FertilizerKind.Quality, FertilizerLevel.Quality, 0),
        new("fertilizerQualityDeluxe", "Fertilizante de Qualidade Deluxe", FertilizerKind.Quality, FertilizerLevel.Deluxe, 0),
        new("fertilizerSpeedBasic", "Speed-Gro", FertilizerKind.Speed, FertilizerLevel.Basic, 10),
        new("fertilizerSpeedQuality", "Deluxe Speed-Gro", FertilizerKind.Speed, FertilizerLevel.Quality, 25),
        new("fertilizerSpeedDeluxe", "Hyper Speed-Gro", FertilizerKind.Speed, FertilizerLevel.Deluxe, 33),
        new("fertilizerRetainingBasic", "Solo Retentor Básico", FertilizerKind.Retaining, FertilizerLevel.Basic, 33),
        new("fertilizerRetainingQuality", "Solo Retentor de Qualidade", FertilizerKind.Retaining, FertilizerLevel.Quality, 66),
        new("fertilizerRetainingDeluxe", "Solo Retentor Deluxe", FertilizerKind.Retaining, FertilizerLevel.Deluxe, 100),
    ];

    private static readonly Dictionary<string, FertilizerDefinition> ById =
        Definitions.ToDictionary(definition => definition.Id, StringComparer.Ordinal);

    public static IReadOnlyList<FertilizerDefinition> All => Definitions;

    public static bool IsDefined(string? id) => id is not null && ById.ContainsKey(id);

    public static bool TryGet(string? id, out FertilizerDefinition definition)
    {
        if (id is not null && ById.TryGetValue(id, out FertilizerDefinition? found))
        {
            definition = found;
            return true;
        }

        definition = null!;
        return false;
    }

    public static FertilizerDefinition Get(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        return ById.TryGetValue(id, out FertilizerDefinition? definition)
            ? definition
            : throw new InvalidOperationException($"Fertilizante desconhecido: '{id}'.");
    }

    public static int QualityLevel(string? id) => TryGet(id, out FertilizerDefinition definition)
        ? definition.QualityLevel
        : 0;

    public static int SpeedPercent(string? id) => TryGet(id, out FertilizerDefinition definition) && definition.IsSpeed
        ? definition.Percent
        : 0;

    public static int RetentionPercent(string? id) => TryGet(id, out FertilizerDefinition definition) && definition.IsRetaining
        ? definition.Percent
        : 0;

    /// <summary>
    /// Basic/Quality de qualidade só podem ser aplicados antes da semente germinar; Deluxe
    /// pode ser aplicado em qualquer estágio anterior à colheita. As demais famílias aceitam
    /// qualquer estágio.
    /// </summary>
    public static bool RequiresPreEmergence(string? id) => TryGet(id, out FertilizerDefinition definition)
        && definition.Kind == FertilizerKind.Quality
        && definition.Level != FertilizerLevel.Deluxe;
}
