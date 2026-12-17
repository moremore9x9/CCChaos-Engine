using System.Reflection;
using System.Text;
using CCChaos.Engine.Persistence;
using CCChaos.Engine.Rendering;
using CCChaos.Engine.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace CCChaos.Game;

internal enum TitlePage { Main, New, Load, Language, Credits, FarmTypes, Advanced, Quit, Archive, Loading }
internal enum TitleAction
{
    None, New, Load, Language, Credits, Quit, Back, Start, Appearance, FarmTypes, Advanced,
    Portuguese, English, Yes, Previous, Next, Name, Farm, Favorite, OpenSlot, ArchiveSlot
}
internal sealed record TitleRequest(LocalProfiles.Slot Slot, PlayerProfile? Profile)
{
    public bool IsNew => Profile is not null;
}

/// <summary>Estado da entrada interativa e sua projeção. As ações de mundo ficam no host.</summary>
internal sealed partial class TitleScreen
{
    private readonly record struct Control(TitleAction Action, Rectangle Bounds, string Label, int Index = -1, int Icon = -1);
    private readonly record struct Label(string Text, Vector2 Position, Color Tint);
    private static readonly Rectangle Sign = new(0, 0, 368, 98);
    private static readonly Rectangle Plank = new(0, 104, 104, 54);
    private static readonly Rectangle Small = new(112, 104, 30, 30);
    private static readonly Rectangle Thumbnail = new(318, 160, 64, 42);
    private static readonly Color Gold = new(255, 221, 155);
    private static readonly Color Ink = new(52, 42, 34);
    private const int CompactFieldTextWidth = 151;
    private readonly Texture2D _landscape;
    private readonly Texture2D _atlas;
    private readonly PlayerAssets _player;
    private readonly Rectangle _portrait;
    private readonly SpriteFont _font;
    private readonly LocalProfiles _profiles;
    private readonly TitleText _text;
    private readonly MenuFocus _focus = new();
    private readonly Camera2D _backgroundCamera = new();
    private readonly TextEntry[] _fields = [new(PlayerProfile.MaximumLength), new(PlayerProfile.MaximumLength),
        new(PlayerProfile.MaximumLength)];
    private readonly StringBuilder _measureBuffer = new(PlayerProfile.MaximumLength);
    private readonly List<Control> _controls = new(16);
    private readonly List<Label> _labels = new(16);
    private IReadOnlyList<LocalProfiles.Summary> _entries = [];
    private string[] _entryNames = [];
    private string[] _entryDetails = [];
    private readonly Func<char, bool> _supportsGlyph;
    private readonly Func<string, bool> _fitsField;
    private KeyboardState _previous;
    private Point? _cursor;
    private bool _mouseDown;
    private bool _armed;
    private bool _redraw = true;
    private bool _loadingDrawn;
    private int _hover = -1;
    private int _field = -1;
    private int _appearance;
    private int _listPage;
    private int _pageSize = 3;
    private int _creditsPage;
    private int _archiveIndex;
    private Point _logical;
    private Rectangle _panel;
    private Rectangle _signBounds;
    private Rectangle _preview;
    private Rectangle _farmImage;
    private TitleKey? _message;
    private double _seconds;
    private readonly string _profileSummaryVersion;
    private TitlePage _returnFromLoading;

    public TitlePage Page { get; private set; }
    public TitleRequest? Pending { get; private set; }
    public bool ExitRequested { get; private set; }
    public bool LoadingDrawn => _loadingDrawn;
    public TitleText Text => _text;

