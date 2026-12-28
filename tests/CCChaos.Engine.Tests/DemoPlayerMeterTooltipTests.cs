using CCChaos.Game;
using CCChaos.Game.Combat;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class DemoPlayerMeterTooltipTests
{
    [Fact]
    public void EnergyReadoutShowsTruncatedCurrentOverMaximum()
    {
        var energy = new PlayerEnergyState();

        Assert.Equal("270/270", DemoPlayerMeterTooltipView.FormatEnergy(energy));
        energy.Spend(10);
        Assert.Equal("260/270", DemoPlayerMeterTooltipView.FormatEnergy(energy));
        energy.RestoreState(269.9f, 304f, exhausted: false);
        Assert.Equal("269/304", DemoPlayerMeterTooltipView.FormatEnergy(energy));
    }

    [Fact]
    public void EnergyReadoutClampsNegativeEnergyToZero()
    {
        var energy = new PlayerEnergyState();
        energy.Spend(PlayerEnergyState.StartingMaximumEnergy + 5);

        Assert.True(energy.CurrentEnergy < 0);
        Assert.Equal("0/270", DemoPlayerMeterTooltipView.FormatEnergy(energy));
    }

    [Fact]
    public void HealthReadoutShowsCurrentOverMaximumClampedToValidRange()
    {
        Assert.Equal("100/100", DemoPlayerMeterTooltipView.FormatHealth(100, 100));
        Assert.Equal("45/100", DemoPlayerMeterTooltipView.FormatHealth(45, 100));
        Assert.Equal("0/100", DemoPlayerMeterTooltipView.FormatHealth(-3, 100));
        Assert.Equal("100/100", DemoPlayerMeterTooltipView.FormatHealth(120, 100));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => DemoPlayerMeterTooltipView.FormatHealth(10, 0));
    }
}
