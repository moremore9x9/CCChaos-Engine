using System.Globalization;
using CCChaos.Engine.Containers;
using CCChaos.Engine.Rendering;
using CCChaos.Game.Calendar;
using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CCChaos.Game;

internal sealed record CommerceEntry(string ItemId, CropQuality Quality, long UnitPrice)
{
    public bool SameIdentity(CommerceEntry other) =>
        Quality == other.Quality
        && string.Equals(ItemId, other.ItemId, StringComparison.Ordinal);
}

internal sealed class CommerceModal
{
    public required string CommerceId { get; init; }
    public List<CommerceEntry> Entries { get; } = [];
    public int SelectedIndex { get; set; }
    public int ScrollOffset { get; set; }

    public CommerceEntry? Selected =>
        (uint)SelectedIndex < (uint)Entries.Count ? Entries[SelectedIndex] : null;
}

internal sealed partial class DemoGame
{
    private CommerceModal? _commerceModal;
    private CommerceSession? _commerceSession;
    private readonly CommerceInputGuard _commerceGuard = new();
    private CommerceMenuLayout _commerceLayout;
    private Point? _commercePointer;
    private string? _commerceFeedback;
    private bool _commerceFeedbackError;
    private string _economyHudText = string.Empty;
    private string _economyMenuText = string.Empty;
    private bool _commerceScrollDragging;
    private int _commerceScrollGrabOffset;
    private CommerceBuyRepeat _commerceBuyRepeat;

    private void ResetCommerceModalState()
    {
        _commerceModal = null;
        _commerceSession = null;
        _commerceGuard.Reset();
        _commercePointer = null;
        _commerceFeedback = null;
        _commerceFeedbackError = false;
        _commerceScrollDragging = false;
        _commerceScrollGrabOffset = 0;
        _commerceBuyRepeat.Reset();
    }

    private bool TryOpenCommerce(string commerceId)
    {
        if (string.IsNullOrWhiteSpace(commerceId) || _commerceCatalog is null || _commerceState is null
            || _economyPricing is null || _farming is null || _shippingBin is null
            || !_commerceCatalog.TryGet(commerceId, out CommerceDefinition? definition) || definition is null)
            return false;
        if (_dialogue!.IsOpen || _uiState.IsMenuOpen || _uiState.IsSleepPromptOpen
            || _shippingSession is not null || HasPendingShippingSummary || _chestSession is not null
            || _commerceModal is not null || _collapseBlocked || _playerCombat.Health.IsDefeated
            || _pendingAreaTransition.HasValue || _dayFade.BlocksGameplay || _developerPanel.IsOpen)
            return false;
        _commerceSession = new CommerceSession(_farming.Inventory, _farming.Items);
        _commerceGuard.Reset();
        var modal = new CommerceModal { CommerceId = definition.Id };
        RefreshCommerceEntries(modal, null);
        _commerceModal = modal;
        _commerceScrollDragging = false;
        _commerceScrollGrabOffset = 0;
        _commerceBuyRepeat.Reset();
        _commerceLayout = new CommerceMenuLayout(_uiState.LogicalSize, modal.Entries.Count,
            modal.SelectedIndex, modal.ScrollOffset, _farming.Inventory.Slots.Count);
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

    private bool TryCloseCommerceModal()
    {
        if (_commerceModal is null) return true;
        if (_commerceSession is { IsHolding: true } session && !session.Resolve())
        {
            _commerceFeedback = _interfaceText[TitleKey.CommerceHeldReturnBlocked];
            _commerceFeedbackError = true;
            return false;
        }
        CloseCommerceModal();
        return true;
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
                    AddBuyEntry(entries, offer.ItemId, offer.UnitPrice, offer.RemainingStock);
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
                AddBuyEntry(entries, offer.ItemId, unitPrice, remaining);
            }
        }

