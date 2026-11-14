using CCChaos.Engine.Rendering;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class SpriteSheetTests
{
    [Fact]
    public void MapsPaddedFramesInRowOrderWithoutIncludingGutters()
    {
        var sheet = new SpriteSheet(new Point(54, 72), new Point(16, 16), margin: 1, spacing: 2);

        Assert.Equal(3, sheet.Columns);
        Assert.Equal(4, sheet.Rows);
        Assert.Equal(12, sheet.FrameCount);
        Assert.Equal(new Rectangle(1, 1, 16, 16), sheet.GetFrameRectangle(0));
        Assert.Equal(new Rectangle(19, 1, 16, 16), sheet.GetFrameRectangle(1));
        Assert.Equal(new Rectangle(1, 19, 16, 16), sheet.GetFrameRectangle(3));
        Assert.Equal(new Rectangle(37, 55, 16, 16), sheet.GetFrameRectangle(11));
        Assert.Throws<ArgumentOutOfRangeException>(() => sheet.GetFrameRectangle(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => sheet.GetFrameRectangle(12));
    }

    [Fact]
    public void AllowsTightlyPackedAndSingleFrameSheets()
    {
        var packed = new SpriteSheet(new Point(32, 16), new Point(16, 16));
        Assert.Equal(new Rectangle(16, 0, 16, 16), packed.GetFrameRectangle(1));
        var single = new SpriteSheet(new Point(18, 18), new Point(16, 16), 1, int.MaxValue);
        Assert.Equal(1, single.FrameCount);
        Assert.Equal(new Rectangle(1, 1, 16, 16), single.GetFrameRectangle(0));
    }

    [Theory]
    [InlineData(0, 16, 0, 0)]
    [InlineData(16, 0, 0, 0)]
    [InlineData(16, 16, -1, 0)]
    [InlineData(16, 16, 0, -1)]
    [InlineData(17, 16, 0, 0)]
    [InlineData(16, 16, 1, 0)]
    [InlineData(16, 16, int.MaxValue, 0)]
    public void RejectsInvalidOrPartialGeometry(int textureLength, int frameLength, int margin, int spacing)
    {
        Assert.ThrowsAny<ArgumentException>(() => new SpriteSheet(new Point(textureLength), new Point(frameLength), margin, spacing));
    }

    [Fact]
    public void ValidatesFrameGeometryWithoutTexture()
    {
        SpriteSheet.ValidateFrameGeometry(new Point(16, 16), 0, 0);
        SpriteSheet.ValidateFrameGeometry(new Point(1, 1), int.MaxValue, int.MaxValue);

        Assert.Throws<ArgumentOutOfRangeException>(() => SpriteSheet.ValidateFrameGeometry(new Point(0, 16), 0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => SpriteSheet.ValidateFrameGeometry(new Point(16, 0), 0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => SpriteSheet.ValidateFrameGeometry(new Point(16, 16), -1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => SpriteSheet.ValidateFrameGeometry(new Point(16, 16), 0, -1));
    }

    [Fact]
    public void RejectsFrameCountOverflowButAllowsLargeValidCoordinates()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SpriteSheet(new Point(int.MaxValue), new Point(1)));
        var sheet = new SpriteSheet(new Point(int.MaxValue, 1), new Point(1));
        Assert.Equal(new Rectangle(int.MaxValue - 1, 0, 1, 1), sheet.GetFrameRectangle(int.MaxValue - 1));
    }
}
