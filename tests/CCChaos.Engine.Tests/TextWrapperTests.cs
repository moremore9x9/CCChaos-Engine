using System.Globalization;
using CCChaos.Engine.UI;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class TextWrapperTests
{
    [Theory]
    [InlineData("ação e café", 6, "ação e|café")]
    [InlineData("one two", 7, "one two")]
    [InlineData("abcdefgh", 3, "abc|def|gh")]
    [InlineData("  ação\t café   ", 9, "ação café")]
    [InlineData("A\r\n\r\nB\rC", 10, "A||B|C")]
    [InlineData("", 10, "")]
    public void WrapsWordsAndPreservesExplicitParagraphs(string text, int width, string expected)
    {
        IReadOnlyList<string> lines = TextWrapper.Wrap(text, width, value => value.Length);
        Assert.Equal(expected.Split('|'), lines);
        Assert.All(lines, line => Assert.True(line.Length <= width));
    }

    [Fact]
    public void NeverSplitsSurrogatesCombiningMarksOrJoinedEmoji()
    {
        static float Measure(string value) => new StringInfo(value).LengthInTextElements;
        Assert.Equal(new[] { "a\u0303b", "c😀", "de" }, TextWrapper.Wrap("a\u0303bc😀de", 2, Measure));
        Assert.Equal(new[] { "👩‍💻", "x" }, TextWrapper.Wrap("👩‍💻x", 1, Measure));
    }

    [Fact]
    public void MeasuresCompleteCandidatesInsteadOfAddingIndividualWidths()
    {
        Assert.Equal(new[] { "AV AV" }, TextWrapper.Wrap("AV AV", 3, value => value == "AV AV" ? 3 : value.Length));
        Assert.Equal(new[] { "abc", "d" }, TextWrapper.Wrap("abcd", 2, value => value == "abc" ? 1.5f : value.Length));
    }

    [Fact]
    public void RejectsInvalidMetricsAndAnUnfittableTextElement()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => TextWrapper.Wrap("abc", 0, value => value.Length));
        Assert.Throws<ArgumentOutOfRangeException>(() => TextWrapper.Wrap("abc", float.NaN, value => value.Length));
        Assert.Throws<ArgumentException>(() => TextWrapper.Wrap("a", 0.5f, value => value.Length));
        Assert.Throws<ArgumentException>(() => TextWrapper.Wrap("a", 1, _ => float.PositiveInfinity));
        Assert.Throws<ArgumentException>(() => TextWrapper.Wrap("a", 1, _ => -1));
        Assert.Throws<ArgumentNullException>(() => TextWrapper.Wrap("abc", 3, null!));
    }
}
