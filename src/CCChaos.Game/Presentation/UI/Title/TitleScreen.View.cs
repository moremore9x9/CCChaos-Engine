using CCChaos.Engine.Persistence;
using CCChaos.Engine.Rendering;
using CCChaos.Engine.UI;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

internal sealed partial class TitleScreen
{
    private void EnsureLayout()
    {
        if (!_redraw) return;
        _redraw = false;
        _controls.Clear();
        _labels.Clear();
        _preview = _farmImage = Rectangle.Empty;
        var layout = new TitleLayout(_logical);
        _panel = layout.Panel;
        int left = _panel.X + 12, top = _panel.Y + 29, footer = _panel.Bottom - 28;
        if (Page == TitlePage.Main)
        {
            _signBounds = layout.Sign;
            for (int i = 0; i < 3; i++)
                Add(TitleLayout.MainAction(i), layout.MainButton(i), (TitleKey)((int)TitleKey.New + i), icon: i == 2 ? 3 : i);
            Add(TitleAction.Language, layout.UtilityButton(0), TitleKey.Language, icon: 4);
            Add(TitleAction.Credits, layout.UtilityButton(1), TitleKey.Credits, icon: 5);
            return;
        }

        TitleKey heading = Page switch
        {
            TitlePage.FarmTypes => TitleKey.FarmTypes, TitlePage.Advanced => TitleKey.Advanced,
            TitlePage.Quit => TitleKey.Exit, TitlePage.Archive => TitleKey.Archive,
            TitlePage.Loading => TitleKey.Loading, _ => Enum.Parse<TitleKey>(Page.ToString()),
        };
        Line(heading, left, _panel.Y + 10, Gold);
        if (Page == TitlePage.Loading) return;
        switch (Page)
        {
            case TitlePage.New:
                for (int i = 0; i < 3; i++)
                {
                    Line((TitleKey)((int)TitleKey.Name + i), left, top + i * 28);
                    Add((TitleAction)((int)TitleAction.Name + i), new(left, top + 12 + i * 28, FieldWidth, 15));
                }
                int previewX = _panel.Right - 109;
                _preview = new(previewX + 15, top - 2, 38, 38);
                Add(TitleAction.Appearance, new(previewX, top + 36, 96, 19), TitleKey.Appearance);
                _farmImage = new(previewX + 20, top + 56, 52, 31);
                Add(TitleAction.FarmTypes, new(previewX, top + 89, 96, 18), TitleKey.Standard);
                Line(TitleKey.Animal, left, top + 84);
                Line(TitleKey.Intro, left, top + 97);
                Add(TitleAction.Advanced, new(left + 76, footer, 27, 21), TitleKey.Advanced, icon: 6);
                Add(TitleAction.Start, new(_panel.Right - 90, footer, 77, 21), TitleKey.Start);
                break;
            case TitlePage.Load:
                _pageSize = Math.Max(2, (footer - top - 12) / 28);
                _listPage = Math.Min(_listPage, Math.Max(0, (_entries.Count - 1) / _pageSize));
                if (_entries.Count == 0) Line(TitleKey.Empty, left, top + 7);
                for (int i = _listPage * _pageSize; i < Math.Min(_entries.Count, (_listPage + 1) * _pageSize); i++)
                {
                    int y = top + (i % _pageSize) * 28;
                    bool valid = _entries[i].Status == SaveLoadStatus.Loaded;
                    Add(valid ? TitleAction.OpenSlot : TitleAction.None, new(left, y, _panel.Width - 107, 26), index: i);
                    if (valid && _profiles.CanArchive)
                        Add(TitleAction.ArchiveSlot, new(_panel.Right - 91, y + 1, 77, 24), TitleKey.Archive, index: i);
                }
                Pagination(left + 80, footer, _listPage, Math.Max(0, (_entries.Count - 1) / _pageSize));
                break;
            case TitlePage.Language:
                Add(TitleAction.Portuguese, new(left, top + 12, 129, 27), label: "Português brasileiro");
                Add(TitleAction.English, new(left + 137, top + 12, 105, 27), label: "English");
                break;
            case TitlePage.Credits:
                if (_creditsPage == 0)
                {
                    Line(TitleKey.CreditsGame, left, top + 5);
                    Line(TitleKey.CreditsArt, left, top + 23);
                    Line(TitleKey.CreditsRef, left, top + 41);
                }
                else
                {
                    Line(TitleKey.CreditsTech, left, top + 5);
                    Line(TitleKey.CreditsFont, left, top + 23);
                }
                _labels.Add(new($"{_text[TitleKey.Version]} {_profileSummaryVersion}", new(left, top + 65), Gold));
                Pagination(left + 80, footer, _creditsPage, 1);
                break;
            case TitlePage.FarmTypes:
                ReadOnlySpan<TitleKey> types = [TitleKey.Standard, TitleKey.Rivers, TitleKey.Forest, TitleKey.Hills,
                    TitleKey.Wild, TitleKey.Corners, TitleKey.Beach, TitleKey.Meadow];
                for (int i = 0; i < types.Length; i++)
                    Line(types[i], left + i % 2 * (_panel.Width / 2 - 3), top + i / 2 * 17, i == 0 ? Gold : Color.Wheat);
                Line(TitleKey.Unsupported, left, top + 78);
                break;
            case TitlePage.Advanced:
                Line(TitleKey.Disabled, left, top);
                for (int i = 0; i < 5; i++)
                    Line((TitleKey)((int)TitleKey.Community + i), left + i % 2 * (_panel.Width / 2 - 2), top + 22 + i / 2 * 20);
                break;
            case TitlePage.Quit:
            case TitlePage.Archive:
                Line(Page == TitlePage.Quit ? TitleKey.ExitPrompt : TitleKey.ArchivePrompt, left, top + 8);
                if (Page == TitlePage.Archive)
                    _labels.Add(new(_entryNames[_archiveIndex], new(left, top + 28), Gold));
                Add(TitleAction.Yes, new(_panel.Right - 90, footer, 77, 21), TitleKey.Confirm);
                break;
        }
        Add(TitleAction.Back, new(left, footer, 72, 21), Page is TitlePage.Quit or TitlePage.Archive ? TitleKey.Cancel : TitleKey.Back);
    }

