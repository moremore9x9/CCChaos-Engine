using System.Globalization;
using CCChaos.Engine.Rendering;
using CCChaos.Game.Calendar;
using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CCChaos.Game;

internal sealed record CommerceEntry(bool Buy, string ItemId, CropQuality Quality, long UnitPrice,
    int Available, int Limit, int InventoryCount)
{
    public bool SameIdentity(CommerceEntry other) =>
        Buy == other.Buy && Quality == other.Quality
        && string.Equals(ItemId, other.ItemId, StringComparison.Ordinal);
}

internal sealed class CommerceModal
{
    public required string CommerceId { get; init; }
    public List<CommerceEntry> Entries { get; } = [];
    public int SelectedIndex { get; set; }
    public int Quantity { get; set; } = 1;
    public int Page { get; set; }

    public CommerceEntry? Selected =>
        (uint)SelectedIndex < (uint)Entries.Count ? Entries[SelectedIndex] : null;
}

internal sealed partial class DemoGame
{
    private CommerceModal? _commerceModal;
    private CommerceMenuLayout _commerceLayout;
    private Point? _commercePointer;
    private string? _commerceFeedback;
    private bool _commerceFeedbackError;
    private string _economyHudText = string.Empty;
    private string _economyMenuText = string.Empty;

    private void ResetCommerceModalState()
    {
        _commerceModal = null;
        _commercePointer = null;
        _commerceFeedback = null;
        _commerceFeedbackError = false;
    }

    private bool TryOpenCommerce(string commerceId)
    {
        if (string.IsNullOrWhiteSpace(commerceId) || _commerceCatalog is null || _commerceState is null
            || _economyPricing is null || _farming is null || _shippingBin is null
            || !_commerceCatalog.TryGet(commerceId, out CommerceDefinition? definition) || definition is null)
            return false;
        if (_dialogue!.IsOpen || _uiState.IsMenuOpen || _uiState.IsSleepPromptOpen
            || _shippingSession is not null || _shippingSummary is not null || _chestSession is not null
            || _commerceModal is not null || _collapseBlocked || _playerCombat.Health.IsDefeated
            || _pendingAreaTransition.HasValue || _dayFade.BlocksGameplay || _developerPanel.IsOpen)
            return false;
        var modal = new CommerceModal { CommerceId = definition.Id };
        RefreshCommerceEntries(modal, null);
        _commerceModal = modal;
        _commerceLayout = new CommerceMenuLayout(_uiState.LogicalSize, modal.Entries.Count,
            modal.SelectedIndex, modal.Page);
        _commercePointer = null;
        _commerceFeedback = null;
        _commerceFeedbackError = false;
        ClosePlayerMenu();
        _audio!.PlayInteraction();
        return true;
    }

    private void CloseCommerceModal()
    {
        if (_commerceModal is null) return;
        ResetCommerceModalState();
        _audio!.PlayInteraction();
    }

