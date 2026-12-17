namespace CCChaos.Game.Farming;

/// <summary>Qualidade de um produto agrícola; a ordem também ordena stacks e exibição.</summary>
public enum CropQuality
{
    Normal = 0,
    Silver = 1,
    Gold = 2,
    Iridium = 3,
}

/// <summary>
/// Política pura e determinística da qualidade de colheita da Fase 28. Não cria RNG, não
/// conhece save e não altera o item: o chamador fornece um roll uniforme [0,1) por teste.
/// A fórmula segue a referência funcional de Stardew Valley 1.6.15; o nível é limitado a 0..14.
/// </summary>
public static class CropQualityPolicy
{
    public const int MinimumFarmingLevel = 0;
    public const int MaximumFarmingLevel = 14;

    /// <summary>Chance bruta de Ouro; com Deluxe pode ultrapassar 1 e alimenta o Irídio.</summary>
    public static double GoldChance(int farmingLevel, CropQuality fertilizerQuality)
    {
        ValidateLevel(farmingLevel);
        ValidateFertilizer(fertilizerQuality);
        double f = farmingLevel;
        int q = (int)fertilizerQuality;
        return 0.2 * (f / 10.0) + 0.2 * q * ((f + 2.0) / 12.0) + 0.01;
    }

    /// <summary>Chance condicional de Prata quando o teste de Ouro falha (máximo 75%).</summary>
    public static double ConditionalSilverChance(int farmingLevel, CropQuality fertilizerQuality)
    {
        double gold = GoldChance(farmingLevel, fertilizerQuality);
        return Math.Min(0.75, 2.0 * gold);
    }

    /// <summary>Chance de Irídio; zero sem Deluxe, senão metade da chance bruta de Ouro.</summary>
    public static double IridiumChance(int farmingLevel, CropQuality fertilizerQuality)
    {
        ValidateLevel(farmingLevel);
        ValidateFertilizer(fertilizerQuality);
        return fertilizerQuality == CropQuality.Iridium
            ? GoldChance(farmingLevel, fertilizerQuality) / 2.0
            : 0.0;
    }

    /// <summary>
    /// Sorteia a qualidade com o roll fornecido. Sem Deluxe nunca retorna Irídio; com Deluxe
    /// nunca retorna Normal. A ordem dos testes é Ouro→Prata ou Irídio→Ouro→Prata.
    /// </summary>
    public static CropQuality Select(int farmingLevel, CropQuality fertilizerQuality,
        Func<double> nextRoll)
    {
        ArgumentNullException.ThrowIfNull(nextRoll);
        double gold = GoldChance(farmingLevel, fertilizerQuality);

        if (fertilizerQuality == CropQuality.Iridium)
        {
            if (Roll(nextRoll) < gold / 2.0) return CropQuality.Iridium;
            if (Roll(nextRoll) < Math.Min(1.0, gold)) return CropQuality.Gold;
            return CropQuality.Silver;
        }

        if (Roll(nextRoll) < gold) return CropQuality.Gold;
        double silver = Math.Min(0.75, 2.0 * gold);
        return Roll(nextRoll) < silver ? CropQuality.Silver : CropQuality.Normal;
    }

    private static double Roll(Func<double> nextRoll)
    {
        double value = nextRoll();
        if (!double.IsFinite(value) || value < 0.0 || value >= 1.0)
            throw new ArgumentOutOfRangeException(nameof(nextRoll),
                "O roll deve ser finito e pertencer ao intervalo [0,1).");
        return value;
    }

    private static void ValidateLevel(int farmingLevel)
    {
        if (farmingLevel < MinimumFarmingLevel || farmingLevel > MaximumFarmingLevel)
            throw new ArgumentOutOfRangeException(nameof(farmingLevel),
                $"O nível de Agricultura deve estar entre {MinimumFarmingLevel} e {MaximumFarmingLevel}.");
    }

    private static void ValidateFertilizer(CropQuality fertilizerQuality)
    {
        if (fertilizerQuality is < CropQuality.Normal or > CropQuality.Iridium)
            throw new ArgumentOutOfRangeException(nameof(fertilizerQuality));
    }
}
