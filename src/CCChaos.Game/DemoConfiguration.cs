using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using CCChaos.Engine;

namespace CCChaos.Game;

internal sealed class DemoConfiguration
{
    public required WindowSettings Window { get; init; }
    public required DemoText Text { get; init; }
    public bool DiagnosticsVisible { get; init; } = true;
    public bool LogDiagnostics { get; init; } = true;

    public static DemoConfiguration Load()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Data", "settings.json");
        using FileStream stream = File.OpenRead(path);
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        };
        DemoConfiguration configuration = JsonSerializer.Deserialize<DemoConfiguration>(stream, options)
            ?? throw new JsonException("O arquivo de configuração está vazio.");
        ArgumentNullException.ThrowIfNull(configuration.Window);
        ArgumentNullException.ThrowIfNull(configuration.Text);
        configuration.Window.Validate();
        configuration.Text.Validate();
        return configuration;
    }
}

internal sealed class DemoText
{
    public required string Heading { get; init; }
    public required string Instructions { get; init; }
    public required string WarmingUp { get; init; }
    public required string DiagnosticsFormat { get; init; }

    public void Validate()
    {
        foreach (string value in new[] { Heading, Instructions, WarmingUp, DiagnosticsFormat })
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new JsonException("Os textos da demonstração não podem ser vazios.");
            }
        }

        // Rejeita placeholders inválidos antes de abrir uma janela.
        _ = string.Format(CultureInfo.InvariantCulture, DiagnosticsFormat, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
    }
}
