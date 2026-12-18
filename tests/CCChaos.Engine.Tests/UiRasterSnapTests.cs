using CCChaos.Engine.Rendering;
using CCChaos.Game;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class UiRasterSnapTests
{
    public static IEnumerable<object[]> UiScales()
    {
        for (int percent = 75; percent <= 150; percent += 5)
        {
            yield return [percent / 100f];
        }
    }

    [Fact]
    public void IdentityKeepsHistoricalGeometryUntouched()
    {
        var bounds = new Rectangle(97, 240, 286, 22);

        Assert.Equal(bounds.X, UiRasterSnap.Snap(bounds, 1f).Left);
        Assert.Equal(bounds.Y, UiRasterSnap.Snap(bounds, 1f).Top);
        Assert.Equal(bounds.Width, UiRasterSnap.Snap(bounds, 1f).Width);
        Assert.Equal(bounds.Height, UiRasterSnap.Snap(bounds, 1f).Height);
        Assert.Equal(new Vector2(3.5f, 4.25f), UiRasterSnap.SnapPosition(new Vector2(3.5f, 4.25f), 1f));
        Assert.Equal(new Vector2(16, 16), UiRasterSnap.SnapSize(new Vector2(16, 16), 1f));
        Assert.Equal(Vector2.One, UiRasterSnap.SnapDrawScale(new Vector2(16, 24), 1f));
    }

    [Theory]
    [MemberData(nameof(UiScales))]
    public void DrawScaleKeepsSnappedSizeAfterTheUiTransform(float scale)
    {
        var sourceSize = new Vector2(16, 24);

        Vector2 drawScale = UiRasterSnap.SnapDrawScale(sourceSize, scale);
        Vector2 snapped = UiRasterSnap.SnapSize(sourceSize, scale);

        Assert.True(drawScale.X > 0f && drawScale.Y > 0f);
        Assert.Equal(snapped.X, sourceSize.X * scale * drawScale.X, 4);
        Assert.Equal(snapped.Y, sourceSize.Y * scale * drawScale.Y, 4);
    }

    [Theory]
    [InlineData(75, 1f)]
    [InlineData(85, 14f / 13.6f)]
    [InlineData(100, 1f)]
    [InlineData(125, 1f)]
    [InlineData(150, 1f)]
    public void SixteenPixelIconDrawScaleDoesNotApplyTheUiScaleTwice(int percent, float expected)
    {
        Vector2 drawScale = UiRasterSnap.SnapDrawScale(new Vector2(16, 16), percent / 100f);

        Assert.Equal(expected, drawScale.X, 4);
        Assert.Equal(expected, drawScale.Y, 4);
    }

    [Fact]
    public void DrawScaleForZeroOrNegativeSourceStaysEmpty()
    {
        Assert.Equal(Vector2.Zero, UiRasterSnap.SnapDrawScale(new Vector2(0, 16), 0.75f));
        Assert.Equal(Vector2.Zero, UiRasterSnap.SnapDrawScale(new Vector2(16, -1), 0.75f));
    }

    [Theory]
    [MemberData(nameof(UiScales))]
    public void SnappedBoundsLandOnWholeInternalPixels(float scale)
    {
        var bounds = new Rectangle(97, 240, 286, 22);

        UiRasterRect snapped = UiRasterSnap.Snap(bounds, scale);

        Assert.Equal(MathF.Round(bounds.Left * scale, MidpointRounding.AwayFromZero), snapped.Left);
        Assert.Equal(MathF.Round(bounds.Top * scale, MidpointRounding.AwayFromZero), snapped.Top);
        Assert.Equal(MathF.Round(bounds.Right * scale, MidpointRounding.AwayFromZero),
            snapped.Left + snapped.Width);
        Assert.Equal(MathF.Round(bounds.Bottom * scale, MidpointRounding.AwayFromZero),
            snapped.Top + snapped.Height);
        Assert.True(snapped.Width >= 1);
        Assert.True(snapped.Height >= 1);
    }

    [Theory]
    [MemberData(nameof(UiScales))]
    public void AdjacentRectanglesShareTheSameSnappedEdge(float scale)
    {
        var left = new Rectangle(10, 10, 12, 12);
        var right = new Rectangle(22, 10, 12, 12);

        UiRasterRect first = UiRasterSnap.Snap(left, scale);
        UiRasterRect second = UiRasterSnap.Snap(right, scale);

        Assert.Equal(first.Left + first.Width, second.Left);
        Assert.Equal(first.Top, second.Top);
        Assert.Equal(first.Height, second.Height);
    }

    [Theory]
    [InlineData(75, 12, 12)]
    [InlineData(85, 14, 14)]
    [InlineData(100, 16, 16)]
    [InlineData(125, 20, 20)]
    [InlineData(150, 24, 24)]
    public void SixteenPixelIconsKeepAWholeInternalSize(int percent, float width, float height)
    {
        Vector2 size = UiRasterSnap.SnapSize(new Vector2(16, 16), percent / 100f);

        Assert.Equal(width, size.X);
        Assert.Equal(height, size.Y);
        Assert.Equal(MathF.Round(size.X), size.X);
        Assert.Equal(MathF.Round(size.Y), size.Y);
    }

    [Theory]
    [InlineData(75)]
    [InlineData(85)]
    [InlineData(125)]
    [InlineData(150)]
    public void OnePixelBordersNeverDisappear(int percent)
    {
        float scale = percent / 100f;
        var border = new Rectangle(4, 4, 100, 1);

        UiRasterRect snapped = UiRasterSnap.Snap(border, scale);

        Assert.True(snapped.Width >= 1);
        Assert.True(snapped.Height >= 1);
    }

    [Theory]
    [MemberData(nameof(UiScales))]
    public void HotbarAndMenuStayInsideTheInternalRaster(float scale)
    {
        var internalSize = new Point(480, 270);
        var state = new DemoUiState(internalSize, (int)MathF.Round(scale * 100));
        var hotbar = state.HotbarBounds;
        UiRasterRect snapped = UiRasterSnap.Snap(hotbar, scale);

        Assert.True(snapped.Left >= 0);
        Assert.True(snapped.Top >= 0);
        Assert.True(snapped.Left + snapped.Width <= internalSize.X);
        Assert.True(snapped.Top + snapped.Height <= internalSize.Y);
    }

    [Fact]
    public void ZeroSizedRectanglesStayEmpty()
    {
        Assert.Equal(default, UiRasterSnap.Snap(new Rectangle(10, 10, 0, 5), 0.75f));
        Assert.Equal(Vector2.Zero, UiRasterSnap.SnapSize(new Vector2(0, 4), 0.75f));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void InvalidScaleIsRejected(float scale)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UiRasterSnap.Snap(Rectangle.Empty, scale));
        Assert.Throws<ArgumentOutOfRangeException>(() => UiRasterSnap.SnapPosition(Vector2.Zero, scale));
        Assert.Throws<ArgumentOutOfRangeException>(() => UiRasterSnap.SnapSize(new Vector2(1, 1), scale));
        Assert.Throws<ArgumentOutOfRangeException>(() => UiRasterSnap.SnapDrawScale(new Vector2(1, 1), scale));
    }
}
