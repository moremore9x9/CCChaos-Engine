using System.Text.Json;
using System.Text.Json.Nodes;
using CCChaos.Engine.Collision;
using CCChaos.Engine.Combat;
using CCChaos.Engine.Maps;
using CCChaos.Game;
using CCChaos.Game.Combat;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Provas de integração da Fase 19B usando os mesmos executores, catálogo e estado de jogador
/// chamados por DemoScene/DemoGame. Não instancia GraphicsDevice.
/// </summary>
public sealed class CombatEncounterTests
{
    private static readonly Vector2 PlayerSize = new(16, 16);

    private static ItemDefinition Sword() => FarmingTestData.Items().Get(FarmingItemIds.StarterSword);

    private static EnemyDefinition GreenGelType()
    {
        using FileStream stream = File.OpenRead(Path.Combine(FarmingTestData.ContentRoot(),
            "Content", "Data", "enemies.json"));
        return EnemyCatalog.ReadDocument(stream).GetType("green_gel");
    }

    private static void ExecuteSwing(CombatActionExecutor executor, Vector2 origin, Point facing,
        TimeSpan? enemyElapsed = null, GreenGel? enemy = null)
    {
        Assert.True(executor.TryBegin(Sword(), origin, PlayerSize, facing, null));
        Assert.False(executor.Advance(TimeSpan.FromMilliseconds(79)).ActiveWindowTouched);
        CombatUpdateResult active = executor.Advance(TimeSpan.FromMilliseconds(1));
        Assert.True(active.ActiveWindowTouched);
        executor.Advance(TimeSpan.FromMilliseconds(50));
        executor.Advance(TimeSpan.FromMilliseconds(50));
        Assert.True(executor.Advance(TimeSpan.FromMilliseconds(220)).Completed);
        if (enemy is not null && enemyElapsed is TimeSpan elapsed)
            enemy.Update(elapsed, new Vector2(80, 232), lineOfSight: true);
    }

    [Fact]
    public void ArenaAuthoredSpawnStartsSafeAndActivatesOnlyInsideDetection()
    {
        string root = FarmingTestData.ContentRoot();
        PropAssets.Definition propDoc;
        using (FileStream stream = File.OpenRead(Path.Combine(root, "Content", "Data", "props.json")))
            propDoc = PropAssets.ReadDocument(stream);
        Dictionary<string, PropAssets.PropDefinition> props = PropAssets.BuildDefinitions(propDoc, null);
        TileMap map = TiledMapReader.Load(Path.Combine(root, "Content", "Maps", "Farm.tmj"));
        MapAssets.Definition arena = MapAssets.Definition.Read(map, "Content/Maps/Farm.tmj", 16,
            PlayerSize, id => props[id]);
        EnemyCatalog catalog;
        using (FileStream stream = File.OpenRead(Path.Combine(root, "Content", "Data", "enemies.json")))
            catalog = EnemyCatalog.ReadDocument(stream);
        EnemySpawnDefinition spawn = Assert.Single(catalog.ForArea("farm"));
        Assert.Equal("farm.green_gel.demo", spawn.Id);
        var world = new DynamicObstacleGrid(map);
        var enemy = new GreenGel(spawn, catalog.GetType(spawn.TypeId), world);

        Vector2 start = arena.GetSpawn("training") + PlayerSize * 0.5f;
        float distance = MathF.Max(MathF.Abs(start.X - (enemy.Position.X + 8)),
            MathF.Abs(start.Y - (enemy.Position.Y + 8)));
        Assert.True(distance > enemy.Definition.DetectionDistance);
        enemy.Update(TimeSpan.FromMilliseconds(1), start, lineOfSight: true);
        Assert.Equal(GreenGelState.Idle, enemy.State);

        Vector2 near = enemy.Position + new Vector2(-48, 8);
        enemy.Update(TimeSpan.FromMilliseconds(1), near, lineOfSight: true);
        Assert.Equal(GreenGelState.Chase, enemy.State);
    }

