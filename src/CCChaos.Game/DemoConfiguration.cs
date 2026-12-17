using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using CCChaos.Engine;
using CCChaos.Engine.Input;
using CCChaos.Engine.Rendering;
using Microsoft.Xna.Framework.Input;

namespace CCChaos.Game;

internal sealed class DemoConfiguration
{
    public required WindowSettings Window { get; init; }
    public required RenderingSettings Rendering { get; init; }
    public required int TileSize { get; init; }
    public required float CameraSpeed { get; init; }
    public required float PlayerSpeed { get; init; }
    public required float RunSpeedMultiplier { get; init; }
    public required float InteractionRange { get; init; }
    public required float InteractionResponseSeconds { get; init; }
    public required string[] MapFiles { get; init; }
    public required string InitialSpawn { get; init; }
    public required Dictionary<DemoAction, Keys[]> Bindings { get; init; }
    public required Dictionary<DemoAction, MouseButton> MouseBindings { get; init; }
    public required DemoText Text { get; init; }
    public required DemoAudioSettings Audio { get; init; }
    public int WorldZoomPercent { get; init; } = 100;
    public int UiScalePercent { get; init; } = 100;
    public int WorldParticleCapacity { get; init; } = 512;
    public int AtmosphereParticleCapacity { get; init; } = 256;
    public bool DiagnosticsVisible { get; init; } = true;
    public bool LogDiagnostics { get; init; } = true;

