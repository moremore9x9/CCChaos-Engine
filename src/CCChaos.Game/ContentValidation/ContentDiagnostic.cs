namespace CCChaos.Game.ContentValidation;

/// <summary>Severidade de conteúdo; avisos não impedem o carregamento do runtime.</summary>
internal enum ContentDiagnosticSeverity
{
    Error,
    Warning,
}

/// <summary>Problema de conteúdo com caminho relativo, localização opcional e requisito esperado.</summary>
internal readonly record struct ContentDiagnostic(
    ContentDiagnosticSeverity Severity,
    string Path,
    string? Location,
    string? Name,
    string Message,
    string Requirement)
{
    public string SeverityLabel => Severity == ContentDiagnosticSeverity.Error ? "erro" : "aviso";
}
