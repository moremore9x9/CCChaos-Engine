using CCChaos.Engine.Containers;
using Xunit;

namespace CCChaos.Engine.Contracts.Tests;

public sealed class ContainerTransactionContractTests
{
    private static readonly IReadOnlyDictionary<string, string> Sealed = new Dictionary<string, string>
    {
        ["seal"] = "blue",
    };

    private static readonly IReadOnlyDictionary<string, string> Open = new Dictionary<string, string>
    {
        ["seal"] = "none",
    };

    private static ItemContainer Crate(int capacity, int maximum = 5) =>
        new(capacity, new FixedContainerPolicy(maximum, acceptedItems: ["token", "crate"]));

    private static ItemContainer TokenCrate(int capacity, int maximum = 5) =>
        new(capacity, new FixedContainerPolicy(maximum, acceptedItems: ["token"]));

    [Fact]
    public void AddSplitsAcrossCompatibleAndEmptySlotsPreservingMetadataAndRevisions()
    {
        ItemContainer crate = TokenCrate(4, maximum: 3);
        var transaction = ContainerTransaction.Begin();

        Assert.True(transaction.Add(crate, new ItemStack("token", 4, Sealed)).Succeeded);
        Assert.True(transaction.Validate().Succeeded);
        Assert.Equal(0, crate.Revision);
        Assert.Null(crate.Slots[0]);

        ContainerCommitResult commit = transaction.Commit();

        Assert.True(commit.Succeeded);
        Assert.Equal(1, commit.ContainersCommitted);
        Assert.Equal(1, crate.Revision);
        Assert.Equal(3, crate.Slots[0]!.Quantity);
        Assert.Equal(1, crate.Slots[1]!.Quantity);
        Assert.Equal("blue", crate.Slots[1]!.Attributes["seal"]);

        var second = ContainerTransaction.Begin();
        Assert.True(second.Add(crate, new ItemStack("token", 5, Open)).Succeeded);
        Assert.True(second.Commit().Succeeded);

        Assert.Equal(2, crate.Revision);
        Assert.Equal(3, crate.Slots[2]!.Quantity);
        Assert.Equal(2, crate.Slots[3]!.Quantity);
        Assert.Equal("none", crate.Slots[3]!.Attributes["seal"]);
        Assert.Equal("blue", crate.Slots[1]!.Attributes["seal"]);
        Assert.Equal(9, crate.Count("token"));
    }

    [Fact]
    public void AddRefusalLeavesContainerAndRevisionUntouched()
    {
        ItemContainer crate = TokenCrate(2, maximum: 3);
        Assert.True(crate.TrySet(0, new ItemStack("token", 2, Sealed)));
        long revision = crate.Revision;

        var transaction = ContainerTransaction.Begin();
        ContainerOperationResult result = transaction.Add(crate, new ItemStack("token", 4, Open));

        Assert.False(result.Succeeded);
        Assert.Equal(ContainerTransactionFailure.InsufficientCapacity, result.Failure);
        Assert.Equal(0, result.Quantity);
        Assert.True(transaction.Validate().Succeeded);
        Assert.True(transaction.Commit().Succeeded);
        Assert.Equal(revision, crate.Revision);
        Assert.Equal(2, crate.Slots[0]!.Quantity);
        Assert.Equal("blue", crate.Slots[0]!.Attributes["seal"]);
        Assert.Null(crate.Slots[1]);

        var rejected = ContainerTransaction.Begin();
        ContainerOperationResult unknown = rejected.Add(crate, new ItemStack("unknown", 1));
        Assert.Equal(ContainerTransactionFailure.RejectedItem, unknown.Failure);
        Assert.True(rejected.Commit().Succeeded);
        Assert.Equal(revision, crate.Revision);
    }

