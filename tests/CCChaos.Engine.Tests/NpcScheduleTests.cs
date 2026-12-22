using System.Reflection;
using System.Text;
using CCChaos.Engine.Animation;
using CCChaos.Engine.Collision;
using CCChaos.Engine.Entities;
using CCChaos.Engine.Maps;
using CCChaos.Engine.Rendering;
using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Caracteriza a agenda autorada, a seleção de variante, o disparo de partidas em updates
/// grandes e a travessia lógica entre a Fazenda e a Casa da fazenda.
/// </summary>
public sealed class NpcScheduleTests
{
    private static readonly Vector2 PlayerSize = new(16, 16);

    private static readonly string SyntheticSchedule = """
        {"npcs":[
          {"npcId":"farm.neighbor","default":[
            {"time":"06:00","commitment":"stay","areaId":"farm","tileX":12,"tileY":18,"facing":"down"},
            {"time":"09:00","commitment":"visit","areaId":"farm","tileX":13,"tileY":18,"facing":"right"},
            {"time":"10:00","commitment":"visit","areaId":"farm","tileX":14,"tileY":18,"facing":"right"},
            {"time":"11:00","commitment":"visit","areaId":"farm","tileX":15,"tileY":18,"facing":"right"},
            {"time":"12:00","commitment":"visit","areaId":"farm","tileX":16,"tileY":18,"facing":"right"},
            {"time":"13:00","commitment":"visit","areaId":"farm","tileX":17,"tileY":18,"facing":"right"},
            {"time":"23:50","commitment":"stay","areaId":"farm","tileX":12,"tileY":18,"facing":"down"}
          ],
          "variants":[
            {"season":"spring","day":5,"entries":[
              {"time":"06:00","commitment":"stay","areaId":"farm","tileX":12,"tileY":18,"facing":"down"},
              {"time":"23:50","commitment":"stay","areaId":"farm","tileX":14,"tileY":18,"facing":"left"}
            ]}
          ]}
        ]}
        """;

    [Fact]
    public void CatalogSelectsExactVariantAndFallsBackToDefault()
    {
        NpcScheduleCatalog catalog = ReadCatalog(SyntheticSchedule);
        Assert.True(catalog.TryGet("farm.neighbor", out NpcScheduleDefinition? definition));
        Assert.NotNull(definition);

        NpcScheduleSelection springFifth = definition.Select(GameDate.FromDayIndex(4));
        Assert.False(springFifth.UsedDefaultFallback);
        Assert.True(springFifth.Day.IsVariant);
        Assert.Equal("spring:5", springFifth.Day.Key);

        NpcScheduleSelection springSixth = definition.Select(GameDate.FromDayIndex(5));
        Assert.True(springSixth.UsedDefaultFallback);
        Assert.False(springSixth.Day.IsVariant);
        Assert.Equal("default", springSixth.Day.Key);

        NpcScheduleSelection summerFifth = definition.Select(GameDate.FromDayIndex(28 + 4));
        Assert.True(summerFifth.UsedDefaultFallback);
    }

    [Fact]
    public void CatalogRejectsDepartureOutsideTheTenMinuteGrid()
    {
        const string json = """
            {"npcs":[{"npcId":"npc","default":[
              {"time":"06:05","commitment":"stay","areaId":"farm","tileX":17,"tileY":13,"facing":"down"}
            ]}]}
            """;

        Assert.Throws<System.Text.Json.JsonException>(() => ReadCatalog(json));
    }

    [Fact]
    public void CatalogRejectsUnknownFacing()
    {
        const string json = """
            {"npcs":[{"npcId":"npc","default":[
              {"time":"06:00","commitment":"stay","areaId":"farm","tileX":17,"tileY":13,"facing":"diagonal"}
            ]}]}
            """;

        Assert.Throws<System.Text.Json.JsonException>(() => ReadCatalog(json));
    }

    [Fact]
    public void CatalogRejectsMissingFacing()
    {
        const string json = """
            {"npcs":[{"npcId":"npc","default":[
              {"time":"06:00","commitment":"stay","areaId":"farm","tileX":17,"tileY":13}
            ]}]}
            """;

        Assert.Throws<System.Text.Json.JsonException>(() => ReadCatalog(json));
    }

    [Fact]
    public void RunnerDeliversAllCrossedDeparturesAfterALargeUpdate()
    {
        var runner = new NpcScheduleRunner("farm.neighbor", ReadCatalog(SyntheticSchedule));

        IReadOnlyList<NpcScheduleEntry> first = runner.Advance(0);
        Assert.Single(first);
        Assert.Equal("06:00", first[0].TimeLabel);

        IReadOnlyList<NpcScheduleEntry> crossed = runner.Advance(7 * TimeSpan.TicksPerHour);
        Assert.Equal(["09:00", "10:00", "11:00", "12:00", "13:00"], crossed.Select(entry => entry.TimeLabel));
        Assert.Equal(5, runner.AppliedIndex);
        Assert.Equal(6, runner.FiredCount);

        Assert.Empty(runner.Advance(7 * TimeSpan.TicksPerHour + TimeSpan.TicksPerMinute));
    }

