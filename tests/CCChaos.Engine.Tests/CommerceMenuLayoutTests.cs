using CCChaos.Game;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Geometria pura do modal de comércio: o mesmo layout serve desenho e hit testing em
/// 480x270, 320x200 e 800x600 sem sobreposição, recursão ou seleção fora da página.
/// </summary>
public sealed class CommerceMenuLayoutTests
{
    public static TheoryData<int, int, int, int> Sizes() => new()
    {
        { 480, 270, 7, 7 },
        { 320, 200, 4, 4 },
        { 800, 600, 7, 7 },
    };

    [Theory]
    [MemberData(nameof(Sizes))]
    public void GeometryFitsViewportAndKeepsEveryRegionSeparated(int width, int height,
        int expectedRows, int entryCount)
    {
        var layout = new CommerceMenuLayout(new Point(width, height), entryCount, 0, 0);
        Rectangle panel = layout.Panel;

        Assert.True(panel.X >= 0 && panel.Y >= 0 && panel.Right <= width && panel.Bottom <= height);
        Assert.True(panel.Width <= 452 && panel.Height <= 244);
        Assert.Equal(expectedRows, layout.RowsPerPage);
        Assert.InRange(layout.RowsPerPage, 2, 7);
        Assert.True(panel.Contains(layout.Close));
        Assert.False(layout.Close.Contains(layout.Status));

        for (int index = 0; index < layout.RowsPerPage; index++)
        {
            Rectangle row = layout.Row(index);
            Assert.True(panel.Contains(row));
            Assert.True(row.Bottom < layout.DetailFirst.Y);
            if (index > 0) Assert.True(layout.Row(index - 1).Bottom < row.Top);
        }

        Assert.True(layout.DetailFirst.Y < layout.DetailSecond.Y);
        Assert.True(layout.DetailSecond.Y < layout.Action.Y);
        Assert.True(layout.Action.Bottom < layout.Feedback.Y);
        Assert.Equal(new Rectangle(panel.X + 10, layout.Panel.Bottom - 60, 18, 18), layout.Minus);
        Assert.Equal(new Rectangle(panel.X + 30, layout.Panel.Bottom - 60, 36, 18), layout.Quantity);
        Assert.Equal(new Rectangle(panel.X + 68, layout.Panel.Bottom - 60, 18, 18), layout.Plus);
        Assert.Equal(new Rectangle(panel.Right - 98, layout.Panel.Bottom - 60, 88, 18), layout.Action);
        Assert.True(layout.Minus.Right < layout.Quantity.Left);
        Assert.True(layout.Quantity.Right < layout.Plus.Left);
        Assert.True(layout.Plus.Right < layout.Action.Left);
        Assert.True(layout.Feedback.Y < layout.Previous.Y);
        Assert.True(panel.Contains(layout.Previous));
        Assert.True(panel.Contains(layout.Next));
        Assert.True(panel.Contains(layout.FooterClose));
        Assert.False(layout.Previous.Intersects(layout.Next));
        Assert.False(layout.Next.Intersects(layout.FooterClose));
        Assert.False(layout.Action.Intersects(layout.FooterClose));
    }

    [Theory]
    [MemberData(nameof(Sizes))]
    public void PaginationAndHitTestingMapVisibleRowsToAbsoluteEntries(int width, int height,
        int rowsPerPage, int _)
    {
        var layout = new CommerceMenuLayout(new Point(width, height), EntryCount: 20, SelectedIndex: 0, Page: 0);
        Assert.Equal(rowsPerPage, layout.RowsPerPage);
        Assert.Equal((20 + rowsPerPage - 1) / rowsPerPage, layout.PageCount);
        Assert.False(layout.CanGoPrevious);
        Assert.True(layout.CanGoNext);
        Assert.Equal(0, layout.FirstEntry);
        Assert.Equal(rowsPerPage, layout.VisibleEntries);

        int lastPage = layout.PageCount - 1;
        var last = layout with { Page = lastPage };
        Assert.True(last.CanGoPrevious);
        Assert.False(last.CanGoNext);
        Assert.Equal(lastPage * rowsPerPage, last.FirstEntry);
        Assert.Equal(20 - lastPage * rowsPerPage, last.VisibleEntries);
        Assert.Equal(last.FirstEntry, last.EntryAt(Center(last.Row(0))));
        if (last.VisibleEntries > 1)
            Assert.Equal(last.FirstEntry + 1, last.EntryAt(Center(last.Row(1))));
        if (last.VisibleEntries < rowsPerPage)
            Assert.Equal(-1, last.EntryAt(Center(last.Row(last.VisibleEntries))));
        Assert.Equal(-1, last.EntryAt(new Point(last.Panel.X + 1, last.Panel.Y + 1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => last.Row(rowsPerPage));
        Assert.Throws<ArgumentOutOfRangeException>(() => last.Row(-1));
    }

    [Fact]
    public void PageSelectionStaysVisibleEvenForEmptyOrOutOfRangePages()
    {
        var layout = new CommerceMenuLayout(new Point(480, 270), 20, 19, 99);
        Assert.Equal(3, layout.PageCount);
        Assert.Equal(0, layout.SelectionForPage(0));
        Assert.Equal(7, layout.SelectionForPage(1));
        Assert.Equal(14, layout.SelectionForPage(2));
        Assert.Equal(14, layout.SelectionForPage(50));
        Assert.Equal(0, layout.SelectionForPage(-4));

        Assert.Equal(0, new CommerceMenuLayout(new Point(480, 270), 1, 0, 0).SelectionForPage(0));
        Assert.Equal(-1, new CommerceMenuLayout(new Point(480, 270), 0, 0, 0).SelectionForPage(0));
        var empty = new CommerceMenuLayout(new Point(480, 270), 0, 0, 0);
        Assert.Equal(1, empty.PageCount);
        Assert.Equal(0, empty.VisibleEntries);
        Assert.Equal(-1, empty.EntryAt(Center(empty.Row(0))));
        Assert.False(empty.HasAction);
    }

    [Fact]
    public void ActionExistsOnlyWhenAnEntryIsSelected()
    {
        Assert.False(new CommerceMenuLayout(new Point(480, 270), 0, -1, 0).HasAction);
        Assert.False(new CommerceMenuLayout(new Point(480, 270), 1, -1, 0).HasAction);
        Assert.False(new CommerceMenuLayout(new Point(480, 270), 1, 1, 0).HasAction);
        Assert.True(new CommerceMenuLayout(new Point(480, 270), 1, 0, 0).HasAction);
    }

    private static Point Center(Rectangle rectangle) =>
        new(rectangle.X + rectangle.Width / 2, rectangle.Y + rectangle.Height / 2);
}
