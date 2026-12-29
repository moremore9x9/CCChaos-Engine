using System.Globalization;
using CCChaos.Engine.Containers;
using CCChaos.Engine.Persistence;
using CCChaos.Engine.Rendering;
using CCChaos.Game.Calendar;
using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

internal sealed partial class DemoGame
{
    private ShippingBin? _shippingBin;
    private ShippingSession? _shippingSession;
    private ShippingMenuLayout _shippingLayout;
    private Point? _shippingPointer;
    private string? _shippingFeedback;
    private ShippingSummarySaveData? _shippingSummary;
    private ShippingSummaryReport? _shippingSummaryReport;
    private ShippingSummaryViewMode _shippingSummaryView;
    private int _shippingSummaryCategoryIndex;
    private int _shippingSummaryCategoryPage;
    private int _shippingSummaryDetailPage;
    private int _shippingSummarySelectedCategory;
    private int _shippingSummarySelectedLine;
    private Point? _shippingSummaryPointer;

    private bool HasPendingShippingSummary => _shippingSummary is { IsPendingPresentation: true };

    private void InitializeShipping(ItemCatalog catalog)
    {
        _shippingBin = ShippingBin.Create(catalog);
        _shippingSession = null;
        _shippingPointer = null;
        _shippingFeedback = null;
        _shippingSummary = null;
        _shippingSummaryReport = null;
        ResetShippingSummaryNavigation();
    }

    private void ResetShippingModalState()
    {
        _shippingSession = null;
        _shippingPointer = null;
        _shippingFeedback = null;
        ResetShippingSummaryNavigation();
    }

    private void ResetShippingSummaryNavigation()
    {
        _shippingSummaryView = ShippingSummaryViewMode.Overview;
        _shippingSummaryCategoryIndex = 0;
        _shippingSummaryCategoryPage = 0;
        _shippingSummaryDetailPage = 0;
        _shippingSummarySelectedCategory = 0;
        _shippingSummarySelectedLine = 0;
        _shippingSummaryPointer = null;
    }

    private void SetShippingSummary(ShippingSummarySaveData? summary)
    {
        _shippingSummary = summary;
        _shippingSummaryReport = summary is null || !summary.IsPendingPresentation
            ? null
            : ShippingSummaryReport.Create(summary, _farmingAssets!.Items);
        ResetShippingSummaryNavigation();
        if (_shippingSummaryReport is not null) EnsureShippingSummaryState(_shippingSummaryReport);
    }

    private bool TryOpenContainer(MapAssets.PropPlacement prop)
    {
        if (prop.ContainerId is not null) return TryOpenChest(prop);
        if (prop.ShippingBinId is not null) return TryOpenShipping(prop);
        return false;
    }

    private bool TryOpenShipping(MapAssets.PropPlacement prop)
    {
        if (prop.ShippingBinId is not string id || string.IsNullOrWhiteSpace(id)
            || _shippingBin is null || _farming is null || _economyPricing is null
            || _dialogue!.IsOpen || _uiState.IsMenuOpen || _uiState.IsSleepPromptOpen
            || _shippingSession is not null || HasPendingShippingSummary
            || _chestSession is not null || _collapseBlocked || _playerCombat.Health.IsDefeated
            || _pendingAreaTransition.HasValue || _dayFade.BlocksGameplay) return false;
        long ticks = _simulationClock.WorldTicks;
        _shippingSession = new ShippingSession(_shippingBin, _farming.Inventory,
            _farming.Items, _economyPricing, GameCalendar.DayIndex(ticks), ticks, _wallet);
        _shippingLayout = new ShippingMenuLayout(_uiState.LogicalSize, _farming!.Inventory.Slots.Count);
        _shippingPointer = null;
        _shippingFeedback = null;
        ClosePlayerMenu();
        _audio!.PlayInteraction();
        return true;
    }

    private bool TryCloseShipping()
    {
        if (_shippingSession is null) return true;
        _shippingSession = null;
        _shippingPointer = null;
        _shippingFeedback = null;
        _audio!.PlayInteraction();
        return true;
    }