    public TitleScreen(ContentManager content, SpriteFont font, PlayerAssets player, LocalProfiles profiles, TitleText text)
    {
        _font = font;
        _player = player;
        _portrait = player.Sheet.GetFrameRectangle(player["idleDown"].GetFrame(0));
        _profiles = profiles;
        _text = text;
        _landscape = content.Load<Texture2D>("Sprites/UI/TitleLandscape");
        _atlas = content.Load<Texture2D>("Sprites/UI/TitleAtlas");
        if (_landscape.Width != 480 || _landscape.Height != 270 || _atlas.Width != 384 || _atlas.Height != 208)
            throw new InvalidDataException("Dimensões da arte do título inválidas.");
        _supportsGlyph = ch => PlayerProfile.IsAllowedCharacter(ch) && _font.Characters.Contains(ch);
        _fitsField = value => _font.MeasureString(value).X <= Math.Min(FieldWidth - 10, CompactFieldTextWidth);
        _profileSummaryVersion = typeof(TitleScreen).Assembly
            .GetCustomAttribute<System.Reflection.AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0]
            ?? typeof(TitleScreen).Assembly.GetName().Version?.ToString(3) ?? string.Empty;
    }

    private int FieldWidth => _panel.Width - 139;
    public void Reset()
    {
        for (int i = 0; i < _fields.Length; i++) _fields[i] = new(PlayerProfile.MaximumLength);
        _appearance = 0;
        _seconds = 0;
        ExitRequested = false;
        Pending = null;
        _armed = false;
        Show(TitlePage.Main);
    }

    private void Show(TitlePage page)
    {
        Page = page;
        _field = -1;
        _message = null;
        _hover = -1;
        _redraw = true;
        _focus.Reset();
    }

    public void FailStart()
    {
        LocalProfiles.Slot? failed = Pending?.Slot;
        Pending = null;
        Show(_returnFromLoading);
        if (Page == TitlePage.Load)
        {
            ReadCatalog();
            _entries = _entries.Select(entry => entry.Slot == failed
                ? entry with { Status = SaveLoadStatus.Invalid } : entry).ToArray();
            LocalizeEntries();
        }
        _message = TitleKey.GameFailed;
    }

    public void TextInput(char character)
    {
        if (Page != TitlePage.New || _field < 0 || !_armed || char.IsControl(character)) return;
        KeyboardState keys = Keyboard.GetState();
        if (keys.IsKeyDown(Keys.LeftControl) || keys.IsKeyDown(Keys.RightControl)) return;
        _message = _fields[_field].Insert(character, _supportsGlyph, _fitsField) ? null : TitleKey.InvalidCharacter;
    }

    public void Update(TimeSpan elapsed, Point logical, KeyboardState keys, Point? cursor, bool mouseDown,
        int wheelDelta, bool active, Action feedback)
    {
        if (_logical != logical) { _logical = logical; _redraw = true; _focus.Press(-1); }
        EnsureLayout();
        if (!active)
        {
            _armed = false;
            _focus.Press(-1);
            _hover = -1;
            return;
        }
        _seconds += Math.Clamp(elapsed.TotalSeconds, 0, .1);
        if (!_armed)
        {
            _previous = keys;
            _mouseDown = mouseDown;
            _cursor = cursor;
            if (keys.GetPressedKeyCount() == 0 && !mouseDown) _armed = true;
            return;
        }
        if (Page == TitlePage.Loading) return;

        bool shift = keys.IsKeyDown(Keys.LeftShift) || keys.IsKeyDown(Keys.RightShift);
        bool control = keys.IsKeyDown(Keys.LeftControl) || keys.IsKeyDown(Keys.RightControl);
        if (Pressed(Keys.Escape)) { feedback(); Back(); }
        else if (_field >= 0 && (Pressed(Keys.Left) || Pressed(Keys.Right) || Pressed(Keys.Home)
            || Pressed(Keys.End) || Pressed(Keys.Back) || Pressed(Keys.Delete) || control && Pressed(Keys.A)))
        {
            TextEntry field = _fields[_field];
            if (Pressed(Keys.Left) || Pressed(Keys.Right)) field.Move(Pressed(Keys.Left) ? -1 : 1, shift);
            else if (Pressed(Keys.Home) || Pressed(Keys.End)) field.MoveTo(Pressed(Keys.Home) ? 0 : field.Value.Length, shift);
            else if (Pressed(Keys.Back) || Pressed(Keys.Delete)) field.Delete(Pressed(Keys.Back));
            else field.SelectAll();
        }
        else if (Pressed(Keys.Tab) || Pressed(Keys.Left) || Pressed(Keys.Right) || Pressed(Keys.Up) || Pressed(Keys.Down))
        {
            int direction = Pressed(Keys.Left) || Pressed(Keys.Up) || Pressed(Keys.Tab) && shift ? -1 : 1;
            for (int i = 0; i < _controls.Count; i++)
            {
                _focus.Move(_controls.Count, direction);
                if (_controls[_focus.Selected].Action != TitleAction.None)
                {
                    SelectField(_controls[_focus.Selected].Action);
                    break;
                }
            }
        }
        else if (_focus.Selected >= 0 && (Pressed(Keys.Enter) || _field < 0 && Pressed(Keys.Space)))
        {
            feedback();
            Activate(_controls[_focus.Selected]);
        }
        else if (wheelDelta != 0 && Page is TitlePage.Load or TitlePage.Credits)
            PageBy(wheelDelta > 0 ? -1 : 1);
        else
        {
            int hit = Hit(cursor);
            if (cursor != _cursor && hit >= 0 && hit != _hover) feedback();
            _hover = hit;
            if (mouseDown && !_mouseDown) _focus.Press(hit);
            if (!mouseDown && _mouseDown)
            {
                int clicked = _focus.Release(hit);
                if (clicked >= 0)
                {
                    feedback();
                    Control selected = _controls[clicked];
                    Activate(selected);
                    if (_field >= 0 && cursor is Point caretPoint) PlaceCaret(selected.Bounds, caretPoint.X, shift);
                }
            }
        }

        _previous = keys;
        _mouseDown = mouseDown;
        _cursor = cursor;

        bool Pressed(Keys key) => keys.IsKeyDown(key) && _previous.IsKeyUp(key);
    }

    private void PlaceCaret(Rectangle bounds, int x, bool extend)
    {
        TextEntry editor = _fields[_field];
        int offset = x - bounds.X - 4;
        for (int index = 1; index <= editor.Value.Length; index++)
        {
            if (offset > (MeasurePrefix(editor.Value, index - 1) + MeasurePrefix(editor.Value, index)) / 2)
                continue;
            editor.MoveTo(index - 1, extend);
            return;
        }
        editor.MoveTo(editor.Value.Length, extend);
    }

    private int Hit(Point? point)
    {
        if (point is Point cursor)
            for (int i = 0; i < _controls.Count; i++)
                if (_controls[i].Action != TitleAction.None && _controls[i].Bounds.Contains(cursor)) return i;
        return -1;
    }

    private void SelectField(TitleAction action)
    {
        int field = (int)action - (int)TitleAction.Name;
        _field = field is >= 0 and <= 2 ? field : -1;
    }

    private void Activate(Control control)
    {
        TitleAction action = control.Action;
        SelectField(action);
        switch (action)
        {
            case TitleAction.New:
                for (int i = 0; i < _fields.Length; i++) _fields[i] = new(PlayerProfile.MaximumLength);
                _appearance = 0;
                Show(TitlePage.New);
                break;
            case TitleAction.Load:
                _listPage = 0;
                Show(TitlePage.Load);
                ReadCatalog();
                break;
            case TitleAction.Language: Show(TitlePage.Language); break;
            case TitleAction.Credits: _creditsPage = 0; Show(TitlePage.Credits); break;
            case TitleAction.Quit: Show(TitlePage.Quit); break;
            case TitleAction.Back: Back(); break;
            case TitleAction.FarmTypes: Show(TitlePage.FarmTypes); break;
            case TitleAction.Advanced: Show(TitlePage.Advanced); break;
            case TitleAction.Appearance: _appearance = 1 - _appearance; _redraw = true; break;
            case TitleAction.Portuguese: ChangeLanguage("pt-BR"); break;
            case TitleAction.English: ChangeLanguage("en"); break;
            case TitleAction.Previous: PageBy(-1); break;
            case TitleAction.Next: PageBy(1); break;
            case TitleAction.Start: NewGame(); break;
            case TitleAction.OpenSlot: Begin(new(_entries[control.Index].Slot, null)); break;
            case TitleAction.ArchiveSlot: _archiveIndex = control.Index; Show(TitlePage.Archive); break;
            case TitleAction.Yes:
                if (Page == TitlePage.Quit) ExitRequested = true;
                else if (Page == TitlePage.Archive) Archive();
                break;
        }
    }

    private void Back()
    {
        if (Page == TitlePage.Main) return;
        Show(Page is TitlePage.Advanced or TitlePage.FarmTypes ? TitlePage.New
            : Page == TitlePage.Archive ? TitlePage.Load : TitlePage.Main);
    }

    private void NewGame()
    {
        var profile = new PlayerProfile(1, _fields[0].Value.Trim(), _fields[1].Value.Trim(),
            _fields[2].Value.Trim(), _appearance);
        if (!PlayerProfile.IsValid(profile.Name, true) || !PlayerProfile.IsValid(profile.Farm, true))
        {
            _message = TitleKey.InvalidFields;
            return;
        }
        try { Begin(new(_profiles.Allocate(), profile)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { _message = TitleKey.Occupied; }
    }

    private void Begin(TitleRequest request)
    {
        _returnFromLoading = Page;
        Pending = request;
        _loadingDrawn = false;
        Show(TitlePage.Loading);
    }

    private void ReadCatalog()
    {
        _entries = [];
        try { _entries = _profiles.List(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { _message = TitleKey.CatalogFailed; }
        LocalizeEntries();
    }

    private void LocalizeEntries()
    {
        _entryNames = new string[_entries.Count];
        _entryDetails = new string[_entries.Count];
        for (int i = 0; i < _entries.Count; i++)
        {
            LocalProfiles.Summary entry = _entries[i];
            _entryNames[i] = Fit(entry.Profile is { } profile ? $"{profile.Name} / {profile.Farm}" : _text[TitleKey.Legacy], 145);
            _entryDetails[i] = entry.Status switch
            {
                SaveLoadStatus.Loaded => entry.Date is { } date ? _text.Date(date) : string.Empty,
                SaveLoadStatus.UnsupportedVersion => _text[TitleKey.UnsupportedSlot],
                SaveLoadStatus.IoError => _text[TitleKey.SlotReadError],
                _ => _text[TitleKey.BadSlot],
            };
        }
    }

    private string Fit(string text, int width)
    {
        if (_font.MeasureString(text).X <= width) return text;
        int length = text.Length;
        while (length > 0 && _font.MeasureString(text[..length] + "...").X > width) length--;
        return text[..length] + "...";
    }

    private void ChangeLanguage(string language)
    {
        try
        {
            if (_profiles.SelectLanguage(language)) { _text.SetLanguage(language); _redraw = true; return; }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        _message = TitleKey.LanguageFailed;
    }

    private void Archive()
    {
        try
        {
            _profiles.Archive(_entries[_archiveIndex]);
            Show(TitlePage.Load);
            ReadCatalog();
            _message = TitleKey.Archived;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            _message = TitleKey.ArchiveFailed;
        }
    }

    private void PageBy(int delta)
    {
        if (Page == TitlePage.Load)
            _listPage = Math.Clamp(_listPage + delta, 0, Math.Max(0, (_entries.Count - 1) / _pageSize));
        else if (Page == TitlePage.Credits)
            _creditsPage = Math.Clamp(_creditsPage + delta, 0, 1);
        _redraw = true;
        _focus.Reset();
    }

    // O diagnóstico aciona os mesmos controles e valida a presença deles em cada tela.
    internal void Exercise(TitleAction action, int index = -1)
    {
        EnsureLayout();
        int control = _controls.FindIndex(value => value.Action == action && (index < 0 || value.Index == index));
        if (control < 0) throw new InvalidOperationException($"Controle indisponível no roteiro: {Page}/{action}.");
        Activate(_controls[control]);
    }

    internal void ExerciseProfile(string name, TitleAction action)
    {
        for (int i = 0; i < _entries.Count; i++)
            if (_entries[i].Profile?.Name == name)
            {
                _listPage = i / _pageSize;
                _redraw = true;
                Exercise(action, i);
                return;
            }
        throw new InvalidOperationException("Partida ausente no roteiro.");
    }

    internal void ExerciseText(string value)
    {
        if (Page != TitlePage.New || _field < 0) throw new InvalidOperationException("Campo fora do roteiro.");
        foreach (char character in value)
            if (!_fields[_field].Insert(character, _supportsGlyph, _fitsField)) throw new InvalidOperationException("Texto de teste inválido.");
    }
}
