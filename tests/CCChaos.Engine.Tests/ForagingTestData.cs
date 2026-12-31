using CCChaos.Engine.Maps;
using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;
using CCChaos.Game.Foraging;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>Fixtures compartilhadas dos testes headless da Fase 31 (coleta silvestre).</summary>
internal static class ForagingTestData
{
    private static readonly Lazy<ItemCatalog> LazyItems = new(FarmingTestData.Items);
    private static readonly Lazy<ForagingCatalog> LazyCatalog = new(() =>
        FarmingTestData.Read(FarmingTestData.ReadContentFile("Content/Data/foraging.json"),
            ForagingCatalog.ReadDocument));
    private static readonly Lazy<MapAssets.Definition[]> LazyMaps = new(LoadMaps);

    public const string MeadowMapId = "ecologyMeadow";
    public const string GroveMapId = "ecologyGrove";
    public const string NurseryMapId = "ecologyNursery";
    public const string ShadedMapId = "ecologyShaded";
    public const string BrambleMapId = "ecologyBramble";
    public const string BeachMapId = "ecologyBeach";
    public const string AmberMapId = "ecologyAmberGlade";

    public static readonly string[] EcologyMapIds =
    [
        MeadowMapId, GroveMapId, NurseryMapId, ShadedMapId, BrambleMapId, BeachMapId, AmberMapId,
    ];

    /// <summary>Mapa de referência para cenários genéricos de árvores autoradas.</summary>
    public const string MapId = GroveMapId;

    public static ItemCatalog Items => LazyItems.Value;
    public static ForagingCatalog Catalog => LazyCatalog.Value;
    public static MapAssets.Definition[] Maps => LazyMaps.Value;
    public static MapAssets.Definition EcologyMap => Map(MapId);
    public static ForageMapDefinition MapConfig => MapConfigFor(MapId);

    public static MapAssets.Definition Map(string mapId) => Maps.Single(map => map.Id == mapId);
    public static ForageMapDefinition MapConfigFor(string mapId) => Catalog.Maps.Single(map => map.MapId == mapId);

    public static ForagingSession Create(ulong seed = 31, long startingDay = 0) =>
        ForagingSession.CreateStarting(Catalog, Maps, seed, startingDay);

    public static Inventory NewInventory(bool includeSword = true) =>
        Inventory.CreateStarting(Items, includeSword);

    public static void FillInventory(Inventory inventory)
    {
        string[] fillers =
        [
            "fertilizerQualityBasic", "fertilizerQualityQuality", "stone", "slime",
            "cropAProduce", "fertilizerSpeedBasic", "fertilizerRetainingBasic", "cropBProduce",
        ];
        foreach (string id in fillers)
        {
            if (!inventory.Slots.Any(slot => slot.IsEmpty)) break;
            int max = Items.Get(id).MaxStack;
            Assert.Equal(max, inventory.Add(id, max, Items));
        }
        Assert.DoesNotContain(inventory.Slots, slot => slot.IsEmpty);
    }

    public static ForagingCatalog MutateCatalog(Action<System.Text.Json.Nodes.JsonNode> mutate) =>
        FarmingTestData.Read(
            FarmingTestData.MutateContentFile("Content/Data/foraging.json", mutate),
            ForagingCatalog.ReadDocument);

    public static MapAssets.ForageZoneDefinition Zone(string zoneKind, string mapId = MapId) =>
        Map(mapId).ForageZones.Single(zone => zone.ZoneKind == zoneKind);

    public static Point FreePlantingTile(ForagingSession session, ISet<Point>? used = null,
        string mapId = NurseryMapId)
    {
        MapAssets.Definition map = Map(mapId);
        MapAssets.ForageZoneDefinition zone = Zone("planting", mapId);
        var trees = session.TreesForMap(mapId);
        var actives = session.ActiveForMap(mapId);
        for (int y = zone.TileBounds.Top; y < zone.TileBounds.Bottom; y++)
        for (int x = zone.TileBounds.Left; x < zone.TileBounds.Right; x++)
        {
            var tile = new Point(x, y);
            if (used is not null && used.Contains(tile)) continue;
            if (TerrainSemantics.GetCell(map.Map, x, y).Id != "soil") continue;
            if (session.IsTileReserved(mapId, x, y) || session.BlocksCell(mapId, x, y)) continue;
            if (trees.Any(tree => Math.Abs(tree.TileX - x) <= 1 && Math.Abs(tree.TileY - y) <= 1)) continue;
            if (actives.Any(active => active.TileX == x && active.TileY == y)) continue;
            return tile;
        }
        throw new InvalidOperationException("Nenhum tile livre na zona de plantio.");
    }

