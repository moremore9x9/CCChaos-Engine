namespace CCChaos.Game.Farming;

/// <summary>
/// Converte a qualidade tipada do inventário para os atributos genéricos usados pelos
/// containers da Engine. Só produtos carregam o atributo; Normal é a ausência dele.
/// </summary>
internal static class InventoryQuality
{
    public const string AttributeKey = "quality";

    public static IReadOnlyDictionary<string, string>? ToAttributes(CropQuality quality) =>
        quality switch
        {
            CropQuality.Normal => null,
            CropQuality.Silver => Attributes("silver"),
            CropQuality.Gold => Attributes("gold"),
            CropQuality.Iridium => Attributes("iridium"),
            _ => throw new ArgumentOutOfRangeException(nameof(quality)),
        };

    public static CropQuality FromAttributes(IReadOnlyDictionary<string, string>? attributes)
    {
        if (attributes is null || !attributes.TryGetValue(AttributeKey, out string? value)) return CropQuality.Normal;
        return value.ToLowerInvariant() switch
        {
            "normal" => CropQuality.Normal,
            "silver" => CropQuality.Silver,
            "gold" => CropQuality.Gold,
            "iridium" => CropQuality.Iridium,
            _ => throw new InvalidDataException($"Qualidade desconhecida no container: '{value}'."),
        };
    }

    private static IReadOnlyDictionary<string, string> Attributes(string value) =>
        new Dictionary<string, string>(StringComparer.Ordinal) { [AttributeKey] = value };
}
