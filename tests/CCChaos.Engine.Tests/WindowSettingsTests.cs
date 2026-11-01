using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class WindowSettingsTests
{
    [Theory]
    [InlineData(0, 540)]
    [InlineData(-1, 540)]
    [InlineData(960, 0)]
    [InlineData(960, -1)]
    public void RejectsNonPositiveDimensions(int width, int height)
    {
        var settings = new WindowSettings { Width = width, Height = height, Title = "Test" };
        Assert.Throws<ArgumentOutOfRangeException>(settings.Validate);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void RejectsEmptyTitle(string title)
    {
        var settings = new WindowSettings { Width = 960, Height = 540, Title = title };
        Assert.Throws<ArgumentException>(settings.Validate);
    }
}
