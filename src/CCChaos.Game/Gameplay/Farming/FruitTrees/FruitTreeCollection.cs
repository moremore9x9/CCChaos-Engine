using System.Collections.ObjectModel;
using CCChaos.Game.Calendar;

namespace CCChaos.Game.Farming.FruitTrees;

/// <summary>Resultado de uma tentativa de plantio na coleção.</summary>
internal enum FruitTreePlantStatus
{
    /// <summary>A muda foi adicionada à coleção.</summary>
    Success = 0,

    /// <summary>O tile-base ou o 3x3 sairia dos limites não negativos.</summary>
    InvalidTile = 1,

    /// <summary>O predicado de obstáculos bloqueou ao menos uma célula do 3x3.</summary>
    Blocked = 2,

    /// <summary>Outra muda ou árvore já ocupa ao menos uma célula do 3x3.</summary>
    Occupied = 3,
}

/// <summary>Resultado imutável de um plantio; <see cref="Tree"/> só existe em caso de sucesso.</summary>
internal sealed record FruitTreePlantResult(FruitTreePlantStatus Status, FruitTreeState? Tree)
{
    /// <summary>Verdadeiro somente quando a muda foi efetivamente adicionada.</summary>
    public bool Succeeded => Status == FruitTreePlantStatus.Success;
}

/// <summary>Resultado de uma coleta por tile-base. Quantidade zero não muta o estado.</summary>
internal sealed record FruitTreeCollectResult(
    FruitTreeState? Tree, string? ProduceItemId, int Quantity, CropQuality Quality)
{
    /// <summary>Coleta vazia devolvida quando não há árvore ou não há frutos acumulados.</summary>
    public static FruitTreeCollectResult None => new(null, null, 0, CropQuality.Normal);

    /// <summary>Verdadeiro quando algum fruto foi entregue.</summary>
    public bool Succeeded => Tree is not null && Quantity > 0;
}

/// <summary>Estado de uma remoção por tile-base.</summary>
internal enum FruitTreeRemovalAttemptStatus
{
    /// <summary>A árvore foi removida e as recompensas foram calculadas uma única vez.</summary>
    Success = 0,

    /// <summary>Não existe árvore com aquele tile-base na área informada.</summary>
    TreeNotFound = 1,

    /// <summary>A ferramenta não remove árvores frutíferas; nada foi removido.</summary>
    InvalidTool = 2,
}

/// <summary>Resultado transacional de uma remoção; a coleção só muta quando há sucesso.</summary>
internal sealed record FruitTreeRemovalAttempt(
    FruitTreeRemovalAttemptStatus Status,
    FruitTreeState? Tree,
    IReadOnlyList<FruitTreeItemReward> Rewards)
{
    /// <summary>Verdadeiro somente quando a árvore foi efetivamente removida.</summary>
    public bool Succeeded => Status == FruitTreeRemovalAttemptStatus.Success;
}

/// <summary>
/// Resultado do avanço diário canônico da coleção. <see cref="Applied"/> é falso quando o
/// mesmo dia já havia sido aplicado, caso em que nenhum progresso ou fruto foi alterado.
/// </summary>
internal readonly record struct FruitTreeDayAdvance(
    long DayIndex, bool Applied, int TreesAdvanced, int NewFruits);

/// <summary>
/// Coleção persistente de árvores frutíferas, separada de <c>ResourceNode</c> e das regras de
/// agricultura anual. A coleção concentra plantio com 3x3, avanço diário idempotente, coleta
/// por tile-base, remoção transacional e captura de save. Não conhece cena, UI, inventário,
/// textura, clima ou RNG.
/// </summary>
internal sealed class FruitTreeCollection
{
    private readonly FruitTreeCatalog _catalog;
    private readonly List<FruitTreeState> _trees;
    private readonly ReadOnlyCollection<FruitTreeState> _treesView;
    private long? _lastAdvancedDay;

