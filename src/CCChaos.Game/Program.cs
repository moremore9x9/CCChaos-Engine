using System.Reflection;
using System.Globalization;
using System.Text.Json;
using CCChaos.Game.Calendar;
using CCChaos.Game.ContentValidation;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

internal static class Program
{
    public static int Main(string[] args)
    {
        try
        {
            string releaseInfo = Path.Combine(AppContext.BaseDirectory, "release.json");
            bool packaged = File.Exists(releaseInfo);
            if (args is ["--version"])
            {
                Console.WriteLine(packaged ? ReadReleaseIdentity(releaseInfo)
                    : $"CCChaos.Game {ProductVersion()} (desenvolvimento)");
                return 0;
            }
            if (args is ["--data-root"])
            {
                Console.WriteLine(DesktopStorageLocation.ForDistribution().DirectoryPath);
                return 0;
            }
            if (args.Length > 0 && args[0] == "--validate-content")
                return RunContentValidation(args);

            int? frameLimit = null;
            int? sceneCycles = null;
            int? profileFrames = null;
            string? saveDirectory = null;
            string? saveRoot = null;
            string? titleCaptureDirectory = null;
            int? titleProfile = null;
            bool playerMenuTour = false;
            int? titleCycles = null;
            bool personal = false;
            bool combatDemo = false;
            bool previewChest = false;
            string? previewDialogue = null;
            bool titleReopen = false;
            bool titleAdvanceFixture = false;
            bool profileArena = false;
            bool profileAtmosphere = false;
            int? seasonPreview = null;
            int? previewHour = null;
            string? previewArea = null;
            Vector2? previewPosition = null;
            string? previewWeather = null;
            string? captureDirectory = null;
            for (int i = 0; i < args.Length; i += 2)
            {
                if (args[i] == "--player-menu-tour" && !playerMenuTour)
                {
                    playerMenuTour = true;
                    i--;
                    continue;
                }
                if (args[i] == "--title-advance-fixture" && !titleAdvanceFixture)
                {
                    titleAdvanceFixture = true;
                    i--;
                    continue;
                }
                if (args[i] == "--title-reopen" && !titleReopen)
                {
                    titleReopen = true;
                    i--;
                    continue;
                }
                if (args[i] == "--personal" && !personal)
                {
                    personal = true;
                    i--;
                    continue;
                }
                if (args[i] == "--combat-demo" && !combatDemo)
                {
                    combatDemo = true;
                    i--;
                    continue;
                }
                if (args[i] == "--preview-chest" && !previewChest)
                {
                    previewChest = true;
                    i--;
                    continue;
                }
                if (i + 1 < args.Length && args[i] == "--preview-dialogue" && previewDialogue is null)
                {
                    previewDialogue = args[i + 1];
                    continue;
                }
                if (i + 1 < args.Length && args[i] == "--save-directory" && saveDirectory is null
                    && Path.IsPathFullyQualified(args[i + 1]))
                {
                    saveDirectory = args[i + 1];
                    continue;
                }
                if (i + 1 < args.Length && args[i] == "--save-root" && saveRoot is null
                    && Path.IsPathFullyQualified(args[i + 1]))
                {
                    saveRoot = args[i + 1];
                    continue;
                }
                if (i + 1 < args.Length && args[i] == "--title-capture" && titleCaptureDirectory is null
                    && Path.IsPathFullyQualified(args[i + 1]))
                {
                    titleCaptureDirectory = args[i + 1];
                    continue;
                }
                if (i + 1 < args.Length && args[i] is "--title-profile" or "--title-cycles"
                    && titleProfile is null && titleCycles is null
                    && int.TryParse(args[i + 1], NumberStyles.None, CultureInfo.InvariantCulture, out int titleValue))
                {
                    if (args[i] == "--title-profile" && titleValue is >= 1800 and <= 36000)
                    {
                        titleProfile = titleValue;
                        continue;
                    }
                    if (args[i] == "--title-cycles" && titleValue is >= 100 and <= 1000)
                    {
                        titleCycles = titleValue;
                        continue;
                    }
                }
                if (i + 1 < args.Length && args[i] == "--capture" && captureDirectory is null
                    && Path.IsPathFullyQualified(args[i + 1]))
                {
                    captureDirectory = args[i + 1];
                    continue;
                }
                if (i + 1 < args.Length && args[i] == "--preview-area" && previewArea is null)
                {
                    previewArea = args[i + 1];
                    continue;
                }
                if (i + 1 < args.Length && args[i] == "--preview-weather" && previewWeather is null
                    && args[i + 1] is "sunny" or "rain" or "wind" or "storm" or "snow")
                {
                    previewWeather = args[i + 1];
                    continue;
                }
                if (i + 1 < args.Length && args[i] == "--preview-position" && previewPosition is null)
                {
                    string[] parts = args[i + 1].Split(',');
                    if (parts.Length == 2 && int.TryParse(parts[0], out int px) && int.TryParse(parts[1], out int py))
                    {
                        previewPosition = new Vector2(px * 16 + 8, py * 16 + 8);
                        continue;
                    }
                }
                if (i + 1 < args.Length && args[i] == "--preview-hour" && previewHour is null
                    && int.TryParse(args[i + 1], NumberStyles.None, CultureInfo.InvariantCulture, out int hour)
                    && hour is >= 6 and <= 25)
                {
                    previewHour = hour;
                    continue;
                }
                if (i + 1 < args.Length && args[i] == "--preview-season" && seasonPreview is null
                    && int.TryParse(args[i + 1], NumberStyles.None, CultureInfo.InvariantCulture, out int season)
                    && season is >= 0 and <= 3)
                {
                    seasonPreview = season;
                    continue;
                }
                if (i + 1 >= args.Length || args[i] is not ("--frames" or "--scene-cycles" or "--profile" or "--profile-arena" or "--profile-atmosphere")
                    || frameLimit.HasValue || sceneCycles.HasValue || profileFrames.HasValue
                    || !int.TryParse(args[i + 1], NumberStyles.None, CultureInfo.InvariantCulture, out int value) || value <= 0)
                {
                    WriteUsage();
                    return 2;
                }
                if (args[i] == "--frames") frameLimit = value;
                else if (args[i] == "--scene-cycles") sceneCycles = value;
                else
                {
                    if (value is < 1800 or > 36000) { Console.Error.WriteLine("profile requer 1800–36000 frames."); return 2; }
                    profileFrames = value;
                    profileArena = args[i] == "--profile-arena";
                    profileAtmosphere = args[i] == "--profile-atmosphere";
                }
            }

            if (seasonPreview.HasValue && !profileAtmosphere && !frameLimit.HasValue)
            {
                WriteUsage();
                return 2;
            }
            if ((previewHour.HasValue || previewArea is not null || previewPosition.HasValue || previewWeather is not null)
                && (!frameLimit.HasValue || saveDirectory is null))
            {
                WriteUsage();
                return 2;
            }
            if ((previewChest || previewDialogue is not null)
                && (!frameLimit.HasValue || saveDirectory is null || captureDirectory is null))
            {
                WriteUsage();
                return 2;
            }
            if (captureDirectory is not null && (!frameLimit.HasValue || saveDirectory is null))
            {
                WriteUsage();
                return 2;
            }
            if ((profileArena || profileAtmosphere) && (saveDirectory is null || File.Exists(Path.Combine(saveDirectory, "save.json"))))
            {
                Console.Error.WriteLine("O perfil que grava save exige um diretório absoluto isolado sem save.json em --save-directory.");
                return 2;
            }

            bool direct = frameLimit.HasValue || sceneCycles.HasValue || profileFrames.HasValue || combatDemo;
            bool titleDiagnostic = titleProfile.HasValue || titleCycles.HasValue || titleReopen || playerMenuTour;
            if ((saveDirectory is not null && saveRoot is not null)
                || personal && (saveDirectory is not null || saveRoot is not null) || (direct && (saveRoot is not null || titleDiagnostic))
                || (titleCaptureDirectory is not null && !titleDiagnostic)
                || titleReopen && (titleProfile.HasValue || titleCycles.HasValue)
                || playerMenuTour && (titleReopen || titleProfile.HasValue || titleCycles.HasValue)
                || titleAdvanceFixture && !titleReopen
                || combatDemo && (saveDirectory is null || saveRoot is not null || sceneCycleOverlap(saveDirectory))
                || titleDiagnostic && saveRoot is null
                || titleDiagnostic && !titleReopen && Directory.Exists(saveRoot)
                    && Directory.EnumerateFileSystemEntries(saveRoot).Any())
            {
                WriteUsage();
                return 2;
            }

            WeatherKind? preview = previewWeather switch
            {
                "rain" => WeatherKind.Rain,
                "wind" => WeatherKind.Wind,
                "storm" => WeatherKind.Storm,
                "snow" => WeatherKind.Snow,
                "sunny" => WeatherKind.Sunny,
                _ => null,
            };
            DemoConfiguration configuration;
            try
            {
                configuration = DemoConfiguration.Load();
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
                or JsonException or ArgumentException or FormatException)
            {
                Console.Error.WriteLine($"Configuração inválida: {exception.Message}");
                return 2;
            }

            long draws;
            long updates;
            bool sceneCheckCompleted;
            DemoPerformanceRun? profile = profileFrames.HasValue ? new DemoPerformanceRun(profileFrames.Value, profileArena, profileAtmosphere ? seasonPreview ?? 0 : null) : null;
            string? directory = saveDirectory ?? saveRoot;
            if (directory is null && packaged && !personal)
                directory = DesktopStorageLocation.ForDistribution().DirectoryPath;
            if (directory is null && !direct && !personal)
            {
                var userData = new DesktopStorageLocation();
                byte[] key = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(userData.DirectoryPath));
                directory = Path.Combine(Path.GetTempPath(), "ccchaos-menu-" + Convert.ToHexString(key.AsSpan(0, 8)));
            }
            var storage = new DesktopStorageLocation(directory);
            LocalProfiles? profiles = direct ? null : new(storage.DirectoryPath, explicitSlot: saveDirectory is not null);
            TitleDiagnostics? titleRun = titleDiagnostic ? new(titleProfile, titleCycles,
                storage.DirectoryPath, titleCaptureDirectory, titleReopen, titleAdvanceFixture, playerMenuTour) : null;
            using (var game = new DemoGame(configuration, frameLimit, sceneCycles, inputSource: profile,
                storageLocation: storage, performanceRun: profile, profiles: profiles, titleDiagnostics: titleRun,
                combatDemo: combatDemo, previewSeason: seasonPreview, previewHour: previewHour,
                previewArea: previewArea, previewPosition: previewPosition, previewWeather: preview,
                captureDirectory: captureDirectory, previewChest: previewChest, previewDialogue: previewDialogue))
            {
                game.Run();
                draws = game.DrawCount;
                updates = game.UpdateCount;
                sceneCheckCompleted = game.SceneCheckCompleted;
            }
            if (profile is not null && draws < profile.FrameLimit)
            {
                Console.Error.WriteLine("O perfil foi interrompido antes de completar os frames solicitados.");
                return 1;
            }
            profile?.Report();
            titleRun?.Report();

            if (sceneCycles.HasValue && !sceneCheckCompleted)
            {
                Console.Error.WriteLine("A validação das transições foi interrompida antes de completar.");
                return 1;
            }
            Console.WriteLine($"Encerramento normal: {updates} updates, {draws} frames; recursos descartados.");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
    }

