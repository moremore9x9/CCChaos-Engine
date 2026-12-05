namespace CCChaos.Engine.UI;

/// <summary>Foco e captura de ponteiro por índice, independentes do conteúdo e dos dispositivos.</summary>
public sealed class MenuFocus
{
    private int _pressed = -1;
    public int Selected { get; private set; } = -1;

    public void Reset() { Selected = -1; _pressed = -1; }

    public void Move(int count, int direction)
    {
        if (count <= 0 || direction == 0) return;
        Selected = Selected < 0 ? (direction > 0 ? 0 : count - 1)
            : (Selected + Math.Sign(direction) + count) % count;
    }

    public void Select(int index) => Selected = index;
    public void CancelPress() => _pressed = -1;
    public void Press(int index) => _pressed = index;

    public int Release(int index)
    {
        int selected = _pressed == index ? index : -1;
        _pressed = -1;
        if (selected >= 0) Selected = selected;
        return selected;
    }
}
