namespace CCChaos.Game.ContentValidation;

/// <summary>Executa a validação headless e traduz o relatório em um código de saída de CLI.</summary>
internal static class ContentValidationCommand
{
    internal const int Success = 0;
    internal const int ContentErrors = 1;

    /// <summary>Valida a raiz informada, escreve os diagnósticos e retorna 0 ou 1.</summary>
    public static int Run(string contentRoot, TextWriter output, TextWriter error)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(contentRoot);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        ContentValidationReport report = ContentValidator.Validate(contentRoot);
        report.WriteTo(output);
        if (!report.HasErrors) return Success;

        string errorLabel = report.ErrorCount == 1 ? "erro" : "erros";
        error.WriteLine($"Validação de conteúdo falhou: {report.ErrorCount} {errorLabel}.");
        return ContentErrors;
    }
}