    [Fact]
    public void LargeUpdateOnVariantDayFiresEveryEntry()
    {
        var runner = new NpcScheduleRunner("farm.neighbor", ReadCatalog(SyntheticSchedule));
        long springFifthLate = 4 * GameCalendar.DayLengthTicks + 18 * TimeSpan.TicksPerHour;

        IReadOnlyList<NpcScheduleEntry> due = runner.Advance(springFifthLate);

        Assert.True(runner.Selection.Day.IsVariant);
        Assert.Equal(2, due.Count);
        Assert.Equal("06:00", due[0].TimeLabel);
        Assert.Equal("23:50", due[^1].TimeLabel);
        Assert.Equal(2, runner.FiredCount);
    }

    [Fact]
    public void TravelPlannerFindsTheAuthoredPortalInBothDirections()
    {
        MapAssets.Definition[] maps = LoadMaps();
        var areas = maps.ToDictionary(map => map.Id, StringComparer.Ordinal);
        MapAssets.Definition farm = areas["farm"];
        MapAssets.Definition farmhouse = areas["farmhouse"];

        Assert.True(NpcTravelPlanner.TryFindRoute(farm, "farmhouse", new Point(76, 18), areas,
            out NpcTravelRoute toHouse));
        Assert.Equal("farmhouse", toHouse.TargetAreaId);
        Assert.Equal(farm.GetSpawn("start"), new Vector2(78 * 16, 18 * 16));
        Assert.Contains(toHouse.PortalTile, new[] { new Point(82, 12), new Point(82, 13), new Point(83, 12), new Point(83, 13) });
        Assert.Equal(farmhouse.GetSpawn("start"), toHouse.SpawnPosition);

        Assert.True(NpcTravelPlanner.TryFindRoute(farmhouse, "farm", new Point(15, 17), areas,
            out NpcTravelRoute toFarm));
        Assert.Equal("farm", toFarm.TargetAreaId);
        Assert.Equal(farmhouse.GetSpawn("start"), new Vector2(15 * 16, 17 * 16));
        Assert.Contains(toFarm.PortalTile, new[] { new Point(15, 20), new Point(15, 21), new Point(16, 20), new Point(16, 21) });
        Assert.Equal(farm.GetSpawn("houseDoor"), toFarm.SpawnPosition);
    }

    [Fact]
    public void SharedValidatorAcceptsAuthoredSchedulesAndReportsUnknownAreas()
    {
        MapAssets.Definition[] maps = LoadMaps();
        FarmlandCatalog farmland = LoadFarmland();

        Assert.Empty(NpcScheduleValidator.Validate(LoadCatalog(), maps, farmland));

        const string invalid = """
            {"npcs":[
              {"npcId":"farm.neighbor","default":[
                {"time":"06:00","commitment":"stay","areaId":"farm","tileX":12,"tileY":18,"facing":"down"},
                {"time":"09:00","commitment":"travel","areaId":"missing","tileX":10,"tileY":20,"facing":"down"}
              ]}
            ]}
            """;

        IReadOnlyList<NpcScheduleError> errors = NpcScheduleValidator.Validate(ReadCatalog(invalid), maps, farmland);

        Assert.Contains(errors, error => error.Message.Contains("'missing'", StringComparison.Ordinal));
    }

