using Microsoft.Xna.Framework;

namespace CCChaos.Game;

internal static class PlayerMenuMap
{
    internal readonly record struct Place(string Id, TitleKey Label, Point Position, int Icon);
    private static readonly Place[] Places =
    [
        new("farm", TitleKey.MenuFarm, new(74, 62), 0),
        new("farmhouse", TitleKey.MenuRoom, new(120, 26), 9),
        new("greenhouse", TitleKey.MenuGreenhouse, new(166, 62), 0),
        new("ecologyMeadow", TitleKey.MenuEcologyMeadow, new(74, 98), 0),
        new("ecologyGrove", TitleKey.MenuEcologyGrove, new(28, 62), 0),
        new("ecologyNursery", TitleKey.MenuEcologyNursery, new(120, 98), 0),
        new("ecologyShaded", TitleKey.MenuEcologyShaded, new(28, 98), 0),
        new("ecologyBramble", TitleKey.MenuEcologyBramble, new(166, 98), 0),
        new("ecologyBeach", TitleKey.MenuEcologyBeach, new(166, 26), 0),
        new("ecologyAmberGlade", TitleKey.MenuEcologyAmberGlade, new(28, 26), 0),
    ];

    public static ReadOnlySpan<Place> Landmarks => Places;

    public static void Validate(IReadOnlyList<MapAssets.Definition> maps)
    {
        if (Places.Length != maps.Count)
            throw new InvalidDataException("O mapa ilustrado precisa de um marco para cada área.");
        var used = new HashSet<string>(StringComparer.Ordinal);
        foreach (MapAssets.Definition map in maps)
        {
            int index = IndexOf(map.Id);
            if (index < 0 || !used.Add(map.Id))
                throw new InvalidDataException($"Marco ausente ou repetido para '{map.Id}'.");
            Point position = Places[index].Position;
            if (position.X is < 10 or > 182 || position.Y is < 15 or > 110)
                throw new InvalidDataException($"Marco de '{map.Id}' fora da ilustração.");
        }
    }

    public static int IndexOf(string id)
    {
        for (int i = 0; i < Places.Length; i++)
            if (Places[i].Id == id) return i;
        return -1;
    }

    public static Point Project(Place place, Rectangle bounds) =>
        new(bounds.X + place.Position.X * bounds.Width / 192, bounds.Y + place.Position.Y * bounds.Height / 120);

    public static Rectangle MapBounds(Rectangle body) => new(body.X, body.Y, body.Width, Math.Max(60, body.Height - 16));

    public static int HitTest(Point point, Rectangle bounds)
    {
        for (int i = Places.Length - 1; i >= 0; i--)
        {
            Point p = Project(Places[i], bounds);
            if (new Rectangle(p.X - 11, p.Y - 10, 22, 20).Contains(point)) return i;
        }
        return -1;
    }
}
