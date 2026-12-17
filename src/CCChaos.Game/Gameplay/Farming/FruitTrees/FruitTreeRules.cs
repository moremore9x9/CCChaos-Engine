namespace CCChaos.Game.Farming.FruitTrees;

/// <summary>Coordenada de tile associada a uma área persistente.</summary>
internal readonly record struct FruitTreeTile(string AreaId, int TileX, int TileY);

/// <summary>Ferramenta reconhecida pela remoção de árvores frutíferas.</summary>
internal enum FruitTreeRemovalStatus
{
    /// <summary>Recompensas calculadas uma única vez.</summary>
    Success = 0,

    /// <summary>A ferramenta não remove árvores frutíferas.</summary>
    InvalidTool = 1,
}

/// <summary>Item e qualidade devolvidos por uma remoção.</summary>
internal sealed record FruitTreeItemReward(string ItemId, int Quantity, CropQuality Quality);

/// <summary>Resultado determinístico de uma tentativa de remoção.</summary>
internal sealed record FruitTreeRemovalResult(
    FruitTreeRemovalStatus Status,
    IReadOnlyList<FruitTreeItemReward> Rewards)
{
    /// <summary>Verdadeiro quando a remoção produziu recompensas.</summary>
    public bool Succeeded => Status == FruitTreeRemovalStatus.Success;
}

/// <summary>
/// Regras puras de crescimento, qualidade, produção, plantio e remoção de árvores
/// frutíferas. Não conhece cena, textura, UI, save global, catálogo de itens ou clima.
/// </summary>
internal static class FruitTreeRules
{
    /// <summary>Unidades-base necessárias para a maturidade.</summary>
    public const int BaseGrowthUnits = 28;

    /// <summary>Unidades por estágio; há quatro estágios de sete unidades.</summary>
    public const int GrowthUnitsPerStage = 7;

    /// <summary>Índice do estágio maduro.</summary>
    public const int MatureStage = 3;

    /// <summary>Unidades de idade para frutos de Prata.</summary>
    public const int SilverAgeThreshold = 112;

    /// <summary>Unidades de idade para frutos de Ouro.</summary>
    public const int GoldAgeThreshold = 224;

    /// <summary>Unidades de idade para frutos de Irídio.</summary>
    public const int IridiumAgeThreshold = 336;

    /// <summary>Máximo de frutos acumulados por árvore.</summary>
    public const int MaximumAccumulatedFruits = 3;

    /// <summary>Máximo de árvores em um documento persistente.</summary>
    public const int MaximumTrees = 512;

    /// <summary>ID estável da ferramenta machado no domínio isolado.</summary>
    public const string AxeItemId = "axe";

    /// <summary>ID estável da ferramenta enxada no domínio isolado.</summary>
    public const string HoeItemId = "hoe";

    /// <summary>Madeira devolvida pelo machado.</summary>
    public const int AxeWoodQuantity = 1;

    /// <summary>Muda devolvida por qualquer remoção válida.</summary>
    public const int RemovedSaplingQuantity = 1;

