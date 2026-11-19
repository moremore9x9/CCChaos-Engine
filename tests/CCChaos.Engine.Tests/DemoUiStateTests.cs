using System.Globalization;
using CCChaos.Game;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class DemoUiStateTests
{
    private static DemoUiState NewState() => new(new Point(480, 270));

    [Fact]
    public void HotbarUsesTwelvePresentationEntriesWithPreformattedQuantities()
    {
        DemoUiState state = NewState();
        ItemCatalog items = FarmingTestData.Items();
        Inventory inventory = Inventory.CreateStarting(items);
        state.RefreshInventory(inventory, items);

        Assert.Equal(12, state.HotbarEntries.Count);
        Assert.Equal(FarmingItemIds.Hoe, state.HotbarEntries[0].ItemId);
        Assert.Equal(FarmingItemIds.WateringCan, state.HotbarEntries[1].ItemId);
        Assert.Equal(FarmingItemIds.CropASeed, state.HotbarEntries[2].ItemId);
        Assert.Equal(FarmingItemIds.CropBSeed, state.HotbarEntries[3].ItemId);
        Assert.All(state.HotbarEntries.Skip(4), entry => Assert.True(entry.IsEmpty));

        foreach (DemoHotbarEntry entry in state.HotbarEntries.Where(entry => !entry.IsEmpty))
        {
            Assert.False(string.IsNullOrWhiteSpace(entry.DisplayName));
            Assert.InRange(entry.Label.Length, 1, 4);
            Assert.False(string.IsNullOrWhiteSpace(entry.Quantity));
            Assert.True(int.TryParse(entry.Quantity, NumberStyles.None, CultureInfo.InvariantCulture, out int quantity));
            Assert.InRange(quantity, 1, 999);
            Assert.NotNull(entry.AtlasFrame);
        }
    }

    [Fact]
    public void RefreshInventoryReusesEntriesUntilTheInventoryRevisionChanges()
    {
        DemoUiState state = NewState();
        ItemCatalog items = FarmingTestData.Items();
        Inventory inventory = Inventory.CreateStarting(items);

        state.RefreshInventory(inventory, items);
        Assert.Equal("6", state.HotbarEntries[2].Quantity);

        Assert.True(inventory.Remove(FarmingItemIds.CropASeed, 1, items));
        state.RefreshInventory(inventory, items);
        Assert.Equal("5", state.HotbarEntries[2].Quantity);
    }

    [Fact]
    public void HotbarLayoutMatchesTheRealHudAndDoesNotOverlapOtherElements()
    {
        DemoUiState state = NewState();

        Assert.Equal(12, state.HotbarLayout.Count);
        Assert.Equal(12, state.HotbarLayout.Columns);
        Assert.Equal(new Point(22, 22), state.HotbarLayout.SlotSize);
        Assert.Equal(2, state.HotbarLayout.Gap);
        Assert.Equal(new Rectangle(97, 240, 286, 22), state.HotbarLayout.Bounds);
        Assert.Equal(new Rectangle(93, 236, 294, 30), state.HotbarBounds);
        Assert.False(state.HotbarBounds.Intersects(state.HintStripBounds));
        Assert.False(state.HotbarBounds.Intersects(state.HudLayout.GetHeaderBounds(diagnosticsVisible: true)));
        Assert.Equal(266, state.HotbarBounds.Bottom);
    }

    [Fact]
    public void HotbarSelectionWrapsInBothDirections()
    {
        DemoUiState state = NewState();

        Assert.Equal(0, state.HotbarSelection.Index);
        Assert.True(state.MoveHotbar(-1));
        Assert.Equal(11, state.HotbarSelection.Index);
        Assert.True(state.MoveHotbar(1));
        Assert.Equal(0, state.HotbarSelection.Index);
        Assert.True(state.MoveHotbar(1));
        Assert.Equal(1, state.HotbarSelection.Index);
    }

    [Fact]
    public void NumberKeysSelectHotbarSlotsDirectly()
    {
        DemoUiState state = NewState();

        Assert.True(state.SelectHotbar(9));
        Assert.Equal(9, state.HotbarSelection.Index);
        Assert.False(state.SelectHotbar(-1));
        Assert.False(state.SelectHotbar(state.HotbarLayout.Count));
        Assert.Equal(9, state.HotbarSelection.Index);
        Assert.True(state.SelectHotbar(0));
        Assert.Equal(0, state.HotbarSelection.Index);
    }

    [Fact]
    public void ClickConsumesTheWholeBarButSelectsOnlyASlot()
    {
        DemoUiState state = NewState();

        Assert.True(state.TrySelectHotbar(new Point(220, 245)));
        Assert.Equal(5, state.HotbarSelection.Index);

        Assert.True(state.TrySelectHotbar(new Point(120, 245)));
        Assert.Equal(5, state.HotbarSelection.Index);

        Assert.True(state.TrySelectHotbar(new Point(94, 237)));
        Assert.Equal(5, state.HotbarSelection.Index);

        Assert.False(state.TrySelectHotbar(new Point(92, 245)));
        Assert.Equal(5, state.HotbarSelection.Index);
    }

    [Fact]
    public void HoverTracksOnlySlotsAndClearsOutsideThem()
    {
        DemoUiState state = NewState();

        state.UpdateHotbarHover(new Point(100, 245));
        Assert.Equal(0, state.HoveredHotbarIndex);

        state.UpdateHotbarHover(new Point(370, 245));
        Assert.Equal(11, state.HoveredHotbarIndex);

        state.UpdateHotbarHover(new Point(120, 245));
        Assert.Equal(-1, state.HoveredHotbarIndex);

        state.UpdateHotbarHover(new Point(94, 237));
        Assert.Equal(-1, state.HoveredHotbarIndex);

        state.UpdateHotbarHover(null);
        Assert.Equal(-1, state.HoveredHotbarIndex);
    }

    [Fact]
    public void HoverAndAreaChangesDoNotResetSelection()
    {
        DemoUiState state = NewState();

        Assert.True(state.TrySelectHotbar(new Point(220, 245)));
        state.UpdateHotbarHover(new Point(100, 245));

        Assert.Equal(5, state.HotbarSelection.Index);
    }

    [Fact]
    public void ResetHotbarReturnsToTheFirstSlotAndClearsHover()
    {
        DemoUiState state = NewState();
        Assert.True(state.TrySelectHotbar(new Point(220, 245)));
        state.UpdateHotbarHover(new Point(100, 245));

        state.ResetHotbar();

        Assert.Equal(0, state.HotbarSelection.Index);
        Assert.Equal(-1, state.HoveredHotbarIndex);
    }

    [Fact]
    public void MenuLayoutMatchesTheRealPanelAndStaysAboveTheHotbar()
    {
        DemoUiState state = NewState();

        Assert.Equal(12, state.MenuLayout.Count);
        Assert.Equal(4, state.MenuLayout.Columns);
        Assert.Equal(new Point(32, 32), state.MenuLayout.SlotSize);
        Assert.Equal(4, state.MenuLayout.Gap);
        Assert.Equal(new Rectangle(170, 83, 140, 104), state.MenuLayout.Bounds);
        Assert.Equal(new Rectangle(162, 75, 156, 120), state.MenuBounds);
        Assert.Equal(new Rectangle(0, 0, 480, 270), state.InternalBounds);
        Assert.False(state.MenuBounds.Intersects(state.HotbarBounds));
    }

    [Fact]
    public void MenuOpensAtTheFirstSlotAndClosePreservesTheHotbarSelection()
    {
        DemoUiState state = NewState();
        Assert.True(state.TrySelectHotbar(new Point(220, 245)));
        Assert.Equal(5, state.HotbarSelection.Index);

        Assert.True(state.OpenMenu());
        Assert.True(state.IsMenuOpen);
        Assert.Equal(0, state.MenuSelection.Index);

        Assert.True(state.TrySelectMenu(new Point(220, 135)));
        Assert.Equal(5, state.MenuSelection.Index);
        Assert.True(state.CloseMenu());
        Assert.False(state.IsMenuOpen);
        Assert.Equal(5, state.HotbarSelection.Index);

        Assert.True(state.OpenMenu());
        Assert.Equal(0, state.MenuSelection.Index);
    }

    [Fact]
    public void MenuClickConsumesThePanelButSelectsOnlyASlot()
    {
        DemoUiState state = NewState();
        Assert.True(state.OpenMenu());

        Assert.True(state.TrySelectMenu(new Point(220, 135)));
        Assert.Equal(5, state.MenuSelection.Index);

        Assert.True(state.TrySelectMenu(new Point(203, 135)));
        Assert.Equal(5, state.MenuSelection.Index);

        Assert.True(state.TrySelectMenu(new Point(163, 76)));
        Assert.Equal(5, state.MenuSelection.Index);

        Assert.False(state.TrySelectMenu(new Point(161, 75)));
        Assert.Equal(5, state.MenuSelection.Index);

        Assert.True(state.CloseMenu());
        Assert.False(state.TrySelectMenu(new Point(220, 135)));
    }

    [Fact]
    public void MenuNavigationClampsWithoutCrossingRows()
    {
        DemoUiState state = NewState();
        Assert.True(state.OpenMenu());

        Assert.False(state.MoveMenu(0, -1));
        Assert.False(state.MoveMenu(-1, 0));

        Assert.True(state.MoveMenu(1, 0));
        Assert.True(state.MoveMenu(1, 0));
        Assert.True(state.MoveMenu(1, 0));
        Assert.Equal(3, state.MenuSelection.Index);
        Assert.False(state.MoveMenu(1, 0));

        Assert.True(state.MoveMenu(0, 1));
        Assert.Equal(7, state.MenuSelection.Index);
        Assert.False(state.MoveMenu(1, 0));

        Assert.True(state.MoveMenu(0, 1));
        Assert.Equal(11, state.MenuSelection.Index);
        Assert.False(state.MoveMenu(0, 1));

        Assert.True(state.MoveMenu(-1, 0));
        Assert.Equal(10, state.MenuSelection.Index);
        Assert.True(state.MoveMenu(0, -1));
        Assert.Equal(6, state.MenuSelection.Index);
        Assert.True(state.MoveMenu(0, -1));
        Assert.Equal(2, state.MenuSelection.Index);
    }

    [Fact]
    public void MenuNavigationDoesNothingWhileClosed()
    {
        DemoUiState state = NewState();

        Assert.False(state.MoveMenu(1, 0));
        Assert.Equal(0, state.MenuSelection.Index);
    }

    [Fact]
    public void HoverUsesTheMenuWhenOpenAndTheHotbarWhenClosed()
    {
        DemoUiState state = NewState();
        state.UpdateHover(new Point(100, 245));
        Assert.Equal(0, state.HoveredHotbarIndex);
        Assert.Equal(-1, state.HoveredMenuIndex);
        Assert.Equal(0, state.TooltipIndex);
        Assert.Equal(new Point(100, 245), state.PointerPosition);

        Assert.True(state.OpenMenu());
        state.UpdateHover(new Point(220, 135));
        Assert.Equal(-1, state.HoveredHotbarIndex);
        Assert.Equal(5, state.HoveredMenuIndex);
        Assert.Equal(5, state.TooltipIndex);

        state.UpdateHover(new Point(203, 135));
        Assert.Equal(-1, state.HoveredMenuIndex);
        Assert.Equal(-1, state.TooltipIndex);

        state.UpdateHover(null);
        Assert.Null(state.PointerPosition);
        Assert.Equal(-1, state.TooltipIndex);

        Assert.True(state.CloseMenu());
        state.UpdateHover(new Point(370, 245));
        Assert.Equal(11, state.HoveredHotbarIndex);
        Assert.Equal(-1, state.HoveredMenuIndex);
        Assert.Equal(11, state.TooltipIndex);
    }

    [Fact]
    public void MenuOpenDisablesHotbarClicks()
    {
        DemoUiState state = NewState();
        Assert.True(state.OpenMenu());

        Assert.False(state.TrySelectHotbar(new Point(220, 245)));
        Assert.Equal(0, state.HotbarSelection.Index);
    }

    [Fact]
    public void SleepPromptIsExclusiveWithMenuAndBlocksHotbarAndTooltips()
    {
        DemoUiState state = NewState();
        Assert.True(state.TrySelectHotbar(new Point(220, 245)));
        Assert.Equal(5, state.HotbarSelection.Index);

        Assert.True(state.OpenSleepPrompt());
        Assert.True(state.IsSleepPromptOpen);
        Assert.False(state.OpenMenu());
        Assert.False(state.OpenSleepPrompt());
        Assert.False(state.TrySelectHotbar(new Point(220, 245)));
        Assert.False(state.TrySelectMenu(new Point(220, 135)));
        Assert.Equal(5, state.HotbarSelection.Index);

        state.UpdateHover(new Point(220, 135));
        Assert.Equal(-1, state.HoveredHotbarIndex);
        Assert.Equal(-1, state.HoveredMenuIndex);
        Assert.Equal(-1, state.TooltipIndex);
        Assert.Equal(new Point(220, 135), state.PointerPosition);

        Assert.True(state.CloseSleepPrompt());
        Assert.False(state.IsSleepPromptOpen);
        Assert.True(state.OpenMenu());
    }

    [Fact]
    public void SleepPromptBoundsSitInsideTheInternalResolutionWithoutCoveringHudBars()
    {
        DemoUiState state = NewState();

        Assert.Equal(new Rectangle(100, 106, 280, 58), state.SleepPromptBounds);
        Assert.True(state.InternalBounds.Contains(state.SleepPromptBounds));
        Assert.False(state.SleepPromptBounds.Intersects(state.HintStripBounds));
        Assert.False(state.SleepPromptBounds.Intersects(state.HotbarBounds));
        // O overlay de diagnósticos é opcional e pode se sobrepor ao modal; o cabeçalho compacto não.
        Assert.False(state.SleepPromptBounds.Intersects(state.HudLayout.GetHeaderBounds(diagnosticsVisible: false)));
    }
}
