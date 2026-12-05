namespace CCChaos.Engine.UI;

/// <summary>Janela de linhas inteiras. Desenho e hit-test recebem o mesmo intervalo visível.</summary>
public sealed class ScrollWindow
{
    public int First { get; private set; }

    public void Reset() => First = 0;

    public void Move(int delta, int count, int visible) =>
        First = (int)Math.Clamp((long)First + delta, 0, Math.Max(0, count - Math.Max(1, visible)));

    public void Reveal(int index, int count, int visible)
    {
        if (index < First) Move(index - First, count, visible);
        else if (index >= First + visible) Move(index - First - visible + 1, count, visible);
    }
}
