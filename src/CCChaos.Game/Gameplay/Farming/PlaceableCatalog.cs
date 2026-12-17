using Microsoft.Xna.Framework;

namespace CCChaos.Game.Farming;

/// <summary>
/// Catálogo mínimo de objetos colocáveis que não são props autorados. Os aspersores usam a
/// mesma persistência de <c>AreaWorldState</c>, mas têm footprint e apresentação próprios.
/// </summary>
internal sealed record PlaceableDefinition(string PlacedId, string ItemId, string DisplayName,
    Point FootprintTiles, SprinklerKind? Sprinkler);

internal static class PlaceableCatalog
{
    public const string SprinklerBasic = "sprinkler.basic";
    public const string SprinklerQuality = "sprinkler.quality";
    public const string SprinklerIridium = "sprinkler.iridium";

    private static readonly PlaceableDefinition[] Definitions =
    [
        new(SprinklerBasic, "sprinklerBasic", "Aspersor", new Point(1, 1), SprinklerKind.Basic),
        new(SprinklerQuality, "sprinklerQuality", "Aspersor de Qualidade", new Point(1, 1),
            SprinklerKind.Quality),
        new(SprinklerIridium, "sprinklerIridium", "Aspersor de Irídio", new Point(1, 1),
            SprinklerKind.Iridium),
    ];

    public static IReadOnlyList<PlaceableDefinition> All => Definitions;

    public static bool TryGetByPlacedId(string? placedId, out PlaceableDefinition? definition)
    {
        for (int i = 0; i < Definitions.Length; i++)
        {
            if (!string.Equals(Definitions[i].PlacedId, placedId, StringComparison.Ordinal)) continue;
            definition = Definitions[i];
            return true;
        }
        definition = null;
        return false;
    }

    public static bool TryGetByItemId(string? itemId, out PlaceableDefinition? definition)
    {
        for (int i = 0; i < Definitions.Length; i++)
        {
            if (!string.Equals(Definitions[i].ItemId, itemId, StringComparison.Ordinal)) continue;
            definition = Definitions[i];
            return true;
        }
        definition = null;
        return false;
    }

    public static bool IsSprinkler(string? placedId) =>
        TryGetByPlacedId(placedId, out PlaceableDefinition? definition) && definition!.Sprinkler is not null;
}
