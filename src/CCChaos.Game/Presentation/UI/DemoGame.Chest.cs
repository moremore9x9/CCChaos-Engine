using CCChaos.Engine.Rendering;
using CCChaos.Engine.Containers;
using CCChaos.Game.Containers;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

internal sealed partial class DemoGame
{
    private ChestStore? _chestStore;
    private ChestSession? _chestSession;
    private ChestMenuLayout _chestLayout;
    private Point? _chestPointer;
    private string? _chestFeedback;

    private void InitializeChests(ItemCatalog catalog)
    {
        _chestStore = new ChestStore(catalog);
        foreach (MapAssets map in _maps)
            foreach (MapAssets.PropPlacement prop in map.Props)
                if (prop.ContainerId is string id)
                {
                    CCChaos.Engine.Containers.ItemContainer chest = _chestStore.GetOrCreate(id);
                    if (string.Equals(id, Phase28TestChest.ContainerId, StringComparison.Ordinal))
                        Phase28TestChest.Populate(chest);
                }
        _chestSession = null;
        _chestFeedback = null;
    }

    private void ValidateChestDeclarations(ChestStore store, bool requireAll)
    {
        var declared = new HashSet<string>(StringComparer.Ordinal);
        foreach (MapAssets map in _maps)
            foreach (MapAssets.PropPlacement prop in map.Props)
                if (prop.ContainerId is string id)
                {
                    declared.Add(id);
                    store.GetOrCreate(id);
                }
        foreach (string id in store.Chests.Keys)
            if (!declared.Contains(id))
                throw new InvalidDataException($"O save referencia o baú desconhecido '{id}'.");
        if (requireAll)
            foreach (string id in declared)
                if (!store.Chests.ContainsKey(id))
                    throw new InvalidDataException($"O save atual não contém o baú obrigatório '{id}'.");
    }

    private bool TryOpenChest(MapAssets.PropPlacement prop)
    {
        if (prop.ContainerId is not string id || _chestStore is null
            || _dialogue!.IsOpen || _uiState.IsMenuOpen || _uiState.IsSleepPromptOpen
            || _chestSession is not null || _shippingSession is not null || HasPendingShippingSummary
            || _collapseBlocked || _playerCombat.Health.IsDefeated || _pendingAreaTransition.HasValue) return false;
        _chestSession = new ChestSession(_chestStore.GetOrCreate(id), _farming!.Inventory, _farming.Items);
        _chestLayout = new ChestMenuLayout(_uiState.LogicalSize, _farming!.Inventory.Slots.Count);
        _chestPointer = null;
        _chestFeedback = null;
        ClosePlayerMenu();
        _audio!.PlayInteraction();
        return true;
    }

    private bool TryCloseChest()
    {
        if (_chestSession is null) return true;
        if (!_chestSession.Resolve())
        {
            _chestFeedback = "Resolva o item no cursor antes de fechar.";
            return false;
        }
        _chestSession = null;
        _chestPointer = null;
        _chestFeedback = null;
        _audio!.PlayInteraction();
        return true;
    }

    private bool ResolveChestForSnapshot()
    {
        if (_chestSession is null) return true;
        if (_chestSession.Resolve()) return true;
        _chestFeedback = "O item no cursor não pôde ser devolvido. Feche o baú para resolver.";
        NotifyCombat(_chestFeedback);
        return false;
    }

    private void UpdateChest(GameTime gameTime)
    {
        if (_chestSession is null) return;
        _chestLayout = new ChestMenuLayout(_uiState.LogicalSize, _farming!.Inventory.Slots.Count);
        Point? pointer = TryGetLogicalCursor(out Point cursor) ? cursor : null;
        _chestPointer = pointer;
        _simulationClock.Pause();

        if (_input.IsPressed(DemoAction.ToggleMenu) || _input.IsPressed(DemoAction.CancelDialogue))
        {
            _ = TryCloseChest();
            return;
        }
        if (pointer is Point point && _mouseSource.WasLeftPressed)
        {
            if (_chestLayout.Close.Contains(point)) { _ = TryCloseChest(); return; }
            if (_chestLayout.Organize.Contains(point))
            {
                if (_chestSession.Organize()) ChestChanged();
                else _chestFeedback = "Não foi possível organizar agora.";
                return;
            }
            int chestSlot = _chestLayout.ChestSlotAt(point);
            if (chestSlot >= 0)
            {
                bool changed = _chestSession.Held is null
                    ? _chestSession.Take(ChestSide.Chest, chestSlot, single: false)
                    : _chestSession.Place(ChestSide.Chest, chestSlot);
                if (changed) ChestChanged();
                else _chestFeedback = "Essa operação não altera o baú.";
                return;
            }
            int inventorySlot = _chestLayout.InventorySlotAt(point);
            if (inventorySlot >= 0)
            {
                bool changed = _chestSession.Held is null
                    ? _chestSession.Take(ChestSide.Inventory, inventorySlot, single: false)
                    : _chestSession.Place(ChestSide.Inventory, inventorySlot);
                if (changed) ChestChanged();
                else _chestFeedback = "Essa operação não altera o inventário.";
            }
        }
        if (pointer is Point rightPoint && _mouseSource.WasRightPressed)
        {
            int chestSlot = _chestLayout.ChestSlotAt(rightPoint);
            if (chestSlot >= 0)
            {
                if (_chestSession.Take(ChestSide.Chest, chestSlot, single: true)) ChestChanged();
                return;
            }
            int inventorySlot = _chestLayout.InventorySlotAt(rightPoint);
            if (inventorySlot >= 0
                && _chestSession.Take(ChestSide.Inventory, inventorySlot, single: true)) ChestChanged();
        }
    }