        modal.Entries.Clear();
        modal.Entries.AddRange(entries);
        int selectedIndex = -1;
        if (selected is not null)
            selectedIndex = entries.FindIndex(entry => entry.SameIdentity(selected));
        if (selectedIndex < 0 && modal.SelectedIndex >= 0)
            selectedIndex = Math.Min(modal.SelectedIndex, entries.Count - 1);
        modal.SelectedIndex = entries.Count == 0 ? -1 : Math.Max(0, selectedIndex);
        if (modal.SelectedIndex < 0) modal.ScrollOffset = 0;
        var probe = new CommerceMenuLayout(_uiState.LogicalSize, entries.Count,
            modal.SelectedIndex, modal.ScrollOffset, _farming!.Inventory.Slots.Count);
        if (modal.SelectedIndex >= 0)
        {
            if (modal.SelectedIndex < probe.FirstEntry) modal.ScrollOffset = modal.SelectedIndex;
            else if (modal.SelectedIndex >= probe.FirstEntry + probe.VisibleRows)
                modal.ScrollOffset = modal.SelectedIndex - probe.VisibleRows + 1;
        }
        modal.ScrollOffset = new CommerceMenuLayout(_uiState.LogicalSize, entries.Count,
            modal.SelectedIndex, modal.ScrollOffset, _farming!.Inventory.Slots.Count).CurrentScroll;
    }

    private void AddBuyEntry(List<CommerceEntry> entries, string itemId, long unitPrice,
        int remaining)
    {
        if (remaining == 0) return;
        if (!_farming!.Items.TryGet(itemId, out ItemDefinition? item) || item is null
            || !_economyPricing!.TryGetItemPrice(itemId, out EconomyItemPrice? price)
            || price is null || !price.Buyable) return;
        if (item.IsBackpack && CommerceService.IsBackpackOwned(_farming.Inventory, itemId)) return;
        entries.Add(new CommerceEntry(itemId, CropQuality.Normal, unitPrice));
    }

    private CommerceMenuLayout BuildCommerceLayout(CommerceModal modal) =>
        new(_uiState.LogicalSize, modal.Entries.Count, modal.SelectedIndex,
            modal.ScrollOffset, _farming!.Inventory.Slots.Count);

    private void SetCommerceScroll(CommerceModal modal, int offset)
    {
        CommerceMenuLayout layout = BuildCommerceLayout(modal);
        int target = Math.Clamp(offset, 0, layout.MaxScroll);
        if (target == layout.CurrentScroll)
        {
            modal.ScrollOffset = target;
            return;
        }
        modal.ScrollOffset = target;
        if (modal.Entries.Count > 0)
        {
            if (modal.SelectedIndex < 0) modal.SelectedIndex = target;
            else if (modal.SelectedIndex < target) modal.SelectedIndex = target;
            else if (modal.SelectedIndex >= target + layout.VisibleRows)
                modal.SelectedIndex = target + layout.VisibleRows - 1;
            modal.SelectedIndex = Math.Min(modal.SelectedIndex, modal.Entries.Count - 1);
        }
        _commerceFeedback = null;
        _commerceFeedbackError = false;
        _commerceLayout = BuildCommerceLayout(modal);
        _audio!.PlayInteraction();
    }

    private void MoveCommerceSelection(CommerceModal modal, int delta)
    {
        if (modal.Entries.Count == 0) return;
        int current = modal.SelectedIndex < 0 ? 0 : modal.SelectedIndex;
        int target = Math.Clamp(current + delta, 0, modal.Entries.Count - 1);
        if (target != modal.SelectedIndex) SelectCommerceEntry(modal, target);
    }

    private void SelectCommerceEntry(CommerceModal modal, int index, bool playSound = true)
    {
        if ((uint)index >= (uint)modal.Entries.Count) return;
        modal.SelectedIndex = index;
        CommerceMenuLayout layout = BuildCommerceLayout(modal);
        if (index < layout.FirstEntry) modal.ScrollOffset = index;
        else if (index >= layout.FirstEntry + layout.VisibleRows)
            modal.ScrollOffset = index - layout.VisibleRows + 1;
        modal.ScrollOffset = BuildCommerceLayout(modal).CurrentScroll;
        _commerceFeedback = null;
        _commerceFeedbackError = false;
        _commerceLayout = BuildCommerceLayout(modal);
        if (playSound) _audio!.PlayInteraction();
    }

    private void UpdateCommerce(GameTime gameTime)
    {
        if (_commerceModal is not { } modal) return;
        _commerceGuard.Advance(gameTime.ElapsedGameTime);
        _simulationClock.Pause();
        _commerceLayout = BuildCommerceLayout(modal);
        modal.ScrollOffset = _commerceLayout.CurrentScroll;
        Point? pointer = IsPresentationLayoutCurrent() && TryGetLogicalCursor(out Point cursor)
            ? cursor : null;
        _commercePointer = pointer;

        if (_input.IsPressed(DemoAction.ToggleMenu) || _input.IsPressed(DemoAction.CancelDialogue))
        {
            _ = TryCloseCommerceModal();
            return;
        }
        _commerceLayout = BuildCommerceLayout(modal);

        if (_commerceScrollDragging)
        {
            if (!_mouseSource.IsLeftDown)
            {
                _commerceScrollDragging = false;
                _commerceScrollGrabOffset = 0;
            }
            else if (_commercePointer is Point dragPoint)
            {
                int targetScroll = _commerceLayout.ScrollForThumbTop(
                    dragPoint.Y - _commerceScrollGrabOffset);
                SetCommerceScroll(modal, targetScroll);
                _commerceLayout = BuildCommerceLayout(modal);
                return;
            }
            else return;
        }

        int wheelSteps = _mouseSource.WheelDelta / 120;
        if (wheelSteps != 0) MoveCommerceSelection(modal, -wheelSteps);
        if (_input.IsPressed(DemoAction.HotbarNext)) MoveCommerceSelection(modal, 1);
        else if (_input.IsPressed(DemoAction.HotbarPrevious)) MoveCommerceSelection(modal, -1);
        if (_input.IsPressed(DemoAction.MoveUp)) MoveCommerceSelection(modal, -1);
        else if (_input.IsPressed(DemoAction.MoveDown)) MoveCommerceSelection(modal, 1);
        _commerceLayout = BuildCommerceLayout(modal);

        if (pointer is Point point && _mouseSource.WasLeftPressed)
        {
            _commerceBuyRepeat.Reset();
            if (_commerceLayout.Close.Contains(point))
            {
                _ = TryCloseCommerceModal();
                return;
            }
            int inventorySlot = _commerceLayout.InventorySlotAt(point);
            if (inventorySlot >= 0)
            {
                HandleCommerceInventorySlot(modal, inventorySlot);
                _commerceLayout = BuildCommerceLayout(modal);
                return;
            }
            if (_commerceLayout.HasScrollBar)
            {
                if (_commerceLayout.ScrollUp.Contains(point))
                {
                    if (_commerceLayout.CanScrollUp)
                        SetCommerceScroll(modal, _commerceLayout.CurrentScroll - 1);
                    return;
                }
                if (_commerceLayout.ScrollDown.Contains(point))
                {
                    if (_commerceLayout.CanScrollDown)
                        SetCommerceScroll(modal, _commerceLayout.CurrentScroll + 1);
                    return;
                }
                if (_commerceLayout.ScrollThumb.Contains(point))
                {
                    _commerceScrollDragging = true;
                    _commerceScrollGrabOffset = point.Y - _commerceLayout.ScrollThumb.Y;
                    return;
                }
                if (_commerceLayout.ScrollRunner.Contains(point))
                {
                    SetCommerceScroll(modal, _commerceLayout.ScrollForThumbCenter(point.Y));
                    _commerceLayout = BuildCommerceLayout(modal);
                    return;
                }
            }
            int entry = _commerceLayout.EntryAt(point);
            if (entry >= 0)
            {
                SelectCommerceEntry(modal, entry, playSound: false);
                TryBuyCommerceEntry(modal, modal.Entries[entry], fromRepeat: false);
            }
            _commerceLayout = BuildCommerceLayout(modal);
            return;
        }

        if (_mouseSource.WasRightPressed)
        {
            _commerceBuyRepeat.Reset();
            if (_commercePointer is Point rightPoint)
            {
                int inventorySlot = _commerceLayout.InventorySlotAt(rightPoint);
                if (inventorySlot >= 0)
                {
                    HandleCommerceInventoryRightClick(modal, inventorySlot);
                    _commerceLayout = BuildCommerceLayout(modal);
                    return;
                }
                int entry = _commerceLayout.EntryAt(rightPoint);
                if (entry >= 0)
                {
                    _commerceBuyRepeat.Begin();
                    SelectCommerceEntry(modal, entry, playSound: false);
                    TryBuyCommerceEntry(modal, modal.Entries[entry], fromRepeat: false);
                }
            }
            _commerceLayout = BuildCommerceLayout(modal);
            return;
        }
        if (_mouseSource.IsRightDown)
        {
            if (_commercePointer is Point repeatPoint && _commerceLayout.EntryAt(repeatPoint) >= 0)
            {
                int entry = _commerceLayout.EntryAt(repeatPoint);
                if (_commerceBuyRepeat.Advance(gameTime.ElapsedGameTime))
                {
                    if (entry != modal.SelectedIndex)
                        SelectCommerceEntry(modal, entry, playSound: false);
                    if (!TryBuyCommerceEntry(modal, modal.Entries[entry], fromRepeat: true))
                        _commerceBuyRepeat.Reset();
                    _commerceLayout = BuildCommerceLayout(modal);
                }
            }
            else _commerceBuyRepeat.Reset();
            return;
        }
        _commerceBuyRepeat.Reset();

        if (_input.IsPressed(DemoAction.CheckAction))
        {
            if (_commercePointer is Point checkPoint)
            {
                int inventorySlot = _commerceLayout.InventorySlotAt(checkPoint);
                if (inventorySlot >= 0)
                {
                    if (_commerceSession is { IsHolding: true })
                        HandleCommerceInventorySlot(modal, inventorySlot);
                    else if (_farming is not null)
                    {
                        InventorySlot slot = _farming.Inventory.Slots[inventorySlot];
                        if (!slot.IsEmpty)
                        {
                            int quantity = _input.IsHeld(DemoAction.Sprint)
                                ? (slot.Quantity + 1) / 2 : 1;
                            SellCommerceSlot(modal, inventorySlot, quantity);
                        }
                    }
                    _commerceLayout = BuildCommerceLayout(modal);
                    return;
                }
            }
            if (modal.Selected is { } selected)
            {
                TryBuyCommerceEntry(modal, selected, fromRepeat: false);
                _commerceLayout = BuildCommerceLayout(modal);
            }
        }
    }

    private void HandleCommerceInventoryRightClick(CommerceModal modal, int slotIndex)
    {
        if (_commerceSession is { IsHolding: true })
        {
            HandleCommerceInventorySlot(modal, slotIndex);
            return;
        }
        if (_farming is null) return;
        InventorySlot slot = _farming.Inventory.Slots[slotIndex];
        if (slot.IsEmpty) return;
        int quantity = _input.IsHeld(DemoAction.Sprint) ? (slot.Quantity + 1) / 2 : 1;
        SellCommerceSlot(modal, slotIndex, quantity);
    }

    private void HandleCommerceInventorySlot(CommerceModal modal, int slotIndex)
    {
        if (_commerceSession is not { } session || _farming is null)
            return;

        if (session.IsHolding)
        {
            if (!session.PlaceHeld(slotIndex))
            {
                _commerceFeedback = _interfaceText[TitleKey.CommerceHeldPlaceFailed];
                _commerceFeedbackError = true;
                return;
            }
            _commerceFeedback = null;
            _commerceFeedbackError = false;
            _uiState.RefreshInventory(_farming.Inventory, _farming.Items);
            _audio!.PlayInteraction();
            return;
        }

        SellCommerceSlot(modal, slotIndex, quantity: null);
    }

    private void SellCommerceSlot(CommerceModal modal, int slotIndex, int? quantity)
    {
        if (_farming is null || _wallet is null || _commerceState is null
            || _commerceCatalog is null || _economyPricing is null) return;
        long ticks = _simulationClock.WorldTicks;
        CommerceSellSlotQuote quote = CommerceService.QuoteSellSlot(_commerceCatalog,
            _farming.Items, _economyPricing, modal.CommerceId, slotIndex, ticks,
            _farming.Inventory, _wallet, _commerceState, quantity);
        if (quote.Failure == CommerceFailure.InvalidSlot) return;
        if (!quote.CanSell)
        {
            _commerceFeedback = _interfaceText[CommerceFailureKey(quote.Failure)];
            _commerceFeedbackError = true;
            return;
        }
        if (!_commerceGuard.TryBeginTransaction()) return;

        CommerceResult result = CommerceService.TrySellSlot(_commerceCatalog, _farming.Items,
            _economyPricing, modal.CommerceId, slotIndex, ticks, _farming.Inventory, _wallet,
            _commerceState, out Wallet? updatedWallet, out CommerceState? updatedState,
            quantity: quantity);
        if (!result.Succeeded || updatedWallet is null || updatedState is null)
        {
            _commerceFeedback = _interfaceText[CommerceFailureKey(result.Failure)];
            _commerceFeedbackError = true;
            return;
        }

        _wallet = updatedWallet;
        _commerceState = updatedState;
        _uiState.RefreshInventory(_farming.Inventory, _farming.Items);
        string name = CommerceItemName(quote.ItemId!, quote.Quality);
        _commerceFeedback = string.Format(CultureInfo.InvariantCulture,
            _interfaceText[TitleKey.CommerceFeedbackSoldFormat], name, quote.Quantity,
            result.TotalPrice);
        _commerceFeedbackError = false;
        CommerceEntry? selected = modal.Selected;
        RefreshCommerceEntries(modal, selected);
        RefreshEconomyHud();
        _audio!.PlayInteraction();
    }

    private bool TryBuyCommerceEntry(CommerceModal modal, CommerceEntry entry, bool fromRepeat)
    {
        if (_farming is null || _wallet is null || _commerceState is null
            || _commerceCatalog is null || _economyPricing is null || _commerceSession is null)
            return false;
        ItemDefinition item = _farming.Items.Get(entry.ItemId);
        if (!item.IsBackpack && _commerceSession.IsHolding
            && !_commerceSession.CanReceivePurchase(item, 1))
        {
            bool compatible = _commerceSession.Held is ItemStack held
                && string.Equals(held.ItemId, entry.ItemId, StringComparison.Ordinal)
                && held.Attributes.Count == 0 && !item.UsesSingleSlot;
            _commerceFeedback = _interfaceText[compatible
                ? TitleKey.CommerceErrorInsufficientSpace
                : TitleKey.CommerceHeldIncompatible];
            _commerceFeedbackError = true;
            return false;
        }
        if (!fromRepeat && !_commerceGuard.TryBeginTransaction()) return false;
        long ticks = _simulationClock.WorldTicks;
        CommerceResult result = CommerceService.TryBuy(_commerceCatalog, _farming.Items,
            _economyPricing, modal.CommerceId, entry.ItemId, 1, ticks,
            _farming.Inventory, _wallet, _commerceState, out Wallet? updatedWallet,
            out CommerceState? updatedState);
        if (!result.Succeeded || updatedWallet is null || updatedState is null)
        {
            _commerceFeedback = _interfaceText[CommerceFailureKey(result.Failure)];
            _commerceFeedbackError = true;
            return false;
        }
        _wallet = updatedWallet;
        _commerceState = updatedState;
        if (item.IsBackpack)
        {
            _uiState.RefreshInventory(_farming.Inventory, _farming.Items);
            _commerceFeedback = string.Format(CultureInfo.InvariantCulture,
                _interfaceText[TitleKey.CommerceFeedbackBackpackFormat],
                _farming.Inventory.Slots.Count);
            _commerceFeedbackError = false;
            RefreshCommerceEntries(modal, entry);
            RefreshEconomyHud();
            _audio!.PlayInteraction();
            return true;
        }
        if (!_commerceSession.TakePurchased(entry.ItemId, 1))
        {
            _uiState.RefreshInventory(_farming.Inventory, _farming.Items);
            _commerceFeedback = _interfaceText[TitleKey.CommerceErrorInvalidState];
            _commerceFeedbackError = true;
            RefreshCommerceEntries(modal, entry);
            RefreshEconomyHud();
            return false;
        }
        _uiState.RefreshInventory(_farming.Inventory, _farming.Items);
        string name = CommerceItemName(entry);
        _commerceFeedback = string.Format(CultureInfo.InvariantCulture,
            _interfaceText[TitleKey.CommerceFeedbackBoughtFormat], name, 1, result.TotalPrice);
        _commerceFeedbackError = false;
        RefreshCommerceEntries(modal, entry);
        RefreshEconomyHud();
        _audio!.PlayInteraction();
        return true;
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
        CommerceFailure.InvalidSlot => TitleKey.CommerceErrorInvalidSlot,
        CommerceFailure.InvalidQuality => TitleKey.CommerceErrorInvalidQuality,
        CommerceFailure.LimitExceeded => TitleKey.CommerceErrorLimitExceeded,
        CommerceFailure.OutOfStock => TitleKey.CommerceErrorOutOfStock,
        CommerceFailure.InsufficientGold => TitleKey.CommerceErrorInsufficientGold,
        CommerceFailure.InsufficientItems => TitleKey.CommerceErrorInsufficientItems,
        CommerceFailure.InsufficientSpace => TitleKey.CommerceErrorInsufficientSpace,
        CommerceFailure.GoldLimitExceeded => TitleKey.CommerceErrorGoldLimitExceeded,
        CommerceFailure.AlreadyOwned => TitleKey.CommerceErrorAlreadyOwned,
        CommerceFailure.PrerequisiteMissing => TitleKey.CommerceErrorPrerequisiteMissing,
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

    private string CommerceItemName(string itemId, CropQuality quality) =>
        ItemName(_farming!.Items.Get(itemId)) + CommerceQualitySuffix(quality);

    private string CommerceItemName(CommerceEntry entry) =>
        CommerceItemName(entry.ItemId, entry.Quality);

    private TitleKey CommerceCategoryDescription(ItemCategory category) => category switch
    {
        ItemCategory.Tool => TitleKey.MenuToolDescription,
        ItemCategory.Seed => TitleKey.MenuSeedDescription,
        ItemCategory.Produce => TitleKey.MenuProduceDescription,
        ItemCategory.Weapon => TitleKey.MenuWeaponDescription,
        ItemCategory.Backpack => TitleKey.MenuBackpackDescription,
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

    private void DrawCommerceScrollBar(SpriteRenderer renderer, CommerceMenuLayout layout)
    {
        Rectangle runner = layout.ScrollRunner;
        renderer.DrawRectangle(runner, DarkPaper);
        renderer.DrawRectangle(new Rectangle(runner.X + 1, runner.Y + 1,
            Math.Max(1, runner.Width - 2), Math.Max(1, runner.Height - 2)), new Color(221, 180, 126));
        DrawCommerceScrollArrow(renderer, layout.ScrollUp, "^", layout.CanScrollUp);
        DrawCommerceScrollArrow(renderer, layout.ScrollDown, "v", layout.CanScrollDown);
        Rectangle thumb = layout.ScrollThumb;
        bool hovered = _commercePointer is Point point && thumb.Contains(point);
        bool active = _commerceScrollDragging || hovered;
        renderer.DrawRectangle(thumb, active ? Ink : Timber);
        renderer.DrawRectangle(new Rectangle(thumb.X + 1, thumb.Y + 1,
            Math.Max(1, thumb.Width - 2), Math.Max(1, thumb.Height - 2)),
            active ? LightPaper : GoldEdge);
        if (thumb.Height >= 20)
        {
            int gripY = thumb.Center.Y - 3;
            for (int line = 0; line < 3; line++)
                renderer.DrawRectangle(new Rectangle(thumb.X + 3, gripY + line * 3,
                    thumb.Width - 6, 1), active ? Timber : new Color(180, 125, 76));
        }
    }

    private void DrawCommerceScrollArrow(SpriteRenderer renderer, Rectangle bounds, string glyph,
        bool enabled)
    {
        bool hovered = _commercePointer is Point point && bounds.Contains(point);
        renderer.DrawRectangle(bounds, enabled ? (hovered ? GoldEdge : Timber) : DarkPaper);
        renderer.DrawRectangle(new Rectangle(bounds.X + 1, bounds.Y + 1,
            bounds.Width - 2, bounds.Height - 2),
            enabled ? (hovered ? LightPaper : TintPaper) : DarkPaper);
        CenterMenuText(renderer, glyph, bounds, enabled ? Ink : MutedInk);
    }

    private void DrawCommerceInventory(SpriteRenderer renderer, CommerceModal modal, CommerceMenuLayout layout)
    {
        IReadOnlyList<InventorySlot> inventorySlots = _farming!.Inventory.Slots;
        for (int index = 0; index < layout.InventorySlotCount; index++)
        {
            Rectangle rectangle = layout.InventorySlot(index);
            bool hovered = _commercePointer is Point slotPoint && rectangle.Contains(slotPoint);
            InventorySlot slot = inventorySlots[index];
            if (_commerceSession is { } session && session.IsHolding)
            {
                bool canPlace = session.CanPlaceHeld(index);
                MenuFrame(renderer, rectangle,
                    canPlace ? (hovered ? LightPaper : TintPaper) : DarkPaper, canPlace);
                if (!slot.IsEmpty) DrawMenuItem(renderer, slot, rectangle);
                continue;
            }

            if (slot.IsEmpty)
            {
                MenuFrame(renderer, rectangle, hovered ? LightPaper : TintPaper, false);
                continue;
            }

            CommerceSellSlotQuote quote = QuoteCommerceSlot(modal, index);
            if (quote.CanSell)
            {
                MenuFrame(renderer, rectangle, hovered ? LightPaper : TintPaper, false);
                DrawMenuItem(renderer, slot, rectangle);
            }
            else
            {
                MenuFrame(renderer, rectangle, DarkPaper, false);
                DrawMenuItem(renderer, slot, rectangle);
                renderer.DrawRectangle(new Rectangle(rectangle.X + 2, rectangle.Y + 2,
                    Math.Max(1, rectangle.Width - 4), Math.Max(1, rectangle.Height - 4)),
                    Color.Black * .25f);
            }
        }
    }

    private void DrawCommerce(SpriteRenderer renderer)
    {
        if (_commerceModal is not { } modal) return;
        CommerceDefinition definition = _commerceCatalog!.Get(modal.CommerceId);
        var layout = new CommerceMenuLayout(_uiState.LogicalSize, modal.Entries.Count,
            modal.SelectedIndex, modal.ScrollOffset, _farming!.Inventory.Slots.Count);
        renderer.DrawRectangle(_uiState.LogicalBounds, Color.Black * .42f);
        MenuFrame(renderer, layout.InventoryPanel, Paper, false);
        MenuFrame(renderer, layout.GoldBox, TintPaper, false);
        MenuFrame(renderer, layout.Panel, Paper, false);

        TitleKey statusKey = CommerceStatusKey(definition);
        string rightText = _commerceFeedback ?? _interfaceText[statusKey];
        int headerAvailable = Math.Max(8, layout.Status.X - 8 - layout.Title.X);
        int rightReserve = Math.Min(TextWidth(rightText), Math.Max(24, headerAvailable / 3));
        string title = FitSingleLine(definition.Name,
            Math.Max(8, headerAvailable - 8 - rightReserve));
        int rightMaxWidth = Math.Max(8, headerAvailable - 8 - TextWidth(title));
        rightText = FitSingleLine(rightText, rightMaxWidth);
        MenuText(renderer, title, layout.Title.X, layout.Title.Y);
        MenuText(renderer, rightText, layout.Status.X - TextWidth(rightText), layout.Status.Y,
            _commerceFeedback is not null
                ? (_commerceFeedbackError ? new Color(151, 66, 52) : MutedInk)
                : statusKey == TitleKey.CommerceStatusOpen ? new Color(58, 121, 72) : MutedInk);
        bool closeHovered = _commercePointer is Point closePoint && layout.Close.Contains(closePoint);
        MenuFrame(renderer, layout.Close,
            closeHovered ? new Color(235, 136, 102) : new Color(186, 99, 71), true);
        CenterMenuText(renderer, "X", layout.Close, LightPaper);

        DrawCommerceInventory(renderer, modal, layout);
        int coinX = layout.GoldBox.X + 2;
        int coinY = layout.GoldBox.Y + 1;
        renderer.DrawSprite(_hudCardAtlas, new Vector2(coinX, coinY), Color.White,
            HudCardAtlas.Cell(HudCardAtlas.Coin));
        int goldMaxWidth = Math.Max(4, layout.GoldBox.Right - (coinX + HudCardAtlas.CellSize) - 4);
        string gold = FitSingleLine(_economyMenuText, goldMaxWidth);
        int goldX = layout.GoldBox.Right - 4 - TextWidth(gold);
        int goldY = layout.GoldBox.Center.Y - (int)MathF.Ceiling(_font!.LineSpacing) / 2;
        MenuText(renderer, gold, goldX, goldY, Ink);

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
            DrawMenuItem(renderer,
                new InventorySlot(entry.ItemId, 1, entry.Quality), layout.OfferIcon(visible),
                layout.OfferIconSize);
            string left = CommerceItemName(entry);
            string right = string.Format(CultureInfo.InvariantCulture,
                _interfaceText[TitleKey.CommerceUnitPriceFormat], entry.UnitPrice);
            float textScale = layout.OfferTextScale;
            int textX = row.X + layout.OfferTextOffset;
            int rightWidth = TextWidth(right, textScale);
            left = FitSingleLine(left,
                Math.Max(8, row.Right - textX - rightWidth - 10), textScale);
            int lineHeight = (int)MathF.Ceiling(_font!.LineSpacing * textScale);
            int textY = row.Y + Math.Max(0, (row.Height - lineHeight) / 2);
            renderer.DrawText(_font!, left, new Vector2(textX, textY), Ink, textScale);
            renderer.DrawText(_font!, right, new Vector2(row.Right - rightWidth - 2, textY),
                Ink, textScale);
        }
        if (modal.Entries.Count == 0)
            MenuText(renderer,
                FitSingleLine(_interfaceText[TitleKey.CommerceErrorNotOffered],
                    Math.Max(8, layout.Panel.Width - 24)),
                layout.Panel.X + 12, layout.Panel.Y + 32, MutedInk);

        if (layout.HasScrollBar)
            DrawCommerceScrollBar(renderer, layout);

        if (_commercePointer is Point tooltipPoint)
        {
            int inventorySlot = layout.InventorySlotAt(tooltipPoint);
            if (inventorySlot >= 0)
                DrawCommerceInventoryTooltip(renderer, modal, layout, tooltipPoint, inventorySlot);
            else
            {
                int hoveredIndex = layout.EntryAt(tooltipPoint);
                if (hoveredIndex >= 0 && (uint)hoveredIndex < (uint)modal.Entries.Count)
                {
                    CommerceEntry hovered = modal.Entries[hoveredIndex];
                    ItemDefinition item = _farming!.Items.Get(hovered.ItemId);
                    MenuTooltip(renderer, tooltipPoint, CommerceItemName(hovered),
                        _interfaceText[CommerceCategoryDescription(item.Category)]);
                }
            }
        }

        if (_commerceSession is { Held: ItemStack held } sessionHeld)
        {
            Point anchor = _commercePointer ?? layout.InventoryPanel.Center;
            var heldBox = new Rectangle(anchor.X + 4, anchor.Y + 4, 22, 22);
            MenuFrame(renderer, heldBox, LightPaper, true);
            DrawMenuItem(renderer, new InventorySlot(held.ItemId, held.Quantity,
                InventoryQuality.FromAttributes(held.Attributes)), heldBox);
        }
    }

    private CommerceSellSlotQuote QuoteCommerceSlot(CommerceModal modal, int slotIndex,
        int? quantity = null)
    {
        if (_farming is null || _commerceCatalog is null || _economyPricing is null
            || _wallet is null || _commerceState is null)
            return new CommerceSellSlotQuote(CommerceFailure.InvalidState, null,
                CropQuality.Normal, 0, 0, 0);
        return CommerceService.QuoteSellSlot(_commerceCatalog, _farming.Items, _economyPricing,
            modal.CommerceId, slotIndex, _simulationClock.WorldTicks, _farming.Inventory,
            _wallet, _commerceState, quantity);
    }

    private void DrawCommerceInventoryTooltip(SpriteRenderer renderer, CommerceModal modal,
        CommerceMenuLayout layout, Point point, int slotIndex)
    {
        if (_commerceSession is { } session && session.IsHolding)
        {
            InventorySlot heldSlot = session.HeldSlot;
            if (heldSlot.IsEmpty) return;
            ItemDefinition heldItem = _farming!.Items.Get(heldSlot.ItemId!);
            string? help = session.CanPlaceHeld(slotIndex)
                ? null : _interfaceText[TitleKey.CommerceHeldPlaceFailed];
            MenuTooltip(renderer, point, CommerceItemName(heldSlot.ItemId!, heldSlot.Quality),
                _interfaceText[CommerceCategoryDescription(heldItem.Category)], help: help);
            return;
        }
        InventorySlot slot = _farming!.Inventory.Slots[slotIndex];
        if (slot.IsEmpty || slot.ItemId is null) return;
        ItemDefinition item = _farming.Items.Get(slot.ItemId);
        CommerceSellSlotQuote quote = QuoteCommerceSlot(modal, slotIndex);
        string detail = quote.CanSell
            ? string.Format(CultureInfo.InvariantCulture,
                _interfaceText[TitleKey.CommerceSellPriceFormat], quote.TotalPrice)
            : _interfaceText[CommerceFailureKey(quote.Failure)];
        MenuTooltip(renderer, point, CommerceItemName(slot.ItemId, slot.Quality),
            _interfaceText[CommerceCategoryDescription(item.Category)], detail);
    }

    private void RefreshEconomyHud()
    {
        if (_interfaceText is null || _wallet is null) return;
        _economyHudText = string.Format(CultureInfo.InvariantCulture,
            _interfaceText[TitleKey.EconomyHudFormat], _wallet.Gold);
        _economyMenuText = string.Format(CultureInfo.InvariantCulture,
            _interfaceText[TitleKey.MenuFundsFormat], _wallet.Gold);
    }
}
