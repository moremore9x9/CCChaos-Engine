namespace CCChaos.Game.Farming.FruitTrees;

/// <summary>
/// Resultado de uma coleta. Quantidade zero representa falha sem mutação do estado.
/// </summary>
internal readonly record struct FruitTreeHarvest(int Quantity, CropQuality Quality)
{
    /// <summary>Coleta vazia, devolvida quando não há frutos acumulados.</summary>
    public static FruitTreeHarvest None => new(0, CropQuality.Normal);

    /// <summary>Verdadeiro quando algum fruto foi entregue.</summary>
    public bool Succeeded => Quantity > 0;
}

/// <summary>
/// Estado persistente de uma árvore frutífera, separado das recompensas e dos recursos do
/// mundo. O progresso continua a avançar depois da maturidade para representar a idade que
/// define a qualidade do fruto. Água, fertilizante, clima, RNG e nível de Agricultura não
/// participam destas regras.
/// </summary>
internal sealed class FruitTreeState
{
    /// <summary>Definição imutável da espécie; a identidade persistida é <see cref="SpeciesId"/>.</summary>
    public FruitTreeDefinition Definition { get; }

    /// <summary>ID estável da espécie.</summary>
    public string SpeciesId => Definition.Id;

    /// <summary>Área persistente à qual a árvore pertence.</summary>
    public string AreaId { get; }

    /// <summary>Coluna do tile-base da árvore.</summary>
    public int TileX { get; }

    /// <summary>Linha do tile-base da árvore.</summary>
    public int TileY { get; }

    /// <summary>Qualidade da muda no plantio; define o multiplicador de crescimento.</summary>
    public CropQuality SaplingQuality { get; }

    /// <summary>Progresso inteiro de crescimento e idade, sem drift fracionário.</summary>
    public int GrowthProgress { get; private set; }

    /// <summary>Qualidade atual do lote de frutos acumulados.</summary>
    public CropQuality FruitQuality { get; private set; }

    /// <summary>Frutos acumulados, de zero a três.</summary>
    public int AccumulatedFruits { get; private set; }

    /// <summary>Dia canônico do plantio.</summary>
    public long PlantedDay { get; }

    /// <summary>Estação produtiva da espécie.</summary>
    public FruitTreeSeason Season => Definition.Season;

    /// <summary>Verdadeiro a partir de 28 unidades de crescimento.</summary>
    public bool IsMature => FruitTreeRules.IsMature(GrowthProgress);

    /// <summary>Estágio visual/etário entre zero e três.</summary>
    public int Stage => FruitTreeRules.Stage(GrowthProgress);

    /// <summary>Unidades de idade contadas desde a maturidade.</summary>
    public int AgeProgress => FruitTreeRules.AgeProgress(GrowthProgress);

    /// <summary>Dias canônicos restantes até a maturidade, arredondados para cima.</summary>
    public int DaysToMaturity => FruitTreeRules.DaysToMaturity(GrowthProgress, SaplingQuality);

    /// <summary>Multiplicador diário associado à qualidade da muda.</summary>
    public int GrowthMultiplier => FruitTreeRules.GrowthMultiplier(SaplingQuality);

    /// <summary>Ocupação atual: 3x3 imatura ou somente o centro quando madura.</summary>
    public IReadOnlyList<FruitTreeTile> OccupiedTiles => FruitTreeRules.OccupiedTiles(this);