    private void RefreshCommerceEntries(CommerceModal modal, CommerceEntry? selected)
    {
        CommerceDefinition definition = _commerceCatalog!.Get(modal.CommerceId);
        long ticks = _simulationClock.WorldTicks;
        long day = GameCalendar.DayIndex(ticks);
        var entries = new List<CommerceEntry>();
        CommerceKind kind = CommerceCatalog.KindOf(definition);
        if (kind == CommerceKind.Itinerant)
        {
            CommerceItinerantState? itinerant = _commerceState!.Itinerant;
            if (itinerant is not null && itinerant.CommerceId == definition.Id
                && itinerant.VisitDay == day)
            {
                foreach (CommerceItinerantOfferState offer in itinerant.Offers)
                    AddBuyEntry(entries, offer.ItemId, offer.UnitPrice, offer.RemainingStock,
                        offer.MaxPerTransaction);
            }
        }
        else
        {
            foreach (CommerceOfferDefinition offer in definition.Offers ?? [])
            {
                long unitPrice = _economyPricing!.GetBuyPrice(offer.ItemId, offer.PricePercent);
                int remaining = string.Equals(offer.StockRule, "infinite", StringComparison.Ordinal)
                    ? -1
                    : _commerceState!.RemainingShopStock(_commerceCatalog, definition.Id, offer.ItemId);
                AddBuyEntry(entries, offer.ItemId, unitPrice, remaining, offer.MaxPerTransaction);
            }
        }

        var sellGroups = new Dictionary<(string ItemId, CropQuality Quality), int>();
        foreach (InventorySlot slot in _farming!.Inventory.Slots)
        {
            if (slot.IsEmpty) continue;
            var key = (slot.ItemId!, slot.Quality);
            sellGroups.TryGetValue(key, out int count);
            sellGroups[key] = checked(count + slot.Quantity);
        }
        foreach (((string itemId, CropQuality quality), int count) in sellGroups
                     .OrderBy(pair => pair.Key.ItemId, StringComparer.Ordinal)
                     .ThenBy(pair => pair.Key.Quality))
        {
            if (!_farming.Items.TryGet(itemId, out ItemDefinition? item) || item is null) continue;
            if (!_economyPricing!.TryGetItemPrice(itemId, out EconomyItemPrice? price)
                || price is null || !price.Sellable) continue;
            if (quality != CropQuality.Normal && item.Category != ItemCategory.Produce) continue;
            CommerceAcceptDefinition? accept = CommerceService.FindAccept(definition, item);
            if (accept is null) continue;
            long unitPrice = _economyPricing.GetSellPrice(item.Category, itemId, quality,
                accept.PricePercent);
            entries.Add(new CommerceEntry(false, itemId, quality, unitPrice, count,
                accept.MaxPerTransaction, count));
        }

        modal.Entries.Clear();
        modal.Entries.AddRange(entries);
        int selectedIndex = -1;
        if (selected is not null)
            selectedIndex = entries.FindIndex(entry => entry.SameIdentity(selected));
        if (selectedIndex < 0 && modal.SelectedIndex >= 0)
            selectedIndex = Math.Min(modal.SelectedIndex, entries.Count - 1);
        modal.SelectedIndex = entries.Count == 0 ? -1 : Math.Max(0, selectedIndex);
        int maxPage = Math.Max(0, new CommerceMenuLayout(_uiState.LogicalSize, entries.Count,
            modal.SelectedIndex, modal.Page).PageCount - 1);
        modal.Page = Math.Clamp(modal.Page, 0, maxPage);
    }

    private void AddBuyEntry(List<CommerceEntry> entries, string itemId, long unitPrice,
        int remaining, int limit)
    {
        if (!_farming!.Items.TryGet(itemId, out ItemDefinition? item) || item is null
            || !_economyPricing!.TryGetItemPrice(itemId, out EconomyItemPrice? price)
            || price is null || !price.Buyable) return;
        int owned = 0;
        foreach (InventorySlot slot in _farming.Inventory.Slots)
            if (!slot.IsEmpty && string.Equals(slot.ItemId, itemId, StringComparison.Ordinal))
                owned = checked(owned + slot.Quantity);
        entries.Add(new CommerceEntry(true, itemId, CropQuality.Normal, unitPrice, remaining,
            limit, owned));
    }

    private int MaximumQuantity(CommerceEntry entry)
    {
        ItemDefinition item = _farming!.Items.Get(entry.ItemId);
        if (entry.Buy)
        {
            if (item.UsesSingleSlot) return 1;
            int maximum = entry.Available < 0 ? (entry.Limit > 0 ? entry.Limit : item.MaxStack)
                : Math.Min(entry.Available, entry.Limit > 0 ? entry.Limit : item.MaxStack);
            return Math.Clamp(maximum, 0, item.MaxStack);
        }
        int limit = entry.Limit > 0 ? Math.Min(entry.Limit, entry.InventoryCount) : entry.InventoryCount;
        return Math.Max(0, limit);
    }

    private void AdjustCommerceQuantity(CommerceModal modal, int delta)
    {
        CommerceEntry? entry = modal.Selected;
        if (entry is null) return;
        int maximum = MaximumQuantity(entry);
        if (maximum <= 0)
        {
            modal.Quantity = 1;
            return;
        }
        modal.Quantity = Math.Clamp(modal.Quantity + delta, 1, maximum);
    }

