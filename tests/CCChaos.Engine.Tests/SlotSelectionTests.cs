using CCChaos.Engine.UI;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class SlotSelectionTests
{
    [Fact]
    public void SelectionIsAReferenceTypeToAvoidMutableStructHolders()
    {
        Assert.False(typeof(SlotSelection).IsValueType);
    }

    [Fact]
    public void EmptySelectionHasNoIndexAndRejectsEveryRequest()
    {
        var selection = new SlotSelection(0);

        Assert.Equal(0, selection.Count);
        Assert.Equal(-1, selection.Index);
        Assert.False(selection.HasSelection);
        Assert.False(selection.Select(-1));
        Assert.False(selection.Select(0));
        Assert.False(selection.Move(1, SlotSelectionPolicy.Wrap));
        Assert.False(selection.Move(-1, SlotSelectionPolicy.Clamp));
        Assert.Equal(-1, selection.Index);
    }

    [Fact]
    public void SingleSlotCannotMoveButRemainsSelected()
    {
        var selection = new SlotSelection(1);

        Assert.Equal(0, selection.Index);
        Assert.True(selection.HasSelection);
        Assert.False(selection.Select(0));
        Assert.False(selection.Move(1, SlotSelectionPolicy.Wrap));
        Assert.False(selection.Move(-1, SlotSelectionPolicy.Clamp));
        Assert.Equal(0, selection.Index);
    }

    [Fact]
    public void DirectSelectValidatesRangeAndPreservesThePreviousIndexOnFailure()
    {
        var selection = new SlotSelection(3);

        Assert.True(selection.Select(2));
        Assert.Equal(2, selection.Index);
        Assert.False(selection.Select(-1));
        Assert.False(selection.Select(3));
        Assert.False(selection.Select(2));
        Assert.Equal(2, selection.Index);
    }

    [Fact]
    public void ClampStopsAtBothEnds()
    {
        var selection = new SlotSelection(3);

        Assert.False(selection.Move(-1, SlotSelectionPolicy.Clamp));
        Assert.Equal(0, selection.Index);
        Assert.True(selection.Move(2, SlotSelectionPolicy.Clamp));
        Assert.Equal(2, selection.Index);
        Assert.False(selection.Move(1, SlotSelectionPolicy.Clamp));
        Assert.Equal(2, selection.Index);
        Assert.True(selection.Move(-1, SlotSelectionPolicy.Clamp));
        Assert.Equal(1, selection.Index);
    }

    [Fact]
    public void WrapCyclesInBothDirections()
    {
        var selection = new SlotSelection(3);

        Assert.True(selection.Move(-1, SlotSelectionPolicy.Wrap));
        Assert.Equal(2, selection.Index);
        Assert.True(selection.Move(1, SlotSelectionPolicy.Wrap));
        Assert.Equal(0, selection.Index);
        Assert.True(selection.Move(5, SlotSelectionPolicy.Wrap));
        Assert.Equal(2, selection.Index);
        Assert.True(selection.Move(-7, SlotSelectionPolicy.Wrap));
        Assert.Equal(1, selection.Index);
    }

    [Fact]
    public void LargeDeltasUseWideArithmeticAndDoNotOverflow()
    {
        var selection = new SlotSelection(5);

        Assert.True(selection.Move(int.MaxValue, SlotSelectionPolicy.Wrap));
        Assert.Equal(2, selection.Index);
        Assert.True(selection.Move(int.MinValue, SlotSelectionPolicy.Clamp));
        Assert.Equal(0, selection.Index);
    }

    [Fact]
    public void RejectsNegativeCountAndUnknownPolicies()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SlotSelection(-1));
        var selection = new SlotSelection(2);

        Assert.Throws<ArgumentOutOfRangeException>(() => selection.Move(1, (SlotSelectionPolicy)99));
        Assert.Equal(0, selection.Index);
    }
}