    private void Pagination(int x, int y, int current, int last)
    {
        if (last == 0) return;
        if (current > 0) Add(TitleAction.Previous, new(x, y, 28, 21), label: "<");
        if (current < last) Add(TitleAction.Next, new(x + 35, y, 28, 21), label: ">");
        _labels.Add(new($"{current + 1}/{last + 1}", new(x + 68, y + 4), Gold));
    }

    private void Line(TitleKey key, int x, int y, Color? tint = null) =>
        _labels.Add(new(_text[key], new(x, y), tint ?? Color.White));

    private void Add(TitleAction action, Rectangle bounds, TitleKey? key = null, int index = -1, int icon = -1, string? label = null) =>
        _controls.Add(new(action, bounds, label ?? (key is { } id ? _text[id] : string.Empty), index, icon));

    public void Draw(SpriteRenderer renderer, Point internalSize, Point logical, float scale)
    {
        if (_logical != logical) { _logical = logical; _redraw = true; }
        EnsureLayout();
        renderer.BeginWorld(_backgroundCamera, RenderLayer.Background);
        renderer.DrawSprite(_landscape, new Rectangle(Point.Zero, internalSize), Color.White);
        for (int i = 0; i < 4; i++)
        {
            int x = (int)((_seconds * (i % 2 == 0 ? 5 : 9) + i * 140) % (internalSize.X + 110)) - 95;
            int y = i % 2 == 0 ? 37 + i * 14 : 102 + i * 12;
            renderer.DrawSprite(_atlas, new Rectangle(x, y, 88, 29), Color.White * .85f,
                new Rectangle(i % 2 * 64, 158, 60, 27));
        }
        renderer.EndPass();
        // O primeiro passe pinta o cenário. A UI usa a mesma transformação do ponteiro.
        renderer.BeginUi(scale);
        if (Page == TitlePage.Main)
        {
            Rectangle sign = _signBounds;
            sign.Y -= (int)(10 * (1 - Math.Clamp(_seconds * 3, 0, 1)));
            renderer.DrawSprite(_atlas, sign, Color.White, Sign);
            CenterText(renderer, "E N G I N E", new(sign.X, sign.Y + sign.Height * 65 / 100, sign.Width, 14), Gold);
        }
        else
        {
            renderer.DrawRectangle(new Rectangle(_panel.X + 3, _panel.Y + 4, _panel.Width, _panel.Height), new Color(28, 29, 31, 220));
            renderer.DrawRectangle(_panel, new Color(230, 180, 118));
            renderer.DrawRectangle(new Rectangle(_panel.X + 2, _panel.Y + 2, _panel.Width - 4, _panel.Height - 4), new Color(74, 56, 46));
            renderer.DrawRectangle(new Rectangle(_panel.X + 4, _panel.Y + 25, _panel.Width - 8, 1), new Color(157, 115, 77));
        }

        for (int i = 0; i < _controls.Count; i++) DrawControl(renderer, _controls[i], i);
        foreach (Label label in _labels) renderer.DrawText(_font, label.Text, label.Position, label.Tint);
        if (!_preview.IsEmpty) Portrait(renderer, _preview, _appearance);
        if (!_farmImage.IsEmpty) renderer.DrawSprite(_atlas, _farmImage, Color.White, Thumbnail);
        if (_message is TitleKey message)
        {
            int y = Page == TitlePage.New ? _panel.Y + 10 : _panel.Bottom - 43;
            int x = Page == TitlePage.New ? _panel.X + 66 : _panel.X + 12;
            renderer.DrawText(_font, _text[message], new Vector2(x, y), new Color(255, 180, 128));
        }
        if (_hover >= 0 && Page == TitlePage.Main && _controls[_hover].Icon >= 4)
        {
            Rectangle bounds = _controls[_hover].Bounds;
            renderer.DrawText(_font, _controls[_hover].Label, new Vector2(bounds.Right - 49, bounds.Y - 13), Color.White);
        }
        renderer.EndPass();
        if (Page == TitlePage.Loading) _loadingDrawn = true;
    }