    private void ChangeCommercePage(CommerceModal modal, int page)
    {
        _commerceLayout = new CommerceMenuLayout(_uiState.LogicalSize, modal.Entries.Count,
            modal.SelectedIndex, modal.Page);
        int target = Math.Clamp(page, 0, _commerceLayout.PageCount - 1);
        if (target == _commerceLayout.CurrentPage) return;
        modal.Page = target;
        modal.SelectedIndex = _commerceLayout.SelectionForPage(target);
        modal.Quantity = 1;
        _commerceFeedback = null;
        _commerceFeedbackError = false;
        _commerceLayout = new CommerceMenuLayout(_uiState.LogicalSize, modal.Entries.Count,
            modal.SelectedIndex, modal.Page);
        _audio!.PlayInteraction();
    }

    private void SelectCommerceEntry(CommerceModal modal, int index)
    {
        if ((uint)index >= (uint)modal.Entries.Count) return;
        modal.SelectedIndex = index;
        modal.Quantity = 1;
        modal.Page = index / Math.Max(1, _commerceLayout.RowsPerPage);
        _commerceFeedback = null;
        _commerceFeedbackError = false;
        _audio!.PlayInteraction();
    }

    private void UpdateCommerce(GameTime gameTime)
    {
        if (_commerceModal is not { } modal) return;
        _simulationClock.Pause();
        _commerceLayout = new CommerceMenuLayout(_uiState.LogicalSize, modal.Entries.Count,
            modal.SelectedIndex, modal.Page);
        modal.Page = _commerceLayout.CurrentPage;
        Point? pointer = IsPresentationLayoutCurrent() && TryGetLogicalCursor(out Point cursor)
            ? cursor : null;
        _commercePointer = pointer;

        if (_input.IsPressed(DemoAction.ToggleMenu) || _input.IsPressed(DemoAction.CancelDialogue))
        {
            CloseCommerceModal();
            return;
        }
        int wheelSteps = _mouseSource.WheelDelta / 120;
        if (wheelSteps != 0 && _commerceLayout.PageCount > 1)
            ChangeCommercePage(modal, _commerceLayout.CurrentPage - wheelSteps);
        if (_input.IsPressed(DemoAction.HotbarNext) && _commerceLayout.CanGoNext)
            ChangeCommercePage(modal, _commerceLayout.CurrentPage + 1);
        else if (_input.IsPressed(DemoAction.HotbarPrevious) && _commerceLayout.CanGoPrevious)
            ChangeCommercePage(modal, _commerceLayout.CurrentPage - 1);
        if (_input.IsPressed(DemoAction.MoveUp) && modal.Entries.Count > 0)
            SelectCommerceEntry(modal, (modal.SelectedIndex + modal.Entries.Count) % modal.Entries.Count);
        else if (_input.IsPressed(DemoAction.MoveDown) && modal.Entries.Count > 0)
            SelectCommerceEntry(modal, (modal.SelectedIndex + 1) % modal.Entries.Count);

        if (pointer is Point point && _mouseSource.WasLeftPressed)
        {
            if (_commerceLayout.Close.Contains(point) || _commerceLayout.FooterClose.Contains(point))
            {
                CloseCommerceModal();
                return;
            }
            if (_commerceLayout.CanGoPrevious && _commerceLayout.Previous.Contains(point))
                ChangeCommercePage(modal, _commerceLayout.CurrentPage - 1);
            else if (_commerceLayout.CanGoNext && _commerceLayout.Next.Contains(point))
                ChangeCommercePage(modal, _commerceLayout.CurrentPage + 1);
            else if (_commerceLayout.Minus.Contains(point)) AdjustCommerceQuantity(modal, -1);
            else if (_commerceLayout.Plus.Contains(point)) AdjustCommerceQuantity(modal, 1);
            else if (_commerceLayout.Action.Contains(point)) ExecuteCommerceAction(modal);
            else
            {
                int entry = _commerceLayout.EntryAt(point);
                if (entry >= 0) SelectCommerceEntry(modal, entry);
            }
            _commerceLayout = new CommerceMenuLayout(_uiState.LogicalSize, modal.Entries.Count,
                modal.SelectedIndex, modal.Page);
            return;
        }
        if (_input.IsPressed(DemoAction.CheckAction)) ExecuteCommerceAction(modal);
    }