    private void UpdateShipping(GameTime gameTime)
    {
        if (_shippingSession is null) return;
        _shippingLayout = new ShippingMenuLayout(_uiState.LogicalSize, _farming!.Inventory.Slots.Count);
        Point? pointer = TryGetLogicalCursor(out Point cursor) ? cursor : null;
        _shippingPointer = pointer;
        _simulationClock.Pause();

        if (_input.IsPressed(DemoAction.ToggleMenu) || _input.IsPressed(DemoAction.CancelDialogue))
        {
            _ = TryCloseShipping();
            return;
        }
        if (pointer is Point point && _mouseSource.WasLeftPressed)
        {
            if (_shippingLayout.Close.Contains(point)) { _ = TryCloseShipping(); return; }
            if (_shippingLayout.LastItemSlot.Contains(point))
            {
                RetrieveLastShipping();
                return;
            }
            int inventorySlot = _shippingLayout.InventorySlotAt(point);
            if (inventorySlot >= 0)
            {
                ShipInventorySlot(inventorySlot, single: false);
                return;
            }
        }
        if (pointer is Point rightPoint && _mouseSource.WasRightPressed)
        {
            if (_shippingLayout.LastItemSlot.Contains(rightPoint))
            {
                RetrieveLastShipping();
                return;
            }
            int inventorySlot = _shippingLayout.InventorySlotAt(rightPoint);
            if (inventorySlot >= 0) ShipInventorySlot(inventorySlot, single: true);
        }
    }

    private void RetrieveLastShipping()
    {
        if (_shippingSession is null) return;
        if (_shippingSession.CanRetrieveLast && _shippingSession.RetrieveLast())
        {
            ShippingChanged();
            return;
        }
        if (_shippingSession.LastItem is not null && !_shippingSession.CanRetrieveLast)
            _shippingFeedback = _interfaceText[TitleKey.ShippingOldRecovery];
        else if (_shippingSession.LastItem is not null)
            _shippingFeedback = _interfaceText[TitleKey.ShippingNeedSpace];
        else if (_shippingSession.HasUnretrievableItems)
            _shippingFeedback = _interfaceText[TitleKey.ShippingOldRecovery];
    }

    private void ShipInventorySlot(int inventorySlot, bool single)
    {
        if (_shippingSession is null) return;
        InventorySlot entry = _shippingSession.ReadInventory(inventorySlot);
        if (entry.IsEmpty) return;
        if (!_economyPricing!.TryGetItemPrice(entry.ItemId!, out EconomyItemPrice? price)
            || price is null || !price.Sellable
            || (entry.Quality != CropQuality.Normal
                && !_farming!.Items.Get(entry.ItemId!).AllowsQuality))
            _shippingFeedback = _interfaceText[TitleKey.ShippingNotSellable];
        else if (_shippingSession.Ship(inventorySlot, single)) ShippingChanged();
        else _shippingFeedback = _interfaceText[TitleKey.ShippingShipFailed];
    }

    private void ShippingChanged()
    {
        _shippingFeedback = null;
        _uiState.RefreshInventory(_farming!.Inventory, _farming.Items);
        RefreshEconomyHud();
        _audio!.PlayInteraction();
    }

    private long ShippingStackValue(ItemStack stack, bool useFixedLast)
    {
        if (_shippingBin is null || _economyPricing is null || _farming is null) return 0;
        if (useFixedLast && _shippingBin.LastTotalPrice is long fixedTotal) return fixedTotal;
        long unit;
        if (useFixedLast && _shippingBin.LastUnitPrice is long fixedUnit)
            unit = fixedUnit;
        else
        {
            CropQuality quality = InventoryQuality.FromAttributes(stack.Attributes);
            unit = _economyPricing.GetSellPrice(_farming.Items, stack.ItemId, quality);
        }
        Int128 total = (Int128)unit * stack.Quantity;
        return total > EconomyPricing.MaximumGold ? EconomyPricing.MaximumGold : (long)total;
    }

