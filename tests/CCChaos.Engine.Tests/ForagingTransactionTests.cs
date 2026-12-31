using CCChaos.Game.Farming;
using CCChaos.Game.Foraging;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Casos diretos da transação interna de forragem (F32-007): argumentos inválidos, lote
/// atômico com falha parcial e consumo que atravessa mais de uma pilha.
/// </summary>
public sealed class ForagingTransactionTests
{
    private static readonly ItemCatalog Items = ForagingTestData.Items;

    [Fact]
    public void TryGrantRejectsInvalidArgumentsAndEmptyBatchIsANoOp()
    {
        Inventory inventory = ForagingTestData.NewInventory();
        long revision = inventory.Revision;

        Assert.True(ForagingTransaction.TryGrant(inventory, Items, []));
        Assert.Equal(revision, inventory.Revision);

        Assert.Throws<ArgumentNullException>(() => ForagingTransaction.TryGrant(null!, Items, []));
        Assert.Throws<ArgumentNullException>(() => ForagingTransaction.TryGrant(inventory, null!, []));
        Assert.Throws<ArgumentNullException>(() => ForagingTransaction.TryGrant(inventory, Items, null!));
    }

    [Fact]
    public void TryGrantFailureAfterAValidRewardLeavesInventoryAndRevisionUntouched()
    {
        Inventory inventory = ForagingTestData.NewInventory();
        long revision = inventory.Revision;
        int stoneBefore = inventory.Count("stone");

        bool invalidReward = ForagingTransaction.TryGrant(inventory, Items,
            [new ForageReward("stone", 1), new ForageReward("stone", 0)]);
        bool unknownItem = ForagingTransaction.TryGrant(inventory, Items,
            [new ForageReward("stone", 1), new ForageReward("missingForagingItem", 1)]);

        Assert.False(invalidReward);
        Assert.False(unknownItem);
        Assert.Equal(revision, inventory.Revision);
        Assert.Equal(stoneBefore, inventory.Count("stone"));
    }

    [Fact]
    public void TryConsumeAcrossMultipleStacksIsAtomicAndValidatesInputs()
    {
        Inventory inventory = ForagingTestData.NewInventory();
        int maxStack = Items.Get("treeMoss").MaxStack;
        Assert.True(maxStack >= 2);
        Assert.Equal(maxStack, inventory.Add("treeMoss", maxStack, Items));
        Assert.Equal(2, inventory.Add("treeMoss", 2, Items));
        Assert.Equal(maxStack + 2, inventory.Count("treeMoss"));

        Assert.False(ForagingTransaction.TryConsume(inventory, Items, "treeMoss", maxStack + 3));
        Assert.Equal(maxStack + 2, inventory.Count("treeMoss"));

        Assert.True(ForagingTransaction.TryConsume(inventory, Items, "treeMoss", maxStack + 1));
        Assert.Equal(1, inventory.Count("treeMoss"));

        Assert.Throws<ArgumentNullException>(() => ForagingTransaction.TryConsume(null!, Items, "treeMoss", 1));
        Assert.Throws<ArgumentNullException>(() => ForagingTransaction.TryConsume(inventory, null!, "treeMoss", 1));
        Assert.Throws<ArgumentException>(() => ForagingTransaction.TryConsume(inventory, Items, " ", 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => ForagingTransaction.TryConsume(inventory, Items, "treeMoss", 0));
    }
}