    [Fact]
    public void TransferFullAndPartialMovesQuantitiesAndAttributesAtomically()
    {
        ItemContainer warehouse = Crate(2);
        ItemContainer hall = Crate(2);
        Assert.True(warehouse.TrySet(0, new ItemStack("token", 4, Sealed)));
        Assert.True(hall.TrySet(0, new ItemStack("token", 3, Sealed)));
        long warehouseRevision = warehouse.Revision;
        long hallRevision = hall.Revision;

        var partial = ContainerTransaction.Begin();
        ContainerOperationResult partialResult =
            partial.Transfer(warehouse, 0, hall, 0, requestedQuantity: 4);
        Assert.True(partialResult.Succeeded);
        Assert.Equal(2, partialResult.Quantity);
        Assert.Equal(warehouseRevision, warehouse.Revision);
        Assert.Equal(hallRevision, hall.Revision);

        Assert.True(partial.Commit().Succeeded);
        Assert.Equal(warehouseRevision + 1, warehouse.Revision);
        Assert.Equal(hallRevision + 1, hall.Revision);
        Assert.Equal(2, warehouse.Slots[0]!.Quantity);
        Assert.Equal(5, hall.Slots[0]!.Quantity);
        Assert.Equal("blue", warehouse.Slots[0]!.Attributes["seal"]);
        Assert.Equal("blue", hall.Slots[0]!.Attributes["seal"]);

        var full = ContainerTransaction.Begin();
        var empty = Crate(1);
        ContainerOperationResult moved = full.Transfer(warehouse, 0, empty, 0, requestedQuantity: 2);
        Assert.True(moved.Succeeded);
        Assert.Equal(2, moved.Quantity);
        Assert.True(full.Commit().Succeeded);
        Assert.Null(warehouse.Slots[0]);
        Assert.Equal(2, empty.Slots[0]!.Quantity);
        Assert.Equal("blue", empty.Slots[0]!.Attributes["seal"]);
    }

    [Fact]
    public void TransferRefusesIncompatibleMetadataAndInsufficientCapacityWithoutChanges()
    {
        ItemContainer source = Crate(2);
        ItemContainer destination = Crate(2);
        Assert.True(source.TrySet(0, new ItemStack("token", 2, Sealed)));
        Assert.True(destination.TrySet(0, new ItemStack("token", 1, Open)));
        long sourceRevision = source.Revision;
        long destinationRevision = destination.Revision;

        var metadata = ContainerTransaction.Begin();
        ContainerOperationResult mismatch = metadata.Transfer(source, 0, destination, 0, 2);
        Assert.Equal(ContainerTransactionFailure.IncompatibleStack, mismatch.Failure);
        Assert.False(mismatch.Succeeded);
        Assert.Equal(ContainerTransactionFailure.None, metadata.Commit().Failure);
        Assert.Equal(sourceRevision, source.Revision);
        Assert.Equal(destinationRevision, destination.Revision);
        Assert.Equal(2, source.Count("token"));
        Assert.Equal(1, destination.Count("token"));

        var capacity = ContainerTransaction.Begin();
        Assert.True(destination.TrySet(1, new ItemStack("token", 5, Sealed)));
        long fullRevision = destination.Revision;
        ContainerOperationResult full = capacity.Transfer(source, 0, destination, 1, 1);
        Assert.Equal(ContainerTransactionFailure.InsufficientCapacity, full.Failure);
        Assert.True(capacity.Commit().Succeeded);
        Assert.Equal(sourceRevision, source.Revision);
        Assert.Equal(fullRevision, destination.Revision);
        Assert.Equal(5, destination.Slots[1]!.Quantity);
    }

    [Fact]
    public void InvalidAndMissingOperationsAreRefusedWithoutChangingState()
    {
        ItemContainer crate = Crate(1);
        Assert.True(crate.TrySet(0, new ItemStack("token", 2)));
        long revision = crate.Revision;

        var transaction = ContainerTransaction.Begin();
        Assert.Equal(ContainerTransactionFailure.InvalidSlot,
            transaction.Transfer(crate, -1, crate, 0, 1).Failure);
        Assert.Equal(ContainerTransactionFailure.InvalidSlot,
            transaction.Transfer(crate, 0, crate, 0, 1).Failure);
        Assert.Equal(ContainerTransactionFailure.InvalidQuantity,
            transaction.Remove(crate, 0, 0, out _).Failure);
        Assert.Equal(ContainerTransactionFailure.InsufficientQuantity,
            transaction.Remove(crate, 0, 3, out ItemStack? missing).Failure);
        Assert.Null(missing);
        Assert.Equal(ContainerTransactionFailure.InvalidQuantity,
            transaction.Transfer(crate, 0, crate, 0, 0).Failure);
        Assert.Equal(ContainerTransactionFailure.MissingStack,
            transaction.Transfer(Crate(1), 0, Crate(1), 0, 1).Failure);
        Assert.True(transaction.Validate().Succeeded);
        Assert.True(transaction.Commit().Succeeded);
        Assert.Equal(revision, crate.Revision);
        Assert.Equal(2, crate.Slots[0]!.Quantity);
    }

