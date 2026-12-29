using CCChaos.Game.Fishing;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Caracteriza o lançamento carregado da vara, o tremor da boia na janela de mordida e
/// a recorrência da mordida após a janela expirar, conforme o comportamento do Stardew Valley.
/// </summary>
public sealed class FishingCastTests
{
    [Fact]
    public void FishingConfigUsesStardew800MsBiteWindow()
    {
        FishingMinigameRules rules = FishingTestData.Catalog().Minigame;
        Assert.Equal(0.8, rules.BiteWindowSeconds);
    }

    [Fact]
    public void PowerMeterRisesAndFallsOverTwoSecondCycle()
    {
        AssertPower(0.00, TimeSpan.FromSeconds(0.00));
        AssertPower(0.25, TimeSpan.FromSeconds(0.25));
        AssertPower(0.50, TimeSpan.FromSeconds(0.50));
        AssertPower(0.75, TimeSpan.FromSeconds(0.75));
        AssertPower(1.00, TimeSpan.FromSeconds(1.00));
        AssertPower(0.75, TimeSpan.FromSeconds(1.25));
        AssertPower(0.50, TimeSpan.FromSeconds(1.50));
        AssertPower(0.25, TimeSpan.FromSeconds(1.75));
        AssertPower(0.00, TimeSpan.FromSeconds(2.00));
        AssertPower(0.25, TimeSpan.FromSeconds(2.25));
        AssertPower(0.00, TimeSpan.FromMilliseconds(-450));
    }

    [Fact]
    public void MaxPowerRequiresMoreThan99Percent()
    {
        Assert.False(FishingCastRules.IsMaxPower(0f));
        Assert.False(FishingCastRules.IsMaxPower(0.99f));
        Assert.True(FishingCastRules.IsMaxPower(0.9901f));
        Assert.True(FishingCastRules.IsMaxPower(1f));
    }

    [Fact]
    public void DistanceTilesUsesMinimumTwoAndRoundsNearest()
    {
        Assert.Equal(0, FishingCastRules.ResolveDistanceTiles(0.5, 0));
        Assert.Equal(0, FishingCastRules.ResolveDistanceTiles(0.5, -2));
        Assert.Equal(1, FishingCastRules.ResolveDistanceTiles(0.0, 1));
        Assert.Equal(1, FishingCastRules.ResolveDistanceTiles(1.0, 1));
        Assert.Equal(2, FishingCastRules.ResolveDistanceTiles(0.0, 2));
        Assert.Equal(2, FishingCastRules.ResolveDistanceTiles(0.0, 3));
        Assert.Equal(2, FishingCastRules.ResolveDistanceTiles(-5.0, 3));
        Assert.Equal(2, FishingCastRules.ResolveDistanceTiles(0.6, 3));
        Assert.Equal(3, FishingCastRules.ResolveDistanceTiles(0.9, 3));
        Assert.Equal(3, FishingCastRules.ResolveDistanceTiles(1.0, 3));
        Assert.Equal(3, FishingCastRules.ResolveDistanceTiles(2.0, 3));
        Assert.Equal(2, FishingCastRules.ResolveDistanceTiles(0.5, 4));
        Assert.Equal(3, FishingCastRules.ResolveDistanceTiles(0.625, 4));
        Assert.Equal(3, FishingCastRules.ResolveDistanceTiles(0.75, 4));
        Assert.Equal(4, FishingCastRules.ResolveDistanceTiles(1.0, 4));
        Assert.Equal(3, FishingCastRules.ResolveDistanceTiles(0.5, 5));
        Assert.Equal(4, FishingCastRules.ResolveDistanceTiles(0.7, 5));
        Assert.Equal(5, FishingCastRules.ResolveDistanceTiles(1.0, 5));
    }

