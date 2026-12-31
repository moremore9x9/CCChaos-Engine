using CCChaos.Engine.UI;
using System.Globalization;
using CCChaos.Engine.Rendering;
using CCChaos.Game;
using CCChaos.Game.Farming;
using CCChaos.Game.Fishing;
using CCChaos.Game.Foraging;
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
    public void HotbarSelectsIconAtlasAndCellFromEachItemTextureAsset()
    {
        ItemCatalog items = FarmingTestData.Items();
        (string ItemId, HotbarIconAtlasKind AtlasKind, string? TextureAsset)[] cases =
        [
            ("fertilizerQualityBasic", HotbarIconAtlasKind.Farming, "Sprites/Farming/Phase28Icons"),
            ("bambooRod", HotbarIconAtlasKind.Fishing, FishingIconAtlas.TextureAsset),
            ("dawnClover", HotbarIconAtlasKind.Foraging, ForagingIconAtlas.TextureAsset),
            ("backpackLarge", HotbarIconAtlasKind.Backpack, BackpackIconAtlas.TextureAsset),
        ];

        foreach ((string itemId, HotbarIconAtlasKind expectedAtlas, string? expectedAsset) in cases)
        {
            ItemDefinition item = items.Get(itemId);
            DemoHotbarEntry entry = DemoHotbarContent.Create(
                new InventorySlot(itemId, 1, CropQuality.Normal), items);
            Assert.Equal(expectedAsset, entry.IconTextureAsset);
            Assert.Equal(item.IconFrame, entry.IconFrame);
            HotbarIconAtlasKind atlas = DemoHotbarView.ResolveIconAtlas(entry.IconTextureAsset);
            Assert.Equal(expectedAtlas, atlas);
            Rectangle expectedCell = expectedAtlas switch
            {
                HotbarIconAtlasKind.Fishing => FishingIconAtlas.GetCell(item.IconFrame!.Value),
                HotbarIconAtlasKind.Foraging => ForagingIconAtlas.GetCell(item.IconFrame!.Value),
                HotbarIconAtlasKind.Backpack => BackpackIconAtlas.GetCell(item.IconFrame!.Value),
                _ => FarmingIconAtlas.GetCell(item.IconFrame!.Value),
            };
            Assert.Equal(expectedCell, DemoHotbarView.GetIconCell(atlas, entry.IconFrame!.Value));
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
    public void HotbarRaisesToTheTopWhenThePlayerIsNearItsBase()
    {
        DemoUiState state = NewState();
        state.UpdateHotbarPlacement(new Rectangle(232, 230, 16, 16), lockToolbar: false,
            hintsVisible: false, diagnosticsVisible: false);

        Assert.True(state.IsHotbarRaised);
        Assert.Equal(new Rectangle(93, 4, 294, 30), state.HotbarBounds);
        Assert.Equal(new Point(97, 8), state.HotbarLayout.Origin);
        Assert.Equal(1f, state.HotbarOpacity);
        Assert.Equal(17, state.TopHudOffsetY);
        Assert.True(state.TrySelectHotbar(new Point(220, 12)));
        Assert.Equal(5, state.HotbarSelection.Index);
        Assert.False(state.TrySelectHotbar(new Point(220, 245)));

        state.UpdateHotbarPlacement(new Rectangle(232, 100, 16, 16), lockToolbar: false,
            hintsVisible: false, diagnosticsVisible: false);
        Assert.False(state.IsHotbarRaised);
        Assert.Equal(new Rectangle(93, 236, 294, 30), state.HotbarBounds);
        Assert.Equal(new Point(97, 240), state.HotbarLayout.Origin);
        Assert.Equal(0, state.TopHudOffsetY);
    }

    [Fact]
    public void LockedToolbarStaysAtTheBaseAndFadesBehindThePlayer()
    {
        DemoUiState state = NewState();
        state.UpdateHotbarPlacement(new Rectangle(200, 240, 16, 16), lockToolbar: true,
            hintsVisible: false, diagnosticsVisible: false);
        Assert.False(state.IsHotbarRaised);
        Assert.Equal(new Rectangle(93, 236, 294, 30), state.HotbarBounds);
        Assert.Equal(DemoHotbarPlacement.LockedMinimumOpacity, state.HotbarOpacity, 3);

        state.UpdateHotbarPlacement(new Rectangle(200, 100, 16, 16), lockToolbar: true,
            hintsVisible: false, diagnosticsVisible: false);
        Assert.Equal(1f, state.HotbarOpacity);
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
    public void PlayerMenuKeepsTheBackpackGridAndCloseControlInsideLogicalBounds()
    {
        DemoUiState state = NewState();
        var layout = new PlayerMenuLayout(state.LogicalSize);
        Assert.Equal(state.MenuBounds, layout.Panel);
        Assert.True(state.LogicalBounds.Contains(layout.Close));
        Assert.True(layout.Panel.Contains(layout.Slot(0)));
        Assert.True(layout.Panel.Contains(layout.Slot(35)));
        Assert.Equal(12, PlayerMenuLayout.Columns);
        Assert.Equal(36, PlayerMenuLayout.VisualSlots);
    }

    [Fact]
    public void MenuOpensAtInventoryWithoutChangingTheHotbarSelection()
    {
        DemoUiState state = NewState();
        Assert.True(state.SelectHotbar(8));
        var menu = new PlayerMenuState();
        Assert.True(state.OpenMenu());
        menu.Open(state.LogicalSize);
        Assert.Equal(PlayerMenuPage.Inventory, menu.Page);
        Assert.False(state.OpenMenu());
        Assert.Equal(-1, menu.Focus);
        menu.SelectPage(PlayerMenuPage.Exit);
        Assert.True(state.CloseMenu());
        Assert.Equal(8, state.HotbarSelection.Index);
        Assert.True(state.OpenMenu());
        menu.Open(state.LogicalSize);
        Assert.Equal(PlayerMenuPage.Inventory, menu.Page);
    }

    [Fact]
    public void InventoryHitTestSelectsOnlySlotsNotTheGapsOrPanel()
    {
        var layout = new PlayerMenuLayout(NewState().LogicalSize);
        Rectangle slot = layout.Slot(5);
        Assert.Equal(5, layout.SlotAt(slot.Center));
        Assert.Equal(5, layout.SlotAt(new Point(slot.Right - 1, slot.Bottom - 1)));
        Assert.Equal(-1, layout.SlotAt(new Point(slot.Right, slot.Y)));
        Assert.Equal(-1, layout.SlotAt(new Point(slot.X, slot.Bottom)));
        Assert.Equal(-1, layout.SlotAt(layout.Panel.Location));
        Assert.Equal(-1, layout.SlotAt(layout.Organize.Center));
    }

    [Fact]
    public void PageNavigationWrapsAcrossAllTenPages()
    {
        var menu = new PlayerMenuState();
        menu.Open(NewState().LogicalSize);
        for (int i = 0; i < 10; i++)
        {
            Assert.Equal(i, (int)menu.Page);
            menu.StepPage(1);
        }
        Assert.Equal(PlayerMenuPage.Inventory, menu.Page);
        for (int i = 9; i >= 0; i--)
        {
            menu.StepPage(-1);
            Assert.Equal(i, (int)menu.Page);
        }
    }

    [Fact]
    public void SelectingAnotherPageResetsFocusAndScroll()
    {
        var menu = new PlayerMenuState();
        menu.Open(NewState().LogicalSize);
        menu.SelectPage(PlayerMenuPage.Options);
        menu.Focus = 12;
        menu.Scroll.Reveal(12, 14, 5);
        Assert.Equal(8, menu.Scroll.First);
        menu.StepPage(-1);
        Assert.Equal(-1, menu.Focus);
        Assert.Equal(0, menu.Scroll.First);
        Assert.Equal(PlayerMenuPage.Collections, menu.Page);
    }

    [Fact]
    public void HoverSuppressesGameplayTooltipsWhileMenuIsOpen()
    {
        DemoUiState state = NewState();
        Point hotbar = state.HotbarLayout.GetBounds(5).Center;
        state.UpdateHover(hotbar);
        Assert.Equal(5, state.TooltipIndex);
        Assert.Equal(hotbar, state.TooltipAnchor);
        Assert.True(state.OpenMenu());
        state.UpdateHover(hotbar);
        Assert.Equal(-1, state.HoveredHotbarIndex);
        Assert.Equal(-1, state.TooltipIndex);
        Assert.Null(state.TooltipAnchor);
        Assert.True(state.CloseMenu());
        state.UpdateHover(hotbar);
        Assert.Equal(5, state.TooltipIndex);
        Assert.Equal(hotbar, state.TooltipAnchor);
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
        Assert.Equal(5, state.HotbarSelection.Index);

        state.UpdateHover(new Point(220, 135));
        Assert.Equal(-1, state.HoveredHotbarIndex);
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
        var layout = new PlayerMenuLayout(state.LogicalSize);
        Assert.True(state.LogicalBounds.Contains(layout.Close));
        Assert.True(state.MenuBounds.Contains(layout.Body));
        Assert.True(layout.Body.Contains(layout.Slot(0)));
        Assert.True(layout.Body.Contains(layout.Slot(35)));
        Assert.True(layout.Body.Contains(layout.Organize));
        Assert.True(layout.Body.Contains(layout.Trash));
        for (int i = 0; i < PlayerMenuLayout.PageCount; i++)
        {
            Assert.True(state.LogicalBounds.Contains(layout.Tab(i)));
            Assert.False(layout.Tab(i).Intersects(layout.Close));
        }
        Assert.True(state.LogicalBounds.Contains(state.SleepPromptBounds));
    }

    [Fact]
    public void MenuCompactsAtHighScaleWithoutLosingSlots()
    {
        var normal = new PlayerMenuLayout(new Point(480, 270));
        var compact = new PlayerMenuLayout(new Point(320, 180));
        Assert.True(compact.Slot(0).Width < normal.Slot(0).Width);
        Assert.Equal(35, compact.SlotAt(compact.Slot(35).Center));
        Assert.Equal(0, normal.SlotAt(normal.Slot(0).Center));
        Assert.True(compact.Body.Contains(compact.InventoryDetails));
    }

    [Fact]
    public void ApplyLayoutPreservesSelectionInventoryAndOpenMenu()
    {
        var state = NewState();
        ItemCatalog items = FarmingTestData.Items();
        Inventory inventory = Inventory.CreateStarting(items);
        state.RefreshInventory(inventory, items);
        Assert.True(state.TrySelectHotbar(new Point(220, 245)));
        Assert.True(state.OpenMenu());
        var entries = state.HotbarEntries;

        state.ApplyLayout(LayoutFor(150), 150);

        Assert.Equal(150, state.UiScalePercent);
        Assert.Equal("150%", state.UiScaleText);
        Assert.Equal(new Point(320, 180), state.LogicalSize);
        Assert.Equal(5, state.HotbarSelection.Index);
        Assert.Same(entries, state.HotbarEntries);
        Assert.True(state.IsMenuOpen);
        Assert.Null(state.PointerPosition);
        Assert.Equal(-1, state.HoveredHotbarIndex);
        Assert.True(state.LogicalBounds.Contains(state.MenuBounds));
    }

    [Fact]
    public void ListScrollStopsAtEitherEndAndRevealsTheFocusedRow()
    {
        var scroll = new ScrollWindow();
        scroll.Move(-30, 14, 6);
        Assert.Equal(0, scroll.First);
        scroll.Move(20, 14, 6);
        Assert.Equal(8, scroll.First);
        scroll.Reveal(2, 14, 6);
        Assert.Equal(2, scroll.First);
        scroll.Reveal(9, 14, 6);
        Assert.Equal(4, scroll.First);
        scroll.Reset();
        Assert.Equal(0, scroll.First);
    }

    [Fact]
    public void OptionRowsUseHalfOpenEdgesAndStayInsideThePanel()
    {
        var layout = new PlayerMenuLayout(new Point(320, 180));
        Rectangle row = layout.ListRow(layout.VisibleRows - 1);
        Assert.True(layout.Body.Contains(row));
        Assert.True(row.Contains(row.Location));
        Assert.True(row.Contains(row.Right - 1, row.Bottom - 1));
        Assert.False(row.Contains(row.Right, row.Y));
        Assert.False(row.Contains(row.X, row.Bottom));
        Assert.False(row.Intersects(layout.ScrollUp));
        Assert.False(row.Intersects(layout.ScrollDown));
    }

    [Fact]
    public void ScaleChangeClearsHoverAndCaptureButPreservesThePage()
    {
        var menu = new PlayerMenuState();
        menu.Open(new Point(480, 270));
        menu.SelectPage(PlayerMenuPage.Options);
        menu.Pointer = menu.Layout.ScrollDown.Center;
        menu.PressButton(2);
        Assert.NotNull(menu.Pointer);
        menu.Reflow(new Point(320, 180));
        Assert.Null(menu.Pointer);
        Assert.Equal(-1, menu.ReleaseButton(2));
        Assert.Equal(PlayerMenuPage.Options, menu.Page);
        Assert.True(menu.Layout.Panel.Width < 418);
    }

    [Fact]
    public void PreferencesDoNotOpenOrCloseTheSleepPrompt()
    {
        var state = NewState();
        Assert.True(state.OpenSleepPrompt());
        state.ApplyMenuPreferences(false, true, 25);
        Assert.True(state.IsSleepPromptOpen);
        Assert.False(state.IsMenuOpen);
        Assert.False(state.OpenMenu());
        Assert.Equal(25, state.SnowOpacity);
        Assert.True(state.LightFlashes);
    }

    [Fact]
    public void DiagnosticsToggleDoesNotChangeOtherPreferencesOrTheHotbar()
    {
        var state = NewState();
        Assert.True(state.OpenMenu());
        Assert.True(state.SelectHotbar(8));
        Assert.False(state.ShowDiagnosticsAndHints);
        Assert.True(state.ToggleDiagnosticsAndHints());
        Assert.True(state.ShowDiagnosticsAndHints);
        Assert.False(state.LightFlashes);
        Assert.Equal(65, state.SnowOpacity);
        Assert.Equal(8, state.HotbarSelection.Index);
        Assert.False(state.ToggleDiagnosticsAndHints());
        Assert.False(state.ShowDiagnosticsAndHints);
    }

    [Fact]
    public void HintStripIsVisibleOnlyWhenDiagnosticsAndHintsAreEnabledWithoutModals()
    {
        var state = NewState();
        Assert.False(state.ShouldShowHintStrip(developerPanelOpen: false));
        Assert.True(state.OpenMenu());
        Assert.True(state.ToggleDiagnosticsAndHints());
        Assert.False(state.ShouldShowHintStrip(developerPanelOpen: false));
        Assert.True(state.CloseMenu());
        Assert.True(state.ShouldShowHintStrip(developerPanelOpen: false));
        Assert.False(state.ShouldShowHintStrip(developerPanelOpen: true));
        Assert.True(state.OpenSleepPrompt());
        Assert.False(state.ShouldShowHintStrip(developerPanelOpen: false));
        Assert.True(state.CloseSleepPrompt());
        Assert.False(state.ToggleDiagnosticsAndHints());
        Assert.False(state.ShouldShowHintStrip(developerPanelOpen: false));
    }

    [Fact]
    public void MenuToggleSurvivesAreaTransitionsAndIsRecoverableFromTheMenu()
    {
        var state = NewState();
        Assert.False(state.ShowDiagnosticsAndHints);
        Assert.True(state.OpenMenu());
        Assert.True(state.ToggleDiagnosticsAndHints());
        Assert.True(state.ShowDiagnosticsAndHints);
        Assert.True(state.CloseMenu());
        Assert.True(state.OpenMenu());
        state.ApplyLayout(LayoutFor(125), 125);
        Assert.True(state.ShowDiagnosticsAndHints);
        Assert.False(state.ToggleDiagnosticsAndHints());
        Assert.False(state.ShowDiagnosticsAndHints);
    }

    [Fact]
    public void PlayerMenuTooltipAnchorNeverLeavesVisibleBounds()
    {
        var layout = new PlayerMenuLayout(new Point(320, 180));
        var screen = new Rectangle(Point.Zero, layout.Size);
        foreach (Point pointer in new[] { Point.Zero, new Point(319, 179), layout.Slot(11).Center })
        {
            Rectangle tooltip = TooltipPlacement.Calculate(pointer, new Point(245, 59), screen, new Point(9, 9));
            Assert.Equal(new Point(245, 59), tooltip.Size);
            Assert.True(screen.Contains(tooltip));
        }
    }
}
