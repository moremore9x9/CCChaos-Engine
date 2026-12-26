using CCChaos.Game;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Repetição da compra com o botão direito segurado no modal de comércio: a compra inicial
/// ocorre no clique e as repetições só começam depois de mais de 650 ms, reiniciando a cada
/// 600 ms como a sondagem do ShopMenu 1.6.
/// </summary>
public sealed class CommerceBuyRepeatTests
{
    [Fact]
    public void InactiveRepeatNeverFiresUntilBegunAndResetStopsIt()
    {
        var repeat = new CommerceBuyRepeat();
        Assert.Equal(650, CommerceBuyRepeat.InitialThresholdMilliseconds);
        Assert.Equal(600, CommerceBuyRepeat.ResetMilliseconds);
        Assert.False(repeat.Active);
        Assert.False(repeat.Advance(TimeSpan.FromSeconds(10)));

        repeat.Begin();
        Assert.True(repeat.Active);
        repeat.Reset();
        Assert.False(repeat.Active);
        Assert.False(repeat.Advance(TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public void FirstRepeatNeedsMoreThanThresholdAndEachRepeatResetsToSixtyMillisecondsWindow()
    {
        var repeat = new CommerceBuyRepeat();
        repeat.Begin();
        Assert.False(repeat.Advance(TimeSpan.FromMilliseconds(650)));
        Assert.True(repeat.Advance(TimeSpan.FromMilliseconds(1)));

        Assert.False(repeat.Advance(TimeSpan.FromMilliseconds(50)));
        Assert.True(repeat.Advance(TimeSpan.FromMilliseconds(1)));
        Assert.False(repeat.Advance(TimeSpan.FromMilliseconds(50)));
        Assert.True(repeat.Advance(TimeSpan.FromMilliseconds(1)));
    }

    [Fact]
    public void FrameSizedStepsAccumulateWholeMillisecondsLikeTheOriginalPolling()
    {
        var repeat = new CommerceBuyRepeat();
        repeat.Begin();
        for (int frame = 0; frame < 40; frame++)
            Assert.False(repeat.Advance(TimeSpan.FromMilliseconds(16)));
        Assert.True(repeat.Advance(TimeSpan.FromMilliseconds(16)));

        for (int frame = 0; frame < 3; frame++)
            Assert.False(repeat.Advance(TimeSpan.FromMilliseconds(16)));
        Assert.True(repeat.Advance(TimeSpan.FromMilliseconds(16)));
    }

    [Fact]
    public void NegativeElapsedIsRejectedAndHugeElapsedCannotOverflow()
    {
        var repeat = new CommerceBuyRepeat();
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            repeat.Advance(TimeSpan.FromTicks(-1)));

        repeat.Begin();
        Assert.True(repeat.Advance(TimeSpan.MaxValue));
        Assert.False(repeat.Advance(TimeSpan.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            repeat.Advance(TimeSpan.FromMilliseconds(-1)));
    }
}
