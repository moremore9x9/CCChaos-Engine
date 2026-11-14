using System.Text.Json;
using CCChaos.Engine.Maps;

namespace CCChaos.Game.ContentValidation;

/// <summary>Valida a estrutura do conteúdo sem criar Game, GraphicsDevice, ContentManager ou fontes.</summary>
internal static class ContentValidator
{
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
        ValidateProps(report, dataDirectory);
        ValidatePlayerAnimation(report, dataDirectory);
        ValidateDialogue(report, dataDirectory);
        if (configuration is not null)
            ValidateMaps(report, dataDirectory, configuration.MapFiles);
        return report;
    }

    private static DemoConfiguration? ValidateSettings(ContentValidationReport report, string dataDirectory)
    {
        DemoConfiguration? configuration = null;
        ValidateJsonFile(report, dataDirectory, "settings.json",
            "a configuração deve conter janela, rendering, mapas, bindings, textos e áudio válidos.",
            stream => configuration = DemoConfiguration.Read(stream));
        return configuration;
    }

    private static void ValidateProps(ContentValidationReport report, string dataDirectory) =>
        ValidateJsonFile(report, dataDirectory, "props.json",
            "as definições devem ter dimensões positivas, footprint contido na área visual e recortes não negativos.",
            stream =>
            {
                PropAssets.Definition definition = PropAssets.ReadDocument(stream);
                _ = PropAssets.BuildDefinitions(definition, textureSize: null);
            });

    private static void ValidatePlayerAnimation(ContentValidationReport report, string dataDirectory) =>
        ValidateJsonFile(report, dataDirectory, "player-animation.json",
            "os quadros, a duração e os clipes obrigatórios devem respeitar o contrato da animação.",
            stream =>
            {
                PlayerAssets.Definition definition = PlayerAssets.ReadDocument(stream);
                _ = PlayerAssets.BuildClips(definition, frameCount: null);
            });

    private static void ValidateDialogue(ContentValidationReport report, string dataDirectory) =>
        ValidateJsonFile(report, dataDirectory, "dialogue.json",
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
            });

    private static void ValidateJsonFile(ContentValidationReport report, string dataDirectory, string fileName,
        string requirement, Action<Stream> validate)
    {
        string relative = $"Data/{fileName}";
        string path = Path.Combine(dataDirectory, fileName);
        if (!File.Exists(path))
        {
            report.Error(relative, null, null, "Arquivo obrigatório ausente.",
                $"o runtime carrega '{fileName}' na inicialização.");
            return;
        }

        try
        {
            using FileStream stream = File.OpenRead(path);
            validate(stream);
        }
        catch (JsonException exception)
        {
            report.Error(relative, JsonLocation(exception), null,
                $"Conteúdo JSON inválido: {CleanJsonMessage(exception)}", requirement);
        }
        catch (InvalidDataException exception) when (FindInner<JsonException>(exception) is JsonException json)
        {
            report.Error(relative, JsonLocation(json), null, exception.Message, requirement);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            report.Error(relative, null, null, "Não foi possível ler o arquivo.",
                "o arquivo deve existir e ser legível.");
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidDataException or FormatException)
        {
            report.Error(relative, null, null, exception.Message, requirement);
        }
    }

    private static void ValidateMaps(ContentValidationReport report, string dataDirectory, string[] mapFiles)
    {
        for (int index = 0; index < mapFiles.Length; index++)
        {
            string mapFile = mapFiles[index];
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
                _ = TiledMapReader.Read(stream, display);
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
}
