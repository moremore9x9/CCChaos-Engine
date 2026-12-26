using CCChaos.Game;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Geometria pura do modal de comércio: abas Comprar/Inventário no topo, ofertas em largura
/// total com até quatro linhas visíveis e barra de rolagem lateral na vista Comprar (sem
/// botões de paginação, quantidade ou ação), e o inventário completo de 12 slots (como o
/// baú) na vista Inventário. O mesmo layout serve desenho e hit testing em 480x270, 320x200
/// e 800x600.
/// </summary>
public sealed class CommerceMenuLayoutTests
{
    public static TheoryData<int, int, int> Sizes() => new()
    {
        { 480, 270, 4 },
        { 320, 200, 2 },
        { 800, 600, 4 },
    };

    [Theory]
    [MemberData(nameof(Sizes))]
    public void GeometryFitsViewportAndKeepsEveryRegionSeparated(int width, int height,
        int expectedRows)
    {
        var layout = new CommerceMenuLayout(new Point(width, height), EntryCount: 7,
            SelectedIndex: 0, ScrollOffset: 0);
        Rectangle panel = layout.Panel;

        Assert.True(panel.X >= 0 && panel.Y >= 0 && panel.Right <= width && panel.Bottom <= height);
        Assert.True(panel.Width <= 452 && panel.Height <= 264);
        Assert.Equal(expectedRows, layout.VisibleRows);
        Assert.InRange(layout.VisibleRows, CommerceMenuLayout.MinimumVisibleOffers,
            CommerceMenuLayout.MaximumVisibleOffers);
        Assert.True(panel.Contains(layout.Close));
        Assert.False(layout.Close.Contains(layout.Status));

        Assert.True(panel.Contains(layout.BuyTab));
        Assert.True(panel.Contains(layout.SellTab));
        Assert.Equal(layout.BuyTab.Right + CommerceMenuLayout.TabGap, layout.SellTab.Left);
        Assert.False(layout.BuyTab.Intersects(layout.SellTab));
        Assert.False(layout.BuyTab.Intersects(layout.Close));
        Assert.False(layout.SellTab.Intersects(layout.Close));
        Assert.True(layout.SellTab.Right < layout.Status.X);
        Assert.True(layout.SellTab.Bottom < layout.Row(0).Top);

        for (int index = 0; index < layout.VisibleRows; index++)
        {
            Rectangle row = layout.Row(index);
            Assert.True(panel.Contains(row));
            Assert.Equal(panel.Width - 32, row.Width);
            Assert.True(row.Right < layout.ScrollUp.Left);
            Rectangle icon = layout.OfferIcon(index);
            Assert.True(row.Contains(icon));
            Assert.Equal(layout.OfferIconSize, icon.Width);
            Assert.Equal(layout.OfferIconSize, icon.Height);
            Assert.True(icon.Right <= row.X + layout.OfferTextOffset);
            Assert.True(row.Bottom < layout.DetailFirst.Y);
            if (index > 0) Assert.True(layout.Row(index - 1).Bottom < row.Top);
        }

        Assert.True(layout.DetailFirst.Y < layout.DetailSecond.Y);
        Assert.True(layout.DetailSecond.Y < layout.Feedback.Y);
        Assert.True(layout.Feedback.Y < layout.FooterClose.Y);
        Assert.True(panel.Contains(layout.FooterClose));
        Assert.False(layout.FooterClose.Contains(layout.Feedback));
    }

    public static TheoryData<int, int, int, int, int, float> OfferRowMetrics() => new()
    {
        { 480, 270, 4, 34, 32, 1.5f },
        { 320, 200, 2, 34, 32, 1.25f },
        { 800, 600, 4, 34, 32, 1.5f },
    };

