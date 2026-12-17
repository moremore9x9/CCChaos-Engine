using System.Text;
using System.Text.Json;
using CCChaos.Engine.Collision;
using CCChaos.Engine.Maps;
using CCChaos.Game;
using CCChaos.Game.Farming;
using CCChaos.Game.Resources;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Caracteriza o Lote 18A: catálogo Game-owned de recursos, footprint próprio,
/// reidratação da colisão inicial e estado puro intacto/toco/removido.
/// </summary>
public sealed class ResourceTests
{
    private static readonly Vector2 PlayerSize = new(16, 16);

    [Fact]
    public void CatalogMatchesTheAuthoredFarmResources()
    {
        ResourceCatalog catalog = LoadResources();

        Assert.Equal(ResourceCatalog.CurrentVersion, catalog.Version);
        Assert.Collection(catalog.Types,
            tree =>
            {
                Assert.Equal("tree", tree.Id);
                Assert.Equal(10, tree.IntactHits);
                Assert.Equal(5, tree.StumpHits);
                Assert.Equal(FarmingItemIds.Axe, tree.ToolItemId);
                Assert.True(tree.HasStump);
            },
            rock =>
            {
                Assert.Equal("rock", rock.Id);
                Assert.Equal(1, rock.IntactHits);
                Assert.Equal(0, rock.StumpHits);
                Assert.Equal(FarmingItemIds.Pickaxe, rock.ToolItemId);
                Assert.False(rock.HasStump);
            });

        Assert.Equal(82, catalog.Instances.Count);
        Assert.Equal(52, catalog.Instances.Count(instance => instance.TypeId == "tree"));
        Assert.Equal(30, catalog.Instances.Count(instance => instance.TypeId == "rock"));
        Assert.Equal(82, catalog.Instances.Sum(instance => instance.BlockingCells.Length));
        Assert.All(catalog.Instances, instance =>
        {
            Assert.Equal("farm", instance.AreaId);
            Assert.Single(instance.BlockingCells);
            Assert.Equal(instance.TypeId == "tree" ? 1 : 0, instance.Visual.StumpRows);
            Assert.All(instance.BlockingCells,
                cell => Assert.True(instance.Visual.Contains(cell.X, cell.Y)));
        });
        Assert.Equal(catalog.Instances.Count, catalog.Instances.Select(instance => instance.Id).Distinct().Count());
        Assert.Equal(catalog.Instances.Count,
            catalog.Instances.Select(instance => instance.Visual.LayerId).Distinct().Count());
        Assert.Contains(catalog.Instances, instance => instance.Id == "farm.tree.west_b");
        Assert.Contains(catalog.Instances, instance => instance.Id == "farm.rock.west");

        IReadOnlyList<ResourceContentError> errors = ResourceValidator.Validate(catalog,
            new[] { LoadFarmDefinition() }, LoadFarmland(), PlayerSize, FarmingTestData.Items());
        Assert.Empty(errors);
    }

    [Fact]
    public void InitialHydrationRestoresAuthoredCollisionWithoutDuplicatingContributions()
    {
        TileMap map = LoadFarm();
        ResourceCatalog catalog = LoadResources();
        ResourceSession session = ResourceSession.CreateStarting(catalog);
        var grid = new DynamicObstacleGrid(map);
        var hydrator = new ResourceCollisionHydrator(grid);

        hydrator.Apply(session, "farm");
        hydrator.Apply(session, "farm");

        Assert.Equal(82, hydrator.BlockedCells.Count);
        Assert.True(grid.IsSolid(3, 25), "O tronco autorado deve bloquear após a reidratação.");
        Assert.True(grid.IsSolid(4, 27));
        Assert.False(grid.IsSolid(2, 22), "A copa da árvore não faz parte do footprint.");
        Assert.False(map.IsSolid(3, 25), "A célula convertida não deve continuar estática no mapa.");
        Assert.True(map.IsSolid(82, 9), "A casa permanece estática.");

        // 15 acertos removem a árvore oeste B. Se a hidratação tivesse somado o
        // blocker duas vezes, uma única remoção não liberaria a célula.
        for (int hit = 0; hit < 15; hit++) session.ApplyHit("farm.tree.west_b", FarmingItemIds.Axe);
        hydrator.Apply(session, "farm");

        Assert.False(grid.IsSolid(3, 25));
        Assert.True(grid.IsSolid(82, 9), "A remoção do recurso não pode liberar colisão estática.");
        Assert.True(grid.IsSolid(83, 44), "Água permanece sólida.");
    }

