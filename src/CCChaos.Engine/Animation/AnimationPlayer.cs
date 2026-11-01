namespace CCChaos.Engine.Animation;

/// <summary>Estado de reprodução por instância; compartilha clips imutáveis e não possui recursos gráficos.</summary>
public sealed class AnimationPlayer
{
    private long _elapsedTicks;

    public AnimationClip Clip { get; private set; }
    public bool IsCompleted => !Clip.Loop && _elapsedTicks == Clip.Duration.Ticks;
    /// <summary>Índice no atlas, não a posição na sequência do clip.</summary>
    public int FrameIndex => Clip.GetFrame((int)Math.Min(_elapsedTicks / Clip.FrameDuration.Ticks, Clip.FrameCount - 1L));

    public AnimationPlayer(AnimationClip clip)
    {
        ArgumentNullException.ThrowIfNull(clip);
        Clip = clip;
    }

    /// <summary>Troca de clip reinicia o tempo; repetir a mesma instância o preserva, salvo restart explícito.</summary>
    public void Play(AnimationClip clip, bool restart = false)
    {
        ArgumentNullException.ThrowIfNull(clip);
        if (ReferenceEquals(Clip, clip) && !restart) return;
        Clip = clip;
        _elapsedTicks = 0;
    }

    /// <summary>Avança sem iterar por frames; clips sem loop mantêm o último frame ao terminar.</summary>
    public void Update(TimeSpan elapsed)
    {
        if (elapsed < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(elapsed));
        // A soma cabe em ulong mesmo quando dois TimeSpan positivos excedem long.MaxValue.
        ulong total = (ulong)_elapsedTicks + (ulong)elapsed.Ticks;
        ulong duration = (ulong)Clip.Duration.Ticks;
        _elapsedTicks = (long)(Clip.Loop ? total % duration : Math.Min(total, duration));
    }
}