    [Theory]
    [MemberData(nameof(OfferRowMetrics))]
    public void OfferRowsUseAvailableHeightAndScaleIconAndName(int width, int height,
        int expectedRows, int expectedPitch, int expectedIconSize, float expectedTextScale)
    {
        var layout = new CommerceMenuLayout(new Point(width, height), EntryCount: 15,
            SelectedIndex: 0, ScrollOffset: 0);

        Assert.Equal(expectedRows, layout.VisibleRows);
        Assert.Equal(expectedPitch, layout.RowPitch);
        Assert.Equal(expectedPitch - 1, layout.RowHeight);
        Assert.Equal(expectedIconSize, layout.OfferIconSize);
        Assert.Equal(CommerceMenuLayout.OfferIconPadding + expectedIconSize
            + CommerceMenuLayout.OfferTextGap, layout.OfferTextOffset);
        Assert.Equal(expectedTextScale, layout.OfferTextScale, precision: 2);
        Assert.True(layout.RowPitch > 20);
        Assert.True(layout.OfferIconSize > 19);

        Rectangle last = layout.Row(layout.VisibleRows - 1);
        Assert.True(last.Bottom <= layout.DetailFirst.Y - 4);
        Assert.True(last.Bottom >= layout.DetailFirst.Y - 28);
        Rectangle icon = layout.OfferIcon(layout.VisibleRows - 1);
        Assert.True(icon.Height <= layout.RowHeight);
        Assert.Equal(layout.OfferIconSize, icon.Height);
        Assert.Equal(icon.Right + CommerceMenuLayout.OfferTextGap, last.X + layout.OfferTextOffset);

        for (int index = 0; index < layout.VisibleRows; index++)
            Assert.Equal(layout.RowPitch - 1, layout.Row(index).Height);
    }

    [Theory]
    [MemberData(nameof(Sizes))]
    public void ScrollWindowMapsVisibleRowsToAbsoluteEntries(int width, int height, int visibleRows)
    {
        var layout = new CommerceMenuLayout(new Point(width, height), EntryCount: 20,
            SelectedIndex: 0, ScrollOffset: 0);
        Assert.Equal(visibleRows, layout.VisibleRows);
        Assert.Equal(0, layout.CurrentScroll);
        Assert.Equal(0, layout.FirstEntry);
        Assert.Equal(visibleRows, layout.VisibleEntries);
        Assert.False(layout.CanScrollUp);
        Assert.True(layout.CanScrollDown);
        Assert.True(layout.HasScrollBar);
        Assert.Equal(20 - visibleRows, layout.MaxScroll);

        for (int index = 0; index < visibleRows; index++)
            Assert.Equal(index, layout.EntryAt(Center(layout.Row(index))));

        var last = layout with { ScrollOffset = layout.MaxScroll };
        Assert.Equal(20 - visibleRows, last.CurrentScroll);
        Assert.Equal(last.CurrentScroll, last.FirstEntry);
        Assert.Equal(visibleRows, last.VisibleEntries);
        Assert.True(last.CanScrollUp);
        Assert.False(last.CanScrollDown);
        for (int index = 0; index < visibleRows; index++)
            Assert.Equal(last.FirstEntry + index, last.EntryAt(Center(last.Row(index))));
        Assert.Equal(-1, last.EntryAt(new Point(last.Panel.X + 1, last.Panel.Y + 1)));
        Assert.Equal(-1, last.EntryAt(Center(last.ScrollThumb)));
        Assert.Throws<ArgumentOutOfRangeException>(() => last.Row(visibleRows));
        Assert.Throws<ArgumentOutOfRangeException>(() => last.Row(-1));

        var partial = layout with { EntryCount = visibleRows - 1, ScrollOffset = 0 };
        Assert.Equal(0, partial.CurrentScroll);
        Assert.Equal(visibleRows - 1, partial.VisibleEntries);
        Assert.Equal(0, partial.EntryAt(Center(partial.Row(0))));
        Assert.Equal(visibleRows - 2, partial.EntryAt(Center(partial.Row(visibleRows - 2))));
        Assert.Equal(-1, partial.EntryAt(Center(partial.Row(visibleRows - 1))));
        Assert.False(partial.HasScrollBar);

        Assert.Equal(0, (layout with { ScrollOffset = -5 }).CurrentScroll);
        Assert.Equal(layout.MaxScroll, (layout with { ScrollOffset = 999 }).CurrentScroll);
    }

