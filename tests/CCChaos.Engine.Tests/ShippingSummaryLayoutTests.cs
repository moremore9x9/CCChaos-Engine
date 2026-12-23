using CCChaos.Game;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>Geometria pura do resumo noturno: visão geral por categoria e detalhe paginado.</summary>
public sealed class ShippingSummaryLayoutTests
{
    [Theory]
    [InlineData(0, 1, 0)]
    [InlineData(1, 1, 1)]
    [InlineData(6, 1, 6)]
    [InlineData(7, 2, 6)]
    [InlineData(12, 2, 6)]
    [InlineData(13, 3, 6)]
    public void OverviewPaginatesCategoriesAndOmitsEmptyRows(int categoryCount, int pages, int firstRows)
    {
        var layout = new ShippingSummaryLayout(new Point(480, 270), ShippingSummaryViewMode.Overview,
            categoryCount, 0, 0);

        Assert.Equal(pages, layout.PageCount);
        Assert.Equal(0, layout.CurrentPage);
        Assert.Equal(0, layout.FirstIndex);
        Assert.Equal(firstRows, layout.VisibleRows);
        Assert.False(layout.CanGoPrevious);
        Assert.Equal(pages > 1, layout.CanGoNext);
        Assert.False(layout.HasBack);
    }

    [Fact]
    public void DetailPageClampsAndReportsRemainingLinesOnTheLastPage()
    {
        var clampedHigh = new ShippingSummaryLayout(new Point(480, 270),
            ShippingSummaryViewMode.CategoryDetail, 3, 9, 99);
        Assert.Equal(2, clampedHigh.CurrentPage);
        Assert.Equal(8, clampedHigh.FirstIndex);
        Assert.Equal(1, clampedHigh.VisibleRows);
        Assert.True(clampedHigh.CanGoPrevious);
        Assert.False(clampedHigh.CanGoNext);
        Assert.True(clampedHigh.HasBack);

        var clampedLow = new ShippingSummaryLayout(new Point(480, 270),
            ShippingSummaryViewMode.CategoryDetail, 3, 12, -5);
        Assert.Equal(0, clampedLow.CurrentPage);
        Assert.Equal(0, clampedLow.FirstIndex);
        Assert.Equal(4, clampedLow.VisibleRows);
        Assert.False(clampedLow.CanGoPrevious);
        Assert.True(clampedLow.CanGoNext);

        var last = new ShippingSummaryLayout(new Point(480, 270),
            ShippingSummaryViewMode.CategoryDetail, 3, 12, 2);
        Assert.Equal(8, last.FirstIndex);
        Assert.Equal(4, last.VisibleRows);
        Assert.False(last.CanGoNext);
    }

    [Theory]
    [InlineData(480, 270)]
    [InlineData(320, 200)]
    [InlineData(800, 600)]
    public void PanelIsAdaptiveAndControlsStayInside(int width, int height)
    {
        foreach (ShippingSummaryViewMode view in Enum.GetValues<ShippingSummaryViewMode>())
        {
            var layout = new ShippingSummaryLayout(new Point(width, height), view,
                7, 36, 0);
            Rectangle panel = layout.Panel;
            var logical = new Rectangle(0, 0, width, height);

            Assert.True(logical.Contains(panel));
            Assert.InRange(panel.Width, 1, ShippingSummaryLayout.MaximumPanelWidth);
            Assert.InRange(panel.Height, 1, ShippingSummaryLayout.MaximumPanelHeight);
            Assert.True(panel.Contains(layout.Close));
            Assert.True(panel.Contains(layout.TotalBand));
            Assert.True(panel.Contains(layout.Previous));
            Assert.True(panel.Contains(layout.Next));
            Assert.True(panel.Contains(layout.Confirm));
            Assert.False(layout.Previous.Intersects(layout.Next));
            Assert.False(layout.Previous.Intersects(layout.Confirm));
            Assert.False(layout.Next.Intersects(layout.Confirm));
            if (view == ShippingSummaryViewMode.CategoryDetail)
            {
                Assert.True(panel.Contains(layout.Back));
                Assert.False(layout.Back.Intersects(layout.Previous));
                Assert.False(layout.Back.Intersects(layout.Confirm));
            }
        }
    }

    [Theory]
    [InlineData(480, 270)]
    [InlineData(320, 200)]
    public void RowsDoNotOverlapFooterOrEachOther(int width, int height)
    {
        foreach (ShippingSummaryViewMode view in Enum.GetValues<ShippingSummaryViewMode>())
        {
            var layout = new ShippingSummaryLayout(new Point(width, height), view, 7, 36, 0);
            Rectangle panel = layout.Panel;
            Rectangle? previousRow = null;
            for (int index = 0; index < layout.VisibleRows; index++)
            {
                Rectangle row = layout.Row(index);
                Assert.True(panel.Contains(row));
                Assert.True(layout.ContentBounds.Contains(row));
                Assert.False(row.Intersects(layout.TotalBand));
                Assert.False(row.Intersects(layout.Previous));
                Assert.False(row.Intersects(layout.Next));
                Assert.False(row.Intersects(layout.Confirm));
                if (view == ShippingSummaryViewMode.CategoryDetail)
                    Assert.False(row.Intersects(layout.Back));
                if (previousRow is Rectangle prior)
                    Assert.False(prior.Intersects(row));
                previousRow = row;
            }
        }
    }

    [Fact]
    public void RowAtMatchesTheDrawnRowRectanglesAndRejectsGapsAndFooter()
    {
        var layout = new ShippingSummaryLayout(new Point(480, 270),
            ShippingSummaryViewMode.CategoryDetail, 1, 10, 0);

        for (int index = 0; index < layout.VisibleRows; index++)
        {
            Rectangle row = layout.Row(index);
            Assert.Equal(index, layout.RowAt(row.Center));
            Assert.Equal(index, layout.RowAt(new Point(row.X, row.Y)));
            Assert.Equal(index, layout.RowAt(new Point(row.Right - 1, row.Bottom - 1)));
        }

        Assert.Equal(-1, layout.RowAt(new Point(layout.ContentBounds.X,
            layout.ContentBounds.Y + ShippingSummaryLayout.DetailRowHeight)));
        Assert.Equal(-1, layout.RowAt(layout.TotalBand.Center));
        Assert.Equal(-1, layout.RowAt(layout.Confirm.Center));
        Assert.Equal(-1, layout.RowAt(new Point(-1, -1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => layout.Row(layout.VisibleRows));
    }

    [Fact]
    public void LargeViewportDoesNotStretchThePanelAcrossTheWholeScreen()
    {
        var layout = new ShippingSummaryLayout(new Point(1280, 720),
            ShippingSummaryViewMode.Overview, 7, 0, 0);

        Assert.Equal(ShippingSummaryLayout.MaximumPanelWidth, layout.Panel.Width);
        Assert.Equal(ShippingSummaryLayout.MaximumPanelHeight, layout.Panel.Height);
        Assert.True(layout.Panel.Width < 1280 / 2);
        Assert.True(layout.Panel.Height < 720 / 2);
    }
}
