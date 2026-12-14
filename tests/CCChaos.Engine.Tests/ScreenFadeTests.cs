using CCChaos.Engine.Rendering;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class ScreenFadeTests
{
    [Fact]
    public void StartsHiddenAndInactive()
    {
        var fade = new ScreenFade();

        Assert.Equal(ScreenFadePhase.None, fade.Phase);
        Assert.False(fade.IsActive);
        Assert.False(fade.BlocksGameplay);
        Assert.False(fade.IsBlack);
        Assert.False(fade.ReadyToTransition);
        Assert.Equal(0f, fade.Opacity);
    }

    [Fact]
    public void FadeOutReachesBlackAndSignalsTransitionExactlyOnce()
    {
        var fade = new ScreenFade();
        fade.Start();

        Assert.True(fade.IsActive);
        Assert.Equal(0f, fade.Opacity);
        fade.Update(ScreenFade.DefaultFadeOutDuration / 2);
        Assert.Equal(0.5f, fade.Opacity, 3);
        Assert.False(fade.ReadyToTransition);

        fade.Update(ScreenFade.DefaultFadeOutDuration / 2);
        Assert.Equal(ScreenFadePhase.Black, fade.Phase);
        Assert.Equal(1f, fade.Opacity);
        Assert.True(fade.ReadyToTransition);
        Assert.True(fade.ConsumeTransitionReady());
        Assert.False(fade.ReadyToTransition);
        Assert.False(fade.ConsumeTransitionReady());
    }

    [Fact]
    public void FadeInClearsAfterConfiguredDuration()
    {
        var fade = new ScreenFade();
        fade.Start();
        fade.Update(ScreenFade.DefaultFadeOutDuration);
        Assert.True(fade.ConsumeTransitionReady());

        fade.FadeIn();
        Assert.Equal(ScreenFadePhase.FadeIn, fade.Phase);
        Assert.Equal(1f, fade.Opacity);
        fade.Update(ScreenFade.DefaultFadeInDuration / 2);
        Assert.Equal(0.5f, fade.Opacity, 3);

        fade.Update(ScreenFade.DefaultFadeInDuration / 2);
        Assert.Equal(ScreenFadePhase.None, fade.Phase);
        Assert.False(fade.IsActive);
        Assert.Equal(0f, fade.Opacity);
    }

    [Fact]
    public void CustomDurationsAndResetAreDeterministic()
    {
        var fade = new ScreenFade(TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(40));
        fade.Start();
        fade.Update(TimeSpan.FromMilliseconds(100));
        Assert.True(fade.IsBlack);
        fade.FadeIn();
        fade.Update(TimeSpan.FromMilliseconds(40));
        Assert.Equal(ScreenFadePhase.None, fade.Phase);

        fade.Start();
        fade.Reset();
        Assert.Equal(ScreenFadePhase.None, fade.Phase);
        Assert.Equal(0f, fade.Opacity);
    }

    [Fact]
    public void InvalidConfigurationAndTimeAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ScreenFade(TimeSpan.Zero, TimeSpan.FromMilliseconds(1)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ScreenFade(TimeSpan.FromMilliseconds(1), TimeSpan.Zero));

        var fade = new ScreenFade();
        Assert.Throws<ArgumentOutOfRangeException>(() => fade.Update(TimeSpan.FromMilliseconds(-1)));
    }
}
