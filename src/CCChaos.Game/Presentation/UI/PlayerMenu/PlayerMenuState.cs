using CCChaos.Engine.UI;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

internal enum PlayerMenuPrompt { None, Discard, Title, Desktop }

internal sealed class PlayerMenuState
{
    private readonly MenuFocus _buttons = new();
    private int _dragSource = -1;
    private PlayerMenuLayout _layout;
    public readonly InventoryEdit Items = new();
    public readonly ScrollWindow Scroll = new();
    public PlayerMenuPage Page { get; private set; }
    public PlayerMenuPrompt Prompt { get; set; }
    public PlayerMenuLayout Layout => _layout;
    public Point? Pointer { get; set; }
    public int Focus { get; set; } = -1;
    public int Category { get; set; }
    public bool ProtectedItem { get; set; }
    public bool Error { get; set; }

    public void Open(Point logicalSize)
    {
        _layout = new(logicalSize);
        SelectPage(PlayerMenuPage.Inventory);
    }

    public void SelectPage(PlayerMenuPage page)
    {
        if ((uint)page >= PlayerMenuLayout.PageCount) throw new ArgumentOutOfRangeException(nameof(page));
        ResetCapture();
        Page = page;
        Prompt = PlayerMenuPrompt.None;
        Focus = -1;
        Category = 0;
        Error = ProtectedItem = false;
        Scroll.Reset();
    }

    public void StepPage(int direction) => SelectPage((PlayerMenuPage)
        (((int)Page + direction + PlayerMenuLayout.PageCount) % PlayerMenuLayout.PageCount));

    public void Reflow(Point logicalSize)
    {
        if (_layout.Size == logicalSize) return;
        _layout = new(logicalSize);
        ResetCapture();
    }

    public void ResetCapture()
    {
        Items.Cancel();
        _buttons.CancelPress();
        _dragSource = -1;
        Pointer = null;
    }

    public void PressButton(int target) => _buttons.Press(target);
    public int ReleaseButton(int target) => _buttons.Release(target);

    public bool PressSlot(Inventory inventory, ItemCatalog catalog, int slot)
    {
        if ((uint)slot >= (uint)inventory.Slots.Count) return false;
        Focus = slot;
        if (!Items.Held.IsEmpty) return false;
        if (!Items.Transfer(inventory, catalog, slot, single: false)) return false;
        _dragSource = slot;
        return true;
    }

    public bool ReleaseSlot(Inventory inventory, ItemCatalog catalog, int slot)
    {
        if (_dragSource < 0) return false;
        int source = _dragSource;
        _dragSource = -1;
        return slot != source && Items.Transfer(inventory, catalog, slot, single: false);
    }
}