    private void DrawShipping(SpriteRenderer renderer)
    {
        if (_shippingSession is null) return;
        _shippingLayout = new ShippingMenuLayout(_uiState.LogicalSize, _farming!.Inventory.Slots.Count);
        ShippingMenuLayout layout = _shippingLayout;
        renderer.DrawRectangle(_uiState.LogicalBounds, Color.Black * .42f);
        MenuFrame(renderer, layout.Panel, Paper, false);
        MenuText(renderer, _interfaceText[TitleKey.ShippingTitle], layout.Panel.X + 10,
            layout.Panel.Y + 7);
        MenuFrame(renderer, layout.Close, new Color(186, 99, 71), true);
        CenterMenuText(renderer, "X", layout.Close, LightPaper);
        MenuText(renderer, _interfaceText[TitleKey.ShippingLastLabel], layout.LastItemLabel.X,
            layout.LastItemLabel.Y);
        bool lastHovered = _shippingPointer is Point lastPoint && layout.LastItemSlot.Contains(lastPoint);
        MenuFrame(renderer, layout.LastItemSlot, lastHovered ? LightPaper : TintPaper, false);
        ItemStack? lastItem = _shippingSession.LastItem;
        if (lastItem is not null)
            DrawMenuItem(renderer, new InventorySlot(lastItem.ItemId, lastItem.Quantity,
                InventoryQuality.FromAttributes(lastItem.Attributes)), layout.LastItemSlot);
        else
            MenuText(renderer, "-", layout.LastItemSlot.X + 10, layout.LastItemSlot.Y + 7, Ink);
        string hint = lastItem is not null
            ? _interfaceText[TitleKey.ShippingLastHint]
            : _shippingSession.HasUnretrievableItems
                ? _interfaceText[TitleKey.ShippingOldHint]
                : _interfaceText[TitleKey.ShippingEmptyHint];
        MenuText(renderer, hint, layout.LastItemHint.X, layout.LastItemHint.Y);
        long lastValue = lastItem is null ? 0 : ShippingStackValue(lastItem, useFixedLast: true);
        if (lastItem is not null)
        {
            string valueLine = string.Format(CultureInfo.InvariantCulture,
                _interfaceText[TitleKey.ShippingLastSummaryFormat], lastValue);
            MenuText(renderer, FitSingleLine(valueLine, Math.Max(8, layout.Panel.Width - 24)),
                layout.LastValue.X, layout.LastValue.Y, MutedInk);
        }
        MenuText(renderer, layout.Panel.Width >= 360
                ? _interfaceText[TitleKey.ShippingInventoryLabelWide]
                : _interfaceText[TitleKey.ShippingInventoryLabelNarrow],
            layout.InventoryLabel.X, layout.InventoryLabel.Y);
        for (int i = 0; i < layout.InventorySlotCount; i++)
        {
            Rectangle slot = layout.InventorySlot(i);
            bool selected = i == _uiState.HotbarSelection.Index;
            bool hovered = _shippingPointer is Point pointer && slot.Contains(pointer);
            MenuFrame(renderer, slot, hovered || selected ? LightPaper : TintPaper, selected);
            InventorySlot entry = _shippingSession.ReadInventory(i);
            if (!entry.IsEmpty) DrawMenuItem(renderer, entry, slot);
        }
        if (_shippingPointer is Point point)
        {
            int inventorySlot = layout.InventorySlotAt(point);
            ItemStack? stack = lastHovered ? lastItem
                : inventorySlot >= 0 && !_shippingSession.ReadInventory(inventorySlot).IsEmpty
                    ? new ItemStack(_shippingSession.ReadInventory(inventorySlot).ItemId!,
                        _shippingSession.ReadInventory(inventorySlot).Quantity,
                        InventoryQuality.ToAttributes(_shippingSession.ReadInventory(inventorySlot).Quality))
                    : null;
            if (stack is not null)
            {
                ItemDefinition definition = _farming!.Items.Get(stack.ItemId);
                CropQuality quality = InventoryQuality.FromAttributes(stack.Attributes);
                string title = ItemName(definition) + CommerceQualitySuffix(quality);
                long value = ShippingStackValue(stack, lastHovered);
                MenuTooltip(renderer, point, title,
                    string.Format(CultureInfo.InvariantCulture,
                        _interfaceText[TitleKey.ShippingTooltipQuantityFormat], stack.Quantity),
                    string.Format(CultureInfo.InvariantCulture,
                        _interfaceText[TitleKey.ShippingTooltipValueFormat], value));
            }
        }
        if (_shippingFeedback is not null)
            MenuText(renderer, FitSingleLine(_shippingFeedback, Math.Max(8, layout.Panel.Width - 20)),
                layout.Panel.X + 10, layout.Panel.Bottom - 12, new Color(151, 66, 52));
    }