    [Fact]
    public void BobberShakeIsDeterministicBoundedAndAdvancesEach50Ms()
    {
        Assert.Equal(FishingCastRules.BobberShakeOffset(TimeSpan.FromMilliseconds(-10)),
            FishingCastRules.BobberShakeOffset(TimeSpan.Zero));
        Assert.Equal(FishingCastRules.BobberShakeOffset(TimeSpan.FromMilliseconds(49)),
            FishingCastRules.BobberShakeOffset(TimeSpan.Zero));
        Assert.Equal(FishingCastRules.BobberShakeOffset(TimeSpan.FromMilliseconds(99)),
            FishingCastRules.BobberShakeOffset(TimeSpan.FromMilliseconds(50)));

        var offsets = new HashSet<Point>();
        for (int step = 0; step < 40; step++)
        {
            TimeSpan elapsed = TimeSpan.FromSeconds(step * 0.05);
            Point offset = FishingCastRules.BobberShakeOffset(elapsed);
            Assert.Equal(offset, FishingCastRules.BobberShakeOffset(elapsed));
            Assert.InRange(offset.X, -1, 1);
            Assert.InRange(offset.Y, -1, 1);
            offsets.Add(offset);
        }
        Assert.True(offsets.Count > 1);
    }

    [Fact]
    public void PowerCastUsesChargeDistanceAndRequiresExactWaterLanding()
    {
        FishingCatalog catalog = FishingTestData.Catalog();
        FishingWaterResolver resolver = FishingTestData.Resolver(catalog);

        Assert.True(resolver.TryResolvePowerCast("farm", 15, 48, 0, 1, 0.0, 3,
            out FishingWaterTarget minimum));
        Assert.Equal("farm.lake", minimum.RegionId);
        Assert.Equal(15, minimum.TileX);
        Assert.Equal(50, minimum.TileY);
        Assert.Equal(2, minimum.Depth);

        Assert.True(resolver.TryResolvePowerCast("farm", 15, 48, 0, 1, 0.6, 3,
            out FishingWaterTarget lowPower));
        Assert.Equal(50, lowPower.TileY);

        Assert.True(resolver.TryResolvePowerCast("farm", 15, 48, 0, 1, 1.0, 3,
            out FishingWaterTarget reach3));
        Assert.Equal(51, reach3.TileY);
        Assert.Equal(3, reach3.Depth);

        Assert.True(resolver.TryResolvePowerCast("farm", 15, 48, 0, 1, 0.75, 4,
            out FishingWaterTarget reach4Mid));
        Assert.Equal(51, reach4Mid.TileY);
        Assert.Equal(3, reach4Mid.Depth);

        Assert.True(resolver.TryResolvePowerCast("farm", 15, 48, 0, 1, 1.0, 5,
            out FishingWaterTarget reach5));
        Assert.Equal(53, reach5.TileY);
        Assert.Equal(5, reach5.Depth);

        Assert.False(resolver.TryResolvePowerCast("farm", 15, 48, 0, 1, 0.5, 0, out _));
        Assert.False(resolver.TryResolvePowerCast("farm", 15, 48, 1, 1, 0.5, 3, out _));
        Assert.False(resolver.TryResolvePowerCast("farm", 15, 48, 0, -1, 1.0, 3, out _));
        Assert.False(resolver.TryResolvePowerCast("farm", 15, 2, 0, -1, 1.0, 5, out _));
        Assert.False(resolver.TryResolvePowerCast("unknown", 15, 48, 0, 1, 1.0, 3, out _));
    }

