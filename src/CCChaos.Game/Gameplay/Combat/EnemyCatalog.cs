using System.Text.Json;
using System.Text.Json.Serialization;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;

namespace CCChaos.Game.Combat;

/// <summary>
/// Definição imutável de uma espécie de inimigo. Os números são calibração própria do CCChaos;
/// não representam valores internos de outro jogo.
/// </summary>
internal sealed record EnemyDefinition(
    string Id,
    string DisplayName,
    int MaximumHealth,
    int ContactDamage,
    int Defense,
    float MoveSpeed,
    float DetectionDistance,
    float LostDistance,
    int LostDelayMilliseconds,
    float LungeRange,
    int WindupMilliseconds,
    float LungeSpeed,
    int LungeMilliseconds,
    int RecoveryMilliseconds,
    int HitReactionMilliseconds,
    float RecoilDistance,
    int InvulnerabilityMilliseconds,
    Vector2 FootprintSize,
    Vector2 VisualSize,
    Vector2 VisualOffset,
    string RewardItemId,
    int RewardQuantity)
{
    public TimeSpan Windup => TimeSpan.FromMilliseconds(WindupMilliseconds);
    public TimeSpan LungeDuration => TimeSpan.FromMilliseconds(LungeMilliseconds);
    public TimeSpan Recovery => TimeSpan.FromMilliseconds(RecoveryMilliseconds);
    public TimeSpan HitReaction => TimeSpan.FromMilliseconds(HitReactionMilliseconds);
    public TimeSpan LostDelay => TimeSpan.FromMilliseconds(LostDelayMilliseconds);
}

/// <summary>Identidade autorada, usada em cada nova visita à Arena.</summary>
internal sealed record EnemySpawnDefinition(string Id, string AreaId, string TypeId, int X, int Y);

/// <summary>
/// Catálogo de inimigos lido de Data/enemies.json. Segue o mesmo estilo estrito dos catálogos de
/// itens e recursos: IDs estáveis, referências resolvidas e JSON sem propriedades desconhecidas.
/// </summary>
internal sealed class EnemyCatalog
{
    public const int MaximumTypes = 32;
    public const int MaximumSpawns = 128;
    public const int MaximumHealth = 9999;
    public const int MaximumDamage = 999;
    public const int MaximumDefense = 999;
    public const float MaximumSpeed = 512f;
    public const float MaximumDistance = 2048f;
    public const float MaximumFootprint = 64f;
    public const float MaximumVisual = 128f;

    private readonly Dictionary<string, EnemyDefinition> _typesById;
    private readonly EnemySpawnDefinition[] _spawns;
    private readonly Dictionary<string, EnemySpawnDefinition[]> _spawnsByArea;

    public int Version { get; }
    public IReadOnlyList<EnemyDefinition> Types { get; }
    public IReadOnlyList<EnemySpawnDefinition> Spawns => _spawns;

    private EnemyCatalog(int version, EnemyDefinition[] types, EnemySpawnDefinition[] spawns)
    {
        Version = version;
        Types = Array.AsReadOnly(types);
        _spawns = spawns;
        _typesById = new Dictionary<string, EnemyDefinition>(StringComparer.Ordinal);
        foreach (EnemyDefinition type in types) _typesById.Add(type.Id, type);

        var groups = new Dictionary<string, List<EnemySpawnDefinition>>(StringComparer.Ordinal);
        foreach (EnemySpawnDefinition spawn in spawns)
        {
            if (!groups.TryGetValue(spawn.AreaId, out List<EnemySpawnDefinition>? list))
                groups.Add(spawn.AreaId, list = []);
            list.Add(spawn);
        }
        _spawnsByArea = new Dictionary<string, EnemySpawnDefinition[]>(StringComparer.Ordinal);
        foreach ((string areaId, List<EnemySpawnDefinition> list) in groups)
            _spawnsByArea.Add(areaId, list.ToArray());
    }

    public EnemyDefinition GetType(string id) => _typesById.TryGetValue(id, out EnemyDefinition? type)
        ? type
        : throw new InvalidDataException($"Tipo de inimigo não definido: '{id}'.");

    public bool TryGetType(string id, out EnemyDefinition? type) => _typesById.TryGetValue(id, out type);

    public IReadOnlyList<EnemySpawnDefinition> ForArea(string areaId) =>
        _spawnsByArea.TryGetValue(areaId, out EnemySpawnDefinition[]? list)
            ? list
            : Array.Empty<EnemySpawnDefinition>();

