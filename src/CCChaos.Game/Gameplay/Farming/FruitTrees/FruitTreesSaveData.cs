namespace CCChaos.Game.Farming.FruitTrees;

/// <summary>
/// DTO versionado de uma árvore frutífera, pronto para ser embutido no save principal em
/// etapa posterior. Não é um arquivo de save separado.
/// </summary>
internal sealed record FruitTreeSaveData
{
    /// <summary>ID estável da espécie.</summary>
    public required string SpeciesId { get; init; }

    /// <summary>Área persistente do tile-base.</summary>
    public required string AreaId { get; init; }

    /// <summary>Coluna do tile-base, não negativa.</summary>
    public int TileX { get; init; }

    /// <summary>Linha do tile-base, não negativa.</summary>
    public int TileY { get; init; }

    /// <summary>Qualidade da muda que originou a árvore.</summary>
    public CropQuality SaplingQuality { get; init; } = CropQuality.Normal;

    /// <summary>Progresso inteiro de crescimento e idade.</summary>
    public int GrowthProgress { get; init; }

    /// <summary>Qualidade atual do lote acumulado.</summary>
    public CropQuality FruitQuality { get; init; } = CropQuality.Normal;

    /// <summary>Frutos acumulados, de zero a três.</summary>
    public int AccumulatedFruits { get; init; }

    /// <summary>Dia canônico do plantio.</summary>
    public long PlantedDay { get; init; }

    /// <summary>Projeta um estado validado no DTO persistente.</summary>
    internal static FruitTreeSaveData FromState(FruitTreeState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return new FruitTreeSaveData
        {
            SpeciesId = state.SpeciesId,
            AreaId = state.AreaId,
            TileX = state.TileX,
            TileY = state.TileY,
            SaplingQuality = state.SaplingQuality,
            GrowthProgress = state.GrowthProgress,
            FruitQuality = state.FruitQuality,
            AccumulatedFruits = state.AccumulatedFruits,
            PlantedDay = state.PlantedDay,
        };
    }
}

/// <summary>
/// DTO versionado com a lista de árvores frutíferas. A restauração valida o documento
/// inteiro contra o catálogo antes de construir qualquer estado substituto.
/// </summary>
internal sealed record FruitTreesSaveData
{
    /// <summary>Versão atual do schema persistido.</summary>
    public const int CurrentVersion = 1;

    /// <summary>Limite de árvores por documento de save.</summary>
    public const int MaximumTrees = FruitTreeRules.MaximumTrees;

    /// <summary>Versão do schema usada pelo DTO.</summary>
    public int Version { get; init; } = CurrentVersion;

    /// <summary>Último dia canônico já aplicado, quando conhecido.</summary>
    public long? LastAdvancedDay { get; init; }

    /// <summary>Lista de árvores; um documento vazio é válido.</summary>
    public FruitTreeSaveData[]? Trees { get; init; } = [];

    /// <summary>
    /// Captura uma coleção de árvores em ordem determinística por área, linha e coluna.
    /// O limite de 512 é verificado antes de produzir o DTO.
    /// </summary>
    public static FruitTreesSaveData Capture(IEnumerable<FruitTreeState> trees,
        long? lastAdvancedDay = null)
    {
        ArgumentNullException.ThrowIfNull(trees);
        if (lastAdvancedDay is long day && day < 0)
            throw new ArgumentOutOfRangeException(nameof(lastAdvancedDay));
        FruitTreeState[] source = trees.ToArray();
        if (source.Length > MaximumTrees)
            throw new InvalidOperationException(
                $"A coleção excede o limite de {MaximumTrees} árvores frutíferas.");

        FruitTreeSaveData[] entries = source
            .Select(FruitTreeSaveData.FromState)
            .OrderBy(entry => entry.AreaId, StringComparer.Ordinal)
            .ThenBy(entry => entry.TileY)
            .ThenBy(entry => entry.TileX)
            .ToArray();
        return new FruitTreesSaveData
        {
            Version = CurrentVersion,
            LastAdvancedDay = lastAdvancedDay,
            Trees = entries,
        };
    }