    private void ExecuteCommerceAction(CommerceModal modal)
    {
        CommerceEntry? entry = modal.Selected;
        if (entry is null)
        {
            _commerceFeedback = _interfaceText[TitleKey.CommerceErrorNotOffered];
            _commerceFeedbackError = true;
            return;
        }
        long ticks = _simulationClock.WorldTicks;
        Wallet? updatedWallet;
        CommerceState? updatedState;
        CommerceResult result = entry.Buy
            ? CommerceService.TryBuy(_commerceCatalog!, _farming!.Items, _economyPricing!,
                modal.CommerceId, entry.ItemId, modal.Quantity, ticks, _farming.Inventory, _wallet,
                _commerceState!, out updatedWallet, out updatedState)
            : CommerceService.TrySell(_commerceCatalog!, _farming!.Items, _economyPricing!,
                modal.CommerceId, entry.ItemId, modal.Quantity, entry.Quality, ticks,
                _farming.Inventory, _wallet, _commerceState!, out updatedWallet, out updatedState);
        if (!result.Succeeded || updatedWallet is null || updatedState is null)
        {
            _commerceFeedback = _interfaceText[CommerceFailureKey(result.Failure)];
            _commerceFeedbackError = true;
            return;
        }
        _wallet = updatedWallet;
        _commerceState = updatedState;
        _uiState.RefreshInventory(_farming.Inventory, _farming.Items);
        string name = CommerceItemName(entry);
        TitleKey feedbackKey = entry.Buy
            ? TitleKey.CommerceFeedbackBoughtFormat
            : TitleKey.CommerceFeedbackSoldFormat;
        _commerceFeedback = string.Format(CultureInfo.InvariantCulture, _interfaceText[feedbackKey],
            name, modal.Quantity, result.TotalPrice);
        _commerceFeedbackError = false;
        modal.Quantity = 1;
        RefreshCommerceEntries(modal, entry);
        RefreshEconomyHud();
        _audio!.PlayInteraction();
    }

    private static TitleKey CommerceFailureKey(CommerceFailure failure) => failure switch
    {
        CommerceFailure.UnknownCommerce => TitleKey.CommerceErrorUnknownCommerce,
        CommerceFailure.ClosedDay => TitleKey.CommerceErrorClosedDay,
        CommerceFailure.ClosedSeason => TitleKey.CommerceErrorClosedSeason,
        CommerceFailure.ClosedYear => TitleKey.CommerceErrorClosedYear,
        CommerceFailure.ClosedSchedule => TitleKey.CommerceErrorClosedSchedule,
        CommerceFailure.Locked => TitleKey.CommerceErrorLocked,
        CommerceFailure.InvalidItem => TitleKey.CommerceErrorInvalidItem,
        CommerceFailure.NotOffered => TitleKey.CommerceErrorNotOffered,
        CommerceFailure.NotAccepted => TitleKey.CommerceErrorNotAccepted,
        CommerceFailure.InvalidQuantity => TitleKey.CommerceErrorInvalidQuantity,
        CommerceFailure.InvalidQuality => TitleKey.CommerceErrorInvalidQuality,
        CommerceFailure.LimitExceeded => TitleKey.CommerceErrorLimitExceeded,
        CommerceFailure.OutOfStock => TitleKey.CommerceErrorOutOfStock,
        CommerceFailure.InsufficientGold => TitleKey.CommerceErrorInsufficientGold,
        CommerceFailure.InsufficientItems => TitleKey.CommerceErrorInsufficientItems,
        CommerceFailure.InsufficientSpace => TitleKey.CommerceErrorInsufficientSpace,
        CommerceFailure.GoldLimitExceeded => TitleKey.CommerceErrorGoldLimitExceeded,
        CommerceFailure.AlreadyOwned => TitleKey.CommerceErrorAlreadyOwned,
        CommerceFailure.Duplicate => TitleKey.CommerceErrorDuplicate,
        CommerceFailure.StaleState => TitleKey.CommerceErrorStaleState,
        _ => TitleKey.CommerceErrorInvalidState,
    };

    private string CommerceQualitySuffix(CropQuality quality)
    {
        TitleKey? key = quality switch
        {
            CropQuality.Silver => TitleKey.QualitySilver,
            CropQuality.Gold => TitleKey.QualityGold,
            CropQuality.Iridium => TitleKey.QualityIridium,
            _ => null,
        };
        return key is TitleKey label
            ? string.Format(CultureInfo.InvariantCulture, _interfaceText[TitleKey.QualitySuffixFormat],
                _interfaceText[label])
            : string.Empty;
    }

