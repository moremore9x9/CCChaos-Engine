using CCChaos.Game;
using CCChaos.Game.Calendar;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class HudCardAtlasTests
{
    [Fact]
    public void AtlasContractMatchesProvisionalSpriteSheet()
    {
        Assert.Equal("Sprites/UI/HudCard", HudCardAtlas.TextureAsset);
        Assert.Equal(128, HudCardAtlas.TextureWidth);
        Assert.Equal(32, HudCardAtlas.TextureHeight);
        Assert.Equal(16, HudCardAtlas.CellSize);
        Assert.Equal(8, HudCardAtlas.Columns);
        Assert.Equal(2, HudCardAtlas.Rows);
        Assert.Equal(16, HudCardAtlas.FrameCount);
        Assert.Equal(HudCardAtlas.TextureWidth, HudCardAtlas.Columns * HudCardAtlas.CellSize);
        Assert.Equal(HudCardAtlas.TextureHeight, HudCardAtlas.Rows * HudCardAtlas.CellSize);
    }

    [Fact]
    public void CellsUseSixteenPixelGridAndRejectInvalidFrames()
    {
        Assert.Equal(new Rectangle(0, 0, 16, 16), HudCardAtlas.Cell(HudCardAtlas.Sunny));
        Assert.Equal(new Rectangle(16, 0, 16, 16), HudCardAtlas.Cell(HudCardAtlas.Rain));
        Assert.Equal(new Rectangle(32, 0, 16, 16), HudCardAtlas.Cell(HudCardAtlas.Wind));
        Assert.Equal(new Rectangle(48, 0, 16, 16), HudCardAtlas.Cell(HudCardAtlas.Storm));
        Assert.Equal(new Rectangle(64, 0, 16, 16), HudCardAtlas.Cell(HudCardAtlas.Snow));
        Assert.Equal(new Rectangle(80, 0, 16, 16), HudCardAtlas.Cell(HudCardAtlas.Spring));
        Assert.Equal(new Rectangle(96, 0, 16, 16), HudCardAtlas.Cell(HudCardAtlas.Summer));
        Assert.Equal(new Rectangle(112, 0, 16, 16), HudCardAtlas.Cell(HudCardAtlas.Autumn));
        Assert.Equal(new Rectangle(0, 16, 16, 16), HudCardAtlas.Cell(HudCardAtlas.Winter));
        Assert.Equal(new Rectangle(16, 16, 16, 16), HudCardAtlas.Cell(HudCardAtlas.Coin));
        Assert.Equal(new Rectangle(112, 16, 16, 16), HudCardAtlas.Cell(15));
        Assert.Throws<ArgumentOutOfRangeException>(() => HudCardAtlas.Cell(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => HudCardAtlas.Cell(16));
    }

    [Fact]
    public void WeatherFramesCoverAllWeatherKindsAndSeasonFramesCoverFourSeasons()
    {
        Assert.Equal(HudCardAtlas.Sunny, HudCardAtlas.WeatherFrame(WeatherKind.Sunny));
        Assert.Equal(HudCardAtlas.Rain, HudCardAtlas.WeatherFrame(WeatherKind.Rain));
        Assert.Equal(HudCardAtlas.Wind, HudCardAtlas.WeatherFrame(WeatherKind.Wind));
        Assert.Equal(HudCardAtlas.Storm, HudCardAtlas.WeatherFrame(WeatherKind.Storm));
        Assert.Equal(HudCardAtlas.Snow, HudCardAtlas.WeatherFrame(WeatherKind.Snow));
        Assert.Throws<ArgumentOutOfRangeException>(() => HudCardAtlas.WeatherFrame((WeatherKind)99));

        Assert.Equal(HudCardAtlas.Spring, HudCardAtlas.SeasonFrame(0));
        Assert.Equal(HudCardAtlas.Summer, HudCardAtlas.SeasonFrame(1));
        Assert.Equal(HudCardAtlas.Autumn, HudCardAtlas.SeasonFrame(2));
        Assert.Equal(HudCardAtlas.Winter, HudCardAtlas.SeasonFrame(3));
        Assert.Throws<ArgumentOutOfRangeException>(() => HudCardAtlas.SeasonFrame(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => HudCardAtlas.SeasonFrame(4));
    }
}
