using Microsoft.Xna.Framework;

namespace CCChaos.Engine.Rendering;

public enum ParticleSpace { World, Internal }

public struct Particle
{
    public Vector2 Position;
    public Vector2 Velocity;
    public Vector2 Acceleration;
    public float Lifetime;
    public float Age;
    public float Rotation;
    public float Spin;
    public Color Color;
    public int Frame;
    public ParticleSpace Space;

    /// <summary>
    /// Âncora vertical fixa no mundo usada pela composição de profundidade. Diferente de
    /// <see cref="Position"/>, não acompanha a subida/queda visual da partícula.
    /// </summary>
    public float DepthY;

    public readonly float Opacity => Math.Clamp(1 - Age / Lifetime, 0, 1);
}

/// <summary>Simulação cosmética limitada. Os elementos ativos ocupam um intervalo contíguo.</summary>
public sealed class ParticlePool
{
    private readonly Particle[] _particles;
    public int Count { get; private set; }
    public int Peak { get; private set; }
    public int Capacity => _particles.Length;
    public long Dropped { get; private set; }
    public ReadOnlySpan<Particle> Active => _particles.AsSpan(0, Count);

    public ParticlePool(int capacity)
    {
        if (capacity is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(capacity));
        _particles = new Particle[capacity];
    }

    public bool Emit(Particle particle)
    {
        if (particle.Lifetime is <= 0 or > 120 || !float.IsFinite(particle.Lifetime)
            || !Finite(particle.Position) || !Finite(particle.Velocity) || !Finite(particle.Acceleration)
            || !float.IsFinite(particle.Rotation) || !float.IsFinite(particle.Spin) || particle.Frame < 0
            || !float.IsFinite(particle.DepthY)
            || particle.Space is not (ParticleSpace.World or ParticleSpace.Internal))
            throw new ArgumentOutOfRangeException(nameof(particle));
        if (Count == _particles.Length)
        {
            if (Dropped < long.MaxValue) Dropped++;
            return false;
        }
        particle.Age = 0;
        _particles[Count++] = particle;
        Peak = Math.Max(Count, Peak);
        return true;
    }

    public int EmitBurst(ReadOnlySpan<Particle> particles)
    {
        int emitted = 0;
        foreach (ref readonly Particle particle in particles)
            if (Emit(particle)) emitted++;
        return emitted;
    }

    /// <summary>Retorna emissões devidas sem transportar backlog de um update longo.</summary>
    public static int CountDue(ref float remainder, TimeSpan elapsed, float perSecond, int maximum)
    {
        if (elapsed < TimeSpan.Zero || !float.IsFinite(perSecond) || perSecond <= 0 || maximum < 1
            || !(remainder >= 0 && remainder < 1))
            throw new ArgumentOutOfRangeException(nameof(elapsed));
        double total = remainder + elapsed.TotalSeconds * perSecond;
        remainder = Math.Min(MathF.BitDecrement(1), (float)(total - Math.Floor(total)));
        return (int)Math.Min(maximum, total);
    }

    public void Update(TimeSpan elapsed)
    {
        if (elapsed < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(elapsed));
        if (elapsed == TimeSpan.Zero) return;
        float dt = (float)elapsed.TotalSeconds;
        int alive = 0;
        for (int i = 0; i < Count; i++)
        {
            Particle particle = _particles[i];
            particle.Age += dt;
            if (particle.Age >= particle.Lifetime) continue;
            particle.Position += particle.Velocity * dt + particle.Acceleration * (0.5f * dt * dt);
            particle.Velocity += particle.Acceleration * dt;
            particle.Rotation += particle.Spin * dt;
            if (Finite(particle.Position) && Finite(particle.Velocity) && float.IsFinite(particle.Rotation))
                _particles[alive++] = particle;
        }
        Count = alive;
    }

    public void Clear() => Count = 0;
    private static bool Finite(Vector2 value) => float.IsFinite(value.X) && float.IsFinite(value.Y);
}
