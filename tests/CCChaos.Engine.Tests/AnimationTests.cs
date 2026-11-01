using CCChaos.Engine.Animation;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class AnimationTests
{
    [Fact]
    public void ClipCopiesFramesAndPreservesRepeatedAtlasIndices()
    {
        int[] frames = [3, 4, 3, 5];
        var clip = new AnimationClip(frames, TimeSpan.FromTicks(10));
        frames[0] = 99;

        Assert.Equal(3, clip.GetFrame(0));
        Assert.Equal(3, clip.GetFrame(2));
        Assert.Equal(4, clip.FrameCount);
        Assert.Equal(TimeSpan.FromTicks(40), clip.Duration);
    }

    [Fact]
    public void RejectsInvalidClipAndPlaybackTime()
    {
        Assert.Throws<ArgumentException>(() => new AnimationClip([], TimeSpan.FromTicks(1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new AnimationClip([-1], TimeSpan.FromTicks(1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new AnimationClip([0], TimeSpan.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => new AnimationClip([0], TimeSpan.FromTicks(-1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new AnimationClip([0, 1], TimeSpan.MaxValue));
        Assert.Throws<ArgumentNullException>(() => new AnimationPlayer(null!));
        var player = new AnimationPlayer(new AnimationClip([0], TimeSpan.FromTicks(1)));
        Assert.Throws<ArgumentNullException>(() => player.Play(null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => player.Update(TimeSpan.FromTicks(-1)));
    }

    [Fact]
    public void LoopAdvancesAtExactBoundariesAndKeepsRemainder()
    {
        var player = new AnimationPlayer(new AnimationClip([5, 9, 5, 12], TimeSpan.FromTicks(10)));
        Assert.Equal(5, player.FrameIndex);
        player.Update(TimeSpan.FromTicks(9));
        Assert.Equal(5, player.FrameIndex);
        player.Update(TimeSpan.FromTicks(1));
        Assert.Equal(9, player.FrameIndex);
        player.Update(TimeSpan.FromTicks(29));
        Assert.Equal(12, player.FrameIndex);
        player.Update(TimeSpan.FromTicks(1));
        Assert.Equal(5, player.FrameIndex);
        Assert.False(player.IsCompleted);
        player.Update(TimeSpan.FromTicks(93));
        Assert.Equal(9, player.FrameIndex);
        player.Update(TimeSpan.FromTicks(7));
        Assert.Equal(5, player.FrameIndex);
    }

    [Fact]
    public void NonLoopingClipCompletesAfterLastFrameDurationAndHoldsIt()
    {
        var player = new AnimationPlayer(new AnimationClip([2, 7], TimeSpan.FromTicks(10), loop: false));
        player.Update(TimeSpan.FromTicks(10));
        Assert.Equal(7, player.FrameIndex);
        Assert.False(player.IsCompleted);
        player.Update(TimeSpan.FromTicks(10));
        Assert.True(player.IsCompleted);
        player.Update(TimeSpan.MaxValue);
        Assert.Equal(7, player.FrameIndex);
        Assert.True(player.IsCompleted);
    }

    [Fact]
    public void RepeatingPlayPreservesTimeUntilRestartOrClipChange()
    {
        var clip = new AnimationClip([0, 1], TimeSpan.FromTicks(10), loop: false);
        var player = new AnimationPlayer(clip);
        player.Update(TimeSpan.FromTicks(15));
        player.Play(clip);
        player.Update(TimeSpan.FromTicks(5));
        Assert.True(player.IsCompleted);
        player.Play(clip, restart: true);
        Assert.False(player.IsCompleted);
        Assert.Equal(0, player.FrameIndex);
        var other = new AnimationClip([8, 9], TimeSpan.FromTicks(10));
        player.Play(other);
        Assert.Same(other, player.Clip);
        Assert.Equal(8, player.FrameIndex);
    }

    [Fact]
    public void HandlesTimeSpanMaxValueWithoutOverflowOrPerFrameIteration()
    {
        var looping = new AnimationPlayer(new AnimationClip([0, 1, 2], TimeSpan.FromTicks(10)));
        looping.Update(TimeSpan.FromTicks(29));
        looping.Update(TimeSpan.MaxValue);
        Assert.Equal((int)(((ulong)long.MaxValue + 29) % 30 / 10), looping.FrameIndex);
        var single = new AnimationPlayer(new AnimationClip([6], TimeSpan.MaxValue, loop: false));
        single.Update(TimeSpan.FromTicks(1));
        single.Update(TimeSpan.MaxValue);
        Assert.Equal(6, single.FrameIndex);
        Assert.True(single.IsCompleted);
    }

    [Fact]
    public void PlayersSharingClipKeepIndependentTime()
    {
        var clip = new AnimationClip([2, 8], TimeSpan.FromTicks(10));
        var first = new AnimationPlayer(clip);
        var second = new AnimationPlayer(clip);
        first.Update(TimeSpan.FromTicks(10));
        second.Update(TimeSpan.Zero);
        Assert.Equal(8, first.FrameIndex);
        Assert.Equal(2, second.FrameIndex);
    }
}
