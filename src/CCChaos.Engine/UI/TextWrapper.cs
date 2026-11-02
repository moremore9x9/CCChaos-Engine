using System.Globalization;

namespace CCChaos.Engine.UI;

/// <summary>Quebra texto pela largura medida, preservando parágrafos e elementos Unicode completos.</summary>
public static class TextWrapper
{
    /// <summary>
    /// Normaliza espaços entre palavras e CR/LF; palavras longas são divididas por elementos de texto.
    /// Aloca durante layout, não deve ser chamado a cada frame. measure deve medir a string inteira com a fonte usada no draw.
    /// </summary>
    public static IReadOnlyList<string> Wrap(string text, float maxWidth, Func<string, float> measure)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(measure);
        if (!float.IsFinite(maxWidth) || maxWidth <= 0) throw new ArgumentOutOfRangeException(nameof(maxWidth));
        var lines = new List<string>();
        foreach (string paragraph in text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n'))
        {
            string line = "";
            foreach (string word in paragraph.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            {
                string candidate = line.Length == 0 ? word : line + " " + word;
                if (Width(candidate, measure) <= maxWidth)
                {
                    line = candidate;
                    continue;
                }
                if (line.Length != 0) { lines.Add(line); line = ""; }
                string remaining = word;
                while (Width(remaining, measure) > maxWidth)
                {
                    int[] elements = StringInfo.ParseCombiningCharacters(remaining);
                    int end = 0;
                    for (int i = 0; i < elements.Length; i++)
                    {
                        int next = i + 1 == elements.Length ? remaining.Length : elements[i + 1];
                        if (Width(remaining[..next], measure) <= maxWidth) end = next;
                    }
                    if (end == 0) throw new ArgumentException("A largura não comporta um elemento de texto completo.", nameof(maxWidth));
                    lines.Add(remaining[..end]);
                    remaining = remaining[end..];
                }
                line = remaining;
            }
            lines.Add(line);
        }
        return lines.AsReadOnly();
    }

    private static float Width(string text, Func<string, float> measure)
    {
        float width = measure(text);
        if (!float.IsFinite(width) || width < 0) throw new ArgumentException("A medição deve retornar largura finita não negativa.", nameof(measure));
        return width;
    }
}