    /// <summary>
    /// Valida versão, quantidade, espécies, qualidade, coordenadas, frutos e duplicidade de
    /// área/tile. Qualquer divergência impede a restauração.
    /// </summary>
    public void Validate(FruitTreeCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        if (Version != CurrentVersion)
            throw new InvalidDataException(
                $"A versão {Version} do save de árvores frutíferas não é suportada; a atual é {CurrentVersion}.");
        if (LastAdvancedDay is long lastAdvancedDay && lastAdvancedDay < 0)
            throw new InvalidDataException("O último dia aplicado das árvores frutíferas não pode ser negativo.");
        if (Trees is null)
            throw new InvalidDataException("O save de árvores frutíferas não declarou a lista de árvores.");
        if (Trees.Length > MaximumTrees)
            throw new InvalidDataException(
                $"O save de árvores frutíferas excede {MaximumTrees} árvores.");

        var positions = new HashSet<(string AreaId, int TileX, int TileY)>();
        for (int index = 0; index < Trees.Length; index++)
        {
            FruitTreeSaveData entry = Trees[index]
                ?? throw new InvalidDataException($"Árvore nula no índice {index} do save.");
            if (string.IsNullOrWhiteSpace(entry.SpeciesId)
                || !catalog.TryGet(entry.SpeciesId, out _))
                throw new InvalidDataException(
                    $"O save referencia a espécie desconhecida '{entry.SpeciesId}'.");
            if (string.IsNullOrWhiteSpace(entry.AreaId))
                throw new InvalidDataException(
                    $"A árvore '{entry.SpeciesId}' no índice {index} não possui área.");
            if (entry.TileX < 0 || entry.TileY < 0)
                throw new InvalidDataException(
                    $"A árvore '{entry.SpeciesId}' no índice {index} tem coordenadas negativas.");
            FruitTreeRules.ValidateQualityForSave(entry.SaplingQuality, "saplingQuality", index);
            FruitTreeRules.ValidateQualityForSave(entry.FruitQuality, "fruitQuality", index);
            if (entry.GrowthProgress < 0)
                throw new InvalidDataException(
                    $"A árvore '{entry.SpeciesId}' no índice {index} tem progresso negativo.");
            if (entry.AccumulatedFruits is < 0 or > FruitTreeRules.MaximumAccumulatedFruits)
                throw new InvalidDataException(
                    $"A árvore '{entry.SpeciesId}' no índice {index} tem frutos fora de 0..{FruitTreeRules.MaximumAccumulatedFruits}.");
            if (entry.PlantedDay < 0)
                throw new InvalidDataException(
                    $"A árvore '{entry.SpeciesId}' no índice {index} tem dia de plantio negativo.");
            if (!positions.Add((entry.AreaId, entry.TileX, entry.TileY)))
                throw new InvalidDataException(
                    $"Coordenada repetida no save de árvores frutíferas: ({entry.TileX}, {entry.TileY}) em '{entry.AreaId}'.");
        }
    }

    /// <summary>
    /// Valida o documento inteiro e devolve os estados na ordem persistida. Nada é
    /// devolvido se qualquer entrada for inválida.
    /// </summary>
    public FruitTreeState[] Restore(FruitTreeCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        Validate(catalog);
        FruitTreeSaveData[] entries = Trees!;
        var states = new FruitTreeState[entries.Length];
        for (int index = 0; index < entries.Length; index++)
        {
            FruitTreeSaveData entry = entries[index];
            FruitTreeDefinition definition = catalog.Get(entry.SpeciesId);
            states[index] = new FruitTreeState(definition, entry.AreaId, entry.TileX, entry.TileY,
                entry.SaplingQuality, entry.GrowthProgress, entry.FruitQuality,
                entry.AccumulatedFruits, entry.PlantedDay);
        }
        return states;
    }
}
