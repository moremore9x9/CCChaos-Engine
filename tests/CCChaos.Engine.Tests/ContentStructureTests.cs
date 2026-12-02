using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CCChaos.Engine.Animation;
using CCChaos.Engine.Maps;
using CCChaos.Engine.Rendering;
using CCChaos.Game;
using CCChaos.Game.ContentValidation;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class ContentStructureTests
{
    private const string ValidProps = """
        {
          "textureAsset": "Textures/Props",
          "props": {
            "tree": {
              "sourceX": 0,
              "sourceY": 0,
              "width": 16,
              "height": 48,
              "footprintWidth": 16,
              "footprintHeight": 16
            }
          }
        }
        """;

    private const string ValidDialogue = """
        {
          "dialogues": [
            {
              "id": "courtyard.greeting",
              "speaker": "Guia do pátio",
              "lines": ["Olá!", "Até logo!"]
            }
          ]
        }
        """;

    private static readonly string[] RequiredClips =
    [
        "idleDown", "idleUp", "idleLeft", "idleRight",
        "walkDown", "walkUp", "walkLeft", "walkRight",
    ];

    private static PropAssets.Definition ReadProps(string json)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        return PropAssets.ReadDocument(stream);
    }

    private static PlayerAssets.Definition ReadPlayer(JsonObject root)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(root.ToJsonString()));
        return PlayerAssets.ReadDocument(stream);
    }

    private static DialogueCatalog.Document ReadDialogue(string json)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        return DialogueCatalog.ReadDocument(stream);
    }

    private static DemoConfiguration ReadSettings(string json)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        return DemoConfiguration.Read(stream);
    }

    private static string RepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "CCChaos.sln")))
            directory = directory.Parent;
        return directory?.FullName
            ?? throw new InvalidOperationException("Raiz do repositório não encontrada a partir do diretório de testes.");
    }

    private static string CurrentSettings() =>
        File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "CCChaos.Game", "Data", "settings.json"));

    private static JsonObject Mutate(string json, Action<JsonObject> mutation)
    {
        JsonObject root = JsonNode.Parse(json)!.AsObject();
        mutation(root);
        return root;
    }

    private static JsonArray Frames(params int[] frames)
    {
        var array = new JsonArray();
        foreach (int frame in frames) array.Add(frame);
        return array;
    }

    private static JsonObject CreatePlayerJson()
    {
        var clips = new JsonObject();
        foreach (string name in RequiredClips)
        {
            clips[name] = new JsonObject
            {
                ["frames"] = Frames(0),
                ["frameDurationMilliseconds"] = 100,
                ["loop"] = true,
            };
        }
        return new JsonObject
        {
            ["textureAsset"] = "Textures/Player",
            ["frameWidth"] = 16,
            ["frameHeight"] = 16,
            ["margin"] = 1,
            ["spacing"] = 2,
            ["clips"] = clips,
        };
    }

    [Fact]
    public void PropDefinitionsAreReadAndBuiltWithoutTexture()
    {
        PropAssets.Definition definition = ReadProps(ValidProps);
        Dictionary<string, PropAssets.PropDefinition> props = PropAssets.BuildDefinitions(definition, textureSize: null);

        Assert.Equal("Textures/Props", definition.TextureAsset);
        PropAssets.PropDefinition tree = Assert.Single(props).Value;
        Assert.Equal(new Rectangle(0, 0, 16, 48), tree.SourceRectangle);
        Assert.Equal(new Vector2(16, 48), tree.Size);
        Assert.Equal(new Vector2(16, 16), tree.FootprintSize);
        Assert.Equal(new Vector2(0, -32), tree.VisualOffset);
    }

    [Fact]
    public void PropReadDocumentRejectsMissingTextureAsset()
    {
        JsonObject root = Mutate(ValidProps, value => value.Remove("textureAsset"));
        Assert.Throws<JsonException>(() => ReadProps(root.ToJsonString()));
    }

    [Fact]
    public void PropReadDocumentRejectsEmptyDefinitions()
    {
        JsonObject root = Mutate(ValidProps, value => value["props"] = new JsonObject());
        Assert.Throws<JsonException>(() => ReadProps(root.ToJsonString()));
    }

    [Fact]
    public void PropReadDocumentRejectsUnknownFields()
    {
        JsonObject root = Mutate(ValidProps, value => value["unknown"] = true);
        Assert.Throws<JsonException>(() => ReadProps(root.ToJsonString()));
    }

    [Theory]
    [InlineData("width", 0)]
    [InlineData("width", -1)]
    [InlineData("height", 0)]
    [InlineData("footprintWidth", 0)]
    [InlineData("footprintHeight", -2)]
    public void BuildDefinitionsRejectsNonPositiveDimensions(string property, int value)
    {
        JsonObject root = Mutate(ValidProps, document => document["props"]!["tree"]![property] = value);
        PropAssets.Definition definition = ReadProps(root.ToJsonString());

        Assert.Throws<JsonException>(() => PropAssets.BuildDefinitions(definition, textureSize: null));
    }

    [Fact]
    public void BuildDefinitionsRejectsFootprintLargerThanVisualArea()
    {
        JsonObject root = Mutate(ValidProps, document => document["props"]!["tree"]!["footprintWidth"] = 17);
        PropAssets.Definition definition = ReadProps(root.ToJsonString());

        Assert.Throws<JsonException>(() => PropAssets.BuildDefinitions(definition, textureSize: null));
    }

    [Theory]
    [InlineData("sourceX")]
    [InlineData("sourceY")]
    public void BuildDefinitionsRejectsNegativeSource(string property)
    {
        JsonObject root = Mutate(ValidProps, document => document["props"]!["tree"]![property] = -1);
        PropAssets.Definition definition = ReadProps(root.ToJsonString());

        Assert.Throws<JsonException>(() => PropAssets.BuildDefinitions(definition, textureSize: null));
    }

    [Fact]
    public void BuildDefinitionsChecksTextureBoundsOnlyWhenKnown()
    {
        JsonObject root = Mutate(ValidProps, document => document["props"]!["tree"]!["sourceY"] = 100);
        PropAssets.Definition definition = ReadProps(root.ToJsonString());

        _ = PropAssets.BuildDefinitions(definition, textureSize: null);
        Assert.Throws<JsonException>(() => PropAssets.BuildDefinitions(definition, new Point(16, 128)));
        _ = PropAssets.BuildDefinitions(definition, new Point(16, 148));
    }

    [Fact]
    public void PlayerDefinitionIsReadAndBuiltWithRequiredClips()
    {
        PlayerAssets.Definition definition = ReadPlayer(CreatePlayerJson());
        Dictionary<string, AnimationClip> clips = PlayerAssets.BuildClips(definition, frameCount: null);

        Assert.Equal("Textures/Player", definition.TextureAsset);
        Assert.Equal(8, clips.Count);
        Assert.All(RequiredClips, name => Assert.True(clips.ContainsKey(name)));
        Assert.All(clips.Values, clip =>
        {
            Assert.Equal(1, clip.FrameCount);
            Assert.Equal(TimeSpan.FromMilliseconds(100), clip.FrameDuration);
            Assert.True(clip.Loop);
        });
    }

    [Fact]
    public void PlayerReadDocumentRejectsMissingTextureAsset()
    {
        JsonObject root = CreatePlayerJson();
        root.Remove("textureAsset");
        Assert.Throws<JsonException>(() => ReadPlayer(root));
    }

    [Fact]
    public void PlayerReadDocumentRejectsUnknownFields()
    {
        JsonObject root = CreatePlayerJson();
        root["unknown"] = true;
        Assert.Throws<JsonException>(() => ReadPlayer(root));
    }

    [Fact]
    public void BuildClipsRejectsZeroOrNegativeFrameDuration()
    {
        foreach (int duration in new[] { 0, -1 })
        {
            JsonObject root = CreatePlayerJson();
            root["clips"]!["idleDown"]!["frameDurationMilliseconds"] = duration;
            PlayerAssets.Definition definition = ReadPlayer(root);

            Assert.Throws<JsonException>(() => PlayerAssets.BuildClips(definition, frameCount: null));
        }
    }

    [Fact]
    public void BuildClipsRejectsNegativeFrame()
    {
        JsonObject root = CreatePlayerJson();
        root["clips"]!["idleDown"]!["frames"] = Frames(-1);
        PlayerAssets.Definition definition = ReadPlayer(root);

        Assert.Throws<JsonException>(() => PlayerAssets.BuildClips(definition, frameCount: null));
    }

    [Fact]
    public void BuildClipsChecksFrameBoundsOnlyWhenAtlasSizeIsKnown()
    {
        JsonObject root = CreatePlayerJson();
        root["clips"]!["idleDown"]!["frames"] = Frames(12);
        PlayerAssets.Definition definition = ReadPlayer(root);

        _ = PlayerAssets.BuildClips(definition, frameCount: null);
        _ = PlayerAssets.BuildClips(definition, frameCount: 13);
        Assert.Throws<JsonException>(() => PlayerAssets.BuildClips(definition, frameCount: 12));
    }

    [Fact]
    public void BuildClipsRejectsMissingRequiredClip()
    {
        JsonObject root = CreatePlayerJson();
        root["clips"]!.AsObject().Remove("walkRight");
        PlayerAssets.Definition definition = ReadPlayer(root);

        Assert.Throws<JsonException>(() => PlayerAssets.BuildClips(definition, frameCount: null));
    }

    [Theory]
    [InlineData("frameWidth", 0)]
    [InlineData("frameHeight", 0)]
    [InlineData("margin", -1)]
    [InlineData("spacing", -1)]
    public void BuildClipsRejectsInvalidFrameGeometry(string property, int value)
    {
        JsonObject root = CreatePlayerJson();
        root[property] = value;
        PlayerAssets.Definition definition = ReadPlayer(root);

        Assert.Throws<ArgumentOutOfRangeException>(() => PlayerAssets.BuildClips(definition, frameCount: null));
    }

    [Fact]
    public void DialogueDefinitionIsReadAndValidated()
    {
        DialogueCatalog.Document document = ReadDialogue(ValidDialogue);

        DialogueCatalog.Definition definition = Assert.Single(document.Dialogues);
        DialogueCatalog.ValidateShape(definition);
        Assert.Equal("courtyard.greeting", definition.Id);
        Assert.Equal("Guia do pátio", definition.Speaker);
        Assert.Equal(["Olá!", "Até logo!"], definition.Lines);
    }

    [Fact]
    public void DialogueReadDocumentRejectsUnknownFields()
    {
        JsonObject root = Mutate(ValidDialogue, value => value["unknown"] = true);
        Assert.Throws<JsonException>(() => ReadDialogue(root.ToJsonString()));
    }

    [Fact]
    public void DialogueReadDocumentRejectsEmptyCatalog()
    {
        JsonObject root = Mutate(ValidDialogue, value => value["dialogues"] = new JsonArray());
        Assert.Throws<JsonException>(() => ReadDialogue(root.ToJsonString()));
    }

    [Fact]
    public void DialogueReadDocumentRejectsMissingId()
    {
        JsonObject root = Mutate(ValidDialogue, value => value["dialogues"]![0]!.AsObject().Remove("id"));
        Assert.Throws<JsonException>(() => ReadDialogue(root.ToJsonString()));
    }

    [Theory]
    [InlineData("id")]
    [InlineData("speaker")]
    public void DialogueValidateShapeRejectsBlankIdentity(string property)
    {
        JsonObject root = Mutate(ValidDialogue, value => value["dialogues"]![0]![property] = " ");
        DialogueCatalog.Definition definition = Assert.Single(ReadDialogue(root.ToJsonString()).Dialogues);

        Assert.Throws<ArgumentException>(() => DialogueCatalog.ValidateShape(definition));
    }

    [Fact]
    public void DialogueReadDocumentRejectsMissingLines()
    {
        JsonObject root = Mutate(ValidDialogue, value => value["dialogues"]![0]!.AsObject().Remove("lines"));
        Assert.Throws<JsonException>(() => ReadDialogue(root.ToJsonString()));
    }

    [Fact]
    public void DialogueValidateShapeRejectsEmptyLines()
    {
        JsonObject root = Mutate(ValidDialogue, value => value["dialogues"]![0]!["lines"] = new JsonArray());
        DialogueCatalog.Definition definition = Assert.Single(ReadDialogue(root.ToJsonString()).Dialogues);

        Assert.Throws<JsonException>(() => DialogueCatalog.ValidateShape(definition));
    }

    [Fact]
    public void CurrentSettingsAreReadableWithoutGraphics()
    {
        DemoConfiguration configuration = ReadSettings(CurrentSettings());

        Assert.Equal(16, configuration.TileSize);
        Assert.Equal(["Maps/Farm.tmj", "Maps/Courtyard.tmj", "Maps/Room.tmj", "Maps/Arena.tmj"], configuration.MapFiles);
        Assert.Equal(["Fazenda", "Pátio", "Sala de teste", "Arena de treino"], configuration.Text.SceneNames);
        Assert.True(configuration.DiagnosticsVisible);
        Assert.True(configuration.LogDiagnostics);
    }

    [Fact]
    public void SettingsReadRejectsMissingTileSize()
    {
        JsonObject root = Mutate(CurrentSettings(), value => value.Remove("tileSize"));
        Assert.Throws<JsonException>(() => ReadSettings(root.ToJsonString()));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void SettingsReadRejectsNonPositiveTileSize(int tileSize)
    {
        JsonObject root = Mutate(CurrentSettings(), value => value["tileSize"] = tileSize);
        Assert.Throws<JsonException>(() => ReadSettings(root.ToJsonString()));
    }

    [Fact]
    public void SettingsReadRejectsUnknownFields()
    {
        JsonObject root = Mutate(CurrentSettings(), value => value["unknown"] = true);
        Assert.Throws<JsonException>(() => ReadSettings(root.ToJsonString()));
    }

    [Fact]
    public void SettingsReadRejectsWindowSmallerThanInternalResolution()
    {
        JsonObject root = Mutate(CurrentSettings(), value =>
        {
            int internalWidth = value["rendering"]!["internalWidth"]!.GetValue<int>();
            value["window"]!["width"] = internalWidth - 1;
        });
        Assert.Throws<JsonException>(() => ReadSettings(root.ToJsonString()));
    }

    [Fact]
    public void OptionalDiagnosticSettingsMayBeOmitted()
    {
        JsonObject root = Mutate(CurrentSettings(), value =>
        {
            value.Remove("diagnosticsVisible");
            value.Remove("logDiagnostics");
        });
        DemoConfiguration configuration = ReadSettings(root.ToJsonString());

        Assert.True(configuration.DiagnosticsVisible);
        Assert.True(configuration.LogDiagnostics);
    }

    [Fact]
    public void MapDefinitionReadsCurrentMapsWithoutGraphics()
    {
        string root = Path.Combine(RepositoryRoot(), "src", "CCChaos.Game");
        PropAssets.Definition propsDefinition;
        using (FileStream stream = File.OpenRead(Path.Combine(root, "Data", "props.json")))
            propsDefinition = PropAssets.ReadDocument(stream);
        Dictionary<string, PropAssets.PropDefinition> props =
            PropAssets.BuildDefinitions(propsDefinition, textureSize: null);

        TileMap farmMap = TiledMapReader.Load(Path.Combine(root, "Data", "Maps", "Farm.tmj"));
        TileMap courtyardMap = TiledMapReader.Load(Path.Combine(root, "Data", "Maps", "Courtyard.tmj"));
        TileMap roomMap = TiledMapReader.Load(Path.Combine(root, "Data", "Maps", "Room.tmj"));
        TileMap arenaMap = TiledMapReader.Load(Path.Combine(root, "Data", "Maps", "Arena.tmj"));
        MapAssets.Definition farm = MapAssets.Definition.Read(farmMap, "Data/Maps/Farm.tmj",
            16, new Vector2(16, 16), id => props[id]);
        MapAssets.Definition courtyard = MapAssets.Definition.Read(courtyardMap, "Data/Maps/Courtyard.tmj",
            16, new Vector2(16, 16), id => props[id]);
        MapAssets.Definition room = MapAssets.Definition.Read(roomMap, "Data/Maps/Room.tmj",
            16, new Vector2(16, 16), id => props[id]);
        MapAssets.Definition arena = MapAssets.Definition.Read(arenaMap, "Data/Maps/Arena.tmj",
            16, new Vector2(16, 16), id => props[id]);

        Assert.Equal("farm", farm.Id);
        Assert.Equal(new Vector2(80, 144), farm.GetSpawn("start"));
        Assert.Single(farm.Spawns);
        Assert.Single(farm.Transitions);
        Assert.Contains(farm.Transitions, item => item.TargetMap == "courtyard" && item.TargetSpawn == "start");
        Assert.DoesNotContain(farm.Transitions, item => item.TargetMap == "room");
        Assert.Empty(farm.Npcs);
        Assert.Empty(farm.Props);
        Assert.Null(farm.SleepPoint);

        Assert.Equal("courtyard", courtyard.Id);
        Assert.Equal(new Vector2(240, 208), courtyard.GetSpawn("start"));
        Assert.Null(courtyard.SleepPoint);
        Assert.Equal(3, courtyard.Transitions.Count);
        MapAssets.Transition transition = Assert.Single(courtyard.Transitions, item => item.Region.Name == "portal");
        Assert.Equal("room", transition.TargetMap);
        Assert.Equal("start", transition.TargetSpawn);
        MapAssets.Transition toFarm = Assert.Single(courtyard.Transitions, item => item.Region.Name == "toFarm");
        Assert.Equal("farm", toFarm.TargetMap);
        Assert.Equal("start", toFarm.TargetSpawn);
        Assert.Equal(new Vector2(48, 208), toFarm.Region.Position);
        MapAssets.Transition toArena = Assert.Single(courtyard.Transitions, item => item.Region.Name == "toArena");
        Assert.Equal("arena", toArena.TargetMap);
        Assert.Equal("start", toArena.TargetSpawn);
        Assert.Equal(new Vector2(208, 256), toArena.Region.Position);
        Assert.Equal(new Vector2(208, 224), courtyard.GetSpawn("arenaReturn"));
        MapAssets.NpcDefinition npc = Assert.Single(courtyard.Npcs);
        Assert.Equal("courtyard.greeter", npc.Id);
        Assert.Equal("courtyard.greeting", npc.DialogueId);
        MapAssets.PropPlacement prop = Assert.Single(courtyard.Props, candidate => candidate.Id == "tree.courtyard");
        Assert.Null(prop.DialogueId);
        MapAssets.PropPlacement sign = Assert.Single(courtyard.Props, candidate => candidate.Id == "sign.courtyard");
        Assert.Equal("courtyard.gardenSign", sign.DialogueId);
        Assert.Equal(sign, courtyard.FindPropAt(new Point(19, 15)));
        Assert.Null(courtyard.FindPropAt(new Point(19, 16)));

        Assert.Equal(2, courtyard.DepthElements.Count);
        MapAssets.DepthElement hedge = Assert.Single(courtyard.DepthElements, element => element.Id == "depth:GardenHedge");
        Assert.Equal(192, hedge.FeetY);
        Assert.Equal(new Rectangle(256, 160, 48, 32), hedge.VisualBounds);
        Assert.Equal(6, hedge.Cells.Count);
        for (int row = 10; row <= 11; row++)
            for (int column = 16; column <= 18; column++)
                Assert.False(courtyard.Map.IsSolid(column, row));

        MapAssets.DepthElement farmTree = Assert.Single(courtyard.DepthElements, element => element.Id == "depth:FarmTree");
        Assert.Equal(192, farmTree.FeetY);
        Assert.Equal(new Rectangle(320, 128, 48, 64), farmTree.VisualBounds);
        Assert.Equal(12, farmTree.Cells.Count);
        for (int row = 8; row <= 11; row++)
            for (int column = 20; column <= 22; column++)
                Assert.False(courtyard.Map.IsSolid(column, row));

        Assert.Contains(courtyard.Map.TileSets, set => set.Name == "FarmTerrain" && set.FirstGlobalId == 9);
        Assert.Contains(courtyard.Map.TileSets, set => set.Name == "FarmProps" && set.FirstGlobalId == 73);
        TileLayer farmDetails = Assert.Single(courtyard.Map.Layers, layer => layer.Name == "FarmDetails");
        Assert.Equal(RenderLayer.World, farmDetails.RenderLayer);
        Assert.False(farmDetails.IsDepthSorted);
        Assert.Equal(64u, farmDetails.GetTile(14, 9));
        Assert.Equal(65u, farmDetails.GetTile(14, 13));
        Assert.Equal(66u, farmDetails.GetTile(16, 14));
        Assert.Equal(67u, farmDetails.GetTile(13, 15));
        int detailCells = 0;
        for (int row = 0; row < farmDetails.Height; row++)
            for (int column = 0; column < farmDetails.Width; column++)
            {
                if (farmDetails.GetTile(column, row) == 0) continue;
                detailCells++;
                Assert.False(courtyard.Map.IsSolid(column, row));
                Assert.Null(courtyard.FindPropAt(new Point(column, row)));
            }
        Assert.Equal(9, detailCells);
        TileLayer farmTreeLayer = Assert.Single(courtyard.Map.Layers, layer => layer.Name == "FarmTree");
        Assert.Equal(RenderLayer.World, farmTreeLayer.RenderLayer);
        Assert.True(farmTreeLayer.IsDepthSorted);
        TileLayer overhang = Assert.Single(courtyard.Map.Layers, layer => layer.Name == "Overhang");
        Assert.Equal(RenderLayer.Foreground, overhang.RenderLayer);
        Assert.False(overhang.IsDepthSorted);
        Assert.Empty(room.DepthElements);

        Assert.Equal("room", room.Id);
        Assert.Equal(new Vector2(304, 176), room.SleepPoint);
        Assert.Equal(room.SleepPoint, room.GetSpawn(MapAssets.WakeSpawnName));
        Assert.False(room.Spawns.ContainsKey("farm"));
        Assert.Single(room.Transitions);
        Assert.Contains(room.Transitions, item => item.TargetMap == "courtyard" && item.TargetSpawn == "start");
        Assert.DoesNotContain(room.Transitions, item => item.TargetMap == "farm");
        MapAssets.PropPlacement bed = Assert.Single(room.Props, candidate => candidate.Id == "bed.room");
        Assert.Equal(new Vector2(304, 192), bed.Position);
        for (int column = 19; column <= 21; column++)
            Assert.True(room.Map.IsSolid(column, 12));
        Assert.False(room.Map.IsSolid(19, 11));
        Assert.Equal("arena", arena.Id);
        Assert.Equal(new Vector2(80, 224), arena.GetSpawn("start"));
        Assert.Single(arena.Transitions);
        Assert.Null(arena.SleepPoint);
        Assert.Empty(arena.Npcs);
        Assert.Empty(arena.Props);
        Assert.Null(arena.TrainingDummy);
        Assert.Empty(MapAssets.Definition.FindLinkErrors([farm, courtyard, room, arena], "start",
            requireSleepPoint: true));
        MapAssets.LinkError missingSleep = Assert.Single(
            MapAssets.Definition.FindLinkErrors([farm, courtyard], "start", requireSleepPoint: true),
            error => error.Name == "sleep");
        Assert.Contains("ponto de sono", missingSleep.Message, StringComparison.Ordinal);

        // Cada link é recíproco e o spawn de chegada nunca cai no portal de retorno.
        MapAssets.Definition[] maps = [farm, courtyard, room, arena];
        foreach (MapAssets.Definition source in maps)
            foreach (MapAssets.Transition link in source.Transitions)
            {
                MapAssets.Definition target = Assert.Single(maps, map => map.Id == link.TargetMap);
                Assert.Contains(target.Transitions, back => back.TargetMap == source.Id);
                Vector2 arrival = target.GetSpawn(link.TargetSpawn);
                foreach (MapAssets.Transition targetPortal in target.Transitions)
                    Assert.False(targetPortal.Region.Intersects(arrival, new Vector2(16, 16)),
                        $"Chegada '{link.TargetSpawn}' em '{target.Id}' sobrepõe '{targetPortal.Region.Name}'.");
            }
    }

    [Fact]
    public void ReportCountsSeveritiesAndHasErrors()
    {
        var report = new ContentValidationReport();
        report.Warning("Data/a.json", null, null, "aviso", "requisito");
        Assert.False(report.HasErrors);
        Assert.Equal(0, report.ErrorCount);
        Assert.Equal(1, report.WarningCount);

        report.Error("Data/b.json", null, null, "erro", "requisito");
        Assert.True(report.HasErrors);
        Assert.Equal(1, report.ErrorCount);
        Assert.Equal(1, report.WarningCount);
    }

    [Fact]
    public void ReportOrdersDiagnosticsByPathThenLocationAndName()
    {
        var report = new ContentValidationReport();
        report.Error("Data/z.json", null, null, "z", "requisito");
        report.Warning("Data/a.json", "linha 3", "b", "depois", "requisito");
        report.Warning("Data/a.json", "linha 1", "a", "antes", "requisito");

        string[] identities = [.. report.Diagnostics.Select(item =>
            $"{item.Path}|{item.Location}|{item.Name}|{item.Message}")];

        Assert.Equal(
            ["Data/a.json|linha 1|a|antes", "Data/a.json|linha 3|b|depois", "Data/z.json|||z"],
            identities);
    }
}