    /// <summary>Estágio derivado do progresso, limitado ao estágio maduro.</summary>
    public static int Stage(int growthProgress)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(growthProgress);
        return Math.Min(MatureStage, growthProgress / GrowthUnitsPerStage);
    }

    /// <summary>Indica maturidade em 28 unidades ou mais.</summary>
    public static bool IsMature(int growthProgress)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(growthProgress);
        return growthProgress >= BaseGrowthUnits;
    }

    /// <summary>Unidades de idade desde a maturidade; zero antes dela.</summary>
    public static int AgeProgress(int growthProgress)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(growthProgress);
        return Math.Max(0, growthProgress - BaseGrowthUnits);
    }

    /// <summary>Multiplicador diário da qualidade da muda.</summary>
    public static int GrowthMultiplier(CropQuality saplingQuality) => saplingQuality switch
    {
        CropQuality.Normal => 1,
        CropQuality.Silver => 2,
        CropQuality.Gold => 3,
        CropQuality.Iridium => 5,
        _ => throw new ArgumentOutOfRangeException(nameof(saplingQuality),
            $"Qualidade de muda inválida: {(int)saplingQuality}."),
    };

    /// <summary>Dias canônicos restantes até a maturidade, arredondados para cima.</summary>
    public static int DaysToMaturity(int growthProgress, CropQuality saplingQuality)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(growthProgress);
        if (growthProgress >= BaseGrowthUnits) return 0;
        int multiplier = GrowthMultiplier(saplingQuality);
        int remaining = BaseGrowthUnits - growthProgress;
        return (remaining + multiplier - 1) / multiplier;
    }

    /// <summary>Qualidade derivada exclusivamente das unidades de idade pós-maturidade.</summary>
    public static CropQuality FruitQualityForAge(int ageProgress)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(ageProgress);
        if (ageProgress < SilverAgeThreshold) return CropQuality.Normal;
        if (ageProgress < GoldAgeThreshold) return CropQuality.Silver;
        if (ageProgress < IridiumAgeThreshold) return CropQuality.Gold;
        return CropQuality.Iridium;
    }

    /// <summary>Qualidade derivada do progresso total, descontando as 28 unidades-base.</summary>
    public static CropQuality FruitQualityForProgress(int growthProgress) =>
        FruitQualityForAge(AgeProgress(growthProgress));

    /// <summary>Indica se a estação ou a estufa permite produzir frutos.</summary>
    public static bool ProducesInSeason(FruitTreeDefinition definition, FruitTreeSeason season,
        bool inGreenhouse)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ValidateSeason(season);
        return inGreenhouse || definition.Season == season;
    }

    /// <summary>Valida uma estação definida antes de qualquer avanço de dia.</summary>
    public static void ValidateSeason(FruitTreeSeason season)
    {
        if (!Enum.IsDefined(season))
            throw new ArgumentOutOfRangeException(nameof(season),
                $"Estação inválida: {(int)season}.");
    }

    /// <summary>Valida uma qualidade de produto no intervalo Normal..Iridium.</summary>
    public static void ValidateQuality(CropQuality quality)
    {
        if (!Enum.IsDefined(quality))
            throw new ArgumentOutOfRangeException(nameof(quality),
                $"Qualidade inválida: {(int)quality}.");
    }

    /// <summary>Valida qualidade para leitura de save, convertendo o erro em dado inválido.</summary>
    public static void ValidateQualityForSave(CropQuality quality, string fieldName, int index)
    {
        if (!Enum.IsDefined(quality))
            throw new InvalidDataException(
                $"A árvore no índice {index} tem {fieldName} inválida: {(int)quality}.");
    }

    /// <summary>
    /// Ocupação da árvore: 3x3 completa enquanto imatura e somente o centro quando madura.
    /// A coleção é nova a cada chamada para não expor estado mutável.
    /// </summary>
    public static FruitTreeTile[] OccupiedTiles(FruitTreeState tree)
    {
        ArgumentNullException.ThrowIfNull(tree);
        return OccupiedTiles(tree.AreaId, tree.TileX, tree.TileY, tree.IsMature);
    }

    /// <summary>
    /// Indica se a árvore ocupa a coordenada informada. Árvores de outra área nunca ocupam
    /// a coordenada; árvores maduras ocupam somente o centro.
    /// </summary>
    public static bool Occupies(FruitTreeState tree, FruitTreeTile tile)
    {
        ArgumentNullException.ThrowIfNull(tree);
        if (!string.Equals(tree.AreaId, tile.AreaId, StringComparison.Ordinal)) return false;
        if (tree.IsMature)
            return tree.TileX == tile.TileX && tree.TileY == tile.TileY;
        return Math.Abs((long)tree.TileX - tile.TileX) <= 1
            && Math.Abs((long)tree.TileY - tile.TileY) <= 1;
    }

    /// <summary>
    /// Verifica o plantio de uma muda no centro informado. Exige o centro e as oito células
    /// vizinhas livres de outras árvores e de bloqueios fornecidos. A árvore nova é imatura,
    /// portanto sempre exige o 3x3.
    /// </summary>
    public static bool CanPlantAt(string areaId, int tileX, int tileY,
        IEnumerable<FruitTreeState> existingTrees, IEnumerable<FruitTreeTile> blockedTiles,
        bool allowEdgeOverhang = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(areaId);
        return CanPlantCore(areaId, tileX, tileY, requireThreeByThree: true,
            existingTrees, blockedTiles, ignoredTree: null, allowEdgeOverhang);
    }

    /// <summary>
    /// Verifica o plantio de um estado candidato. Um candidato imaturo exige 3x3; um
    /// candidato maduro exige somente o centro. Árvores imaturas existentes ocupam 3x3 e
    /// árvores maduras existentes ocupam apenas o centro.
    /// </summary>
    public static bool CanPlantAt(FruitTreeState candidate,
        IEnumerable<FruitTreeState> existingTrees, IEnumerable<FruitTreeTile> blockedTiles)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        return CanPlantCore(candidate.AreaId, candidate.TileX, candidate.TileY,
            requireThreeByThree: !candidate.IsMature, existingTrees, blockedTiles,
            ignoredTree: candidate);
    }

    /// <summary>
    /// Remove com a ferramenta informada. Somente machado e enxada são aceitos; qualquer
    /// outro ID devolve falha sem recompensas.
    /// </summary>
    public static FruitTreeRemovalResult Remove(FruitTreeState tree, string? toolItemId)
    {
        ArgumentNullException.ThrowIfNull(tree);
        if (string.Equals(toolItemId, AxeItemId, StringComparison.Ordinal))
            return RemoveWithAxe(tree);
        if (string.Equals(toolItemId, HoeItemId, StringComparison.Ordinal))
            return RemoveWithHoe(tree);
        return new FruitTreeRemovalResult(FruitTreeRemovalStatus.InvalidTool, []);
    }

    /// <summary>
    /// Machado devolve uma muda da mesma espécie e, fora do primeiro estágio, madeira.
    /// No primeiro estágio a árvore ainda é uma muda: devolve apenas a muda, preservando
    /// a qualidade original e sem recompensa de árvore madura.
    /// </summary>
    public static FruitTreeRemovalResult RemoveWithAxe(FruitTreeState tree)
    {
        ArgumentNullException.ThrowIfNull(tree);
        if (tree.GrowthProgress < GrowthUnitsPerStage)
        {
            FruitTreeItemReward[] saplingOnly =
            [
                new(tree.Definition.SaplingItemId, RemovedSaplingQuantity, tree.SaplingQuality),
            ];
            return new FruitTreeRemovalResult(FruitTreeRemovalStatus.Success, Array.AsReadOnly(saplingOnly));
        }

        FruitTreeItemReward[] rewards =
        [
            new(tree.Definition.WoodItemId, AxeWoodQuantity, CropQuality.Normal),
            new(tree.Definition.SaplingItemId, RemovedSaplingQuantity, tree.FruitQuality),
        ];
        return new FruitTreeRemovalResult(FruitTreeRemovalStatus.Success, Array.AsReadOnly(rewards));
    }

    /// <summary>
    /// Enxada recupera somente a muda da mesma espécie, identificada pelo tile-base da
    /// árvore, preservando a qualidade original da muda.
    /// </summary>
    public static FruitTreeRemovalResult RemoveWithHoe(FruitTreeState tree)
    {
        ArgumentNullException.ThrowIfNull(tree);
        FruitTreeItemReward[] rewards =
        [
            new(tree.Definition.SaplingItemId, RemovedSaplingQuantity, tree.SaplingQuality),
        ];
        return new FruitTreeRemovalResult(FruitTreeRemovalStatus.Success, Array.AsReadOnly(rewards));
    }

    private static bool CanPlantCore(string areaId, int tileX, int tileY,
        bool requireThreeByThree, IEnumerable<FruitTreeState> existingTrees,
        IEnumerable<FruitTreeTile> blockedTiles, FruitTreeState? ignoredTree,
        bool allowEdgeOverhang = false)
    {
        ArgumentNullException.ThrowIfNull(existingTrees);
        ArgumentNullException.ThrowIfNull(blockedTiles);

        if (tileX < 0 || tileY < 0) return false;
        if (tileX > int.MaxValue - 1 || tileY > int.MaxValue - 1) return false;
        if (requireThreeByThree && !allowEdgeOverhang && (tileX < 1 || tileY < 1))
            return false;

        FruitTreeState[] trees = existingTrees.ToArray();
        FruitTreeTile[] blocked = blockedTiles.ToArray();
        int minX = requireThreeByThree ? tileX - 1 : tileX;
        int maxX = requireThreeByThree ? tileX + 1 : tileX;
        int minY = requireThreeByThree ? tileY - 1 : tileY;
        int maxY = requireThreeByThree ? tileY + 1 : tileY;

        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                var cell = new FruitTreeTile(areaId, x, y);
                foreach (FruitTreeTile blockedTile in blocked)
                    if (blockedTile == cell) return false;

                foreach (FruitTreeState tree in trees)
                {
                    if (ReferenceEquals(tree, ignoredTree)) continue;
                    if (Occupies(tree, cell)) return false;
                }
            }
        }

        return true;
    }

    private static FruitTreeTile[] OccupiedTiles(string areaId, int tileX, int tileY,
        bool mature)
    {
        if (mature) return [new FruitTreeTile(areaId, tileX, tileY)];

        var tiles = new FruitTreeTile[9];
        int index = 0;
        for (int y = tileY - 1; y <= tileY + 1; y++)
        {
            for (int x = tileX - 1; x <= tileX + 1; x++)
                tiles[index++] = new FruitTreeTile(areaId, x, y);
        }
        return tiles;
    }
}
