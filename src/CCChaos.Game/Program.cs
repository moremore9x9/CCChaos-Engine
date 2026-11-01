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
            if (args.Length != 0)
            {
                if (args.Length != 2 || (args[0] != "--frames" && args[0] != "--scene-cycles")
                    || !int.TryParse(args[1], NumberStyles.None, CultureInfo.InvariantCulture, out int value)
                    || value <= 0)
                {
                    Console.Error.WriteLine("Uso: CCChaos.Game [--frames <inteiro positivo> | --scene-cycles <inteiro positivo>]");
                    return 2;
                }

                if (args[0] == "--frames") frameLimit = value;
                else sceneCycles = value;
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
            using (var game = new DemoGame(configuration, frameLimit, sceneCycles))
            {
                game.Run();
                draws = game.DrawCount;
                updates = game.UpdateCount;
                sceneCheckCompleted = game.SceneCheckCompleted;
            }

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