    public static EnemyCatalog Load()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Content", "Data", "enemies.json");
        try
        {
            using FileStream stream = File.OpenRead(path);
            return ReadDocument(stream);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
            or JsonException or InvalidDataException)
        {
            throw new InvalidDataException($"Não foi possível carregar '{path}': {exception.Message}", exception);
        }
    }

    internal static EnemyCatalog ReadDocument(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        };
        EnemyDocument document = JsonSerializer.Deserialize<EnemyDocument>(stream, options)
            ?? throw new JsonException("O catálogo de inimigos está vazio.");
        if (document.Version != 1)
            throw new JsonException("Data/enemies.json deve declarar version 1.");
        ArgumentNullException.ThrowIfNull(document.Types);
        ArgumentNullException.ThrowIfNull(document.Spawns);
        if (document.Types.Length is 0 or > MaximumTypes)
            throw new JsonException($"O catálogo deve conter entre 1 e {MaximumTypes} tipos de inimigo.");
        if (document.Spawns.Length is 0 or > MaximumSpawns)
            throw new JsonException($"O catálogo deve conter entre 1 e {MaximumSpawns} spawns de inimigo.");

        var types = new EnemyDefinition[document.Types.Length];
        var typeIds = new HashSet<string>(StringComparer.Ordinal);
        for (int index = 0; index < document.Types.Length; index++)
        {
            EnemyTypeEntry entry = document.Types[index]
                ?? throw new JsonException($"Tipo de inimigo nulo no índice {index}.");
            string location = $"types[{index}]";
            if (!IsTypeId(entry.Id) || !typeIds.Add(entry.Id!))
                throw new JsonException($"{location}: id inválido ou repetido: '{entry.Id}'.");
            if (string.IsNullOrWhiteSpace(entry.DisplayName) || entry.DisplayName.Length > 80)
                throw new JsonException($"O tipo '{entry.Id}' precisa de displayName não vazio com até 80 caracteres.");
            RequireRange(entry.MaximumHealth, 1, MaximumHealth, $"{location}.maximumHealth");
            RequireRange(entry.ContactDamage, 1, MaximumDamage, $"{location}.contactDamage");
            RequireRange(entry.Defense, 0, MaximumDefense, $"{location}.defense");
            RequireFloat(entry.MoveSpeed, 1f, MaximumSpeed, $"{location}.moveSpeed");
            RequireFloat(entry.DetectionDistance, 8f, MaximumDistance, $"{location}.detectionDistance");
            RequireFloat(entry.LostDistance, entry.DetectionDistance + 1f, MaximumDistance,
                $"{location}.lostDistance");
            RequireRange(entry.LostDelayMilliseconds, 1, 10000, $"{location}.lostDelayMilliseconds");
            RequireFloat(entry.LungeRange, 1f, MaximumDistance, $"{location}.lungeRange");
            RequireRange(entry.WindupMilliseconds, 1, 3000, $"{location}.windupMilliseconds");
            RequireFloat(entry.LungeSpeed, 1f, MaximumSpeed, $"{location}.lungeSpeed");
            RequireRange(entry.LungeMilliseconds, 1, 3000, $"{location}.lungeMilliseconds");
            RequireRange(entry.RecoveryMilliseconds, 1, 5000, $"{location}.recoveryMilliseconds");
            RequireRange(entry.HitReactionMilliseconds, 1, 1000, $"{location}.hitReactionMilliseconds");
            RequireFloat(entry.RecoilDistance, 0f, 64f, $"{location}.recoilDistance", allowZero: true);
            RequireRange(entry.InvulnerabilityMilliseconds, 1, 3000,
                $"{location}.invulnerabilityMilliseconds");
            RequireFloat(entry.FootprintWidth, 8f, MaximumFootprint, $"{location}.footprintWidth");
            RequireFloat(entry.FootprintHeight, 8f, MaximumFootprint, $"{location}.footprintHeight");
            RequireFloat(entry.VisualWidth, 1f, MaximumVisual, $"{location}.visualWidth");
            RequireFloat(entry.VisualHeight, 1f, MaximumVisual, $"{location}.visualHeight");
            if (!float.IsFinite(entry.VisualOffsetX) || !float.IsFinite(entry.VisualOffsetY))
                throw new JsonException($"{location}.visualOffset* deve ser finito.");

            if (string.IsNullOrWhiteSpace(entry.RewardItemId))
                throw new JsonException($"{location}.rewardItemId precisa identificar um item.");
            RequireRange(entry.RewardQuantity, 1, 99, $"{location}.rewardQuantity");

            types[index] = new EnemyDefinition(entry.Id!, entry.DisplayName!, entry.MaximumHealth,
                entry.ContactDamage, entry.Defense, entry.MoveSpeed, entry.DetectionDistance,
                entry.LostDistance, entry.LostDelayMilliseconds, entry.LungeRange,
                entry.WindupMilliseconds, entry.LungeSpeed, entry.LungeMilliseconds,
                entry.RecoveryMilliseconds, entry.HitReactionMilliseconds, entry.RecoilDistance,
                entry.InvulnerabilityMilliseconds,
                new Vector2(entry.FootprintWidth, entry.FootprintHeight),
                new Vector2(entry.VisualWidth, entry.VisualHeight),
                new Vector2(entry.VisualOffsetX, entry.VisualOffsetY), entry.RewardItemId, entry.RewardQuantity);
        }

        var spawns = new EnemySpawnDefinition[document.Spawns.Length];
        var spawnIds = new HashSet<string>(StringComparer.Ordinal);
        for (int index = 0; index < document.Spawns.Length; index++)
        {
            EnemySpawnEntry entry = document.Spawns[index]
                ?? throw new JsonException($"Spawn de inimigo nulo no índice {index}.");
            string location = $"spawns[{index}]";
            if (!IsSpawnId(entry.Id) || !spawnIds.Add(entry.Id!))
                throw new JsonException($"{location}: id inválido ou repetido: '{entry.Id}'.");
            if (!IsSpawnId(entry.AreaId))
                throw new JsonException($"{location}.areaId inválido: '{entry.AreaId}'.");
            if (!typeIds.Contains(entry.TypeId ?? string.Empty))
                throw new JsonException($"{location}.typeId referencia tipo inexistente: '{entry.TypeId}'.");
            if (entry.X < 0 || entry.Y < 0)
                throw new JsonException($"{location}: x/y não podem ser negativos.");
            spawns[index] = new EnemySpawnDefinition(entry.Id!, entry.AreaId!, entry.TypeId!, entry.X, entry.Y);
        }

        return new EnemyCatalog(document.Version, types, spawns);
    }

    private static bool IsTypeId(string? value) => IsIdentifier(value, allowDot: false);

    private static bool IsSpawnId(string? value) => IsIdentifier(value, allowDot: true);

    private static bool IsIdentifier(string? value, bool allowDot)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > FarmingIdentifier.MaximumLength
            || !char.IsAsciiLetterLower(value[0])) return false;
        bool previousSeparator = false;
        foreach (char character in value)
        {
            if (char.IsAsciiLetterLower(character) || char.IsAsciiDigit(character))
            {
                previousSeparator = false;
                continue;
            }
            if (character == '_' || (allowDot && character == '.'))
            {
                if (previousSeparator) return false;
                previousSeparator = true;
                continue;
            }
            return false;
        }
        return !previousSeparator;
    }

    private static void RequireRange(int value, int minimum, int maximum, string name)
    {
        if (value < minimum || value > maximum)
            throw new JsonException($"{name} deve estar entre {minimum} e {maximum}.");
    }

    private static void RequireFloat(float value, float minimum, float maximum, string name,
        bool allowZero = false)
    {
        if (!float.IsFinite(value) || value < minimum || value > maximum
            || (!allowZero && value == 0f))
            throw new JsonException($"{name} deve ser finito e estar entre {minimum} e {maximum}.");
    }

    internal sealed class EnemyDocument
    {
        public int Version { get; init; }
        public required EnemyTypeEntry[] Types { get; init; }
        public required EnemySpawnEntry[] Spawns { get; init; }
    }

    internal sealed class EnemyTypeEntry
    {
        public required string Id { get; init; }
        public required string DisplayName { get; init; }
        public int MaximumHealth { get; init; }
        public int ContactDamage { get; init; }
        public int Defense { get; init; }
        public float MoveSpeed { get; init; }
        public float DetectionDistance { get; init; }
        public float LostDistance { get; init; }
        public int LostDelayMilliseconds { get; init; }
        public float LungeRange { get; init; }
        public int WindupMilliseconds { get; init; }
        public float LungeSpeed { get; init; }
        public int LungeMilliseconds { get; init; }
        public int RecoveryMilliseconds { get; init; }
        public int HitReactionMilliseconds { get; init; }
        public float RecoilDistance { get; init; }
        public int InvulnerabilityMilliseconds { get; init; }
        public float FootprintWidth { get; init; }
        public float FootprintHeight { get; init; }
        public float VisualWidth { get; init; }
        public float VisualHeight { get; init; }
        public float VisualOffsetX { get; init; }
        public float VisualOffsetY { get; init; }
        public required string RewardItemId { get; init; }
        public int RewardQuantity { get; init; }
    }

    internal sealed class EnemySpawnEntry
    {
        public required string Id { get; init; }
        public required string AreaId { get; init; }
        public required string TypeId { get; init; }
        public int X { get; init; }
        public int Y { get; init; }
    }
}