    [Fact]
    public void RemoveExactQuantityPreservesAttributesAndCanClearSlot()
    {
        ItemContainer crate = Crate(2);
        Assert.True(crate.TrySet(0, new ItemStack("token", 3, Sealed)));

        var partial = ContainerTransaction.Begin();
        ContainerOperationResult removed = partial.Remove(crate, 0, 2, out ItemStack? stack);
        Assert.True(removed.Succeeded);
        Assert.Equal(2, removed.Quantity);
        Assert.NotNull(stack);
        Assert.Equal(2, stack!.Quantity);
        Assert.Equal("blue", stack.Attributes["seal"]);
        Assert.True(partial.Commit().Succeeded);
        Assert.Equal(1, crate.Slots[0]!.Quantity);

        var remainder = ContainerTransaction.Begin();
        Assert.True(remainder.Remove(crate, 0, 1, out ItemStack? last).Succeeded);
        Assert.Equal("blue", last!.Attributes["seal"]);
        Assert.True(remainder.Commit().Succeeded);
        Assert.Null(crate.Slots[0]);
    }

    [Fact]
    public void SameContainerTransferAndMultiOperationSwapAreAtomic()
    {
        ItemContainer crate = Crate(3);
        Assert.True(crate.TrySet(0, new ItemStack("token", 2, Sealed)));
        Assert.True(crate.TrySet(2, new ItemStack("token", 1, Sealed)));
        var internalMove = ContainerTransaction.Begin();
        ContainerOperationResult moved = internalMove.Transfer(crate, 0, crate, 2, 1);
        Assert.True(moved.Succeeded);
        Assert.Equal(1, moved.Quantity);
        Assert.True(internalMove.Commit().Succeeded);
        Assert.Equal(1, crate.Slots[0]!.Quantity);
        Assert.Equal(2, crate.Slots[2]!.Quantity);

        var held = Crate(1);
        Assert.True(held.TrySet(0, new ItemStack("token", 2, Sealed)));
        Assert.True(crate.TrySet(1, new ItemStack("crate", 2, Open)));
        long crateRevision = crate.Revision;
        long heldRevision = held.Revision;
        var swap = ContainerTransaction.Begin();
        Assert.True(swap.Remove(crate, 1, 2, out ItemStack? target).Succeeded);
        Assert.True(swap.Transfer(held, 0, crate, 1, 2).Succeeded);
        Assert.True(swap.Add(held, target!).Succeeded);
        Assert.True(swap.Commit().Succeeded);
        Assert.Equal(crateRevision + 1, crate.Revision);
        Assert.Equal(heldRevision + 1, held.Revision);
        Assert.Equal("token", crate.Slots[1]!.ItemId);
        Assert.Equal("blue", crate.Slots[1]!.Attributes["seal"]);
        Assert.Equal("crate", held.Slots[0]!.ItemId);
        Assert.Equal("none", held.Slots[0]!.Attributes["seal"]);
        Assert.Equal(2, held.Slots[0]!.Quantity);
    }

    [Fact]
    public void ValidateAndCommitRefuseStalePlanWithoutMutatingAnyContainer()
    {
        ItemContainer source = Crate(2);
        ItemContainer destination = Crate(2);
        Assert.True(source.TrySet(0, new ItemStack("token", 2, Sealed)));
        var transaction = ContainerTransaction.Begin();
        Assert.True(transaction.Transfer(source, 0, destination, 0, 2).Succeeded);
        Assert.True(transaction.Validate().Succeeded);

        Assert.True(source.TrySet(1, new ItemStack("token", 1)));
        long sourceRevision = source.Revision;
        long destinationRevision = destination.Revision;
        ContainerCommitResult commit = transaction.Commit();

        Assert.False(commit.Succeeded);
        Assert.Equal(ContainerTransactionFailure.StaleState, commit.Failure);
        Assert.Equal(0, commit.ContainersCommitted);
        Assert.Equal(sourceRevision, source.Revision);
        Assert.Equal(destinationRevision, destination.Revision);
        Assert.Equal(2, source.Slots[0]!.Quantity);
        Assert.Equal(1, source.Slots[1]!.Quantity);
        Assert.Null(destination.Slots[0]);
    }

    [Fact]
    public void DuplicateCommitDoesNotReapplyOrDuplicateItems()
    {
        ItemContainer source = Crate(1);
        ItemContainer destination = Crate(1);
        Assert.True(source.TrySet(0, new ItemStack("token", 2, Sealed)));
        var transaction = ContainerTransaction.Begin();
        Assert.True(transaction.Transfer(source, 0, destination, 0, 2).Succeeded);

        Assert.True(transaction.Commit().Succeeded);
        long sourceRevision = source.Revision;
        long destinationRevision = destination.Revision;
        ContainerCommitResult second = transaction.Commit();

        Assert.False(second.Succeeded);
        Assert.Equal(ContainerTransactionFailure.StaleState, second.Failure);
        Assert.Equal(sourceRevision, source.Revision);
        Assert.Equal(destinationRevision, destination.Revision);
        Assert.Equal(0, source.Count("token"));
        Assert.Equal(2, destination.Count("token"));
    }
}