    [Theory]
    [MemberData(nameof(Sizes))]
    public void ScrollThumbTracksOffsetAndDragStaysWithinRunner(int width, int height, int _)
    {
        var layout = new CommerceMenuLayout(new Point(width, height), EntryCount: 20,
            SelectedIndex: 0, ScrollOffset: 0);
        Rectangle runner = layout.ScrollRunner;
        Assert.True(layout.Panel.Contains(layout.ScrollUp));
        Assert.True(layout.Panel.Contains(layout.ScrollDown));
        Assert.True(layout.Panel.Contains(runner));
        Assert.True(layout.ScrollUp.Bottom < layout.ScrollDown.Top);
        Assert.True(layout.ScrollUp.Height == CommerceMenuLayout.ScrollArrowSize);
        Assert.True(layout.ScrollDown.Height == CommerceMenuLayout.ScrollArrowSize);
        Assert.True(runner.Width > 0 && runner.Height > 0);
        Assert.False(layout.ScrollUp.Intersects(layout.Row(0)));
        Assert.False(layout.ScrollDown.Intersects(layout.Row(layout.VisibleRows - 1)));

        Rectangle first = layout.ScrollThumbFor(0);
        Rectangle last = layout.ScrollThumbFor(layout.MaxScroll);
        Assert.Equal(runner.Top, first.Top);
        Assert.Equal(runner.Bottom, last.Bottom);
        Assert.True(first.Height >= Math.Min(CommerceMenuLayout.MinimumScrollThumbHeight,
            runner.Height));
        Assert.True(first.Width > runner.Width);
        Assert.True(layout.ScrollThumbFor(-5).Top == first.Top);
        Assert.True(layout.ScrollThumbFor(999).Bottom == runner.Bottom);

        int previousTop = first.Top;
        for (int offset = 0; offset <= layout.MaxScroll; offset++)
        {
            Rectangle thumb = layout.ScrollThumbFor(offset);
            Assert.True(thumb.Top >= runner.Top);
            Assert.True(thumb.Bottom <= runner.Bottom);
            Assert.True(thumb.Top >= previousTop);
            previousTop = thumb.Top;
        }

        Assert.Equal(0, layout.ScrollForThumbTop(runner.Top));
        Assert.Equal(layout.MaxScroll, layout.ScrollForThumbTop(runner.Bottom));
        Assert.Equal(0, layout.ScrollForThumbCenter(runner.Top));
        Assert.Equal(layout.MaxScroll, layout.ScrollForThumbCenter(runner.Bottom));
        Assert.Equal(0, layout.ScrollForThumbCenter(runner.Top - 100));
        Assert.Equal(layout.MaxScroll, layout.ScrollForThumbCenter(runner.Bottom + 100));
        int maxTop = runner.Bottom - layout.ScrollThumbHeight;
        int travel = Math.Max(0, maxTop - runner.Top);
        int tolerance = (travel + 2 * layout.MaxScroll - 1) / (2 * layout.MaxScroll) + 1;
        for (int top = runner.Top; top <= maxTop; top++)
        {
            int recovered = layout.ScrollForThumbTop(top);
            Assert.InRange(recovered, 0, layout.MaxScroll);
            Rectangle roundTrip = layout.ScrollThumbFor(recovered);
            Assert.InRange(roundTrip.Top, top - tolerance, top + tolerance);
        }
    }

    [Fact]
    public void ScrollBarExistsOnlyInBuyViewWhenEntriesExceedVisibleRows()
    {
        var buy = new CommerceMenuLayout(new Point(480, 270), EntryCount: 4,
            SelectedIndex: 0, ScrollOffset: 0);
        Assert.False(buy.HasScrollBar);
        Assert.False(buy.CanScrollUp);
        Assert.False(buy.CanScrollDown);
        Assert.Equal(0, buy.MaxScroll);

        var overflowing = buy with { EntryCount = 5 };
        Assert.True(overflowing.HasScrollBar);
        Assert.True(overflowing.CanScrollDown);

        Assert.False((buy with { EntryCount = 5, Selling = true }).HasScrollBar);
        var empty = buy with { EntryCount = 0 };
        Assert.False(empty.HasScrollBar);
        Assert.Equal(0, empty.VisibleEntries);
        Assert.False(empty.HasScrollBar);
    }

