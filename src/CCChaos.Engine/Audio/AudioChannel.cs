using Microsoft.Xna.Framework.Audio;

namespace CCChaos.Engine.Audio;

/// <summary>Possui uma instância de reprodução; o SoundEffect recebido permanece sob propriedade do ContentManager/chamador.</summary>
public sealed class AudioChannel : IDisposable
{
    private readonly SoundEffectInstance _instance;
    public bool IsDisposed { get; private set; }
    public SoundState State { get { RequireAlive(); return _instance.State; } }
    public float Volume
    {
        get { RequireAlive(); return _instance.Volume; }
        set
        {
            RequireAlive();
            if (!float.IsFinite(value) || value is < 0 or > 1) throw new ArgumentOutOfRangeException(nameof(value));
            _instance.Volume = value;
        }
    }

    public AudioChannel(SoundEffect sound, bool looped, float volume)
    {
        ArgumentNullException.ThrowIfNull(sound);
        if (!float.IsFinite(volume) || volume is < 0 or > 1) throw new ArgumentOutOfRangeException(nameof(volume));
        _instance = sound.CreateInstance();
        try { _instance.IsLooped = looped; _instance.Volume = volume; }
        catch { _instance.Dispose(); throw; }
    }

    /// <summary>Reinicia este canal; sobreposição de vozes exige canais distintos, sem pooling implícito.</summary>
    public void Play() { RequireAlive(); _instance.Stop(); _instance.Play(); }
    public void Pause() { RequireAlive(); if (_instance.State == SoundState.Playing) _instance.Pause(); }
    public void Resume() { RequireAlive(); if (_instance.State == SoundState.Paused) _instance.Resume(); }
    public void Stop() { RequireAlive(); _instance.Stop(); }

    public void Dispose()
    {
        if (IsDisposed) return;
        _instance.Dispose();
        IsDisposed = true;
    }

    private void RequireAlive() => ObjectDisposedException.ThrowIf(IsDisposed, this);
}
