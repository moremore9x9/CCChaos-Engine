using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CCChaos.Game.Farming;

/// <summary>
/// Mensagens autoradas das ações de farming. Cada propriedade é validada como texto
/// não vazio e com a quantidade esperada de placeholders de formatação.
/// </summary>
internal sealed class FarmingMessages
{
    public const int MaximumLength = 200;

    public required string Tilled { get; init; }
    public string CropRemoved { get; init; } = "A planta seca foi removida.";
    public string SoilReset { get; init; } = "O solo voltou ao estado natural.";
    public required string Watered { get; init; }
    public required string Planted { get; init; }
    public required string Harvested { get; init; }
    public required string Regrowing { get; init; }
    public required string InventoryFull { get; init; }
    public required string NotTilled { get; init; }
    public required string AlreadyTilled { get; init; }
    public required string Occupied { get; init; }
    public required string SeedMissing { get; init; }
    public required string InvalidSeed { get; init; }
    public required string Fertilized { get; init; }
    public required string AlreadyFertilized { get; init; }
    public required string CannotFertilize { get; init; }
    public required string FertilizerMissing { get; init; }
    public required string NothingToHarvest { get; init; }
    public required string NotMature { get; init; }
    public required string AlreadyWatered { get; init; }
    public required string NotFarmland { get; init; }
    public required string SelectTool { get; init; }
    public required string SelectSeed { get; init; }
    public required string Blocked { get; init; }
    public required string ResourceDamaged { get; init; }
    public required string ResourceStump { get; init; }
    public required string ResourceRemoved { get; init; }
    public required string ResourceWrongTool { get; init; }

    internal static FarmingMessages ReadDocument(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        };
        FarmingMessages messages = JsonSerializer.Deserialize<FarmingMessages>(stream, options)
            ?? throw new JsonException("O catálogo de mensagens está vazio.");
        messages.Validate();
        return messages;
    }

    internal void Validate()
    {
        ValidateText(Tilled, nameof(Tilled), argumentCount: 0);
        ValidateText(CropRemoved, nameof(CropRemoved), argumentCount: 0);
        ValidateText(SoilReset, nameof(SoilReset), argumentCount: 0);
        ValidateText(Watered, nameof(Watered), argumentCount: 0);
        ValidateText(Planted, nameof(Planted), argumentCount: 1);
        ValidateText(Harvested, nameof(Harvested), argumentCount: 1);
        ValidateText(Regrowing, nameof(Regrowing), argumentCount: 2);
        ValidateText(InventoryFull, nameof(InventoryFull), argumentCount: 0);
        ValidateText(NotTilled, nameof(NotTilled), argumentCount: 0);
        ValidateText(AlreadyTilled, nameof(AlreadyTilled), argumentCount: 0);
        ValidateText(Occupied, nameof(Occupied), argumentCount: 0);
        ValidateText(SeedMissing, nameof(SeedMissing), argumentCount: 0);
        ValidateText(InvalidSeed, nameof(InvalidSeed), argumentCount: 0);
        ValidateText(Fertilized, nameof(Fertilized), argumentCount: 1);
        ValidateText(AlreadyFertilized, nameof(AlreadyFertilized), argumentCount: 0);
        ValidateText(CannotFertilize, nameof(CannotFertilize), argumentCount: 0);
        ValidateText(FertilizerMissing, nameof(FertilizerMissing), argumentCount: 0);
        ValidateText(NothingToHarvest, nameof(NothingToHarvest), argumentCount: 0);
        ValidateText(NotMature, nameof(NotMature), argumentCount: 0);
        ValidateText(AlreadyWatered, nameof(AlreadyWatered), argumentCount: 0);
        ValidateText(NotFarmland, nameof(NotFarmland), argumentCount: 0);
        ValidateText(SelectTool, nameof(SelectTool), argumentCount: 0);
        ValidateText(SelectSeed, nameof(SelectSeed), argumentCount: 0);
        ValidateText(Blocked, nameof(Blocked), argumentCount: 0);
        ValidateText(ResourceDamaged, nameof(ResourceDamaged), argumentCount: 2);
        ValidateText(ResourceStump, nameof(ResourceStump), argumentCount: 2);
        ValidateText(ResourceRemoved, nameof(ResourceRemoved), argumentCount: 1);
        ValidateText(ResourceWrongTool, nameof(ResourceWrongTool), argumentCount: 0);
    }

    private static void ValidateText(string value, string name, int argumentCount)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > MaximumLength)
            throw new JsonException($"A mensagem '{name}' deve ser não vazia e ter no máximo {MaximumLength} caracteres.");
        int placeholders = CountPlaceholders(value, name);
        if (placeholders != argumentCount)
            throw new JsonException(
                $"A mensagem '{name}' exige {argumentCount} placeholder(s), mas declara {placeholders}.");
        object[] arguments = argumentCount switch
        {
            0 => [],
            1 => ["texto"],
            2 => ["texto", 1],
            _ => throw new ArgumentOutOfRangeException(nameof(argumentCount)),
        };
        try
        {
            _ = string.Format(CultureInfo.InvariantCulture, value, arguments);
        }
        catch (FormatException exception)
        {
            throw new JsonException($"A mensagem '{name}' tem placeholders inválidos para {argumentCount} argumento(s).",
                exception);
        }
    }

    private static int CountPlaceholders(string value, string name)
    {
        int count = 0;
        for (int index = 0; index < value.Length; index++)
        {
            char character = value[index];
            if (character == '{')
            {
                if (index + 1 < value.Length && value[index + 1] == '{')
                {
                    index++;
                    continue;
                }
                int close = value.IndexOf('}', index + 1);
                if (close < 0)
                    throw new JsonException($"A mensagem '{name}' contém uma chave de formatação sem fechamento.");
                int separator = value.IndexOf(':', index + 1, close - index - 1);
                string indexText = separator < 0 ? value[(index + 1)..close] : value[(index + 1)..separator];
                if (!int.TryParse(indexText, NumberStyles.None, CultureInfo.InvariantCulture, out int placeholder)
                    || placeholder != count)
                    throw new JsonException(
                        $"A mensagem '{name}' deve usar placeholders sequenciais a partir de {{0}}.");
                count++;
                index = close;
            }
            else if (character == '}')
            {
                if (index + 1 < value.Length && value[index + 1] == '}')
                {
                    index++;
                    continue;
                }
                throw new JsonException($"A mensagem '{name}' contém uma chave de fechamento sem abertura.");
            }
        }
        return count;
    }
}
