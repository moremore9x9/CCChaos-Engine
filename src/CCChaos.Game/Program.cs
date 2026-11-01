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
            if (args.Length != 0)
            {
                if (args.Length != 2 || args[0] != "--frames"
                    || !int.TryParse(args[1], NumberStyles.None, CultureInfo.InvariantCulture, out int value)
                    || value <= 0)
                {
                    Console.Error.WriteLine("Uso: CCChaos.Game [--frames <inteiro positivo>]");
                    return 2;
                }

                frameLimit = value;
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
            using (var game = new DemoGame(configuration, frameLimit))
            {
                game.Run();
                draws = game.DrawCount;
                updates = game.UpdateCount;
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