    public static TheoryData<int, int, int> InventorySizes() => new()
    {
        { 320, 200, 23 },
        { 480, 270, 28 },
        { 800, 600, 28 },
    };

    [Theory]
    [MemberData(nameof(InventorySizes))]
    public void TabsSwitchViewsAndOnlyInventoryViewHitTestsChestStyleSlots(int width, int height,
        int expectedPitch)
    {
        var buy = new CommerceMenuLayout(new Point(width, height), EntryCount: 5, SelectedIndex: 0,
            ScrollOffset: 0);
        Assert.Equal(CommerceMenuLayout.BuyTabIndex, buy.TabAt(Center(buy.BuyTab)));
        Assert.Equal(CommerceMenuLayout.SellTabIndex, buy.TabAt(Center(buy.SellTab)));
        Assert.Equal(-1, buy.TabAt(new Point(buy.Panel.X, buy.Panel.Y)));
        Assert.True(buy.EntryAt(Center(buy.Row(0))) >= 0);
        Assert.Equal(-1, buy.InventorySlotAt(Center(buy.InventorySlot(0))));

        var sell = buy with { Selling = true, ScrollOffset = 3 };
        Assert.Equal(CommerceMenuLayout.BuyTabIndex, sell.TabAt(Center(sell.BuyTab)));
        Assert.Equal(CommerceMenuLayout.SellTabIndex, sell.TabAt(Center(sell.SellTab)));
        Assert.False(sell.HasScrollBar);
        Assert.Equal(-1, sell.EntryAt(Center(sell.Row(0))));
        Assert.Equal(-1, sell.EntryAt(Center(sell.ScrollThumb)));

        Assert.Equal(12, CommerceMenuLayout.InventoryColumns);
        Assert.Equal(1, CommerceMenuLayout.InventoryRows);
        Assert.Equal(12, CommerceMenuLayout.InventorySlotCount);
        Assert.Equal(expectedPitch, sell.InventoryPitch);
        Assert.Equal(12 * expectedPitch, sell.InventoryWidth);

        var slots = new Rectangle[CommerceMenuLayout.InventorySlotCount];
        for (int index = 0; index < slots.Length; index++)
        {
            Rectangle slot = sell.InventorySlot(index);
            slots[index] = slot;
            Assert.Equal(expectedPitch - 2, slot.Width);
            Assert.Equal(expectedPitch - 2, slot.Height);
            Assert.True(sell.Panel.Contains(slot));
            Assert.False(slot.Intersects(sell.Close));
            Assert.False(slot.Intersects(sell.BuyTab));
            Assert.False(slot.Intersects(sell.SellTab));
            Assert.True(slot.Top > sell.InventoryLabel.Y);
            Assert.True(slot.Bottom < sell.Feedback.Y);
            Assert.Equal(index, sell.InventorySlotAt(Center(slot)));
            for (int earlier = 0; earlier < index; earlier++)
                Assert.False(slots[earlier].Intersects(slot));
        }
        Assert.Equal(slots[0].X, sell.InventoryLabel.X);
        Assert.Equal(-1, sell.InventorySlotAt(new Point(sell.Panel.X, sell.Panel.Y)));
        Assert.Equal(-1, sell.InventorySlotAt(new Point(slots[0].Left - 1, slots[0].Center.Y)));
        Assert.Throws<ArgumentOutOfRangeException>(() => sell.InventorySlot(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => sell.InventorySlot(12));
    }

    private static Point Center(Rectangle rectangle) =>
        new(rectangle.X + rectangle.Width / 2, rectangle.Y + rectangle.Height / 2);
}