    /// <summary>Planta uma semente em tile livre e devolve a árvore recém-criada.</summary>
    public static WildTreeView PlantTree(ForagingSession session, Inventory inventory, string seedItemId,
        ISet<Point>? used = null, string mapId = NurseryMapId)
    {
        if (inventory.Count(seedItemId) == 0)
            Assert.Equal(1, inventory.Add(seedItemId, 1, Items));
        Point tile = FreePlantingTile(session, used, mapId);
        used?.Add(tile);
        var before = session.TreesForMap(mapId).Select(tree => tree.EntityId).ToHashSet(StringComparer.Ordinal);
        ForageActionOutcome outcome = session.PlantWildSeed(mapId, tile.X, tile.Y, seedItemId,
            session.LastProcessedDay, inventory, Items);
        Assert.Equal(ForageActionResult.Planted, outcome.Result);
        return session.TreesForMap(mapId).Single(tree => !before.Contains(tree.EntityId));
    }

    /// <summary>Monta uma árvore persistida customizada para cenários controlados de crescimento/musgo.</summary>
    public static ForagingTreeSaveData TreeSave(string entityId, string speciesId, int tileX, int tileY,
        int stage, int growthDays = 0, int remainingHits = 1, int mossLevel = 0,
        long lastShakeDay = -1, bool planted = true, string mapId = NurseryMapId) =>
        new(entityId, mapId, speciesId, tileX, tileY, stage, growthDays, remainingHits,
            mossLevel, lastShakeDay, planted);

    public static ForagingSaveData SaveWith(long lastProcessedDay, ForagingTreeSaveData[]? trees = null,
        ForagingActiveSaveData[]? active = null, ForagingBushSaveData[]? bushes = null,
        ForagingEventSaveData? activeEvent = null, ForagingBudgetSaveData[]? budgets = null) => new()
    {
        LastProcessedDay = lastProcessedDay,
        Trees = trees ?? [],
        Active = active ?? [],
        Bushes = bushes ?? [],
        ActiveEvent = activeEvent,
        Budgets = budgets ?? [],
    };

    public static ForagingSession Restore(ForagingSaveData save, ulong seed = 31) =>
        ForagingSession.Restore(Catalog, Maps, save, seed, save.LastProcessedDay, Items);

    public static MapAssets.Definition[] LoadMaps()
    {
        string root = FarmingTestData.ProductionContentRoot();
        PropAssets.Definition propDoc;
        using (FileStream stream = File.OpenRead(Path.Combine(root, "Content", "Data", "props.json")))
            propDoc = PropAssets.ReadDocument(stream);
        Dictionary<string, PropAssets.PropDefinition> props =
            PropAssets.BuildDefinitions(propDoc, textureSize: null);
        PropAssets.PropDefinition GetProp(string id) => props[id];
        MapAssets.Definition Load(string name)
        {
            TileMap map = TiledMapReader.Load(Path.Combine(root, "Content", "Maps", name));
            return MapAssets.Definition.Read(map, $"Content/Maps/{name}", 16, new Vector2(16, 16), GetProp);
        }
        return
        [
            Load("Farm.tmj"), Load("Farmhouse.tmj"), Load("Greenhouse.tmj"),
            Load("EcologyMeadow.tmj"), Load("EcologyGrove.tmj"), Load("EcologyNursery.tmj"),
            Load("EcologyShaded.tmj"), Load("EcologyBramble.tmj"), Load("EcologyBeach.tmj"),
            Load("EcologyAmberGlade.tmj"),
        ];
    }
}
