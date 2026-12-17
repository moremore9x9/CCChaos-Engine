using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Xna.Framework;

namespace CCChaos.Game.Resources;

/// <summary>Estágio puro de um recurso conversível; não depende de cena, ferramenta ou renderização.</summary>
internal enum ResourceStage
{
    Intact,
    Stump,
    Removed,
}

/// <summary>Item e quantidade concedidos quando uma transição de estágio é concluída.</summary>
internal sealed record ResourceRewardDefinition(string ItemId, int Quantity);

/// <summary>
/// Define quantos acertos cada estágio suporta e qual ferramenta o converte. `StumpHits = 0`
/// remove direto do intacto; `ToolItemId` referencia um item de categoria tool já validado.
/// `IntactReward` é concedido ao concluir o estágio intacto e `StumpReward`, ao remover o toco.
/// </summary>
internal sealed record ResourceTypeDefinition(string Id, string DisplayName, int IntactHits, int StumpHits,
    string ToolItemId, ResourceRewardDefinition? IntactReward, ResourceRewardDefinition? StumpReward)
{
    public bool HasStump => StumpHits > 0;
}

/// <summary>Uma célula de colisão em coordenadas de tile.</summary>
internal readonly record struct ResourceCell(int X, int Y);

/// <summary>
/// Retângulo visual autorado na camada de profundidade. `StumpRows` define quantas linhas
/// inferiores permanecem visíveis no estágio de toco; zero significa que não há toco.
/// </summary>
internal sealed record ResourceVisual(string LayerId, int TileX, int TileY, int Width, int Height, int StumpRows)
{
    public Rectangle ToPixelBounds(int tileSize) =>
        new(TileX * tileSize, TileY * tileSize, Width * tileSize, Height * tileSize);

    public bool Contains(int tileX, int tileY) =>
        tileX >= TileX && tileX < TileX + Width && tileY >= TileY && tileY < TileY + Height;

    /// <summary>Primeira linha local visível no toco, relativa ao topo da camada.</summary>
    public int StumpMinimumRow => Height - StumpRows;
}

/// <summary>
/// Instância estável de recurso. O ID, a área, o tipo e o footprint vêm do catálogo; o estado
/// mutável (intacto/toco/removido) pertence à sessão, não a esta definição imutável.
/// </summary>
internal sealed record ResourceInstanceDefinition(
    string Id,
    string AreaId,
    string TypeId,
    ResourceVisual Visual,
    ResourceCell[] BlockingCells)
{
    public bool Blocks(int tileX, int tileY)
    {
        foreach (ResourceCell cell in BlockingCells)
            if (cell.X == tileX && cell.Y == tileY) return true;
        return false;
    }
}

/// <summary>
/// Catálogo Game-owned lido de Data/resources.json. A autoria é específica do jogo; a validação
/// cruzada contra os mapas e o farmland é feita por <see cref="ResourceValidator"/> e compartilhada
/// entre o runtime e <c>--validate-content</c>.
/// </summary>
internal sealed class ResourceCatalog
{
    public const int CurrentVersion = 2;
    public const int MaximumTypes = 32;
    public const int MaximumInstances = 1024;
    public const int MaximumHits = 100;
    public const int MaximumCells = 16;
    public const int MaximumDisplayNameLength = 80;
    public const int MaximumRewardQuantity = 999;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    private readonly Dictionary<string, ResourceTypeDefinition> _typesById;
    private readonly Dictionary<string, ResourceInstanceDefinition> _instancesById;
    private readonly Dictionary<string, ResourceInstanceDefinition[]> _instancesByArea;
    private readonly IReadOnlyList<ResourceTypeDefinition> _types;
    private readonly IReadOnlyList<ResourceInstanceDefinition> _instances;

    public int Version { get; }
    public IReadOnlyList<ResourceTypeDefinition> Types => _types;
    public IReadOnlyList<ResourceInstanceDefinition> Instances => _instances;

