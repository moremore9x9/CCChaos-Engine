using CCChaos.Engine.Entities;
using CCChaos.Engine.Maps;
using CCChaos.Engine.Simulation;
using CCChaos.Engine.World;
using CCChaos.Game;
using CCChaos.Game.Farming;
using CCChaos.Game.Resources;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Valida o candidato de save contra o mapa autorado compartilhado pelo runtime:
/// props, NPCs/propriedade de patrulha, portais, spawns e colisão estática.
/// </summary>
public sealed class DemoSaveValidationTests
{
    private static readonly Vector2 PlayerSize = new(16, 16);

    [Fact]
    public void AcceptsObjectOnFreeTileAndAtFormerSignArea()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        DemoSaveData data = CreateData(
            new PlacedObjectState { Id = "placed.free", DefinitionId = "tree", TileX = 10, TileY = 20 },
            new PlacedObjectState { Id = "placed.farmEdge", DefinitionId = "tree", TileX = 18, TileY = 22 });

        int index = data.Validate(maps, PlayerSize, getProp, Clock());

        Assert.Equal(1, index);
    }

    [Fact]
    public void RejectsObjectOnAuthorSolidTileIncludingAuthoredProps()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        DemoSaveData data = CreateData(
            new PlacedObjectState { Id = "placed.sign", DefinitionId = "tree", TileX = 19, TileY = 15 });

        InvalidDataException exception = Assert.Throws<InvalidDataException>(
            () => data.Validate(maps, PlayerSize, getProp, Clock()));

        Assert.Contains("terreno sólido", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RejectsObjectInsideNpcPatrolCorridor()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        DemoSaveData data = CreateData(
            new PlacedObjectState { Id = "placed.npc", DefinitionId = "tree", TileX = 18, TileY = 13 });

        InvalidDataException exception = Assert.Throws<InvalidDataException>(
            () => data.Validate(maps, PlayerSize, getProp, Clock()));

        Assert.Contains("NPC", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RejectsObjectOverlappingPortalOrSpawn()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        DemoSaveData portal = CreateData(
            new PlacedObjectState { Id = "placed.portal", DefinitionId = "tree", TileX = 25, TileY = 13 });
        DemoSaveData spawn = CreateData(
            new PlacedObjectState { Id = "placed.spawn", DefinitionId = "tree", TileX = 15, TileY = 13 });

        InvalidDataException portalError = Assert.Throws<InvalidDataException>(
            () => portal.Validate(maps, PlayerSize, getProp, Clock()));
        InvalidDataException spawnError = Assert.Throws<InvalidDataException>(
            () => spawn.Validate(maps, PlayerSize, getProp, Clock()));

        Assert.Contains("portal", portalError.Message, StringComparison.Ordinal);
        Assert.Contains("spawn", spawnError.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RejectsObjectOverlappingSavedPlayerInActiveArea()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        DemoSaveData data = CreateData(
            new PlacedObjectState { Id = "placed.player", DefinitionId = "tree", TileX = 10, TileY = 18 },
            playerTile: new Point(10, 18));

        InvalidDataException exception = Assert.Throws<InvalidDataException>(
            () => data.Validate(maps, PlayerSize, getProp, Clock()));

        Assert.Contains("jogador", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AcceptsFullRosterAndExplicitAreaForAnInactiveNpc()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        DemoSaveData data = CreateDataWithNpcs(
        [
            new DemoNpc.State(new EntityState("courtyard.greeter", 17 * 16, 13 * 16), 2),
            new DemoNpc.State(new EntityState("room.greeter", 17 * 16, 13 * 16), 1)
            {
                AreaId = "room",
            },
        ]);

        int index = data.Validate(maps, PlayerSize, getProp, Clock());

        Assert.Equal(1, index);
    }

    [Fact]
    public void AcceptsLegacyActiveAreaOnlyStateAndLeavesInactiveNpcToAuthoredDefault()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        DemoSaveData legacy = CreateDataWithNpcs(
        [
            new DemoNpc.State(new EntityState("courtyard.greeter", 17 * 16, 13 * 16), 0),
        ]);

        int index = legacy.Validate(maps, PlayerSize, getProp, Clock());

        Assert.Equal(1, index);
    }

    [Fact]
    public void RejectsNpcStateForUnknownArea()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        DemoSaveData data = CreateDataWithNpcs(
        [
            new DemoNpc.State(new EntityState("courtyard.greeter", 17 * 16, 13 * 16), 0),
            new DemoNpc.State(new EntityState("room.greeter", 17 * 16, 13 * 16), 0)
            {
                AreaId = "missing",
            },
        ]);

        InvalidDataException exception = Assert.Throws<InvalidDataException>(
            () => data.Validate(maps, PlayerSize, getProp, Clock()));

        Assert.Contains("não existe", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RejectsObjectOverlappingFarmlandWhenCatalogIsProvided()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        FarmlandCatalog farmland = LoadFarmland();
        DemoSaveData data = CreateData(
            new PlacedObjectState { Id = "placed.farm", DefinitionId = "tree", TileX = 12, TileY = 20 });

        InvalidDataException exception = Assert.Throws<InvalidDataException>(
            () => data.Validate(maps, PlayerSize, getProp, Clock(), farmland));

        Assert.Contains("farmland", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AcceptsFarmSaveWithFreeObjectAndInactiveAreaSnapshots()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        FarmlandCatalog farmland = LoadFarmland();
        DemoSaveData data = CreateFarmData(new Point(5, 9),
            new PlacedObjectState { Id = "placed.farmFree", DefinitionId = "tree", TileX = 6, TileY = 9 });

        int index = data.Validate(maps, PlayerSize, getProp, Clock(), farmland);

        Assert.Equal(0, index);
    }

    [Fact]
    public void AcceptsLegacySaveInRoomAfterFarmIsRegistered()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        var data = new DemoSaveData
        {
            AreaId = "room",
            Player = new EntityState("player", 15 * 16, 13 * 16),
            Npcs =
            [
                new DemoNpc.State(new EntityState("room.greeter", 17 * 16, 13 * 16), 0),
            ],
            Audio = new DemoAudioSettings { MusicVolume = 0.1f, EffectsVolume = 0.35f, Muted = false },
            Areas = [],
            WorldTime = new SimulationClockState(0, 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator),
        };

        int index = data.Validate(maps, PlayerSize, getProp, Clock());

        Assert.Equal(2, index);
    }

    [Fact]
    public void RejectsFarmPlayerOnTreeTrunkOrPortal()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        DemoSaveData trunk = CreateFarmData(new Point(3, 25));
        DemoSaveData portal = CreateFarmData(new Point(2, 9));

        InvalidDataException trunkError = Assert.Throws<InvalidDataException>(
            () => trunk.Validate(maps, PlayerSize, getProp, Clock(), resources: LoadResources()));
        InvalidDataException portalError = Assert.Throws<InvalidDataException>(
            () => portal.Validate(maps, PlayerSize, getProp, Clock(), resources: LoadResources()));

        Assert.Contains("posição do jogador", trunkError.Message, StringComparison.Ordinal);
        Assert.Contains("portal", portalError.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(int.MaxValue, 9)]
    [InlineData(6, int.MaxValue)]
    public void RejectsPlacedCoordinatesThatWouldWrapFootprintArithmetic(int x, int y)
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        DemoSaveData data = CreateFarmData(new Point(5, 9),
            new PlacedObjectState { Id = "placed.overflow", DefinitionId = "tree", TileX = x, TileY = y });

        InvalidDataException error = Assert.Throws<InvalidDataException>(
            () => data.Validate(maps, PlayerSize, getProp, Clock(), LoadFarmland(), LoadResources()));

        Assert.Contains("fora dos limites", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RejectsObjectOverlappingFractionalPlayerPosition()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        DemoSaveData touching = CreateFarmData(new Point(5, 9),
            new PlacedObjectState { Id = "placed.farmFree", DefinitionId = "tree", TileX = 6, TileY = 9 });
        Assert.Equal(0, touching.Validate(maps, PlayerSize, getProp, Clock(), LoadFarmland(), LoadResources()));
        DemoSaveData overlapping = touching with
        {
            Player = new EntityState("player", touching.Player.X + .5f, touching.Player.Y),
        };
        Assert.Contains("posição salva do jogador", Assert.Throws<InvalidDataException>(
            () => overlapping.Validate(maps, PlayerSize, getProp, Clock(), LoadFarmland(), LoadResources())).Message,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RejectsFarmObjectOnTrunkOrFarmland()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        FarmlandCatalog farmland = LoadFarmland();
        DemoSaveData trunk = CreateFarmData(new Point(5, 9),
            new PlacedObjectState { Id = "placed.trunk", DefinitionId = "tree", TileX = 3, TileY = 25 });
        DemoSaveData field = CreateFarmData(new Point(5, 9),
            new PlacedObjectState { Id = "placed.field", DefinitionId = "tree", TileX = 20, TileY = 28 });

        InvalidDataException trunkError = Assert.Throws<InvalidDataException>(
            () => trunk.Validate(maps, PlayerSize, getProp, Clock(), farmland, LoadResources()));
        InvalidDataException fieldError = Assert.Throws<InvalidDataException>(
            () => field.Validate(maps, PlayerSize, getProp, Clock(), farmland, LoadResources()));

        Assert.Contains("terreno sólido", trunkError.Message, StringComparison.Ordinal);
        Assert.Contains("farmland", fieldError.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ValidatesTheWholeResourceSnapshotBeforePublishingTheRestoredSession()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        ResourceCatalog catalog = LoadResources();
        DemoSaveData removed = CreateFarmData(new Point(5, 9),
            new PlacedObjectState { Id = "placed.removedTrunk", DefinitionId = "tree", TileX = 3, TileY = 25 })
            with
            {
                Resources = new ResourceSaveData
                {
                    Instances =
                    [
                        new ResourceInstanceSaveData
                        {
                            AreaId = "farm",
                            InstanceId = "farm.tree.west_b",
                            Stage = ResourceSession.RemovedStage,
                            RemainingHits = 0,
                        },
                    ],
                },
            };

        int index = removed.Validate(maps, PlayerSize, getProp, Clock(), null, catalog,
            out ResourceSession? restored);

        Assert.Equal(0, index);
        Assert.NotNull(restored);
        Assert.Equal(ResourceStage.Removed, restored.Get("farm.tree.west_b").Stage);

        DemoSaveData duplicate = removed with
        {
            Resources = new ResourceSaveData
            {
                Instances =
                [
                    removed.Resources!.Instances[0],
                    removed.Resources.Instances[0],
                ],
            },
        };
        DemoSaveData unknown = removed with
        {
            Resources = new ResourceSaveData
            {
                Instances =
                [
                    new ResourceInstanceSaveData
                    {
                        AreaId = "farm",
                        InstanceId = "farm.tree.unknown",
                        Stage = ResourceSession.IntactStage,
                        RemainingHits = 10,
                    },
                ],
            },
        };
        DemoSaveData badHits = removed with
        {
            Resources = new ResourceSaveData
            {
                Instances =
                [
                    new ResourceInstanceSaveData
                    {
                        AreaId = "farm",
                        InstanceId = "farm.tree.west_b",
                        Stage = ResourceSession.StumpStage,
                        RemainingHits = 6,
                    },
                ],
            },
        };

        Assert.Throws<InvalidDataException>(() => duplicate.Validate(maps, PlayerSize, getProp, Clock(),
            resources: catalog));
        Assert.Throws<InvalidDataException>(() => unknown.Validate(maps, PlayerSize, getProp, Clock(),
            resources: catalog));
        Assert.Throws<InvalidDataException>(() => badHits.Validate(maps, PlayerSize, getProp, Clock(),
            resources: catalog));
    }

    private static DemoSaveData CreateFarmData(Point playerTile, PlacedObjectState? placed = null) => new()
    {
        AreaId = "farm",
        Player = new EntityState("player", playerTile.X * 16, playerTile.Y * 16),
        Npcs = [],
        Audio = new DemoAudioSettings { MusicVolume = 0.1f, EffectsVolume = 0.35f, Muted = false },
        Areas =
        [
            new AreaSaveData
            {
                AreaId = "farm",
                PlacedObjects = placed is null ? [] : [placed],
                LastProcessedWorldTicks = 0,
            },
            new AreaSaveData
            {
                AreaId = "courtyard",
                PlacedObjects = [],
                LastProcessedWorldTicks = 2 * TimeSpan.TicksPerHour,
            },
            new AreaSaveData
            {
                AreaId = "room",
                PlacedObjects = [],
                LastProcessedWorldTicks = 0,
            },
        ],
        WorldTime = new SimulationClockState(2 * TimeSpan.TicksPerHour, 0,
            DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator),
    };

    private static SimulationClock Clock() =>
        new(DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);

    private static DemoSaveData CreateData(PlacedObjectState first, PlacedObjectState? second = null,
        Point? playerTile = null)
    {
        Point player = playerTile ?? new Point(10, 18);
        PlacedObjectState[] objects = second is null ? [first] : [first, second];
        return new DemoSaveData
        {
            AreaId = "courtyard",
            Player = new EntityState("player", player.X * 16, player.Y * 16),
            Npcs =
            [
                new DemoNpc.State(new EntityState("courtyard.greeter", 17 * 16, 13 * 16), 0),
            ],
            Audio = new DemoAudioSettings { MusicVolume = 0.1f, EffectsVolume = 0.35f, Muted = false },
            Areas =
            [
                new AreaSaveData
                {
                    AreaId = "courtyard",
                    PlacedObjects = objects,
                    LastProcessedWorldTicks = 0,
                },
            ],
            WorldTime = new SimulationClockState(0, 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator),
        };
    }

    private static DemoSaveData CreateDataWithNpcs(DemoNpc.State[] npcs) => new()
    {
        AreaId = "courtyard",
        Player = new EntityState("player", 10 * 16, 18 * 16),
        Npcs = npcs,
        Audio = new DemoAudioSettings { MusicVolume = 0.1f, EffectsVolume = 0.35f, Muted = false },
        Areas = [],
        WorldTime = new SimulationClockState(0, 0,
            DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator),
    };

    private static (MapAssets.Definition[] Maps, Func<string, PropAssets.PropDefinition> GetProp) LoadWorld()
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
        MapAssets.Definition farm = MapAssets.Definition.Read(farmMap,
            "Data/Maps/Farm.tmj", 16, PlayerSize, id => props[id]);
        MapAssets.Definition courtyard = MapAssets.Definition.Read(courtyardMap,
            "Data/Maps/Courtyard.tmj", 16, PlayerSize, id => props[id]);
        MapAssets.Definition room = MapAssets.Definition.Read(roomMap,
            "Data/Maps/Room.tmj", 16, PlayerSize, id => props[id]);
        return ([farm, courtyard, room], id => props[id]);
    }

    private static FarmlandCatalog LoadFarmland()
    {
        string path = Path.Combine(RepositoryRoot(), "src", "CCChaos.Game", "Data", "farmland.json");
        using FileStream stream = File.OpenRead(path);
        return FarmlandCatalog.ReadDocument(stream);
    }

    private static ResourceCatalog LoadResources()
    {
        string path = Path.Combine(RepositoryRoot(), "src", "CCChaos.Game", "Data", "resources.json");
        using FileStream stream = File.OpenRead(path);
        return ResourceCatalog.ReadDocument(stream);
    }

    private static string RepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "CCChaos.sln")))
            directory = directory.Parent;
        return directory?.FullName
            ?? throw new InvalidOperationException("Raiz do repositório não encontrada a partir do diretório de testes.");
    }
}
