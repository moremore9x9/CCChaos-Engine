namespace CCChaos.Game.Farming.FruitTrees;

/// <summary>
/// Documento persistente versionado das árvores frutíferas. A versão 1 é o schema atual;
/// um documento ausente ou de versão 0 é migrado para uma coleção vazia, pois versões
/// anteriores do jogo não possuíam árvores frutíferas. O DTO não é um arquivo separado e
/// deve ser embutido no save principal pela integração. Reutiliza <see cref="FruitTreeSaveData"/>
/// e <see cref="FruitTreesSaveData"/> como schema-base e acrescenta migração vazia e validação
/// de sobreposição de pegadas.
/// </summary>
internal sealed record FruitTreeCollectionSaveData
{
    /// <summary>Versão atual do schema persistido.</summary>
    public const int CurrentVersion = 1;

    /// <summary>Versão do documento; zero identifica um documento legado sem árvores.</summary>
    public int Version { get; init; } = CurrentVersion;

    /// <summary>Último dia canônico aplicado, quando conhecido.</summary>
    public long? LastAdvancedDay { get; init; }

    /// <summary>Árvores persistidas; um documento vazio é válido.</summary>
    public FruitTreeSaveData[]? Trees { get; init; } = [];

    /// <summary>Documento vazio na versão atual.</summary>
    public static FruitTreeCollectionSaveData Empty => new();

    /// <summary>Captura a coleção inteira em ordem determinística por área, linha e coluna.</summary>
    public static FruitTreeCollectionSaveData Capture(FruitTreeCollection collection)
    {
        ArgumentNullException.ThrowIfNull(collection);
        return Capture(collection.Trees, collection.LastAdvancedDay);
    }

    /// <summary>Captura estados já validados; o limite de 512 é verificado antes do DTO.</summary>
    public static FruitTreeCollectionSaveData Capture(IEnumerable<FruitTreeState> trees,
        long? lastAdvancedDay = null)
    {
        FruitTreesSaveData captured = FruitTreesSaveData.Capture(trees, lastAdvancedDay);
        return new FruitTreeCollectionSaveData
        {
            Version = CurrentVersion,
            LastAdvancedDay = captured.LastAdvancedDay,
            Trees = captured.Trees,
        };
    }

    /// <summary>
    /// Valida o documento inteiro: versão, quantidade, espécie, área, tile, qualidades,
    /// progresso, frutos, dia de plantio, duplicidade e sobreposição de pegadas. Nada é
    /// restaurado se qualquer entrada for inválida.
    /// </summary>
    public void Validate(FruitTreeCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        FruitTreeState[] states = ToLegacy().Restore(catalog);
        _ = FruitTreeCollection.Restore(catalog, states, LastAdvancedDay);
    }

    /// <summary>
    /// Valida e devolve uma coleção nova. O documento precisa estar na versão atual; use
    /// <see cref="RestoreOrEmpty"/> para aceitar documentos ausentes ou legados.
    /// </summary>
    public FruitTreeCollection Restore(FruitTreeCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        FruitTreeState[] states = ToLegacy().Restore(catalog);
        return FruitTreeCollection.Restore(catalog, states, LastAdvancedDay);
    }

    /// <summary>
    /// Restaura a coleção aplicando a migração padrão: documento nulo ou de versão 0 vira
    /// coleção vazia; versão atual é validada normalmente; versões futuras são rejeitadas.
    /// </summary>
    public static FruitTreeCollection RestoreOrEmpty(FruitTreeCollectionSaveData? data,
        FruitTreeCatalog? catalog = null)
    {
        FruitTreeCatalog resolved = catalog ?? FruitTreeCatalog.Default;
        if (data is null || data.Version == 0)
            return FruitTreeCollection.Create(resolved);
        return data.Restore(resolved);
    }

    private FruitTreesSaveData ToLegacy() => new()
    {
        Version = Version,
        LastAdvancedDay = LastAdvancedDay,
        Trees = Trees,
    };

    /// <summary>
    /// Projeta o documento no schema já embutido em <c>DemoSaveData.FruitTrees</c>. A
    /// projeção não valida; o chamador deve validar antes de gravar.
    /// </summary>
    public FruitTreesSaveData ToEmbeddedSaveData() => ToLegacy();

    /// <summary>Converte o documento já embutido no save global para o DTO da coleção.</summary>
    public static FruitTreeCollectionSaveData FromEmbeddedSaveData(FruitTreesSaveData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return new FruitTreeCollectionSaveData
        {
            Version = data.Version,
            LastAdvancedDay = data.LastAdvancedDay,
            Trees = data.Trees,
        };
    }
}
