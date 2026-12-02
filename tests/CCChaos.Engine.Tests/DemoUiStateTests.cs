using System.Globalization;
using CCChaos.Engine.Rendering;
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
        Assert.Equal(FarmingItemIds.Axe, state.HotbarEntries[2].ItemId);
        Assert.Equal(FarmingItemIds.Pickaxe, state.HotbarEntries[3].ItemId);
        Assert.Equal(FarmingItemIds.CropASeed, state.HotbarEntries[4].ItemId);
        Assert.Equal(FarmingItemIds.CropBSeed, state.HotbarEntries[5].ItemId);
        Assert.Equal(FarmingItemIds.StarterSword, state.HotbarEntries[6].ItemId);
        Assert.All(state.HotbarEntries.Skip(7), entry => Assert.True(entry.IsEmpty));

        foreach (DemoHotbarEntry entry in state.HotbarEntries.Where(entry => !entry.IsEmpty))
        {
            Assert.False(string.IsNullOrWhiteSpace(entry.DisplayName));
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
        Assert.Equal("6", state.HotbarEntries[4].Quantity);

        Assert.True(inventory.Remove(FarmingItemIds.CropASeed, 1, items));
        state.RefreshInventory(inventory, items);
        Assert.Equal("5", state.HotbarEntries[4].Quantity);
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
        Assert.Equal(new Rectangle(170, 72, 140, 104), state.MenuLayout.Bounds);
        Assert.Equal(new Rectangle(162, 64, 156, 168), state.MenuBounds);
        Assert.Equal(new Rectangle(0, 0, 480, 270), state.LogicalBounds);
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
        // Fora de um slot, o item selecionado continua identificado no tooltip.
        Assert.Equal(0, state.TooltipIndex);
        Assert.Equal(Center(state.MenuLayout.GetBounds(0)), state.TooltipAnchor);

        state.UpdateHover(null);
        Assert.Null(state.PointerPosition);
        Assert.Equal(0, state.TooltipIndex);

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
        Assert.True(state.LogicalBounds.Contains(state.SleepPromptBounds));
        Assert.False(state.SleepPromptBounds.Intersects(state.HintStripBounds));
        Assert.False(state.SleepPromptBounds.Intersects(state.HotbarBounds));
        // O overlay de diagnósticos é opcional e pode se sobrepor ao modal; o cabeçalho compacto não.
        Assert.False(state.SleepPromptBounds.Intersects(state.HudLayout.GetHeaderBounds(diagnosticsVisible: false)));
    }

    public static IEnumerable<object[]> UiScales()
    {
        for (int percent = 75; percent <= 150; percent += 5)
        {
            yield return [percent];
        }
    }

    private static Point Center(Rectangle bounds) =>
        new(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);

    private static DemoHudLayout LayoutFor(int percent, params string[] lines)
    {
        Point logicalSize = UiScaleTransform.FromPercent(percent).GetLogicalSize(new Point(480, 270));
        return DemoHudLayout.Create(logicalSize,
            lines.Length == 0 ? new[] { "WASD: mover", "E: menu", "F12: diagnósticos" } : lines, 12, 7);
    }

    [Theory]
    [MemberData(nameof(UiScales))]
    public void EveryUiScaleKeepsHotbarMenuAndScaleControlsInsideTheViewport(int percent)
    {
        var state = new DemoUiState(new Point(480, 270), percent);
        Point logicalSize = UiScaleTransform.FromPercent(percent).GetLogicalSize(new Point(480, 270));

        Assert.Equal(percent, state.UiScalePercent);
        Assert.Equal(logicalSize, state.LogicalSize);
        Assert.Equal(12, state.HotbarLayout.Count);
        Assert.True(state.LogicalBounds.Contains(state.HotbarBounds));
        Assert.True(state.OpenMenu());
        Assert.True(state.LogicalBounds.Contains(state.MenuBounds));
        Assert.True(state.MenuBounds.Bottom <= state.HotbarBounds.Top);
        Assert.True(state.MenuBounds.Contains(state.MenuLayout.Bounds));
        Assert.True(state.MenuBounds.Contains(state.MenuScaleBounds));
        Assert.True(state.MenuBounds.Contains(state.MenuScaleMinusBounds));
        Assert.True(state.MenuBounds.Contains(state.MenuScaleValueBounds));
        Assert.True(state.MenuBounds.Contains(state.MenuScalePlusBounds));
        Assert.True(state.MenuBounds.Contains(state.MenuToggleBounds));
        Assert.True(state.LogicalBounds.Contains(state.MenuToggleBounds));
        Assert.True(state.LogicalBounds.Contains(state.SleepPromptBounds));
    }

    [Fact]
    public void MenuCompactsAtHighScaleInsteadOfCoveringTheHotbar()
    {
        var normal = new DemoUiState(new Point(480, 270), 100);
        var compact = new DemoUiState(new Point(480, 270), 150);

        Assert.Equal(new Point(32, 32), normal.MenuLayout.SlotSize);
        Assert.True(compact.MenuLayout.SlotSize.X < normal.MenuLayout.SlotSize.X);
        Assert.True(compact.MenuBounds.Bottom <= compact.HotbarBounds.Top);
        Assert.True(normal.MenuBounds.Bottom <= normal.HotbarBounds.Top);
    }

    [Fact]
    public void ApplyLayoutPreservesSelectionsInventoryAndOpenMenu()
    {
        var state = new DemoUiState(new Point(480, 270));
        ItemCatalog items = FarmingTestData.Items();
        Inventory inventory = Inventory.CreateStarting(items);
        state.RefreshInventory(inventory, items);
        Assert.True(state.TrySelectHotbar(new Point(220, 245)));
        Assert.True(state.OpenMenu());
        Assert.True(state.TrySelectMenu(new Point(220, 135)));

        state.ApplyLayout(LayoutFor(150), 150);

        Assert.Equal(150, state.UiScalePercent);
        Assert.Equal("150%", state.UiScaleText);
        Assert.Equal(new Point(320, 180), state.LogicalSize);
        Assert.Equal(5, state.HotbarSelection.Index);
        Assert.Equal(5, state.MenuSelection.Index);
        Assert.True(state.IsMenuOpen);
        Assert.Null(state.PointerPosition);
        Assert.Equal(-1, state.HoveredHotbarIndex);
        Assert.Equal(-1, state.HoveredMenuIndex);
        Assert.Equal(12, state.MenuLayout.Count);
        Assert.True(state.MenuBounds.Bottom <= state.HotbarBounds.Top);
    }

    [Fact]
    public void MenuScaleControlStopsAtTheDocumentedBoundsAndConsumesClicks()
    {
        var low = new DemoUiState(new Point(480, 270), 75);
        Assert.True(low.OpenMenu());
        Assert.False(low.CanDecreaseUiScale);
        Assert.True(low.CanIncreaseUiScale);
        Assert.True(low.TryGetMenuScaleAction(Center(low.MenuScaleMinusBounds), out int lowMinus));
        Assert.Equal(0, lowMinus);
        Assert.True(low.TryGetMenuScaleAction(Center(low.MenuScalePlusBounds), out int lowPlus));
        Assert.Equal(DemoUiScale.Step, lowPlus);
        Assert.True(low.TryGetMenuScaleAction(Center(low.MenuScaleValueBounds), out int lowValue));
        Assert.Equal(0, lowValue);

        var high = new DemoUiState(new Point(480, 270), 150);
        Assert.True(high.OpenMenu());
        Assert.True(high.CanDecreaseUiScale);
        Assert.False(high.CanIncreaseUiScale);
        Assert.True(high.TryGetMenuScaleAction(Center(high.MenuScaleMinusBounds), out int highMinus));
        Assert.Equal(-DemoUiScale.Step, highMinus);
        Assert.True(high.TryGetMenuScaleAction(Center(high.MenuScalePlusBounds), out int highPlus));
        Assert.Equal(0, highPlus);
    }

    [Fact]
    public void MenuScaleHitboxesUseHalfOpenEdgesAndStayInsideTheFooter()
    {
        var state = new DemoUiState(new Point(480, 270), 150);
        Assert.True(state.OpenMenu());
        Rectangle minus = state.MenuScaleMinusBounds;

        Assert.True(state.TryGetMenuScaleAction(new Point(minus.Left, minus.Top), out int inside));
        Assert.Equal(-DemoUiScale.Step, inside);
        Assert.True(state.TryGetMenuScaleAction(new Point(minus.Right, minus.Top), out int rightEdge));
        Assert.Equal(0, rightEdge);
        Assert.True(state.TryGetMenuScaleAction(new Point(minus.Left, minus.Bottom - 1), out int bottomInside));
        Assert.Equal(-DemoUiScale.Step, bottomInside);
        Assert.False(state.TryGetMenuScaleAction(new Point(state.MenuScaleBounds.Left, state.MenuScaleBounds.Bottom),
            out _));
    }

    [Fact]
    public void ScaleChangeClearsHoverAndPointerFromThePreviousGeometry()
    {
        var state = new DemoUiState(new Point(480, 270));
        Assert.True(state.OpenMenu());
        Point oldPlus = Center(state.MenuScalePlusBounds);
        state.UpdateHover(oldPlus);
        Assert.NotNull(state.PointerPosition);
        Assert.True(state.TryGetMenuScaleAction(oldPlus, out int delta));
        Assert.Equal(DemoUiScale.Step, delta);

        state.ApplyLayout(LayoutFor(150), 150);

        Assert.Null(state.PointerPosition);
        Assert.Equal(-1, state.HoveredMenuIndex);
        Assert.True(state.IsMenuOpen);
        Assert.Equal("150%", state.UiScaleText);
        // O ponto do clique antigo não pertence à nova geometria; o evento já consumido não
        // pode ser reinterpretado como um segundo ajuste.
        Assert.False(state.TryGetMenuScaleAction(oldPlus, out int repeated));
        Assert.Equal(0, repeated);
    }

    [Fact]
    public void ScaleControlRequiresAnOpenMenuAndIsBlockedBySleepPrompt()
    {
        var state = new DemoUiState(new Point(480, 270), 100);

        Assert.False(state.TryGetMenuScaleAction(Center(state.MenuScalePlusBounds), out _));
        Assert.True(state.OpenSleepPrompt());
        Assert.False(state.TryGetMenuScaleAction(Center(state.MenuScalePlusBounds), out _));
    }

    [Fact]
    public void MenuToggleFlipsOnlyTheTransientPresentationFlag()
    {
        var state = DemoUiStateTests.NewState();
        Assert.True(state.ShowDiagnosticsAndHints);
        Assert.True(state.OpenMenu());

        Point inside = Center(state.MenuToggleBounds);
        Assert.True(state.TryToggleDiagnosticsAndHints(inside));
        Assert.False(state.ShowDiagnosticsAndHints);
        Assert.True(state.TryToggleDiagnosticsAndHints(inside));
        Assert.True(state.ShowDiagnosticsAndHints);

        // O clique no toggle não altera a seleção do menu nem responde fora do menu.
        Assert.Equal(0, state.MenuSelection.Index);
        Assert.False(state.TryToggleDiagnosticsAndHints(new Point(state.MenuToggleBounds.Left - 1,
            state.MenuToggleBounds.Top)));
        Assert.True(state.ShowDiagnosticsAndHints);
        Assert.True(state.CloseMenu());
        Assert.False(state.TryToggleDiagnosticsAndHints(inside));
        Assert.True(state.ShowDiagnosticsAndHints);
    }

    [Fact]
    public void MenuToggleSurvivesAreaTransitionsAndIsRecoverableFromTheMenu()
    {
        var state = DemoUiStateTests.NewState();
        Assert.True(state.OpenMenu());
        Assert.True(state.TryToggleDiagnosticsAndHints(Center(state.MenuToggleBounds)));
        Assert.False(state.ShowDiagnosticsAndHints);

        // Fechar e reabrir o menu, ou relayout, não perde a escolha da sessão.
        Assert.True(state.CloseMenu());
        Assert.True(state.OpenMenu());
        Assert.False(state.ShowDiagnosticsAndHints);
        state.ApplyLayout(LayoutFor(125), 125);
        Assert.False(state.ShowDiagnosticsAndHints);
        Assert.True(state.TryToggleDiagnosticsAndHints(Center(state.MenuToggleBounds)));
        Assert.True(state.ShowDiagnosticsAndHints);
    }

    [Fact]
    public void TooltipUsesHoverThenSelectionAndAnchorsAtTheSelectedSlot()
    {
        DemoUiState state = NewState();
        ItemCatalog items = FarmingTestData.Items();
        Inventory inventory = Inventory.CreateStarting(items);
        state.RefreshInventory(inventory, items);
        Assert.True(state.OpenMenu());
        Assert.True(state.MoveMenu(0, 1));

        Assert.Equal(4, state.TooltipIndex);
        Assert.Equal(Center(state.MenuLayout.GetBounds(4)), state.TooltipAnchor);

        state.UpdateHover(Center(state.MenuLayout.GetBounds(1)));
        Assert.Equal(1, state.TooltipIndex);
        Assert.Equal(Center(state.MenuLayout.GetBounds(1)), state.TooltipAnchor);

        // Ao sair do slot, o tooltip volta ao item selecionado por teclado.
        state.UpdateHover(new Point(state.MenuBounds.Left + 1, state.MenuBounds.Top + 1));
        Assert.Equal(4, state.TooltipIndex);
        Assert.Equal(Center(state.MenuLayout.GetBounds(4)), state.TooltipAnchor);
    }
}
