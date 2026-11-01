namespace CCChaos.Engine.Animation;

/// <summary>Sequência imutável de índices de frames, com duração uniforme por frame.</summary>
public sealed class AnimationClip
{
    private readonly int[] _frames;

    public int FrameCount => _frames.Length;
    public TimeSpan FrameDuration { get; }
    public TimeSpan Duration { get; }
    public bool Loop { get; }

    /// <summary>Copia os índices; a correspondência com o atlas é validada por quem combina os assets.</summary>
    public AnimationClip(ReadOnlySpan<int> frames, TimeSpan frameDuration, bool loop = true)
    {
        if (frames.IsEmpty) throw new ArgumentException("A animação precisa conter frames.", nameof(frames));
        if (frameDuration <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(frameDuration));
        if (frameDuration.Ticks > long.MaxValue / frames.Length)
            throw new ArgumentOutOfRangeException(nameof(frameDuration), "A duração total excede TimeSpan.MaxValue.");
        foreach (int frame in frames)
            if (frame < 0) throw new ArgumentOutOfRangeException(nameof(frames));
        _frames = frames.ToArray();
        FrameDuration = frameDuration;
        Duration = TimeSpan.FromTicks(frameDuration.Ticks * frames.Length);
        Loop = loop;
    }

    public int GetFrame(int sequenceIndex) => _frames[sequenceIndex];
}
