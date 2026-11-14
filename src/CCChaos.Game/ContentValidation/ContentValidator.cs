using System.Buffers.Binary;
using System.Text.Json;
using CCChaos.Engine.Maps;
using Microsoft.Xna.Framework;

namespace CCChaos.Game.ContentValidation;

/// <summary>Valida a estrutura e as referências do conteúdo sem criar Game, GraphicsDevice, ContentManager ou fontes.</summary>
internal static class ContentValidator
{
    private static readonly string[] TextureSourceExtensions = [".png", ".jpg", ".jpeg", ".bmp", ".tga", ".dds"];

    public static ContentValidationReport Validate(string contentRoot)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(contentRoot);
        var report = new ContentValidationReport();
        string root = Path.GetFullPath(contentRoot);
        string dataDirectory = Path.Combine(root, "Data");
        if (!Directory.Exists(dataDirectory))
        {
            report.Error("Data", null, null,
                "O diretório Data não existe.",
                "a raiz de conteúdo deve conter Data/ com os arquivos autorados.");
            return report;
        }

        DemoConfiguration? configuration = ValidateSettings(report, dataDirectory);
        PropReadResult? props = ValidateProps(report, dataDirectory);
        PlayerReadResult? player = ValidatePlayerAnimation(report, dataDirectory);
        HashSet<string>? dialogueIds = ValidateDialogue(report, dataDirectory);
        List<MapDocument> maps = configuration is null ? [] : ValidateMaps(report, dataDirectory, configuration);
        ValidateAssetReferences(report, root, props, player, maps);
        if (configuration is not null && props is not null && player is not null)
            ValidateMapSemantics(report, maps, configuration, props.Definitions, player.FrameSize, dialogueIds);
        return report;
    }

    private static DemoConfiguration? ValidateSettings(ContentValidationReport report, string dataDirectory) =>
        ReadJsonFile(report, dataDirectory, "settings.json",
            "a configuração deve conter janela, rendering, mapas, bindings, textos e áudio válidos.",
            DemoConfiguration.Read);

    private static PropReadResult? ValidateProps(ContentValidationReport report, string dataDirectory) =>
        ReadJsonFile(report, dataDirectory, "props.json",
            "as definições devem ter dimensões positivas, footprint contido na área visual e recortes não negativos.",
            stream =>
            {
                PropAssets.Definition definition = PropAssets.ReadDocument(stream);
                Dictionary<string, PropAssets.PropDefinition> definitions =
                    PropAssets.BuildDefinitions(definition, textureSize: null);
                return new PropReadResult(definition, definitions);
            });

    private static PlayerReadResult? ValidatePlayerAnimation(ContentValidationReport report, string dataDirectory) =>
        ReadJsonFile(report, dataDirectory, "player-animation.json",
            "os quadros, a duração e os clipes obrigatórios devem respeitar o contrato da animação.",
            stream =>
            {
                PlayerAssets.Definition definition = PlayerAssets.ReadDocument(stream);
                _ = PlayerAssets.BuildClips(definition, frameCount: null);
                return new PlayerReadResult(definition, new Point(definition.FrameWidth, definition.FrameHeight));
            });

    private static HashSet<string>? ValidateDialogue(ContentValidationReport report, string dataDirectory) =>
        ReadJsonFile(report, dataDirectory, "dialogue.json",
            "cada diálogo deve ter id único, falante e ao menos uma fala.",
            stream =>
            {
                DialogueCatalog.Document document = DialogueCatalog.ReadDocument(stream);
                var ids = new HashSet<string>(StringComparer.Ordinal);
                foreach (DialogueCatalog.Definition definition in document.Dialogues)
                {
                    DialogueCatalog.ValidateShape(definition);
                    if (!ids.Add(definition.Id))
                        throw new JsonException($"ID de diálogo repetido: '{definition.Id}'.");
                }
                return ids;
            });

    private static T? ReadJsonFile<T>(ContentValidationReport report, string dataDirectory, string fileName,
        string requirement, Func<Stream, T> read) where T : class
    {
        string relative = $"Data/{fileName}";
        string path = Path.Combine(dataDirectory, fileName);
        if (!File.Exists(path))
        {
            report.Error(relative, null, null, "Arquivo obrigatório ausente.",
                $"o runtime carrega '{fileName}' na inicialização.");
            return null;
        }

        try
        {
            using FileStream stream = File.OpenRead(path);
            return read(stream);
        }
        catch (JsonException exception)
        {
            report.Error(relative, JsonLocation(exception), null,
                $"Conteúdo JSON inválido: {CleanJsonMessage(exception)}", requirement);
            return null;
        }
        catch (InvalidDataException exception) when (FindInner<JsonException>(exception) is JsonException json)
        {
            report.Error(relative, JsonLocation(json), null, exception.Message, requirement);
            return null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            report.Error(relative, null, null, "Não foi possível ler o arquivo.",
                "o arquivo deve existir e ser legível.");
            return null;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidDataException or FormatException)
        {
            report.Error(relative, null, null, exception.Message, requirement);
            return null;
        }
    }

    private static List<MapDocument> ValidateMaps(ContentValidationReport report, string dataDirectory,
        DemoConfiguration configuration)
    {
        var maps = new List<MapDocument>();
        for (int index = 0; index < configuration.MapFiles.Length; index++)
        {
            string mapFile = configuration.MapFiles[index];
            string display = $"Data/{mapFile.Replace('\\', '/')}";
            string name = $"mapFiles[{index}]";
            if (!TryResolvePath(dataDirectory, mapFile, out string fullPath))
            {
                report.Error(display, null, name,
                    "O caminho do mapa é inválido, absoluto ou escapa do diretório Data.",
                    "o caminho deve ser relativo e permanecer dentro de Data/.");
                continue;
            }
            if (!File.Exists(fullPath))
            {
                report.Error(display, null, name,
                    "O mapa listado em settings.json não existe.",
                    "o arquivo deve existir em Data/.");
                continue;
            }

            try
            {
                using FileStream stream = File.OpenRead(fullPath);
                TileMap map = TiledMapReader.Read(stream, display);
                bool tileSizeValid = map.TileSize == new Point(configuration.TileSize);
                if (!tileSizeValid)
                    report.Error(display, null, "tileSize",
                        "O tile do mapa não corresponde ao tileSize configurado.",
                        "tilewidth/tileheight devem ser iguais a tileSize em settings.json.");
                maps.Add(new MapDocument(display, map, tileSizeValid));
            }
            catch (InvalidDataException exception)
            {
                string message = CleanMapMessage(exception, display);
                if (FindInner<JsonException>(exception) is not null)
                    message = $"Conteúdo JSON inválido: {message}";
                report.Error(display, JsonLocation(exception), null, message,
                    "o mapa deve usar o subset Tiled suportado.");
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                report.Error(display, null, null, "Não foi possível ler o mapa.",
                    "o arquivo deve existir e ser legível.");
            }
        }
        return maps;
    }

    private static void ValidateAssetReferences(ContentValidationReport report, string contentRoot,
        PropReadResult? props, PlayerReadResult? player, List<MapDocument> maps)
    {
        var references = new List<AssetReference>();
        if (props is not null)
            references.Add(new AssetReference("Data/props.json", "textureAsset", props.Definition.TextureAsset,
                AssetUsage.PropTexture, null));
        if (player is not null)
            references.Add(new AssetReference("Data/player-animation.json", "textureAsset", player.Definition.TextureAsset,
                AssetUsage.PlayerTexture, null));
        foreach (MapDocument document in maps)
        {
            for (int index = 0; index < document.Map.TileSets.Count; index++)
            {
                TileSet set = document.Map.TileSets[index];
                string name = $"tilesets[{index}].contentAsset";
                try
                {
                    string asset = MapAssets.RequiredText(set.Properties, "contentAsset");
                    references.Add(new AssetReference(document.DisplayPath, name, asset, AssetUsage.MapTileset, set));
                }
                catch (InvalidDataException exception)
                {
                    report.Error(document.DisplayPath, null, name, exception.Message,
                        "cada tileset deve declarar contentAsset com o nome do asset no ContentManager.");
                }
            }
        }
        if (references.Count == 0) return;

        string contentDirectory = Path.Combine(contentRoot, "Content");
        if (!Directory.Exists(contentDirectory))
        {
            report.Error("Content", null, null,
                "O diretório Content não existe.",
                "as referências de textura devem apontar para assets em Content/.");
            return;
        }

        foreach (AssetReference reference in references)
            ValidateAssetReference(report, contentDirectory, reference, props, player);
    }

    private static void ValidateAssetReference(ContentValidationReport report, string contentDirectory,
        AssetReference reference, PropReadResult? props, PlayerReadResult? player)
    {
        if (!TryResolvePath(contentDirectory, reference.Asset, out _))
        {
            report.Error(reference.Path, null, reference.Name,
                "A referência de conteúdo é inválida, absoluta ou escapa do diretório Content.",
                "o asset deve ser um caminho relativo dentro de Content/.");
            return;
        }

        string? sourcePath = null;
        foreach (string extension in TextureSourceExtensions)
        {
            if (TryResolvePath(contentDirectory, reference.Asset + extension, out string candidate)
                && File.Exists(candidate))
            {
                sourcePath = candidate;
                break;
            }
        }
        bool builtExists = TryResolvePath(contentDirectory, reference.Asset + ".xnb", out string builtPath)
            && File.Exists(builtPath);
        if (sourcePath is null && !builtExists)
        {
            report.Error(reference.Path, null, reference.Name,
                $"O asset de conteúdo '{reference.Asset}' não existe em Content/.",
                "o asset deve existir como fonte ou compilado em Content/.");
            return;
        }
        if (sourcePath is null || !Path.GetExtension(sourcePath).Equals(".png", StringComparison.OrdinalIgnoreCase))
            return;
        if (!TryReadPngSize(sourcePath, out Point textureSize, out string? error))
        {
            report.Error(reference.Path, null, reference.Name,
                $"Não foi possível ler as dimensões do asset '{reference.Asset}': {error}.",
                "o PNG deve ter assinatura e cabeçalho IHDR válidos.");
            return;
        }

        switch (reference.Usage)
        {
            case AssetUsage.PlayerTexture when player is not null:
                ValidatePlayerTexture(report, player.Definition, textureSize);
                break;
            case AssetUsage.PropTexture when props is not null:
                ValidatePropTexture(report, props.Definition, textureSize);
                break;
            case AssetUsage.MapTileset when reference.TileSet is not null:
                ValidateTilesetTexture(report, reference, reference.TileSet, textureSize);
                break;
        }
    }

    private static void ValidatePlayerTexture(ContentValidationReport report, PlayerAssets.Definition definition,
        Point textureSize)
    {
        try
        {
            var sheet = new CCChaos.Engine.Rendering.SpriteSheet(textureSize,
                new Point(definition.FrameWidth, definition.FrameHeight), definition.Margin, definition.Spacing);
            _ = PlayerAssets.BuildClips(definition, sheet.FrameCount);
        }
        catch (Exception exception) when (exception is ArgumentException or JsonException)
        {
            report.Error("Data/player-animation.json", null, "textureAsset", exception.Message,
                "a textura real deve conter todos os quadros declarados e células completas.");
        }
    }

    private static void ValidatePropTexture(ContentValidationReport report, PropAssets.Definition definition,
        Point textureSize)
    {
        try
        {
            _ = PropAssets.BuildDefinitions(definition, textureSize);
        }
        catch (Exception exception) when (exception is ArgumentException or JsonException)
        {
            report.Error("Data/props.json", null, "textureAsset", exception.Message,
                "a textura real deve conter todos os recortes declarados.");
        }
    }

    private static void ValidateTilesetTexture(ContentValidationReport report, AssetReference reference,
        TileSet set, Point textureSize)
    {
        Point declared = set.Sheet.TextureSize;
        if (textureSize == declared) return;
        report.Error(reference.Path, null, reference.Name,
            $"O asset '{reference.Asset}' mede {textureSize.X}x{textureSize.Y}, mas o tileset declara {declared.X}x{declared.Y}.",
            "a textura real deve corresponder a imagewidth/imageheight do tileset.");
    }

    private static void ValidateMapSemantics(ContentValidationReport report, List<MapDocument> maps,
        DemoConfiguration configuration, Dictionary<string, PropAssets.PropDefinition> props, Point playerSize,
        HashSet<string>? dialogueIds)
    {
        var definitions = new List<MapAssets.Definition>(maps.Count);
        bool complete = maps.Count == configuration.MapFiles.Length;
        foreach (MapDocument document in maps)
        {
            if (!document.TileSizeValid)
            {
                complete = false;
                continue;
            }
            try
            {
                MapAssets.Definition definition = MapAssets.Definition.Read(document.Map, document.DisplayPath,
                    configuration.TileSize, playerSize.ToVector2(), propId => GetProp(props, propId));
                definitions.Add(definition);
            }
            catch (Exception exception) when (exception is InvalidDataException or ArgumentException)
            {
                report.Error(document.DisplayPath, null, null, exception.Message,
                    "os objetos visíveis devem respeitar o contrato de spawn, transição, NPC e prop do runtime.");
                complete = false;
            }
        }

        if (dialogueIds is not null)
            foreach (MapAssets.Definition definition in definitions)
                foreach (MapAssets.NpcDefinition npc in definition.Npcs)
                    if (!dialogueIds.Contains(npc.DialogueId))
                        report.Error(definition.SourcePath, null, "dialogueId",
                            $"O NPC '{npc.Id}' referencia o diálogo '{npc.DialogueId}', que não está definido em Data/dialogue.json.",
                            "todo dialogueId de NPC deve existir no catálogo.");

        if (!complete) return;
        foreach (MapAssets.LinkError error in MapAssets.Definition.FindLinkErrors(definitions, configuration.InitialSpawn))
            report.Error(error.Path, null, error.Name, error.Message, error.Requirement);
    }

    private static PropAssets.PropDefinition GetProp(Dictionary<string, PropAssets.PropDefinition> definitions,
        string id) => definitions.TryGetValue(id, out PropAssets.PropDefinition? definition) ? definition
        : throw new InvalidDataException($"Prop não definido: '{id}'.");

    private static bool TryReadPngSize(string path, out Point size, out string? error)
    {
        size = default;
        error = null;
        try
        {
            using FileStream stream = File.OpenRead(path);
            Span<byte> header = stackalloc byte[24];
            stream.ReadExactly(header);
            ReadOnlySpan<byte> signature = [137, 80, 78, 71, 13, 10, 26, 10];
            if (!header[..8].SequenceEqual(signature))
            {
                error = "assinatura PNG inválida";
                return false;
            }
            if (BinaryPrimitives.ReadUInt32BigEndian(header[8..12]) != 13 || !header[12..16].SequenceEqual("IHDR"u8))
            {
                error = "cabeçalho IHDR ausente";
                return false;
            }
            uint width = BinaryPrimitives.ReadUInt32BigEndian(header[16..20]);
            uint height = BinaryPrimitives.ReadUInt32BigEndian(header[20..24]);
            if (width == 0 || height == 0 || width > int.MaxValue || height > int.MaxValue)
            {
                error = "dimensões inválidas";
                return false;
            }
            size = new Point((int)width, (int)height);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            error = exception.Message;
            return false;
        }
    }

    private static bool TryResolvePath(string root, string relativePath, out string fullPath)
    {
        fullPath = string.Empty;
        if (string.IsNullOrWhiteSpace(relativePath) || Path.IsPathRooted(relativePath)) return false;
        char[] separators = [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar];
        string[] segments = relativePath.Split(separators, StringSplitOptions.RemoveEmptyEntries);
        if (Array.Exists(segments, segment => segment is "." or "..")) return false;
        try
        {
            string rootFull = Path.GetFullPath(root);
            string candidate = Path.GetFullPath(Path.Combine(rootFull, relativePath));
            string prefix = rootFull.EndsWith(Path.DirectorySeparatorChar)
                ? rootFull
                : rootFull + Path.DirectorySeparatorChar;
            StringComparison comparison = OperatingSystem.IsWindows()
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
            if (!candidate.StartsWith(prefix, comparison)) return false;
            fullPath = candidate;
            return true;
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }
    }

    private static string CleanMapMessage(Exception exception, string sourceName)
    {
        string prefix = $"Mapa inválido '{sourceName}': ";
        string message = exception.Message.StartsWith(prefix, StringComparison.Ordinal)
            ? exception.Message[prefix.Length..]
            : exception.Message;
        return StripJsonLocationSuffix(message);
    }

    private static string CleanJsonMessage(Exception exception) =>
        StripJsonLocationSuffix(exception.Message);

    private static string StripJsonLocationSuffix(string message)
    {
        int index = message.IndexOf(" LineNumber:", StringComparison.Ordinal);
        return index >= 0 ? message[..index].TrimEnd() : message;
    }

    private static string? JsonLocation(Exception exception)
    {
        JsonException? json = FindInner<JsonException>(exception);
        if (json is null || json.LineNumber is not long line || json.BytePositionInLine is not long bytePosition)
            return null;
        return FormattableString.Invariant($"linha {line + 1}, byte {bytePosition + 1}");
    }

    private static T? FindInner<T>(Exception exception) where T : Exception
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
            if (current is T found) return found;
        return null;
    }

    private enum AssetUsage
    {
        PlayerTexture,
        PropTexture,
        MapTileset,
    }

    private sealed record PropReadResult(PropAssets.Definition Definition,
        Dictionary<string, PropAssets.PropDefinition> Definitions);

    private sealed record PlayerReadResult(PlayerAssets.Definition Definition, Point FrameSize);

    private sealed record MapDocument(string DisplayPath, TileMap Map, bool TileSizeValid);

    private sealed record AssetReference(string Path, string Name, string Asset, AssetUsage Usage, TileSet? TileSet);
}
