using CCChaos.Engine.Containers;

namespace CCChaos.Game.Containers;

/// <summary>
/// Conteúdo de teste da Fase 28 para o baú em frente à casa. É aplicado somente ao criar
/// um mundo novo; saves restaurados preservam exatamente o que foi salvo.
/// </summary>
internal static class Phase28TestChest
{
    public const string ContainerId = "farmhouse.chest";

    public static IReadOnlyList<(string ItemId, int Quantity)> Contents { get; } =
    [
        ("fertilizerQualityBasic", 15),
        ("fertilizerQualityQuality", 15),
        ("fertilizerQualityDeluxe", 15),
        ("fertilizerSpeedBasic", 15),
        ("fertilizerSpeedQuality", 15),
        ("fertilizerSpeedDeluxe", 15),
        ("fertilizerRetainingBasic", 15),
        ("fertilizerRetainingQuality", 15),
        ("fertilizerRetainingDeluxe", 15),
        ("sprinklerBasic", 3),
        ("sprinklerQuality", 3),
        ("sprinklerIridium", 3),
        ("apricotSapling", 5),
        ("cherrySapling", 5),
        ("bananaSapling", 5),
        ("mangoSapling", 5),
        ("orangeSapling", 5),
        ("peachSapling", 5),
        ("appleSapling", 5),
        ("pomegranateSapling", 5),
        ("apricot", 5),
        ("cherry", 5),
        ("banana", 5),
        ("mango", 5),
        ("orange", 5),
        ("peach", 5),
        ("apple", 5),
        ("pomegranate", 5),
    ];

    public static void Populate(ItemContainer chest)
    {
        ArgumentNullException.ThrowIfNull(chest);
        if (chest.Capacity < Contents.Count)
            throw new InvalidOperationException("O baú da Fase 28 não comporta todos os itens de teste.");
        for (int i = 0; i < Contents.Count; i++)
        {
            (string itemId, int quantity) = Contents[i];
            if (!chest.TrySet(i, new ItemStack(itemId, quantity)))
                throw new InvalidOperationException($"Não foi possível preparar o item de teste '{itemId}' no baú da Fase 28.");
        }
    }
}
