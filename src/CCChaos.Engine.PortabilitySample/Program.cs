namespace CCChaos.Engine.PortabilitySample;

public sealed record SampleGameOptions(int? FrameLimit, string SaveDirectory, string? CapturePath)
{
    public bool Scripted => FrameLimit.HasValue;
}

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (!TryParse(args, out SampleGameOptions? options, out string? error))
        {
            Console.Error.WriteLine(error);
            return 2;
        }
        if (options is null)
        {
            Console.WriteLine($"{SampleRules.Identity} {SampleRules.Version}");
            Console.WriteLine("Amostra independente de portabilidade da CCChaos.Engine; não referencia CCChaos.Game.");
            return 0;
        }

        try
        {
            using var game = new PortabilitySampleGame(options);
            game.Run();
            return game.ExitCode;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"ERRO: {exception.Message}");
            return 1;
        }
    }

    private static bool TryParse(string[] args, out SampleGameOptions? options, out string? error)
    {
        options = null;
        error = null;
        int? frames = null;
        string? saveDirectory = null;
        string? capturePath = null;
        for (int index = 0; index < args.Length; index++)
        {
            string argument = args[index];
            switch (argument)
            {
                case "--version":
                    if (args.Length != 1)
                    {
                        error = "--version não combina com outros argumentos.";
                        return false;
                    }
                    return true;
                case "--frames":
                    if (!TryNext(args, ref index, argument, out string? framesValue, out error)
                        || !int.TryParse(framesValue, out int parsedFrames) || parsedFrames <= 0)
                    {
                        error ??= "--frames exige um inteiro positivo.";
                        return false;
                    }
                    frames = parsedFrames;
                    break;
                case "--save-directory":
                    if (!TryNext(args, ref index, argument, out string? directory, out error)) return false;
                    if (!Path.IsPathFullyQualified(directory))
                    {
                        error = "--save-directory exige um caminho absoluto.";
                        return false;
                    }
                    saveDirectory = directory;
                    break;
                case "--capture":
                    if (!TryNext(args, ref index, argument, out string? capture, out error)) return false;
                    if (!Path.IsPathFullyQualified(capture))
                    {
                        error = "--capture exige um caminho absoluto.";
                        return false;
                    }
                    capturePath = capture;
                    break;
                default:
                    error = $"Argumento desconhecido: {argument}";
                    return false;
            }
        }
        saveDirectory ??= Path.Combine(Path.GetTempPath(), "ccchaos-portability-sample");
        options = new SampleGameOptions(frames, saveDirectory, capturePath);
        return true;
    }

    private static bool TryNext(string[] args, ref int index, string option, out string value, out string? error)
    {
        value = string.Empty;
        error = null;
        if (index + 1 >= args.Length)
        {
            error = $"{option} exige um valor.";
            return false;
        }
        value = args[++index];
        return true;
    }
}