    public static DemoConfiguration Load()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Content", "Data", "settings.json");
        using FileStream stream = File.OpenRead(path);
        return Read(stream);
    }

    /// <summary>Consome JSON sem exigir gráficos; reutilizável pela validação headless.</summary>
    internal static DemoConfiguration Read(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        };
        options.Converters.Add(new JsonStringEnumConverter<ScalingMode>(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
        options.Converters.Add(new JsonStringEnumConverter<DemoAction>(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
        options.Converters.Add(new JsonStringEnumConverter<Keys>(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
        options.Converters.Add(new JsonStringEnumConverter<MouseButton>(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
        DemoConfiguration configuration = JsonSerializer.Deserialize<DemoConfiguration>(stream, options)
            ?? throw new JsonException("O arquivo de configuração está vazio.");
        ArgumentNullException.ThrowIfNull(configuration.Window);
        ArgumentNullException.ThrowIfNull(configuration.Rendering);
        ArgumentNullException.ThrowIfNull(configuration.Text);
        configuration.Window.Validate();
        configuration.Rendering.Validate();
        if (configuration.Window.Width < configuration.Rendering.InternalWidth
            || configuration.Window.Height < configuration.Rendering.InternalHeight)
        {
            throw new JsonException("A janela inicial deve comportar a resolução interna.");
        }

        if (configuration.TileSize <= 0
            || configuration.TileSize > Math.Min(configuration.Rendering.InternalWidth, configuration.Rendering.InternalHeight))
        {
            throw new JsonException("O tamanho de tile deve ser positivo e caber na resolução interna.");
        }

        if (configuration.WorldParticleCapacity is < 1 or > 4096
            || configuration.AtmosphereParticleCapacity is < 1 or > 4096)
            throw new JsonException("As capacidades de partículas devem estar entre 1 e 4096.");

        if (configuration.WorldZoomPercent is < 75 or > 200 || configuration.WorldZoomPercent % 5 != 0)
        {
            throw new JsonException("worldZoomPercent deve estar entre 75 e 200, em passos de 5.");
        }
        if (!DemoUiScale.IsValid(configuration.UiScalePercent))
        {
            throw new JsonException("uiScalePercent deve estar entre 75 e 150, em passos de 5.");
        }
        if (!float.IsFinite(configuration.CameraSpeed) || configuration.CameraSpeed <= 0)
        {
            throw new JsonException("A velocidade da câmera deve ser finita e positiva.");
        }
        if (!float.IsFinite(configuration.PlayerSpeed) || configuration.PlayerSpeed <= 0)
        {
            throw new JsonException("A velocidade do personagem deve ser finita e positiva.");
        }
        if (!float.IsFinite(configuration.RunSpeedMultiplier) || configuration.RunSpeedMultiplier <= 0)
        {
            throw new JsonException("runSpeedMultiplier deve ser finito e positivo.");
        }
        KeyboardInputSource<DemoAction>.ValidateBindings(configuration.Bindings);
        MouseInputSource<DemoAction>.ValidateBindings(configuration.MouseBindings);
        if (!float.IsFinite(configuration.InteractionRange) || configuration.InteractionRange < 0
            || !float.IsFinite(configuration.InteractionResponseSeconds) || configuration.InteractionResponseSeconds <= 0)
            throw new JsonException("interactionRange deve ser finito/não negativo e interactionResponseSeconds finito/positivo.");
        try
        {
            if (TimeSpan.FromSeconds(configuration.InteractionResponseSeconds) <= TimeSpan.Zero)
                throw new JsonException("interactionResponseSeconds é pequeno demais para TimeSpan.");
        }
        catch (OverflowException exception)
        {
            throw new JsonException("interactionResponseSeconds excede TimeSpan.", exception);
        }
        // A enumeração cobre automaticamente ações novas; toda ação precisa de binding de teclado ou mouse.
        foreach (DemoAction action in Enum.GetValues<DemoAction>())
        {
            if (!configuration.Bindings.ContainsKey(action) && !configuration.MouseBindings.ContainsKey(action))
                throw new JsonException($"Falta o binding da ação {action}.");
        }
        configuration.Text.Validate();
        ArgumentNullException.ThrowIfNull(configuration.Audio);
        configuration.Audio.Validate();
        if (configuration.MapFiles is null || configuration.MapFiles.Length != configuration.Text.SceneNames.Length
            || Array.Exists(configuration.MapFiles, string.IsNullOrWhiteSpace) || string.IsNullOrWhiteSpace(configuration.InitialSpawn))
            throw new JsonException("mapFiles deve corresponder a text.sceneNames e initialSpawn deve ser válido.");
        return configuration;
    }
}

internal sealed class DemoText
{
    public required string Heading { get; init; }
    public required string Instructions { get; init; }
    public required string WarmingUp { get; init; }
    public required string DiagnosticsFormat { get; init; }
    public required string IntegerScaleLabel { get; init; }
    public required string FitScaleLabel { get; init; }
    public required string FollowCameraLabel { get; init; }
    public required string FreeCameraLabel { get; init; }
    public required string[] SceneNames { get; init; }
    public required string[] SeasonNames { get; init; }
    public required string DateFormat { get; init; }
    public required string CalendarFormat { get; init; }
    public required string InteractionHint { get; init; }
    public required string NoInteractionHint { get; init; }
    public required string TargetInspectionFormat { get; init; }
    public required string PlacedObjectIdentityFormat { get; init; }
    public required string NoTargetLabel { get; init; }
    public required string DialogueAdvanceHint { get; init; }
    public required string DialogueCloseHint { get; init; }
    public required string DialoguePageFormat { get; init; }
    public required string DialogueReleaseHint { get; init; }
    public required string AudioFormat { get; init; }
    public required string AudioActive { get; init; }
    public required string AudioMuted { get; init; }
    public required string AudioUnavailable { get; init; }
    public required string SaveSucceeded { get; init; }
    public required string SaveFailed { get; init; }
    public required string LoadSucceeded { get; init; }
    public required string SaveMissing { get; init; }
    public required string SaveInvalid { get; init; }
    public required string SaveUnsupported { get; init; }
    public required string SaveReadFailed { get; init; }
    public required string SimulationBoundaryReached { get; init; }
    public required string TemporalMarkerPending { get; init; }
    public required string TemporalMarkerReached { get; init; }
    public required string TemporalMarkerNotification { get; init; }
    public required string FarmingDayNotification { get; init; }
    public required string SleepHint { get; init; }
    public required string SleepPromptTitle { get; init; }
    public required string SleepPromptHint { get; init; }
    public required string UiScaleLabel { get; init; }
    public required string DiagnosticsToggleOn { get; init; }
    public required string DiagnosticsToggleOff { get; init; }
    public required string SleepSucceeded { get; init; }
    public required string CollapseSucceeded { get; init; }

    public void Validate()
    {
        foreach (string value in new[] { Heading, Instructions, WarmingUp, DiagnosticsFormat, IntegerScaleLabel, FitScaleLabel,
            FollowCameraLabel, FreeCameraLabel, InteractionHint, NoInteractionHint, TargetInspectionFormat,
            PlacedObjectIdentityFormat, NoTargetLabel,
            DialogueAdvanceHint, DialogueCloseHint, DialoguePageFormat, DialogueReleaseHint,
            AudioFormat, AudioActive, AudioMuted, AudioUnavailable, SaveSucceeded, SaveFailed,
            LoadSucceeded, SaveMissing, SaveInvalid, SaveUnsupported, SaveReadFailed, SimulationBoundaryReached,
            TemporalMarkerPending, TemporalMarkerReached, TemporalMarkerNotification, FarmingDayNotification,
            DateFormat, CalendarFormat, SleepHint, SleepPromptTitle, SleepPromptHint, SleepSucceeded,
            CollapseSucceeded, UiScaleLabel, DiagnosticsToggleOn, DiagnosticsToggleOff })
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new JsonException("Os textos da demonstração não podem ser vazios.");
            }
        }
        if (SceneNames is null || SceneNames.Length < 2 || Array.Exists(SceneNames, string.IsNullOrWhiteSpace))
            throw new JsonException("A demonstração precisa de ao menos dois nomes de cenas válidos.");
        if (SeasonNames is null || SeasonNames.Length != 4 || Array.Exists(SeasonNames, string.IsNullOrWhiteSpace))
            throw new JsonException("São necessários quatro nomes de estação válidos.");

        // Rejeita placeholders inválidos antes de abrir uma janela.
        _ = string.Format(CultureInfo.InvariantCulture, DateFormat, SeasonNames[0], 1, 1);
        _ = string.Format(CultureInfo.InvariantCulture, CalendarFormat, SeasonNames[0], "06:00");
        _ = string.Format(CultureInfo.InvariantCulture, DiagnosticsFormat,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, "", "", 0, 0, 0, "", 0);
        _ = string.Format(CultureInfo.InvariantCulture, TargetInspectionFormat, 0, 0, "", "", "");
        _ = string.Format(CultureInfo.InvariantCulture, PlacedObjectIdentityFormat, "", "");
        _ = string.Format(CultureInfo.InvariantCulture, DialoguePageFormat, 1, 1);
        _ = string.Format(CultureInfo.InvariantCulture, AudioFormat, 0f, 0f, AudioActive);
        _ = string.Format(CultureInfo.InvariantCulture, FarmingDayNotification, 1);
    }
}
