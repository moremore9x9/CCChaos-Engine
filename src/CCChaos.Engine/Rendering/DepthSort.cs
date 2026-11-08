namespace CCChaos.Engine.Rendering;

/// <summary>
/// Chave determinística para ordenar sprites de mundo pela linha dos pés.
/// O ID e o índice de parte mantêm a ordem estável mesmo quando sprites compartilham a mesma base.
/// </summary>
public readonly struct DepthSortKey : IComparable<DepthSortKey>, IEquatable<DepthSortKey>
{
    public float FeetY { get; }
    public string Id { get; }
    public int PartIndex { get; }
    public int Sequence { get; }

    public DepthSortKey(float feetY, string id, int partIndex = 0, int sequence = 0)
    {
        if (!float.IsFinite(feetY)) throw new ArgumentOutOfRangeException(nameof(feetY));
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        if (partIndex < 0) throw new ArgumentOutOfRangeException(nameof(partIndex));
        if (sequence < 0) throw new ArgumentOutOfRangeException(nameof(sequence));
        FeetY = feetY;
        Id = id;
        PartIndex = partIndex;
        Sequence = sequence;
    }

    public int CompareTo(DepthSortKey other) => DepthSort.Compare(this, other);

    public bool Equals(DepthSortKey other) => CompareTo(other) == 0;

    public override bool Equals(object? obj) => obj is DepthSortKey other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(FeetY, Id, PartIndex, Sequence);

    public static bool operator ==(DepthSortKey left, DepthSortKey right) => left.Equals(right);

    public static bool operator !=(DepthSortKey left, DepthSortKey right) => !left.Equals(right);

    public static bool operator <(DepthSortKey left, DepthSortKey right) => left.CompareTo(right) < 0;

    public static bool operator <=(DepthSortKey left, DepthSortKey right) => left.CompareTo(right) <= 0;

    public static bool operator >(DepthSortKey left, DepthSortKey right) => left.CompareTo(right) > 0;

    public static bool operator >=(DepthSortKey left, DepthSortKey right) => left.CompareTo(right) >= 0;
}

/// <summary>Comparação pura de profundidade: pés, ID ordinal, parte e sequência.</summary>
public static class DepthSort
{
    public static int Compare(in DepthSortKey left, in DepthSortKey right)
    {
        int result = left.FeetY.CompareTo(right.FeetY);
        if (result != 0) return result;
        result = string.CompareOrdinal(left.Id, right.Id);
        if (result != 0) return result;
        result = left.PartIndex.CompareTo(right.PartIndex);
        return result != 0 ? result : left.Sequence.CompareTo(right.Sequence);
    }
}