    private ResourceCatalog(int version, ResourceTypeDefinition[] types,
        ResourceInstanceDefinition[] instances)
    {
        Version = version;
        _types = Array.AsReadOnly(types);
        _instances = Array.AsReadOnly(instances);
        _typesById = new Dictionary<string, ResourceTypeDefinition>(StringComparer.Ordinal);
        foreach (ResourceTypeDefinition type in types) _typesById.Add(type.Id, type);
        _instancesById = new Dictionary<string, ResourceInstanceDefinition>(StringComparer.Ordinal);
        foreach (ResourceInstanceDefinition instance in instances) _instancesById.Add(instance.Id, instance);
        _instancesByArea = instances
            .GroupBy(instance => instance.AreaId, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.ToArray(), StringComparer.Ordinal);
    }

    public ResourceTypeDefinition GetType(string id) => _typesById.TryGetValue(id, out ResourceTypeDefinition? type)
        ? type
        : throw new InvalidDataException($"Tipo de recurso não definido: '{id}'.");

    public ResourceInstanceDefinition GetInstance(string id) =>
        _instancesById.TryGetValue(id, out ResourceInstanceDefinition? instance) ? instance
            : throw new InvalidDataException($"Recurso não definido: '{id}'.");

    public bool TryGetInstance(string id, out ResourceInstanceDefinition? instance) =>
        _instancesById.TryGetValue(id, out instance);

    public IReadOnlyList<ResourceInstanceDefinition> ForArea(string areaId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(areaId);
        return _instancesByArea.TryGetValue(areaId, out ResourceInstanceDefinition[]? instances)
            ? instances
            : Array.Empty<ResourceInstanceDefinition>();
    }

    /// <summary>
    /// Consulta autoral de colisão usada pela validação de save quando ainda não há estado
    /// carregado: todo recurso é considerado intacto e bloqueante.
    /// </summary>
    public bool BlocksCell(string areaId, int tileX, int tileY)
    {
        foreach (ResourceInstanceDefinition instance in ForArea(areaId))
            if (instance.Blocks(tileX, tileY)) return true;
        return false;
    }