    private static string ProductVersion()
    {
        string? informational = typeof(Program).Assembly
            .GetCustomAttribute<System.Reflection.AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        return string.IsNullOrWhiteSpace(informational)
            ? typeof(Program).Assembly.GetName().Version?.ToString(3) ?? "0.0.0"
            : informational.Split('+')[0];
    }

    private static string ReadReleaseIdentity(string path)
    {
        using FileStream file = File.OpenRead(path);
        if (file.Length > 4096) throw new InvalidDataException("Metadados da distribuição excedem o limite.");
        using JsonDocument document = JsonDocument.Parse(file);
        JsonElement release = document.RootElement;
        return $"CCChaos.Game {release.GetProperty("version").GetString()} "
            + $"({release.GetProperty("rid").GetString()}, entradas {release.GetProperty("sourceSha256").GetString()})";
    }

    private static int RunContentValidation(string[] args)
    {
        if (args.Length > 2
            || (args.Length == 2 && (string.IsNullOrWhiteSpace(args[1])
                || args[1].StartsWith("--", StringComparison.Ordinal))))
        {
            WriteUsage();
            return 2;
        }

        string contentRoot = args.Length == 2 ? args[1] : AppContext.BaseDirectory;
        return ContentValidationCommand.Run(contentRoot, Console.Out, Console.Error);
    }

