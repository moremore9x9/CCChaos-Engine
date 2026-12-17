using Microsoft.Xna.Framework;

namespace CCChaos.Game.Farming;

/// <summary>Modelo de cobertura dos três aspersores autorados.</summary>
internal enum SprinklerKind
{
    Basic,
    Quality,
    Iridium,
}

internal sealed record SprinklerDefinition(string Id, string DisplayName, SprinklerKind Kind, int Range);

/// <summary>
/// Catálogo de domínio dos aspersores. Não contém arte: o objeto colocado usa a definição
/// persistente existente e a apresentação pode ser suprida por asset futuro do proprietário.
/// </summary>
internal static class SprinklerCatalog
{
    public const string BasicId = "sprinkler.basic";
    public const string QualityId = "sprinkler.quality";
    public const string IridiumId = "sprinkler.iridium";

    private static readonly SprinklerDefinition[] Definitions =
    [
        new(BasicId, "Aspersor", SprinklerKind.Basic, 1),
        new(QualityId, "Aspersor de Qualidade", SprinklerKind.Quality, 1),
        new(IridiumId, "Aspersor de Irídio", SprinklerKind.Iridium, 2),
    ];

    public static IReadOnlyList<SprinklerDefinition> All => Definitions;

    public static bool TryGet(string? id, out SprinklerDefinition? definition)
    {
        definition = null;
        if (string.IsNullOrWhiteSpace(id)) return false;
        for (int i = 0; i < Definitions.Length; i++)
        {
            if (!string.Equals(Definitions[i].Id, id, StringComparison.Ordinal)) continue;
            definition = Definitions[i];
            return true;
        }
        return false;
    }

    public static SprinklerDefinition Get(string id) =>
        TryGet(id, out SprinklerDefinition? definition)
            ? definition!
            : throw new ArgumentOutOfRangeException(nameof(id), $"Aspersor desconhecido: '{id}'.");

    /// <summary>
    /// Cobertura relativa ao tile-base, sempre sem o próprio centro. O aspersor básico usa
    /// quatro ortogonais; qualidade usa o anel 3x3; irídio usa a área 5x5 sem centro.
    /// </summary>
    public static IReadOnlyList<Point> Coverage(SprinklerDefinition definition, Point origin)
    {
        ArgumentNullException.ThrowIfNull(definition);
        var points = new List<Point>(definition.Kind == SprinklerKind.Iridium ? 24 : 8);
        int radius = definition.Kind == SprinklerKind.Iridium ? 2 : 1;
        if (definition.Kind == SprinklerKind.Basic)
        {
            points.Add(new Point(origin.X - 1, origin.Y));
            points.Add(new Point(origin.X + 1, origin.Y));
            points.Add(new Point(origin.X, origin.Y - 1));
            points.Add(new Point(origin.X, origin.Y + 1));
            return points;
        }

        for (int y = -radius; y <= radius; y++)
        for (int x = -radius; x <= radius; x++)
        {
            if (x == 0 && y == 0) continue;
            points.Add(new Point(origin.X + x, origin.Y + y));
        }
        return points;
    }
}
