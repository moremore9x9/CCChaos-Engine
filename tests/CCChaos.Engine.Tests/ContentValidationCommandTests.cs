using CCChaos.Game.ContentValidation;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class ContentValidationCommandTests
{
    private static string RepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "CCChaos.sln")))
            directory = directory.Parent;
        return directory?.FullName
            ?? throw new InvalidOperationException("Raiz do repositório não encontrada a partir do diretório de testes.");
    }

    private static string CurrentContentRoot() => Path.Combine(RepositoryRoot(), "src", "CCChaos.Game");

    [Fact]
    public void ValidContentReturnsSuccessAndWritesSummary()
    {
        var output = new StringWriter();
        var error = new StringWriter();

        int exitCode = ContentValidationCommand.Run(CurrentContentRoot(), output, error);

        Assert.Equal(ContentValidationCommand.Success, exitCode);
        Assert.Contains("Validação de conteúdo: 0 erros, 0 avisos.", output.ToString(), StringComparison.Ordinal);
        Assert.Equal(string.Empty, error.ToString());
    }

    [Fact]
    public void InvalidContentReturnsFailureAndWritesDiagnostics()
    {
        string root = Path.Combine(Path.GetTempPath(), "ccchaos-content-command-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var output = new StringWriter();
            var error = new StringWriter();

            int exitCode = ContentValidationCommand.Run(root, output, error);

            Assert.Equal(ContentValidationCommand.ContentErrors, exitCode);
            Assert.Contains("erro: Content", output.ToString(), StringComparison.Ordinal);
            Assert.Contains("Validação de conteúdo falhou:", error.ToString(), StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void BlankRootIsRejected()
    {
        Assert.Throws<ArgumentException>(() =>
            ContentValidationCommand.Run(" ", new StringWriter(), new StringWriter()));
    }
}