    [Fact]
    public void ActiveActorWalksToCommitmentAndTravelsThroughThePortal()
    {
        MapAssets.Definition[] maps = LoadMaps();
        var areas = maps.ToDictionary(map => map.Id, StringComparer.Ordinal);
        PlayerAssets assets = CreateHeadlessPlayerAssets();
        const string nearHouse = """
            {"npcs":[{"npcId":"farm.neighbor","default":[
              {"time":"06:00","commitment":"stay","areaId":"farm","tileX":76,"tileY":18,"facing":"down"},
              {"time":"10:00","commitment":"visit","areaId":"farm","tileX":78,"tileY":18,"facing":"right"},
              {"time":"12:00","commitment":"travel","areaId":"farmhouse","tileX":15,"tileY":14,"facing":"down"},
              {"time":"14:00","commitment":"stay","areaId":"farmhouse","tileX":15,"tileY":14,"facing":"down"}
            ]}]}
            """;
        var roster = new NpcRoster(maps, ReadCatalog(nearHouse), assets, interactionRange: 8,
            responseDuration: TimeSpan.FromSeconds(1));
        DemoNpc actor = roster.Actors.Single(npc => npc.Id == "farm.neighbor");

        roster.Advance(0, "farm");
        Assert.Equal("farm", actor.CurrentAreaId);
        Assert.Equal(new Point(76, 18), actor.CurrentTile);

        var entities = new EntityCollection();
        entities.Add(actor.Character.Entity);
        var grid = new DynamicObstacleGrid(areas["farm"].Map);
        actor.Activate(grid);
        var player = new DemoCharacter("player", new Vector2(0, 0), assets, Color.White);

        roster.Advance(4 * TimeSpan.TicksPerHour, "farm");
        WalkUntil(actor, player, () => actor.Position == new Vector2(78 * 16, 18 * 16));
        Assert.Equal(new Point(1, 0), actor.Character.FacingDirection);

        roster.Advance(6 * TimeSpan.TicksPerHour, "farm");
        Assert.Equal("12:00", actor.Schedule!.CurrentEntry?.TimeLabel);
        WalkUntil(actor, player, () => actor.CurrentAreaId == "farmhouse");
        Assert.Equal(areas["farmhouse"].GetSpawn("start"), actor.Position);

        actor.Deactivate();
        entities.Remove(actor.Character.Entity.Id);
        var houseGrid = new DynamicObstacleGrid(areas["farmhouse"].Map);
        actor.Activate(houseGrid);
        entities.Add(actor.Character.Entity);
        WalkUntil(actor, player, () => actor.CurrentTile == new Point(15, 14));
    }

    [Fact]
    public void InactiveActorReconcilesScheduleWithoutSceneProjection()
    {
        MapAssets.Definition[] maps = LoadMaps();
        var areas = maps.ToDictionary(map => map.Id, StringComparer.Ordinal);
        PlayerAssets assets = CreateHeadlessPlayerAssets();
        const string nearHouse = """
            {"npcs":[{"npcId":"farm.neighbor","default":[
              {"time":"06:00","commitment":"stay","areaId":"farm","tileX":76,"tileY":18,"facing":"down"},
              {"time":"10:00","commitment":"travel","areaId":"farmhouse","tileX":15,"tileY":14,"facing":"left"},
              {"time":"14:00","commitment":"visit","areaId":"farmhouse","tileX":13,"tileY":14,"facing":"left"}
            ]}]}
            """;
        var roster = new NpcRoster(maps, ReadCatalog(nearHouse), assets, interactionRange: 8,
            responseDuration: TimeSpan.FromSeconds(1));
        DemoNpc actor = roster.Actors.Single(npc => npc.Id == "farm.neighbor");

        roster.Advance(0, "farmhouse");
        Assert.Equal("farm", actor.CurrentAreaId);
        Assert.False(actor.Character.Entity.IsActive);

        roster.Advance(4 * TimeSpan.TicksPerHour, "farmhouse");
        Assert.Equal("farmhouse", actor.CurrentAreaId);
        Assert.Equal(new Point(15, 17), actor.CurrentTile);
        Assert.False(actor.Character.Entity.IsActive);

        roster.Advance(8 * TimeSpan.TicksPerHour, "farmhouse");
        Assert.Equal(new Point(13, 14), actor.CurrentTile);
        Assert.Equal(new Point(-1, 0), actor.Character.FacingDirection);
        int fired = actor.Schedule!.FiredCount;
        roster.Advance(8 * TimeSpan.TicksPerHour, "farmhouse");
        Assert.Equal(fired, actor.Schedule.FiredCount);
    }

    [Fact]
    public void RosterRestoresInactiveNpcAreaAndPreservesSavedPosition()
    {
        MapAssets.Definition[] maps = LoadMaps();
        const string travelLater = """
            {"npcs":[{"npcId":"farm.neighbor","default":[
              {"time":"06:00","commitment":"stay","areaId":"farm","tileX":12,"tileY":18,"facing":"down"},
              {"time":"10:00","commitment":"travel","areaId":"farmhouse","tileX":15,"tileY":14,"facing":"down"}
            ]}]}
            """;
        var roster = new NpcRoster(maps, ReadCatalog(travelLater), CreateHeadlessPlayerAssets(), interactionRange: 8,
            responseDuration: TimeSpan.FromSeconds(1));
        DemoNpc actor = roster.Actors.Single(npc => npc.Id == "farm.neighbor");
        var state = new DemoNpc.State(new EntityState("farm.neighbor", 15 * 16, 14 * 16), 3)
        {
            AreaId = "farmhouse",
        };

        roster.RestoreStates([state], "farm", 4 * TimeSpan.TicksPerHour);

        Assert.Equal("farmhouse", actor.CurrentAreaId);
        Assert.Equal(new Vector2(15 * 16, 14 * 16), actor.Position);
        Assert.False(actor.Character.Entity.IsActive);
        Assert.Single(roster.Actors, npc => npc.Id == "farm.neighbor");
        Assert.Contains(roster.Actors, npc => npc.Id == "farm.traveler");
        Assert.Contains(roster.Actors, npc => npc.Id == "farm.itinerant");
        Assert.Equal(3, actor.CaptureState("farm").InteractionCount);
    }

