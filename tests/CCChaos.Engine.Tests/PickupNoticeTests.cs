using CCChaos.Game;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class PickupNoticeTests
{
    [Fact]
    public void AddShowsTheItemNameQuantityAndInitialPop()
    {
        var feed = new PickupNoticeFeed();
        feed.Add("wood", "Madeira", 3);
        feed.Add("stone", "Pedra", 1);

        Assert.Equal(2, feed.Count);
        PickupNotice wood = feed.Notices[0];
        Assert.Equal("wood", wood.ItemId);
        Assert.Equal("Madeira", wood.DisplayName);
        Assert.Equal(3, wood.Quantity);
        Assert.Equal("3", wood.QuantityText);
        Assert.Equal(PickupNoticeFeed.DurationMs, wood.TimeLeftMs);
        Assert.Equal(1f, wood.Transparency);
        Assert.Equal(1f + 500f / 900f, wood.PopScale, 4);
        Assert.Equal(1f + 500f / 900f, feed.Notices[1].PopScale, 4);
        feed.Update(TimeSpan.FromMilliseconds(500));
        Assert.Equal(1f, feed.Notices[0].PopScale, 4);
        Assert.Equal(1f, feed.Notices[1].PopScale, 4);
    }

    [Fact]
    public void SameItemMergesQuantityAndRefreshesTheTimerInTheOriginalSlot()
    {
        var feed = new PickupNoticeFeed();
        feed.Add("wood", "Madeira", 2);
        feed.Add("stone", "Pedra", 1);
        feed.Update(TimeSpan.FromMilliseconds(4000));
        Assert.True(feed.Notices[0].TimeLeftMs < 0);
        Assert.True(feed.Notices[0].Transparency < 1f);

        feed.Add("wood", "Madeira", 3);

        Assert.Equal(2, feed.Count);
        Assert.Equal("wood", feed.Notices[0].ItemId);
        Assert.Equal(5, feed.Notices[0].Quantity);
        Assert.Equal("5", feed.Notices[0].QuantityText);
        Assert.Equal(PickupNoticeFeed.DurationMs, feed.Notices[0].TimeLeftMs);
        Assert.Equal(1f, feed.Notices[0].Transparency);
        Assert.Equal("stone", feed.Notices[1].ItemId);
    }

    [Fact]
    public void UpdateHoldsForTheFullDurationThenFadesAndRemovesAtStardewRate()
    {
        var feed = new PickupNoticeFeed();
        feed.Add("wood", "Madeira", 1);

        feed.Update(TimeSpan.FromMilliseconds(PickupNoticeFeed.DurationMs));
        Assert.Equal(1, feed.Count);
        Assert.Equal(1f, feed.Notices[0].Transparency);

        feed.Update(TimeSpan.FromMilliseconds(1));
        Assert.Equal(1, feed.Count);
        Assert.Equal(1f - PickupNoticeFeed.FadePerUpdate, feed.Notices[0].Transparency, 4);

        for (int i = 0; i < 49; i++) feed.Update(TimeSpan.FromMilliseconds(1));
        Assert.Equal(1, feed.Count);
        Assert.Equal(0f, feed.Notices[0].Transparency, 4);

        feed.Update(TimeSpan.FromMilliseconds(1));
        Assert.Equal(0, feed.Count);
    }

    [Fact]
    public void UpdateRejectsNegativeElapsedAndZeroIsANoOp()
    {
        var feed = new PickupNoticeFeed();
        feed.Add("wood", "Madeira", 2);
        feed.Update(TimeSpan.Zero);

        Assert.Equal(1, feed.Count);
        Assert.Equal(PickupNoticeFeed.DurationMs, feed.Notices[0].TimeLeftMs);
        Assert.Throws<ArgumentOutOfRangeException>(() => feed.Update(TimeSpan.FromMilliseconds(-1)));
    }

    [Fact]
    public void ClearRemovesAllNoticesAndInvalidInputsAreRejected()
    {
        var feed = new PickupNoticeFeed();
        Assert.Throws<ArgumentNullException>(() => feed.Add(null!, "Madeira", 1));
        Assert.Throws<ArgumentException>(() => feed.Add(" ", "Madeira", 1));
        Assert.Throws<ArgumentNullException>(() => feed.Add("wood", null!, 1));
        Assert.Throws<ArgumentException>(() => feed.Add("wood", " ", 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => feed.Add("wood", "Madeira", 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => feed.Add("wood", "Madeira", -2));

        feed.Add("wood", "Madeira", 1);
        feed.Add("stone", "Pedra", 2);
        feed.Clear();
        Assert.Equal(0, feed.Count);
    }
}
