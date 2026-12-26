namespace CCChaos.Engine.Randomness;

/// <summary>
/// Fluxo pseudoaleatório determinístico SplitMix64 com estado explícito. Diferente de
/// <see cref="Random"/>, não compartilha estado global: duas instâncias com a mesma semente
/// produzem a mesma sequência e consumidores independentes não interferem entre si.
/// </summary>
public sealed class DeterministicRandom
{
    public const ulong DefaultSeed = 0x9E3779B97F4A7C15UL;
    private const ulong Gamma = 0x9E3779B97F4A7C15UL;

    public ulong State { get; private set; }

    public DeterministicRandom(ulong seed) => State = seed == 0 ? DefaultSeed : seed;

    /// <summary>Reconstrói um fluxo a partir do estado capturado, inclusive quando ele é zero.</summary>
    public static DeterministicRandom Restore(ulong state) => new(state, allowZero: true);

    private DeterministicRandom(ulong state, bool allowZero)
    {
        _ = allowZero;
        State = state;
    }

    /// <summary>Deriva um fluxo independente e estável a partir do estado atual e de um canal.</summary>
    public DeterministicRandom Derive(ulong stream) => new(Mix(State ^ Mix(stream)));

    /// <summary>Mistura uma semente persistente com um canal e um índice determinísticos.</summary>
    public static ulong DeriveSeed(ulong seed, ulong channel, ulong index = 0) =>
        Mix((seed == 0 ? DefaultSeed : seed) ^ Mix(channel + 0x9E3779B97F4A7C15UL * (index + 1)));

    public int NextInt(int minimumInclusive, int maximumExclusive)
    {
        if (minimumInclusive >= maximumExclusive)
            throw new ArgumentOutOfRangeException(nameof(maximumExclusive));
        long range = (long)maximumExclusive - minimumInclusive;
        return (int)(minimumInclusive + (long)(NextUInt64() % (ulong)range));
    }

    public double NextDouble(double minimumInclusive, double maximumExclusive)
    {
        if (!(minimumInclusive < maximumExclusive))
            throw new ArgumentOutOfRangeException(nameof(maximumExclusive));
        return minimumInclusive + NextUnitDouble() * (maximumExclusive - minimumInclusive);
    }

    public bool NextBool() => (NextUInt64() & 1UL) == 0;

    /// <summary>Mistura finalizadora pura de 64 bits, reutilizável para derivar valores de seed.</summary>
    public static ulong Mix(ulong value)
    {
        value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
        value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
        return value ^ (value >> 31);
    }

    public ulong NextUInt64() => Mix(State += Gamma);

    /// <summary>Inteiro uniforme aproximado em [0, exclusiveMaximum).</summary>
    public int NextBounded(int exclusiveMaximum)
    {
        if (exclusiveMaximum <= 0)
            throw new ArgumentOutOfRangeException(nameof(exclusiveMaximum));
        return (int)(NextUInt64() % (ulong)exclusiveMaximum);
    }

    /// <summary>Double em [0, 1) com 53 bits de mantissa.</summary>
    public double NextUnitDouble() => (NextUInt64() >> 11) * (1.0 / (1UL << 53));

    /// <summary>Float em [0, 1) com 24 bits de mantissa.</summary>
    public float NextSingle() => (NextUInt64() >> 40) * (1f / 16777216);

    /// <summary>Fisher–Yates determinístico usando somente este fluxo.</summary>
    public void Shuffle<T>(IList<T> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        for (int index = items.Count - 1; index > 0; index--)
        {
            int swap = NextBounded(index + 1);
            (items[index], items[swap]) = (items[swap], items[index]);
        }
    }
}
