using CCChaos.Game;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Geometria pura do modal de comércio no estilo da loja do Stardew Valley: painel
/// compacto de ofertas sem abas (até quatro ofertas visíveis e rolagem lateral) logo
/// acima do inventário completo do jogador, sempre visível no rodapé ao lado da caixa
/// de ouro. O mesmo layout serve desenho e hit testing em 480x270, 320x200, 320x180 e
/// 800x600.
/// </summary>
public sealed class CommerceMenuLayoutTests
{
    public static TheoryData<int, int, int> Sizes() => new()
    {
        { 480, 270, 4 },
        { 320, 200, 4 },
        { 320, 180, 4 },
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

        Assert.True(panel.X >= CommerceMenuLayout.ScreenMargin);
        Assert.True(panel.Y >= CommerceMenuLayout.ScreenMargin);
        Assert.True(panel.Right <= width - CommerceMenuLayout.ScreenMargin);
        Assert.True(panel.Bottom <= height);
        Assert.True(panel.Width <= CommerceMenuLayout.MaximumPanelWidth);
        Assert.Equal(expectedRows, layout.VisibleRows);
        Assert.InRange(layout.VisibleRows, CommerceMenuLayout.MinimumVisibleOffers,
            CommerceMenuLayout.MaximumVisibleOffers);
        Assert.Equal(CommerceMenuLayout.HeaderHeight
            + layout.VisibleRows * layout.RowPitch - 1 + CommerceMenuLayout.PanelBottomPadding,
            panel.Height);
        Assert.True(panel.Contains(layout.Close));
        Assert.True(layout.Title.X > panel.X);
        Assert.True(layout.Title.X < layout.Status.X);
        Assert.True(layout.Status.X < layout.Close.X);
        Assert.Equal(layout.Close.Y, layout.Title.Y - 3);
        Assert.Equal(layout.Close.Y, layout.Status.Y - 3);
        Assert.False(layout.Close.Contains(layout.Row(0)));
        Assert.True(layout.Close.Bottom <= layout.Row(0).Top);
        Assert.Equal(panel.Y + CommerceMenuLayout.HeaderHeight, layout.Row(0).Top);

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
            if (index > 0) Assert.True(layout.Row(index - 1).Bottom < row.Top);
        }

        Assert.Equal(panel.Bottom - CommerceMenuLayout.PanelBottomPadding,
            layout.Row(layout.VisibleRows - 1).Bottom);

