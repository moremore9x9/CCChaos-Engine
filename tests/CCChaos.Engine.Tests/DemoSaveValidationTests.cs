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
    public void AcceptsObjectsOnFreeTilesOutsideAuthoredRegions()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        DemoSaveData data = CreateData(
            new PlacedObjectState { Id = "placed.free", DefinitionId = "tree", TileX = 45, TileY = 18 },
            new PlacedObjectState { Id = "placed.second", DefinitionId = "tree", TileX = 20, TileY = 40 });

        int index = data.Validate(maps, PlayerSize, getProp, Clock());

        Assert.Equal(0, index);
    }

    [Fact]
    public void RejectsObjectOnAuthorSolidTileIncludingAuthoredProps()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        DemoSaveData data = CreateData(
            new PlacedObjectState { Id = "placed.house", DefinitionId = "tree", TileX = 82, TileY = 9 });

        InvalidDataException exception = Assert.Throws<InvalidDataException>(
            () => data.Validate(maps, PlayerSize, getProp, Clock()));

        Assert.Contains("terreno sólido", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RejectsObjectInsideNpcPatrolCorridor()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        DemoSaveData data = CreateData(
            new PlacedObjectState { Id = "placed.npc", DefinitionId = "tree", TileX = 12, TileY = 18 });

        InvalidDataException exception = Assert.Throws<InvalidDataException>(
            () => data.Validate(maps, PlayerSize, getProp, Clock()));

        Assert.Contains("NPC", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RejectsObjectOverlappingPortalOrSpawn()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        DemoSaveData portal = CreateData(
            new PlacedObjectState { Id = "placed.portal", DefinitionId = "tree", TileX = 82, TileY = 12 });
        DemoSaveData spawn = CreateData(
            new PlacedObjectState { Id = "placed.spawn", DefinitionId = "tree", TileX = 78, TileY = 18 });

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
            new PlacedObjectState { Id = "placed.player", DefinitionId = "tree", TileX = 45, TileY = 18 },
            playerTile: new Point(45, 18));

        InvalidDataException exception = Assert.Throws<InvalidDataException>(
            () => data.Validate(maps, PlayerSize, getProp, Clock()));

        Assert.Contains("jogador", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AcceptsFullRosterForTheActiveArea()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        DemoSaveData data = CreateDataWithNpcs(
        [
            new DemoNpc.State(new EntityState("farm.neighbor", 12 * 16, 18 * 16), 2),
            new DemoNpc.State(new EntityState("farm.traveler", 88 * 16, 18 * 16), 1) { AreaId = "farm" },
            new DemoNpc.State(new EntityState("farm.itinerant", 48 * 16, 18 * 16), 1) { AreaId = "farm" },
        ]);

        int index = data.Validate(maps, PlayerSize, getProp, Clock());

        Assert.Equal(0, index);
    }

    [Fact]
    public void MigratesPreviousRevisionMissingNewNpcBeforeValidation()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        DemoSaveData previous = CreateDataWithNpcs(
        [
            new DemoNpc.State(new EntityState("farm.neighbor", 12 * 16, 18 * 16), 3),
            new DemoNpc.State(new EntityState("farm.traveler", 88 * 16, 18 * 16), 2) { AreaId = "farm" },
        ]) with { ContentRevision = DemoSaveData.TravelerOnlyContentRevision };

        InvalidDataException missing = Assert.Throws<InvalidDataException>(
            () => previous.Validate(maps, PlayerSize, getProp, Clock()));
        Assert.Contains("farm.itinerant", missing.Message, StringComparison.Ordinal);

        DemoSaveData migrated = previous.MigrateContentRevision(maps);

        Assert.Equal(DemoSaveData.CurrentContentRevision, migrated.ContentRevision);
        DemoNpc.State neighbor = Assert.Single(migrated.Npcs, state => state.Entity.Id == "farm.neighbor");
        Assert.Equal(3, neighbor.InteractionCount);
        DemoNpc.State traveler = Assert.Single(migrated.Npcs, state => state.Entity.Id == "farm.traveler");
        Assert.Equal(2, traveler.InteractionCount);
        DemoNpc.State itinerant = Assert.Single(migrated.Npcs, state => state.Entity.Id == "farm.itinerant");
        Assert.Equal(new Vector2(48 * 16, 18 * 16), new Vector2(itinerant.Entity.X, itinerant.Entity.Y));
        Assert.Equal("farm", itinerant.AreaId);
        Assert.Equal(0, itinerant.InteractionCount);
        Assert.Equal(0, migrated.Validate(maps, PlayerSize, getProp, Clock()));
    }

    [Fact]
    public void MigratesEarlierRevisionAddingTravelerAndItinerantBeforeValidation()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        DemoSaveData earlier = CreateDataWithNpcs(
        [
            new DemoNpc.State(new EntityState("farm.neighbor", 12 * 16, 18 * 16), 4),
        ]) with { ContentRevision = DemoSaveData.EarlierContentRevision };

        DemoSaveData migrated = earlier.MigrateContentRevision(maps);

        Assert.Equal(DemoSaveData.CurrentContentRevision, migrated.ContentRevision);
        DemoNpc.State neighbor = Assert.Single(migrated.Npcs, state => state.Entity.Id == "farm.neighbor");
        Assert.Equal(4, neighbor.InteractionCount);
        DemoNpc.State traveler = Assert.Single(migrated.Npcs, state => state.Entity.Id == "farm.traveler");
        Assert.Equal(new Vector2(88 * 16, 18 * 16), new Vector2(traveler.Entity.X, traveler.Entity.Y));
        Assert.Equal("farm", traveler.AreaId);
        DemoNpc.State itinerant = Assert.Single(migrated.Npcs, state => state.Entity.Id == "farm.itinerant");
        Assert.Equal(new Vector2(48 * 16, 18 * 16), new Vector2(itinerant.Entity.X, itinerant.Entity.Y));
        Assert.Equal("farm", itinerant.AreaId);
        Assert.Equal(0, migrated.Validate(maps, PlayerSize, getProp, Clock()));
    }

    [Fact]
    public void PreviousRevisionDoesNotSynthesizeMissingExistingNpc()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        DemoSaveData previous = CreateDataWithNpcs(
        [
            new DemoNpc.State(new EntityState("farm.traveler", 88 * 16, 18 * 16), 0),
        ]) with { ContentRevision = DemoSaveData.TravelerOnlyContentRevision };

        DemoSaveData migrated = previous.MigrateContentRevision(maps);

        Assert.Contains(migrated.Npcs, state => state.Entity.Id == "farm.traveler");
        Assert.Contains(migrated.Npcs, state => state.Entity.Id == "farm.itinerant");
        Assert.DoesNotContain(migrated.Npcs, state => state.Entity.Id == "farm.neighbor");
        InvalidDataException missing = Assert.Throws<InvalidDataException>(
            () => migrated.Validate(maps, PlayerSize, getProp, Clock()));
        Assert.Contains("farm.neighbor", missing.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RejectsNpcStateForUnknownArea()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        DemoSaveData data = CreateDataWithNpcs(
        [
            new DemoNpc.State(new EntityState("farm.neighbor", 12 * 16, 18 * 16), 0)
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
    public void AcceptsSaveInsideFarmhouseAtItsSpawn()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        var data = new DemoSaveData
        {
            AreaId = "farmhouse",
            Player = new EntityState("player", 3 * 16, 8 * 16),
            Npcs = [],
            Audio = new DemoAudioSettings { MusicVolume = 0.1f, EffectsVolume = 0.35f, Muted = false },
            Areas = [],
            WorldTime = new SimulationClockState(0, 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator),
        };

        int index = data.Validate(maps, PlayerSize, getProp, Clock());

        Assert.Equal(1, index);
    }

    [Fact]
    public void PreviousRevisionReconcilesCompactFarmhouseActorsAndObjects()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        var data = new DemoSaveData
        {
            AreaId = "farmhouse",
            ContentRevision = DemoSaveData.PreviousContentRevision,
            Player = new EntityState("player", 15 * 16, 13 * 16),
            Npcs =
            [
                new DemoNpc.State(new EntityState("farm.neighbor", 15 * 16, 14 * 16), 4)
                {
                    AreaId = "farmhouse",
                },
                new DemoNpc.State(new EntityState("farm.traveler", 13 * 16, 14 * 16), 2)
                {
                    AreaId = "farmhouse",
                },
                new DemoNpc.State(new EntityState("farm.itinerant", 48 * 16, 18 * 16), 1)
                {
                    AreaId = "farm",
                },
            ],
            Audio = new DemoAudioSettings { MusicVolume = 0.1f, EffectsVolume = 0.35f, Muted = false },
            Areas =
            [
                new AreaSaveData
                {
                    AreaId = "farmhouse",
                    PlacedObjects =
                    [
                        new PlacedObjectState
                        {
                            Id = "placed.old",
                            DefinitionId = "tree",
                            TileX = 20,
                            TileY = 20,
                        },
                        new PlacedObjectState
                        {
                            Id = "placed.keep",
                            DefinitionId = "tree",
                            TileX = 8,
                            TileY = 5,
                        },
                    ],
                    LastProcessedWorldTicks = 2 * TimeSpan.TicksPerHour,
                },
            ],
            WorldTime = new SimulationClockState(2 * TimeSpan.TicksPerHour, 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator),
        };

        DemoSaveData migrated = data.MigrateContentRevision(maps, PlayerSize, getProp);

        Assert.Equal(DemoSaveData.CurrentContentRevision, migrated.ContentRevision);
        Assert.Equal(new Vector2(3 * 16, 8 * 16), new Vector2(migrated.Player.X, migrated.Player.Y));
        DemoNpc.State neighbor = Assert.Single(migrated.Npcs, state => state.Entity.Id == "farm.neighbor");
        Assert.Equal(new Vector2(3 * 16, 8 * 16), new Vector2(neighbor.Entity.X, neighbor.Entity.Y));
        Assert.Equal("farmhouse", neighbor.AreaId);
        Assert.Equal(4, neighbor.InteractionCount);
        DemoNpc.State traveler = Assert.Single(migrated.Npcs, state => state.Entity.Id == "farm.traveler");
        Assert.Equal(new Vector2(3 * 16, 8 * 16), new Vector2(traveler.Entity.X, traveler.Entity.Y));
        Assert.Equal("farmhouse", traveler.AreaId);
        Assert.Equal(2, traveler.InteractionCount);
        DemoNpc.State itinerant = Assert.Single(migrated.Npcs, state => state.Entity.Id == "farm.itinerant");
        Assert.Equal(new Vector2(48 * 16, 18 * 16), new Vector2(itinerant.Entity.X, itinerant.Entity.Y));
        Assert.Equal("farm", itinerant.AreaId);
        AreaSaveData area = Assert.Single(migrated.Areas!);
        Assert.Equal(2 * TimeSpan.TicksPerHour, area.LastProcessedWorldTicks);
        PlacedObjectState kept = Assert.Single(area.PlacedObjects, obj => obj.Id == "placed.keep");
        Assert.Equal(8, kept.TileX);
        Assert.Equal(5, kept.TileY);
        PlacedObjectState moved = Assert.Single(area.PlacedObjects, obj => obj.Id == "placed.old");
        Assert.Equal(1, moved.TileX);
        Assert.Equal(3, moved.TileY);
        Assert.Equal(1, migrated.Validate(maps, PlayerSize, getProp, Clock()));
    }

    [Fact]
    public void PreviousRevisionDoesNotSynthesizeNpcStates()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        var previous = new DemoSaveData
        {
            AreaId = "farmhouse",
            ContentRevision = DemoSaveData.PreviousContentRevision,
            Player = new EntityState("player", 3 * 16, 8 * 16),
            Npcs = [],
            Audio = new DemoAudioSettings { MusicVolume = 0.1f, EffectsVolume = 0.35f, Muted = false },
            Areas = [],
            WorldTime = new SimulationClockState(0, 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator),
        };

        DemoSaveData migrated = previous.MigrateContentRevision(maps, PlayerSize, getProp);

        Assert.Equal(DemoSaveData.CurrentContentRevision, migrated.ContentRevision);
        Assert.Empty(migrated.Npcs);
        Assert.Equal(1, migrated.Validate(maps, PlayerSize, getProp, Clock()));
    }

    [Fact]
    public void PreviousRevisionWithoutFreeSpaceFailsWhenRelocatingObject()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        MapAssets.Definition farmhouse = maps.Single(map => map.Id == "farmhouse");
        var player = new Vector2(3 * 16, 8 * 16);
        var playerRect = new Rectangle((int)player.X, (int)player.Y, 16, 16);
        var objects = new List<PlacedObjectState>();
        for (int tileY = 0; tileY < farmhouse.Map.Height; tileY++)
        {
            for (int tileX = 0; tileX < farmhouse.Map.Width; tileX++)
            {
                if (farmhouse.Map.IsSolid(tileX, tileY)) continue;
                var position = new Vector2(tileX * 16, tileY * 16);
                if (farmhouse.Transitions.Any(transition => transition.Region.Intersects(position, PlayerSize)))
                    continue;
                if (farmhouse.Spawns.Values.Any(spawn => new Rectangle((int)spawn.X, (int)spawn.Y, 16, 16)
                    .Intersects(new Rectangle(tileX * 16, tileY * 16, 16, 16))))
                    continue;
                if (playerRect.Intersects(new Rectangle(tileX * 16, tileY * 16, 16, 16))) continue;
                objects.Add(new PlacedObjectState
                {
                    Id = $"placed.fill.{tileX}.{tileY}",
                    DefinitionId = "tree",
                    TileX = tileX,
                    TileY = tileY,
                });
            }
        }
        objects.Add(new PlacedObjectState
        {
            Id = "placed.overflow",
            DefinitionId = "tree",
            TileX = 20,
            TileY = 20,
        });
        var data = new DemoSaveData
        {
            AreaId = "farmhouse",
            ContentRevision = DemoSaveData.PreviousContentRevision,
            Player = new EntityState("player", player.X, player.Y),
            Npcs = [],
            Audio = new DemoAudioSettings { MusicVolume = 0.1f, EffectsVolume = 0.35f, Muted = false },
            Areas =
            [
                new AreaSaveData
                {
                    AreaId = "farmhouse",
                    PlacedObjects = objects.ToArray(),
                    LastProcessedWorldTicks = 0,
                },
            ],
            WorldTime = new SimulationClockState(0, 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator),
        };

        InvalidDataException error = Assert.Throws<InvalidDataException>(
            () => data.MigrateContentRevision(maps, PlayerSize, getProp));

        Assert.Contains("Não há espaço livre", error.Message, StringComparison.Ordinal);
        Assert.Contains("placed.overflow", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void CurrentRevisionRejectsOldFarmhouseCoordinatesWithoutMigration()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        var current = new DemoSaveData
        {
            AreaId = "farmhouse",
            ContentRevision = DemoSaveData.CurrentContentRevision,
            Player = new EntityState("player", 15 * 16, 13 * 16),
            Npcs = [],
            Audio = new DemoAudioSettings { MusicVolume = 0.1f, EffectsVolume = 0.35f, Muted = false },
            Areas = [],
            WorldTime = new SimulationClockState(0, 0,
                DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator),
        };

        Assert.Same(current, current.MigrateContentRevision(maps, PlayerSize, getProp));
        InvalidDataException error = Assert.Throws<InvalidDataException>(
            () => current.Validate(maps, PlayerSize, getProp, Clock()));
        Assert.Contains("jogador", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RejectsFarmPlayerOnTreeTrunkOrPortal()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        DemoSaveData trunk = CreateFarmData(new Point(3, 25));
        DemoSaveData portal = CreateFarmData(new Point(82, 12));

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

    [Fact]
    public void AcceptsValidDroppedItemsAndRejectsInvalidAreaOrBounds()
    {
        (MapAssets.Definition[] maps, Func<string, PropAssets.PropDefinition> getProp) = LoadWorld();
        DemoSaveData baseline = CreateData(
            new PlacedObjectState { Id = "placed.free", DefinitionId = "tree", TileX = 45, TileY = 18 });
        DroppedItemSaveData dropped = new()
        {
            Id = "dropped.1",
            AreaId = "farm",
            ItemId = FarmingItemIds.Wood,
            Quantity = 3,
            Quality = CropQuality.Normal,
            X = 100,
            Y = 100,
        };
        DemoSaveData valid = baseline with
        {
            DroppedItems = new DroppedItemsSaveData { Items = [dropped] },
        };
        DemoSaveData unknownArea = baseline with
        {
            DroppedItems = new DroppedItemsSaveData { Items = [dropped with { AreaId = "missing" }] },
        };
        DemoSaveData outOfBounds = baseline with
        {
            DroppedItems = new DroppedItemsSaveData
            {
                Items = [dropped with { X = maps[0].Map.PixelSize.X }],
            },
        };

        Assert.Equal(0, valid.Validate(maps, PlayerSize, getProp, Clock()));
        Assert.Throws<InvalidDataException>(() => unknownArea.Validate(maps, PlayerSize, getProp, Clock()));
        Assert.Throws<InvalidDataException>(() => outOfBounds.Validate(maps, PlayerSize, getProp, Clock()));
    }

    private static DemoSaveData CreateFarmData(Point playerTile, PlacedObjectState? placed = null) => new()
    {
        AreaId = "farm",
        Player = new EntityState("player", playerTile.X * 16, playerTile.Y * 16),
        Npcs =
        [
            new DemoNpc.State(new EntityState("farm.neighbor", 12 * 16, 18 * 16), 0),
            new DemoNpc.State(new EntityState("farm.traveler", 88 * 16, 18 * 16), 0),
            new DemoNpc.State(new EntityState("farm.itinerant", 48 * 16, 18 * 16), 0),
        ],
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
                AreaId = "farmhouse",
                PlacedObjects = [],
                LastProcessedWorldTicks = 2 * TimeSpan.TicksPerHour,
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
        Point player = playerTile ?? new Point(32, 18);
        PlacedObjectState[] objects = second is null ? [first] : [first, second];
        return new DemoSaveData
        {
            AreaId = "farm",
            Player = new EntityState("player", player.X * 16, player.Y * 16),
            Npcs =
            [
                new DemoNpc.State(new EntityState("farm.neighbor", 12 * 16, 18 * 16), 0),
                new DemoNpc.State(new EntityState("farm.traveler", 88 * 16, 18 * 16), 0),
                new DemoNpc.State(new EntityState("farm.itinerant", 48 * 16, 18 * 16), 0),
            ],
            Audio = new DemoAudioSettings { MusicVolume = 0.1f, EffectsVolume = 0.35f, Muted = false },
            Areas =
            [
                new AreaSaveData
                {
                    AreaId = "farm",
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
        AreaId = "farm",
        Player = new EntityState("player", 32 * 16, 18 * 16),
        Npcs = npcs,
        Audio = new DemoAudioSettings { MusicVolume = 0.1f, EffectsVolume = 0.35f, Muted = false },
        Areas = [],
        WorldTime = new SimulationClockState(0, 0,
            DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator),
    };

    private static (MapAssets.Definition[] Maps, Func<string, PropAssets.PropDefinition> GetProp) LoadWorld()
    {
        string root = FarmingTestData.ContentRoot();
        string productionRoot = FarmingTestData.ProductionContentRoot();
        PropAssets.Definition propsDefinition;
        using (FileStream stream = File.OpenRead(Path.Combine(productionRoot, "Content", "Data", "props.json")))
            propsDefinition = PropAssets.ReadDocument(stream);
        Dictionary<string, PropAssets.PropDefinition> props =
            PropAssets.BuildDefinitions(propsDefinition, textureSize: null);

        TileMap farmMap = TiledMapReader.Load(Path.Combine(root, "Content", "Maps", "Farm.tmj"));
        TileMap farmhouseMap = TiledMapReader.Load(Path.Combine(productionRoot, "Content", "Maps", "Farmhouse.tmj"));
        MapAssets.Definition farm = MapAssets.Definition.Read(farmMap,
            "Content/Maps/Farm.tmj", 16, PlayerSize, id => props[id]);
        MapAssets.Definition farmhouse = MapAssets.Definition.Read(farmhouseMap,
            "Content/Maps/Farmhouse.tmj", 16, PlayerSize, id => props[id]);
        return ([farm, farmhouse], id => props[id]);
    }

    private static FarmlandCatalog LoadFarmland()
    {
        string path = Path.Combine(FarmingTestData.ContentRoot(), "Content", "Data", "farmland.json");
        using FileStream stream = File.OpenRead(path);
        return FarmlandCatalog.ReadDocument(stream);
    }

    private static ResourceCatalog LoadResources()
    {
        string path = Path.Combine(FarmingTestData.ContentRoot(), "Content", "Data", "resources.json");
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
