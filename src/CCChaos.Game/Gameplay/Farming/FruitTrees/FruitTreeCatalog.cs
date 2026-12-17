namespace CCChaos.Game.Farming.FruitTrees;

/// <summary>
/// Catálogo em memória das oito espécies autorizadas. O catálogo é validado na construção,
/// não lê JSON e não depende de conteúdo gráfico, save global ou cena.
/// </summary>
internal sealed class FruitTreeCatalog
{
    /// <summary>Quantidade exata de espécies do catálogo.</summary>
    public const int SpeciesCount = 8;

    /// <summary>Comprimento máximo de um nome de exibição.</summary>
    public const int MaximumDisplayNameLength = 80;

    private static readonly FruitTreeCatalog DefaultCatalog = new(CreateDefaultDefinitions());

    private readonly Dictionary<string, FruitTreeDefinition> _byId;
    private readonly IReadOnlyList<FruitTreeDefinition> _species;

    private FruitTreeCatalog(IEnumerable<FruitTreeDefinition> definitions)
    {
        ArgumentNullException.ThrowIfNull(definitions);
        FruitTreeDefinition[] source = definitions.ToArray();
        if (source.Length != SpeciesCount)
            throw new ArgumentException($"O catálogo deve conter exatamente {SpeciesCount} espécies.",
                nameof(definitions));

        var byId = new Dictionary<string, FruitTreeDefinition>(StringComparer.Ordinal);
        for (int index = 0; index < source.Length; index++)
        {
            FruitTreeDefinition definition = source[index]
                ?? throw new ArgumentException($"Espécie nula no índice {index}.", nameof(definitions));
            Validate(definition, index);
            if (!byId.TryAdd(definition.Id, definition))
                throw new ArgumentException($"ID de árvore frutífera repetido: '{definition.Id}'.",
                    nameof(definitions));
        }

        _species = Array.AsReadOnly(source);
        _byId = byId;
    }

    /// <summary>Catálogo padrão compartilhado, com exatamente oito espécies.</summary>
    public static FruitTreeCatalog Default => DefaultCatalog;

    /// <summary>Lista somente leitura na ordem estável do catálogo.</summary>
    public IReadOnlyList<FruitTreeDefinition> All => _species;

    /// <summary>Quantidade de espécies disponíveis.</summary>
    public int Count => _species.Count;

    /// <summary>Cria ou devolve o catálogo padrão em memória.</summary>
    public static FruitTreeCatalog CreateDefault() => DefaultCatalog;

    /// <summary>Busca uma espécie pelo ID estável; IDs são comparados ordinalmente.</summary>
    public FruitTreeDefinition Get(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        return _byId.TryGetValue(id, out FruitTreeDefinition? definition)
            ? definition
            : throw new InvalidDataException($"Árvore frutífera não definida: '{id}'.");
    }

    /// <summary>Tenta buscar uma espécie sem lançar para IDs vazios ou desconhecidos.</summary>
    public bool TryGet(string id, out FruitTreeDefinition? definition)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            definition = null;
            return false;
        }
        return _byId.TryGetValue(id, out definition);
    }

    /// <summary>Constrói um catálogo alternativo validado; usado por testes e integração.</summary>
    internal static FruitTreeCatalog FromDefinitions(IEnumerable<FruitTreeDefinition> definitions) =>
        new(definitions);

    private static void Validate(FruitTreeDefinition definition, int index)
    {
        if (!FarmingIdentifier.IsValid(definition.Id))
            throw new ArgumentException($"Espécie {index}: id inválido: '{definition.Id}'.");
        if (string.IsNullOrWhiteSpace(definition.DisplayName)
            || definition.DisplayName.Length > MaximumDisplayNameLength)
            throw new ArgumentException(
                $"A espécie '{definition.Id}' precisa de displayName não vazio e com no máximo {MaximumDisplayNameLength} caracteres.");
        if (!FarmingIdentifier.IsValid(definition.ProduceItemId))
            throw new ArgumentException($"A espécie '{definition.Id}' tem produceItemId inválido.");
        if (!FarmingIdentifier.IsValid(definition.SaplingItemId))
            throw new ArgumentException($"A espécie '{definition.Id}' tem saplingItemId inválido.");
        if (!FarmingIdentifier.IsValid(definition.WoodItemId))
            throw new ArgumentException($"A espécie '{definition.Id}' tem woodItemId inválido.");
        if (string.Equals(definition.ProduceItemId, definition.SaplingItemId, StringComparison.Ordinal))
            throw new ArgumentException(
                $"A espécie '{definition.Id}' não pode usar o mesmo item como produto e muda.");
        if (string.Equals(definition.WoodItemId, definition.SaplingItemId, StringComparison.Ordinal))
            throw new ArgumentException(
                $"A espécie '{definition.Id}' não pode usar madeira e muda com o mesmo ID.");
        if (!Enum.IsDefined(definition.Season))
            throw new ArgumentException($"A espécie '{definition.Id}' tem estação inválida.");
    }

    private static FruitTreeDefinition[] CreateDefaultDefinitions() =>
    [
        new("apricot", "Damasco", "apricot", "apricotSapling", FruitTreeSeason.Spring),
        new("cherry", "Cereja", "cherry", "cherrySapling", FruitTreeSeason.Spring),
        new("banana", "Banana", "banana", "bananaSapling", FruitTreeSeason.Summer),
        new("mango", "Manga", "mango", "mangoSapling", FruitTreeSeason.Summer),
        new("orange", "Laranja", "orange", "orangeSapling", FruitTreeSeason.Summer),
        new("peach", "Pêssego", "peach", "peachSapling", FruitTreeSeason.Summer),
        new("apple", "Maçã", "apple", "appleSapling", FruitTreeSeason.Fall),
        new("pomegranate", "Romã", "pomegranate", "pomegranateSapling", FruitTreeSeason.Fall),
    ];
}
