using System.Text;
using System.Text.Json.Nodes;
using CCChaos.Game.ContentValidation;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class ContentValidatorTests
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

    private static string CreateFixture()
    {
        string root = Path.Combine(Path.GetTempPath(), "ccchaos-content-validation-" + Guid.NewGuid().ToString("N"));
        string source = Path.Combine(CurrentContentRoot(), "Data");
        string destination = Path.Combine(root, "Data");
        foreach (string file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            string target = Path.Combine(destination, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }
        return root;
    }

    private static void DeleteFixture(string root)
    {
        if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }

    private static string FixturePath(string root, string relative) =>
        Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));

    private static string ReadFixture(string root, string relative) => File.ReadAllText(FixturePath(root, relative));

    private static void WriteFixture(string root, string relative, string content) =>
        File.WriteAllText(FixturePath(root, relative), content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

    [Fact]
    public void CurrentContentPassesWithoutErrors()
    {
        ContentValidationReport report = ContentValidator.Validate(CurrentContentRoot());

        Assert.False(report.HasErrors);
        Assert.Equal(0, report.ErrorCount);
        Assert.Equal(0, report.WarningCount);
        Assert.Empty(report.Diagnostics);
    }

    [Fact]
    public void MissingDataDirectoryReportsARootError()
    {
        string root = Path.Combine(Path.GetTempPath(), "ccchaos-content-validation-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            ContentValidationReport report = ContentValidator.Validate(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Data", diagnostic.Path);
            Assert.True(diagnostic.Message.Contains("não existe", StringComparison.Ordinal));
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void MissingSettingsReportsTheRootDependencyOnce()
    {
        string root = CreateFixture();
        try
        {
            File.Delete(FixturePath(root, "Data/settings.json"));
            ContentValidationReport report = ContentValidator.Validate(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Data/settings.json", diagnostic.Path);
            Assert.True(diagnostic.Message.Contains("ausente", StringComparison.Ordinal));
            Assert.DoesNotContain(report.Diagnostics, item => item.Path.Contains("Maps/", StringComparison.Ordinal));
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void MalformedJsonReportsRelativePathAndLocation()
    {
        string root = CreateFixture();
        try
        {
            WriteFixture(root, "Data/props.json", "{ \"textureAsset\": \"Textures/Props\", \"props\": {");
            ContentValidationReport report = ContentValidator.Validate(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Data/props.json", diagnostic.Path);
            Assert.NotNull(diagnostic.Location);
            Assert.StartsWith("linha 1, byte ", diagnostic.Location);
            Assert.Contains("Conteúdo JSON inválido", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void MultipleIndependentErrorsAreReportedTogether()
    {
        string root = CreateFixture();
        try
        {
            WriteFixture(root, "Data/props.json", "{");
            WriteFixture(root, "Data/dialogue.json", "{ \"dialogues\": [] }");
            WriteFixture(root, "Data/player-animation.json", "{ \"textureAsset\": \"Textures/Player\" }");
            ContentValidationReport report = ContentValidator.Validate(root);

            Assert.Equal(3, report.ErrorCount);
            Assert.Equal(3, report.Diagnostics.Count(item => item.Severity == ContentDiagnosticSeverity.Error));
            Assert.Contains(report.Diagnostics, item => item.Path == "Data/props.json");
            Assert.Contains(report.Diagnostics, item => item.Path == "Data/dialogue.json");
            Assert.Contains(report.Diagnostics, item => item.Path == "Data/player-animation.json");
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void DiagnosticsAreDeterministicAndOrdinal()
    {
        string root = CreateFixture();
        try
        {
            WriteFixture(root, "Data/props.json", "{");
            WriteFixture(root, "Data/dialogue.json", "{ \"dialogues\": [] }");
            ContentValidationReport first = ContentValidator.Validate(root);
            ContentValidationReport second = ContentValidator.Validate(root);

            string[] firstIdentity = [.. first.Diagnostics.Select(item =>
                $"{item.Severity}|{item.Path}|{item.Location}|{item.Name}|{item.Message}|{item.Requirement}")];
            string[] secondIdentity = [.. second.Diagnostics.Select(item =>
                $"{item.Severity}|{item.Path}|{item.Location}|{item.Name}|{item.Message}|{item.Requirement}")];
            Assert.Equal(firstIdentity, secondIdentity);

            string[] paths = [.. first.Diagnostics.Select(item => item.Path)];
            Assert.Equal(paths.OrderBy(path => path, StringComparer.Ordinal), paths);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void MapPathTraversalIsRejected()
    {
        string root = CreateFixture();
        try
        {
            JsonNode settings = JsonNode.Parse(ReadFixture(root, "Data/settings.json"))!;
            settings["mapFiles"] = JsonNode.Parse("[\"../outside.tmj\",\"Maps/Room.tmj\"]");
            WriteFixture(root, "Data/settings.json", settings.ToJsonString());

            ContentValidationReport report = ContentValidator.Validate(root);

            Assert.Contains(report.Diagnostics, item => item.Name == "mapFiles[0]"
                && item.Message.Contains("escapa", StringComparison.Ordinal));
            Assert.DoesNotContain(report.Diagnostics, item => item.Path.Contains("outside.tmj", StringComparison.Ordinal)
                && item.Message.Contains("não existe", StringComparison.Ordinal));
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void UnsupportedTiledFeatureIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject map = MapTestData.Create();
            map["infinite"] = true;
            WriteFixture(root, "Data/Maps/Courtyard.tmj", map.ToJsonString());

            ContentValidationReport report = ContentValidator.Validate(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Data/Maps/Courtyard.tmj", diagnostic.Path);
            Assert.True(diagnostic.Message.Contains("infinitos", StringComparison.Ordinal));
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void GidFlagsAreRejected()
    {
        string root = CreateFixture();
        try
        {
            JsonObject map = MapTestData.Create();
            map["layers"]![0]!["data"]![0] = JsonValue.Create(2147483649L);
            WriteFixture(root, "Data/Maps/Courtyard.tmj", map.ToJsonString());

            ContentValidationReport report = ContentValidator.Validate(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.True(diagnostic.Message.Contains("transformação", StringComparison.Ordinal));
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void WrongTileLayerLengthIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject map = MapTestData.Create();
            map["layers"]![0]!["data"]!.AsArray().RemoveAt(0);
            WriteFixture(root, "Data/Maps/Courtyard.tmj", map.ToJsonString());

            ContentValidationReport report = ContentValidator.Validate(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.True(diagnostic.Message.Contains("Quantidade de GIDs", StringComparison.Ordinal));
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void UnlistedMapIsIgnored()
    {
        string root = CreateFixture();
        try
        {
            WriteFixture(root, "Data/Maps/Unused.tmj", "{");
            ContentValidationReport report = ContentValidator.Validate(root);

            Assert.False(report.HasErrors);
            Assert.Empty(report.Diagnostics);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void OptionalSettingsFieldsMayBeOmitted()
    {
        string root = CreateFixture();
        try
        {
            JsonObject settings = JsonNode.Parse(ReadFixture(root, "Data/settings.json"))!.AsObject();
            settings.Remove("diagnosticsVisible");
            settings.Remove("logDiagnostics");
            WriteFixture(root, "Data/settings.json", settings.ToJsonString());

            ContentValidationReport report = ContentValidator.Validate(root);

            Assert.False(report.HasErrors);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void DuplicateDialogueIdIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonNode dialogue = JsonNode.Parse(ReadFixture(root, "Data/dialogue.json"))!;
            JsonArray entries = dialogue["dialogues"]!.AsArray();
            entries.Add(entries[0]!.DeepClone());
            WriteFixture(root, "Data/dialogue.json", dialogue.ToJsonString());

            ContentValidationReport report = ContentValidator.Validate(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Data/dialogue.json", diagnostic.Path);
            Assert.True(diagnostic.Message.Contains("repetido", StringComparison.Ordinal));
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void ValidationDoesNotModifyContent()
    {
        string root = CurrentContentRoot();
        string data = Path.Combine(root, "Data");
        Dictionary<string, byte[]> before = Directory.EnumerateFiles(data, "*", SearchOption.AllDirectories)
            .ToDictionary(path => path, File.ReadAllBytes, StringComparer.Ordinal);

        _ = ContentValidator.Validate(root);

        Dictionary<string, byte[]> after = Directory.EnumerateFiles(data, "*", SearchOption.AllDirectories)
            .ToDictionary(path => path, File.ReadAllBytes, StringComparer.Ordinal);
        Assert.Equal(before.Keys.OrderBy(path => path, StringComparer.Ordinal),
            after.Keys.OrderBy(path => path, StringComparer.Ordinal));
        foreach ((string path, byte[] bytes) in before)
            Assert.Equal(bytes, after[path]);
    }

    [Fact]
    public void ReportSortsDiagnosticsAndWritesSummary()
    {
        var report = new ContentValidationReport();
        report.Error("Data/z.json", null, null, "z", "requisito z");
        report.Warning("Data/a.json", "linha 2", "prop", "a", "requisito a");

        using var writer = new StringWriter();
        report.WriteTo(writer);
        string[] lines = writer.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(3, lines.Length);
        Assert.StartsWith("aviso: Data/a.json", lines[0]);
        Assert.StartsWith("erro: Data/z.json", lines[1]);
        Assert.Equal("Validação de conteúdo: 1 erro, 1 aviso.", lines[2]);
    }
}
