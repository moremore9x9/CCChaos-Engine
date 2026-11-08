using CCChaos.Engine.Rendering;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class DepthSortTests
{
    [Fact]
    public void OrdersByFeetYBeforeIdentity()
    {
        var higher = new DepthSortKey(12, "z");
        var lower = new DepthSortKey(20, "a");

        Assert.True(higher.CompareTo(lower) < 0);
        Assert.True(lower.CompareTo(higher) > 0);
    }

    [Fact]
    public void EqualFeetYFallsBackToOrdinalId()
    {
        var first = new DepthSortKey(40, "player");
        var second = new DepthSortKey(40, "tree.courtyard");

        Assert.True(first.CompareTo(second) < 0);
        Assert.True(second.CompareTo(first) > 0);
    }

    [Fact]
    public void OrdinalComparisonIsNotCultureSensitive()
    {
        var first = new DepthSortKey(10, "10");
        var second = new DepthSortKey(10, "2");

        Assert.True(first.CompareTo(second) < 0);
    }

    [Fact]
    public void PartIndexAndSequenceResolveRemainingTies()
    {
        var firstPart = new DepthSortKey(30, "same", partIndex: 0, sequence: 2);
        var secondPart = new DepthSortKey(30, "same", partIndex: 1, sequence: 0);
        var laterSequence = new DepthSortKey(30, "same", partIndex: 0, sequence: 3);

        Assert.True(firstPart.CompareTo(secondPart) < 0);
        Assert.True(firstPart.CompareTo(laterSequence) < 0);
        Assert.Equal(0, firstPart.CompareTo(new DepthSortKey(30, "same", partIndex: 0, sequence: 2)));
    }

    [Fact]
    public void ArraySortProducesDeterministicOrderForTallPropsAndCharacters()
    {
        var keys = new[]
        {
            new DepthSortKey(256, "tree.courtyard"),
            new DepthSortKey(240, "player"),
            new DepthSortKey(240, "courtyard.greeter"),
            new DepthSortKey(272, "tree.room"),
        };

        Array.Sort(keys, (left, right) => DepthSort.Compare(left, right));

        Assert.Equal(["courtyard.greeter", "player", "tree.courtyard", "tree.room"], keys.Select(key => key.Id));
    }

    [Fact]
    public void RejectsNonFiniteAndNegativeComponents()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new DepthSortKey(float.NaN, "id"));
        Assert.Throws<ArgumentOutOfRangeException>(() => new DepthSortKey(float.PositiveInfinity, "id"));
        Assert.Throws<ArgumentException>(() => new DepthSortKey(0, " "));
        Assert.Throws<ArgumentOutOfRangeException>(() => new DepthSortKey(0, "id", partIndex: -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new DepthSortKey(0, "id", sequence: -1));
    }

    [Fact]
    public void EqualityAndComparisonOperatorsAreConsistent()
    {
        var first = new DepthSortKey(10, "item", partIndex: 0, sequence: 1);
        var equalToFirst = new DepthSortKey(10, "item", partIndex: 0, sequence: 1);
        var greater = new DepthSortKey(10, "item", partIndex: 0, sequence: 2);

        Assert.True(first == equalToFirst);
        Assert.False(first != equalToFirst);
        Assert.True(first.Equals((object)equalToFirst));
        Assert.Equal(first.GetHashCode(), equalToFirst.GetHashCode());
        Assert.True(first <= equalToFirst);
        Assert.True(first >= equalToFirst);

        Assert.True(first < greater);
        Assert.True(first <= greater);
        Assert.True(greater > first);
        Assert.True(greater >= first);
        Assert.False(first == greater);
        Assert.True(first != greater);
    }
}
