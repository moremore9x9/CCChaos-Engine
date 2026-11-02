using System.Globalization;
using CCChaos.Engine.Rendering;
using CCChaos.Engine.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CCChaos.Game;

// Empresta fonte/renderer; a caixa usa o pixel do renderer e não cria recursos gráficos.
internal sealed class DemoDialogue
{
    private readonly SpriteFont _font;
    private readonly DemoText _text;
    private readonly Rectangle _bounds;
    private readonly Vector2 _bodyPosition;
    private readonly DialogueSession _session = new();
    private DialogueCatalog.Entry? _entry;
    private string _pageLabel = "";
    private Vector2 _pagePosition;

    public bool IsOpen => _session.IsOpen;
    public float TextWidth => _bounds.Width - 16;
    public float TextHeight { get; }
    public int LinesPerPage { get; }

    public DemoDialogue(SpriteFont font, DemoConfiguration configuration)
    {
        _font = font;
        _text = configuration.Text;
        int height = Math.Min(120, configuration.Rendering.InternalHeight - 16);
        _bounds = new Rectangle(8, configuration.Rendering.InternalHeight - height - 8,
            configuration.Rendering.InternalWidth - 16, height);
        _bodyPosition = new Vector2(_bounds.X + 8, _bounds.Y + 8 + font.LineSpacing + 4);
        TextHeight = _bounds.Bottom - 8 - font.LineSpacing - 6 - _bodyPosition.Y;
        if (font.LineSpacing <= 0 || TextWidth <= 0 || TextHeight < font.LineSpacing)
            throw new ArgumentException("A resolução interna não comporta a caixa de diálogo.", nameof(configuration));
        LinesPerPage = (int)(TextHeight / font.LineSpacing);
        ValidateSingleLine(_text.DialogueAdvanceHint);
        ValidateSingleLine(_text.DialogueCloseHint);
    }

    public void ValidateEntry(DialogueCatalog.Entry entry)
    {
        ValidateSingleLine(entry.Speaker);
        for (int i = 0; i < entry.Pages.Count; i++)
        {
            string label = string.Format(CultureInfo.InvariantCulture, _text.DialoguePageFormat, i + 1, entry.Pages.Count);
            ValidateSingleLine(label);
            if (_font.MeasureString(entry.Speaker).X + _font.MeasureString(label).X + 12 > TextWidth)
                throw new InvalidDataException($"Cabeçalho do diálogo '{entry.Id}' não cabe na caixa.");
        }
    }

    public void Open(DialogueCatalog.Entry entry)
    {
        _session.Open(entry.Pages);
        _entry = entry;
        RefreshPageLabel();
    }

    public void Advance()
    {
        if (_session.Advance()) RefreshPageLabel();
        else _entry = null;
    }

    public void Close()
    {
        _session.Close();
        _entry = null;
        _pageLabel = "";
    }

    public void Draw(SpriteRenderer renderer)
    {
        if (!IsOpen) return;
        renderer.DrawRectangle(_bounds, new Color(20, 27, 39));
        renderer.DrawRectangle(new Rectangle(_bounds.X, _bounds.Y, _bounds.Width, 2), Color.Wheat);
        renderer.DrawRectangle(new Rectangle(_bounds.X, _bounds.Bottom - 2, _bounds.Width, 2), Color.Wheat);
        renderer.DrawRectangle(new Rectangle(_bounds.X, _bounds.Y, 2, _bounds.Height), Color.Wheat);
        renderer.DrawRectangle(new Rectangle(_bounds.Right - 2, _bounds.Y, 2, _bounds.Height), Color.Wheat);
        renderer.DrawText(_font, _entry!.Speaker, new Vector2(_bounds.X + 8, _bounds.Y + 8), Color.Gold);
        renderer.DrawText(_font, _pageLabel, _pagePosition, Color.LightGray);
        renderer.DrawText(_font, _session.CurrentText!, _bodyPosition, Color.White);
        string hint = _session.PageIndex + 1 == _session.PageCount ? _text.DialogueCloseHint : _text.DialogueAdvanceHint;
        renderer.DrawText(_font, hint, new Vector2(_bounds.X + 8, _bounds.Bottom - 8 - _font.LineSpacing), Color.LightGray);
    }

    private void RefreshPageLabel()
    {
        _pageLabel = string.Format(CultureInfo.InvariantCulture, _text.DialoguePageFormat, _session.PageIndex + 1, _session.PageCount);
        _pagePosition = new Vector2(_bounds.Right - 8 - _font.MeasureString(_pageLabel).X, _bounds.Y + 8);
    }

    private void ValidateSingleLine(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) throw new InvalidDataException("Cabeçalho/controle de diálogo vazio.");
        foreach (char character in text)
            if (!_font.Characters.Contains(character)) throw new InvalidDataException("Cabeçalho/controle usa caractere ausente na fonte.");
        if (text.IndexOfAny(['\r', '\n', '\t']) >= 0 || _font.MeasureString(text).X > TextWidth
            || _font.MeasureString(text).Y > _font.LineSpacing)
            throw new InvalidDataException("Um texto do cabeçalho/controle de diálogo não cabe em uma linha.");
    }
}