    private void UpdateShippingSummary()
    {
        if (_shippingSummary is not { IsPendingPresentation: true }) return;
        ShippingSummaryReport report = _shippingSummaryReport!;
        EnsureShippingSummaryState(report);
        if (report.Categories.Count == 0)
        {
            DismissShippingSummary();
            return;
        }
        _simulationClock.Pause();
        Point? pointer = IsPresentationLayoutCurrent() && TryGetLogicalCursor(out Point cursor)
            ? cursor : null;
        _shippingSummaryPointer = pointer;
        bool cancel = _input.IsPressed(DemoAction.CancelDialogue)
            || _input.IsPressed(DemoAction.ToggleMenu);
        bool leftClick = pointer is Point clicked && _mouseSource.WasLeftPressed;
        ShippingSummaryLayout layout = SummaryLayout(_shippingSummaryView);
        if (_shippingSummaryView == ShippingSummaryViewMode.CategoryDetail)
        {
            if (cancel || (leftClick && pointer is Point backPoint && layout.Back.Contains(backPoint)))
            {
                ReturnToShippingSummaryOverview();
                return;
            }
            if (leftClick && pointer is Point clickPoint)
            {
                if (layout.Close.Contains(clickPoint) || layout.Confirm.Contains(clickPoint))
                {
                    DismissShippingSummary();
                    return;
                }
                if (layout.CanGoPrevious && layout.Previous.Contains(clickPoint))
                {
                    ChangeShippingSummaryPage(-1);
                    return;
                }
                if (layout.CanGoNext && layout.Next.Contains(clickPoint))
                {
                    ChangeShippingSummaryPage(1);
                    return;
                }
                int row = layout.RowAt(clickPoint);
                if (row >= 0)
                {
                    _shippingSummarySelectedLine = layout.FirstIndex + row;
                    return;
                }
                return;
            }
            if (IsShippingSummaryConfirmPressed())
            {
                DismissShippingSummary();
                return;
            }
        }
        else
        {
            if (cancel)
            {
                DismissShippingSummary();
                return;
            }
            if (leftClick && pointer is Point clickPoint)
            {
                if (layout.Close.Contains(clickPoint) || layout.Confirm.Contains(clickPoint))
                {
                    DismissShippingSummary();
                    return;
                }
                if (layout.CanGoPrevious && layout.Previous.Contains(clickPoint))
                {
                    ChangeShippingSummaryPage(-1);
                    return;
                }
                if (layout.CanGoNext && layout.Next.Contains(clickPoint))
                {
                    ChangeShippingSummaryPage(1);
                    return;
                }
                int row = layout.RowAt(clickPoint);
                if (row >= 0)
                {
                    OpenShippingSummaryCategory(layout.FirstIndex + row);
                    return;
                }
                return;
            }
            if (IsShippingSummaryConfirmPressed())
            {
                OpenShippingSummaryCategory(_shippingSummarySelectedCategory);
                return;
            }
        }

        int wheelSteps = _mouseSource.WheelDelta / 120;
        if (wheelSteps != 0)
        {
            ChangeShippingSummaryPage(-wheelSteps);
            return;
        }
        if (_input.IsPressed(DemoAction.HotbarNext) || _input.IsPressed(DemoAction.MoveRight))
        {
            ChangeShippingSummaryPage(1);
            return;
        }
        if (_input.IsPressed(DemoAction.HotbarPrevious) || _input.IsPressed(DemoAction.MoveLeft))
        {
            ChangeShippingSummaryPage(-1);
            return;
        }
        if (_input.IsPressed(DemoAction.MoveDown))
        {
            MoveShippingSummarySelection(1);
            return;
        }
        if (_input.IsPressed(DemoAction.MoveUp)) MoveShippingSummarySelection(-1);
    }

    private bool IsShippingSummaryConfirmPressed() =>
        _input.IsPressed(DemoAction.CheckAction)
        || _input.IsPressed(DemoAction.AdvanceDialogue)
        || _input.IsPressed(DemoAction.UseTool);

    private ShippingSummaryLayout SummaryLayout(ShippingSummaryViewMode view)
    {
        ShippingSummaryReport? report = _shippingSummaryReport;
        int categories = report?.Categories.Count ?? 0;
        int lines = view == ShippingSummaryViewMode.CategoryDetail && report is not null
            && (uint)_shippingSummaryCategoryIndex < (uint)report.Categories.Count
            ? report.Categories[_shippingSummaryCategoryIndex].Lines.Count
            : 0;
        int page = view == ShippingSummaryViewMode.CategoryDetail
            ? _shippingSummaryDetailPage : _shippingSummaryCategoryPage;
        return new ShippingSummaryLayout(_uiState.LogicalSize, view, categories, lines, page);
    }

