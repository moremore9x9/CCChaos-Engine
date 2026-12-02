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
/// grandes e a travessia lógica entre Courtyard e Room sem criar um segundo sistema de navegação.
/// </summary>
public sealed class NpcScheduleTests
{
    private static readonly Vector2 PlayerSize = new(16, 16);

    [Fact]
    public void CatalogSelectsExactVariantAndFallsBackToDefault()
    {
        NpcScheduleCatalog catalog = LoadCatalog();
        Assert.True(catalog.TryGet("courtyard.greeter", out NpcScheduleDefinition? definition));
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
              {"time":"06:05","commitment":"stay","areaId":"courtyard","tileX":17,"tileY":13,"facing":"down"}
            ]}]}
            """;

        Assert.Throws<System.Text.Json.JsonException>(() => ReadCatalog(json));
    }

    [Fact]
    public void CatalogRejectsUnknownFacing()
    {
        const string json = """
            {"npcs":[{"npcId":"npc","default":[
              {"time":"06:00","commitment":"stay","areaId":"courtyard","tileX":17,"tileY":13,"facing":"diagonal"}
            ]}]}
            """;

        Assert.Throws<System.Text.Json.JsonException>(() => ReadCatalog(json));
    }

    [Fact]
    public void CatalogRejectsMissingFacing()
    {
        const string json = """
            {"npcs":[{"npcId":"npc","default":[
              {"time":"06:00","commitment":"stay","areaId":"courtyard","tileX":17,"tileY":13}
            ]}]}
            """;

        Assert.Throws<System.Text.Json.JsonException>(() => ReadCatalog(json));
    }

    [Fact]
    public void RunnerDeliversAllCrossedDeparturesAfterALargeUpdate()
    {
        var runner = new NpcScheduleRunner("courtyard.greeter", LoadCatalog());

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
        var runner = new NpcScheduleRunner("courtyard.greeter", LoadCatalog());
        long springFifthLate = 4 * GameCalendar.DayLengthTicks + 18 * TimeSpan.TicksPerHour;

        IReadOnlyList<NpcScheduleEntry> due = runner.Advance(springFifthLate);

        Assert.True(runner.Selection.Day.IsVariant);
        Assert.Equal(7, due.Count);
        Assert.Equal("06:00", due[0].TimeLabel);
        Assert.Equal("23:50", due[^1].TimeLabel);
        Assert.Equal(7, runner.FiredCount);
    }

    [Fact]
    public void TravelPlannerFindsTheAuthoredPortalInBothDirections()
    {
        MapAssets.Definition[] maps = LoadMaps();
        var areas = maps.ToDictionary(map => map.Id, StringComparer.Ordinal);
        MapAssets.Definition courtyard = areas["courtyard"];
        MapAssets.Definition room = areas["room"];

        Assert.True(NpcTravelPlanner.TryFindRoute(courtyard, "room", new Point(17, 13), areas,
            out NpcTravelRoute toRoom));
        Assert.Equal("room", toRoom.TargetAreaId);
        Assert.Equal(courtyard.GetSpawn("start"), new Vector2(240, 208));
        Assert.True(toRoom.PortalTile.X is 25 or 26);
        Assert.True(toRoom.PortalTile.Y is 13 or 14);

        Assert.True(NpcTravelPlanner.TryFindRoute(room, "courtyard", new Point(17, 13), areas,
            out NpcTravelRoute toCourtyard));
        Assert.Equal("courtyard", toCourtyard.TargetAreaId);

        Assert.True(NpcTravelPlanner.TryFindRoute(courtyard, "farm", new Point(17, 13), areas,
            out NpcTravelRoute toFarm));
        Assert.Equal("farm", toFarm.TargetAreaId);
        Assert.Equal(new Vector2(48, 208), toFarm.Transition.Region.Position);
        Assert.Equal(areas["farm"].GetSpawn("start"), toFarm.SpawnPosition);

        // Sem o portal Farm→Room, a viagem direta não existe; a Sala continua
        // alcançável pelo Pátio (Courtyard→Room).
        Assert.False(NpcTravelPlanner.TryFindRoute(areas["farm"], "room", new Point(5, 16), areas,
            out _));
        Assert.True(NpcTravelPlanner.TryFindRoute(courtyard, "room", new Point(17, 13), areas,
            out NpcTravelRoute courtyardToRoom));
        Assert.Equal("room", courtyardToRoom.TargetAreaId);
        Assert.Equal(areas["room"].GetSpawn("start"), courtyardToRoom.SpawnPosition);
    }

    [Fact]
    public void SharedValidatorAcceptsAuthoredSchedulesAndReportsUnknownAreas()
    {
        MapAssets.Definition[] maps = LoadMaps();
        FarmlandCatalog farmland = LoadFarmland();

        Assert.Empty(NpcScheduleValidator.Validate(LoadCatalog(), maps, farmland));

        const string invalid = """
            {"npcs":[
              {"npcId":"courtyard.greeter","default":[
                {"time":"06:00","commitment":"stay","areaId":"courtyard","tileX":17,"tileY":13,"facing":"down"},
                {"time":"09:00","commitment":"travel","areaId":"missing","tileX":10,"tileY":20,"facing":"down"}
              ]},
              {"npcId":"room.greeter","default":[
                {"time":"06:00","commitment":"stay","areaId":"room","tileX":17,"tileY":13,"facing":"down"}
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
        NpcScheduleCatalog catalog = LoadCatalog();
        PlayerAssets assets = CreateHeadlessPlayerAssets();
        var roster = new NpcRoster(maps, catalog, assets, interactionRange: 8,
            responseDuration: TimeSpan.FromSeconds(1));
        DemoNpc actor = roster.Actors.Single(npc => npc.Id == "courtyard.greeter");

        roster.Advance(0, "courtyard");
        Assert.Equal("courtyard", actor.CurrentAreaId);
        Assert.Equal(new Point(17, 13), actor.CurrentTile);

        var entities = new EntityCollection();
        entities.Add(actor.Character.Entity);
        var grid = new DynamicObstacleGrid(areas["courtyard"].Map);
        actor.Activate(grid);
        actor.Interact();
        var player = new DemoCharacter("player", new Vector2(0, 0), assets, Color.White);

        roster.Advance(3 * TimeSpan.TicksPerHour, "courtyard");
        WalkUntil(actor, player, () => actor.Position == new Vector2(160, 320));
        Assert.Equal(new Point(10, 20), actor.CurrentTile);
        Assert.Equal(new Point(-1, 0), actor.Character.FacingDirection);

        roster.Advance(6 * TimeSpan.TicksPerHour, "courtyard");
        Assert.Equal("12:00", actor.Schedule!.CurrentEntry?.TimeLabel);
        Assert.True(actor.Character.Entity.IsActive);
        WalkUntil(actor, player, () => actor.CurrentTile == new Point(17, 13));

        // 13:00: o segundo trecho usa Courtyard→Room; não existe portal direto Farm→Room.
        roster.Advance(7 * TimeSpan.TicksPerHour, "courtyard");
        Assert.Equal("13:00", actor.Schedule.CurrentEntry?.TimeLabel);
        WalkUntil(actor, player, () => actor.CurrentAreaId == "room");

        Vector2 roomSpawn = areas["room"].GetSpawn("start");
        Assert.Equal("room", actor.CurrentAreaId);
        Assert.Equal(roomSpawn, actor.Position);
        Assert.Equal(new Point((int)(roomSpawn.X / 16), (int)(roomSpawn.Y / 16)), actor.CurrentTile);

        // A troca de cena desativa a projeção antiga; ao entrar na Sala, o mesmo ator
        // continua do spawn de entrada até o alvo da agenda e assume a orientação autorada.
        actor.Deactivate();
        entities.Remove(actor.Character.Entity.Id);
        Assert.False(actor.Character.Entity.IsActive);
        var roomGrid = new DynamicObstacleGrid(areas["room"].Map);
        actor.Activate(roomGrid);
        entities.Add(actor.Character.Entity);
        WalkUntil(actor, player, () => actor.Position == new Vector2(14 * 16, 13 * 16));
        Assert.Equal(new Point(14, 13), actor.CurrentTile);
        Assert.Equal(new Point(0, 1), actor.Character.FacingDirection);

        DemoNpc.State state = actor.CaptureState("room");
        Assert.Null(state.AreaId);
        Assert.Equal(1, state.InteractionCount);
    }

    [Fact]
    public void InactiveActorReconcilesScheduleWithoutSceneProjection()
    {
        MapAssets.Definition[] maps = LoadMaps();
        var areas = maps.ToDictionary(map => map.Id, StringComparer.Ordinal);
        PlayerAssets assets = CreateHeadlessPlayerAssets();
        var roster = new NpcRoster(maps, LoadCatalog(), assets, interactionRange: 8,
            responseDuration: TimeSpan.FromSeconds(1));
        DemoNpc actor = roster.Actors.Single(npc => npc.Id == "courtyard.greeter");

        roster.Advance(0, "room");
        Assert.Equal("courtyard", actor.CurrentAreaId);
        Assert.False(actor.Character.Entity.IsActive);

        // Enquanto o jogador está na Sala, a agenda leva o ator de volta ao Pátio
        // pelo portal da Fazenda. Sem o antigo link direto Farm→Room, a chegada
        // inativa usa o alvo autorado do Pátio.
        roster.Advance(6 * TimeSpan.TicksPerHour, "room");
        Assert.Equal("courtyard", actor.CurrentAreaId);
        Assert.Equal(new Point(17, 13), actor.CurrentTile);
        Assert.False(actor.Character.Entity.IsActive);

        // O próximo marco é aplicado sem BFS visual e sem duplicar o evento.
        roster.Advance(8 * TimeSpan.TicksPerHour, "room");
        Assert.Equal(new Point(10, 18), actor.CurrentTile);
        Assert.Equal(new Point(1, 0), actor.Character.FacingDirection);
        Assert.Equal(7, actor.Schedule!.FiredCount);
        roster.Advance(8 * TimeSpan.TicksPerHour, "room");
        Assert.Equal(new Point(10, 18), actor.CurrentTile);
        Assert.Equal(7, actor.Schedule.FiredCount);
    }

    [Fact]
    public void ExistingNpcVisitsFarmThroughAuthoredPortalBeforeRoom()
    {
        MapAssets.Definition[] maps = LoadMaps();
        var areas = maps.ToDictionary(map => map.Id, StringComparer.Ordinal);
        PlayerAssets assets = CreateHeadlessPlayerAssets();
        var roster = new NpcRoster(maps, LoadCatalog(), assets, interactionRange: 8,
            responseDuration: TimeSpan.FromSeconds(1));
        DemoNpc actor = roster.Actors.Single(npc => npc.Id == "courtyard.greeter");

        roster.Advance(0, "farm");
        Assert.Equal("courtyard", actor.CurrentAreaId);

        // 10:00: a partida travel usa o portal Courtyard→Farm e chega no spawn farm/start.
        roster.Advance(4 * TimeSpan.TicksPerHour, "farm");
        Assert.Equal("10:00", actor.Schedule!.CurrentEntry?.TimeLabel);
        Assert.Equal("farm", actor.CurrentAreaId);
        Assert.Equal(areas["farm"].GetSpawn("start"), actor.Position);
        Assert.False(actor.Character.Entity.IsActive);

        // 11:00: a presença visit mantém o mesmo ator na Fazenda, sem clone nem novo scheduler.
        roster.Advance(5 * TimeSpan.TicksPerHour, "farm");
        Assert.Equal("11:00", actor.Schedule.CurrentEntry?.TimeLabel);
        Assert.Equal("farm", actor.CurrentAreaId);
        Assert.Equal(new Point(5, 16), actor.CurrentTile);
        Assert.Equal(new Point(0, 1), actor.Character.FacingDirection);

        // 12:00: a agenda retorna ao Pátio pelo portal Farm→Courtyard. O antigo
        // portal Farm→Room foi removido para eliminar o teleporte invisível do topo.
        roster.Advance(6 * TimeSpan.TicksPerHour, "farm");
        Assert.Equal("12:00", actor.Schedule.CurrentEntry?.TimeLabel);
        Assert.Equal("courtyard", actor.CurrentAreaId);
        Assert.Equal(new Point(17, 13), actor.CurrentTile);
        Assert.False(actor.Character.Entity.IsActive);

        // 13:00: o segundo trecho usa Courtyard→Room e chega ao alvo autorado da Sala.
        roster.Advance(7 * TimeSpan.TicksPerHour, "farm");
        Assert.Equal("13:00", actor.Schedule.CurrentEntry?.TimeLabel);
        Assert.Equal("room", actor.CurrentAreaId);
        Assert.Equal(new Point(14, 13), actor.CurrentTile);
    }

    [Fact]
    public void ValidatorAllowsNpcWithoutSchedule()
    {
        MapAssets.Definition[] maps = LoadMaps();
        FarmlandCatalog farmland = LoadFarmland();
        const string onlyCourtyard = """
            {"npcs":[{"npcId":"courtyard.greeter","default":[
              {"time":"06:00","commitment":"stay","areaId":"courtyard","tileX":17,"tileY":13,"facing":"down"},
              {"time":"09:00","commitment":"visit","areaId":"courtyard","tileX":10,"tileY":20,"facing":"left"}
            ]}]}
            """;

        IReadOnlyList<NpcScheduleError> errors = NpcScheduleValidator.Validate(
            ReadCatalog(onlyCourtyard), maps, farmland);

        Assert.Empty(errors);
    }

    [Fact]
    public void RosterKeepsLegacyPatrolForNpcWithoutSchedule()
    {
        MapAssets.Definition[] maps = LoadMaps();
        var areas = maps.ToDictionary(map => map.Id, StringComparer.Ordinal);
        PlayerAssets assets = CreateHeadlessPlayerAssets();
        const string onlyCourtyard = """
            {"npcs":[{"npcId":"courtyard.greeter","default":[
              {"time":"06:00","commitment":"stay","areaId":"courtyard","tileX":17,"tileY":13,"facing":"down"},
              {"time":"09:00","commitment":"visit","areaId":"courtyard","tileX":10,"tileY":20,"facing":"left"}
            ]}]}
            """;
        var roster = new NpcRoster(maps, ReadCatalog(onlyCourtyard), assets, interactionRange: 8,
            responseDuration: TimeSpan.FromSeconds(1), resetWorldTicks: 0);
        DemoNpc roomActor = roster.Actors.Single(npc => npc.Id == "room.greeter");
        Vector2 authored = roomActor.Definition.Position;

        Assert.Null(roomActor.Schedule);
        roster.Advance(6 * TimeSpan.TicksPerHour, "room");
        Assert.Equal("room", roomActor.CurrentAreaId);
        Assert.Equal(authored, roomActor.Position);

        var entities = new EntityCollection();
        entities.Add(roomActor.Character.Entity);
        var grid = new DynamicObstacleGrid(areas["room"].Map);
        roomActor.Activate(grid);
        var player = new DemoCharacter("player", new Vector2(0, 0), assets, Color.White);
        WalkUntil(roomActor, player, () => roomActor.Position != authored);
        Assert.Equal("room", roomActor.CurrentAreaId);
    }

    [Fact]
    public void RosterRestoresInactiveNpcAreaAndPreservesSavedPosition()
    {
        MapAssets.Definition[] maps = LoadMaps();
        PlayerAssets assets = CreateHeadlessPlayerAssets();
        var roster = new NpcRoster(maps, LoadCatalog(), assets, interactionRange: 8,
            responseDuration: TimeSpan.FromSeconds(1));
        DemoNpc actor = roster.Actors.Single(npc => npc.Id == "courtyard.greeter");
        var state = new DemoNpc.State(new EntityState("courtyard.greeter", 14 * 16, 13 * 16), 3)
        {
            AreaId = "room",
        };

        // A Sala é a área ativa do save? Não: o Pátio é. O ator salvo fora dela precisa
        // voltar ao mesmo objeto lógico, inativo até a projeção da cena correta.
        roster.RestoreStates([state], "courtyard", 7 * TimeSpan.TicksPerHour);

        Assert.Equal("room", actor.CurrentAreaId);
        Assert.Equal(new Vector2(14 * 16, 13 * 16), actor.Position);
        Assert.False(actor.Character.Entity.IsActive);
        Assert.Equal(2, roster.Actors.Count);
        Assert.Equal(3, actor.CaptureState("courtyard").InteractionCount);
    }

    private static void WalkUntil(DemoNpc actor, DemoCharacter player, Func<bool> condition)
    {
        for (int frame = 0; frame < 4000 && !condition(); frame++)
            actor.Update(TimeSpan.FromSeconds(1.0 / 30.0), player);
        Assert.True(condition(), $"NPC em '{actor.CurrentAreaId}' no tile {actor.CurrentTile} pos {actor.Position}.");
    }

    private static NpcScheduleCatalog LoadCatalog()
    {
        string path = Path.Combine(RepositoryRoot(), "src", "CCChaos.Game", "Data", "schedules.json");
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
        string root = Path.Combine(RepositoryRoot(), "src", "CCChaos.Game");
        PropAssets.Definition propsDefinition;
        using (FileStream stream = File.OpenRead(Path.Combine(root, "Data", "props.json")))
            propsDefinition = PropAssets.ReadDocument(stream);
        Dictionary<string, PropAssets.PropDefinition> props =
            PropAssets.BuildDefinitions(propsDefinition, textureSize: null);

        return
        [
            MapAssets.Definition.Read(TiledMapReader.Load(Path.Combine(root, "Data", "Maps", "Farm.tmj")),
                "Data/Maps/Farm.tmj", 16, PlayerSize, id => props[id]),
            MapAssets.Definition.Read(TiledMapReader.Load(Path.Combine(root, "Data", "Maps", "Courtyard.tmj")),
                "Data/Maps/Courtyard.tmj", 16, PlayerSize, id => props[id]),
            MapAssets.Definition.Read(TiledMapReader.Load(Path.Combine(root, "Data", "Maps", "Room.tmj")),
                "Data/Maps/Room.tmj", 16, PlayerSize, id => props[id]),
        ];
    }

    private static FarmlandCatalog LoadFarmland()
    {
        string path = Path.Combine(RepositoryRoot(), "src", "CCChaos.Game", "Data", "farmland.json");
        using FileStream stream = File.OpenRead(path);
        return FarmlandCatalog.ReadDocument(stream);
    }

    /// <summary>
    /// A geometria de animação é suficiente para os atores sem GraphicsDevice; a textura só é
    /// usada por Draw, que este teste não executa.
    /// </summary>
    internal static PlayerAssets CreateHeadlessPlayerAssets()
    {
        string path = Path.Combine(RepositoryRoot(), "src", "CCChaos.Game", "Data", "player-animation.json");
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

    private static string RepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "CCChaos.sln")))
            directory = directory.Parent;
        return directory?.FullName
            ?? throw new InvalidOperationException("Raiz do repositório não encontrada a partir do diretório de testes.");
    }
}
