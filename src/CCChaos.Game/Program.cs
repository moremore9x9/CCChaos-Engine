using System.Globalization;
using System.Text.Json;

namespace CCChaos.Game;

internal static class Program
{
    public static int Main(string[] args)
    {
        try
        {
            int? frameLimit = null;
            int? sceneCycles = null;
            int? profileFrames = null;
            string? saveDirectory = null;
            for (int i = 0; i < args.Length; i += 2)
            {
                if (i + 1 < args.Length && args[i] == "--save-directory" && saveDirectory is null
                    && Path.IsPathFullyQualified(args[i + 1]))
                {
                    saveDirectory = args[i + 1];
                    continue;
                }
                if (i + 1 >= args.Length || (args[i] != "--frames" && args[i] != "--scene-cycles" && args[i] != "--profile")
                    || frameLimit.HasValue || sceneCycles.HasValue || profileFrames.HasValue
                    || !int.TryParse(args[i + 1], NumberStyles.None, CultureInfo.InvariantCulture, out int value) || value <= 0)
                {
                    Console.Error.WriteLine("Uso: CCChaos.Game [--frames N | --scene-cycles N | --profile N] [--save-directory <diretório absoluto>]; profile: 1800–36000 frames.");
                    return 2;
                }
                if (args[i] == "--frames") frameLimit = value;
                else if (args[i] == "--scene-cycles") sceneCycles = value;
                else
                {
                    if (value is < 1800 or > 36000) { Console.Error.WriteLine("profile requer 1800–36000 frames."); return 2; }
                    profileFrames = value;
                }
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
            DemoPerformanceRun? profile = profileFrames.HasValue ? new DemoPerformanceRun(profileFrames.Value) : null;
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
}