        Assert.Equal(height - CommerceMenuLayout.ScreenMargin, layout.InventoryPanel.Bottom);
        Assert.True(layout.InventoryPanel.Right <= width - CommerceMenuLayout.ScreenMargin);
        Assert.False(panel.Intersects(layout.InventoryPanel));
        Assert.False(panel.Intersects(layout.GoldBox));
        Assert.False(layout.GoldBox.Intersects(layout.InventoryPanel));
        Assert.True(layout.GoldBox.X >= CommerceMenuLayout.ScreenMargin);
        Assert.Equal(layout.InventoryPanel.X - CommerceMenuLayout.GoldGap, layout.GoldBox.Right);
        Assert.Equal(panel.Bottom + CommerceMenuLayout.PanelGap, layout.InventoryPanel.Top);
    }

    [Fact]
    public void WindowHasNoTabOrBottomDetailAndHelpRegions()
    {
        foreach (string name in new[]
        {
            "BuyTab", "Detail", "Feedback", "TabWidth", "TabHeight", "BuyTabIndex",
        })
        {
            Assert.Null(typeof(CommerceMenuLayout).GetProperty(name));
            Assert.Null(typeof(CommerceMenuLayout).GetField(name));
        }
    }

    public static TheoryData<int, int, int, int, int, float> OfferRowMetrics() => new()
    {
        { 480, 270, 4, 34, 32, 1.5f },
        { 320, 200, 4, 33, 32, 1.25f },
        { 320, 180, 4, 28, 27, 1.25f },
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
        Assert.True(layout.RowPitch >= CommerceMenuLayout.MinimumRowPitch);
        Assert.True(layout.RowPitch <= CommerceMenuLayout.MaximumRowPitch);
        Assert.True(layout.OfferIconSize >= CommerceMenuLayout.MinimumOfferIconSize);
        Assert.True(layout.OfferIconSize <= CommerceMenuLayout.MaximumOfferIconSize);

        Rectangle last = layout.Row(layout.VisibleRows - 1);
        Assert.Equal(layout.Panel.Bottom - CommerceMenuLayout.PanelBottomPadding, last.Bottom);
        Assert.Equal(layout.Panel.Bottom + CommerceMenuLayout.PanelGap, layout.InventoryPanel.Top);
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
    public void ScrollBarExistsOnlyWhenEntriesExceedVisibleRows()
    {
        var layout = new CommerceMenuLayout(new Point(480, 270), EntryCount: 4,
            SelectedIndex: 0, ScrollOffset: 0);
        Assert.False(layout.HasScrollBar);
        Assert.False(layout.CanScrollUp);
        Assert.False(layout.CanScrollDown);
        Assert.Equal(0, layout.MaxScroll);

        var overflowing = layout with { EntryCount = 5 };
        Assert.True(overflowing.HasScrollBar);
        Assert.True(overflowing.CanScrollDown);

        var empty = layout with { EntryCount = 0 };
        Assert.False(empty.HasScrollBar);
        Assert.Equal(0, empty.VisibleEntries);
    }

    public static TheoryData<int, int, int> InventorySizes() => new()
    {
        { 320, 180, 20 },
        { 320, 200, 20 },
        { 480, 270, 28 },
        { 800, 600, 28 },
    };

    [Theory]
    [MemberData(nameof(InventorySizes))]
    public void InventoryIsAlwaysVisibleAndHitTestsEveryCapacity(int width, int height,
        int expectedPitch)
    {
        Assert.Equal(12, CommerceMenuLayout.InventoryColumns);
        Assert.Equal(28, CommerceMenuLayout.MaximumInventoryPitch);

        foreach (int count in new[] { 12, 24, 36 })
        {
            var layout = new CommerceMenuLayout(new Point(width, height), EntryCount: 5,
                SelectedIndex: 0, ScrollOffset: 0, InventoryCount: count);
            Assert.Equal(count, layout.InventorySlotCount);
            Assert.Equal(count / 12, layout.InventoryRows);
            Assert.Equal(expectedPitch, layout.InventoryPitch);
            Assert.Equal(12 * expectedPitch, layout.InventoryWidth);
            Assert.Equal(layout.InventoryWidth + 2 * CommerceMenuLayout.InventoryPanelPadding,
                layout.InventoryPanel.Width);
            Assert.Equal(layout.InventoryRows * expectedPitch + 6, layout.InventoryPanel.Height);
            Assert.True(layout.EntryAt(Center(layout.Row(0))) >= 0);
            Assert.True(layout.InventorySlotAt(Center(layout.InventorySlot(0))) == 0);

            var slots = new Rectangle[count];
            for (int index = 0; index < slots.Length; index++)
            {
                Rectangle slot = layout.InventorySlot(index);
                slots[index] = slot;
                Assert.Equal(expectedPitch - 2, slot.Width);
                Assert.Equal(expectedPitch - 2, slot.Height);
                Assert.True(layout.InventoryPanel.Contains(slot));
                Assert.False(slot.Intersects(layout.Panel));
                Assert.False(slot.Intersects(layout.Close));
                Assert.False(slot.Intersects(layout.GoldBox));
                Assert.Equal(index, layout.InventorySlotAt(Center(slot)));
                for (int earlier = 0; earlier < index; earlier++)
                    Assert.False(slots[earlier].Intersects(slot));
            }
            Assert.True(layout.Panel.Y >= CommerceMenuLayout.ScreenMargin);
            Assert.Equal(layout.InventoryPanel.Y - CommerceMenuLayout.PanelGap, layout.Panel.Bottom);
            Assert.Equal(layout.Panel.Bottom - CommerceMenuLayout.PanelBottomPadding,
                layout.Row(layout.VisibleRows - 1).Bottom);
            Assert.Equal(layout.InventoryPanel.X + CommerceMenuLayout.InventoryPanelPadding,
                slots[0].X);
            Assert.Equal(layout.InventoryPanel.Y + CommerceMenuLayout.InventoryPanelPadding,
                slots[0].Y);
            Assert.Equal(-1, layout.InventorySlotAt(new Point(layout.Panel.X, layout.Panel.Y)));
            Assert.Equal(-1, layout.InventorySlotAt(new Point(layout.InventoryPanel.X,
                layout.InventoryPanel.Y)));
            Assert.Equal(-1, layout.InventorySlotAt(new Point(slots[0].Left - 1,
                slots[0].Center.Y)));
            Assert.Throws<ArgumentOutOfRangeException>(() => layout.InventorySlot(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => layout.InventorySlot(count));
        }
    }

    public static TheoryData<int, int, int, int, int> CompactRowsWithExpandedInventory() => new()
    {
        { 320, 180, 12, 4, 28 },
        { 320, 180, 24, 4, 23 },
        { 320, 180, 36, 3, 24 },
        { 320, 200, 36, 4, 23 },
        { 480, 270, 36, 4, 34 },
    };

    [Theory]
    [MemberData(nameof(CompactRowsWithExpandedInventory))]
    public void CompactPanelAdaptsVisibleRowsAboveExpandedInventory(int width, int height,
        int inventoryCount, int expectedRows, int expectedPitch)
    {
        var layout = new CommerceMenuLayout(new Point(width, height), EntryCount: 15,
            SelectedIndex: 0, ScrollOffset: 0, InventoryCount: inventoryCount);
        Assert.Equal(expectedRows, layout.VisibleRows);
        Assert.Equal(expectedPitch, layout.RowPitch);
        Assert.True(layout.Panel.Y >= CommerceMenuLayout.ScreenMargin);
        Assert.Equal(layout.InventoryPanel.Y - CommerceMenuLayout.PanelGap, layout.Panel.Bottom);
        Assert.Equal(layout.Panel.Bottom - CommerceMenuLayout.PanelBottomPadding,
            layout.Row(layout.VisibleRows - 1).Bottom);
        Assert.True(layout.Panel.Contains(layout.ScrollUp));
        Assert.True(layout.Panel.Contains(layout.ScrollDown));
        Assert.True(layout.Panel.Contains(layout.ScrollRunner));
        Assert.True(layout.ScrollUp.Bottom < layout.ScrollDown.Top);
        Assert.True(layout.ScrollRunner.Height > 0);
    }

    private static Point Center(Rectangle rectangle) =>
        new(rectangle.X + rectangle.Width / 2, rectangle.Y + rectangle.Height / 2);
}