    private static bool sceneCycleOverlap(string? directory) => false;

    private static void WriteUsage()
    {
        Console.Error.WriteLine("Uso: CCChaos.Game [--frames N | --scene-cycles N | --profile N | --profile-arena N | --profile-atmosphere N] [--save-directory <diretório absoluto>]");
        Console.Error.WriteLine("     Captura diagnóstica: --frames N --capture <pasta absoluta> [--preview-area <id>] [--preview-season 0–3] [--preview-weather sunny|rain|wind|storm|snow] [--preview-hour 6–25] [--preview-position <x,y>]");
        Console.Error.WriteLine("     CCChaos.Game --combat-demo --save-directory <diretório absoluto isolado>");
        Console.Error.WriteLine("     CCChaos.Game [--save-root <raiz absoluta> | --save-directory <slot absoluto> | --personal]");
        Console.Error.WriteLine("     CCChaos.Game (--title-profile 1800–36000 | --title-cycles 100–1000) --save-root <raiz vazia> [--title-capture <pasta>]");
        Console.Error.WriteLine("     CCChaos.Game --title-reopen --save-root <raiz criada pelo roteiro de título> [--title-advance-fixture]");
        Console.Error.WriteLine("     CCChaos.Game --player-menu-tour --save-root <raiz vazia> [--title-capture <pasta>]");
        Console.Error.WriteLine("     CCChaos.Game --version | --data-root");
        Console.Error.WriteLine("     CCChaos.Game --validate-content [<diretório de conteúdo>]");
        Console.Error.WriteLine("Perfil: 1800–36000 frames.");
    }
}
