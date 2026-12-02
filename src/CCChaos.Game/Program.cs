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
            if (args.Length > 0 && args[0] == "--validate-content")
                return RunContentValidation(args);

            int? frameLimit = null;
            int? sceneCycles = null;
            int? profileFrames = null;
            string? saveDirectory = null;
            bool profileArena = false;
            bool profileAtmosphere = false;
            int? seasonPreview = null;
            for (int i = 0; i < args.Length; i += 2)
            {
                if (i + 1 < args.Length && args[i] == "--save-directory" && saveDirectory is null
                    && Path.IsPathFullyQualified(args[i + 1]))
                {
                    saveDirectory = args[i + 1];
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
            using (var game = new DemoGame(configuration, frameLimit, sceneCycles, inputSource: profile,
                storageLocation: new DesktopStorageLocation(saveDirectory), performanceRun: profile))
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

    private static void WriteUsage()
    {
        Console.Error.WriteLine("Uso: CCChaos.Game [--frames N | --scene-cycles N | --profile N | --profile-arena N | --profile-atmosphere N] [--preview-season 0–3] [--save-directory <diretório absoluto>]");
        Console.Error.WriteLine("     CCChaos.Game --validate-content [<diretório de conteúdo>]");
        Console.Error.WriteLine("Perfil: 1800–36000 frames.");
    }
}
