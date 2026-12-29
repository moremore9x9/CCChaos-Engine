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

    private static ContentValidationReport ValidateFixture(string root)
    {
        ContentValidationReport report = ContentValidator.Validate(root);
        report.RemoveWhere(diagnostic => diagnostic.Name == "playerMenuMap");
        return report;
    }

    private static string LegacyContentRoot() => Path.Combine(RepositoryRoot(), "tests", "CCChaos.Engine.Tests",
        "Fixtures", "Legacy");

    private static string CreateFixture()
    {
        string root = Path.Combine(Path.GetTempPath(), "ccchaos-content-validation-" + Guid.NewGuid().ToString("N"));
        // A fixture parte do conteúdo atual (sprites, tilesheets, fontes, áudio e mapa)
        // e troca apenas os dados/localização/mapas pelos fixtures legados.
        CopyDirectory(Path.Combine(CurrentContentRoot(), "Content"), Path.Combine(root, "Content"));
        // Os testes históricos usam o mundo legado completo (quatro mapas, dados e
        // texturas). Os arquivos são normalizados para a árvore temática atual.
        CopyDirectory(Path.Combine(LegacyContentRoot(), "Data"), Path.Combine(root, "Content", "Data"));
        Directory.Delete(Path.Combine(root, "Content", "Data", "Maps"), recursive: true);
        CopyDirectory(Path.Combine(LegacyContentRoot(), "Data", "Maps"), Path.Combine(root, "Content", "Maps"));
        foreach (string name in new[] { "dialogue.json", "farming-messages.json", "title-text.json" })
            File.Copy(Path.Combine(LegacyContentRoot(), "Data", name),
                Path.Combine(root, "Content", "Localization", name), overwrite: true);
        JsonObject titleText = ReadJsonFixture(root, "Content/Localization/title-text.json");
        foreach (string language in new[] { "pt-BR", "en" })
        {
            JsonObject entries = titleText[language]!.AsObject();
            entries.Remove("Archive");
            entries.Remove("ArchivePrompt");
            entries.Remove("ArchiveFailed");
            entries.Remove("Archived");
        }
        titleText["pt-BR"]!["Delete"] = "Apagar";
        titleText["en"]!["Delete"] = "Delete";
        titleText["pt-BR"]!["DeletePrompt"] = "Apagar este save permanentemente?";
        titleText["en"]!["DeletePrompt"] = "Permanently delete this save?";
        titleText["pt-BR"]!["DeleteFailed"] = "O save não pôde ser apagado.";
        titleText["en"]!["DeleteFailed"] = "The save could not be deleted.";
        titleText["pt-BR"]!["Deleted"] = "Partida apagada.";
        titleText["en"]!["Deleted"] = "Game deleted.";
        titleText["pt-BR"]!["MenuGreenhouse"] = "Estufa";
        titleText["en"]!["MenuGreenhouse"] = "Greenhouse";
        titleText["pt-BR"]!["MenuNpcTraveler"] = "Viajante da Estrada";
        titleText["en"]!["MenuNpcTraveler"] = "Road traveler";
        titleText["pt-BR"]!["MenuNpcItinerant"] = "Comerciante Itinerante";
        titleText["en"]!["MenuNpcItinerant"] = "Traveling merchant";
        titleText["pt-BR"]!["ShippingSummaryConfirm"] = "Confirmar";
        titleText["en"]!["ShippingSummaryConfirm"] = "Confirm";
        titleText["pt-BR"]!["ShippingSummaryBack"] = "Voltar";
        titleText["en"]!["ShippingSummaryBack"] = "Back";
        titleText["pt-BR"]!["ShippingSummaryGrandTotalFormat"] = "Total da remessa: {0} ouro";
        titleText["en"]!["ShippingSummaryGrandTotalFormat"] = "Shipment total: {0} gold";
        titleText["pt-BR"]!["ShippingSummaryCategoryTotalFormat"] = "Total da categoria: {0} ouro";
        titleText["en"]!["ShippingSummaryCategoryTotalFormat"] = "Category total: {0} gold";
        titleText["pt-BR"]!["ShippingSummaryGoldFormat"] = "{0} ouro";
        titleText["en"]!["ShippingSummaryGoldFormat"] = "{0} gold";
        titleText["pt-BR"]!["ShippingSummaryUnitPriceFormat"] = "{0} ouro por unidade";
        titleText["en"]!["ShippingSummaryUnitPriceFormat"] = "{0} gold per unit";
        titleText["pt-BR"]!["ShippingSummaryShipmentDateFormat"] = "Remessa de {0}";
        titleText["en"]!["ShippingSummaryShipmentDateFormat"] = "Shipment of {0}";
        titleText["pt-BR"]!["ShippingCategoryCrops"] = "Culturas";
        titleText["en"]!["ShippingCategoryCrops"] = "Crops";
        titleText["pt-BR"]!["ShippingCategorySeeds"] = "Sementes";
        titleText["en"]!["ShippingCategorySeeds"] = "Seeds";
        titleText["pt-BR"]!["ShippingCategoryFertilizers"] = "Fertilizantes";
        titleText["en"]!["ShippingCategoryFertilizers"] = "Fertilizers";
        titleText["pt-BR"]!["ShippingCategorySprinklers"] = "Aspersores";
        titleText["en"]!["ShippingCategorySprinklers"] = "Sprinklers";
        titleText["pt-BR"]!["ShippingCategorySaplings"] = "Mudas";
        titleText["en"]!["ShippingCategorySaplings"] = "Saplings";
        titleText["pt-BR"]!["ShippingCategoryMaterials"] = "Materiais";
        titleText["en"]!["ShippingCategoryMaterials"] = "Materials";
        titleText["pt-BR"]!["ShippingCategoryOther"] = "Outros";
        titleText["en"]!["ShippingCategoryOther"] = "Other";
        // Chaves adicionadas por fases posteriores ao fixture legado (ex.: pesca) são
        // completadas a partir do conteúdo atual, preservando o histórico dos mapas/dados legados.
        JsonObject currentTitleText = ReadJsonFixture(CurrentContentRoot(), "Content/Localization/title-text.json");
        foreach (string language in new[] { "pt-BR", "en" })
        {
            JsonObject entries = titleText[language]!.AsObject();
            foreach ((string key, JsonNode? value) in currentTitleText[language]!.AsObject())
            {
                if (!entries.ContainsKey(key)) entries[key] = value?.DeepClone();
            }
        }
        WriteFixture(root, "Content/Localization/title-text.json", titleText.ToJsonString());
        // O fixture legado antecede a Fase 30; fishing.json é aditivo e opcional na validação.
        string legacyFishing = FixturePath(root, "Content/Data/fishing.json");
        if (File.Exists(legacyFishing)) File.Delete(legacyFishing);
        // Fase 31: foraging.json também é aditivo e o fixture legado antecede o mapa ecológico.
        string legacyForaging = FixturePath(root, "Content/Data/foraging.json");
        if (File.Exists(legacyForaging)) File.Delete(legacyForaging);

        void LegacyTexture(string name, string relative) =>
            File.Copy(Path.Combine(LegacyContentRoot(), "Textures", name),
                Path.Combine(root, "Content", relative.Replace('/', Path.DirectorySeparatorChar)), overwrite: true);
        foreach (string name in new[] { "Player.png", "Combat.png" }) LegacyTexture(name, $"Sprites/Characters/{name}");
        foreach (string name in new[] { "FarmProps.png", "FarmPropsSeason1.png", "FarmPropsSeason2.png", "FarmPropsSeason3.png" })
            LegacyTexture(name, $"Sprites/Objects/{name}");
        foreach (string name in new[] { "Atmosphere.png", "ToolPoses.png" }) LegacyTexture(name, $"Sprites/Effects/{name}");
        foreach (string name in new[] { "PlayerMenu.png", "TitleAtlas.png", "TitleLandscape.png" }) LegacyTexture(name, $"Sprites/UI/{name}");
        foreach (string name in new[] { "Terrain.png", "TerrainSeason1.png", "TerrainSeason2.png", "TerrainSeason3.png", "FarmTerrain.png", "FarmTerrainSeason1.png", "FarmTerrainSeason2.png", "FarmTerrainSeason3.png" })
            LegacyTexture(name, $"Tilesheets/{name}");

        JsonObject items = ReadJsonFixture(root, "Content/Data/items.json");
        items["textureAsset"] = "Sprites/Crops/Farming";
        WriteFixture(root, "Content/Data/items.json", items.ToJsonString());
        JsonObject player = ReadJsonFixture(root, "Content/Data/player-animation.json");
        player["textureAsset"] = "Sprites/Characters/Player";
        WriteFixture(root, "Content/Data/player-animation.json", player.ToJsonString());
        JsonObject props = ReadJsonFixture(root, "Content/Data/props.json");
        props["textureAsset"] = "Sprites/Objects/Props";
        JsonObject propMap = props["props"]!.AsObject();
        propMap["house"] = new JsonObject
        {
            ["sourceX"] = 0, ["sourceY"] = 0, ["width"] = 96, ["height"] = 96,
            ["footprintWidth"] = 96, ["footprintHeight"] = 96,
        };
        WriteFixture(root, "Content/Data/props.json", props.ToJsonString());

        foreach (string map in Directory.EnumerateFiles(Path.Combine(root, "Content", "Maps"), "*.tmj"))
        {
            string json = File.ReadAllText(map)
                .Replace("../../Content/Textures/FarmTerrain", "../Tilesheets/FarmTerrain")
                .Replace("../../Content/Textures/FarmProps", "../Sprites/Objects/FarmProps")
                .Replace("../../Content/Textures/FarmhouseTerrain", "../Tilesheets/FarmhouseTerrain")
                .Replace("Textures/Terrain", "Tilesheets/Terrain")
                .Replace("Textures/FarmTerrain", "Tilesheets/FarmTerrain")
                .Replace("Textures/FarmProps", "Sprites/Objects/FarmProps")
                .Replace("Textures/FarmhouseTerrain", "Tilesheets/FarmhouseTerrain");
            File.WriteAllText(map, json);
        }
        return root;
    }

    private static void CopyDirectory(string source, string destination)
    {
        foreach (string file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            string target = Path.Combine(destination, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target, overwrite: true);
        }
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

    private static JsonObject ReadJsonFixture(string root, string relative) =>
        JsonNode.Parse(ReadFixture(root, relative))!.AsObject();

    private static JsonObject FindMapObject(JsonObject map, string name)
    {
        foreach (JsonNode? layer in map["layers"]!.AsArray())
        {
            if (layer?["type"]?.GetValue<string>() != "objectgroup") continue;
            foreach (JsonNode? item in layer["objects"]!.AsArray())
            {
                JsonObject candidate = item!.AsObject();
                if (candidate["name"]?.GetValue<string>() == name) return candidate;
            }
        }
        throw new InvalidOperationException($"Objeto '{name}' não encontrado no mapa de teste.");
    }

    private static JsonObject FindTileLayer(JsonObject map, string name)
    {
        foreach (JsonNode? layer in map["layers"]!.AsArray())
        {
            if (layer?["type"]?.GetValue<string>() != "tilelayer"
                || layer["name"]?.GetValue<string>() != name) continue;
            return layer.AsObject();
        }
        throw new InvalidOperationException($"Camada de tiles '{name}' não encontrada no mapa de teste.");
    }

    private static void RemoveMapObject(JsonObject map, string name)
    {
        foreach (JsonNode? layer in map["layers"]!.AsArray())
        {
            if (layer?["type"]?.GetValue<string>() != "objectgroup") continue;
            JsonArray objects = layer["objects"]!.AsArray();
            for (int index = objects.Count - 1; index >= 0; index--)
                if (objects[index]?["name"]?.GetValue<string>() == name)
                {
                    objects.RemoveAt(index);
                    return;
                }
        }
        throw new InvalidOperationException($"Objeto '{name}' não encontrado no mapa de teste.");
    }

    private static void SetProperty(JsonObject owner, string name, JsonNode value)
    {
        foreach (JsonNode? property in owner["properties"]!.AsArray())
            if (property?["name"]?.GetValue<string>() == name)
            {
                property["value"] = value;
                return;
            }
        throw new InvalidOperationException($"Propriedade '{name}' não encontrada no mapa de teste.");
    }

    private static void MutateFarmlandRegion(string root, Action<JsonObject> mutate)
    {
        JsonObject farmland = ReadJsonFixture(root, "Content/Data/farmland.json");
        mutate(farmland["regions"]![0]!.AsObject());
        WriteFixture(root, "Content/Data/farmland.json", farmland.ToJsonString());
    }

    private static void RemoveProperty(JsonObject owner, string name)
    {
        JsonArray properties = owner["properties"]!.AsArray();
        for (int index = properties.Count - 1; index >= 0; index--)
            if (properties[index]?["name"]?.GetValue<string>() == name)
                properties.RemoveAt(index);
    }

    [Fact]
    public void AtmosphericMapObjectRejectsAnUnusableLight()
    {
        string root = CreateFixture();
        try
        {
            JsonObject map = ReadJsonFixture(root, "Content/Maps/Farm.tmj");
            JsonNode lamp = map["layers"]!.AsArray().Where(layer => layer?["objects"] is JsonArray)
                .SelectMany(layer => layer!["objects"]!.AsArray())
                .First(obj => (string?)obj?["type"] == "light")!;
            JsonNode radius = lamp["properties"]!.AsArray().Single(prop => (string?)prop?["name"] == "radius")!;
            radius["value"] = -1;
            WriteFixture(root, "Content/Maps/Farm.tmj", map.ToJsonString());
            ContentValidationReport report = ValidateFixture(root);
            Assert.Contains(report.Diagnostics, item => item.Path == "Content/Maps/Farm.tmj"
                && item.Message.Contains("parâmetros de luz inválidos", StringComparison.Ordinal));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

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
    public void MissingScheduleFileIsReported()
    {
        string root = CreateFixture();
        try
        {
            File.Delete(FixturePath(root, "Content/Data/schedules.json"));
            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Data/schedules.json", diagnostic.Path);
            Assert.Contains("ausente", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void ScheduleDepartureOutsideTheTenMinuteGridIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject schedules = ReadJsonFixture(root, "Content/Data/schedules.json");
            schedules["npcs"]![0]!["default"]![1]!["time"] = "09:05";
            WriteFixture(root, "Content/Data/schedules.json", schedules.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            Assert.Contains(report.Diagnostics, item => item.Path == "Content/Data/schedules.json"
                && item.Message.Contains("10 minutos", StringComparison.Ordinal));
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void ScheduleInvalidFacingIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject schedules = ReadJsonFixture(root, "Content/Data/schedules.json");
            schedules["npcs"]![0]!["default"]![0]!["facing"] = "diagonal";
            WriteFixture(root, "Content/Data/schedules.json", schedules.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            Assert.Contains(report.Diagnostics, item => item.Path == "Content/Data/schedules.json"
                && item.Message.Contains("facing", StringComparison.Ordinal));
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void ScheduleTargetOnPortalIsReportedByTheSharedValidator()
    {
        string root = CreateFixture();
        try
        {
            JsonObject schedules = ReadJsonFixture(root, "Content/Data/schedules.json");
            schedules["npcs"]![0]!["default"]![0]!["tileX"] = 25;
            schedules["npcs"]![0]!["default"]![0]!["tileY"] = 13;
            WriteFixture(root, "Content/Data/schedules.json", schedules.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            Assert.Contains(report.Diagnostics, item => item.Path == "Content/Data/schedules.json"
                && item.Name!.EndsWith(".tile", StringComparison.Ordinal)
                && item.Message.Contains("portal", StringComparison.Ordinal));
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void MissingDataDirectoryReportsARootError()
    {
        string root = Path.Combine(Path.GetTempPath(), "ccchaos-content-validation-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "Content"));
        try
        {
            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Data", diagnostic.Path);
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
            File.Delete(FixturePath(root, "Content/Data/settings.json"));
            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Data/settings.json", diagnostic.Path);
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
            WriteFixture(root, "Content/Data/props.json", "{ \"textureAsset\": \"Textures/Props\", \"props\": {");
            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Data/props.json", diagnostic.Path);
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
            WriteFixture(root, "Content/Data/props.json", "{");
            WriteFixture(root, "Content/Localization/dialogue.json", "{ \"dialogues\": [] }");
            WriteFixture(root, "Content/Data/player-animation.json", "{ \"textureAsset\": \"Textures/Player\" }");
            ContentValidationReport report = ValidateFixture(root);

            Assert.Equal(3, report.ErrorCount);
            Assert.Equal(3, report.Diagnostics.Count(item => item.Severity == ContentDiagnosticSeverity.Error));
            Assert.Contains(report.Diagnostics, item => item.Path == "Content/Data/props.json");
            Assert.Contains(report.Diagnostics, item => item.Path == "Content/Localization/dialogue.json");
            Assert.Contains(report.Diagnostics, item => item.Path == "Content/Data/player-animation.json");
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
            WriteFixture(root, "Content/Data/props.json", "{");
            WriteFixture(root, "Content/Localization/dialogue.json", "{ \"dialogues\": [] }");
            ContentValidationReport first = ValidateFixture(root);
            ContentValidationReport second = ValidateFixture(root);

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
            JsonNode settings = JsonNode.Parse(ReadFixture(root, "Content/Data/settings.json"))!;
            settings["mapFiles"] = JsonNode.Parse("[\"../outside.tmj\",\"Maps/Courtyard.tmj\",\"Maps/Room.tmj\",\"Maps/Arena.tmj\"]");
            WriteFixture(root, "Content/Data/settings.json", settings.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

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
            WriteFixture(root, "Content/Maps/Courtyard.tmj", map.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Maps/Courtyard.tmj", diagnostic.Path);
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
            WriteFixture(root, "Content/Maps/Courtyard.tmj", map.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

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
            WriteFixture(root, "Content/Maps/Courtyard.tmj", map.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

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
            WriteFixture(root, "Content/Maps/Unused.tmj", "{");
            ContentValidationReport report = ValidateFixture(root);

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
            JsonObject settings = JsonNode.Parse(ReadFixture(root, "Content/Data/settings.json"))!.AsObject();
            settings.Remove("diagnosticsVisible");
            settings.Remove("logDiagnostics");
            WriteFixture(root, "Content/Data/settings.json", settings.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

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
            JsonNode dialogue = JsonNode.Parse(ReadFixture(root, "Content/Localization/dialogue.json"))!;
            JsonArray entries = dialogue["dialogues"]!.AsArray();
            entries.Add(entries[0]!.DeepClone());
            WriteFixture(root, "Content/Localization/dialogue.json", dialogue.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Localization/dialogue.json", diagnostic.Path);
            Assert.True(diagnostic.Message.Contains("repetido", StringComparison.Ordinal));
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void MissingPlayerTextureIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject animation = ReadJsonFixture(root, "Content/Data/player-animation.json");
            animation["textureAsset"] = "Textures/Missing";
            WriteFixture(root, "Content/Data/player-animation.json", animation.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Data/player-animation.json", diagnostic.Path);
            Assert.Equal("textureAsset", diagnostic.Name);
            Assert.Contains("não existe", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void MissingPropTextureIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject props = ReadJsonFixture(root, "Content/Data/props.json");
            props["textureAsset"] = "Textures/Missing";
            WriteFixture(root, "Content/Data/props.json", props.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Data/props.json", diagnostic.Path);
            Assert.Equal("textureAsset", diagnostic.Name);
            Assert.Contains("não existe", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void MissingTilesetContentAssetIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject map = ReadJsonFixture(root, "Content/Maps/Courtyard.tmj");
            RemoveProperty(map["tilesets"]![0]!.AsObject(), "contentAsset");
            WriteFixture(root, "Content/Maps/Courtyard.tmj", map.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Maps/Courtyard.tmj", diagnostic.Path);
            Assert.Equal("tilesets[0].contentAsset", diagnostic.Name);
            Assert.Contains("contentAsset", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void MissingTilesetTextureIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject map = ReadJsonFixture(root, "Content/Maps/Courtyard.tmj");
            SetProperty(map["tilesets"]![0]!.AsObject(), "contentAsset", "Textures/Missing");
            WriteFixture(root, "Content/Maps/Courtyard.tmj", map.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Maps/Courtyard.tmj", diagnostic.Path);
            Assert.Equal("tilesets[0].contentAsset", diagnostic.Name);
            Assert.Contains("não existe", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void TilesetTextureDimensionsMustMatchDeclaredAtlas()
    {
        string root = CreateFixture();
        try
        {
            JsonObject map = ReadJsonFixture(root, "Content/Maps/Courtyard.tmj");
            map["tilesets"]![0]!["imagewidth"] = 90;
            map["tilesets"]![0]!["columns"] = 5;
            WriteFixture(root, "Content/Maps/Courtyard.tmj", map.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            Assert.Equal(4, report.Diagnostics.Count);
            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics, d => d.Name == "tilesets[0].contentAsset");
            for (int season = 1; season < 4; season++)
            {
                ContentDiagnostic variant = Assert.Single(report.Diagnostics, d => d.Name == $"tilesets[0].seasonalAsset[{season}]");
                Assert.Contains($"TerrainSeason{season}", variant.Message, StringComparison.Ordinal);
                Assert.Contains("90x36", variant.Message, StringComparison.Ordinal);
            }
            Assert.Equal("Content/Maps/Courtyard.tmj", diagnostic.Path);
            Assert.Equal("tilesets[0].contentAsset", diagnostic.Name);
            Assert.Contains("mede 72x36", diagnostic.Message, StringComparison.Ordinal);
            Assert.Contains("90x36", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void PlayerFrameOutsideTextureIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject animation = ReadJsonFixture(root, "Content/Data/player-animation.json");
            animation["clips"]!["idleDown"]!["frames"] = new JsonArray(12);
            WriteFixture(root, "Content/Data/player-animation.json", animation.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Data/player-animation.json", diagnostic.Path);
            Assert.Equal("textureAsset", diagnostic.Name);
            Assert.Contains("fora do atlas", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void PropCropOutsideTextureIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject props = ReadJsonFixture(root, "Content/Data/props.json");
            props["props"]!["tree"]!["sourceX"] = 250;
            WriteFixture(root, "Content/Data/props.json", props.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Data/props.json", diagnostic.Path);
            Assert.Equal("textureAsset", diagnostic.Name);
            Assert.Contains("recorte", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void InvalidPngHeaderIsReported()
    {
        string root = CreateFixture();
        try
        {
            File.WriteAllBytes(FixturePath(root, "Content/Sprites/Characters/Player.png"), [1, 2, 3]);
            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Data/player-animation.json", diagnostic.Path);
            Assert.Equal("textureAsset", diagnostic.Name);
            Assert.Contains("dimensões", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void MissingContentDirectoryIsReportedOnce()
    {
        string root = CreateFixture();
        try
        {
            Directory.Delete(FixturePath(root, "Content"), recursive: true);
            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content", diagnostic.Path);
            Assert.Contains("não existe", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void InvalidAssetPathTraversalIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject animation = ReadJsonFixture(root, "Content/Data/player-animation.json");
            animation["textureAsset"] = "../Player";
            WriteFixture(root, "Content/Data/player-animation.json", animation.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Data/player-animation.json", diagnostic.Path);
            Assert.Equal("textureAsset", diagnostic.Name);
            Assert.Contains("inválida", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void InitialSpawnMustExistInEveryMap()
    {
        string root = CreateFixture();
        try
        {
            JsonObject settings = ReadJsonFixture(root, "Content/Data/settings.json");
            settings["initialSpawn"] = "missing";
            WriteFixture(root, "Content/Data/settings.json", settings.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            Assert.Equal(4, report.ErrorCount);
            Assert.All(report.Diagnostics, diagnostic => Assert.Equal("initialSpawn", diagnostic.Name));
            Assert.Contains(report.Diagnostics, diagnostic => diagnostic.Path == "Content/Maps/Farm.tmj");
            Assert.Contains(report.Diagnostics, diagnostic => diagnostic.Path == "Content/Maps/Courtyard.tmj");
            Assert.Contains(report.Diagnostics, diagnostic => diagnostic.Path == "Content/Maps/Room.tmj");
            Assert.Contains(report.Diagnostics, diagnostic => diagnostic.Path == "Content/Maps/Arena.tmj");
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void DuplicateMapIdIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject room = ReadJsonFixture(root, "Content/Maps/Room.tmj");
            SetProperty(room, "mapId", "courtyard");
            WriteFixture(root, "Content/Maps/Room.tmj", room.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            // Além do id duplicado, o Pátio passa a apontar para o destino 'room' que
            // deixou de existir como mapa registrado. A Fazenda não tem mais esse link.
            Assert.Equal(2, report.Diagnostics.Count);
            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics,
                item => item.Name == "mapId");
            Assert.Equal("Content/Maps/Room.tmj", diagnostic.Path);
            Assert.Contains("repetido", diagnostic.Message, StringComparison.Ordinal);
            ContentDiagnostic target = Assert.Single(report.Diagnostics, item => item.Name == "targetMap");
            Assert.Equal("Content/Maps/Courtyard.tmj", target.Path);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void DuplicateEntityIdIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject room = ReadJsonFixture(root, "Content/Maps/Room.tmj");
            SetProperty(FindMapObject(room, "tree"), "entityId", "courtyard.greeter");
            WriteFixture(root, "Content/Maps/Room.tmj", room.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Maps/Room.tmj", diagnostic.Path);
            Assert.Equal("entityId", diagnostic.Name);
            Assert.Contains("repetido", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void MissingTransitionTargetMapIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject courtyard = ReadJsonFixture(root, "Content/Maps/Courtyard.tmj");
            SetProperty(FindMapObject(courtyard, "portal"), "targetMap", "missing");
            WriteFixture(root, "Content/Maps/Courtyard.tmj", courtyard.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Maps/Courtyard.tmj", diagnostic.Path);
            Assert.Equal("targetMap", diagnostic.Name);
            Assert.Contains("missing", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void MissingTransitionTargetSpawnIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject courtyard = ReadJsonFixture(root, "Content/Maps/Courtyard.tmj");
            SetProperty(FindMapObject(courtyard, "portal"), "targetSpawn", "missing");
            WriteFixture(root, "Content/Maps/Courtyard.tmj", courtyard.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Maps/Courtyard.tmj", diagnostic.Path);
            Assert.Equal("targetSpawn", diagnostic.Name);
            Assert.Contains("missing", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void MissingFarmTransitionTargetSpawnIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject farm = ReadJsonFixture(root, "Content/Maps/Farm.tmj");
            SetProperty(FindMapObject(farm, "toCourtyard"), "targetSpawn", "missing");
            WriteFixture(root, "Content/Maps/Farm.tmj", farm.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Maps/Farm.tmj", diagnostic.Path);
            Assert.Equal("targetSpawn", diagnostic.Name);
            Assert.Contains("missing", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void FarmlandOverWaterInFarmIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject farmland = ReadJsonFixture(root, "Content/Data/farmland.json");
            JsonObject region = farmland["regions"]![1]!.AsObject();
            region["tileX"] = 60;
            region["tileY"] = 40;
            region["width"] = 1;
            region["height"] = 1;
            WriteFixture(root, "Content/Data/farmland.json", farmland.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Data/farmland.json", diagnostic.Path);
            Assert.Equal("regions[1]", diagnostic.Name);
            Assert.Contains("farm.main", diagnostic.Message, StringComparison.Ordinal);
            Assert.Contains("terreno sólido", diagnostic.Message, StringComparison.Ordinal);
            Assert.Contains("(60, 40)", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void MissingDialogueReferenceIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject courtyard = ReadJsonFixture(root, "Content/Maps/Courtyard.tmj");
            SetProperty(FindMapObject(courtyard, "greeter"), "dialogueId", "missing");
            WriteFixture(root, "Content/Maps/Courtyard.tmj", courtyard.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Maps/Courtyard.tmj", diagnostic.Path);
            Assert.Equal("dialogueId", diagnostic.Name);
            Assert.Contains("missing", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void MissingPropDialogueReferenceIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject courtyard = ReadJsonFixture(root, "Content/Maps/Courtyard.tmj");
            SetProperty(FindMapObject(courtyard, "gardenSign"), "checkDialogueId", "missing");
            WriteFixture(root, "Content/Maps/Courtyard.tmj", courtyard.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Maps/Courtyard.tmj", diagnostic.Path);
            Assert.Equal("checkDialogueId", diagnostic.Name);
            Assert.Contains("missing", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void FarmlandOverNonFarmableTerrainIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject courtyard = ReadJsonFixture(root, "Content/Maps/Courtyard.tmj");
            JsonObject ground = FindTileLayer(courtyard, "Ground");
            int width = courtyard["width"]!.GetValue<int>();
            // GID 5 é o caminho de terra: transitável, mas o terreno autorado não é farmável.
            ground["data"]![20 * width + 12] = 5;
            WriteFixture(root, "Content/Maps/Courtyard.tmj", courtyard.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Data/farmland.json", diagnostic.Path);
            Assert.Contains("sem terreno farmável", diagnostic.Message, StringComparison.Ordinal);
            Assert.Contains("(12, 20)", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void MissingPropDefinitionIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject courtyard = ReadJsonFixture(root, "Content/Maps/Courtyard.tmj");
            SetProperty(FindMapObject(courtyard, "tree"), "propId", "missing");
            WriteFixture(root, "Content/Maps/Courtyard.tmj", courtyard.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Maps/Courtyard.tmj", diagnostic.Path);
            Assert.Contains("Prop não definido", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void SpawnOutsideMapIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject courtyard = ReadJsonFixture(root, "Content/Maps/Courtyard.tmj");
            FindMapObject(courtyard, "start")["x"] = -16;
            WriteFixture(root, "Content/Maps/Courtyard.tmj", courtyard.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Maps/Courtyard.tmj", diagnostic.Path);
            Assert.Contains("obstruído", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void SpawnOverlappingTransitionIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject courtyard = ReadJsonFixture(root, "Content/Maps/Courtyard.tmj");
            JsonObject spawn = FindMapObject(courtyard, "start");
            spawn["x"] = 400;
            spawn["y"] = 208;
            WriteFixture(root, "Content/Maps/Courtyard.tmj", courtyard.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Maps/Courtyard.tmj", diagnostic.Path);
            Assert.Contains("sobrepõe", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void MisalignedNpcPatrolDistanceIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject courtyard = ReadJsonFixture(root, "Content/Maps/Courtyard.tmj");
            SetProperty(FindMapObject(courtyard, "greeter"), "patrolDistance", 17);
            WriteFixture(root, "Content/Maps/Courtyard.tmj", courtyard.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Maps/Courtyard.tmj", diagnostic.Path);
            Assert.Contains("alinhado", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void MisalignedPropPlacementIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject courtyard = ReadJsonFixture(root, "Content/Maps/Courtyard.tmj");
            FindMapObject(courtyard, "tree")["x"] = 209;
            WriteFixture(root, "Content/Maps/Courtyard.tmj", courtyard.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Maps/Courtyard.tmj", diagnostic.Path);
            Assert.Contains("alinhado", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void MapTileSizeMismatchIsReportedForEachMap()
    {
        string root = CreateFixture();
        try
        {
            JsonObject settings = ReadJsonFixture(root, "Content/Data/settings.json");
            settings["tileSize"] = 8;
            WriteFixture(root, "Content/Data/settings.json", settings.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            Assert.Equal(4, report.ErrorCount);
            Assert.All(report.Diagnostics, diagnostic => Assert.Equal("tileSize", diagnostic.Name));
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void MissingFarmingAtlasIsReported()
    {
        string root = CreateFixture();
        try
        {
            File.Delete(FixturePath(root, "Content/Sprites/Crops/Farming.png"));
            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Data/items.json", diagnostic.Path);
            Assert.Equal("textureAsset", diagnostic.Name);
            Assert.Contains("não existe", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void FarmingAtlasDimensionsMustMatchTheContract()
    {
        string root = CreateFixture();
        try
        {
            File.Copy(FixturePath(root, "Content/Tilesheets/Terrain.png"),
                FixturePath(root, "Content/Sprites/Crops/Farming.png"), overwrite: true);
            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Data/items.json", diagnostic.Path);
            Assert.Equal("textureAsset", diagnostic.Name);
            Assert.Contains("128x64", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void MissingFarmingIconAtlasIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject items = ReadJsonFixture(root, "Content/Data/items.json");
            items["iconTextureAsset"] = "Sprites/Farming/Phase28Icons";
            WriteFixture(root, "Content/Data/items.json", items.ToJsonString());
            File.Delete(FixturePath(root, "Content/Sprites/Farming/Phase28Icons.png"));
            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Data/items.json", diagnostic.Path);
            Assert.Equal("iconTextureAsset", diagnostic.Name);
            Assert.Contains("não existe", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void FarmingIconAtlasDimensionsMustMatchTheContract()
    {
        string root = CreateFixture();
        try
        {
            JsonObject items = ReadJsonFixture(root, "Content/Data/items.json");
            items["iconTextureAsset"] = "Sprites/Farming/Phase28Icons";
            WriteFixture(root, "Content/Data/items.json", items.ToJsonString());
            File.Copy(FixturePath(root, "Content/Tilesheets/Terrain.png"),
                FixturePath(root, "Content/Sprites/Farming/Phase28Icons.png"), overwrite: true);
            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Data/items.json", diagnostic.Path);
            Assert.Equal("iconTextureAsset", diagnostic.Name);
            Assert.Contains("128x64", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void MissingFishingIconAtlasIsReported()
    {
        string root = CreateFixture();
        try
        {
            AddFishingItemToFixture(root);
            File.Delete(FixturePath(root, "Content/Sprites/Fishing/FishingIcons.png"));
            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Data/items.json", diagnostic.Path);
            Assert.Equal("iconTextureAsset", diagnostic.Name);
            Assert.Contains("não existe", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void FishingIconAtlasDimensionsMustMatchTheContract()
    {
        string root = CreateFixture();
        try
        {
            AddFishingItemToFixture(root);
            File.Copy(FixturePath(root, "Content/Tilesheets/Terrain.png"),
                FixturePath(root, "Content/Sprites/Fishing/FishingIcons.png"), overwrite: true);
            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Data/items.json", diagnostic.Path);
            Assert.Equal("iconTextureAsset", diagnostic.Name);
            Assert.Contains("128x64", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    private static void AddBackpackItemToFixture(string root)
    {
        JsonObject items = ReadJsonFixture(root, "Content/Data/items.json");
        items["items"]!.AsArray().Add(new JsonObject
        {
            ["id"] = "backpackLarge",
            ["displayName"] = "Mochila Grande",
            ["category"] = "backpack",
            ["maxStack"] = 1,
            ["atlasFrame"] = -1,
            ["iconFrame"] = 0,
            ["iconTextureAsset"] = "Sprites/UI/BackpackIcons",
        });
        WriteFixture(root, "Content/Data/items.json", items.ToJsonString());
        JsonObject economy = ReadJsonFixture(root, "Content/Data/economy.json");
        economy["items"]!.AsArray().Add(new JsonObject
        {
            ["id"] = "backpackLarge",
            ["basePrice"] = 1000,
            ["buyable"] = true,
            ["sellable"] = false,
        });
        WriteFixture(root, "Content/Data/economy.json", economy.ToJsonString());
    }

    private static void AddFishingItemToFixture(string root)
    {
        JsonObject items = ReadJsonFixture(root, "Content/Data/items.json");
        items["items"]!.AsArray().Add(new JsonObject
        {
            ["id"] = "bambooRod",
            ["displayName"] = "Vara de Bambu",
            ["category"] = "fishingRod",
            ["maxStack"] = 1,
            ["atlasFrame"] = -1,
            ["iconFrame"] = 0,
            ["iconTextureAsset"] = "Sprites/Fishing/FishingIcons",
        });
        WriteFixture(root, "Content/Data/items.json", items.ToJsonString());
        JsonObject economy = ReadJsonFixture(root, "Content/Data/economy.json");
        economy["items"]!.AsArray().Add(new JsonObject
        {
            ["id"] = "bambooRod",
            ["basePrice"] = 500,
            ["buyable"] = true,
            ["sellable"] = true,
        });
        WriteFixture(root, "Content/Data/economy.json", economy.ToJsonString());
    }

    [Fact]
    public void MissingFruitTreeAtlasIsReported()
    {
        string root = CreateFixture();
        try
        {
            File.Delete(FixturePath(root, "Content/Sprites/Farming/FruitTrees.png"));
            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Content.mgcb", diagnostic.Path);
            Assert.Equal("fruitTrees", diagnostic.Name);
            Assert.Contains("não existe", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void FruitTreeAtlasDimensionsMustMatchTheContract()
    {
        string root = CreateFixture();
        try
        {
            File.Copy(FixturePath(root, "Content/Tilesheets/Terrain.png"),
                FixturePath(root, "Content/Sprites/Farming/FruitTrees.png"), overwrite: true);
            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Content.mgcb", diagnostic.Path);
            Assert.Equal("fruitTrees", diagnostic.Name);
            Assert.Contains("128x384", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void HudCardAtlasDimensionsMustMatchTheContract()
    {
        string root = CreateFixture();
        try
        {
            File.Copy(FixturePath(root, "Content/Sprites/UI/ShippingSummary.png"),
                FixturePath(root, "Content/Sprites/UI/HudCard.png"), overwrite: true);
            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Content.mgcb", diagnostic.Path);
            Assert.Equal("hudCard", diagnostic.Name);
            Assert.Contains("128x64", diagnostic.Message, StringComparison.Ordinal);
            Assert.Contains("128×32", diagnostic.Requirement, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void BackpackIconAtlasDimensionsMustMatchTheContract()
    {
        string root = CreateFixture();
        try
        {
            AddBackpackItemToFixture(root);
            File.Copy(FixturePath(root, "Content/Sprites/UI/ShippingSummary.png"),
                FixturePath(root, "Content/Sprites/UI/BackpackIcons.png"), overwrite: true);
            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Data/items.json", diagnostic.Path);
            Assert.Equal("iconTextureAsset", diagnostic.Name);
            Assert.Contains("128x64", diagnostic.Message, StringComparison.Ordinal);
            Assert.Contains("32×16", diagnostic.Requirement, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void FarmlandOverSolidTerrainAndPropIsReported()
    {
        string root = CreateFixture();
        try
        {
            MutateFarmlandRegion(root, region =>
            {
                region["tileX"] = 13;
                region["tileY"] = 10;
                region["width"] = 1;
                region["height"] = 1;
            });
            ContentValidationReport report = ValidateFixture(root);

            Assert.Equal(2, report.ErrorCount);
            Assert.All(report.Diagnostics, diagnostic => Assert.Equal("Content/Data/farmland.json", diagnostic.Path));
            Assert.Contains(report.Diagnostics, diagnostic =>
                diagnostic.Message.Contains("terreno sólido", StringComparison.Ordinal));
            Assert.Contains(report.Diagnostics, diagnostic =>
                diagnostic.Message.Contains("prop autorado", StringComparison.Ordinal));
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void FarmlandOverPortalIsReported()
    {
        string root = CreateFixture();
        try
        {
            MutateFarmlandRegion(root, region =>
            {
                region["tileX"] = 25;
                region["tileY"] = 13;
                region["width"] = 1;
                region["height"] = 1;
            });
            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics,
                item => item.Message.Contains("portal", StringComparison.Ordinal));
            Assert.Equal("Content/Data/farmland.json", diagnostic.Path);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void FarmlandOverPlayerSpawnIsReported()
    {
        string root = CreateFixture();
        try
        {
            MutateFarmlandRegion(root, region =>
            {
                region["tileX"] = 15;
                region["tileY"] = 13;
                region["width"] = 1;
                region["height"] = 1;
            });
            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics,
                item => item.Message.Contains("spawn", StringComparison.Ordinal));
            Assert.Equal("Content/Data/farmland.json", diagnostic.Path);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void FarmlandOverNpcProtectionIsReported()
    {
        string root = CreateFixture();
        try
        {
            MutateFarmlandRegion(root, region =>
            {
                region["tileX"] = 17;
                region["tileY"] = 13;
                region["width"] = 1;
                region["height"] = 1;
            });
            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics,
                item => item.Message.Contains("NPC", StringComparison.Ordinal));
            Assert.Equal("Content/Data/farmland.json", diagnostic.Path);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void FarmlandOutsideTheMapIsReported()
    {
        string root = CreateFixture();
        try
        {
            MutateFarmlandRegion(root, region =>
            {
                region["tileX"] = 94;
                region["width"] = 6;
            });
            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Data/farmland.json", diagnostic.Path);
            Assert.Contains("fora dos limites", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void FarmlandAreaMustExistInTheLoadedMaps()
    {
        string root = CreateFixture();
        try
        {
            MutateFarmlandRegion(root, region => region["areaId"] = "missing");
            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Data/farmland.json", diagnostic.Path);
            Assert.Contains("não existe entre os mapas", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void FarmlandDayLengthMustMatchTheCalendarAuthority()
    {
        string root = CreateFixture();
        try
        {
            JsonObject farmland = ReadJsonFixture(root, "Content/Data/farmland.json");
            farmland["dayLengthWorldTicks"] = 23 * TimeSpan.TicksPerHour;
            WriteFixture(root, "Content/Data/farmland.json", farmland.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Data/farmland.json", diagnostic.Path);
            Assert.Equal("dayLengthWorldTicks", diagnostic.Name);
            Assert.Contains("não corresponde ao calendário", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void MissingSleepPointIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject room = ReadJsonFixture(root, "Content/Maps/Room.tmj");
            RemoveMapObject(room, "sleep");
            WriteFixture(root, "Content/Maps/Room.tmj", room.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            // A ausência do ponto de sono é um erro do conjunto de mapas; o diagnóstico é
            // atribuído ao primeiro mapa carregado, não ao mapa que perdeu o objeto.
            Assert.Equal("sleep", diagnostic.Name);
            Assert.Contains("ponto de sono", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void OverlappingFarmlandRegionsAreReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject farmland = ReadJsonFixture(root, "Content/Data/farmland.json");
            JsonObject clone = farmland["regions"]![0]!.DeepClone().AsObject();
            clone["id"] = "courtyard.other";
            farmland["regions"]!.AsArray().Add(clone);
            WriteFixture(root, "Content/Data/farmland.json", farmland.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Data/farmland.json", diagnostic.Path);
            Assert.Contains("sobrepõem", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void MissingFarmlandFileIsReported()
    {
        string root = CreateFixture();
        try
        {
            File.Delete(FixturePath(root, "Content/Data/farmland.json"));
            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Data/farmland.json", diagnostic.Path);
            Assert.Contains("ausente", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void InvalidFarmingMessagePlaceholdersAreReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject messages = ReadJsonFixture(root, "Content/Localization/farming-messages.json");
            messages["planted"] = "Cultivo plantado.";
            WriteFixture(root, "Content/Localization/farming-messages.json", messages.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Localization/farming-messages.json", diagnostic.Path);
            Assert.Contains("placeholder", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void BrokenFarmingItemReferenceIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject items = ReadJsonFixture(root, "Content/Data/items.json");
            items["items"]![4]!["cropId"] = "cropB";
            WriteFixture(root, "Content/Data/items.json", items.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            Assert.Contains(report.Diagnostics, diagnostic =>
                diagnostic.Path == "Content/Data/items.json"
                && diagnostic.Message.Contains("deve referenciar", StringComparison.Ordinal));
            Assert.Contains(report.Diagnostics, diagnostic =>
                diagnostic.Path == "Content/Data/crops.json"
                && diagnostic.Message.Contains("aponta", StringComparison.Ordinal));
            Assert.All(report.Diagnostics, diagnostic =>
                Assert.Contains(diagnostic.Path, new[] { "Content/Data/items.json", "Content/Data/crops.json" }));
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void ReusedFarmingAtlasFrameIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject items = ReadJsonFixture(root, "Content/Data/items.json");
            items["items"]![4]!["atlasFrame"] = 4;
            WriteFixture(root, "Content/Data/items.json", items.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Data/crops.json", diagnostic.Path);
            Assert.Contains("já pertence", diagnostic.Message, StringComparison.Ordinal);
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
        string data = Path.Combine(root, "Content", "Data");
        Dictionary<string, byte[]> before = Directory.EnumerateFiles(data, "*", SearchOption.AllDirectories)
            .ToDictionary(path => path, File.ReadAllBytes, StringComparer.Ordinal);

        _ = ValidateFixture(root);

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
        report.Error("Content/Data/z.json", null, null, "z", "requisito z");
        report.Warning("Content/Data/a.json", "linha 2", "prop", "a", "requisito a");

        using var writer = new StringWriter();
        report.WriteTo(writer);
        string[] lines = writer.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(3, lines.Length);
        Assert.StartsWith("aviso: Content/Data/a.json", lines[0]);
        Assert.StartsWith("erro: Content/Data/z.json", lines[1]);
        Assert.Equal("Validação de conteúdo: 1 erro, 1 aviso.", lines[2]);
    }

    [Fact]
    public void MissingCombatAtlasIsReported()
    {
        string root = CreateFixture();
        try
        {
            File.Delete(FixturePath(root, "Content/Sprites/Characters/Combat.png"));
            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Content.mgcb", diagnostic.Path);
            Assert.Equal("combatAtlas", diagnostic.Name);
            Assert.Contains("não existe", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void CombatAtlasDimensionsMustMatchTheContract()
    {
        string root = CreateFixture();
        try
        {
            File.Copy(FixturePath(root, "Content/Tilesheets/Terrain.png"),
                FixturePath(root, "Content/Sprites/Characters/Combat.png"), overwrite: true);
            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("Content/Content.mgcb", diagnostic.Path);
            Assert.Equal("combatAtlas", diagnostic.Name);
            Assert.Contains("160x96", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void MissingTrainingDummyIsReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject room = ReadJsonFixture(root, "Content/Maps/Room.tmj");
            RemoveMapObject(room, "trainingDummy");
            WriteFixture(root, "Content/Maps/Room.tmj", room.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("trainingDummy", diagnostic.Name);
            Assert.Contains("exatamente um boneco de treino", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    private static string CopyCurrentContentFixture()
    {
        string root = Path.Combine(Path.GetTempPath(), "ccchaos-current-content-" + Guid.NewGuid().ToString("N"));
        CopyDirectory(Path.Combine(CurrentContentRoot(), "Content"), Path.Combine(root, "Content"));
        return root;
    }

    [Fact]
    public void LegacyEmptyCommerceCatalogAndCompleteEconomyPassValidation()
    {
        string root = CreateFixture();
        try
        {
            ContentValidationReport report = ValidateFixture(root);

            Assert.False(report.HasErrors);
            Assert.Equal(0, report.ErrorCount);
            Assert.Equal(0, report.WarningCount);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void MissingEconomyAndCommerceFilesAreReported()
    {
        string root = CreateFixture();
        try
        {
            File.Delete(FixturePath(root, "Content/Data/economy.json"));
            File.Delete(FixturePath(root, "Content/Data/commerce.json"));
            ContentValidationReport report = ValidateFixture(root);

            Assert.Contains(report.Diagnostics, item => item.Path == "Content/Data/economy.json"
                && item.Message.Contains("ausente", StringComparison.Ordinal));
            Assert.Contains(report.Diagnostics, item => item.Path == "Content/Data/commerce.json"
                && item.Message.Contains("ausente", StringComparison.Ordinal));
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void MissingEconomyEntryAndUnknownEconomyReferenceAreReported()
    {
        string root = CreateFixture();
        try
        {
            JsonObject economy = ReadJsonFixture(root, "Content/Data/economy.json");
            JsonArray items = economy["items"]!.AsArray();
            JsonNode removed = items.First(item => (string?)item?["id"] == "cropASeed")!;
            items.Remove(removed);
            WriteFixture(root, "Content/Data/economy.json", economy.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            Assert.Contains(report.Diagnostics, item => item.Path == "Content/Data/economy.json"
                && item.Message.Contains("cropASeed", StringComparison.Ordinal)
                && item.Message.Contains("preço base", StringComparison.Ordinal));

            JsonObject unknown = ReadJsonFixture(root, "Content/Data/economy.json");
            unknown["items"]!.AsArray().Add(new JsonObject
            {
                ["id"] = "neverAuthoredItem",
                ["basePrice"] = 10,
                ["buyable"] = true,
                ["sellable"] = true,
            });
            WriteFixture(root, "Content/Data/economy.json", unknown.ToJsonString());
            report = ValidateFixture(root);

            Assert.Contains(report.Diagnostics, item => item.Path == "Content/Data/economy.json"
                && item.Message.Contains("neverAuthoredItem", StringComparison.Ordinal)
                && item.Message.Contains("desconhecido", StringComparison.Ordinal));
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Theory]
    [InlineData("buyPricePercent", 0)]
    [InlineData("startingGold", -1)]
    [InlineData("qualitySellPercents", 0)]
    public void InvalidEconomyDocumentIsReported(string field, int value)
    {
        string root = CreateFixture();
        try
        {
            JsonObject economy = ReadJsonFixture(root, "Content/Data/economy.json");
            if (field == "qualitySellPercents")
                economy["qualitySellPercents"]!["silver"] = value;
            else
                economy[field] = value;
            WriteFixture(root, "Content/Data/economy.json", economy.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            Assert.Contains(report.Diagnostics, item => item.Path == "Content/Data/economy.json"
                && item.Severity == ContentDiagnosticSeverity.Error);
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void MalformedCommerceJsonIsReported()
    {
        string root = CreateFixture();
        try
        {
            File.WriteAllText(FixturePath(root, "Content/Data/commerce.json"),
                """{"commerces":[],"unknown":1}""");
            ContentValidationReport report = ValidateFixture(root);

            Assert.Contains(report.Diagnostics, item => item.Path == "Content/Data/commerce.json"
                && item.Message.Contains("inválido", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void CommerceUnknownOfferItemScheduleAndEmptyAcceptAreReported()
    {
        string root = CopyCurrentContentFixture();
        try
        {
            JsonObject commerce = ReadJsonFixture(root, "Content/Data/commerce.json");
            JsonArray entries = commerce["commerces"]!.AsArray();
            JsonObject store = entries.Select(entry => entry!.AsObject())
                .First(entry => (string?)entry["id"] == "farm.store");
            store["offers"]![0]!["itemId"] = "notAnItem";
            store["offers"]![0]!["stockRule"] = "sometimes";
            store["offers"]![1]!["stockRule"] = "sometimes";
            store["schedule"]![0]!["startMinute"] = 100;
            store["accepts"]![0]!["categories"] = new JsonArray();
            store["accepts"]![0]!["items"] = new JsonArray();
            WriteFixture(root, "Content/Data/commerce.json", commerce.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            Assert.Contains(report.Diagnostics, item => item.Path == "Content/Data/commerce.json"
                && item.Message.Contains("Oferta inválida em 'farm.store'", StringComparison.Ordinal));
            Assert.Contains(report.Diagnostics, item => item.Path == "Content/Data/commerce.json"
                && item.Message.Contains("Regra de estoque inválida em 'farm.store'", StringComparison.Ordinal));
            Assert.Contains(report.Diagnostics, item => item.Path == "Content/Data/commerce.json"
                && item.Message.Contains("Janela inválida em 'farm.store'", StringComparison.Ordinal));
            Assert.Contains(report.Diagnostics, item => item.Path == "Content/Data/commerce.json"
                && item.Message.Contains("Aceite vazio em 'farm.store'", StringComparison.Ordinal));
        }
        finally
        {
            DeleteFixture(root);
        }
    }

    [Fact]
    public void CommercePointNotBoundToAuthoredMapPointIsReported()
    {
        string root = CopyCurrentContentFixture();
        try
        {
            JsonObject commerce = ReadJsonFixture(root, "Content/Data/commerce.json");
            JsonObject itinerant = commerce["commerces"]!.AsArray()
                .Select(entry => entry!.AsObject())
                .First(entry => (string?)entry["id"] == "farm.itinerant");
            itinerant["pointId"] = "table.unknown";
            WriteFixture(root, "Content/Data/commerce.json", commerce.ToJsonString());

            ContentValidationReport report = ValidateFixture(root);

            ContentDiagnostic diagnostic = Assert.Single(report.Diagnostics);
            Assert.Equal("bindings", diagnostic.Name);
            Assert.Contains("farm.itinerant", diagnostic.Message, StringComparison.Ordinal);
            Assert.Contains("farm", diagnostic.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("table.farmhouse", diagnostic.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteFixture(root);
        }
    }
}
