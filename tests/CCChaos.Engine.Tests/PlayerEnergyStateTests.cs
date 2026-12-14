using CCChaos.Game.Calendar;
using CCChaos.Game.Combat;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class PlayerEnergyStateTests
{
    private static long At(int hour, int minute = 0)
    {
        int elapsedHours = hour >= 6 ? hour - 6 : hour + 18;
        return elapsedHours * TimeSpan.TicksPerHour + minute * TimeSpan.TicksPerMinute;
    }

    [Fact]
    public void NewGameStartsAtMaximumWithoutExhaustion()
    {
        var energy = new PlayerEnergyState();

        Assert.Equal(270f, energy.CurrentEnergy);
        Assert.Equal(270f, energy.MaximumEnergy);
        Assert.False(energy.IsExhausted);
        Assert.Equal(1f, energy.FillRatio);
    }

    [Fact]
    public void SpendingCanCrossZeroButRestoringDoesNotClearExhaustion()
    {
        var energy = new PlayerEnergyState();

        energy.Spend(271.5f);

        Assert.Equal(-1.5f, energy.CurrentEnergy);
        Assert.True(energy.IsExhausted);
        Assert.Equal(0f, energy.FillRatio);
        Assert.Equal(PlayerEnergyState.ExhaustedMovementMultiplier, energy.MovementSpeedMultiplier);

        energy.Restore(10.5f);

        Assert.Equal(9f, energy.CurrentEnergy);
        Assert.True(energy.IsExhausted);
        Assert.Equal(1f, energy.MovementSpeedMultiplier);
        Assert.Equal(PlayerEnergyState.ExhaustedToolDurationMultiplier, energy.ToolDurationMultiplier);
    }

    [Fact]
    public void RestoreNeverExceedsMaximumAndNewDayClearsExhaustion()
    {
        var energy = new PlayerEnergyState();
        energy.Spend(280f);
        energy.Restore(1000f);

        Assert.Equal(270f, energy.CurrentEnergy);
        Assert.True(energy.IsExhausted);

        energy.ApplyNewDay(135f);

        Assert.Equal(135f, energy.CurrentEnergy);
        Assert.False(energy.IsExhausted);
    }

    [Theory]
    [InlineData(6, 0, 270f)]
    [InlineData(0, 0, 270f)]
    [InlineData(0, 10, 263.25f)]
    [InlineData(0, 50, 236.25f)]
    [InlineData(1, 0, 202.5f)]
    [InlineData(1, 10, 195.75f)]
    [InlineData(2, 0, 135f)]
    public void WakeEnergyUsesTheDocumentedLateSleepSteps(int hour, int minute, float expected)
    {
        float result = PlayerEnergyState.CalculateWakeEnergy(1f, 270f, exhausted: false, At(hour, minute));

        Assert.Equal(expected, result, 3);
    }

    [Fact]
    public void ExhaustionPenaltyIsAdditiveAndAllowsLowerRestoration()
    {
        Assert.Equal(128.25f,
            PlayerEnergyState.CalculateWakeEnergy(200f, 270f, exhausted: true, At(0, 10)), 3);
        Assert.Equal(1f,
            PlayerEnergyState.CalculateWakeEnergy(270f, 270f, exhausted: true, At(2, 0)), 3);
    }

    [Fact]
    public void NonExhaustedCurrentEnergyIsPreservedWhenCalculationWouldLowerIt()
    {
        Assert.Equal(265f,
            PlayerEnergyState.CalculateWakeEnergy(265f, 270f, exhausted: false, At(2, 0)), 3);
    }

    [Fact]
    public void EnergySaveDataRoundTripsAndRejectsInvalidValues()
    {
        var energy = new PlayerEnergyState();
        energy.Spend(160.25f);
        var snapshot = EnergySaveData.Capture(energy);

        Assert.Equal(109.75f, snapshot.Current, 3);
        Assert.Equal(270f, snapshot.Maximum);
        Assert.True(snapshot.IsExhausted is false);
        Assert.Throws<InvalidDataException>(() => EnergySaveData.Capture(271f, 270f, false));
        Assert.Throws<InvalidDataException>(() => EnergySaveData.Capture(float.NaN, 270f, false));
        Assert.Throws<InvalidDataException>(() => EnergySaveData.Capture(
            PlayerEnergyState.CollapseThreshold, 270f, exhausted: true));
        Assert.Equal(-14.5f, EnergySaveData.Capture(-14.5f, 270f, exhausted: true).Current);
        Assert.Throws<InvalidDataException>(() => EnergySaveData.Capture(-1f, 270f, exhausted: false));
    }

    [Fact]
    public void InvalidStateIsRejected()
    {
        Assert.Throws<InvalidDataException>(() => PlayerEnergyState.ValidateState(float.NaN, 270f, false));
        Assert.Throws<InvalidDataException>(() => PlayerEnergyState.ValidateState(271f, 270f, false));
        Assert.Throws<InvalidDataException>(() => PlayerEnergyState.ValidateState(-1f, 270f, false));
        Assert.Throws<InvalidDataException>(() => PlayerEnergyState.ValidateState(10f, 0f, false));
    }
}