    [Fact]
    public void EnemyValidatorRejectsOutOfBoundsBlockedPortalAndDetectionSpawns()
    {
        string root = FarmingTestData.ContentRoot();
        PropAssets.Definition propDoc;
        using (FileStream stream = File.OpenRead(Path.Combine(root, "Content", "Data", "props.json")))
            propDoc = PropAssets.ReadDocument(stream);
        Dictionary<string, PropAssets.PropDefinition> props = PropAssets.BuildDefinitions(propDoc, null);
        TileMap map = TiledMapReader.Load(Path.Combine(root, "Content", "Maps", "Farm.tmj"));
        MapAssets.Definition arena = MapAssets.Definition.Read(map, "Content/Maps/Farm.tmj", 16,
            PlayerSize, id => props[id]);

        EnemyCatalog Mutate(Action<JsonNode> change)
        {
            string json = FarmingTestData.MutateContentFile("Content/Data/enemies.json", change);
            using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(json));
            return EnemyCatalog.ReadDocument(stream);
        }

        EnemyCatalog safe;
        using (FileStream stream = File.OpenRead(Path.Combine(root, "Content", "Data", "enemies.json")))
            safe = EnemyCatalog.ReadDocument(stream);
        Assert.Empty(EnemyValidator.Validate(safe, new[] { arena }, PlayerSize));

        EnemyCatalog outOfBounds = Mutate(node =>
        {
            node["spawns"]![0]!["x"] = arena.Map.PixelSize.X - 8;
            node["spawns"]![0]!["y"] = 100;
        });
        Assert.Contains(EnemyValidator.Validate(outOfBounds, new[] { arena }, PlayerSize),
            error => error.Message.Contains("fora dos limites", StringComparison.Ordinal));

        Point solid = default;
        bool found = false;
        for (int row = 1; row < arena.Map.Height - 1 && !found; row++)
        {
            for (int column = 1; column < arena.Map.Width - 1; column++)
            {
                if (!arena.Map.IsSolid(column, row)) continue;
                solid = new Point(column, row);
                found = true;
                break;
            }
        }
        Assert.True(found, "A Fazenda deve possuir terreno sólido para a prova.");
        EnemyCatalog blocked = Mutate(node =>
        {
            node["spawns"]![0]!["x"] = solid.X * 16;
            node["spawns"]![0]!["y"] = solid.Y * 16;
        });
        Assert.Contains(EnemyValidator.Validate(blocked, new[] { arena }, PlayerSize),
            error => error.Message.Contains("terreno sólido", StringComparison.Ordinal));

        MapAssets.Transition portal = arena.Transitions.First();
        Vector2 portalCenter = portal.Region.Position + portal.Region.Size * 0.5f;
        EnemyCatalog onPortal = Mutate(node =>
        {
            node["spawns"]![0]!["x"] = (int)(portalCenter.X - 8);
            node["spawns"]![0]!["y"] = (int)(portalCenter.Y - 8);
        });
        Assert.Contains(EnemyValidator.Validate(onPortal, new[] { arena }, PlayerSize),
            error => error.Message.Contains("portal", StringComparison.Ordinal));

