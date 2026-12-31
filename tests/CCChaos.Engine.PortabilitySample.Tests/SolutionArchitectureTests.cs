using System.Xml.Linq;
using Xunit;

namespace CCChaos.Engine.PortabilitySample.Tests;

/// <summary>
/// Verificação arquitetural da solução real: referências de projeto, dependências transitivas,
/// ciclos, grafo aprovado e regra dos módulos compartilhados de gameplay.
/// </summary>
public sealed class SolutionArchitectureTests
{
    private static readonly Dictionary<string, string[]> ApprovedEdges = new(StringComparer.Ordinal)
    {
        ["CCChaos.Engine"] = [],
        ["CCChaos.Game"] = ["CCChaos.Engine"],
        ["CCChaos.Engine.PortabilitySample"] = ["CCChaos.Engine"],
        ["CCChaos.Engine.Tests"] = ["CCChaos.Engine", "CCChaos.Game"],
        ["CCChaos.Engine.Contracts.Tests"] = ["CCChaos.Engine"],
        ["CCChaos.Engine.PortabilitySample.Tests"] =
            ["CCChaos.Engine.PortabilitySample", "CCChaos.Engine"],
    };

    [Fact]
    public void AllProjectReferencesResolveAndGraphHasNoCycle()
    {
        Dictionary<string, string[]> graph = ReadProjectGraph(out string root);
        Assert.Equal(ApprovedEdges.Keys.OrderBy(key => key, StringComparer.Ordinal),
            graph.Keys.OrderBy(key => key, StringComparer.Ordinal));

        foreach ((string project, string[] references) in graph)
        foreach (string reference in references)
            Assert.True(graph.ContainsKey(reference),
                $"Projeto '{project}' referencia '{reference}', que não existe em {root}.");

        string? cycle = FindCycle(graph);
        Assert.True(cycle is null, $"Ciclo de dependências de projeto detectado: {cycle}.");
    }

    [Fact]
    public void ProjectGraphMatchesApprovedEdges()
    {
        Dictionary<string, string[]> graph = ReadProjectGraph(out _);
        foreach ((string project, string[] expected) in ApprovedEdges)
        {
            string[] actual = graph[project].OrderBy(name => name, StringComparer.Ordinal).ToArray();
            string[] wanted = expected.OrderBy(name => name, StringComparer.Ordinal).ToArray();
            Assert.Equal(wanted, actual);
        }
    }

    [Fact]
    public void TransitiveDependencyClosuresRespectApprovedLayers()
    {
        Dictionary<string, string[]> graph = ReadProjectGraph(out _);
        Assert.Empty(Closure(graph, "CCChaos.Engine"));
        Assert.Equal(["CCChaos.Engine"], Closure(graph, "CCChaos.Game"));
        Assert.Equal(["CCChaos.Engine"], Closure(graph, "CCChaos.Engine.PortabilitySample"));
        Assert.Equal(["CCChaos.Engine", "CCChaos.Engine.PortabilitySample"],
            Closure(graph, "CCChaos.Engine.PortabilitySample.Tests"));
        Assert.Equal(["CCChaos.Engine"], Closure(graph, "CCChaos.Engine.Contracts.Tests"));
        Assert.Equal(["CCChaos.Engine", "CCChaos.Game"], Closure(graph, "CCChaos.Engine.Tests"));

        Assert.DoesNotContain("CCChaos.Game", Closure(graph, "CCChaos.Engine"));
        Assert.DoesNotContain("CCChaos.Game", Closure(graph, "CCChaos.Engine.PortabilitySample"));
        Assert.DoesNotContain("CCChaos.Game", Closure(graph, "CCChaos.Engine.PortabilitySample.Tests"));
        Assert.DoesNotContain("CCChaos.Game", Closure(graph, "CCChaos.Engine.Contracts.Tests"));
    }

    [Fact]
    public void SharedGameplayModulesNeverReferenceGame()
    {
        Dictionary<string, string[]> graph = ReadProjectGraph(out _);
        string[] shared = graph.Keys
            .Where(name => name.StartsWith("CCChaos.Gameplay.", StringComparison.Ordinal))
            .ToArray();
        foreach (string module in shared)
        {
            string[] closure = Closure(graph, module);
            Assert.DoesNotContain("CCChaos.Game", closure);
            Assert.Contains("CCChaos.Engine", closure);
        }
        // Nenhum módulo compartilhado existe nesta fase (F33-003); a regra permanece ativa.
    }

    private static string[] Closure(Dictionary<string, string[]> graph, string start)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var pending = new Stack<string>();
        foreach (string reference in graph[start]) pending.Push(reference);
        while (pending.Count > 0)
        {
            string current = pending.Pop();
            if (!seen.Add(current)) continue;
            foreach (string next in graph[current]) pending.Push(next);
        }
        return seen.OrderBy(name => name, StringComparer.Ordinal).ToArray();
    }

    private static string? FindCycle(Dictionary<string, string[]> graph)
    {
        var visiting = new HashSet<string>(StringComparer.Ordinal);
        var visited = new HashSet<string>(StringComparer.Ordinal);
        var stack = new List<string>();
        string? Search(string node)
        {
            if (visiting.Contains(node))
            {
                int start = stack.IndexOf(node);
                return string.Join(" -> ", stack.Skip(start).Append(node));
            }
            if (!visited.Add(node)) return null;
            visiting.Add(node);
            stack.Add(node);
            foreach (string reference in graph[node])
            {
                if (!graph.ContainsKey(reference)) continue;
                string? cycle = Search(reference);
                if (cycle is not null) return cycle;
            }
            stack.RemoveAt(stack.Count - 1);
            visiting.Remove(node);
            return null;
        }
        foreach (string node in graph.Keys.OrderBy(name => name, StringComparer.Ordinal))
        {
            string? cycle = Search(node);
            if (cycle is not null) return cycle;
        }
        return null;
    }

    private static Dictionary<string, string[]> ReadProjectGraph(out string root)
    {
        root = FindRepositoryRoot();
        var graph = new Dictionary<string, string[]>(StringComparer.Ordinal);
        foreach (string path in Directory.EnumerateFiles(root, "*.csproj", SearchOption.AllDirectories)
                     .Where(IsProjectFile)
                     .OrderBy(path => path, StringComparer.Ordinal))
        {
            string name = Path.GetFileNameWithoutExtension(path);
            XDocument document = XDocument.Load(path);
            string[] references = document.Descendants()
                .Where(element => element.Name.LocalName == "ProjectReference")
                .Select(element => ResolveReference(path, (string?)element.Attribute("Include") ?? string.Empty))
                .OrderBy(reference => reference, StringComparer.Ordinal)
                .ToArray();
            Assert.True(graph.TryAdd(name, references), $"Projeto '{name}' duplicado na solução.");
        }
        return graph;
    }

    private static bool IsProjectFile(string path)
    {
        string normalized = Normalize(path);
        return !normalized.Contains("/bin/", StringComparison.Ordinal)
            && !normalized.Contains("/obj/", StringComparison.Ordinal)
            && !normalized.Contains("/artifacts/", StringComparison.Ordinal)
            && !normalized.Contains("/.git/", StringComparison.Ordinal);
    }

    private static string ResolveReference(string projectPath, string include)
    {
        string full = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(projectPath)!, Normalize(include)));
        Assert.True(File.Exists(full),
            $"Referência de projeto inexistente em '{projectPath}': '{include}'.");
        return Path.GetFileNameWithoutExtension(full);
    }

    private static string Normalize(string path) => path.Replace('\\', '/');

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
}
