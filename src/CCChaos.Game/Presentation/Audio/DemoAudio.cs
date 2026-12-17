using CCChaos.Engine.Audio;
using CCChaos.Game.Calendar;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;

namespace CCChaos.Game;

internal sealed record DemoAudioSettings
{
    public required float MusicVolume { get; init; }
    public required float EffectsVolume { get; init; }
    public required bool Muted { get; init; }

    public void Validate()
    {
        if (!float.IsFinite(MusicVolume) || MusicVolume is < 0 or > 1
            || !float.IsFinite(EffectsVolume) || EffectsVolume is < 0 or > 1)
            throw new ArgumentException("Volumes devem ser finitos e estar entre zero e um.");
    }
}

// Content possui os clips. Este componente possui as instâncias e mantém o mixer global intacto.
internal sealed class DemoAudio : IDisposable
{
    private readonly AudioChannel? _music;
    private readonly AudioChannel? _interaction;
    private readonly AudioChannel? _rain;
    private readonly AudioChannel? _wind;
    private AudioChannel? _weatherChannel;
    private bool _active;
    private bool _disposed;
    public bool IsAvailable => _music is not null;
    public bool WeatherPlaying => _weatherChannel is { IsDisposed: false, State: SoundState.Playing };
    public int OwnedChannels => CountOwned(_music) + CountOwned(_interaction) + CountOwned(_rain) + CountOwned(_wind);

    private static int CountOwned(AudioChannel? channel) => channel is { IsDisposed: false } ? 1 : 0;
    public DemoAudioSettings Settings { get; private set; }

    private DemoAudio(DemoAudioSettings settings, AudioChannel? music, AudioChannel? interaction,
        AudioChannel? rain = null, AudioChannel? wind = null)
    {
        Settings = settings;
        _music = music;
        _interaction = interaction;
        _rain = rain;
        _wind = wind;
    }

    public static DemoAudio Load(ContentManager content, DemoAudioSettings settings, bool titleOnly = false)
    {
        settings.Validate();
        AudioChannel? music = null;
        AudioChannel? interaction = null;
        AudioChannel? rain = null;
        AudioChannel? wind = null;
        try
        {
            music = new AudioChannel(content.Load<SoundEffect>("Audio/Music/Music"), true, settings.Muted ? 0 : settings.MusicVolume);
            interaction = new AudioChannel(content.Load<SoundEffect>("Audio/UI/Interact"), false, settings.Muted ? 0 : settings.EffectsVolume);
            if (titleOnly) return new DemoAudio(settings, music, interaction);
            rain = new AudioChannel(content.Load<SoundEffect>("Audio/Ambience/Rain"), true,
                settings.Muted ? 0 : settings.EffectsVolume * .25f);
            wind = new AudioChannel(content.Load<SoundEffect>("Audio/Ambience/Wind"), true,
                settings.Muted ? 0 : settings.EffectsVolume * .25f);
            return new DemoAudio(settings, music, interaction, rain, wind);
        }
        catch (Exception exception) when (IsMissingHardware(exception))
        {
            wind?.Dispose();
            rain?.Dispose();
            interaction?.Dispose();
            music?.Dispose();
            Console.Error.WriteLine($"Áudio indisponível; execução silenciosa: {exception.Message}");
            return new DemoAudio(settings, null, null);
        }
        catch
        {
            wind?.Dispose();
            rain?.Dispose();
            interaction?.Dispose();
            music?.Dispose();
            throw;
        }
    }

    public void SetActive(bool active)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_active == active) return;
        _active = active;
        // O primeiro play só ocorre após carregar os ajustes do save, evitando som breve antes de restaurar mute.
        if (active)
        {
            if (_music?.State == SoundState.Stopped) _music.Play();
            else _music?.Resume();
            if (_weatherChannel?.State == SoundState.Stopped) _weatherChannel.Play();
            else _weatherChannel?.Resume();
        }
        else { _music?.Pause(); _interaction?.Stop(); _weatherChannel?.Pause(); }
    }

    public void SetWeather(WeatherKind weather)
    {
        AudioChannel? channel = weather is WeatherKind.Rain or WeatherKind.Storm ? _rain
            : weather == WeatherKind.Wind ? _wind : null;
        if (ReferenceEquals(channel, _weatherChannel)) return;
        _weatherChannel?.Stop();
        _weatherChannel = channel;
        if (_active) channel?.Play();
    }

    public void PlayInteraction()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_active) _interaction?.Play();
    }

    public void Apply(DemoAudioSettings settings)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(settings);
        settings.Validate();
        if (_music is not null) _music.Volume = settings.Muted ? 0 : settings.MusicVolume;
        if (_interaction is not null) _interaction.Volume = settings.Muted ? 0 : settings.EffectsVolume;
        if (_rain is not null) _rain.Volume = settings.Muted ? 0 : settings.EffectsVolume * .25f;
        if (_wind is not null) _wind.Volume = settings.Muted ? 0 : settings.EffectsVolume * .25f;
        Settings = settings;
    }

    public void CycleMusic() => Apply(Settings with { MusicVolume = NextVolume(Settings.MusicVolume) });
    public void CycleEffects() => Apply(Settings with { EffectsVolume = NextVolume(Settings.EffectsVolume) });
    public void ToggleMute() => Apply(Settings with { Muted = !Settings.Muted });

    public void Dispose()
    {
        if (_disposed) return;
        try { _wind?.Dispose(); }
        finally
        {
            try { _rain?.Dispose(); }
            finally
            {
                try { _interaction?.Dispose(); }
                finally { _music?.Dispose(); _disposed = true; }
            }
        }
    }

    private static float NextVolume(float volume) => volume >= 1 ? 0 : MathF.Min(1, volume + 0.1f);
    private static bool IsMissingHardware(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
            if (current is NoAudioHardwareException) return true;
        return false;
    }
}