    [Fact]
    public void TryGetAtFindsOnlyLiveBlockingCells()
    {
        ResourceSession session = ResourceSession.CreateStarting(LoadResources());

        Assert.True(session.TryGetAt("farm", 3, 25, out ResourceState? tree));
        Assert.Equal("farm.tree.west_b", tree!.Instance.Id);
        Assert.False(session.TryGetAt("farm", 2, 22, out _), "A copa não é alvo de ferramenta.");
        Assert.True(session.TryGetAt("farm", 3, 25, out _));

        for (int hit = 0; hit < 15; hit++)
            Assert.NotEqual(ResourceHitResult.Unchanged,
                session.ApplyHit("farm.tree.west_b", FarmingItemIds.Axe).Result);

        Assert.False(session.TryGetAt("farm", 3, 25, out _), "Recurso removido não é mais alvo.");
    }

    [Fact]
    public void TreeAdvancesThroughStumpAndStopsBlockingOnlyWhenRemoved()
    {
        TileMap map = LoadFarm();
        ResourceSession session = ResourceSession.CreateStarting(LoadResources());
        var grid = new DynamicObstacleGrid(map);
        var hydrator = new ResourceCollisionHydrator(grid);
        hydrator.Apply(session, "farm");
        ResourceState tree = session.Get("farm.tree.west_b");

        Assert.Equal(ResourceStage.Intact, tree.Stage);
        Assert.Equal(10, tree.RemainingHits);
        Assert.Equal(0, session.Version);

        Assert.Equal(ResourceHitResult.WrongTool,
            session.ApplyHit("farm.tree.west_b", FarmingItemIds.Pickaxe).Result);
        Assert.Equal(0, session.Version);

        for (int hit = 1; hit <= 9; hit++)
            Assert.Equal(ResourceHitResult.Damaged,
                session.ApplyHit("farm.tree.west_b", FarmingItemIds.Axe).Result);
        Assert.Equal(ResourceStage.Intact, tree.Stage);
        Assert.Equal(1, tree.RemainingHits);
        Assert.Equal(9, session.Version);

        Assert.Equal(ResourceHitResult.BecameStump,
            session.ApplyHit("farm.tree.west_b", FarmingItemIds.Axe).Result);
        Assert.Equal(ResourceStage.Stump, tree.Stage);
        Assert.Equal(5, tree.RemainingHits);
        Assert.Equal(10, session.Version);

        hydrator.Apply(session, "farm");
        Assert.True(grid.IsSolid(3, 25), "O toco continua bloqueando até ser removido.");

        for (int hit = 1; hit <= 4; hit++)
            Assert.Equal(ResourceHitResult.Damaged,
                session.ApplyHit("farm.tree.west_b", FarmingItemIds.Axe).Result);
        Assert.Equal(ResourceStage.Stump, tree.Stage);
        Assert.Equal(1, tree.RemainingHits);

        Assert.Equal(ResourceHitResult.Removed,
            session.ApplyHit("farm.tree.west_b", FarmingItemIds.Axe).Result);
        Assert.Equal(ResourceStage.Removed, tree.Stage);
        Assert.Equal(0, tree.RemainingHits);
        Assert.Equal(15, session.Version);

        hydrator.Apply(session, "farm");
        Assert.False(grid.IsSolid(3, 25));
        Assert.True(map.IsSolid(82, 9));

        Assert.Equal(ResourceHitResult.Unchanged,
            session.ApplyHit("farm.tree.west_b", FarmingItemIds.Axe).Result);
        Assert.Equal(15, session.Version);
        Assert.False(grid.IsSolid(3, 25));
    }

