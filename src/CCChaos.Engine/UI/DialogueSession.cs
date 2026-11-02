namespace CCChaos.Engine.UI;

/// <summary>Sessão de páginas imutáveis, independente de conteúdo, input e gráficos.</summary>
public sealed class DialogueSession
{
    private string[] _pages = [];
    public bool IsOpen => _pages.Length != 0;
    public int PageIndex { get; private set; } = -1;
    public int PageCount => _pages.Length;
    public string? CurrentText => IsOpen ? _pages[PageIndex] : null;

    /// <summary>Copia as páginas e rejeita substituição de uma conversa aberta, preservando a sessão anterior.</summary>
    public void Open(IReadOnlyList<string> pages)
    {
        ArgumentNullException.ThrowIfNull(pages);
        if (IsOpen) throw new InvalidOperationException("Já existe um diálogo aberto.");
        if (pages.Count == 0) throw new ArgumentException("O diálogo precisa conter páginas.", nameof(pages));
        var copy = new string[pages.Count];
        for (int i = 0; i < copy.Length; i++)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(pages[i]);
            copy[i] = pages[i];
        }
        _pages = copy;
        PageIndex = 0;
    }

    /// <summary>Retorna true se outra página permanece aberta; a última confirmação fecha a sessão.</summary>
    public bool Advance()
    {
        if (!IsOpen) throw new InvalidOperationException("Não existe diálogo aberto.");
        if (PageIndex + 1 == _pages.Length) { Close(); return false; }
        PageIndex++;
        return true;
    }

    public void Close()
    {
        _pages = [];
        PageIndex = -1;
    }
}
