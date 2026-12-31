using CCChaos.Engine.Rendering;
using Microsoft.Xna.Framework;

namespace CCChaos.Engine.PortabilitySample;

/// <summary>Fonte bitmap técnica 3x5 desenhada por retângulos; não usa PNG, MGCB ou SpriteFont.</summary>
internal static class PixelText
{
    private static readonly Dictionary<char, string[]> Glyphs = CreateGlyphs();

    public static int Draw(SpriteRenderer renderer, string text, Point origin, Color color, int scale = 1)
    {
        int x = origin.X;
        int y = origin.Y;
        int startX = x;
        int lineHeight = 6 * scale;
        foreach (char raw in text)
        {
            char c = char.ToUpperInvariant(raw);
            if (c == '\n')
            {
                x = startX;
                y += lineHeight;
                continue;
            }
            if (Glyphs.TryGetValue(c, out string[]? rows))
            {
                for (int row = 0; row < 5; row++)
                {
                    string pixels = rows[row];
                    for (int column = 0; column < 3; column++)
                    {
                        if (pixels[column] != '#') continue;
                        renderer.DrawRectangle(new Rectangle(x + column * scale, y + row * scale, scale, scale), color);
                    }
                }
            }
            x += 4 * scale;
        }
        return y + lineHeight - origin.Y;
    }

    private static Dictionary<char, string[]> CreateGlyphs()
    {
        const string patterns =
            "A ###/#.#/###/#.#/#.#\n" +
            "B ##./#.#/##./#.#/##.\n" +
            "C ###/#../#../#../###\n" +
            "D ##./#.#/#.#/#.#/##.\n" +
            "E ###/#../##./#../###\n" +
            "F ###/#../##./#../#..\n" +
            "G ###/#../#.#/#.#/###\n" +
            "H #.#/#.#/###/#.#/#.#\n" +
            "I ###/.#./.#./.#./###\n" +
            "J ..#/..#/..#/#.#/###\n" +
            "K #.#/#.#/##./#.#/#.#\n" +
            "L #../#../#../#../###\n" +
            "M #.#/###/###/#.#/#.#\n" +
            "N ##./#.#/#.#/#.#/#.#\n" +
            "O ###/#.#/#.#/#.#/###\n" +
            "P ###/#.#/###/#../#..\n" +
            "Q ###/#.#/#.#/###/..#\n" +
            "R ###/#.#/##./#.#/#.#\n" +
            "S ###/#../###/..#/###\n" +
            "T ###/.#./.#./.#./.#.\n" +
            "U #.#/#.#/#.#/#.#/###\n" +
            "V #.#/#.#/#.#/#.#/.#.\n" +
            "W #.#/#.#/###/###/#.#\n" +
            "X #.#/#.#/.#./#.#/#.#\n" +
            "Y #.#/#.#/.#./.#./.#.\n" +
            "Z ###/..#/.#./#../###\n" +
            "0 ###/#.#/#.#/#.#/###\n" +
            "1 .#./##./.#./.#./###\n" +
            "2 ###/..#/###/#../###\n" +
            "3 ###/..#/###/..#/###\n" +
            "4 #.#/#.#/###/..#/..#\n" +
            "5 ###/#../###/..#/###\n" +
            "6 ###/#../###/#.#/###\n" +
            "7 ###/..#/..#/..#/..#\n" +
            "8 ###/#.#/###/#.#/###\n" +
            "9 ###/#.#/###/..#/###\n" +
            ". .../.../.../.../.#.\n" +
            ", .../.../.../.#./#..\n" +
            ": .../.#./.../.#./...\n" +
            "- .../.../###/.../...\n" +
            "! .#./.#./.#./.../.#.\n" +
            "? ###/..#/.##/.../.#.\n" +
            "/ ..#/..#/.#./#../#..\n" +
            "+ .../.#./###/.#./...\n" +
            "' .#./.#./.../.../...\n";
        var glyphs = new Dictionary<char, string[]>();
        foreach (string line in patterns.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = line.Split(' ', 2);
            char glyph = parts[0][0];
            string[] rows = parts[1].Split('/');
            glyphs.Add(glyph, rows);
        }
        return glyphs;
    }
}
