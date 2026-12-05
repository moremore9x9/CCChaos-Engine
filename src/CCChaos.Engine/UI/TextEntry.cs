namespace CCChaos.Engine.UI;

/// <summary>Editor de linha única, com seleção e limite defensivo. O consumidor define os glifos aceitos.</summary>
public sealed class TextEntry(int maximumLength)
{
    private int _anchor;
    public string Value { get; private set; } = string.Empty;
    public int Caret { get; private set; }
    public int SelectionStart => Math.Min(_anchor, Caret);
    public int SelectionLength => Math.Abs(_anchor - Caret);

    public bool Insert(char character, Func<char, bool> supportsGlyph, Func<string, bool>? fits = null)
    {
        if (char.IsControl(character) || char.IsSurrogate(character)
            || !supportsGlyph(character) || Value.Length - SelectionLength >= maximumLength) return false;
        int start = SelectionStart;
        string candidate = string.Concat(Value.AsSpan(0, start), character.ToString(),
            Value.AsSpan(start + SelectionLength));
        if (fits is not null && !fits(candidate)) return false;
        Value = candidate;
        MoveTo(start + 1, false);
        return true;
    }

    public void SelectAll() { _anchor = 0; Caret = Value.Length; }

    public void MoveTo(int index, bool extend)
    {
        Caret = Math.Clamp(index, 0, Value.Length);
        if (!extend) _anchor = Caret;
    }

    public void Move(int direction, bool extend)
    {
        int target = Caret + direction;
        if (!extend && SelectionLength != 0)
            target = direction < 0 ? SelectionStart : SelectionStart + SelectionLength;
        MoveTo(target, extend);
    }

    public void Delete(bool backwards)
    {
        if (SelectionLength == 0)
        {
            if (backwards ? Caret == 0 : Caret == Value.Length) return;
            _anchor = Caret + (backwards ? -1 : 1);
        }
        ReplaceSelection(string.Empty);
    }

    private void ReplaceSelection(string text)
    {
        int start = SelectionStart;
        Value = string.Concat(Value.AsSpan(0, start), text,
            Value.AsSpan(start + SelectionLength));
        MoveTo(start + text.Length, false);
    }
}
