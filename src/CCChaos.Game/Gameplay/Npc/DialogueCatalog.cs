using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CCChaos.Engine.UI;
using Microsoft.Xna.Framework.Graphics;

namespace CCChaos.Game;

// Conteúdo e layout são preparados uma vez; avançar páginas não mede nem reconstrói o corpo do texto.
internal sealed class DialogueCatalog
{
    private readonly Dictionary<string, Entry> _entries = new(StringComparer.Ordinal);
    private readonly Definition[] _definitions;
    private readonly string _path;

    private DialogueCatalog(Definition[] definitions, string path)
    {
        _definitions = definitions;
        _path = path;
    }

    public Entry Get(string id) => _entries.TryGetValue(id, out Entry? entry) ? entry
        : throw new InvalidDataException($"Diálogo '{id}' não definido em '{_path}'.");

    public static DialogueCatalog Load(SpriteFont font, DemoDialogue view)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Content", "Localization", "dialogue.json");
        try
        {
            using FileStream stream = File.OpenRead(path);
            Document document = ReadDocument(stream);
            var definitions = new List<Definition>(document.Dialogues.Length);
            foreach (Definition definition in document.Dialogues)
            {
                ValidateShape(definition);
                definitions.Add(definition);
            }

            var catalog = new DialogueCatalog(definitions.ToArray(), path);
            catalog.Relayout(font, view);
            return catalog;
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            throw new InvalidDataException($"Catálogo inválido '{path}': {exception.Message}", exception);
        }
    }

    /// <summary>
    /// Re-quebra e repagina todas as falas para a largura/altura atuais da caixa de diálogo.
    /// O catálogo só é trocado depois de todas as entradas serem validadas, preservando o estado
    /// anterior se o conteúdo não couber na nova escala.
    /// </summary>
    public void Relayout(SpriteFont font, DemoDialogue view)
    {
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(view);
        if (view.IsOpen)
        {
            throw new InvalidOperationException("O catálogo não pode ser reconstruído durante uma conversa.");
        }

        var entries = new Dictionary<string, Entry>(_definitions.Length, StringComparer.Ordinal);
        foreach (Definition definition in _definitions)
        {
            string speaker = ValidateText(definition.Speaker, font).Trim();
            var pages = new List<string>();
            foreach (string line in definition.Lines)
            {
                string normalized = ValidateText(line, font).Trim();
                IReadOnlyList<string> rows = TextWrapper.Wrap(normalized, view.TextWidth, text => font.MeasureString(text).X);
                var page = new StringBuilder();
                int rowCount = 0;
                for (int i = 0; i < rows.Count; i++)
                {
                    string candidate = rowCount == 0 ? rows[i] : page.ToString() + "\n" + rows[i];
                    if (rowCount == view.LinesPerPage || font.MeasureString(candidate).Y > view.TextHeight)
                    {
                        AddPage(pages, page.ToString(), definition.Id);
                        page.Clear();
                        rowCount = 0;
                        candidate = rows[i];
                    }
                    if (font.MeasureString(candidate).Y > view.TextHeight)
                        throw new JsonException($"Linha do diálogo '{definition.Id}' excede a altura disponível.");
                    if (rowCount > 0) page.Append('\n');
                    page.Append(rows[i]);
                    rowCount++;
                }
                AddPage(pages, page.ToString(), definition.Id);
            }
            var entry = new Entry(definition.Id, speaker, pages.AsReadOnly());
            view.ValidateEntry(entry);
            if (!entries.TryAdd(entry.Id, entry)) throw new JsonException($"ID de diálogo repetido: '{entry.Id}'.");
        }

        _entries.Clear();
        foreach ((string id, Entry entry) in entries) _entries.Add(id, entry);
    }

    /// <summary>Lê e valida a forma do documento sem exigir SpriteFont.</summary>
    internal static Document ReadDocument(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        };
        Document document = JsonSerializer.Deserialize<Document>(stream, options) ?? throw new JsonException("Documento vazio.");
        ArgumentNullException.ThrowIfNull(document.Dialogues);
        if (document.Dialogues.Length == 0) throw new JsonException("O catálogo precisa conter diálogos.");
        return document;
    }

    /// <summary>Valida os campos obrigatórios de uma entrada; textos e paginação continuam sob a fonte.</summary>
    internal static void ValidateShape(Definition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentException.ThrowIfNullOrWhiteSpace(definition.Id);
        ArgumentException.ThrowIfNullOrWhiteSpace(definition.Speaker);
        ArgumentNullException.ThrowIfNull(definition.Lines);
        if (definition.Lines.Length == 0) throw new JsonException($"Diálogo '{definition.Id}' sem falas.");
    }

    private static string ValidateText(string text, SpriteFont font)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        string normalized = text.Normalize(NormalizationForm.FormC);
        foreach (Rune character in normalized.EnumerateRunes())
            if (character.Value is not (13 or 10 or 9) && (!character.IsBmp || !font.Characters.Contains((char)character.Value)))
                throw new InvalidDataException($"Caractere U+{character.Value:X4} ausente na fonte do diálogo.");
        return normalized;
    }

    private static void AddPage(List<string> pages, string text, string id)
    {
        if (string.IsNullOrWhiteSpace(text)) throw new JsonException($"Diálogo '{id}' gera página vazia.");
        pages.Add(text);
    }

    internal sealed record Entry(string Id, string Speaker, IReadOnlyList<string> Pages);
    internal sealed class Document { public required Definition[] Dialogues { get; init; } }
    internal sealed class Definition
    {
        public required string Id { get; init; }
        public required string Speaker { get; init; }
        public required string[] Lines { get; init; }
    }
}
