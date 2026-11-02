using CCChaos.Engine.Persistence;

namespace CCChaos.Game;

internal sealed class DesktopStorageLocation : IStorageLocation
{
    public string DirectoryPath { get; }

    public DesktopStorageLocation(string? directory = null)
    {
        if (directory is null)
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(root)) throw new IOException("O sistema não informou o diretório de dados locais do usuário.");
            directory = Path.Combine(root, "CCChaos", "Demo");
        }
        if (!Path.IsPathFullyQualified(directory)) throw new ArgumentException("O diretório de saves deve ser absoluto.", nameof(directory));
        DirectoryPath = Path.GetFullPath(directory);
    }
}