    public static ResourceCatalog Load()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Content", "Data", "resources.json");
        try
        {
            using FileStream stream = File.OpenRead(path);
            return ReadDocument(stream);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new InvalidDataException($"Não foi possível ler os recursos em '{path}': {exception.Message}",
                exception);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"Recursos inválidos em '{path}': {exception.Message}", exception);
        }
    }

    internal static ResourceCatalog ReadDocument(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ResourceDocument document = JsonSerializer.Deserialize<ResourceDocument>(stream, JsonOptions)
            ?? throw new JsonException("O catálogo de recursos está vazio.");
        if (document.Version != CurrentVersion)
            throw new JsonException($"Versão de recursos desconhecida: {document.Version}.");
        ArgumentNullException.ThrowIfNull(document.Types);
        ArgumentNullException.ThrowIfNull(document.Instances);
        if (document.Types.Length is 0 or > MaximumTypes)
            throw new JsonException($"O catálogo deve conter entre 1 e {MaximumTypes} tipos de recurso.");
        if (document.Instances.Length is 0 or > MaximumInstances)
            throw new JsonException($"O catálogo deve conter entre 1 e {MaximumInstances} recursos.");

        var types = new ResourceTypeDefinition[document.Types.Length];
        var typeIds = new HashSet<string>(StringComparer.Ordinal);
        for (int index = 0; index < document.Types.Length; index++)
        {
            ResourceTypeEntry entry = document.Types[index]
                ?? throw new JsonException($"Tipo nulo no índice {index}.");
            string location = $"types[{index}]";
            if (!IsValidResourceIdentifier(entry.Id))
                throw new JsonException($"{location}: id de tipo inválido: '{entry.Id}'.");
            if (!typeIds.Add(entry.Id!))
                throw new JsonException($"ID de tipo de recurso repetido: '{entry.Id}'.");
            if (string.IsNullOrWhiteSpace(entry.DisplayName)
                || entry.DisplayName.Length > MaximumDisplayNameLength)
            {
                throw new JsonException(
                    $"O tipo '{entry.Id}' precisa de displayName não vazio e com no máximo {MaximumDisplayNameLength} caracteres.");
            }
            if (entry.IntactHits is < 1 or > MaximumHits)
                throw new JsonException($"O tipo '{entry.Id}' deve ter intactHits entre 1 e {MaximumHits}.");
            if (entry.StumpHits is < 0 or > MaximumHits)
                throw new JsonException($"O tipo '{entry.Id}' deve ter stumpHits entre 0 e {MaximumHits}.");
            if (!IsValidResourceIdentifier(entry.ToolItemId))
                throw new JsonException($"O tipo '{entry.Id}' precisa de toolItemId válido.");
            ResourceRewardDefinition? intactReward = ParseReward(entry.IntactReward, entry.Id!, "intactReward");
            ResourceRewardDefinition? stumpReward = ParseReward(entry.StumpReward, entry.Id!, "stumpReward");
            types[index] = new ResourceTypeDefinition(entry.Id!, entry.DisplayName, entry.IntactHits,
                entry.StumpHits, entry.ToolItemId!, intactReward, stumpReward);
        }
        var typesById = new Dictionary<string, ResourceTypeDefinition>(StringComparer.Ordinal);
        foreach (ResourceTypeDefinition type in types) typesById.Add(type.Id, type);

        var instances = new ResourceInstanceDefinition[document.Instances.Length];
        var instanceIds = new HashSet<string>(StringComparer.Ordinal);
        var layers = new HashSet<string>(StringComparer.Ordinal);
        for (int index = 0; index < document.Instances.Length; index++)
        {
            ResourceInstanceEntry entry = document.Instances[index]
                ?? throw new JsonException($"Recurso nulo no índice {index}.");
            string location = $"instances[{index}]";
            if (!IsValidResourceIdentifier(entry.Id, allowDot: true))
                throw new JsonException($"{location}: id de recurso inválido: '{entry.Id}'.");
            if (!instanceIds.Add(entry.Id!))
                throw new JsonException($"ID de recurso repetido: '{entry.Id}'.");
            if (!IsValidResourceIdentifier(entry.AreaId, allowDot: true))
                throw new JsonException($"O recurso '{entry.Id}' precisa de areaId válido.");
            if (!typeIds.Contains(entry.TypeId))
                throw new JsonException($"O recurso '{entry.Id}' referencia o tipo desconhecido '{entry.TypeId}'.");

            ResourceVisualEntry visual = entry.Visual
                ?? throw new JsonException($"O recurso '{entry.Id}' precisa de visual.");
            if (string.IsNullOrWhiteSpace(visual.LayerId) || visual.LayerId.Length > 64)
                throw new JsonException($"O recurso '{entry.Id}' precisa de visual.layerId não vazio.");
            if (!layers.Add(visual.LayerId))
                throw new JsonException($"Camada visual repetida no catálogo de recursos: '{visual.LayerId}'.");
            if (visual.TileX < 0 || visual.TileY < 0 || visual.Width is < 1 or > MaximumCells
                || visual.Height is < 1 or > MaximumCells)
            {
                throw new JsonException(
                    $"O visual do recurso '{entry.Id}' deve ter origem não negativa e dimensões entre 1 e {MaximumCells}.");
            }
            ResourceTypeDefinition type = typesById[entry.TypeId!];
            if (visual.StumpRows < 0 || visual.StumpRows > visual.Height)
                throw new JsonException(
                    $"O visual do recurso '{entry.Id}' deve ter stumpRows entre 0 e a altura {visual.Height}.");
            if (type.HasStump && visual.StumpRows == 0)
                throw new JsonException($"O recurso '{entry.Id}' usa um tipo com toco e precisa de stumpRows maior que zero.");
            if (!type.HasStump && visual.StumpRows != 0)
                throw new JsonException($"O recurso '{entry.Id}' usa um tipo sem toco e deve ter stumpRows zero.");

            ArgumentNullException.ThrowIfNull(entry.BlockingCells);
            if (entry.BlockingCells.Length is 0 or > MaximumCells)
                throw new JsonException($"O recurso '{entry.Id}' deve declarar entre 1 e {MaximumCells} células de bloqueio.");
            var cells = new ResourceCell[entry.BlockingCells.Length];
            var uniqueCells = new HashSet<ResourceCell>();
            var visualDefinition = new ResourceVisual(visual.LayerId, visual.TileX, visual.TileY,
                visual.Width, visual.Height, visual.StumpRows);
            for (int cellIndex = 0; cellIndex < entry.BlockingCells.Length; cellIndex++)
            {
                ResourceCellEntry cell = entry.BlockingCells[cellIndex]
                    ?? throw new JsonException($"Célula nula no recurso '{entry.Id}'.");
                var parsed = new ResourceCell(cell.X, cell.Y);
                if (!visualDefinition.Contains(parsed.X, parsed.Y))
                    throw new JsonException(
                        $"A célula ({parsed.X}, {parsed.Y}) do recurso '{entry.Id}' está fora do visual autorado.");
                if (type.HasStump && parsed.Y - visual.TileY < visualDefinition.StumpMinimumRow)
                    throw new JsonException(
                        $"A célula ({parsed.X}, {parsed.Y}) do recurso '{entry.Id}' não fica visível no toco.");
                if (!uniqueCells.Add(parsed))
                    throw new JsonException($"Célula de bloqueio repetida no recurso '{entry.Id}'.");
                cells[cellIndex] = parsed;
            }

            instances[index] = new ResourceInstanceDefinition(entry.Id!, entry.AreaId, entry.TypeId,
                visualDefinition, cells);
        }

        return new ResourceCatalog(document.Version, types, instances);
    }

    private static ResourceRewardDefinition? ParseReward(ResourceRewardEntry? entry, string typeId,
        string propertyName)
    {
        if (entry is null) return null;
        if (string.IsNullOrWhiteSpace(entry.ItemId) || entry.ItemId.Length > 64)
            throw new JsonException($"O tipo '{typeId}' precisa de {propertyName}.itemId não vazio.");
        if (entry.Quantity is < 1 or > MaximumRewardQuantity)
            throw new JsonException(
                $"O tipo '{typeId}' deve ter {propertyName}.quantity entre 1 e {MaximumRewardQuantity}.");
        return new ResourceRewardDefinition(entry.ItemId, entry.Quantity);
    }

    /// <summary>
    /// IDs de recurso são minúsculos, ASCII e estáveis; pontos separam segmentos e underscore
    /// conecta palavras derivadas da camada visual (ex.: <c>farm.tree.west_a</c>).
    /// </summary>
    private static bool IsValidResourceIdentifier(string? value, bool allowDot = false)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 64) return false;
        if (!char.IsAsciiLetterLower(value[0])) return false;
        bool previousDot = false;
        foreach (char character in value)
        {
            if (char.IsAsciiLetterOrDigit(character) || character == '_')
            {
                previousDot = false;
                continue;
            }
            if (allowDot && character == '.')
            {
                if (previousDot) return false;
                previousDot = true;
                continue;
            }
            return false;
        }
        return !previousDot;
    }

    internal sealed class ResourceDocument
    {
        public required int Version { get; init; }
        public required ResourceTypeEntry[] Types { get; init; }
        public required ResourceInstanceEntry[] Instances { get; init; }
    }

    internal sealed class ResourceTypeEntry
    {
        public required string Id { get; init; }
        public required string DisplayName { get; init; }
        public required int IntactHits { get; init; }
        public required int StumpHits { get; init; }
        public required string ToolItemId { get; init; }
        public ResourceRewardEntry? IntactReward { get; init; }
        public ResourceRewardEntry? StumpReward { get; init; }
    }

    internal sealed class ResourceRewardEntry
    {
        public required string ItemId { get; init; }
        public required int Quantity { get; init; }
    }

    internal sealed class ResourceVisualEntry
    {
        public required string LayerId { get; init; }
        public required int TileX { get; init; }
        public required int TileY { get; init; }
        public required int Width { get; init; }
        public required int Height { get; init; }
        public required int StumpRows { get; init; }
    }

    internal sealed class ResourceCellEntry
    {
        public required int X { get; init; }
        public required int Y { get; init; }
    }

    internal sealed class ResourceInstanceEntry
    {
        public required string Id { get; init; }
        public required string AreaId { get; init; }
        public required string TypeId { get; init; }
        public required ResourceVisualEntry Visual { get; init; }
        public required ResourceCellEntry[] BlockingCells { get; init; }
    }
}
