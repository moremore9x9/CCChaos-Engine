namespace CCChaos.Game;

/// <summary>Entrada de apresentação da hotbar. Não é item, inventário ou estado persistente.</summary>
internal readonly record struct DemoHotbarEntry(string Label, string Quantity);

/// <summary>
/// Conteúdo de demonstração da hotbar. Exceção aprovada em D058: os rótulos e as quantidades ficam
/// como constantes neste tipo até existirem itens reais; não são dados autorados nem schema de save.
/// Os rótulos têm no máximo quatro caracteres para caberem nos slots de 22 px.
/// </summary>
internal static class DemoHotbarContent
{
    public const int SlotCount = 12;

    private static readonly DemoHotbarEntry[] EntryData =
    [
        new("Pedr", "12"),
        new("Made", "3"),
        new("Fibr", "1"),
        new("Seme", "8"),
        new("Água", "24"),
        new("Pão", "5"),
        new("Erva", "2"),
        new("Argi", "16"),
        new("Carv", "7"),
        new("Cogu", "4"),
        new("Ferr", "1"),
        new("Mapa", "9"),
    ];

    /// <summary>Lista somente leitura; a mesma instância é reutilizada a cada frame.</summary>
    public static IReadOnlyList<DemoHotbarEntry> Entries { get; } = Array.AsReadOnly(EntryData);
}
