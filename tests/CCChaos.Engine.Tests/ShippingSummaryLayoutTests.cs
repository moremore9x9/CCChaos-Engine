using CCChaos.Game;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>Geometria pura do modal de resumo da remessa e sua paginação.</summary>
public sealed class ShippingSummaryLayoutTests
{
    [Theory]
    [InlineData(0, 1, 0)]
    [InlineData(1, 1, 1)]
    [InlineData(9, 1, 9)]
    [InlineData(10, 2, 9)]
    [InlineData(18, 2, 9)]
    [InlineData(19, 3, 9)]
    [InlineData(36, 4, 9)]
    [InlineData(37, 5, 9)]
    [InlineData(160, 18, 9)]
    public void PagesDivideLinesInGroupsOfNine(int lineCount, int pages, int firstPageVisible)
    {
        var layout = new ShippingSummaryLayout(new Point(480, 270), lineCount, 0);

        Assert.Equal(pages, layout.PageCount);
        Assert.Equal(0, layout.CurrentPage);
        Assert.Equal(0, layout.FirstLine);
        Assert.Equal(firstPageVisible, layout.VisibleLines);
        Assert.False(layout.CanGoPrevious);
        Assert.Equal(pages > 1, layout.CanGoNext);
    }

    [Fact]
    public void PageClampsAndReportsRemainingLinesOnTheLastPage()
    {
        var clampedHigh = new ShippingSummaryLayout(new Point(480, 270), 10, 99);
        Assert.Equal(1, clampedHigh.CurrentPage);
        Assert.Equal(9, clampedHigh.FirstLine);
        Assert.Equal(1, clampedHigh.VisibleLines);
        Assert.True(clampedHigh.CanGoPrevious);
        Assert.False(clampedHigh.CanGoNext);

        var clampedLow = new ShippingSummaryLayout(new Point(480, 270), 36, -5);
        Assert.Equal(0, clampedLow.CurrentPage);
        Assert.Equal(0, clampedLow.FirstLine);
        Assert.Equal(9, clampedLow.VisibleLines);
        Assert.False(clampedLow.CanGoPrevious);
        Assert.True(clampedLow.CanGoNext);

        var last = new ShippingSummaryLayout(new Point(480, 270), 36, 3);
        Assert.Equal(27, last.FirstLine);
        Assert.Equal(9, last.VisibleLines);
        Assert.False(last.CanGoNext);
    }

    [Theory]
    [InlineData(480, 270)]
    [InlineData(320, 200)]
    public void ControlsStayInsidePanelAndRowsDoNotOverlap(int width, int height)
    {
        var layout = new ShippingSummaryLayout(new Point(width, height), 36, 0);
        Rectangle panel = layout.Panel;
        var logical = new Rectangle(0, 0, width, height);

        Assert.True(logical.Contains(panel));
        Assert.InRange(panel.Width, 1, 420);
        Assert.InRange(panel.Height, 1, 196);
        Assert.True(panel.Contains(layout.Close));
        Assert.True(panel.Contains(layout.Previous));
        Assert.True(panel.Contains(layout.Next));
        Assert.True(panel.Contains(layout.FooterClose));
        Assert.False(layout.Previous.Intersects(layout.Next));
        Assert.False(layout.Previous.Intersects(layout.FooterClose));
        Assert.False(layout.Next.Intersects(layout.FooterClose));

        Rectangle? previousRow = null;
        for (int index = 0; index < layout.VisibleLines; index++)
        {
            Rectangle row = layout.Row(index);
            Assert.True(panel.Contains(row));
            Assert.False(row.Intersects(layout.Previous));
            Assert.False(row.Intersects(layout.Next));
            Assert.False(row.Intersects(layout.FooterClose));
            if (previousRow is Rectangle prior)
                Assert.False(prior.Intersects(row));
            previousRow = row;
        }
    }
}