    [Fact]
    public void RockRemovesInOneHitWithoutStumpAndPreservesStaticTerrain()
    {
        TileMap map = LoadFarm();
        ResourceSession session = ResourceSession.CreateStarting(LoadResources());
        var grid = new DynamicObstacleGrid(map);
        var hydrator = new ResourceCollisionHydrator(grid);
        hydrator.Apply(session, "farm");
        ResourceState rock = session.Get("farm.rock.west");

        Assert.True(grid.IsSolid(4, 27));
        Assert.False(grid.IsSolid(4, 26));

        Assert.Equal(ResourceHitResult.WrongTool,
            session.ApplyHit("farm.rock.west", FarmingItemIds.Axe).Result);
        Assert.Equal(ResourceStage.Intact, rock.Stage);
        Assert.Equal(ResourceHitResult.Removed,
            session.ApplyHit("farm.rock.west", FarmingItemIds.Pickaxe).Result);
        Assert.Equal(ResourceStage.Removed, rock.Stage);
        Assert.Equal(0, rock.RemainingHits);
        hydrator.Apply(session, "farm");

        Assert.False(grid.IsSolid(4, 27));
        Assert.False(grid.IsSolid(4, 26));
        Assert.True(grid.IsSolid(82, 9), "Casa estática preservada.");
        Assert.True(grid.IsSolid(83, 44), "Água estática preservada.");
        Assert.Equal(ResourceHitResult.Unchanged,
            session.ApplyHit("farm.rock.west", FarmingItemIds.Pickaxe).Result);
    }

    [Fact]
    public void CompletedTransitionsReturnTheAuthoredRewardOnlyOnce()
    {
        ResourceSession session = ResourceSession.CreateStarting(LoadResources());

        for (int hit = 1; hit <= 9; hit++)
        {
            ResourceHitOutcome damaged = session.ApplyHit("farm.tree.west_b", FarmingItemIds.Axe);
            Assert.Equal(ResourceHitResult.Damaged, damaged.Result);
            Assert.Null(damaged.Reward);
        }

        ResourceHitOutcome fell = session.ApplyHit("farm.tree.west_b", FarmingItemIds.Axe);
        Assert.Equal(ResourceHitResult.BecameStump, fell.Result);
        Assert.Equal(new ResourceRewardDefinition(FarmingItemIds.Wood, 12), fell.Reward);

        for (int hit = 1; hit <= 4; hit++)
        {
            ResourceHitOutcome damaged = session.ApplyHit("farm.tree.west_b", FarmingItemIds.Axe);
            Assert.Equal(ResourceHitResult.Damaged, damaged.Result);
            Assert.Null(damaged.Reward);
        }

        ResourceHitOutcome stumpRemoved = session.ApplyHit("farm.tree.west_b", FarmingItemIds.Axe);
        Assert.Equal(ResourceHitResult.Removed, stumpRemoved.Result);
        Assert.Equal(new ResourceRewardDefinition(FarmingItemIds.Wood, 5), stumpRemoved.Reward);
        Assert.Null(session.ApplyHit("farm.tree.west_b", FarmingItemIds.Axe).Reward);

        ResourceHitOutcome wrongTool = session.ApplyHit("farm.rock.west", FarmingItemIds.Axe);
        Assert.Equal(ResourceHitResult.WrongTool, wrongTool.Result);
        Assert.Null(wrongTool.Reward);

        ResourceHitOutcome stone = session.ApplyHit("farm.rock.west", FarmingItemIds.Pickaxe);
        Assert.Equal(ResourceHitResult.Removed, stone.Result);
        Assert.Equal(new ResourceRewardDefinition(FarmingItemIds.Stone, 1), stone.Reward);
        Assert.Null(session.ApplyHit("farm.rock.west", FarmingItemIds.Pickaxe).Reward);
    }

