namespace CCChaos.Game.Farming.Greenhouse;

/// <summary>
/// Política funcional da estufa. As regras valem para o interior protegido e não incluem
/// UI, mapa, portal, loja ou narrativa; essas decisões permanecem fora deste domínio
/// isolado.
/// </summary>
internal static class GreenhouseRules
{
    /// <summary>
    /// Indica se a estação impede o crescimento. Na estufa restaurada isso é falso: culturas
    /// crescem em qualquer estação e não morrem na virada.
    /// </summary>
    public static bool SeasonBlocksCrop(GreenhouseState state) => !RequireState(state).IsRestored;

    /// <summary>
    /// Ponto central de acesso ao interior. O fluxo normal (jogo novo e carregamento) usa o
    /// estado Restored autorizado pelo proprietário; Unrestored permanece um gate técnico
    /// explícito para fixtures. Não há requisito narrativo definido para a restauração.
    /// </summary>
    public static bool CanEnterInterior(GreenhouseState state) =>
        RequireState(state).IsRestored;

    /// <summary>A chuva externa nunca rega o interior da estufa.</summary>
    public static bool ReceivesRain(GreenhouseState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return false;
    }

    /// <summary>Aspersores funcionam no interior restaurado, inclusive na moldura de madeira.</summary>
    public static bool AllowsSprinklers(GreenhouseState state) => RequireState(state).IsRestored;

    /// <summary>O regador funciona no interior restaurado.</summary>
    public static bool AllowsWateringCan(GreenhouseState state) => RequireState(state).IsRestored;

    /// <summary>A retenção de água do fertilizante funciona no interior restaurado.</summary>
    public static bool SupportsWaterRetention(GreenhouseState state) => RequireState(state).IsRestored;

    /// <summary>O fertilizante permanece nas estações na estufa restaurada.</summary>
    public static bool FertilizerPersistsAcrossSeasons(GreenhouseState state) =>
        RequireState(state).IsRestored;

    /// <summary>Apenas a picareta remove o fertilizante aplicado ao solo.</summary>
    public static bool CanRemoveFertilizer(string? toolId) =>
        string.Equals(toolId, FarmingItemIds.Pickaxe, StringComparison.Ordinal);

    /// <summary>Árvores frutíferas produzem o ano todo na estufa restaurada.</summary>
    public static bool TreeProduces(GreenhouseState state) => RequireState(state).IsRestored;

    /// <summary>
    /// Cultivo comum exige estufa restaurada e uma célula do centro 12x10. A moldura, a faixa
    /// externa e o ponto de água não são plantáveis.
    /// </summary>
    public static bool CanPlantCrop(GreenhouseState state, int tileX, int tileY) =>
        RequireState(state).IsRestored && GreenhouseDefinition.IsPlantableSoil(tileX, tileY);

    /// <summary>
    /// Árvore frutífera exige estufa restaurada e uma das 18 posições periféricas. O centro
    /// 12x10 permanece exclusivo de cultivo comum; árvores no centro são NOT VERIFIED e não
    /// são implementadas.
    /// </summary>
    public static bool CanPlantFruitTree(GreenhouseState state, int tileX, int tileY) =>
        RequireState(state).IsRestored && GreenhouseDefinition.IsFruitTreeSlot(tileX, tileY);

    private static GreenhouseState RequireState(GreenhouseState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state;
    }
}
