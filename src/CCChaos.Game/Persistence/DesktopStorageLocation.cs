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
    public static DesktopStorageLocation ForDistribution()
    {
        if (!OperatingSystem.IsLinux()) return new DesktopStorageLocation();
        return new DesktopStorageLocation(ResolveLinuxDistributionPath(
            Environment.GetEnvironmentVariable("XDG_DATA_HOME"),
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)));
    }

    internal static string ResolveLinuxDistributionPath(string? xdgDataHome, string home)
    {
        if (!string.IsNullOrEmpty(xdgDataHome) && Path.IsPathFullyQualified(xdgDataHome))
            return Path.GetFullPath(Path.Combine(xdgDataHome, "CCChaos", "Demo"));
        if (!Path.IsPathFullyQualified(home))
            throw new IOException("Não foi possível determinar o diretório de dados do usuário.");
        return Path.Combine(home, ".local", "share", "CCChaos", "Demo");
    }
}
