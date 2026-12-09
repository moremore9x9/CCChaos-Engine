namespace CCChaos.Game.ContentValidation;

/// <summary>Acumula diagnósticos e os apresenta em ordem ordinal determinística.</summary>
internal sealed class ContentValidationReport
{
    private readonly List<ContentDiagnostic> _diagnostics = [];
    private int _errorCount;
    private int _warningCount;

    public int ErrorCount => _errorCount;
    public int WarningCount => _warningCount;
    public bool HasErrors => _errorCount > 0;

    /// <summary>Cópia ordenada por caminho, localização, nome, mensagem e requisito.</summary>
    public IReadOnlyList<ContentDiagnostic> Diagnostics
    {
        get
        {
            ContentDiagnostic[] sorted = [.. _diagnostics];
            Array.Sort(sorted, Compare);
            return Array.AsReadOnly(sorted);
        }
    }

    public void Error(string path, string? location, string? name, string message, string requirement) =>
        Add(ContentDiagnosticSeverity.Error, path, location, name, message, requirement);

    public void Warning(string path, string? location, string? name, string message, string requirement) =>
        Add(ContentDiagnosticSeverity.Warning, path, location, name, message, requirement);

    /// <summary>Remove diagnósticos auxiliares de fixtures legadas sem alterar a validação de produção.</summary>
    internal void RemoveWhere(Func<ContentDiagnostic, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        _diagnostics.RemoveAll(diagnostic =>
        {
            if (!predicate(diagnostic)) return false;
            if (diagnostic.Severity == ContentDiagnosticSeverity.Error) _errorCount--;
            else _warningCount--;
            return true;
        });
    }

    public void WriteTo(TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(output);
        foreach (ContentDiagnostic diagnostic in Diagnostics)
        {
            string location = diagnostic.Location is null ? string.Empty : $" ({diagnostic.Location})";
            string name = diagnostic.Name is null ? string.Empty : $": {diagnostic.Name}";
            output.WriteLine(FormattableString.Invariant(
                $"{diagnostic.SeverityLabel}: {diagnostic.Path}{location}{name} — {diagnostic.Message} Esperado: {diagnostic.Requirement}"));
        }
        string errorLabel = _errorCount == 1 ? "erro" : "erros";
        string warningLabel = _warningCount == 1 ? "aviso" : "avisos";
        output.WriteLine(FormattableString.Invariant(
            $"Validação de conteúdo: {_errorCount} {errorLabel}, {_warningCount} {warningLabel}."));
    }

    private void Add(ContentDiagnosticSeverity severity, string path, string? location, string? name,
        string message, string requirement)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        ArgumentException.ThrowIfNullOrWhiteSpace(requirement);
        _diagnostics.Add(new ContentDiagnostic(severity, path, location, name, message, requirement));
        if (severity == ContentDiagnosticSeverity.Error) _errorCount++;
        else _warningCount++;
    }

    private static int Compare(ContentDiagnostic left, ContentDiagnostic right)
    {
        int result = StringComparer.Ordinal.Compare(left.Path, right.Path);
        if (result != 0) return result;
        result = StringComparer.Ordinal.Compare(left.Location ?? string.Empty, right.Location ?? string.Empty);
        if (result != 0) return result;
        result = StringComparer.Ordinal.Compare(left.Name ?? string.Empty, right.Name ?? string.Empty);
        if (result != 0) return result;
        result = StringComparer.Ordinal.Compare(left.Message, right.Message);
        if (result != 0) return result;
        result = StringComparer.Ordinal.Compare(left.Requirement, right.Requirement);
        if (result != 0) return result;
        return left.Severity.CompareTo(right.Severity);
    }
}
