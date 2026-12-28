namespace CCChaos.Game.Tools;

/// <summary>
/// Retenção contínua de UseTool iniciada em uma ação de ferramenta aceita. A repetição só
/// ocorre depois de um impacto repetível (árvore/recurso ainda presente), enquanto o mesmo
/// item continua selecionado e a fonte do input permanece disponível.
/// </summary>
internal sealed class ToolUseHold
{
    public bool IsArmed { get; private set; }
    public bool UsesMouse { get; private set; }
    public string? ItemId { get; private set; }
    public bool CanRepeat { get; private set; }

    public void Arm(string itemId, bool usesMouse)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(itemId);
        IsArmed = true;
        UsesMouse = usesMouse;
        ItemId = itemId;
        CanRepeat = false;
    }

    public void MarkImpact(bool repeatable)
    {
        if (IsArmed) CanRepeat = repeatable;
    }

    public void Observe(bool held, string? selectedItemId)
    {
        if (!IsArmed) return;
        if (!held || !string.Equals(ItemId, selectedItemId, StringComparison.Ordinal)) Reset();
    }

    public bool WantsRepeat(bool toolActive, bool pointerBlocked,
        bool mouseTargetAvailable, bool directionTargetAvailable)
    {
        if (!IsArmed || !CanRepeat || toolActive) return false;
        return UsesMouse
            ? !pointerBlocked && mouseTargetAvailable
            : directionTargetAvailable;
    }

    public void Reset()
    {
        IsArmed = false;
        UsesMouse = false;
        ItemId = null;
        CanRepeat = false;
    }
}