    private void EnsureShippingSummaryState(ShippingSummaryReport report)
    {
        if (report.Categories.Count == 0) return;
        _shippingSummaryCategoryIndex = Math.Clamp(_shippingSummaryCategoryIndex, 0,
            report.Categories.Count - 1);
        ShippingSummaryLayout overview = SummaryLayout(ShippingSummaryViewMode.Overview);
        _shippingSummaryCategoryPage = overview.CurrentPage;
        int first = overview.FirstIndex;
        int rows = Math.Max(1, overview.VisibleRows);
        int selected = Math.Clamp(_shippingSummarySelectedCategory, 0, report.Categories.Count - 1);
        if (selected < first || selected >= first + rows)
            selected = Math.Clamp(first, 0, report.Categories.Count - 1);
        _shippingSummarySelectedCategory = selected;

        ShippingSummaryLayout detail = SummaryLayout(ShippingSummaryViewMode.CategoryDetail);
        _shippingSummaryDetailPage = detail.CurrentPage;
        int lineCount = report.Categories[_shippingSummaryCategoryIndex].Lines.Count;
        if (lineCount == 0)
        {
            _shippingSummarySelectedLine = 0;
            return;
        }
        int detailFirst = detail.FirstIndex;
        int detailRows = Math.Max(1, detail.VisibleRows);
        int line = Math.Clamp(_shippingSummarySelectedLine, 0, lineCount - 1);
        if (line < detailFirst || line >= detailFirst + detailRows)
            line = Math.Clamp(detailFirst, 0, lineCount - 1);
        _shippingSummarySelectedLine = line;
    }

    private void ChangeShippingSummaryPage(int delta)
    {
        ShippingSummaryLayout layout = SummaryLayout(_shippingSummaryView);
        if (layout.PageCount <= 1) return;
        int target = Math.Clamp(layout.CurrentPage + delta, 0, layout.PageCount - 1);
        if (target == layout.CurrentPage) return;
        int first = target * layout.RowsPerPage;
        if (_shippingSummaryView == ShippingSummaryViewMode.CategoryDetail)
        {
            _shippingSummaryDetailPage = target;
            _shippingSummarySelectedLine = first;
        }
        else
        {
            _shippingSummaryCategoryPage = target;
            _shippingSummarySelectedCategory = first;
        }
    }

    private void MoveShippingSummarySelection(int direction)
    {
        ShippingSummaryReport? report = _shippingSummaryReport;
        if (report is null) return;
        ShippingSummaryLayout layout = SummaryLayout(_shippingSummaryView);
        if (_shippingSummaryView == ShippingSummaryViewMode.CategoryDetail)
        {
            int count = layout.ItemCount;
            if (count <= 0) return;
            int next = (_shippingSummarySelectedLine + direction + count) % count;
            _shippingSummarySelectedLine = next;
            _shippingSummaryDetailPage = next / layout.RowsPerPage;
        }
        else
        {
            int count = report.Categories.Count;
            if (count <= 0) return;
            int next = (_shippingSummarySelectedCategory + direction + count) % count;
            _shippingSummarySelectedCategory = next;
            _shippingSummaryCategoryPage = next / layout.RowsPerPage;
        }
    }

    private void OpenShippingSummaryCategory(int index)
    {
        ShippingSummaryReport? report = _shippingSummaryReport;
        if (report is null || (uint)index >= (uint)report.Categories.Count) return;
        _shippingSummaryCategoryIndex = index;
        _shippingSummaryView = ShippingSummaryViewMode.CategoryDetail;
        _shippingSummaryDetailPage = 0;
        _shippingSummarySelectedLine = 0;
        _audio!.PlayInteraction();
    }

    private void ReturnToShippingSummaryOverview()
    {
        ShippingSummaryReport? report = _shippingSummaryReport;
        if (report is null || report.Categories.Count == 0) return;
        _shippingSummaryView = ShippingSummaryViewMode.Overview;
        _shippingSummarySelectedCategory = Math.Clamp(_shippingSummaryCategoryIndex, 0,
            report.Categories.Count - 1);
        ShippingSummaryLayout overview = SummaryLayout(ShippingSummaryViewMode.Overview);
        _shippingSummaryCategoryPage = _shippingSummarySelectedCategory / overview.RowsPerPage;
        _audio!.PlayInteraction();
    }

    private void DismissShippingSummary()
    {
        if (_shippingSummary is not { IsPendingPresentation: true } summary) return;
        _shippingSummary = summary with { PresentationState = ShippingSummaryPresentationState.Dismissed };
        _shippingSummaryReport = null;
        ResetShippingSummaryNavigation();
        _audio!.PlayInteraction();
        PersistShippingSummaryDismissal();
    }