    private string CommerceItemName(CommerceEntry entry)
    {
        ItemDefinition item = _farming!.Items.Get(entry.ItemId);
        return ItemName(item) + CommerceQualitySuffix(entry.Quality);
    }

    private TitleKey CommerceCategoryDescription(ItemCategory category) => category switch
    {
        ItemCategory.Tool => TitleKey.MenuToolDescription,
        ItemCategory.Seed => TitleKey.MenuSeedDescription,
        ItemCategory.Produce => TitleKey.MenuProduceDescription,
        ItemCategory.Weapon => TitleKey.MenuWeaponDescription,
        _ => TitleKey.MenuProduceDescription,
    };

    private bool HasCurrentItinerantOffer(CommerceDefinition definition)
    {
        if (CommerceCatalog.KindOf(definition) != CommerceKind.Itinerant) return false;
        CommerceItinerantState? itinerant = _commerceState?.Itinerant;
        return itinerant is not null && itinerant.CommerceId == definition.Id
            && itinerant.VisitDay == GameCalendar.DayIndex(_simulationClock.WorldTicks)
            && itinerant.Offers.Length > 0;
    }

    private TitleKey CommerceStatusKey(CommerceDefinition definition)
    {
        CommerceAvailability availability = CommerceCatalog.EvaluateAvailability(definition,
            _commerceState!, _simulationClock.WorldTicks);
        if (availability == CommerceAvailability.Open
            && CommerceCatalog.KindOf(definition) == CommerceKind.Itinerant
            && !HasCurrentItinerantOffer(definition))
            return TitleKey.CommerceStatusNoOffer;
        return availability switch
        {
            CommerceAvailability.Open => TitleKey.CommerceStatusOpen,
            CommerceAvailability.Locked => TitleKey.CommerceStatusLocked,
            CommerceAvailability.ClosedDay => TitleKey.CommerceStatusClosedDay,
            CommerceAvailability.ClosedSeason => TitleKey.CommerceStatusClosedSeason,
            CommerceAvailability.ClosedYear => TitleKey.CommerceStatusClosedYear,
            _ => TitleKey.CommerceStatusClosedSchedule,
        };
    }