    [Fact]
    public void FinalTreeHitIsRefusedAtomicallyWhenTheRewardDoesNotFit()
    {
        ItemCatalog items = FarmingTestData.Items();
        ResourceSession session = ResourceSession.CreateStarting(LoadResources());
        for (int hit = 1; hit <= 9; hit++)
            Assert.Equal(ResourceHitResult.Damaged,
                session.ApplyHit("farm.tree.west_b", FarmingItemIds.Axe).Result);

        Inventory full = InventoryWith(Enumerable.Range(0, Inventory.SlotCount)
            .Select(_ => Stack(FarmingItemIds.Wood, 99)).ToArray());
        Assert.False(full.CanAdd(FarmingItemIds.Wood, 12, items));
        ResourceState tree = session.Get("farm.tree.west_b");

        ResourceHitOutcome blocked = session.ApplyHit("farm.tree.west_b", FarmingItemIds.Axe,
            reward => full.CanAdd(reward.ItemId, reward.Quantity, items));

        Assert.Equal(ResourceHitResult.InventoryFull, blocked.Result);
        Assert.Null(blocked.Reward);
        Assert.Equal(ResourceStage.Intact, tree.Stage);
        Assert.Equal(1, tree.RemainingHits);
        Assert.Equal(9, session.Version);
        Assert.Equal(Inventory.SlotCount * 99, full.Count(FarmingItemIds.Wood));

        Assert.True(full.Remove(FarmingItemIds.Wood, 99, items));
        ResourceHitOutcome accepted = session.ApplyHit("farm.tree.west_b", FarmingItemIds.Axe,
            reward => full.CanAdd(reward.ItemId, reward.Quantity, items));

        Assert.Equal(ResourceHitResult.BecameStump, accepted.Result);
        Assert.Equal(12, accepted.Reward!.Quantity);
        Assert.Equal(12, full.Add(accepted.Reward.ItemId, accepted.Reward.Quantity, items));
        Assert.Equal((Inventory.SlotCount - 1) * 99 + 12, full.Count(FarmingItemIds.Wood));
    }

    [Fact]
    public void TwelveOccupiedSlotsAreNotFullWhenACompatibleStackHasRoom()
    {
        ItemCatalog items = FarmingTestData.Items();
        Inventory nearlyFull = InventoryWith(Enumerable.Range(0, Inventory.SlotCount - 1)
            .Select(_ => Stack(FarmingItemIds.Wood, 99))
            .Append(Stack(FarmingItemIds.Wood, 87)).ToArray());

        Assert.Equal(Inventory.SlotCount, nearlyFull.Slots.Count(slot => !slot.IsEmpty));
        Assert.True(nearlyFull.CanAdd(FarmingItemIds.Wood, 12, items));
        Assert.False(nearlyFull.CanAdd(FarmingItemIds.Wood, 13, items));

        Inventory overOneStack = InventoryWith(Enumerable.Range(0, Inventory.SlotCount - 2)
            .Select(_ => Stack(FarmingItemIds.Wood, 99))
            .Append(Stack(FarmingItemIds.Wood, 95))
            .Append(Stack(null, 0)).ToArray());
        Assert.True(overOneStack.CanAdd(FarmingItemIds.Wood, 12, items));
        Assert.Equal(12, overOneStack.Add(FarmingItemIds.Wood, 12, items));
        Assert.Equal(99, overOneStack.Slots[Inventory.SlotCount - 2].Quantity);
        Assert.Equal(8, overOneStack.Slots[Inventory.SlotCount - 1].Quantity);
    }

    [Fact]
    public void HydratorReleasesPreviousAreaBeforeBlockingTheNewOne()
    {
        var grid = new DynamicObstacleGrid(LoadFarm());
        var hydrator = new ResourceCollisionHydrator(grid);
        ResourceSession session = ResourceSession.CreateStarting(LoadResources());

        hydrator.Apply(session, "farm");
        Assert.Equal(82, hydrator.BlockedCells.Count);

        hydrator.Apply(session, "farmhouse");
        Assert.Empty(hydrator.BlockedCells);
        Assert.False(grid.IsSolid(3, 25));
        Assert.False(grid.IsSolid(4, 27));
        Assert.True(grid.IsSolid(82, 9));
    }