    /// <summary>
    /// Cria uma árvore a partir da definição e do estado persistido. A validação é feita
    /// antes de qualquer mutação externa; a integração deve restaurar via catálogo.
    /// </summary>
    public FruitTreeState(FruitTreeDefinition definition, string areaId, int tileX, int tileY,
        CropQuality saplingQuality, int growthProgress, CropQuality fruitQuality,
        int accumulatedFruits, long plantedDay)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentException.ThrowIfNullOrWhiteSpace(areaId);
        ArgumentOutOfRangeException.ThrowIfNegative(tileX);
        ArgumentOutOfRangeException.ThrowIfNegative(tileY);
        if (growthProgress < 0)
            throw new ArgumentOutOfRangeException(nameof(growthProgress),
                "O progresso de crescimento não pode ser negativo.");
        if (accumulatedFruits is < 0 or > FruitTreeRules.MaximumAccumulatedFruits)
            throw new ArgumentOutOfRangeException(nameof(accumulatedFruits),
                $"A quantidade de frutos deve estar entre 0 e {FruitTreeRules.MaximumAccumulatedFruits}.");
        if (plantedDay < 0)
            throw new ArgumentOutOfRangeException(nameof(plantedDay),
                "O dia de plantio não pode ser negativo.");
        FruitTreeRules.ValidateQuality(saplingQuality);
        FruitTreeRules.ValidateQuality(fruitQuality);

        Definition = definition;
        AreaId = areaId;
        TileX = tileX;
        TileY = tileY;
        SaplingQuality = saplingQuality;
        GrowthProgress = growthProgress;
        FruitQuality = fruitQuality;
        AccumulatedFruits = accumulatedFruits;
        PlantedDay = plantedDay;
    }

    /// <summary>
    /// Cria uma árvore recém-plantada com progresso zero e sem frutos. A checagem de espaço
    /// é responsabilidade de <see cref="FruitTreeRules.CanPlantAt(string,int,int,IEnumerable{FruitTreeState},IEnumerable{FruitTreeTile})"/>.
    /// </summary>
    public static FruitTreeState Plant(FruitTreeDefinition definition, CropQuality saplingQuality,
        string areaId, int tileX, int tileY, long plantedDay)
    {
        ArgumentNullException.ThrowIfNull(definition);
        FruitTreeRules.ValidateQuality(saplingQuality);
        return new FruitTreeState(definition, areaId, tileX, tileY, saplingQuality, 0,
            CropQuality.Normal, 0, plantedDay);
    }

    /// <summary>
    /// Avança exatamente um dia canônico. O progresso sempre cresce pelo multiplicador da
    /// muda; uma árvore madura só adiciona um fruto quando a estação corresponde ou quando
    /// está na estufa, respeitando o máximo de três. O parâmetro de raio é aceito para a
    /// assinatura de integração e não altera o domínio.
    /// </summary>
    /// <returns>Verdadeiro somente quando um fruto foi adicionado neste dia.</returns>
    public bool AdvanceDay(FruitTreeSeason season, bool inGreenhouse, bool hasLightning = false)
    {
        FruitTreeRules.ValidateSeason(season);
        _ = hasLightning;

        long next = (long)GrowthProgress + GrowthMultiplier;
        GrowthProgress = next >= int.MaxValue ? int.MaxValue : (int)next;
        if (!IsMature) return false;

        FruitQuality = FruitTreeRules.FruitQualityForProgress(GrowthProgress);
        if (!FruitTreeRules.ProducesInSeason(Definition, season, inGreenhouse)) return false;
        if (AccumulatedFruits >= FruitTreeRules.MaximumAccumulatedFruits) return false;

        AccumulatedFruits++;
        return true;
    }

    /// <summary>
    /// Coleta todos os frutos de forma atômica. Sem frutos devolve uma coleta vazia sem
    /// alterar o estado; com frutos devolve quantidade e qualidade atuais e zera o lote.
    /// </summary>
    public FruitTreeHarvest Collect()
    {
        if (AccumulatedFruits == 0) return FruitTreeHarvest.None;

        var harvest = new FruitTreeHarvest(AccumulatedFruits, FruitQuality);
        AccumulatedFruits = 0;
        return harvest;
    }

    /// <summary>Captura o DTO persistente desta árvore.</summary>
    public FruitTreeSaveData CaptureState() => FruitTreeSaveData.FromState(this);
}
