using System.Reflection;
using System.Xml.Linq;
using CCChaos.Engine.Maps;
using CCChaos.Engine.PortabilitySample;
using CCChaos.Engine.World;
using Xunit;

namespace CCChaos.Engine.PortabilitySample.Tests;

public sealed class SampleArchitectureTests
{
    [Fact]
    public void SampleProjectClosureNeverReferencesGame()
    {
        string root = FindRepositoryRoot();
        string sampleProject = Path.Combine(root, "src", "CCChaos.Engine.PortabilitySample",
            "CCChaos.Engine.PortabilitySample.csproj");
        HashSet<string> closure = CollectProjectClosure(sampleProject);

        Assert.Contains("CCChaos.Engine.PortabilitySample", closure);
        Assert.Contains("CCChaos.Engine", closure);
        Assert.DoesNotContain("CCChaos.Game", closure);
        Assert.Equal(2, closure.Count);
    }

    [Fact]
    public void SampleReferencesOnlyEngineAndMonoGamePackages()
    {
        string root = FindRepositoryRoot();
        string path = Path.Combine(root, "src", "CCChaos.Engine.PortabilitySample",
            "CCChaos.Engine.PortabilitySample.csproj");
        XDocument document = XDocument.Load(path);
        List<string> projects = document.Descendants()
            .Where(element => element.Name.LocalName == "ProjectReference")
            .Select(element => (string?)element.Attribute("Include") ?? string.Empty)
            .ToList();
        List<string> packages = document.Descendants()
            .Where(element => element.Name.LocalName == "PackageReference")
            .Select(element => (string?)element.Attribute("Include") ?? string.Empty)
            .ToList();

        Assert.Equal(["../CCChaos.Engine/CCChaos.Engine.csproj"], projects.Select(NormalizePath));
        Assert.Contains("MonoGame.Framework.DesktopGL", packages);
        Assert.DoesNotContain(packages, package => package.Contains("CCChaos", StringComparison.Ordinal));
    }

    [Fact]
    public void EngineAndSampleAssembliesDoNotReferenceGame()
    {
        Assembly sample = typeof(PortabilitySampleGame).Assembly;
        Assembly engine = typeof(WorldState).Assembly;
        Assert.Equal("CCChaos.Engine.PortabilitySample", sample.GetName().Name);
        Assert.Equal("CCChaos.Engine", engine.GetName().Name);

        string[] sampleReferences = sample.GetReferencedAssemblies().Select(name => name.Name ?? string.Empty).ToArray();
        string[] engineReferences = engine.GetReferencedAssemblies().Select(name => name.Name ?? string.Empty).ToArray();
        Assert.Contains("CCChaos.Engine", sampleReferences);
        Assert.DoesNotContain("CCChaos.Game", sampleReferences);
        Assert.DoesNotContain("CCChaos.Game", engineReferences);
        Assert.DoesNotContain("CCChaos.Engine.PortabilitySample", engineReferences);

        string depsPath = Path.Combine(AppContext.BaseDirectory, "CCChaos.Engine.PortabilitySample.Tests.deps.json");
        if (File.Exists(depsPath))
            Assert.DoesNotContain("CCChaos.Game", File.ReadAllText(depsPath), StringComparison.Ordinal);
        Assert.False(File.Exists(Path.Combine(AppContext.BaseDirectory, "CCChaos.Game.dll")));
    }

    [Fact]
    public void EngineProjectHasNoProjectReferencesAndGameStillReferencesEngine()
    {
        string root = FindRepositoryRoot();
        XDocument engine = XDocument.Load(Path.Combine(root, "src", "CCChaos.Engine", "CCChaos.Engine.csproj"));
        Assert.DoesNotContain(engine.Descendants(), element => element.Name.LocalName == "ProjectReference");

        XDocument game = XDocument.Load(Path.Combine(root, "src", "CCChaos.Game", "CCChaos.Game.csproj"));
        string[] references = game.Descendants()
            .Where(element => element.Name.LocalName == "ProjectReference")
            .Select(element => NormalizePath((string?)element.Attribute("Include") ?? string.Empty))
            .ToArray();
        Assert.Contains("../CCChaos.Engine/CCChaos.Engine.csproj", references);
    }

    [Fact]
    public void SampleContentUsesOwnMapsTilesAndObjectVocabulary()
    {
        string root = FindRepositoryRoot();
        string maps = Path.Combine(root, "src", "CCChaos.Engine.PortabilitySample", "Content", "Maps");
        string[] files = Directory.GetFiles(maps, "*.json").Select(Path.GetFileName).OrderBy(name => name).ToArray()!;
        Assert.Equal(["courtyard.json", "terrace.json"], files);

        foreach (string area in new[] { SampleRules.CourtyardArea, SampleRules.TerraceArea })
        {
            TileMap map = TiledMapReader.Load(Path.Combine(maps, area + ".json"));
            Assert.Equal(24, map.Width);
            Assert.Equal(14, map.Height);
            Assert.Equal("DriftTiles", map.TileSets.Single().Name);
            Assert.All(map.Objects, item => Assert.StartsWith("drift.", item.Type, StringComparison.Ordinal));
            Assert.Equal(area, map.Properties["mapId"].GetString());
        }
    }

    private static HashSet<string> CollectProjectClosure(string projectPath)
    {
        var closure = new HashSet<string>(StringComparer.Ordinal);
        var pending = new Stack<string>();
        pending.Push(Path.GetFullPath(projectPath));
        while (pending.Count > 0)
        {
            string current = pending.Pop();
            string name = Path.GetFileNameWithoutExtension(current);
            if (!closure.Add(name)) continue;
            XDocument document = XDocument.Load(current);
            foreach (XElement reference in document.Descendants()
                         .Where(element => element.Name.LocalName == "ProjectReference"))
            {
                string include = NormalizePath((string?)reference.Attribute("Include") ?? string.Empty);
                pending.Push(Path.GetFullPath(Path.Combine(Path.GetDirectoryName(current)!, include)));
            }
        }
        return closure;
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "CCChaos.sln"))) return directory.FullName;
            directory = directory.Parent;
        }
        throw new InvalidOperationException("Raiz do repositório não localizada.");
    }

    private static string NormalizePath(string path) => path.Replace('\\', '/');
}