    [Fact]
    public void CatalogRejectsInvalidAuthoring()
    {
        Assert.Throws<JsonException>(() => ReadCatalog(
            [Instance("Farm.tree.a", "tree", "FarmTreeWestA", 1, 12, 3, 4, (2, 15))]));
        Assert.Throws<JsonException>(() => ReadCatalog(
            [Instance("farm.tree.a", "bush", "FarmTreeWestA", 1, 12, 3, 4, (2, 15))]));
        Assert.Throws<JsonException>(() => ReadCatalog(
            [Instance("farm.tree.a", "tree", "FarmTreeWestA", 1, 12, 3, 4, (9, 19))]));
        Assert.Throws<JsonException>(() => ReadCatalog(
            [
                Instance("farm.tree.a", "tree", "FarmTreeWestA", 1, 12, 3, 4, (2, 15)),
                Instance("farm.tree.a", "tree", "FarmTreeWestB", 2, 22, 3, 4, (3, 25)),
            ]));
        Assert.Throws<JsonException>(() => ReadCatalog(
            [
                Instance("farm.tree.a", "tree", "FarmTreeWestA", 1, 12, 3, 4, (2, 15)),
                Instance("farm.tree.b", "tree", "FarmTreeWestA", 2, 22, 3, 4, (3, 25)),
            ]));
        Assert.Throws<JsonException>(() => ReadCatalog(
            [Instance("farm.tree.a", "tree", "FarmTreeWestA", 1, 12, 3, 4)],
            version: ResourceCatalog.CurrentVersion + 1));
        Assert.Throws<JsonException>(() => ReadCatalog(
            [Instance("farm.tree.a", "tree", "FarmTreeWestA", 1, 12, 3, 4)],
            types: new object[] { Type("tree", intactHits: 0, stumpHits: 5) }));
        Assert.Throws<JsonException>(() => ReadCatalog(
            [Instance("farm.tree.a", "tree", "FarmTreeWestA", 1, 12, 3, 4)],
            types: new object[] { Type("tree", intactHits: 10, stumpHits: 5, toolItemId: "Axe") }));
        Assert.Throws<JsonException>(() => ReadCatalog(
            [InstanceWithStumpRows("farm.tree.a", "tree", "FarmTreeWestA", 1, 12, 3, 4, 0, (2, 15))]));
        Assert.Throws<JsonException>(() => ReadCatalog(
            [InstanceWithStumpRows("farm.tree.a", "tree", "FarmTreeWestA", 1, 12, 3, 4, 1, (2, 12))]));
        Assert.Throws<JsonException>(() => ReadCatalog(
            [InstanceWithStumpRows("farm.rock.a", "rock", "Rock_West", 4, 26, 2, 2, 1, (4, 27))],
            types: new object[] { Type("rock", intactHits: 1, stumpHits: 0, toolItemId: "pickaxe") }));
    }

    [Fact]
    public void ValidatorRejectsAnUnknownOrNonToolItemReference()
    {
        MapAssets.Definition farm = LoadFarmDefinition();
        FarmlandCatalog farmland = LoadFarmland();

        ResourceCatalog unknown = ReadCatalog(
            [Instance("farm.tree.a", "tree", "FarmTreeWestA", 1, 12, 3, 4, (2, 15))],
            types: new object[] { Type("tree", intactHits: 10, stumpHits: 5, toolItemId: "missingTool") });
        IReadOnlyList<ResourceContentError> unknownErrors = ResourceValidator.Validate(unknown,
            new[] { farm }, farmland, PlayerSize, FarmingTestData.Items());
        Assert.Contains(unknownErrors, error => error.Message.Contains("ferramenta inexistente", StringComparison.Ordinal));

        ResourceCatalog seed = ReadCatalog(
            [Instance("farm.tree.a", "tree", "FarmTreeWestA", 1, 12, 3, 4, (2, 15))],
            types: new object[] { Type("tree", intactHits: 10, stumpHits: 5, toolItemId: FarmingItemIds.CropASeed) });
        IReadOnlyList<ResourceContentError> seedErrors = ResourceValidator.Validate(seed,
            new[] { farm }, farmland, PlayerSize, FarmingTestData.Items());
        Assert.Contains(seedErrors, error => error.Message.Contains("não é uma ferramenta", StringComparison.Ordinal));
    }