        Vector2 start = arena.GetSpawn("training");
        EnemyCatalog nearStart = Mutate(node =>
        {
            node["spawns"]![0]!["x"] = (int)start.X + 24;
            node["spawns"]![0]!["y"] = (int)start.Y;
        });
        Assert.Contains(EnemyValidator.Validate(nearStart, new[] { arena }, PlayerSize),
            error => error.Message.Contains("dentro da detecção", StringComparison.Ordinal));
    }

    [Fact]
    public void PlayerGuardBlocksOneFrontalContactButNotRearAndHasCooldown()
    {
        var player = new PlayerCombatState();
        Vector2 center = new(100, 100);
        Assert.False(player.TryStartGuard(new Point(1, 0), eligible: false));

        Assert.True(player.TryStartGuard(new Point(1, 0), eligible: true));
        PlayerContactResult front = player.ResolveContact(5, PlayerCombatState.Defense,
            center + new Vector2(20, 0), center);
        Assert.True(front.GuardBlocked);
        Assert.False(front.Accepted);
        Assert.Equal(100, player.Health.CurrentHealth);
        Assert.False(player.IsGuarding);

        player.Update(TimeSpan.FromMilliseconds(250));
        PlayerContactResult rear = player.ResolveContact(5, PlayerCombatState.Defense,
            center + new Vector2(-20, 0), center);
        Assert.True(rear.Accepted);
        Assert.Equal(95, player.Health.CurrentHealth);
        Assert.True(player.IsInvulnerable);

        PlayerContactResult duringWindow = player.ResolveContact(5, PlayerCombatState.Defense,
            center + new Vector2(20, 0), center);
        Assert.False(duringWindow.Accepted);
        Assert.True(duringWindow.Invulnerable);
        Assert.Equal(95, player.Health.CurrentHealth);

        player.Update(TimeSpan.FromMilliseconds(900));
        Assert.False(player.TryStartGuard(new Point(0, 1), eligible: true));
        player.Update(TimeSpan.FromMilliseconds(350));
        Assert.True(player.TryStartGuard(new Point(0, 1), eligible: true));
        player.Update(TimeSpan.FromMilliseconds(1500));
        Assert.True(player.TryStartGuard(new Point(-1, 0), eligible: true));
    }

    [Fact]
    public void PlayerContactUsesDefenseFloorAndStartsRecoilOppositeTheAttacker()
    {
        var player = new PlayerCombatState();
        Vector2 center = new(100, 100);
        PlayerContactResult result = player.ResolveContact(5, defense: 2,
            center + new Vector2(20, 0), center);

        Assert.True(result.Accepted);
        Assert.Equal(3, result.AppliedDamage);
        Assert.Equal(97, player.Health.CurrentHealth);
        Assert.True(player.IsRecoiling);
        Vector2 moved = player.AdvanceRecoil(center, PlayerSize, new OpenCollision(), TimeSpan.FromMilliseconds(150));
        Assert.True(moved.X < center.X);
    }

    [Fact]
    public void EnemyDetectsChasesLocksWindupLungesAndRecovers()
    {
        var type = GreenGelType();
        var spawn = new EnemySpawnDefinition("arena.test", "farm", type.Id, 32, 32);
        var enemy = new GreenGel(spawn, type, new OpenCollision());

        enemy.Update(TimeSpan.FromMilliseconds(1), new Vector2(88, 40), lineOfSight: true);
        Assert.Equal(GreenGelState.Chase, enemy.State);

        enemy.Update(TimeSpan.FromMilliseconds(1), new Vector2(80, 40), lineOfSight: true);
        Assert.Equal(GreenGelState.Windup, enemy.State);
        Vector2 beforeLunge = enemy.Position;

        enemy.Update(TimeSpan.FromMilliseconds(450), new Vector2(240, 40), lineOfSight: true);
        Assert.Equal(GreenGelState.Lunge, enemy.State);
        enemy.Update(TimeSpan.FromMilliseconds(100), new Vector2(240, 40), lineOfSight: true);
        Assert.Equal(GreenGelState.Lunge, enemy.State);
        Assert.True(enemy.Position.X > beforeLunge.X);
        Assert.True(MathF.Abs(enemy.Position.Y - beforeLunge.Y) < 4f);

        enemy.Update(TimeSpan.FromMilliseconds(220), new Vector2(240, 40), lineOfSight: true);
        Assert.Equal(GreenGelState.Recovery, enemy.State);
    }

    [Fact]
    public void EnemyHitReactionRecoilsBlocksImmediateRepeatAndDeathStopsContact()
    {
        var type = GreenGelType();
        var enemy = new GreenGel(new EnemySpawnDefinition("arena.test", "farm", type.Id, 32, 32),
            type, new OpenCollision());
        Vector2 playerCenter = new(80, 40);

        CombatHitResult first = enemy.ApplyAttack(3, playerCenter);
        Assert.True(first.Accepted);
        Assert.Equal(2, first.AppliedDamage);
        Assert.Equal(22, enemy.Health.CurrentHealth);
        Assert.Equal(GreenGelState.HitReaction, enemy.State);
        Assert.False(enemy.CanDealContact);

        enemy.Update(TimeSpan.FromMilliseconds(120), playerCenter, lineOfSight: true);
        Assert.True(enemy.Position.X < 32f);
        CombatHitResult blocked = enemy.ApplyAttack(3, playerCenter);
        Assert.False(blocked.Accepted);
        Assert.Equal(22, enemy.Health.CurrentHealth);

        enemy.Update(TimeSpan.FromMilliseconds(300), playerCenter, lineOfSight: true);
        Assert.True(enemy.ApplyAttack(3, playerCenter).Accepted);
        Assert.Equal(20, enemy.Health.CurrentHealth);
    }

    [Fact]
    public void TwelveSwordHitsOfTwoDefeatCatalogEnemyAndThirteenthIsIgnored()
    {
        var world = new OpenCollision(width: 48, height: 32);
        world.SetSolid(new Point(21, 14));
        var type = GreenGelType();
        var enemy = new GreenGel(new EnemySpawnDefinition("farm.green_gel.demo", "farm", type.Id,
            320, 224), type, world);
        var executor = new CombatActionExecutor(world, [enemy]);
        var origin = new Vector2(288, 224);

        for (int hit = 1; hit <= 12; hit++)
        {
            Assert.True(executor.TryBegin(Sword(), origin, PlayerSize, new Point(1, 0), null));
            Assert.False(executor.Advance(TimeSpan.FromMilliseconds(79)).ActiveWindowTouched);
            CombatUpdateResult active = executor.Advance(TimeSpan.FromMilliseconds(1));
            Assert.True(active.Hit);
            Assert.Equal(2, active.AppliedDamage);
            executor.Advance(TimeSpan.FromMilliseconds(320));
            Assert.Equal(24 - hit * 2, enemy.Health.CurrentHealth);
            enemy.Update(TimeSpan.FromMilliseconds(400), new Vector2(296, 232), lineOfSight: true);
        }

        Assert.True(enemy.IsDefeated);
        var recreated = new GreenGel(new EnemySpawnDefinition("farm.green_gel.demo", "farm", type.Id,
            320, 224), type, world);
        Assert.Equal(24, recreated.Health.CurrentHealth);
        Assert.True(executor.TryBegin(Sword(), origin, PlayerSize, new Point(1, 0), null));
        executor.Advance(TimeSpan.FromMilliseconds(80));
        CombatUpdateResult noPosthumous = executor.Advance(TimeSpan.FromMilliseconds(1));
        Assert.False(noPosthumous.Hit);
        Assert.Equal(0, enemy.Health.CurrentHealth);
    }

    [Fact]
    public void FrontalSwingHitsTwoDistinctTargetsOnceAndWallStopsAThird()
    {
        var world = new OpenCollision(width: 48, height: 32);
        var first = new TestTarget("target.a", new Vector2(124, 96), 24, 1);
        var second = new TestTarget("target.b", new Vector2(124, 112), 24, 1);
        var executor = new CombatActionExecutor(world, [first, second]);
        Vector2 origin = new(100, 100);

        Assert.True(executor.TryBegin(Sword(), origin, PlayerSize, new Point(1, 0), null));
        Assert.False(executor.Advance(TimeSpan.FromMilliseconds(79)).ActiveWindowTouched);
        CombatUpdateResult active = executor.Advance(TimeSpan.FromMilliseconds(1));
        Assert.True(active.Hit);
        Assert.Equal(4, active.AppliedDamage);
        Assert.Equal(22, first.Health.CurrentHealth);
        Assert.Equal(22, second.Health.CurrentHealth);
        Assert.False(executor.Advance(TimeSpan.FromMilliseconds(40)).Hit);
        executor.Cancel();

        var behindWall = new TestTarget("target.wall", new Vector2(132, 96), 24, 1);
        world.SetSolid(new Point(7, 6));
        var blocked = new CombatActionExecutor(world, [behindWall]);
        Assert.True(blocked.TryBegin(Sword(), new Vector2(96, 96), PlayerSize, new Point(1, 0), null));
        blocked.Advance(TimeSpan.FromMilliseconds(79));
        CombatUpdateResult noHit = blocked.Advance(TimeSpan.FromMilliseconds(1));
        Assert.False(noHit.Hit);
        Assert.Equal(24, behindWall.Health.CurrentHealth);
    }

    [Fact]
    public void PlayerHealthBarGeometryFitsAtSupportedScalesWithoutHotbarOverlap()
    {
        foreach (Point size in new[] { new Point(320, 180), new Point(480, 270), new Point(720, 405) })
        {
            DemoHudLayout hud = DemoHudLayout.Create(size);
            Rectangle health = hud.PlayerHealthBounds;
            Rectangle energy = hud.PlayerEnergyBounds;
            Assert.False(health.Intersects(hud.HotbarBounds));
            Assert.False(energy.Intersects(hud.HotbarBounds));
            Assert.True(health.Left >= hud.LogicalBounds.Left);
            Assert.True(health.Right <= hud.LogicalBounds.Right);
            Assert.True(health.Top >= hud.LogicalBounds.Top);
            Assert.True(health.Bottom <= hud.LogicalBounds.Bottom);
            Assert.True(energy.Left >= hud.LogicalBounds.Left);
            Assert.True(energy.Right <= hud.LogicalBounds.Right);
            Assert.True(energy.Top >= hud.LogicalBounds.Top);
            Assert.True(energy.Bottom <= hud.LogicalBounds.Bottom);
            Assert.Equal(DemoHudLayout.PlayerMeterWidth, health.Width);
            Assert.Equal(DemoHudLayout.PlayerHealthMeterHeight, health.Height);
            Assert.Equal(DemoHudLayout.PlayerMeterWidth, energy.Width);
            Assert.Equal(DemoHudLayout.PlayerEnergyMeterHeight, energy.Height);
            Assert.Equal(energy.Bottom, health.Bottom);
            Assert.Equal(DemoHudLayout.PlayerMeterGap, energy.Left - health.Right);
            Assert.Equal(hud.LogicalBounds.Right - DemoHudLayout.EdgeMargin, energy.Right);
        }
    }

    [Fact]
    public void ClearTransientPreservesLivingHealthAndConfirmedRestoreOnlyFillsIt()
    {
        var player = new PlayerCombatState();
        Vector2 center = new(50, 50);
        Assert.True(player.ResolveContact(5, 0, center + new Vector2(20, 0), center).Accepted);
        Assert.Equal(95, player.Health.CurrentHealth);
        player.ClearTransient();
        Assert.Equal(95, player.Health.CurrentHealth);
        Assert.False(player.IsRecoiling);
        Assert.False(player.IsGuarding);
        player.RestoreFull();
        Assert.Equal(PlayerCombatState.MaximumHealth, player.Health.CurrentHealth);
    }

    [Fact]
    public void EnemyCatalogRejectsInvalidRangesAndMissingReferences()
    {
        string badRange = FarmingTestData.MutateContentFile("Content/Data/enemies.json", node =>
            node["types"]![0]!["lostDistance"] = 32);
        using (var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(badRange)))
            Assert.Throws<JsonException>(() => EnemyCatalog.ReadDocument(stream));

        string missingType = FarmingTestData.MutateContentFile("Content/Data/enemies.json", node =>
            node["spawns"]![0]!["typeId"] = "missing");
        using (var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(missingType)))
            Assert.Throws<JsonException>(() => EnemyCatalog.ReadDocument(stream));
    }

    private sealed class TestTarget : ICombatTarget
    {
        public TestTarget(string id, Vector2 position, int health, int defense)
        {
            Id = id;
            Position = position;
            Defense = defense;
            Health = new HealthState(health);
        }

        public string Id { get; }
        public string DisplayName => Id;
        public bool IsDefeated => Health.IsDefeated;
        public int Defense { get; }
        public HealthState Health { get; }
        public Vector2 Position { get; }
        public CombatBox Hurtbox => CombatBox.FromPosition(Position, PlayerSize);

        public CombatHitResult ApplyAttack(int damage, Vector2 impactOrigin)
        {
            int applied = Math.Max(1, damage - Defense);
            DamageResult result = Health.ApplyDamage(applied);
            return new CombatHitResult(result.Accepted, !result.Accepted, result.AppliedDamage,
                result.RemainingHealth, Health.MaximumHealth, result.DefeatedNow);
        }
    }

    private sealed class OpenCollision : ICollisionSource
    {
        private readonly HashSet<Point> _solid = [];

        public OpenCollision(int width = 40, int height = 32)
        {
            PixelSize = new Point(width * 16, height * 16);
        }

        public Point TileSize => new(16, 16);
        public Point PixelSize { get; }
        public void SetSolid(Point tile) => _solid.Add(tile);
        public bool IsSolid(int column, int row) => _solid.Contains(new Point(column, row));
    }
}