    [Fact]
    public void CastDirectionUsesAimedWaterProjectionWithFacingFallback()
    {
        FishingCatalog catalog = FishingTestData.Catalog();
        FishingWaterResolver resolver = FishingTestData.Resolver(catalog);

        Assert.True(resolver.TryResolveCastDirection("farm", 15, 48, 0, 1, null, null, 3,
            out Point facing));
        Assert.Equal(new Point(0, 1), facing);

        Assert.True(resolver.TryResolveCastDirection("farm", 15, 48, 0, 1, 15, 50, 3,
            out Point aimed));
        Assert.Equal(new Point(0, 1), aimed);

        // O clique em água vale mesmo quando o jogador encara o lado oposto.
        Assert.True(resolver.TryResolveCastDirection("farm", 15, 48, 0, -1, 15, 49, 3,
            out Point projected));
        Assert.Equal(new Point(0, 1), projected);

        // Clique fora do alcance ou em terra cai para a direção encarada.
        Assert.True(resolver.TryResolveCastDirection("farm", 15, 48, 0, -1, 15, 52, 3,
            out Point outOfReach));
        Assert.Equal(new Point(0, -1), outOfReach);

        Assert.True(resolver.TryResolveCastDirection("farm", 15, 48, 1, 0, 0, 0, 3,
            out Point landAim));
        Assert.Equal(new Point(1, 0), landAim);

        Assert.False(resolver.TryResolveCastDirection("farm", 15, 48, 0, 1, null, null, 0,
            out _));
        Assert.False(resolver.TryResolveCastDirection("farm", 15, 48, 1, 1, null, null, 3,
            out _));
    }

    [Fact]
    public void RecurringBiteRollsStayDeterministicAndRespectRules()
    {
        FishingCatalog catalog = FishingTestData.Catalog();
        FishingMinigameRules rules = catalog.Minigame;
        const ulong encounterSeed = 0x123456789ABCDEFUL;

        ulong firstSeed = FishingEncounterRules.DeriveRecurringBiteSeed(encounterSeed, 1);
        Assert.Equal(firstSeed, FishingEncounterRules.DeriveRecurringBiteSeed(encounterSeed, 1));
        Assert.Equal(firstSeed, FishingEncounterRules.DeriveRecurringBiteSeed(encounterSeed, 0));
        Assert.NotEqual(firstSeed, FishingEncounterRules.DeriveRecurringBiteSeed(encounterSeed, 2));
        Assert.NotEqual(firstSeed, FishingEncounterRules.DeriveRecurringBiteSeed(encounterSeed + 1, 1));

        double normal = FishingEncounterRules.RollRecurringBiteSeconds(rules, encounterSeed, 1, 1.0);
        Assert.Equal(normal, FishingEncounterRules.RollRecurringBiteSeconds(rules, encounterSeed, 1, 1.0));
        Assert.InRange(normal, Math.Max(0.5, rules.BaseBiteMinSeconds), rules.BaseBiteMaxSeconds);
        Assert.True(FishingEncounterRules.RollRecurringBiteSeconds(rules, encounterSeed, 1, 0.5) <= normal);
        Assert.True(FishingEncounterRules.RollRecurringBiteSeconds(rules, encounterSeed, 1, 2.0) >= normal);

        double slowed = FishingEncounterRules.RollRecurringBiteSeconds(rules, encounterSeed, 1, 0.01);
        Assert.InRange(slowed, 0.5, Math.Max(0.5, rules.BaseBiteMaxSeconds * 0.25) + 0.0001);
        double fast = FishingEncounterRules.RollRecurringBiteSeconds(rules, encounterSeed, 1, 100.0);
        Assert.InRange(fast, 0.5, Math.Max(0.5, rules.BaseBiteMaxSeconds * 4.0));

        var distinct = new HashSet<double>();
        for (long missed = 1; missed <= 20; missed++)
        {
            double roll = FishingEncounterRules.RollRecurringBiteSeconds(rules, encounterSeed, missed, 1.0);
            Assert.Equal(roll, FishingEncounterRules.RollRecurringBiteSeconds(rules, encounterSeed, missed, 1.0));
            Assert.InRange(roll, Math.Max(0.5, rules.BaseBiteMinSeconds), rules.BaseBiteMaxSeconds);
            distinct.Add(roll);
        }
        Assert.True(distinct.Count > 1);
    }

    private static void AssertPower(double expected, TimeSpan held) =>
        Assert.InRange(MathF.Abs(FishingCastRules.EvaluatePower(held) - (float)expected), 0f, 0.0001f);
}