    private void DrawCommerce(SpriteRenderer renderer)
    {
        if (_commerceModal is not { } modal) return;
        CommerceDefinition definition = _commerceCatalog!.Get(modal.CommerceId);
        var layout = new CommerceMenuLayout(_uiState.LogicalSize, modal.Entries.Count,
            modal.SelectedIndex, modal.Page);
        renderer.DrawRectangle(_uiState.LogicalBounds, Color.Black * .42f);
        MenuFrame(renderer, layout.Panel, Paper, false);
        MenuText(renderer, definition.Name, layout.Panel.X + 10, layout.Panel.Y + 7);
        bool closeHovered = _commercePointer is Point closePoint && layout.Close.Contains(closePoint);
        MenuFrame(renderer, layout.Close,
            closeHovered ? new Color(235, 136, 102) : new Color(186, 99, 71), true);
        CenterMenuText(renderer, "X", layout.Close, LightPaper);

        MenuText(renderer, _interfaceText[CommerceStatusKey(definition)], layout.Status.X,
            layout.Status.Y, CommerceStatusKey(definition) == TitleKey.CommerceStatusOpen
                ? new Color(58, 121, 72) : MutedInk);
        if (layout.PageCount > 1)
        {
            string page = string.Format(CultureInfo.InvariantCulture,
                _interfaceText[TitleKey.CommercePageFormat], layout.CurrentPage + 1, layout.PageCount);
            MenuText(renderer, page, layout.Panel.Right - TextWidth(page) - 10, layout.Status.Y,
                MutedInk);
        }

        for (int visible = 0; visible < layout.VisibleEntries; visible++)
        {
            int index = layout.FirstEntry + visible;
            CommerceEntry entry = modal.Entries[index];
            Rectangle row = layout.Row(visible);
            bool hovered = _commercePointer is Point rowPoint && row.Contains(rowPoint);
            bool selected = index == modal.SelectedIndex;
            if (selected || hovered)
                renderer.DrawRectangle(row, selected ? LightPaper : TintPaper);
            if (selected)
                renderer.DrawRectangle(new Rectangle(row.X, row.Y, 2, row.Height), GoldEdge);
            TitleKey tag = entry.Buy ? TitleKey.CommerceBuy : TitleKey.CommerceSell;
            string left = $"{_interfaceText[tag]}: {CommerceItemName(entry)}";
            string right = string.Format(CultureInfo.InvariantCulture,
                _interfaceText[TitleKey.CommerceUnitPriceFormat], entry.UnitPrice);
            left = FitSingleLine(left, Math.Max(8, row.Width - TextWidth(right) - 10));
            MenuText(renderer, left, row.X + 4, row.Y + 1, Ink);
            MenuText(renderer, right, row.Right - TextWidth(right) - 2, row.Y + 1, Ink);
        }
        if (modal.Entries.Count == 0)
            MenuText(renderer, _interfaceText[TitleKey.CommerceErrorNotOffered], layout.Panel.X + 12,
                layout.Panel.Y + 38, MutedInk);

        CommerceEntry? selectedEntry = modal.Selected;
        if (selectedEntry is not null)
        {
            string detailName = CommerceItemName(selectedEntry);
            string stockValue = selectedEntry.Buy
                ? selectedEntry.Available < 0
                    ? _interfaceText[TitleKey.CommerceInfinite]
                    : selectedEntry.Available == 0
                        ? _interfaceText[TitleKey.CommerceOutOfStock]
                        : selectedEntry.Available.ToString(CultureInfo.InvariantCulture)
                : selectedEntry.InventoryCount.ToString(CultureInfo.InvariantCulture);
            string stock = string.Format(CultureInfo.InvariantCulture,
                _interfaceText[selectedEntry.Buy ? TitleKey.CommerceStockFormat
                    : TitleKey.CommerceAvailableFormat], stockValue);
            string limit = selectedEntry.Limit > 0
                ? string.Format(CultureInfo.InvariantCulture, _interfaceText[TitleKey.CommerceLimitFormat],
                    selectedEntry.Limit)
                : _interfaceText[TitleKey.CommerceNoLimit];
            string detailOne = FitSingleLine($"{detailName} | {stock} | {limit}",
                Math.Max(8, layout.Panel.Width - 20));
            MenuText(renderer, detailOne, layout.DetailFirst.X, layout.DetailFirst.Y, Ink);
            Int128 wideTotal = (Int128)selectedEntry.UnitPrice * modal.Quantity;
            long total = wideTotal > EconomyPricing.MaximumGold
                ? EconomyPricing.MaximumGold : (long)wideTotal;
            string detailTwo = string.Format(CultureInfo.InvariantCulture,
                _interfaceText[TitleKey.CommerceDetailPriceFormat], selectedEntry.UnitPrice,
                total, modal.Quantity);
            MenuText(renderer, FitSingleLine(detailTwo, Math.Max(8, layout.Panel.Width - 20)),
                layout.DetailSecond.X, layout.DetailSecond.Y, Ink);
        }

        bool controlsEnabled = selectedEntry is not null;
        for (int button = 0; button < 3; button++)
        {
            Rectangle rectangle = button switch
            {
                0 => layout.Minus,
                1 => layout.Quantity,
                _ => layout.Plus,
            };
            bool hovered = _commercePointer is Point buttonPoint && rectangle.Contains(buttonPoint);
            bool isAdjust = button != 1;
            MenuFrame(renderer, rectangle,
                !isAdjust ? TintPaper : !controlsEnabled ? DarkPaper : hovered ? LightPaper : TintPaper,
                false);
            string label = button == 0 ? "-" : button == 1
                ? modal.Quantity.ToString(CultureInfo.InvariantCulture) : "+";
            CenterMenuText(renderer, label, rectangle, controlsEnabled || !isAdjust ? Ink : MutedInk);
        }
        bool actionHovered = _commercePointer is Point actionPoint && layout.Action.Contains(actionPoint);
        MenuFrame(renderer, layout.Action, actionHovered ? LightPaper : TintPaper, true);
        TitleKey actionKey = selectedEntry is null ? TitleKey.CommerceClose
            : selectedEntry.Buy ? TitleKey.CommerceBuy : TitleKey.CommerceSell;
        CenterMenuText(renderer, _interfaceText[actionKey], layout.Action, Ink);

        string feedback = _commerceFeedback ?? _interfaceText[TitleKey.CommerceHelp];
        MenuText(renderer, FitSingleLine(feedback, Math.Max(8, layout.Panel.Width - 20)),
            layout.Feedback.X, layout.Feedback.Y,
            _commerceFeedback is not null && _commerceFeedbackError
                ? new Color(151, 66, 52) : MutedInk);

        bool previousHovered = _commercePointer is Point previousPoint
            && layout.Previous.Contains(previousPoint);
        MenuFrame(renderer, layout.Previous,
            !layout.CanGoPrevious ? DarkPaper : previousHovered ? LightPaper : TintPaper, false);
        CenterMenuText(renderer, _interfaceText[TitleKey.ShippingPrevious], layout.Previous,
            layout.CanGoPrevious ? Ink : MutedInk);
        bool nextHovered = _commercePointer is Point nextPoint && layout.Next.Contains(nextPoint);
        MenuFrame(renderer, layout.Next,
            !layout.CanGoNext ? DarkPaper : nextHovered ? LightPaper : TintPaper, false);
        CenterMenuText(renderer, _interfaceText[TitleKey.ShippingNext], layout.Next,
            layout.CanGoNext ? Ink : MutedInk);
        bool footerHovered = _commercePointer is Point footerPoint
            && layout.FooterClose.Contains(footerPoint);
        MenuFrame(renderer, layout.FooterClose, footerHovered ? LightPaper : TintPaper, false);
        CenterMenuText(renderer, _interfaceText[TitleKey.CommerceClose], layout.FooterClose, Ink);

        if (_commercePointer is Point tooltipPoint && selectedEntry is not null
            && layout.Action.Contains(tooltipPoint) is false)
        {
            int hoveredIndex = layout.EntryAt(tooltipPoint);
            if (hoveredIndex >= 0 && (uint)hoveredIndex < (uint)modal.Entries.Count)
            {
                CommerceEntry hovered = modal.Entries[hoveredIndex];
                ItemDefinition item = _farming!.Items.Get(hovered.ItemId);
                string stockValue = hovered.Buy
                    ? hovered.Available < 0
                        ? _interfaceText[TitleKey.CommerceInfinite]
                        : hovered.Available == 0
                            ? _interfaceText[TitleKey.CommerceOutOfStock]
                            : hovered.Available.ToString(CultureInfo.InvariantCulture)
                    : hovered.InventoryCount.ToString(CultureInfo.InvariantCulture);
                string stock = string.Format(CultureInfo.InvariantCulture,
                    _interfaceText[hovered.Buy ? TitleKey.CommerceStockFormat
                        : TitleKey.CommerceAvailableFormat], stockValue);
                MenuTooltip(renderer, tooltipPoint, CommerceItemName(hovered),
                    _interfaceText[CommerceCategoryDescription(item.Category)], stock);
            }
        }
    }

    private void RefreshEconomyHud()
    {
        if (_interfaceText is null || _wallet is null) return;
        _economyHudText = string.Format(CultureInfo.InvariantCulture,
            _interfaceText[TitleKey.EconomyHudFormat], _wallet.Gold);
        _economyMenuText = string.Format(CultureInfo.InvariantCulture,
            _interfaceText[TitleKey.MenuFundsFormat], _wallet.Gold);
    }

    private void DrawEconomyHud(SpriteRenderer renderer, DemoHudLayout hud)
    {
        if (string.IsNullOrEmpty(_economyHudText)) return;
        SpriteFont font = _font!;
        int width = (int)MathF.Ceiling(font.MeasureString(_economyHudText).X);
        Rectangle bounds = hud.GetPlayerGoldBounds(width);
        renderer.DrawRectangle(bounds, new Color(0, 0, 0, 210));
        renderer.DrawText(font, _economyHudText,
            new Vector2(bounds.X + DemoHudLayout.GoldPaddingX,
                bounds.Y + DemoHudLayout.GoldPaddingY), Color.White);
    }
}