    [Fact]
    public void RosterRestoresActiveNpcWithoutCloning()
    {
        MapAssets.Definition[] maps = LoadMaps();
        var roster = new NpcRoster(maps, LoadCatalog(), CreateHeadlessPlayerAssets(), interactionRange: 8,
            responseDuration: TimeSpan.FromSeconds(1));
        var state = new DemoNpc.State(new EntityState("farm.neighbor", 12 * 16, 18 * 16), 1);

        roster.RestoreStates([state], "farm", 0);
        var entities = new EntityCollection();
        DemoNpc neighbor = roster.Actors.Single(npc => npc.Id == "farm.neighbor");
        var entity = neighbor.Character.Entity;
        entities.Add(entity);
        neighbor.Activate(new DynamicObstacleGrid(maps[0].Map));

        Assert.True(entity.IsActive);
        Assert.Equal(12 * 16, entity.Position.X);
        Assert.Equal(1, entities.Count);
    }

    private static void WalkUntil(DemoNpc actor, DemoCharacter player, Func<bool> condition)
    {
        for (int frame = 0; frame < 5000 && !condition(); frame++)
            actor.Update(TimeSpan.FromSeconds(1.0 / 30.0), player);
        Assert.True(condition(), $"NPC em '{actor.CurrentAreaId}' no tile {actor.CurrentTile} pos {actor.Position}.");
    }

    private static NpcScheduleCatalog LoadCatalog()
    {
        string path = Path.Combine(FarmingTestData.ProductionContentRoot(), "Content", "Data", "schedules.json");
        using FileStream stream = File.OpenRead(path);
        return NpcScheduleCatalog.ReadDocument(stream);
    }

    private static NpcScheduleCatalog ReadCatalog(string json)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        return NpcScheduleCatalog.ReadDocument(stream);
    }

    private static MapAssets.Definition[] LoadMaps()
    {
        string root = FarmingTestData.ProductionContentRoot();
        PropAssets.Definition propsDefinition;
        using (FileStream stream = File.OpenRead(Path.Combine(root, "Content", "Data", "props.json")))
            propsDefinition = PropAssets.ReadDocument(stream);
        Dictionary<string, PropAssets.PropDefinition> props =
            PropAssets.BuildDefinitions(propsDefinition, textureSize: null);

        return
        [
            MapAssets.Definition.Read(TiledMapReader.Load(Path.Combine(root, "Content", "Maps", "Farm.tmj")),
                "Content/Maps/Farm.tmj", 16, PlayerSize, id => props[id]),
            MapAssets.Definition.Read(TiledMapReader.Load(Path.Combine(root, "Content", "Maps", "Farmhouse.tmj")),
                "Content/Maps/Farmhouse.tmj", 16, PlayerSize, id => props[id]),
        ];
    }

    private static FarmlandCatalog LoadFarmland()
    {
        string path = Path.Combine(FarmingTestData.ProductionContentRoot(), "Content", "Data", "farmland.json");
        using FileStream stream = File.OpenRead(path);
        return FarmlandCatalog.ReadDocument(stream);
    }

    /// <summary>
    /// A geometria de animação é suficiente para os atores sem GraphicsDevice; a textura só é
    /// usada por Draw, que este teste não executa.
    /// </summary>
    internal static PlayerAssets CreateHeadlessPlayerAssets()
    {
        string path = Path.Combine(FarmingTestData.ProductionContentRoot(), "Content", "Data", "player-animation.json");
        PlayerAssets.Definition definition;
        using (FileStream stream = File.OpenRead(path))
            definition = PlayerAssets.ReadDocument(stream);
        Dictionary<string, AnimationClip> clips = PlayerAssets.BuildClips(definition, frameCount: null);
        var sheet = new SpriteSheet(
            new Point(definition.FrameWidth + 2 * definition.Margin,
                definition.FrameHeight + 2 * definition.Margin),
            new Point(definition.FrameWidth, definition.FrameHeight), definition.Margin, definition.Spacing);
        ConstructorInfo constructor = typeof(PlayerAssets).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic, binder: null,
            [typeof(Microsoft.Xna.Framework.Graphics.Texture2D), typeof(SpriteSheet),
                typeof(Dictionary<string, AnimationClip>)], modifiers: null)
            ?? throw new InvalidOperationException("Construtor headless de PlayerAssets não encontrado.");
        return (PlayerAssets)constructor.Invoke([null!, sheet, clips]);
    }
}