    private FruitTreeCollection(FruitTreeCatalog catalog, IEnumerable<FruitTreeState> trees)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(trees);
        _catalog = catalog;
        _trees = trees.ToList();
        if (_trees.Count > FruitTreeRules.MaximumTrees)
            throw new InvalidDataException(
                $"A coleção excede o limite de {FruitTreeRules.MaximumTrees} árvores frutíferas.");
        ValidateInvariants();
        _treesView = _trees.AsReadOnly();
    }

    /// <summary>Cria uma coleção vazia; o catálogo padrão é usado quando omitido.</summary>
    public static FruitTreeCollection Create(FruitTreeCatalog? catalog = null) =>
        new(catalog ?? FruitTreeCatalog.Default, []);

    /// <summary>Reconstrói uma coleção a partir de estados já validados por save.</summary>
    internal static FruitTreeCollection Restore(FruitTreeCatalog catalog,
        IEnumerable<FruitTreeState> trees, long? lastAdvancedDay = null)
    {
        var collection = new FruitTreeCollection(catalog, trees);
        collection._lastAdvancedDay = lastAdvancedDay;
        return collection;
    }

    /// <summary>Catálogo usado para resolver e validar as espécies.</summary>
    public FruitTreeCatalog Catalog => _catalog;

    /// <summary>Árvores em ordem de inserção, expostas somente para leitura.</summary>
    public IReadOnlyList<FruitTreeState> Trees => _treesView;

    /// <summary>Quantidade de árvores da coleção.</summary>
    public int Count => _trees.Count;

    /// <summary>Último dia canônico aplicado, ou nulo antes do primeiro avanço.</summary>
    public long? LastAdvancedDay => _lastAdvancedDay;

    /// <summary>
    /// Converte um índice absoluto de dia no calendário real para a estação produtiva.
    /// Reutiliza <see cref="GameDate"/>; não cria relógio paralelo.
    /// </summary>
    public static FruitTreeSeason SeasonForDay(long dayIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(dayIndex);
        return (FruitTreeSeason)GameDate.FromDayIndex(dayIndex).SeasonIndex;
    }

    /// <summary>Busca a árvore cujo tile-base coincide exatamente com a coordenada.</summary>
    public FruitTreeState? FindAt(string areaId, int tileX, int tileY)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(areaId);
        foreach (FruitTreeState tree in _trees)
        {
            if (!string.Equals(tree.AreaId, areaId, StringComparison.Ordinal)) continue;
            if (tree.TileX == tileX && tree.TileY == tileY) return tree;
        }
        return null;
    }

    /// <summary>
    /// Busca a árvore que ocupa uma coordenada: 3x3 quando imatura, somente o centro quando
    /// madura. Útil para o alvo visual, mas coleta e remoção usam o tile-base.
    /// </summary>
    public FruitTreeState? FindOccupantAt(string areaId, int tileX, int tileY)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(areaId);
        var tile = new FruitTreeTile(areaId, tileX, tileY);
        foreach (FruitTreeState tree in _trees)
            if (FruitTreeRules.Occupies(tree, tile)) return tree;
        return null;
    }

    /// <summary>
    /// Verifica se a muda pode ser plantada no tile-base. Exige o centro e as oito células
    /// vizinhas livres, dentro de limites não negativos, sem sobreposição de mudas/árvores e
    /// sem obstáculo relatado por <paramref name="isBlocked"/>.
    /// </summary>
    public bool CanPlantAt(string areaId, int tileX, int tileY,
        Func<int, int, bool>? isBlocked = null, bool allowEdgeOverhang = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(areaId);
        if (!IsFootprintInBounds(tileX, tileY, allowEdgeOverhang)) return false;
        List<FruitTreeTile> blocked = CollectBlockedTiles(areaId, tileX, tileY, isBlocked);
        return FruitTreeRules.CanPlantAt(areaId, tileX, tileY, _trees, blocked, allowEdgeOverhang);
    }

    /// <summary>
    /// Planta uma muda no tile-base de forma transacional. A árvore só é adicionada depois de
    /// validar catálogo, qualidade, dia, limites, obstáculos e sobreposição; em qualquer falha
    /// a coleção permanece inalterada.
    /// </summary>
    public FruitTreePlantResult Plant(FruitTreeDefinition definition, CropQuality saplingQuality,
        string areaId, int tileX, int tileY, long plantedDay,
        Func<int, int, bool>? isBlocked = null, bool allowEdgeOverhang = false)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentException.ThrowIfNullOrWhiteSpace(areaId);
        if (!_catalog.TryGet(definition.Id, out FruitTreeDefinition? known) || known != definition)
            throw new ArgumentException(
                $"A espécie '{definition.Id}' não pertence ao catálogo desta coleção.",
                nameof(definition));
        FruitTreeRules.ValidateQuality(saplingQuality);
        ArgumentOutOfRangeException.ThrowIfNegative(plantedDay, nameof(plantedDay));

        if (!IsFootprintInBounds(tileX, tileY, allowEdgeOverhang))
            return new FruitTreePlantResult(FruitTreePlantStatus.InvalidTile, null);

        List<FruitTreeTile> blocked = CollectBlockedTiles(areaId, tileX, tileY, isBlocked);
        if (blocked.Count > 0)
            return new FruitTreePlantResult(FruitTreePlantStatus.Blocked, null);
        if (IsFootprintOccupied(areaId, tileX, tileY)
            || !FruitTreeRules.CanPlantAt(areaId, tileX, tileY, _trees, blocked, allowEdgeOverhang))
            return new FruitTreePlantResult(FruitTreePlantStatus.Occupied, null);

        FruitTreeState tree = FruitTreeState.Plant(definition, saplingQuality, areaId, tileX, tileY,
            plantedDay);
        _trees.Add(tree);
        return new FruitTreePlantResult(FruitTreePlantStatus.Success, tree);
    }

    /// <summary>
    /// Coleta todos os frutos da árvore cujo tile-base coincide com a coordenada. A coleta é
    /// atômica: devolve quantidade e qualidade e zera o acúmulo uma única vez.
    /// </summary>
    public FruitTreeCollectResult CollectAt(string areaId, int tileX, int tileY)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(areaId);
        FruitTreeState? tree = FindAt(areaId, tileX, tileY);
        if (tree is null) return FruitTreeCollectResult.None;

        FruitTreeHarvest harvest = tree.Collect();
        return new FruitTreeCollectResult(tree, tree.Definition.ProduceItemId,
            harvest.Quantity, harvest.Quality);
    }

    /// <summary>
    /// Remove a árvore do tile-base com machado ou enxada. As recompensas são calculadas
    /// antes de qualquer mutação; ferramenta inválida ou árvore ausente não alteram a coleção.
    /// O chamador aplica as recompensas ao inventário real.
    /// </summary>
    public FruitTreeRemovalAttempt RemoveAt(string areaId, int tileX, int tileY,
        string? toolItemId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(areaId);
        FruitTreeState? tree = FindAt(areaId, tileX, tileY);
        if (tree is null)
            return new FruitTreeRemovalAttempt(FruitTreeRemovalAttemptStatus.TreeNotFound,
                null, []);

        FruitTreeRemovalResult removal = FruitTreeRules.Remove(tree, toolItemId);
        if (!removal.Succeeded)
            return new FruitTreeRemovalAttempt(FruitTreeRemovalAttemptStatus.InvalidTool,
                tree, removal.Rewards);

        _trees.Remove(tree);
        return new FruitTreeRemovalAttempt(FruitTreeRemovalAttemptStatus.Success,
            tree, removal.Rewards);
    }

    /// <summary>
    /// Avança um dia canônico deduzindo a estação do índice absoluto. Chamar duas vezes com o
    /// mesmo índice não duplica progresso nem frutos.
    /// </summary>
    public FruitTreeDayAdvance AdvanceDay(long dayIndex, bool isGreenhouse) =>
        AdvanceDayCore(dayIndex, SeasonForDay(dayIndex), _ => isGreenhouse);

    /// <summary>Avança um dia canônico com a estação explicitada e a estufa global.</summary>
    public FruitTreeDayAdvance AdvanceDay(long dayIndex, FruitTreeSeason season,
        bool isGreenhouse) => AdvanceDayCore(dayIndex, season, _ => isGreenhouse);

    /// <summary>
    /// Avança um dia canônico decidindo a estufa por árvore, o que permite coleções mistas.
    /// O predicado é avaliado para todas as árvores antes de qualquer mutação.
    /// </summary>
    public FruitTreeDayAdvance AdvanceDay(long dayIndex, FruitTreeSeason season,
        Func<FruitTreeState, bool> isGreenhouse)
    {
        ArgumentNullException.ThrowIfNull(isGreenhouse);
        return AdvanceDayCore(dayIndex, season, isGreenhouse);
    }

    /// <summary>Captura o documento versionado com ordenação determinística.</summary>
    public FruitTreeCollectionSaveData CaptureState() =>
        FruitTreeCollectionSaveData.Capture(this);

    private FruitTreeDayAdvance AdvanceDayCore(long dayIndex, FruitTreeSeason season,
        Func<FruitTreeState, bool> isGreenhouse)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(dayIndex, nameof(dayIndex));
        FruitTreeRules.ValidateSeason(season);

        if (_lastAdvancedDay == dayIndex)
            return new FruitTreeDayAdvance(dayIndex, Applied: false, 0, 0);
        if (_lastAdvancedDay > dayIndex)
            throw new ArgumentOutOfRangeException(nameof(dayIndex),
                $"O dia {dayIndex} é anterior ao último dia aplicado {_lastAdvancedDay}.");

        var greenhouseFlags = new bool[_trees.Count];
        for (int index = 0; index < _trees.Count; index++)
            greenhouseFlags[index] = isGreenhouse(_trees[index]);

        int newFruits = 0;
        for (int index = 0; index < _trees.Count; index++)
            if (_trees[index].AdvanceDay(season, greenhouseFlags[index])) newFruits++;

        _lastAdvancedDay = dayIndex;
        return new FruitTreeDayAdvance(dayIndex, Applied: true, _trees.Count, newFruits);
    }

    private bool IsFootprintOccupied(string areaId, int tileX, int tileY)
    {
        for (int y = tileY - 1; y <= tileY + 1; y++)
        {
            for (int x = tileX - 1; x <= tileX + 1; x++)
            {
                var cell = new FruitTreeTile(areaId, x, y);
                foreach (FruitTreeState tree in _trees)
                    if (FruitTreeRules.Occupies(tree, cell)) return true;
            }
        }
        return false;
    }

    private static List<FruitTreeTile> CollectBlockedTiles(string areaId, int tileX, int tileY,
        Func<int, int, bool>? isBlocked)
    {
        var blocked = new List<FruitTreeTile>(9);
        if (isBlocked is null) return blocked;

        for (int y = tileY - 1; y <= tileY + 1; y++)
            for (int x = tileX - 1; x <= tileX + 1; x++)
                if (isBlocked(x, y)) blocked.Add(new FruitTreeTile(areaId, x, y));
        return blocked;
    }

    private static bool IsFootprintInBounds(int tileX, int tileY, bool allowEdgeOverhang = false) =>
        tileX >= (allowEdgeOverhang ? 0 : 1) && tileY >= (allowEdgeOverhang ? 0 : 1)
        && tileX <= int.MaxValue - 1 && tileY <= int.MaxValue - 1;

    private void ValidateInvariants()
    {
        var positions = new HashSet<(string AreaId, int TileX, int TileY)>();
        for (int index = 0; index < _trees.Count; index++)
        {
            FruitTreeState tree = _trees[index]
                ?? throw new InvalidDataException($"Árvore nula no índice {index} da coleção.");
            if (!_catalog.TryGet(tree.SpeciesId, out FruitTreeDefinition? known)
                || known != tree.Definition)
                throw new InvalidDataException(
                    $"A árvore no índice {index} referencia a espécie inválida '{tree.SpeciesId}'.");
            if (!positions.Add((tree.AreaId, tree.TileX, tree.TileY)))
                throw new InvalidDataException(
                    $"Coordenada repetida na coleção: ({tree.TileX}, {tree.TileY}) em '{tree.AreaId}'.");

            var baseTile = new FruitTreeTile(tree.AreaId, tree.TileX, tree.TileY);
            for (int previous = 0; previous < index; previous++)
            {
                FruitTreeState other = _trees[previous];
                if (FruitTreeRules.Occupies(other, baseTile)
                    || FruitTreeRules.Occupies(tree,
                        new FruitTreeTile(other.AreaId, other.TileX, other.TileY)))
                    throw new InvalidDataException(
                        $"As árvores ({other.TileX}, {other.TileY}) e ({tree.TileX}, {tree.TileY}) " +
                        $"em '{tree.AreaId}' possuem pegadas sobrepostas.");
            }
        }
    }
}