    [Fact]
    public void ValidatorRejectsMissingUnknownOrNonStackableRewards()
    {
        MapAssets.Definition farm = LoadFarmDefinition();
        FarmlandCatalog farmland = LoadFarmland();
        object[] instance = [Instance("farm.tree.a", "tree", "FarmTreeWestA", 1, 12, 3, 4, (2, 15))];

        ResourceCatalog missing = ReadCatalog(instance,
            types: [Type("tree", intactHits: 10, stumpHits: 5)]);
        IReadOnlyList<ResourceContentError> missingErrors = ResourceValidator.Validate(missing,
            new[] { farm }, farmland, PlayerSize, FarmingTestData.Items());
        Assert.Contains(missingErrors,
            error => error.Message.Contains("não declara intactReward", StringComparison.Ordinal));

        ResourceCatalog unknown = ReadCatalog(instance,
            types: [TypeWithRewards("tree", rewardItemId: "missing")]);
        IReadOnlyList<ResourceContentError> unknownErrors = ResourceValidator.Validate(unknown,
            new[] { farm }, farmland, PlayerSize, FarmingTestData.Items());
        Assert.Contains(unknownErrors,
            error => error.Message.Contains("inexistente", StringComparison.Ordinal));

        ResourceCatalog tool = ReadCatalog(instance,
            types: [TypeWithRewards("tree", rewardItemId: FarmingItemIds.Axe)]);
        IReadOnlyList<ResourceContentError> toolErrors = ResourceValidator.Validate(tool,
            new[] { farm }, farmland, PlayerSize, FarmingTestData.Items());
        Assert.Contains(toolErrors,
            error => error.Message.Contains("não é empilhável", StringComparison.Ordinal));

        Assert.Throws<JsonException>(() => ReadCatalog(instance,
            types: [TypeWithRewards("tree", rewardItemId: FarmingItemIds.Wood, quantity: 0)]));
    }

    [Fact]
    public void ValidatorRejectsStaticCellsPortalsSpawnsFarmlandAndSharedFootprints()
    {
        MapAssets.Definition farm = LoadFarmDefinition();
        FarmlandCatalog farmland = LoadFarmland();

        IReadOnlyList<ResourceContentError> staticErrors = ResourceValidator.Validate(
            ReadCatalog([Instance("farm.synthetic.static", "tree", "FarmTreeWestA", 82, 9, 1, 1, (82, 9))]),
            new[] { farm }, farmland, PlayerSize);
        Assert.Contains(staticErrors, error => error.Message.Contains("célula estática", StringComparison.Ordinal));

        IReadOnlyList<ResourceContentError> portalErrors = ResourceValidator.Validate(
            ReadCatalog([Instance("farm.synthetic.portal", "tree", "FarmTreeWestA", 82, 12, 1, 1, (82, 12))]),
            new[] { farm }, farmland, PlayerSize);
        Assert.Contains(portalErrors, error => error.Message.Contains("portal", StringComparison.Ordinal));

        IReadOnlyList<ResourceContentError> spawnErrors = ResourceValidator.Validate(
            ReadCatalog([Instance("farm.synthetic.spawn", "tree", "FarmTreeWestA", 78, 18, 1, 1, (78, 18))]),
            new[] { farm }, farmland, PlayerSize);
        Assert.Contains(spawnErrors, error => error.Message.Contains("spawn", StringComparison.Ordinal));

        IReadOnlyList<ResourceContentError> farmlandErrors = ResourceValidator.Validate(
            ReadCatalog([Instance("farm.synthetic.field", "tree", "FarmTreeWestA", 12, 20, 1, 1, (12, 20))]),
            new[] { farm }, farmland, PlayerSize);
        Assert.Contains(farmlandErrors, error => error.Message.Contains("farmland", StringComparison.Ordinal));

        IReadOnlyList<ResourceContentError> sharedErrors = ResourceValidator.Validate(
            ReadCatalog(
            [
                Instance("farm.synthetic.a", "tree", "FarmTreeWestA", 4, 26, 1, 1, (4, 26)),
                Instance("farm.synthetic.b", "tree", "FarmTreeWestB", 4, 26, 1, 1, (4, 26)),
            ]),
            new[] { farm }, farmland, PlayerSize);
        Assert.Contains(sharedErrors, error => error.Message.Contains("compartilha a célula", StringComparison.Ordinal));
    }

