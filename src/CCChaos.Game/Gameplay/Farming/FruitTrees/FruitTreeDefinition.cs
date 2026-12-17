namespace CCChaos.Game.Farming.FruitTrees;

/// <summary>
/// Estação produtiva de uma árvore frutífera. Os índices coincidem com
/// <c>GameDate.SeasonIndex</c> para permitir a conversão explícita na integração.
/// </summary>
internal enum FruitTreeSeason
{
    /// <summary>Primavera, índice 0 do calendário.</summary>
    Spring = 0,

    /// <summary>Verão, índice 1 do calendário.</summary>
    Summer = 1,

    /// <summary>Outono, índice 2 do calendário.</summary>
    Fall = 2,

    /// <summary>Inverno, índice 3 do calendário; nenhuma espécie atual produz nele.</summary>
    Winter = 3,
}

/// <summary>
/// Definição imutável de uma espécie de árvore frutífera. Os IDs de item são strings
/// estáveis e não são resolvidos contra o catálogo de itens nesta etapa isolada.
/// </summary>
internal sealed record FruitTreeDefinition(
    string Id,
    string DisplayName,
    string ProduceItemId,
    string SaplingItemId,
    FruitTreeSeason Season,
    string WoodItemId = "wood");