    private void ChestChanged()
    {
        _chestFeedback = null;
        _uiState.RefreshInventory(_farming!.Inventory, _farming.Items);
        _audio!.PlayInteraction();
    }

    private void DrawChest(SpriteRenderer renderer)
    {
        if (_chestSession is null) return;
        _chestLayout = new ChestMenuLayout(_uiState.LogicalSize, _farming!.Inventory.Slots.Count);
        ChestMenuLayout layout = _chestLayout;
        renderer.DrawRectangle(_uiState.LogicalBounds, Color.Black * .42f);
        MenuFrame(renderer, layout.Panel, Paper, false);
        MenuText(renderer, "Baú da casa", layout.Panel.X + 10, layout.Panel.Y + 7);
        MenuFrame(renderer, layout.Close, new Color(186, 99, 71), true);
        CenterMenuText(renderer, "X", layout.Close, LightPaper);
        MenuText(renderer, "Armazenamento", layout.Body.X, layout.Body.Y);
        for (int i = 0; i < ChestMenuLayout.ChestSlots; i++)
        {
            Rectangle slot = layout.ChestSlot(i);
            bool hovered = _chestPointer is Point pointer && slot.Contains(pointer);
            MenuFrame(renderer, slot, hovered ? LightPaper : TintPaper, false);
            ItemStack? stack = _chestSession.ReadChest(i);
            if (stack is not null)
                DrawMenuItem(renderer, new InventorySlot(stack.ItemId, stack.Quantity,
                    InventoryQuality.FromAttributes(stack.Attributes)), slot);
        }
        MenuFrame(renderer, layout.Organize, IsHovered(layout.Organize) ? LightPaper : TintPaper, false);
        CenterMenuText(renderer, "Organizar", layout.Organize, Ink);
        MenuText(renderer, "Inventário", layout.InventoryLabel.X, layout.InventoryLabel.Y);
        for (int i = 0; i < layout.InventorySlotCount; i++)
        {
            Rectangle slot = layout.InventorySlot(i);
            bool selected = i == _uiState.HotbarSelection.Index;
            bool hovered = _chestPointer is Point pointer && slot.Contains(pointer);
            MenuFrame(renderer, slot, hovered || selected ? LightPaper : TintPaper, selected);
            InventorySlot entry = _chestSession.ReadInventory(i);
            if (!entry.IsEmpty) DrawMenuItem(renderer, entry, slot);
        }
        if (_chestSession.Held is ItemStack held)
        {
            Point anchor = _chestPointer ?? layout.Panel.Center;
            var box = new Rectangle(anchor.X + 4, anchor.Y + 4, 22, 22);
            MenuFrame(renderer, box, LightPaper, true);
            DrawMenuItem(renderer, new InventorySlot(held.ItemId, held.Quantity,
                InventoryQuality.FromAttributes(held.Attributes)), box);
        }
        else if (_chestPointer is Point point)
        {
            int chestSlot = layout.ChestSlotAt(point);
            int inventorySlot = layout.InventorySlotAt(point);
            ItemStack? stack = chestSlot >= 0 ? _chestSession.ReadChest(chestSlot)
                : inventorySlot >= 0 && !_chestSession.ReadInventory(inventorySlot).IsEmpty
                    ? new ItemStack(_chestSession.ReadInventory(inventorySlot).ItemId!,
                        _chestSession.ReadInventory(inventorySlot).Quantity,
                        InventoryQuality.ToAttributes(_chestSession.ReadInventory(inventorySlot).Quality))
                    : null;
            if (stack is not null)
                MenuTooltip(renderer, point, ItemName(_farming!.Items.Get(stack.ItemId)),
                    stack.Quantity > 1 ? $"Quantidade: {stack.Quantity}" : null);
        }
        if (_chestFeedback is not null)
            MenuText(renderer, _chestFeedback, layout.Panel.X + 10, layout.Panel.Bottom - 12, new Color(151, 66, 52));
    }
}