    private void PersistShippingSummaryDismissal()
    {
        if (_scenes.Current is not DemoScene scene) return;
        try
        {
            DemoSaveData state = CaptureGameState(scene);
            SaveWriteResult result = WriteSave(state);
            if (!result.Succeeded) Notify(_configuration.Text.SaveFailed, result.Error);
        }
        catch (Exception exception) when (exception is InvalidDataException or ArgumentException
            or System.Text.Json.JsonException)
        {
            Notify(_configuration.Text.SaveInvalid, exception.Message);
        }
    }

    private string ShippingQualitySuffix(CropQuality quality) => CommerceQualitySuffix(quality);

    private string ShippingGold(long value) => string.Format(CultureInfo.InvariantCulture,
        _interfaceText[TitleKey.ShippingSummaryGoldFormat], value);

    private void DrawSummarySprite(SpriteRenderer renderer, int frame, Rectangle destination,
        Color? tint = null) =>
        renderer.DrawSprite(_shippingSummaryAtlas, destination, tint ?? Color.White,
            ShippingSummaryAtlas.Cell(frame));

    private void DrawShippingSummaryNightBackdrop(SpriteRenderer renderer, Rectangle bounds,
        Rectangle panel)
    {
        for (int y = 0; y < bounds.Height; y += 32)
        {
            for (int x = 0; x < bounds.Width; x += 32)
            {
                int offsetX = (y / 32) % 2 == 0 ? 0 : 16;
                var tile = new Rectangle(bounds.X + x + offsetX, bounds.Y + y, 16, 16);
                if (tile.Intersects(panel)) continue;
                DrawSummarySprite(renderer, ShippingSummaryAtlas.NightTile, tile);
            }
        }
        if (panel.X >= 16)
            DrawSummarySprite(renderer, ShippingSummaryAtlas.Moon,
                new Rectangle(panel.X - 16, panel.Y + 4, 16, 16));
        if (bounds.Right - panel.Right >= 16)
            DrawSummarySprite(renderer, ShippingSummaryAtlas.StarSmall,
                new Rectangle(panel.Right, panel.Y + 8, 16, 16));
    }

    private void DrawShippingSummaryCorners(SpriteRenderer renderer, Rectangle panel)
    {
        DrawSummarySprite(renderer, ShippingSummaryAtlas.CornerTopLeft, new Rectangle(panel.X, panel.Y, 16, 16));
        DrawSummarySprite(renderer, ShippingSummaryAtlas.CornerTopRight, new Rectangle(panel.Right - 16, panel.Y, 16, 16));
        DrawSummarySprite(renderer, ShippingSummaryAtlas.CornerBottomLeft, new Rectangle(panel.X, panel.Bottom - 16, 16, 16));
        DrawSummarySprite(renderer, ShippingSummaryAtlas.CornerBottomRight, new Rectangle(panel.Right - 16, panel.Bottom - 16, 16, 16));
    }

    private void DrawShippingSummaryItemIcon(SpriteRenderer renderer, ShippingSummaryReportLine line,
        Rectangle destination)
    {
        if (line.Item is not { } item) return;
        if (item.IconFrame is not null)
            renderer.DrawSprite(_farmingAssets!.GetIconTexture(item), destination, Color.White,
                _farmingAssets.GetIconCell(item));
        else
        {
            FarmAtlasCell cell = FarmingAtlas.GetCell(item.AtlasFrame);
            renderer.DrawSprite(_farmingAssets!.Texture, destination, Color.White,
                new Rectangle(cell.X, cell.Y, cell.Width, cell.Height));
        }
    }

    private void DrawShippingSummaryIconButton(SpriteRenderer renderer, Rectangle bounds, int iconFrame,
        bool enabled, bool hovered)
    {
        MenuFrame(renderer, bounds, !enabled ? DarkPaper : hovered ? LightPaper : TintPaper, false);
        DrawSummarySprite(renderer, iconFrame, new Rectangle(bounds.X + 1, bounds.Y + 1, 16, 16),
            enabled ? Color.White : Color.White * .35f);
    }

    private void DrawShippingSummaryLabeledButton(SpriteRenderer renderer, Rectangle bounds, int iconFrame,
        string label, bool hovered)
    {
        MenuFrame(renderer, bounds, hovered ? LightPaper : GoldEdge, true);
        string fitted = FitSingleLine(label, Math.Max(8, bounds.Width - 22));
        int textWidth = TextWidth(fitted);
        int totalWidth = 16 + 2 + textWidth;
        int startX = bounds.Center.X - totalWidth / 2;
        DrawSummarySprite(renderer, iconFrame, new Rectangle(startX, bounds.Y + 1, 16, 16));
        MenuText(renderer, fitted, startX + 18,
            bounds.Center.Y - (int)_font!.MeasureString(fitted).Y / 2, Ink);
    }

