using System.Text;
using System.Text.Json.Nodes;
using CCChaos.Game.Farming;

namespace CCChaos.Engine.Tests;

internal static class FarmingTestData
{
    public static string RepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "CCChaos.sln")))
            directory = directory.Parent;
        return directory?.FullName
            ?? throw new InvalidOperationException("Raiz do repositório não encontrada a partir do diretório de testes.");
    }

    public static string ProductionContentRoot() => Path.Combine(RepositoryRoot(), "src", "CCChaos.Game");

    public static string ContentRoot() => ProductionContentRoot();

    public static string LegacyContentRoot() => Path.Combine(RepositoryRoot(), "tests", "CCChaos.Engine.Tests",
        "Fixtures", "Legacy");

    public static string ReadContentFile(string relative) =>
        File.ReadAllText(Path.Combine(ContentRoot(), relative.Replace('/', Path.DirectorySeparatorChar)));

    public static string MutateContentFile(string relative, Action<JsonNode> mutate)
    {
        JsonNode root = JsonNode.Parse(ReadContentFile(relative))
            ?? throw new InvalidOperationException($"O arquivo '{relative}' está vazio.");
        mutate(root);
        return root.ToJsonString();
    }

    public static ItemCatalog Items() => Read(ReadContentFile("Content/Data/items.json"), ItemCatalog.ReadDocument);
    public static CropCatalog Crops() => Read(ReadContentFile("Content/Data/crops.json"), CropCatalog.ReadDocument);
    public static FarmlandCatalog Farmland() => Read(ReadContentFile("Content/Data/farmland.json"), FarmlandCatalog.ReadDocument);

    public static FarmlandCatalog ProductionFarmland() => Read(
        File.ReadAllText(Path.Combine(ProductionContentRoot(), "Content", "Data", "farmland.json")),
        FarmlandCatalog.ReadDocument);
    public static FarmingMessages Messages() => Read(ReadContentFile("Content/Localization/farming-messages.json"),
        FarmingMessages.ReadDocument);

    public static T Read<T>(string json, Func<Stream, T> reader)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        return reader(stream);
    }
}
