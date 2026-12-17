namespace CCChaos.Game.Farming.Greenhouse;

/// <summary>Coordenada lógica de tile no espaço interno da estufa.</summary>
internal readonly record struct GreenhouseTile(int X, int Y);

/// <summary>
/// Definição geométrica e identidade persistente da estufa. O centro 12x10 é solo comum; a
/// moldura de madeira de um tile aceita aspersores e a faixa externa de dois tiles reserva as
/// 18 posições periféricas de árvores frutíferas. O mapa interno, a arte, o portal e a
/// colocação física da estufa na fazenda são dependências do proprietário e não são
/// definidos por este domínio. As 18 posições são somente layout periférico, não um limite
/// global de árvores.
/// </summary>
internal static class GreenhouseDefinition
{
    /// <summary>Identificador persistente da área interna da estufa.</summary>
    public const string AreaId = "greenhouse";

    /// <summary>Primeira coluna do solo cultivável comum.</summary>
    public const int SoilMinX = 0;

    /// <summary>Primeira linha do solo cultivável comum.</summary>
    public const int SoilMinY = 0;

    /// <summary>Largura do solo cultivável comum, em tiles.</summary>
    public const int SoilWidth = 12;

    /// <summary>Altura do solo cultivável comum, em tiles.</summary>
    public const int SoilHeight = 10;

    /// <summary>Total de tiles do solo cultivável comum.</summary>
    public const int SoilTileCount = SoilWidth * SoilHeight;

    /// <summary>Primeira coluna da moldura de madeira.</summary>
    public const int BorderMinX = SoilMinX - 1;

    /// <summary>Primeira linha da moldura de madeira.</summary>
    public const int BorderMinY = SoilMinY - 1;

    /// <summary>Última coluna da moldura de madeira.</summary>
    public const int BorderMaxX = SoilMinX + SoilWidth;

    /// <summary>Última linha da moldura de madeira.</summary>
    public const int BorderMaxY = SoilMinY + SoilHeight;

    /// <summary>Largura total da moldura, incluindo o solo interno.</summary>
    public const int BorderWidth = SoilWidth + 2;

    /// <summary>Altura total da moldura, incluindo o solo interno.</summary>
    public const int BorderHeight = SoilHeight + 2;

    /// <summary>Primeira coluna da faixa externa de dois tiles.</summary>
    public const int OuterStripMinX = BorderMinX - 2;

    /// <summary>Primeira linha da faixa externa de dois tiles.</summary>
    public const int OuterStripMinY = BorderMinY - 2;

    /// <summary>Última coluna da faixa externa de dois tiles.</summary>
    public const int OuterStripMaxX = BorderMaxX + 2;

    /// <summary>Última linha da faixa externa de dois tiles.</summary>
    public const int OuterStripMaxY = BorderMaxY + 2;

    /// <summary>Coluna do ponto de água fixo na parede norte.</summary>
    public const int WaterPointX = 5;

    /// <summary>Linha do ponto de água fixo na parede norte, fora do solo.</summary>
    public const int WaterPointY = -2;

    private static readonly GreenhouseTile[] FruitTreeSlotSource =
    [
        new(1, -3),
        new(3, -3),
        new(5, -3),
        new(7, -3),
        new(9, -3),
        new(1, 12),
        new(3, 12),
        new(5, 12),
        new(7, 12),
        new(9, 12),
        new(-3, 1),
        new(-3, 3),
        new(-3, 5),
        new(-3, 7),
        new(14, 1),
        new(14, 3),
        new(14, 5),
        new(14, 7),
    ];

    private static readonly HashSet<GreenhouseTile> FruitTreeSlotLookup = new(FruitTreeSlotSource);

    /// <summary>
    /// As 18 posições periféricas determinísticas, na ordem topo, base, esquerda e direita.
    /// A coleção é somente leitura e não representa um limite global de árvores.
    /// </summary>
    public static IReadOnlyList<GreenhouseTile> FruitTreeSlots { get; } =
        Array.AsReadOnly(FruitTreeSlotSource);

    /// <summary>Ponto de água fixo exposto na parede norte; a capacidade não é modelada aqui.</summary>
    public static GreenhouseTile WaterPoint { get; } = new(WaterPointX, WaterPointY);

    /// <summary>Indica se a coordenada pertence ao solo cultivável comum 12x10.</summary>
    public static bool IsInteriorSoil(int tileX, int tileY) =>
        tileX >= SoilMinX && tileX < SoilMinX + SoilWidth
        && tileY >= SoilMinY && tileY < SoilMinY + SoilHeight;

    /// <summary>
    /// Indica se a coordenada pertence à moldura de madeira de um tile ao redor do solo,
    /// sem incluir as células internas cultiváveis.
    /// </summary>
    public static bool IsBorder(int tileX, int tileY) =>
        IsWithinBorderFootprint(tileX, tileY) && !IsInteriorSoil(tileX, tileY);

    /// <summary>
    /// Indica se a coordenada pertence à faixa externa de dois tiles ao redor da moldura,
    /// excluindo a própria moldura e o solo interno.
    /// </summary>
    public static bool IsOuterStrip(int tileX, int tileY) =>
        tileX >= OuterStripMinX && tileX <= OuterStripMaxX
        && tileY >= OuterStripMinY && tileY <= OuterStripMaxY
        && !IsWithinBorderFootprint(tileX, tileY);

    /// <summary>
    /// Indica se a coordenada aceita cultivo comum. Somente o centro 12x10 é plantável;
    /// a moldura e a faixa externa não são solo comum.
    /// </summary>
    public static bool IsPlantableSoil(int tileX, int tileY) => IsInteriorSoil(tileX, tileY);

    /// <summary>
    /// Indica se um aspersor pode ocupar a coordenada: solo interno ou moldura de madeira.
    /// A faixa externa é rejeitada.
    /// </summary>
    public static bool CanPlaceSprinkler(int tileX, int tileY) =>
        IsInteriorSoil(tileX, tileY) || IsBorder(tileX, tileY);

    /// <summary>
    /// Indica se a coordenada é uma das 18 posições periféricas de árvore frutífera.
    /// NOT VERIFIED: a Wiki diverge sobre árvores no centro 12x10; este domínio reconhece
    /// apenas os slots periféricos e não implementa árvores no centro.
    /// </summary>
    public static bool IsFruitTreeSlot(int tileX, int tileY) =>
        FruitTreeSlotLookup.Contains(new GreenhouseTile(tileX, tileY));

    /// <summary>Indica se a coordenada é o ponto de água fixo da parede norte.</summary>
    public static bool IsWaterPoint(int tileX, int tileY) =>
        tileX == WaterPointX && tileY == WaterPointY;

    private static bool IsWithinBorderFootprint(int tileX, int tileY) =>
        tileX >= BorderMinX && tileX <= BorderMaxX
        && tileY >= BorderMinY && tileY <= BorderMaxY;
}
