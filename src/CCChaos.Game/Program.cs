using System.Reflection;
using System.Globalization;
using System.Text.Json;
using CCChaos.Game.ContentValidation;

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
            string? phase28CaptureDirectory = null;
            string? phase29bCaptureDirectory = null;
            string? phase30CaptureDirectory = null;
            string? phase31CaptureDirectory = null;
            int? titleProfile = null;
            bool playerMenuTour = false;
            int? titleCycles = null;
            bool personal = false;
            bool developerTools = false;
            bool combatDemo = false;
            bool titleReopen = false;
            bool titleAdvanceFixture = false;
            bool profileArena = false;
            bool profileAtmosphere = false;
            int? seasonPreview = null;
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
                if (args[i] == "--dev-tools" && !developerTools)
                {
                    developerTools = true;
                    i--;
                    continue;
                }
                if (args[i] == "--combat-demo" && !combatDemo)
                {
                    combatDemo = true;
                    i--;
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
                if (i + 1 < args.Length && args[i] == "--phase28-capture" && phase28CaptureDirectory is null
                    && Path.IsPathFullyQualified(args[i + 1]))
                {
                    phase28CaptureDirectory = Path.GetFullPath(args[i + 1]);
                    continue;
                }
                if (i + 1 < args.Length && args[i] == "--phase29b-capture" && phase29bCaptureDirectory is null
                    && Path.IsPathFullyQualified(args[i + 1]))
                {
                    phase29bCaptureDirectory = Path.GetFullPath(args[i + 1]);
                    continue;
                }
                if (i + 1 < args.Length && args[i] == "--phase30-capture" && phase30CaptureDirectory is null
                    && Path.IsPathFullyQualified(args[i + 1]))
                {
                    phase30CaptureDirectory = Path.GetFullPath(args[i + 1]);
                    continue;
                }
                if (i + 1 < args.Length && args[i] == "--phase31-capture" && phase31CaptureDirectory is null
                    && Path.IsPathFullyQualified(args[i + 1]))
                {
                    phase31CaptureDirectory = Path.GetFullPath(args[i + 1]);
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

            bool direct = frameLimit.HasValue || sceneCycles.HasValue || profileFrames.HasValue || combatDemo;
            bool titleDiagnostic = titleProfile.HasValue || titleCycles.HasValue || titleReopen || playerMenuTour;
            string? phase28CaptureStore = null;
            if (phase28CaptureDirectory is not null)
            {
                bool conflict = personal || developerTools || saveDirectory is not null || saveRoot is not null
                    || frameLimit.HasValue || sceneCycles.HasValue || profileFrames.HasValue
                    || titleProfile.HasValue || titleCycles.HasValue || titleReopen || playerMenuTour
                    || titleAdvanceFixture || titleCaptureDirectory is not null || combatDemo
                    || seasonPreview.HasValue || phase29bCaptureDirectory is not null
                    || phase30CaptureDirectory is not null || phase31CaptureDirectory is not null;
                if (conflict)
                {
                    Console.Error.WriteLine("--phase28-capture usa apenas um save temporário isolado e não combina com saves, perfis, título, combate, temporada ou --personal/--dev-tools.");
                    return 2;
                }
                if (File.Exists(phase28CaptureDirectory)
                    || Directory.Exists(phase28CaptureDirectory)
                        && Directory.EnumerateFileSystemEntries(phase28CaptureDirectory).Any())
                {
                    Console.Error.WriteLine("O diretório de --phase28-capture precisa estar ausente ou vazio; capturas existentes não são sobrescritas.");
                    return 2;
                }
                try
                {
                    Directory.CreateDirectory(phase28CaptureDirectory);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
                {
                    Console.Error.WriteLine($"Não foi possível preparar o diretório de capturas: {exception.Message}");
                    return 2;
                }
                phase28CaptureStore = CreatePhase28CaptureStoragePath();
                direct = true;
                titleDiagnostic = false;
            }
            string? phase29bCaptureStore = null;
            if (phase29bCaptureDirectory is not null)
            {
                bool conflict = personal || developerTools || saveDirectory is not null || saveRoot is not null
                    || frameLimit.HasValue || sceneCycles.HasValue || profileFrames.HasValue
                    || titleProfile.HasValue || titleCycles.HasValue || titleReopen || playerMenuTour
                    || titleAdvanceFixture || titleCaptureDirectory is not null || combatDemo
                    || seasonPreview.HasValue || phase28CaptureDirectory is not null
                    || phase30CaptureDirectory is not null || phase31CaptureDirectory is not null;
                if (conflict)
                {
                    Console.Error.WriteLine("--phase29b-capture usa apenas um save temporário isolado e não combina com saves, perfis, título, combate, temporada, --phase28-capture, --phase30-capture, --phase31-capture ou --personal/--dev-tools.");
                    return 2;
                }
                if (File.Exists(phase29bCaptureDirectory)
                    || Directory.Exists(phase29bCaptureDirectory)
                        && Directory.EnumerateFileSystemEntries(phase29bCaptureDirectory).Any())
                {
                    Console.Error.WriteLine("O diretório de --phase29b-capture precisa estar ausente ou vazio; capturas existentes não são sobrescritas.");
                    return 2;
                }
                try
                {
                    Directory.CreateDirectory(phase29bCaptureDirectory);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
                {
                    Console.Error.WriteLine($"Não foi possível preparar o diretório de capturas: {exception.Message}");
                    return 2;
                }
                phase29bCaptureStore = CreatePhase29bCaptureStoragePath();
                direct = true;
                titleDiagnostic = false;
            }
            string? phase30CaptureStore = null;
            if (phase30CaptureDirectory is not null)
            {
                bool conflict = personal || developerTools || saveDirectory is not null || saveRoot is not null
                    || frameLimit.HasValue || sceneCycles.HasValue || profileFrames.HasValue
                    || titleProfile.HasValue || titleCycles.HasValue || titleReopen || playerMenuTour
                    || titleAdvanceFixture || titleCaptureDirectory is not null || combatDemo
                    || seasonPreview.HasValue || phase28CaptureDirectory is not null
                    || phase29bCaptureDirectory is not null || phase31CaptureDirectory is not null;
                if (conflict)
                {
                    Console.Error.WriteLine("--phase30-capture usa apenas um save temporário isolado e não combina com saves, perfis, título, combate, temporada, --phase28-capture, --phase29b-capture, --phase31-capture ou --personal/--dev-tools.");
                    return 2;
                }
                if (File.Exists(phase30CaptureDirectory)
                    || Directory.Exists(phase30CaptureDirectory)
                        && Directory.EnumerateFileSystemEntries(phase30CaptureDirectory).Any())
                {
                    Console.Error.WriteLine("O diretório de --phase30-capture precisa estar ausente ou vazio; capturas existentes não são sobrescritas.");
                    return 2;
                }
                try
                {
                    Directory.CreateDirectory(phase30CaptureDirectory);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
                {
                    Console.Error.WriteLine($"Não foi possível preparar o diretório de capturas: {exception.Message}");
                    return 2;
                }
                phase30CaptureStore = CreatePhase30CaptureStoragePath();
                direct = true;
                titleDiagnostic = false;
            }
            string? phase31CaptureStore = null;
            if (phase31CaptureDirectory is not null)
            {
                bool conflict = personal || developerTools || saveDirectory is not null || saveRoot is not null
                    || frameLimit.HasValue || sceneCycles.HasValue || profileFrames.HasValue
                    || titleProfile.HasValue || titleCycles.HasValue || titleReopen || playerMenuTour
                    || titleAdvanceFixture || titleCaptureDirectory is not null || combatDemo
                    || seasonPreview.HasValue || phase28CaptureDirectory is not null
                    || phase29bCaptureDirectory is not null || phase30CaptureDirectory is not null;
                if (conflict)
                {
                    Console.Error.WriteLine("--phase31-capture usa apenas um save temporário isolado e não combina com saves, perfis, título, combate, temporada, --phase28-capture, --phase29b-capture, --phase30-capture ou --personal/--dev-tools.");
                    return 2;
                }
                if (File.Exists(phase31CaptureDirectory)
                    || Directory.Exists(phase31CaptureDirectory)
                        && Directory.EnumerateFileSystemEntries(phase31CaptureDirectory).Any())
                {
                    Console.Error.WriteLine("O diretório de --phase31-capture precisa estar ausente ou vazio; capturas existentes não são sobrescritas.");
                    return 2;
                }
                try
                {
                    Directory.CreateDirectory(phase31CaptureDirectory);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
                {
                    Console.Error.WriteLine($"Não foi possível preparar o diretório de capturas: {exception.Message}");
                    return 2;
                }
                phase31CaptureStore = CreatePhase31CaptureStoragePath();
                direct = true;
                titleDiagnostic = false;
            }
            if (developerTools && personal)
            {
                Console.Error.WriteLine("--dev-tools não pode usar --personal; use o sandbox isolado ou um --save-root dedicado.");
                return 2;
            }
            if (developerTools && saveRoot is not null
                && (IsPersonalStorageRoot(saveRoot) || HasLinkAncestor(saveRoot)))
            {
                Console.Error.WriteLine("--dev-tools bloqueia a raiz pessoal/de distribuição e caminhos com symlink; escolha um --save-root de desenvolvimento direto.");
                return 2;
            }
            if (developerTools && saveDirectory is not null
                && (!IsUnderDirectory(Path.GetTempPath(), saveDirectory) || IsPersonalStorageRoot(saveDirectory)
                    || HasLinkAncestor(saveDirectory)))
            {
                Console.Error.WriteLine("Com --dev-tools, --save-directory precisa estar em uma pasta temporária isolada e fora do armazenamento pessoal; use --save-root para um sandbox nomeado.");
                return 2;
            }
            if (developerTools && saveDirectory is null && saveRoot is null)
            {
                string sandbox = CreateDeveloperSandboxPath();
                if (direct) saveDirectory = sandbox;
                else saveRoot = sandbox;
            }
            if (developerTools && saveDirectory is not null && Directory.Exists(saveDirectory)
                && Directory.EnumerateFileSystemEntries(saveDirectory).Any())
            {
                Console.Error.WriteLine("O diretório explícito de --dev-tools precisa estar vazio; não será reutilizado um save existente.");
                return 2;
            }

            if (seasonPreview.HasValue && !profileAtmosphere)
            {
                WriteUsage();
                return 2;
            }
            if ((profileArena || profileAtmosphere) && (saveDirectory is null || File.Exists(Path.Combine(saveDirectory, "save.json"))))
            {
                Console.Error.WriteLine("O perfil que grava save exige um diretório absoluto isolado sem save.json em --save-directory.");
                return 2;
            }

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
            if (phase28CaptureStore is not null)
                directory = phase28CaptureStore;
            if (phase29bCaptureStore is not null)
                directory = phase29bCaptureStore;
            if (phase30CaptureStore is not null)
                directory = phase30CaptureStore;
            if (phase31CaptureStore is not null)
                directory = phase31CaptureStore;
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
            if (developerTools)
                Console.WriteLine($"Developer Tools habilitado; sandbox isolado: {directory ?? "temporário"}.");
            using (var game = new DemoGame(configuration, frameLimit, sceneCycles, inputSource: profile,
                storageLocation: storage, performanceRun: profile, profiles: profiles, titleDiagnostics: titleRun,
                combatDemo: combatDemo, developerToolsEnabled: developerTools,
                phase28CaptureDirectory: phase28CaptureDirectory,
                phase29bCaptureDirectory: phase29bCaptureDirectory,
                phase30CaptureDirectory: phase30CaptureDirectory,
                phase31CaptureDirectory: phase31CaptureDirectory))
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
            if (phase28CaptureDirectory is not null)
            {
                if (draws != 15 || updates < 15)
                {
                    Console.Error.WriteLine("As 15 capturas da Fase 28 não foram concluídas.");
                    return 1;
                }
                Console.WriteLine($"Capturas Phase 28 gravadas em: {phase28CaptureDirectory}");
            }
            if (phase29bCaptureDirectory is not null)
            {
                if (draws != 8 || updates < 8)
                {
                    Console.Error.WriteLine("As 8 capturas da Fase 29-B não foram concluídas.");
                    return 1;
                }
                Console.WriteLine($"Capturas Phase 29-B gravadas em: {phase29bCaptureDirectory}");
            }
            if (phase30CaptureDirectory is not null)
            {
                if (draws != 9 || updates < 9)
                {
                    Console.Error.WriteLine("As 9 capturas da Fase 30 não foram concluídas.");
                    return 1;
                }
                Console.WriteLine($"Capturas Phase 30 gravadas em: {phase30CaptureDirectory}");
            }
            if (phase31CaptureDirectory is not null)
            {
                if (draws != 12 || updates < 12)
                {
                    Console.Error.WriteLine("As 12 capturas da Fase 31 não foram concluídas.");
                    return 1;
                }
                Console.WriteLine($"Capturas Phase 31 gravadas em: {phase31CaptureDirectory}");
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

    private static string CreateDeveloperSandboxPath()
    {
        string temporary = Path.GetTempPath();
        if (IsPersonalStorageRoot(temporary)) temporary = Path.GetFullPath("/tmp");
        string path = Path.Combine(temporary, $"ccchaos-devtools-{Environment.ProcessId}-{Guid.NewGuid():N}");
        if (IsPersonalStorageRoot(path)) throw new IOException("Não há diretório temporário separado dos saves pessoais.");
        return path;
    }

    private static string CreatePhase28CaptureStoragePath()
    {
        string temporary = Path.GetTempPath();
        if (IsPersonalStorageRoot(temporary)) temporary = "/tmp";
        string path = Path.Combine(temporary, $"ccchaos-phase28-{Environment.ProcessId}-{Guid.NewGuid():N}");
        if (IsPersonalStorageRoot(path))
            throw new IOException("Não há diretório temporário isolado dos saves pessoais.");
        return path;
    }

    private static string CreatePhase29bCaptureStoragePath()
    {
        string temporary = Path.GetTempPath();
        if (IsPersonalStorageRoot(temporary)) temporary = "/tmp";
        string path = Path.Combine(temporary, $"ccchaos-phase29b-{Environment.ProcessId}-{Guid.NewGuid():N}");
        if (IsPersonalStorageRoot(path))
            throw new IOException("Não há diretório temporário isolado dos saves pessoais.");
        return path;
    }

    private static string CreatePhase30CaptureStoragePath()
    {
        string temporary = Path.GetTempPath();
        if (IsPersonalStorageRoot(temporary)) temporary = "/tmp";
        string path = Path.Combine(temporary, $"ccchaos-phase30-{Environment.ProcessId}-{Guid.NewGuid():N}");
        if (IsPersonalStorageRoot(path))
            throw new IOException("Não há diretório temporário isolado dos saves pessoais.");
        return path;
    }

    private static string CreatePhase31CaptureStoragePath()
    {
        string temporary = Path.GetTempPath();
        if (IsPersonalStorageRoot(temporary)) temporary = "/tmp";
        string path = Path.Combine(temporary, $"ccchaos-phase31-{Environment.ProcessId}-{Guid.NewGuid():N}");
        if (IsPersonalStorageRoot(path))
            throw new IOException("Não há diretório temporário isolado dos saves pessoais.");
        return path;
    }

    private static bool IsPersonalStorageRoot(string path)
    {
        string full = Path.GetFullPath(path);
        return IsSameOrInside(new DesktopStorageLocation().DirectoryPath, full)
            || IsSameOrInside(DesktopStorageLocation.ForDistribution().DirectoryPath, full);
    }

    private static bool HasLinkAncestor(string path)
    {
        for (DirectoryInfo? directory = new(Path.GetFullPath(path)); directory is not null; directory = directory.Parent)
        {
            if (directory.Exists && (directory.Attributes & FileAttributes.ReparsePoint) != 0) return true;
        }
        return false;
    }

    private static bool IsUnderDirectory(string parent, string path) =>
        IsSameOrInside(Path.GetFullPath(parent), Path.GetFullPath(path));

    private static bool IsSameOrInside(string parent, string candidate)
    {
        string relative = Path.GetRelativePath(parent, candidate);
        StringComparison comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        return string.Equals(relative, ".", comparison) || (!Path.IsPathRooted(relative)
            && !string.Equals(relative, "..", comparison)
            && !relative.StartsWith(".." + Path.DirectorySeparatorChar, comparison));
    }

    private static void WriteUsage()
    {
        Console.Error.WriteLine("Uso: CCChaos.Game [--frames N | --scene-cycles N | --profile N | --profile-arena N | --profile-atmosphere N] [--preview-season 0–3] [--save-directory <diretório absoluto>]");
        Console.Error.WriteLine("     CCChaos.Game --combat-demo --save-directory <diretório absoluto isolado>");
        Console.Error.WriteLine("     CCChaos.Game [--dev-tools] [--save-root <raiz sandbox>] (I abre o painel; sandbox temporário é padrão)");
        Console.Error.WriteLine("     CCChaos.Game [--save-root <raiz absoluta> | --save-directory <slot absoluto> | --personal]");
        Console.Error.WriteLine("     CCChaos.Game (--title-profile 1800–36000 | --title-cycles 100–1000) --save-root <raiz vazia> [--title-capture <pasta>]");
        Console.Error.WriteLine("     CCChaos.Game --title-reopen --save-root <raiz criada pelo roteiro de título> [--title-advance-fixture]");
        Console.Error.WriteLine("     CCChaos.Game --player-menu-tour --save-root <raiz vazia> [--title-capture <pasta>]");
        Console.Error.WriteLine("     CCChaos.Game --phase28-capture <diretório absoluto novo/vazio>");
        Console.Error.WriteLine("     CCChaos.Game --phase29b-capture <diretório absoluto novo/vazio>");
        Console.Error.WriteLine("     CCChaos.Game --phase30-capture <diretório absoluto novo/vazio>");
        Console.Error.WriteLine("     CCChaos.Game --phase31-capture <diretório absoluto novo/vazio>");
        Console.Error.WriteLine("     CCChaos.Game --version | --data-root");
        Console.Error.WriteLine("     CCChaos.Game --validate-content [<diretório de conteúdo>]");
        Console.Error.WriteLine("Perfil: 1800–36000 frames.");
    }
}