    private void DrawShippingSummary(SpriteRenderer renderer)
    {
        if (_shippingSummary is not { IsPendingPresentation: true }
            || _shippingSummaryReport is not { } report) return;
        EnsureShippingSummaryState(report);
        if (report.Categories.Count == 0) return;
        ShippingSummaryLayout layout = SummaryLayout(_shippingSummaryView);
        Rectangle bounds = _uiState.LogicalBounds;
        renderer.DrawRectangle(bounds, new Color(8, 12, 26) * .68f);
        DrawShippingSummaryNightBackdrop(renderer, bounds, layout.Panel);
        MenuFrame(renderer, layout.Panel, Paper, false);
        DrawShippingSummaryCorners(renderer, layout.Panel);

        bool detail = _shippingSummaryView == ShippingSummaryViewMode.CategoryDetail;
        ShippingSummaryCategoryReport? category = detail
            ? report.Categories[Math.Clamp(_shippingSummaryCategoryIndex, 0, report.Categories.Count - 1)]
            : null;
        string title = category is not null
            ? _interfaceText[category.Definition.LabelKey]
            : _interfaceText[TitleKey.ShippingSummaryTitle];
        string presentationDate = _interfaceText.Date(GameDate.FromDayIndex(report.PresentationDate));
        int dateWidth = TextWidth(presentationDate);
        var calendar = new Rectangle(layout.Close.X - 6 - dateWidth - 14, layout.Panel.Y + 5, 16, 16);
        DrawSummarySprite(renderer, ShippingSummaryAtlas.Calendar, calendar);
        MenuText(renderer, presentationDate, calendar.Right + 2, layout.Panel.Y + 7, MutedInk);
        int titleX = layout.Panel.X + 20;
        int titleMax = Math.Max(8, calendar.X - titleX - 4);
        MenuText(renderer, FitSingleLine(title, titleMax), titleX, layout.Panel.Y + 7, Ink);
        bool closeHovered = _shippingSummaryPointer is Point headerPoint
            && layout.Close.Contains(headerPoint);
        MenuFrame(renderer, layout.Close,
            closeHovered ? new Color(235, 136, 102) : new Color(186, 99, 71), true);
        DrawSummarySprite(renderer, ShippingSummaryAtlas.CloseCross, layout.Close);
        renderer.DrawRectangle(new Rectangle(layout.Panel.X + 8, layout.Panel.Y + 22,
            layout.Panel.Width - 16, 1), GoldEdge);

        if (detail && category is not null)
        {
            for (int visible = 0; visible < layout.VisibleRows; visible++)
            {
                int index = layout.FirstIndex + visible;
                ShippingSummaryReportLine line = category.Lines[index];
                Rectangle row = layout.Row(visible);
                bool hovered = _shippingSummaryPointer is Point rowPoint && row.Contains(rowPoint);
                bool selected = index == _shippingSummarySelectedLine;
                renderer.DrawRectangle(row, selected || hovered ? LightPaper : TintPaper);
                if (selected)
                    renderer.DrawRectangle(new Rectangle(row.X, row.Y, 2, row.Height), GoldEdge);
                DrawShippingSummaryItemIcon(renderer, line, layout.RowIcon(visible));
                string total = ShippingGold(line.TotalPrice);
                int totalX = row.Right - 3 - TextWidth(total);
                string name = line.Item is not null
                    ? ItemName(line.Item) + ShippingQualitySuffix(line.Quality)
                    : line.ItemId;
                int nameMax = Math.Max(8, totalX - (row.X + 22) - 4);
                MenuText(renderer, FitSingleLine(name, nameMax), row.X + 22, row.Y + 1, Ink);
                MenuText(renderer, total, totalX, row.Y + 1, Ink);
                string unit = string.Format(CultureInfo.InvariantCulture,
                    _interfaceText[TitleKey.ShippingSummaryUnitPriceFormat], line.UnitPrice);
                string second = $"x{line.Quantity} - {unit}";
                MenuText(renderer, FitSingleLine(second, Math.Max(8, row.Width - 25)),
                    row.X + 22, row.Y + 13, MutedInk);
            }
        }
        else
        {
            for (int visible = 0; visible < layout.VisibleRows; visible++)
            {
                int index = layout.FirstIndex + visible;
                ShippingSummaryCategoryReport entry = report.Categories[index];
                Rectangle row = layout.Row(visible);
                bool hovered = _shippingSummaryPointer is Point rowPoint && row.Contains(rowPoint);
                bool selected = index == _shippingSummarySelectedCategory;
                renderer.DrawRectangle(row, selected || hovered ? LightPaper : TintPaper);
                if (selected)
                    renderer.DrawRectangle(new Rectangle(row.X, row.Y, 2, row.Height), GoldEdge);
                DrawSummarySprite(renderer, ShippingSummaryAtlas.CategoryIconFrame + entry.Definition.IconFrame,
                    layout.RowIcon(visible));
                string total = ShippingGold(entry.TotalGold);
                Rectangle chevron = layout.RowChevron(visible);
                int totalX = chevron.X - 3 - TextWidth(total);
                string name = _interfaceText[entry.Definition.LabelKey];
                int nameMax = Math.Max(8, totalX - (row.X + 22) - 4);
                MenuText(renderer, FitSingleLine(name, nameMax), row.X + 22, row.Y + 3, Ink);
                MenuText(renderer, total, totalX, row.Y + 3, Ink);
                DrawSummarySprite(renderer, ShippingSummaryAtlas.ChevronRight, chevron,
                    selected ? Color.White : Color.White * .75f);
            }
        }

        string bandText = string.Format(CultureInfo.InvariantCulture,
            _interfaceText[detail ? TitleKey.ShippingSummaryCategoryTotalFormat
                : TitleKey.ShippingSummaryGrandTotalFormat],
            detail && category is not null ? category.TotalGold : report.TotalGold);
        string? pageText = layout.PageCount > 1
            ? string.Format(CultureInfo.InvariantCulture, _interfaceText[TitleKey.ShippingPageFormat],
                layout.CurrentPage + 1, layout.PageCount)
            : null;
        MenuFrame(renderer, layout.TotalBand, Timber, true);
        DrawSummarySprite(renderer, ShippingSummaryAtlas.Coin,
            new Rectangle(layout.TotalBand.X + 3, layout.TotalBand.Y, 16, 16));
        int pageWidth = pageText is null ? 0 : TextWidth(pageText) + 4;
        int bandMax = Math.Max(8, layout.TotalBand.Width - 22 - pageWidth - 4);
        MenuText(renderer, FitSingleLine(bandText, bandMax), layout.TotalBand.X + 21,
            layout.TotalBand.Y + 2, LightPaper);
        if (pageText is not null)
            MenuText(renderer, pageText, layout.TotalBand.Right - 4 - TextWidth(pageText),
                layout.TotalBand.Y + 2, LightPaper);

        bool previousHovered = _shippingSummaryPointer is Point previousPoint
            && layout.Previous.Contains(previousPoint);
        DrawShippingSummaryIconButton(renderer, layout.Previous, ShippingSummaryAtlas.PagePrevious,
            layout.CanGoPrevious, previousHovered);
        bool nextHovered = _shippingSummaryPointer is Point nextPoint
            && layout.Next.Contains(nextPoint);
        DrawShippingSummaryIconButton(renderer, layout.Next, ShippingSummaryAtlas.PageNext,
            layout.CanGoNext, nextHovered);
        if (layout.HasBack)
        {
            bool backHovered = _shippingSummaryPointer is Point backPoint && layout.Back.Contains(backPoint);
            DrawShippingSummaryLabeledButton(renderer, layout.Back, ShippingSummaryAtlas.BackArrow,
                _interfaceText[TitleKey.ShippingSummaryBack], backHovered);
        }
        bool confirmHovered = _shippingSummaryPointer is Point confirmPoint
            && layout.Confirm.Contains(confirmPoint);
        DrawShippingSummaryLabeledButton(renderer, layout.Confirm, ShippingSummaryAtlas.ConfirmCheck,
            _interfaceText[TitleKey.ShippingSummaryConfirm], confirmHovered);

        if (_shippingSummaryPointer is Point tooltipPoint
            && layout.TotalBand.Contains(tooltipPoint) && detail && category is not null)
        {
            string shipmentDate = _interfaceText.Date(GameDate.FromDayIndex(report.ShipmentDate));
            MenuTooltip(renderer, tooltipPoint,
                string.Format(CultureInfo.InvariantCulture,
                    _interfaceText[TitleKey.ShippingSummaryShipmentDateFormat], shipmentDate),
                _interfaceText[category.Definition.LabelKey]);
        }
    }
}
