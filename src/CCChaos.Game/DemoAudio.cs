using CCChaos.Engine.Audio;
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

// Content possui os clips; este componente possui exatamente os dois canais e não modifica o mixer global do sistema.
internal sealed class DemoAudio : IDisposable
{
    private readonly AudioChannel? _music;
    private readonly AudioChannel? _interaction;
    private bool _active;
    private bool _disposed;
    public bool IsAvailable => _music is not null;
    public DemoAudioSettings Settings { get; private set; }

    private DemoAudio(DemoAudioSettings settings, AudioChannel? music, AudioChannel? interaction)
    {
        Settings = settings;
        _music = music;
        _interaction = interaction;
    }

    public static DemoAudio Load(ContentManager content, DemoAudioSettings settings)
    {
        settings.Validate();
        AudioChannel? music = null;
        AudioChannel? interaction = null;
        try
        {
            music = new AudioChannel(content.Load<SoundEffect>("Audio/Music"), true, settings.Muted ? 0 : settings.MusicVolume);
            interaction = new AudioChannel(content.Load<SoundEffect>("Audio/Interact"), false, settings.Muted ? 0 : settings.EffectsVolume);
            return new DemoAudio(settings, music, interaction);
        }
        catch (Exception exception) when (IsMissingHardware(exception))
        {
            interaction?.Dispose();
            music?.Dispose();
            Console.Error.WriteLine($"Áudio indisponível; execução silenciosa: {exception.Message}");
            return new DemoAudio(settings, null, null);
        }
        catch
        {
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
        }
        else { _music?.Pause(); _interaction?.Stop(); }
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
        Settings = settings;
    }

    public void CycleMusic() => Apply(Settings with { MusicVolume = NextVolume(Settings.MusicVolume) });
    public void CycleEffects() => Apply(Settings with { EffectsVolume = NextVolume(Settings.EffectsVolume) });
    public void ToggleMute() => Apply(Settings with { Muted = !Settings.Muted });

    public void Dispose()
    {
        if (_disposed) return;
        try { _interaction?.Dispose(); }
        finally { _music?.Dispose(); _disposed = true; }
    }

    private static float NextVolume(float volume) => volume >= 1 ? 0 : MathF.Min(1, volume + 0.1f);
    private static bool IsMissingHardware(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
            if (current is NoAudioHardwareException) return true;
        return false;
    }
}