    private void DrawControl(SpriteRenderer renderer, Control control, int index)
    {
        Rectangle bounds = control.Bounds;
        int field = (int)control.Action - (int)TitleAction.Name;
        bool selected = _focus.Selected == index || _hover == index
            || control.Action == TitleAction.Portuguese && _text.Language == "pt-BR"
            || control.Action == TitleAction.English && _text.Language == "en";
        if (field is >= 0 and <= 2)
        {
            renderer.DrawRectangle(bounds, selected ? Gold : Color.Wheat);
            TextEntry entry = _fields[field];
            Vector2 pos = new(bounds.X + 4, bounds.Y + 1);
            if (_field == field && entry.SelectionLength > 0)
            {
                int start = MeasurePrefix(entry.Value, entry.SelectionStart);
                int end = MeasurePrefix(entry.Value, entry.SelectionStart + entry.SelectionLength);
                renderer.DrawRectangle(new Rectangle((int)pos.X + start, bounds.Y + 1, end - start, bounds.Height - 2),
                    new Color(185, 151, 105));
            }
            renderer.DrawText(_font, entry.Value, pos, Ink);
            if (_field == field && (int)(_seconds * 2) % 2 == 0)
                renderer.DrawRectangle(new Rectangle((int)pos.X + MeasurePrefix(entry.Value, entry.Caret), bounds.Y + 2, 1, 11), Ink);
            return;
        }
        if (control.Index >= 0 && control.Action is TitleAction.OpenSlot or TitleAction.None)
        {
            renderer.DrawRectangle(bounds, selected ? Gold : new Color(146, 112, 81));
            Portrait(renderer, new Rectangle(bounds.X + 4, bounds.Y + 2, 22, 22),
                _entries[control.Index].Profile?.Appearance ?? 0);
            renderer.DrawText(_font, _entryNames[control.Index], new Vector2(bounds.X + 31, bounds.Y), Ink);
            renderer.DrawText(_font, _entryDetails[control.Index], new Vector2(bounds.X + 31, bounds.Y + 12), Ink);
            return;
        }

        if (control.Action == TitleAction.None)
        {
            renderer.DrawRectangle(bounds, new Color(65, 55, 50));
            CenterText(renderer, control.Label, bounds, new Color(186, 166, 143));
            return;
        }

        if (selected) renderer.DrawRectangle(new Rectangle(bounds.X - 1, bounds.Y - 1, bounds.Width + 2, bounds.Height + 2), Gold);
        Color tint = _mouseDown && _hover == index ? new Color(205, 165, 130) : Color.White;
        if (Page == TitlePage.Main) tint *= (float)Math.Clamp(.66 + _seconds * 2.5, .66, 1);
        renderer.DrawSprite(_atlas, bounds, tint, control.Icon >= 4 ? Small : Plank);
        if (control.Icon >= 0)
        {
            int y = control.Icon < 4 ? bounds.Y + 5 : bounds.Y + (bounds.Height - 16) / 2;
            renderer.DrawSprite(_atlas, new Rectangle(bounds.Center.X - 8, y, 16, 16), tint,
                new Rectangle(154 + control.Icon * 20, 104, 16, 16));
            if (control.Icon < 4)
                CenterText(renderer, control.Label, new(bounds.X, bounds.Y + 22, bounds.Width, 13), Gold);
        }
        else CenterText(renderer, control.Label, bounds, Gold);
    }

    private int MeasurePrefix(string value, int count)
    {
        if (count == 0) return 0;
        if (count == value.Length) return (int)_font.MeasureString(value).X;
        _measureBuffer.Clear().Append(value.AsSpan(0, count));
        return (int)_font.MeasureString(_measureBuffer).X;
    }

    private void Portrait(SpriteRenderer renderer, Rectangle bounds, int appearance) =>
        renderer.DrawSprite(_player.Texture, bounds, PlayerProfile.Tint(appearance), _portrait);

    private void CenterText(SpriteRenderer renderer, string text, Rectangle bounds, Color color)
    {
        var size = _font.MeasureString(text);
        renderer.DrawText(_font, text, new Vector2(bounds.X + MathF.Round((bounds.Width - size.X) * .5f),
            bounds.Y + MathF.Round((bounds.Height - size.Y) * .5f) - 1), color);
    }

}
