namespace CCChaos.Game.Farming;

/// <summary>
/// Roll determinístico de qualidade derivado da célula, do dia e da fase do cultivo. Não
/// mantém estado mutável: recarregar antes da colheita repete exatamente o mesmo resultado.
/// A colheita consome a sequência uma única vez e a transação só publica se o inventário couber.
/// </summary>
internal static class FarmingQualityRandom
{
    private const ulong Seed = 0x9E3779B97F4A7C15UL;

    public static Func<double> CreateRoller(string areaId, int tileX, int tileY, long day, int phase)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(areaId);
        ulong state = Mix(Seed ^ Hash(areaId));
        state = Mix(state ^ (uint)tileX);
        state = Mix(state ^ (uint)tileY);
        state = Mix(state ^ (ulong)day);
        state = Mix(state ^ (uint)phase);
        return () =>
        {
            state += 0x9E3779B97F4A7C15UL;
            ulong value = Mix(state);
            return (value >> 11) * (1.0 / 9007199254740992.0);
        };
    }

    private static ulong Hash(string text)
    {
        ulong hash = 14695981039346656037UL;
        foreach (char character in text)
            hash = (hash ^ character) * 1099511628211UL;
        return hash;
    }

    private static ulong Mix(ulong value)
    {
        value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
        value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
        return value ^ (value >> 31);
    }
}