    private static object Type(string id, int intactHits, int stumpHits, string toolItemId = "axe") =>
        new { id, displayName = id, intactHits, stumpHits, toolItemId };

    private static object TypeWithRewards(string id, string rewardItemId, int quantity = 1) => new
    {
        id,
        displayName = id,
        intactHits = 10,
        stumpHits = 5,
        toolItemId = "axe",
        intactReward = new { itemId = rewardItemId, quantity },
        stumpReward = new { itemId = rewardItemId, quantity },
    };

    private static object Instance(string id, string typeId, string layerId, int tileX, int tileY,
        int width, int height, params (int X, int Y)[] cells) =>
        InstanceWithStumpRows(id, typeId, layerId, tileX, tileY, width, height,
            typeId == "rock" ? 0 : 1, cells);

    private static object InstanceWithStumpRows(string id, string typeId, string layerId, int tileX, int tileY,
        int width, int height, int stumpRows, params (int X, int Y)[] cells) => new
    {
        id,
        areaId = "farm",
        typeId,
        visual = new { layerId, tileX, tileY, width, height, stumpRows },
        blockingCells = cells.Select(cell => new { x = cell.X, y = cell.Y }).ToArray(),
    };

    private static ResourceCatalog ReadCatalog(object[] instances, int version = ResourceCatalog.CurrentVersion,
        object[]? types = null)
    {
        string json = JsonSerializer.Serialize(new
        {
            version,
            types = types ?? new object[] { Type("tree", 10, 5), Type("rock", 1, 0) },
            instances,
        });
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        return ResourceCatalog.ReadDocument(stream);
    }

    private static Inventory InventoryWith(params InventorySlotSaveData[] entries)
    {
        var slots = new InventorySlotSaveData[Inventory.SlotCount];
        for (int index = 0; index < slots.Length; index++)
            slots[index] = index < entries.Length ? entries[index] : Stack(null, 0);
        return Inventory.Restore(new InventorySaveData { Slots = slots }, FarmingTestData.Items());
    }

    private static InventorySlotSaveData Stack(string? itemId, int quantity) =>
        new() { ItemId = itemId, Quantity = quantity };

    private static TileMap LoadFarm() =>
        TiledMapReader.Load(Path.Combine(FarmingTestData.ContentRoot(), "Content", "Maps", "Farm.tmj"));

    private static MapAssets.Definition LoadFarmDefinition()
    {
        TileMap map = LoadFarm();
        PropAssets.Definition propDoc;
        using (FileStream stream = File.OpenRead(Path.Combine(FarmingTestData.ContentRoot(), "Content", "Data", "props.json")))
            propDoc = PropAssets.ReadDocument(stream);
        Dictionary<string, PropAssets.PropDefinition> props = PropAssets.BuildDefinitions(propDoc, null);
        return MapAssets.Definition.Read(map, "Content/Maps/Farm.tmj", 16, PlayerSize, id => props[id]);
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
