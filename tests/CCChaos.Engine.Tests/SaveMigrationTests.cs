using CCChaos.Engine.Entities;
using CCChaos.Engine.Maps;
using CCChaos.Engine.Simulation;
using CCChaos.Engine.World;
using CCChaos.Game;
using CCChaos.Game.Farming;
using CCChaos.Game.Persistence;
using CCChaos.Game.Resources;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Revisão de conteúdo, cópia de recuperação e reconciliação de coordenadas do save legado.
/// Nenhum teste toca saves pessoais.
/// </summary>
public sealed class SaveMigrationTests
{
    [Fact]
    public void LegacyAndPreviousRevisionsAreAcceptedButCurrentRequiresChests()
    {
        SaveMigrationGuard.ValidateRevision(null, hasChests: false);
        SaveMigrationGuard.ValidateRevision(DemoSaveData.EarlierContentRevision, hasChests: true);
        SaveMigrationGuard.ValidateRevision(DemoSaveData.TravelerOnlyContentRevision, hasChests: true);
        SaveMigrationGuard.ValidateRevision(DemoSaveData.PreviousContentRevision, hasChests: true);
        SaveMigrationGuard.ValidateRevision(DemoSaveData.CurrentContentRevision, hasChests: true);

        InvalidDataException missing = Assert.Throws<InvalidDataException>(() =>
            SaveMigrationGuard.ValidateRevision(DemoSaveData.CurrentContentRevision, hasChests: false));
        Assert.Contains("baús", missing.Message, StringComparison.Ordinal);

        InvalidDataException missingPrevious = Assert.Throws<InvalidDataException>(() =>
            SaveMigrationGuard.ValidateRevision(DemoSaveData.PreviousContentRevision, hasChests: false));
        Assert.Contains("baús", missingPrevious.Message, StringComparison.Ordinal);

        InvalidDataException missingTravelerOnly = Assert.Throws<InvalidDataException>(() =>
            SaveMigrationGuard.ValidateRevision(DemoSaveData.TravelerOnlyContentRevision, hasChests: false));
        Assert.Contains("baús", missingTravelerOnly.Message, StringComparison.Ordinal);

        InvalidDataException missingEarlier = Assert.Throws<InvalidDataException>(() =>
            SaveMigrationGuard.ValidateRevision(DemoSaveData.EarlierContentRevision, hasChests: false));
        Assert.Contains("baús", missingEarlier.Message, StringComparison.Ordinal);

        InvalidDataException unknown = Assert.Throws<InvalidDataException>(() =>
            SaveMigrationGuard.ValidateRevision("phase99-2", hasChests: true));
        Assert.Contains("desconhecida", unknown.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RecoveryCopyIsCreatedOnceWithoutOverwritingTheOriginalBackup()
    {
        string root = Path.Combine(Path.GetTempPath(), "ccchaos-migration-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        string active = Path.Combine(root, "save.json");
        File.WriteAllText(active, "legacy");
        try
        {
            SaveMigrationGuard.PrepareRecoveryCopy(active);
            string recovery = active + SaveMigrationGuard.RecoverySuffix;
            Assert.Equal("legacy", File.ReadAllText(recovery));

            File.WriteAllText(active, "migrated");
            SaveMigrationGuard.PrepareRecoveryCopy(active);
            Assert.Equal("legacy", File.ReadAllText(recovery));
            Assert.Equal("migrated", File.ReadAllText(active));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void RecoveryFailureLeavesTheLegacySlotUntouchedAndRefusesMigration()
    {
        string root = Path.Combine(Path.GetTempPath(), "ccchaos-migration-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        string active = Path.Combine(root, "save.json");
        Directory.CreateDirectory(active + SaveMigrationGuard.RecoverySuffix);
        File.WriteAllText(active, "legacy");
        try
        {
            Exception? error = Record.Exception(() => SaveMigrationGuard.PrepareRecoveryCopy(active));

            Assert.IsAssignableFrom<IOException>(error);
            Assert.Equal("legacy", File.ReadAllText(active));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void RecoveryCopyIsAQuietNoOpWhenTheLegacyFileDoesNotExist()
    {
        string path = Path.Combine(Path.GetTempPath(), "missing-" + Guid.NewGuid().ToString("N"), "save.json");

        SaveMigrationGuard.PrepareRecoveryCopy(path);

        Assert.False(File.Exists(path + SaveMigrationGuard.RecoverySuffix));
    }

    [Fact]
    public void LegacyCourtyardSaveMovesToFarmSpawnAndKeepsMapIndependentState()
    {
        (MapAssets.Definition[] maps, ResourceCatalog resources, _) = LoadWorld();
        ResourceInstanceDefinition known = resources.Instances[0];
        DemoSaveData legacy = LegacySave("courtyard", 7, 9, farming: true);
        legacy = legacy with
        {
            Npcs =
            [
                new DemoNpc.State(new EntityState("courtyard.greeter", 17 * 16, 13 * 16), 4)
                {
                    AreaId = "courtyard",
                },
                new DemoNpc.State(new EntityState("removed.npc", 2 * 16, 2 * 16), 8)
                {
                    AreaId = "room",
                },
            ],
            Areas =
            [
                new AreaSaveData
                {
                    AreaId = "courtyard",
                    PlacedObjects = [],
                    LastProcessedWorldTicks = 123,
                },
                new AreaSaveData
                {
                    AreaId = "retired.area",
                    PlacedObjects = [],
                    LastProcessedWorldTicks = 456,
                },
            ],
            Resources = new ResourceSaveData
            {
                Instances =
                [
                    new ResourceInstanceSaveData
                    {
                        AreaId = known.AreaId,
                        InstanceId = known.Id,
                        Stage = "stump",
                        RemainingHits = 3,
                    },
                    new ResourceInstanceSaveData
                    {
                        AreaId = "courtyard",
                        InstanceId = "courtyard.tree.removed",
                        Stage = "removed",
                        RemainingHits = 0,
                    },
                ],
            },
        };

        DemoSaveData migrated = legacy.MigrateLegacyContent(maps, resources);
        MapAssets.Definition farm = maps.Single(map => map.Id == "farm");

        Assert.Equal(DemoSaveData.CurrentContentRevision, migrated.ContentRevision);
        Assert.Equal("farm", migrated.AreaId);
        Assert.Equal(farm.GetSpawn("start").X, migrated.Player.X);
        Assert.Equal(farm.GetSpawn("start").Y, migrated.Player.Y);
        Assert.Contains(migrated.Npcs, state => state.Entity.Id == "farm.neighbor");
        Assert.DoesNotContain(migrated.Npcs, state => state.Entity.Id == "courtyard.greeter");
        Assert.DoesNotContain(migrated.Npcs, state => state.Entity.Id == "removed.npc");
        Assert.Contains(migrated.Npcs, state => state.Entity.Id == "farm.traveler");
        Assert.Contains(migrated.Npcs, state => state.Entity.Id == "farm.itinerant");
        Assert.Equal(["farm"], migrated.Areas!.Select(area => area.AreaId));
        Assert.Equal(123, migrated.Areas![0].LastProcessedWorldTicks);
        ResourceInstanceSaveData resource = Assert.Single(migrated.Resources!.Instances);
        Assert.Equal(known.Id, resource.InstanceId);
        Assert.Equal(known.AreaId, resource.AreaId);
        Assert.Equal(3, resource.RemainingHits);
        Assert.NotNull(migrated.Farming);
        Assert.Equal(legacy.Farming!.LastProcessedDay, migrated.Farming!.LastProcessedDay);
        Assert.Equal(legacy.WorldTime, migrated.WorldTime);
        Assert.Equal(legacy.Farming!.Inventory.Slots, migrated.Farming!.Inventory.Slots);
    }

    [Fact]
    public void LegacyRoomSaveLandsOnFarmhouseStartAndKeepsCropsCalendarAndInventory()
    {
        (MapAssets.Definition[] maps, ResourceCatalog resources, _) = LoadWorld();
        DemoSaveData legacy = LegacySave("room", 4, 21);
        DemoSaveData migrated = legacy.MigrateLegacyContent(maps, resources);
        MapAssets.Definition farmhouse = maps.Single(map => map.Id == "farmhouse");

        Assert.Equal("farmhouse", migrated.AreaId);
        Assert.Equal(farmhouse.GetSpawn("start").X, migrated.Player.X);
        Assert.Equal(farmhouse.GetSpawn("start").Y, migrated.Player.Y);
        Assert.Equal(legacy.WorldTime, migrated.WorldTime);
        Assert.Equal(legacy.Farming, migrated.Farming);
        Assert.Equal(legacy.Audio, migrated.Audio);
    }

    [Fact]
    public void LegacyFarmhouseSaveReconcilesOldPositionAndPlacedObject()
    {
        (MapAssets.Definition[] maps, ResourceCatalog resources,
            Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        DemoSaveData legacy = LegacySave("farmhouse", 15, 13) with
        {
            Areas =
            [
                new AreaSaveData
                {
                    AreaId = "farmhouse",
                    PlacedObjects =
                    [
                        new PlacedObjectState
                        {
                            Id = "placed.legacyFarmhouse",
                            DefinitionId = "tree",
                            TileX = 20,
                            TileY = 20,
                        },
                    ],
                    LastProcessedWorldTicks = 3 * TimeSpan.TicksPerHour,
                },
            ],
        };

        DemoSaveData migrated = legacy.MigrateLegacyContent(maps, resources, new Vector2(16, 16), getProp);

        Assert.Equal(DemoSaveData.CurrentContentRevision, migrated.ContentRevision);
        MapAssets.Definition farmhouse = maps.Single(map => map.Id == "farmhouse");
        Assert.Equal("farmhouse", migrated.AreaId);
        Assert.Equal(farmhouse.GetSpawn("start").X, migrated.Player.X);
        Assert.Equal(farmhouse.GetSpawn("start").Y, migrated.Player.Y);
        AreaSaveData area = Assert.Single(migrated.Areas!);
        Assert.Equal(3 * TimeSpan.TicksPerHour, area.LastProcessedWorldTicks);
        PlacedObjectState relocated = Assert.Single(area.PlacedObjects);
        Assert.Equal(1, relocated.TileX);
        Assert.Equal(3, relocated.TileY);
    }

    [Fact]
    public void PreviousRevisionAddsNewNpcAndPreservesExistingState()
    {
        (MapAssets.Definition[] maps, ResourceCatalog resources, _) = LoadWorld();
        DemoSaveData previous = LegacySave("farm", 32, 18) with
        {
            ContentRevision = DemoSaveData.TravelerOnlyContentRevision,
            Npcs =
            [
                new DemoNpc.State(new EntityState("farm.neighbor", 13 * 16, 18 * 16), 5)
                {
                    AreaId = "farm",
                },
                new DemoNpc.State(new EntityState("farm.traveler", 88 * 16, 18 * 16), 2)
                {
                    AreaId = "farm",
                },
            ],
        };

        DemoSaveData migrated = previous.MigrateContentRevision(maps);

        Assert.Equal(DemoSaveData.CurrentContentRevision, migrated.ContentRevision);
        DemoNpc.State neighbor = Assert.Single(migrated.Npcs, state => state.Entity.Id == "farm.neighbor");
        Assert.Equal(new Vector2(13 * 16, 18 * 16), new Vector2(neighbor.Entity.X, neighbor.Entity.Y));
        Assert.Equal(5, neighbor.InteractionCount);
        DemoNpc.State traveler = Assert.Single(migrated.Npcs, state => state.Entity.Id == "farm.traveler");
        Assert.Equal(2, traveler.InteractionCount);
        DemoNpc.State itinerant = Assert.Single(migrated.Npcs, state => state.Entity.Id == "farm.itinerant");
        Assert.Equal(new Vector2(48 * 16, 18 * 16), new Vector2(itinerant.Entity.X, itinerant.Entity.Y));
        Assert.Equal("farm", itinerant.AreaId);
        Assert.Equal(0, itinerant.InteractionCount);
        Assert.Same(migrated, migrated.MigrateContentRevision(maps));
    }

    [Fact]
    public void EarlierRevisionAddsTravelerAndItinerantAndPreservesExistingState()
    {
        (MapAssets.Definition[] maps, ResourceCatalog resources, _) = LoadWorld();
        DemoSaveData earlier = LegacySave("farm", 32, 18) with
        {
            ContentRevision = DemoSaveData.EarlierContentRevision,
            Npcs =
            [
                new DemoNpc.State(new EntityState("farm.neighbor", 13 * 16, 18 * 16), 5)
                {
                    AreaId = "farm",
                },
            ],
        };

        DemoSaveData migrated = earlier.MigrateContentRevision(maps);

        Assert.Equal(DemoSaveData.CurrentContentRevision, migrated.ContentRevision);
        DemoNpc.State neighbor = Assert.Single(migrated.Npcs, state => state.Entity.Id == "farm.neighbor");
        Assert.Equal(5, neighbor.InteractionCount);
        DemoNpc.State traveler = Assert.Single(migrated.Npcs, state => state.Entity.Id == "farm.traveler");
        Assert.Equal(new Vector2(88 * 16, 18 * 16), new Vector2(traveler.Entity.X, traveler.Entity.Y));
        Assert.Equal("farm", traveler.AreaId);
        DemoNpc.State itinerant = Assert.Single(migrated.Npcs, state => state.Entity.Id == "farm.itinerant");
        Assert.Equal(new Vector2(48 * 16, 18 * 16), new Vector2(itinerant.Entity.X, itinerant.Entity.Y));
        Assert.Equal("farm", itinerant.AreaId);
        Assert.Same(migrated, migrated.MigrateContentRevision(maps));
    }

    [Fact]
    public void CurrentRevisionIsNeverMigratedASecondTime()
    {
        (MapAssets.Definition[] maps, ResourceCatalog resources, _) = LoadWorld();
        DemoSaveData current = LegacySave("farm", 32, 18) with
        {
            ContentRevision = DemoSaveData.CurrentContentRevision,
        };

        DemoSaveData result = current.MigrateLegacyContent(maps, resources);

        Assert.Same(current, result);
    }

    [Fact]
    public void UnknownLegacyAreaIsRejectedWithoutFallingBackToANewGame()
    {
        (MapAssets.Definition[] maps, ResourceCatalog resources, _) = LoadWorld();
        DemoSaveData legacy = LegacySave("lost.area", 3, 3);

        InvalidDataException error = Assert.Throws<InvalidDataException>(() =>
            legacy.MigrateLegacyContent(maps, resources));

        Assert.Contains("lost.area", error.Message, StringComparison.Ordinal);
    }

    private static DemoSaveData LegacySave(string areaId, int tileX, int tileY, bool farming = false)
    {
        return new DemoSaveData
        {
            AreaId = areaId,
            Player = new EntityState("player", tileX * 16, tileY * 16),
            Npcs = [],
            Audio = new DemoAudioSettings { MusicVolume = 0.2f, EffectsVolume = 0.4f, Muted = false },
            Areas = [],
            WorldTime = new SimulationClockState(17, 456_000_000_000,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator),
            CalendarVersion = farming ? DemoSaveData.CurrentCalendarVersion : 0,
            Farming = farming
                ? FarmingState.CreateStarting(FarmingTestData.Items(), lastProcessedDay: 13).CaptureState()
                : null,
        };
    }

    private static (MapAssets.Definition[] Maps, ResourceCatalog Resources,
        Func<string, PropAssets.PropDefinition> GetProp) LoadWorld()
    {
        string root = FarmingTestData.ProductionContentRoot();
        PropAssets.Definition propDocument;
        using (FileStream stream = File.OpenRead(Path.Combine(root, "Content", "Data", "props.json")))
            propDocument = PropAssets.ReadDocument(stream);
        Dictionary<string, PropAssets.PropDefinition> props =
            PropAssets.BuildDefinitions(propDocument, textureSize: null);

        MapAssets.Definition Load(string file)
        {
            TileMap map = TiledMapReader.Load(Path.Combine(root, "Content", "Maps", file));
            return MapAssets.Definition.Read(map, $"Content/Maps/{file}", 16, new Vector2(16, 16),
                id => props[id]);
        }

        ResourceCatalog resources;
        using (FileStream stream = File.OpenRead(Path.Combine(root, "Content", "Data", "resources.json")))
            resources = ResourceCatalog.ReadDocument(stream);
        return ([Load("Farm.tmj"), Load("Farmhouse.tmj")], resources, id => props[id]);
    }
}
