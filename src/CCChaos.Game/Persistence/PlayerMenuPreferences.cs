using System.Text.Json.Serialization;
using CCChaos.Engine.Rendering;

namespace CCChaos.Game;

/// <summary>Preferências do catálogo local. Saves de mundo continuam aceitando o áudio legado.</summary>
internal sealed record PlayerMenuPreferences(int UiScale, int Zoom, ScalingMode Presentation,
    bool Hints, bool Flashes, int SnowOpacity, DemoAudioSettings? Audio)
{
    [JsonIgnore]
    public bool IsValid => UiScale is >= 75 and <= 150 && UiScale % 5 == 0
        && Zoom is >= 75 and <= 200 && Zoom % 5 == 0 && Enum.IsDefined(Presentation)
        && SnowOpacity is >= 0 and <= 100 && (Audio is null
            || Audio.MusicVolume is >= 0 and <= 1 && Audio.EffectsVolume is >= 0 and <= 1);
}
