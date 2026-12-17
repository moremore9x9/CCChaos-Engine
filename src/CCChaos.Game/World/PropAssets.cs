using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace CCChaos.Game;

// Agrupa a textura emprestada e as definições imutáveis dos objetos altos da demo.
// Content continua sendo o único dono da textura; o footprint é validado pelo mapa.
internal sealed class PropAssets
{
    private readonly Dictionary<string, PropDefinition> _definitions;
    public Texture2D Texture { get; }

    private PropAssets(Texture2D texture, Dictionary<string, PropDefinition> definitions)
    {
        Texture = texture;
        _definitions = definitions;
    }

    public PropDefinition Get(string id) => _definitions.TryGetValue(id, out PropDefinition? definition) ? definition
        : throw new InvalidDataException($"Prop não definido: '{id}'.");

    public static PropAssets Load(ContentManager content)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Content", "Data", "props.json");
        try
        {
            using FileStream stream = File.OpenRead(path);
            Definition definition = ReadDocument(stream);
            Texture2D texture = content.Load<Texture2D>(definition.TextureAsset);
            Dictionary<string, PropDefinition> props = BuildDefinitions(definition,
                new Point(texture.Width, texture.Height));
            return new PropAssets(texture, props);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
            or JsonException or ArgumentException or ContentLoadException)
        {
            throw new InvalidDataException($"Não foi possível carregar os props em '{path}': {exception.Message}", exception);
        }
    }

    /// <summary>Lê e valida a forma do JSON sem carregar textura.</summary>
    internal static Definition ReadDocument(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        };
        Definition definition = JsonSerializer.Deserialize<Definition>(stream, options)
            ?? throw new JsonException("A definição está vazia.");
        ArgumentException.ThrowIfNullOrWhiteSpace(definition.TextureAsset);
        ArgumentNullException.ThrowIfNull(definition.Props);
        if (definition.Props.Count == 0) throw new JsonException("Nenhum prop foi definido.");
        return definition;
    }

    /// <summary>Valida definições; com textura conhecida também confere o recorte real.</summary>
    internal static Dictionary<string, PropDefinition> BuildDefinitions(Definition definition, Point? textureSize)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(definition.Props);
        var props = new Dictionary<string, PropDefinition>(StringComparer.Ordinal);
        foreach ((string id, PropDefinitionJson item) in definition.Props)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(id);
            ArgumentNullException.ThrowIfNull(item);
            if (item.Width <= 0 || item.Height <= 0 || item.FootprintWidth <= 0 || item.FootprintHeight <= 0)
                throw new JsonException($"Dimensões inválidas no prop '{id}'.");
            if (item.FootprintWidth > item.Width || item.FootprintHeight > item.Height)
                throw new JsonException($"O footprint do prop '{id}' excede a área visual.");
            if (item.SourceX < 0 || item.SourceY < 0
                || (textureSize is Point size
                    && ((long)item.SourceX + item.Width > size.X || (long)item.SourceY + item.Height > size.Y)))
                throw new JsonException($"O recorte do prop '{id}' está fora da textura.");
            var source = new Rectangle(item.SourceX, item.SourceY, item.Width, item.Height);
            var visualSize = new Vector2(item.Width, item.Height);
            var footprint = new Vector2(item.FootprintWidth, item.FootprintHeight);
            var visualOffset = new Vector2(
                item.VisualOffsetX ?? (item.FootprintWidth - item.Width) * 0.5f,
                item.VisualOffsetY ?? item.FootprintHeight - item.Height);
            if (!float.IsFinite(visualOffset.X) || !float.IsFinite(visualOffset.Y))
                throw new JsonException($"O deslocamento visual do prop '{id}' é inválido.");
            props.Add(id, new PropDefinition(source, visualSize, footprint, visualOffset));
        }
        return props;
    }

    internal sealed class Definition
    {
        public required string TextureAsset { get; init; }
        public required Dictionary<string, PropDefinitionJson> Props { get; init; }
    }

    internal sealed class PropDefinitionJson
    {
        public required int SourceX { get; init; }
        public required int SourceY { get; init; }
        public required int Width { get; init; }
        public required int Height { get; init; }
        public required int FootprintWidth { get; init; }
        public required int FootprintHeight { get; init; }
        public int? VisualOffsetX { get; init; }
        public int? VisualOffsetY { get; init; }
    }

    internal sealed record PropDefinition(Rectangle SourceRectangle, Vector2 Size, Vector2 FootprintSize,
        Vector2 VisualOffset);
}
