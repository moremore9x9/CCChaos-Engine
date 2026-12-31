using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CCChaos.Engine.Animation;
using CCChaos.Engine.Collision;
using CCChaos.Engine.Maps;
using CCChaos.Engine.Rendering;
using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Combat;
using CCChaos.Game.ContentValidation;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class ContentStructureTests
{
    private const string ValidProps = """
        {
          "textureAsset": "Sprites/Objects/Props",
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
        File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "CCChaos.Game", "Content", "Data", "settings.json"));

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
            ["textureAsset"] = "Sprites/Characters/Player",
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

        Assert.Equal("Sprites/Objects/Props", definition.TextureAsset);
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

        Assert.Equal("Sprites/Characters/Player", definition.TextureAsset);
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
        Assert.Equal(
        [
            "Maps/Farm.tmj", "Maps/Farmhouse.tmj", "Maps/Greenhouse.tmj",
            "Maps/EcologyMeadow.tmj", "Maps/EcologyGrove.tmj", "Maps/EcologyNursery.tmj",
            "Maps/EcologyShaded.tmj", "Maps/EcologyBramble.tmj", "Maps/EcologyBeach.tmj",
            "Maps/EcologyAmberGlade.tmj",
        ], configuration.MapFiles);
        Assert.Equal(
        [
            "Fazenda", "Casa da fazenda", "Estufa", "Prado Sazonal", "Bosque das Árvores",
            "Viveiro Silvestre", "Bosque Sombrio", "Sebe dos Arbustos", "Praia das Marés",
            "Clareira Âmbar",
        ], configuration.Text.SceneNames);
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
        using (FileStream stream = File.OpenRead(Path.Combine(root, "Content", "Data", "props.json")))
            propsDefinition = PropAssets.ReadDocument(stream);
        Dictionary<string, PropAssets.PropDefinition> props =
            PropAssets.BuildDefinitions(propsDefinition, textureSize: null);

        TileMap farmMap = TiledMapReader.Load(Path.Combine(root, "Content", "Maps", "Farm.tmj"));
        TileMap houseMap = TiledMapReader.Load(Path.Combine(root, "Content", "Maps", "Farmhouse.tmj"));
        MapAssets.Definition farm = MapAssets.Definition.Read(farmMap, "Content/Maps/Farm.tmj",
            16, new Vector2(16, 16), id => props[id]);
        MapAssets.Definition house = MapAssets.Definition.Read(houseMap, "Content/Maps/Farmhouse.tmj",
            16, new Vector2(16, 16), id => props[id]);

        Assert.Equal("farm", farm.Id);
        Assert.Equal("Outdoor", farm.Climate.ToString());
        Assert.Equal("phase29-2", farm.ContentRevision);
        Assert.Equal(new Point(100, 75), new Point(farmMap.Width, farmMap.Height));
        Assert.Equal(new Vector2(78 * 16, 18 * 16), farm.GetSpawn("start"));
        Assert.Equal(new Vector2(82 * 16, 15 * 16), farm.GetSpawn("houseDoor"));
        Assert.Equal(new Vector2(80 * 16, 61 * 16), farm.GetSpawn("training"));
        Assert.Equal(3, farm.Transitions.Count);
        MapAssets.Transition toHouse = Assert.Single(farm.Transitions, transition => transition.TargetMap == "farmhouse");
        MapAssets.Transition toEcology = Assert.Single(farm.Transitions,
            transition => transition.TargetMap == "ecologyMeadow");
        Assert.Equal("toEcologyMeadow", toEcology.Region.Name);
        Assert.Equal("fromFarm", toEcology.TargetSpawn);
        Assert.False(toEcology.RequiresInteraction);
        Assert.Equal(new Vector2(60 * 16, 74 * 16), toEcology.Region.Position);
        Assert.Equal(new Vector2(32, 16), toEcology.Region.Size);
        Assert.Equal(new Vector2(60 * 16, 72 * 16), farm.GetSpawn("fromEcologyMeadow"));
        Assert.Contains(farm.Transitions, transition => transition.TargetMap == "greenhouse");
        Assert.Equal("toFarmhouse", toHouse.Region.Name);
        Assert.Equal("farmhouse", toHouse.TargetMap);
        Assert.Equal("start", toHouse.TargetSpawn);
        Assert.Equal(new Vector2(32, 16), toHouse.Region.Size);
        Assert.True(toHouse.RequiresInteraction);
        MapAssets.Transition toGreenhouse = Assert.Single(farm.Transitions,
            transition => transition.TargetMap == "greenhouse");
        Assert.True(toGreenhouse.RequiresInteraction);
        Assert.Equal(new Vector2(39 * 16, 11 * 16), toGreenhouse.Region.Position);
        Assert.Equal(new Vector2(16, 16), toGreenhouse.Region.Size);
        Assert.Null(farm.SleepPoint);
        Assert.NotNull(farm.TrainingDummy);
        Assert.Equal(new Vector2(81 * 16, 64 * 16), farm.TrainingDummy!.Value.Position);

        Assert.Equal(3, farm.Npcs.Count);
        MapAssets.NpcDefinition npc = Assert.Single(farm.Npcs, candidate => candidate.Id == "farm.neighbor");
        Assert.Equal("farm.neighbor", npc.DialogueId);
        Assert.Equal("farm.buyer", npc.CommerceId);
        Assert.Equal(new Vector2(12 * 16, 18 * 16), npc.Position);
        MapAssets.NpcDefinition traveler = Assert.Single(farm.Npcs, candidate => candidate.Id == "farm.traveler");
        Assert.Equal("farm.traveler", traveler.DialogueId);
        Assert.Null(traveler.CommerceId);
        Assert.Equal(new Vector2(88 * 16, 18 * 16), traveler.Position);
        MapAssets.NpcDefinition itinerant = Assert.Single(farm.Npcs, candidate => candidate.Id == "farm.itinerant");
        Assert.Equal("farm.itinerant", itinerant.DialogueId);
        Assert.Equal("farm.itinerant", itinerant.CommerceId);
        Assert.Equal(new Vector2(48 * 16, 18 * 16), itinerant.Position);

        MapAssets.PropPlacement houseProp = Assert.Single(farm.Props, candidate => candidate.Id == "house.farm");
        Assert.Equal(new Vector2(80 * 16, 6 * 16), houseProp.Position);
        MapAssets.PropPlacement chest = Assert.Single(farm.Props, candidate => candidate.Id == "chest.farmhouse");
        Assert.Equal("farmhouse.chest", chest.ContainerId);
        Assert.Equal(new Vector2(84 * 16, 12 * 16), chest.Position);
        Assert.Equal(chest, farm.FindPropAt(new Point(84, 12)));
        Assert.True(farm.Map.IsSolid(84, 12));
        Assert.All(farm.Props.Where(p => p.Id != "house.farm"), prop =>
            Assert.NotEmpty(prop.Id));
        MapAssets.PropPlacement shipping = Assert.Single(farm.Props, candidate => candidate.Id == "shipping.farm");
        Assert.Equal(new Vector2(74 * 16, 17 * 16), shipping.Position);
        Assert.Equal(shipping, farm.FindPropAt(new Point(74, 17)));
        Assert.Equal(shipping, farm.FindPropAt(new Point(75, 17)));
        MapAssets.PropPlacement rack = Assert.Single(farm.Props, candidate => candidate.Id == "rack.farm");
        Assert.Equal("farm.toolRack", rack.DialogueId);
        Assert.Equal(new Vector2(72 * 16, 17 * 16), rack.Position);
        Assert.Equal(rack, farm.FindPropAt(new Point(72, 17)));
        Assert.Equal(rack, farm.FindPropAt(new Point(73, 17)));
        MapAssets.PropPlacement sign = Assert.Single(farm.Props, candidate => candidate.Id == "sign.farm");
        Assert.Equal("farm.sign", sign.DialogueId);
        Assert.Equal(sign, farm.FindPropAt(new Point(63, 31)));
        Assert.Null(farm.FindPropAt(new Point(52, 34)));
        Assert.Equal(houseProp, farm.FindPropAt(new Point(80, 6)));
        Assert.Null(farm.FindPropAt(new Point(86, 6)));
        Assert.True(farm.Map.IsSolid(80, 6));
        Assert.True(farm.Map.IsSolid(85, 11));
        Assert.False(farm.Map.IsSolid(86, 6));
        Assert.True(farm.Map.IsSolid(36, 6));
        Assert.False(farm.Map.IsSolid(39, 11));
        Assert.False(farm.Map.IsSolid(73, 6));
        Assert.False(farm.Map.IsSolid(85, 13));

        Assert.Equal(2, farm.Lights.Length);
        Assert.Equal(83, farm.DepthElements.Count);
        MapAssets.DepthElement tree = Assert.Single(farm.DepthElements, element => element.Id == "depth:FarmTree01");
        Assert.Equal(RenderLayer.World, tree.Layer.RenderLayer);
        Assert.True(tree.Layer.IsDepthSorted);
        Assert.NotEmpty(tree.Cells);
        Assert.True(farm.DepthElements.All(element => element.Id.StartsWith("depth:FarmTree", StringComparison.Ordinal)
            || element.Id.StartsWith("depth:FarmRock", StringComparison.Ordinal)
            || element.Id == "depth:FarmGreenhouse"));
        MapAssets.DepthElement greenhouseStructure = Assert.Single(farm.DepthElements,
            element => element.Id == "depth:FarmGreenhouse");
        Assert.Equal(new Rectangle(36 * 16, 6 * 16, 112, 96), greenhouseStructure.VisualBounds);
        Assert.Equal(42, greenhouseStructure.Cells.Count);
        Assert.Equal(192, greenhouseStructure.FeetY);
        Assert.Equal(RenderLayer.Background, farmMap.Layers.Single(layer => layer.Name == "Ground").RenderLayer);
        Assert.Equal(RenderLayer.World, farmMap.Layers.Single(layer => layer.Name == "Obstacles").RenderLayer);

        Assert.Equal("farmhouse", house.Id);
        Assert.Equal("Indoor", house.Climate.ToString());
        Assert.Equal("phase32-1", house.ContentRevision);
        Assert.Equal(new Point(12, 11), new Point(houseMap.Width, houseMap.Height));
        Assert.Equal(new Vector2(3 * 16, 8 * 16), house.GetSpawn("start"));
        Assert.Equal(new Vector2(9 * 16, 8 * 16), house.SleepPoint);
        Assert.Equal(house.SleepPoint, house.GetSpawn(MapAssets.WakeSpawnName));
        Assert.Single(house.Transitions);
        MapAssets.Transition toFarm = Assert.Single(house.Transitions);
        Assert.Equal("toFarm", toFarm.Region.Name);
        Assert.Equal("farm", toFarm.TargetMap);
        Assert.Equal("houseDoor", toFarm.TargetSpawn);
        Assert.Equal(new Vector2(3 * 16, 9 * 16), toFarm.Region.Position);
        Assert.Equal(new Vector2(32, 16), toFarm.Region.Size);
        Assert.False(toFarm.RequiresInteraction);
        Assert.NotNull(house.ForecastPoint);
        Vector2 forecastPoint = house.ForecastPoint.Value;
        Assert.Equal(new Vector2(40, 56), forecastPoint);
        Assert.True(house.Map.IsSolid(2, 3));
        Assert.False(house.Map.IsSolid(1, 3));
        Assert.False(house.Map.IsSolid(3, 3));
        Assert.True(house.Map.IsSolid(2, 2));
        Assert.False(house.Map.IsSolid(2, 4));
        var forecastCollision = new DynamicObstacleGrid(house.Map);
        Vector2 forecastApproach = new(4 * 16 + 8, 3 * 16 + 8);
        Assert.False(TileCollision.HasLineOfSight(forecastCollision, forecastApproach, forecastPoint));
        Assert.True(TileCollision.HasLineOfSight(forecastCollision, forecastApproach, forecastPoint,
            allowSolidTarget: true));
        forecastCollision.AddObstacle(3, 3);
        Assert.False(TileCollision.HasLineOfSight(forecastCollision, forecastApproach, forecastPoint,
            allowSolidTarget: true));
        Assert.Empty(house.Npcs);
        Assert.Null(house.TrainingDummy);
        Assert.Equal(4, house.Props.Count);
        Assert.DoesNotContain(house.Props, candidate => candidate.Id == "chest.farmhouse");
        Assert.DoesNotContain(house.Props, candidate => candidate.CommerceId is not null);
        MapAssets.PropPlacement houseTable = Assert.Single(house.Props, candidate => candidate.Id == "table.farmhouse");
        Assert.Null(houseTable.CommerceId);
        Assert.Equal(new Vector2(5 * 16, 4 * 16), houseTable.Position);
        MapAssets.PropPlacement chair = Assert.Single(house.Props, candidate => candidate.Id == "chair.farmhouse");
        Assert.Equal(new Vector2(4 * 16, 4 * 16), chair.Position);
        MapAssets.PropPlacement plant = Assert.Single(house.Props, candidate => candidate.Id == "plant.farmhouse");
        Assert.Equal(new Vector2(1 * 16, 7 * 16), plant.Position);
        MapAssets.PropPlacement bed = Assert.Single(house.Props, candidate => candidate.Id == "bed.farmhouse");
        Assert.Equal(new Vector2(10 * 16, 7 * 16), bed.Position);
        Assert.Equal(new Vector2(16, 32), bed.Definition.FootprintSize);
        for (int row = 7; row <= 8; row++)
            Assert.True(house.Map.IsSolid(10, row));
        for (int column = 5; column <= 6; column++)
            Assert.True(house.Map.IsSolid(column, 4));
        Assert.True(house.Map.IsSolid(4, 4));
        Assert.True(house.Map.IsSolid(1, 7));
        Assert.True(house.Map.IsSolid(1, 8));
        Assert.False(house.Map.IsSolid(3, 9));
        Assert.False(house.Map.IsSolid(4, 9));
        Assert.False(house.Map.IsSolid(9, 8));
        Assert.False(house.Map.IsSolid(8, 5));
        Assert.Equal(RenderLayer.Foreground, houseMap.Layers.Single(layer => layer.Name == "Overhang").RenderLayer);
        Assert.Empty(house.DepthElements);

        TileMap greenhouseMap = TiledMapReader.Load(Path.Combine(root, "Content", "Maps", "Greenhouse.tmj"));
        MapAssets.Definition greenhouse = MapAssets.Definition.Read(greenhouseMap, "Content/Maps/Greenhouse.tmj",
            16, new Vector2(16, 16), id => props[id]);
        Assert.Equal("greenhouse", greenhouse.Id);
        Assert.Equal("Protected", greenhouse.Climate.ToString());
        Assert.Equal(new Vector2(10 * 16, 13 * 16), greenhouse.GetSpawn("start"));
        Assert.Single(greenhouse.Transitions);
        Assert.Equal("farm", greenhouse.Transitions[0].TargetMap);
        Assert.Equal("greenhouseDoor", greenhouse.Transitions[0].TargetSpawn);
        Assert.False(greenhouse.Transitions[0].RequiresInteraction);
        // As bordas externas de pedra foram removidas; só as paredes de madeira colidem.
        Assert.False(greenhouseMap.IsSolid(0, 0));
        Assert.False(greenhouseMap.IsSolid(1, 14));
        Assert.False(greenhouseMap.IsSolid(10, 15));
        Assert.True(greenhouseMap.IsSolid(3, 2));
        Assert.True(greenhouseMap.IsSolid(16, 13));
        Assert.False(greenhouseMap.IsSolid(9, 13));
        Assert.False(greenhouseMap.IsSolid(10, 13));
        Assert.False(greenhouseMap.IsSolid(9, 14));
        Assert.False(greenhouseMap.IsSolid(10, 14));
        string[] ecologyFiles =
        [
            "EcologyMeadow.tmj", "EcologyGrove.tmj", "EcologyNursery.tmj",
            "EcologyShaded.tmj", "EcologyBramble.tmj", "EcologyBeach.tmj",
            "EcologyAmberGlade.tmj",
        ];
        MapAssets.Definition[] ecologyMaps = ecologyFiles.Select(name =>
        {
            TileMap ecologyMap = TiledMapReader.Load(Path.Combine(root, "Content", "Maps", name));
            return MapAssets.Definition.Read(ecologyMap, $"Content/Maps/{name}",
                16, new Vector2(16, 16), id => props[id]);
        }).ToArray();
        Assert.Equal(
        [
            "ecologyMeadow", "ecologyGrove", "ecologyNursery", "ecologyShaded",
            "ecologyBramble", "ecologyBeach", "ecologyAmberGlade",
        ], ecologyMaps.Select(map => map.Id));
        Assert.All(ecologyMaps, map => Assert.Equal("Outdoor", map.Climate.ToString()));

        // Cada link é recíproco e o spawn de chegada nunca cai no portal de retorno.
        MapAssets.Definition[] maps = [farm, house, greenhouse, .. ecologyMaps];
        Assert.Empty(MapAssets.Definition.FindLinkErrors(maps, "start", requireSleepPoint: true));
        MapAssets.LinkError missingSleep = Assert.Single(
            MapAssets.Definition.FindLinkErrors([farm], "start", requireSleepPoint: true),
            error => error.Name == "sleep");
        Assert.Contains("ponto de sono", missingSleep.Message, StringComparison.Ordinal);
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
        report.Warning("Content/Data/a.json", null, null, "aviso", "requisito");
        Assert.False(report.HasErrors);
        Assert.Equal(0, report.ErrorCount);
        Assert.Equal(1, report.WarningCount);

        report.Error("Content/Data/b.json", null, null, "erro", "requisito");
        Assert.True(report.HasErrors);
        Assert.Equal(1, report.ErrorCount);
        Assert.Equal(1, report.WarningCount);
    }

    [Fact]
    public void ReportOrdersDiagnosticsByPathThenLocationAndName()
    {
        var report = new ContentValidationReport();
        report.Error("Content/Data/z.json", null, null, "z", "requisito");
        report.Warning("Content/Data/a.json", "linha 3", "b", "depois", "requisito");
        report.Warning("Content/Data/a.json", "linha 1", "a", "antes", "requisito");

        string[] identities = [.. report.Diagnostics.Select(item =>
            $"{item.Path}|{item.Location}|{item.Name}|{item.Message}")];

        Assert.Equal(
            ["Content/Data/a.json|linha 1|a|antes", "Content/Data/a.json|linha 3|b|depois", "Content/Data/z.json|||z"],
            identities);
    }
}
