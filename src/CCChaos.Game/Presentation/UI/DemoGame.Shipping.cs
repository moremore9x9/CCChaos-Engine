using System.Globalization;
using CCChaos.Engine.Containers;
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
    private int _shippingSummaryPage;
    private Point? _shippingSummaryPointer;

    private void InitializeShipping(ItemCatalog catalog)
    {
        _shippingBin = ShippingBin.Create(catalog);
        _shippingSession = null;
        _shippingPointer = null;
        _shippingFeedback = null;
        _shippingSummary = null;
        _shippingSummaryPage = 0;
        _shippingSummaryPointer = null;
    }

    private void ResetShippingModalState()
    {
        _shippingSession = null;
        _shippingPointer = null;
        _shippingFeedback = null;
        _shippingSummaryPage = 0;
        _shippingSummaryPointer = null;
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
            || _shippingSession is not null || _shippingSummary is not null
            || _chestSession is not null || _collapseBlocked || _playerCombat.Health.IsDefeated
            || _pendingAreaTransition.HasValue || _dayFade.BlocksGameplay) return false;
        long ticks = _simulationClock.WorldTicks;
        _shippingSession = new ShippingSession(_shippingBin, _farming.Inventory,
            _farming.Items, _economyPricing, GameCalendar.DayIndex(ticks), ticks, _wallet);
        _shippingLayout = new ShippingMenuLayout(_uiState.LogicalSize);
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
        _shippingLayout = new ShippingMenuLayout(_uiState.LogicalSize);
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
                && _farming!.Items.Get(entry.ItemId!).Category != ItemCategory.Produce))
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
        _shippingLayout = new ShippingMenuLayout(_uiState.LogicalSize);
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
        for (int i = 0; i < Inventory.SlotCount; i++)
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
        if (_shippingSummary is null) return;
        _simulationClock.Pause();
        Point? pointer = IsPresentationLayoutCurrent() && TryGetLogicalCursor(out Point cursor)
            ? cursor : null;
        _shippingSummaryPointer = pointer;
        ShippingSummaryLayout layout = new(_uiState.LogicalSize, _shippingSummary.Items.Length,
            _shippingSummaryPage);
        _shippingSummaryPage = layout.CurrentPage;

        bool dismiss = _input.IsPressed(DemoAction.ToggleMenu)
            || _input.IsPressed(DemoAction.CancelDialogue)
            || _input.IsPressed(DemoAction.CheckAction)
            || _input.IsPressed(DemoAction.AdvanceDialogue)
            || _input.IsPressed(DemoAction.UseTool);
        int wheelSteps = _mouseSource.WheelDelta / 120;
        if (!dismiss && wheelSteps != 0 && layout.PageCount > 1)
        {
            _shippingSummaryPage = Math.Clamp(layout.CurrentPage - wheelSteps, 0, layout.PageCount - 1);
            layout = new ShippingSummaryLayout(_uiState.LogicalSize, _shippingSummary.Items.Length,
                _shippingSummaryPage);
        }
        if (!dismiss && _input.IsPressed(DemoAction.HotbarNext)
            && layout.CanGoNext)
        {
            _shippingSummaryPage++;
            layout = new ShippingSummaryLayout(_uiState.LogicalSize, _shippingSummary.Items.Length,
                _shippingSummaryPage);
        }
        else if (!dismiss && _input.IsPressed(DemoAction.HotbarPrevious)
            && layout.CanGoPrevious)
        {
            _shippingSummaryPage--;
            layout = new ShippingSummaryLayout(_uiState.LogicalSize, _shippingSummary.Items.Length,
                _shippingSummaryPage);
        }
        if (!dismiss && pointer is Point point && _mouseSource.WasLeftPressed)
        {
            if (layout.Close.Contains(point) || layout.FooterClose.Contains(point)) dismiss = true;
            else if (layout.CanGoPrevious && layout.Previous.Contains(point)) _shippingSummaryPage--;
            else if (layout.CanGoNext && layout.Next.Contains(point)) _shippingSummaryPage++;
        }
        if (!dismiss) return;

        _shippingSummary = null;
        _shippingSummaryPointer = null;
        _shippingSummaryPage = 0;
        _audio!.PlayInteraction();
    }



    private string ShippingQualitySuffix(CropQuality quality) => CommerceQualitySuffix(quality);

    private void DrawShippingSummary(SpriteRenderer renderer)
    {
        if (_shippingSummary is null) return;
        ShippingSummarySaveData summary = _shippingSummary;
        var layout = new ShippingSummaryLayout(_uiState.LogicalSize, summary.Items.Length,
            _shippingSummaryPage);
        if (layout.CurrentPage != _shippingSummaryPage)
        {
            _shippingSummaryPage = layout.CurrentPage;
            layout = new ShippingSummaryLayout(_uiState.LogicalSize, summary.Items.Length,
                _shippingSummaryPage);
        }
        renderer.DrawRectangle(_uiState.LogicalBounds, Color.Black * .42f);
        MenuFrame(renderer, layout.Panel, Paper, false);
        MenuText(renderer, _interfaceText[TitleKey.ShippingSummaryTitle], layout.Panel.X + 10,
            layout.Panel.Y + 7);
        string day = string.Format(CultureInfo.InvariantCulture,
            _interfaceText[TitleKey.ShippingSummaryDayFormat], summary.Day);
        MenuText(renderer, day, layout.Panel.Right - TextWidth(day) - 28, layout.Panel.Y + 7,
            MutedInk);
        bool closeHovered = _shippingSummaryPointer is Point headerPoint
            && layout.Close.Contains(headerPoint);
        MenuFrame(renderer, layout.Close,
            closeHovered ? new Color(235, 136, 102) : new Color(186, 99, 71), true);
        CenterMenuText(renderer, "X", layout.Close, LightPaper);

        for (int visible = 0; visible < layout.VisibleLines; visible++)
        {
            ShippingSummaryLineSaveData line = summary.Items[layout.FirstLine + visible];
            Rectangle row = layout.Row(visible);
            bool hovered = _shippingSummaryPointer is Point pointer && row.Contains(pointer);
            if (hovered) renderer.DrawRectangle(row, LightPaper);
            string name = ItemName(_farming!.Items.Get(line.ItemId)) + ShippingQualitySuffix(line.Quality);
            string left = $"{name} x{line.Quantity}";
            string right = string.Format(CultureInfo.InvariantCulture,
                _interfaceText[TitleKey.ShippingSummaryUnitFormat], line.UnitPrice, line.TotalPrice);
            MenuText(renderer, FitSingleLine(left, Math.Max(8, row.Width - TextWidth(right) - 6)),
                row.X + 2, row.Y, Ink);
            MenuText(renderer, right, row.Right - TextWidth(right) - 2, row.Y, Ink);
        }

        string shipment = string.Format(CultureInfo.InvariantCulture,
            _interfaceText[TitleKey.ShippingSummaryShipmentFormat], summary.TotalGold);
        MenuText(renderer, FitSingleLine(shipment, Math.Max(8, layout.Panel.Width - 20)),
            layout.SummaryFirst.X, layout.SummaryFirst.Y, Ink);
        if (summary.BalanceBefore is long before && summary.BalanceAfter is long after)
        {
            string balance = string.Format(CultureInfo.InvariantCulture,
                _interfaceText[TitleKey.ShippingSummaryBalanceFormat], before, after);
            MenuText(renderer, balance, layout.Panel.Right - TextWidth(balance) - 10,
                layout.SummaryFirst.Y, Ink);
        }
        if (summary.DirectSaleGold is long directSales)
        {
            string direct = string.Format(CultureInfo.InvariantCulture,
                _interfaceText[TitleKey.ShippingSummaryDirectSalesFormat], directSales);
            MenuText(renderer, FitSingleLine(direct, Math.Max(8, layout.Panel.Width - 88)),
                layout.SummarySecond.X, layout.SummarySecond.Y, Ink);
        }
        if (layout.PageCount > 1)
        {
            string page = string.Format(CultureInfo.InvariantCulture,
                _interfaceText[TitleKey.ShippingPageFormat], layout.CurrentPage + 1,
                layout.PageCount);
            MenuText(renderer, page, layout.Panel.Right - TextWidth(page) - 10,
                layout.SummarySecond.Y, MutedInk);
        }

        bool previousHovered = _shippingSummaryPointer is Point previousPoint
            && layout.Previous.Contains(previousPoint);
        MenuFrame(renderer, layout.Previous,
            !layout.CanGoPrevious ? DarkPaper : previousHovered ? LightPaper : TintPaper, false);
        CenterMenuText(renderer, _interfaceText[TitleKey.ShippingPrevious], layout.Previous,
            layout.CanGoPrevious ? Ink : MutedInk);
        bool nextHovered = _shippingSummaryPointer is Point nextPoint
            && layout.Next.Contains(nextPoint);
        MenuFrame(renderer, layout.Next,
            !layout.CanGoNext ? DarkPaper : nextHovered ? LightPaper : TintPaper, false);
        CenterMenuText(renderer, _interfaceText[TitleKey.ShippingNext], layout.Next,
            layout.CanGoNext ? Ink : MutedInk);
        bool footerHovered = _shippingSummaryPointer is Point footerPoint
            && layout.FooterClose.Contains(footerPoint);
        MenuFrame(renderer, layout.FooterClose, footerHovered ? LightPaper : TintPaper, false);
        CenterMenuText(renderer, _interfaceText[TitleKey.ShippingClose], layout.FooterClose, Ink);
    }
}
