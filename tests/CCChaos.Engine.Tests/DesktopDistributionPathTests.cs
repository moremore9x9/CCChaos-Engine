using CCChaos.Game;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class DesktopDistributionPathTests
{
    [Fact]
    public void LinuxDataRootUsesAbsoluteXdgWithUnicodeIndependentOfCurrentDirectory()
    {
        string xdg = Path.Combine(Path.GetTempPath(), "Dados da versão α");
        Assert.Equal(Path.Combine(xdg, "CCChaos", "Demo"),
            DesktopStorageLocation.ResolveLinuxDistributionPath(xdg, ""));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("relative")]
    [InlineData("")]
    public void LinuxDataRootFallsBackToHome(string? xdg)
    {
        string home = Path.Combine(Path.GetTempPath(), "raiz sintética");
        Assert.Equal(Path.Combine(home, ".local", "share", "CCChaos", "Demo"),
            DesktopStorageLocation.ResolveLinuxDistributionPath(xdg, home));
    }

    [Fact]
    public void InsufficientRootsCannotFallBackToInstallationOrWorkingDirectory()
    {
        Assert.Throws<IOException>(() => DesktopStorageLocation.ResolveLinuxDistributionPath("relative", ""));
    }
}
