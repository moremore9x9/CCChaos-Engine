using CCChaos.Engine.Collision;
using CCChaos.Engine.Entities;
using CCChaos.Engine.Maps;
using CCChaos.Engine.Targeting;
using CCChaos.Engine.World;
using CCChaos.Game.Farming;
using CCChaos.Game.Resources;
using Microsoft.Xna.Framework;

namespace CCChaos.Engine.Tests;

/// <summary>Monta o caminho de produção do recurso sem cena gráfica: mapa/catálogo reais, alvo e colisão reais.</summary>
internal sealed class ResourceGameplayHarness
{
    public ResourceSession Session { get; }
    public FarmingSession Farming { get; }
    public DynamicObstacleGrid Grid { get; }
    public ResourceCollisionHydrator Hydrator { get; }
    public EntityCollection Entities { get; } = new();
    public TargetResolver Resolver { get; }
    public ResourceActionExecutor Executor { get; }
    public int Invalidations { get; private set; }
    public int Rebuilds { get; private set; }

    public ResourceGameplayHarness(TileMap map, ResourceCatalog catalog, string areaId)
    {
        Session = ResourceSession.CreateStarting(catalog);
        Farming = FarmingSession.CreateStarting(FarmingTestData.Items(), FarmingTestData.Crops(),
            FarmingTestData.Farmland(), FarmingTestData.Messages());
        Grid = new DynamicObstacleGrid(map);
        Hydrator = new ResourceCollisionHydrator(Grid);
        Hydrator.Apply(Session, areaId);
        Resolver = new TargetResolver(Grid, new AreaWorldState(areaId), Entities.Items, 16, 48f);
        Executor = new ResourceActionExecutor(Session, Farming, Hydrator, areaId,
            () => Invalidations++, () => Rebuilds++);
    }

    public Entity AddPlayer(int tileX, int tileY)
    {
        var entity = new Entity($"actor-{tileX}-{tileY}",
            new Vector2(tileX * 16, tileY * 16), new Vector2(16, 16));
        Entities.Add(entity);
        return entity;
    }

    public ResourceActionResult Execute(ResourceState resource, string itemId) =>
        Executor.Execute(resource, itemId);

    public static TileMap LoadFarmMap() => TiledMapReader.Load(Path.Combine(
        FarmingTestData.RepositoryRoot(), "src", "CCChaos.Game", "Data", "Maps", "Farm.tmj"));

    public static ResourceCatalog LoadCatalog()
    {
        string path = Path.Combine(FarmingTestData.ContentRoot(), "Data", "resources.json");
        using FileStream stream = File.OpenRead(path);
        return ResourceCatalog.ReadDocument(stream);
    }
}
