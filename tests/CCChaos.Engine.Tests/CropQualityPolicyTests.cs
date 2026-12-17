using CCChaos.Game.Farming;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class CropQualityPolicyTests
{
    [Theory]
    // f, q, pGold, pSilverGlobal, pNormal, pIridium
    [InlineData(0, CropQuality.Normal, 0.01, 0.0198, 0.9702, 0.0)]
    [InlineData(0, CropQuality.Gold, 0.07666666666666666, 0.14157777777777778, 0.7817555555555556, 0.0)]
    [InlineData(0, CropQuality.Iridium, 0.10395, 0.84105, 0.0, 0.055)]
    [InlineData(5, CropQuality.Normal, 0.11, 0.1958, 0.6942, 0.0)]
    [InlineData(5, CropQuality.Silver, 0.22666666666666666, 0.3505777777777778, 0.4227555555555556, 0.0)]
    [InlineData(5, CropQuality.Gold, 0.3433333333333333, 0.4509111111111111, 0.20575555555555556, 0.0)]
    [InlineData(10, CropQuality.Gold, 0.61, 0.2925, 0.0975, 0.0)]
    [InlineData(10, CropQuality.Iridium, 0.48195, 0.11305, 0.0, 0.405)]
    [InlineData(14, CropQuality.Iridium, 0.455, 0.0, 0.0, 0.545)]
    public void ReferenceVectorsProduceExactQualities(int level, CropQuality fertilizer,
        double gold, double silver, double normal, double iridium)
    {
        double rawGold = CropQualityPolicy.GoldChance(level, fertilizer);
        double pIridium = CropQualityPolicy.IridiumChance(level, fertilizer);
        double pGold = fertilizer == CropQuality.Iridium
            ? (1.0 - pIridium) * Math.Min(1.0, rawGold)
            : rawGold;
        Assert.Equal(gold, pGold, 12);
        Assert.Equal(iridium, pIridium, 12);

        double pSilver = fertilizer == CropQuality.Iridium
            ? (1.0 - pIridium) * (1.0 - Math.Min(1.0, rawGold))
            : (1.0 - rawGold) * CropQualityPolicy.ConditionalSilverChance(level, fertilizer);
        double pNormal = fertilizer == CropQuality.Iridium
            ? 0.0
            : (1.0 - rawGold) * (1.0 - CropQualityPolicy.ConditionalSilverChance(level, fertilizer));

        Assert.Equal(silver, pSilver, 12);
        Assert.Equal(normal, pNormal, 12);
        Assert.Equal(1.0, pGold + pSilver + pNormal + pIridium, 12);
    }

    [Fact]
    public void WithoutDeluxeGoldThenConditionalSilverThenNormal()
    {
        Assert.Equal(CropQuality.Gold,
            CropQualityPolicy.Select(0, CropQuality.Normal, Sequence(0.009)));
        Assert.Equal(CropQuality.Silver,
            CropQualityPolicy.Select(0, CropQuality.Normal, Sequence(0.5, 0.019)));
        Assert.Equal(CropQuality.Normal,
            CropQualityPolicy.Select(0, CropQuality.Normal, Sequence(0.5, 0.5)));
    }

    [Fact]
    public void DeluxeAlwaysSilverOrBetterAndIridiumComesFirst()
    {
        Assert.Equal(CropQuality.Iridium,
            CropQualityPolicy.Select(0, CropQuality.Iridium, Sequence(0.054)));
        Assert.Equal(CropQuality.Gold,
            CropQualityPolicy.Select(0, CropQuality.Iridium, Sequence(0.5, 0.109)));
        Assert.Equal(CropQuality.Silver,
            CropQualityPolicy.Select(0, CropQuality.Iridium, Sequence(0.5, 0.5)));

        // f=14, q=3: pOuro bruto 1.09 e pIrídio 0.545; Ouro satura, Irídio não.
        Assert.Equal(CropQuality.Iridium,
            CropQualityPolicy.Select(14, CropQuality.Iridium, Sequence(0.544)));
        Assert.Equal(CropQuality.Gold,
            CropQualityPolicy.Select(14, CropQuality.Iridium, Sequence(0.545)));
    }

    [Fact]
    public void ImpossibleOutcomesNeverAppear()
    {
        for (int level = 0; level <= 14; level++)
        {
            Assert.NotEqual(CropQuality.Iridium,
                CropQualityPolicy.Select(level, CropQuality.Gold, Sequence(0.0, 0.0)));
        }

        // f=14 sem Deluxe: pOuro 0,29; um roll abaixo do limiar produz Ouro.
        Assert.Equal(CropQuality.Gold,
            CropQualityPolicy.Select(14, CropQuality.Normal, Sequence(0.28)));
        // Com Deluxe e pOuro saturado, falhar o Irídio ainda garante Ouro.
        Assert.Equal(CropQuality.Gold,
            CropQualityPolicy.Select(14, CropQuality.Iridium, Sequence(0.999, 0.999)));
    }

    [Fact]
    public void InvalidLevelsFertilizerAndRollsAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CropQualityPolicy.GoldChance(-1, CropQuality.Normal));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CropQualityPolicy.GoldChance(15, CropQuality.Normal));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CropQualityPolicy.GoldChance(0, (CropQuality)4));
        Assert.Throws<ArgumentNullException>(() =>
            CropQualityPolicy.Select(0, CropQuality.Normal, null!));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CropQualityPolicy.Select(0, CropQuality.Normal, Sequence(-0.1)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CropQualityPolicy.Select(0, CropQuality.Normal, Sequence(1.0)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CropQualityPolicy.Select(0, CropQuality.Normal, Sequence(double.NaN)));
    }

    private static Func<double> Sequence(params double[] values)
    {
        int index = 0;
        return () => values[Math.Min(index++, values.Length - 1)];
    }
}
