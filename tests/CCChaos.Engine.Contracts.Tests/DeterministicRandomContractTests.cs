using CCChaos.Engine.Randomness;
using Xunit;

namespace CCChaos.Engine.Contracts.Tests;

public sealed class DeterministicRandomContractTests
{
    [Fact]
    public void SameSeedProducesSameSequenceWithoutSharedGlobalState()
    {
        var first = new DeterministicRandom(123456789UL);
        var second = new DeterministicRandom(123456789UL);
        for (int index = 0; index < 64; index++)
            Assert.Equal(first.NextUInt64(), second.NextUInt64());
    }

    [Fact]
    public void ZeroSeedIsNormalizedToDocumentedNonZeroConstant()
    {
        var zero = new DeterministicRandom(0);
        var constant = new DeterministicRandom(DeterministicRandom.DefaultSeed);
        Assert.Equal(DeterministicRandom.DefaultSeed, zero.State);
        Assert.Equal(constant.NextUInt64(), zero.NextUInt64());
    }

    [Fact]
    public void DifferentSeedsDivergeAndStateAdvancesOnlyLocally()
    {
        var first = new DeterministicRandom(1);
        var second = new DeterministicRandom(2);
        Assert.NotEqual(first.NextUInt64(), second.NextUInt64());
        ulong state = first.State;
        _ = second.NextUInt64();
        Assert.Equal(state, first.State);
    }

    [Fact]
    public void MixIsDeterministicAndDiffusesNearbyValues()
    {
        Assert.Equal(DeterministicRandom.Mix(0), DeterministicRandom.Mix(0));
        Assert.NotEqual(DeterministicRandom.Mix(1), DeterministicRandom.Mix(2));
        Assert.NotEqual(42UL, DeterministicRandom.Mix(42));
    }

    [Fact]
    public void BoundedValuesStayInRangeAndRejectNonPositiveBounds()
    {
        var rng = new DeterministicRandom(99);
        for (int index = 0; index < 500; index++)
            Assert.InRange(rng.NextBounded(7), 0, 6);
        Assert.Throws<ArgumentOutOfRangeException>(() => rng.NextBounded(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => rng.NextBounded(-3));
    }

    [Fact]
    public void UnitDoubleStaysInHalfOpenRange()
    {
        var rng = new DeterministicRandom(7);
        for (int index = 0; index < 500; index++)
        {
            double value = rng.NextUnitDouble();
            Assert.True(value >= 0 && value < 1);
        }
    }

    [Fact]
    public void SingleStaysInHalfOpenRangeAndMatchesSeededDoubleStream()
    {
        var first = new DeterministicRandom(7);
        var second = new DeterministicRandom(7);
        for (int index = 0; index < 500; index++)
        {
            float value = first.NextSingle();
            Assert.True(value >= 0f && value < 1f);
            double expected = (second.NextUInt64() >> 40) * (1.0 / 16777216);
            Assert.Equal((float)expected, value);
        }
    }

    [Fact]
    public void ShuffleIsDeterministicPermutationPerStream()
    {
        var first = new List<int> { 0, 1, 2, 3, 4, 5, 6, 7 };
        var second = new List<int> { 0, 1, 2, 3, 4, 5, 6, 7 };
        new DeterministicRandom(555).Shuffle(first);
        new DeterministicRandom(555).Shuffle(second);
        Assert.Equal(first, second);
        Assert.Equal(Enumerable.Range(0, 8), first.OrderBy(value => value));
    }
}
