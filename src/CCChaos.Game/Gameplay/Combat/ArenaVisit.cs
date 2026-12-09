using CCChaos.Engine.Collision;
using CCChaos.Engine.Combat;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;

namespace CCChaos.Game.Combat;

internal sealed record CombatSaveData
{
    public const int CurrentVersion = 1;
    public required int Version { get; init; }
    public required int PlayerHealth { get; init; }
    public ArenaVisitSaveData? Arena { get; init; }

    public static CombatSaveData Capture(int health, ArenaVisit? visit = null)
    {
        var snapshot = new CombatSaveData
        {
            Version = CurrentVersion,
            PlayerHealth = health,
            Arena = visit?.Capture(),
        };
        snapshot.Validate(visit?.AreaId);
        return snapshot;
    }

    public void Validate(string? areaId)
    {
        if (Version != CurrentVersion || PlayerHealth is < 1 or > PlayerCombatState.MaximumHealth)
            throw new InvalidDataException("Versão ou vida do jogador inválida no estado de combate.");
        if (Arena is not null && Arena.AreaId != areaId)
            throw new InvalidDataException("A expedição salva precisa corresponder à área ativa.");
    }
}

internal sealed record ArenaVisitSaveData
{
    public required string AreaId { get; init; }
    public required ArenaEnemySaveData[] Enemies { get; init; }
    public required ArenaPickupSaveData[] Pickups { get; init; }
}

internal sealed record ArenaEnemySaveData
{
    public required string InstanceId { get; init; }
    public required int Health { get; init; }
    public required bool Defeated { get; init; }
    public required float X { get; init; }
    public required float Y { get; init; }
}

internal sealed record ArenaPickupSaveData
{
    public required string EnemyId { get; init; }
    public required string ItemId { get; init; }
    public required int Quantity { get; init; }
    public required float X { get; init; }
    public required float Y { get; init; }
}

/// <summary>Vida e posição persistem na visita. A IA e suas referências à grade são da cena.</summary>
internal sealed class ArenaEnemyLife(EnemySpawnDefinition spawn, EnemyDefinition definition)
{
    public EnemySpawnDefinition Spawn { get; } = spawn;
    public EnemyDefinition Definition { get; } = definition;
    public HealthState Health { get; } = new(definition.MaximumHealth);
    public Vector2 Position { get; set; } = new(spawn.X, spawn.Y);
    public bool DeathRecorded { get; set; }
    public ArenaPickup? Pickup { get; set; }
}

internal readonly record struct ArenaPickup(string EnemyId, string ItemId, int Quantity, Vector2 Center)
{
    public const int Size = 8;
    public static readonly Vector2 Footprint = new(Size);
    public Vector2 Position => Center - Footprint * 0.5f;
    public CombatBox Bounds => CombatBox.FromPosition(Position, Footprint);
}

internal enum SwordGrantResult { AlreadyOwned, InventoryFull, Granted }

/// <summary>Estado lógico de uma visita, ordenado por ID autorado e sem objetos gráficos.</summary>
internal sealed class ArenaVisit
{
    /// <summary>Área do encontro sintético opt-in; o mesmo mapa Fazenda permanece pacífico no jogo normal.</summary>
    public const string EncounterAreaId = "farm";
    public const string EntryDialogueId = "farm.toolRack";
    public const string SwordOfferDialogueId = "farm.swordOffer";
    private const float PickupReach = 12f;
    private readonly ArenaEnemyLife[] _enemies;
    private readonly Dictionary<string, ArenaEnemyLife> _byId = new(StringComparer.Ordinal);

    public string AreaId => EncounterAreaId;
    public IReadOnlyList<ArenaEnemyLife> Enemies => _enemies;

    public ArenaVisit(EnemyCatalog catalog)
    {
        _enemies = catalog.ForArea(EncounterAreaId)
            .OrderBy(spawn => spawn.Id, StringComparer.Ordinal)
            .Select(spawn => new ArenaEnemyLife(spawn, catalog.GetType(spawn.TypeId))).ToArray();
        foreach (ArenaEnemyLife enemy in _enemies) _byId.Add(enemy.Spawn.Id, enemy);
    }

    public static SwordGrantResult GrantSword(Inventory inventory, ItemCatalog items)
    {
        if (inventory.Count(FarmingItemIds.StarterSword) != 0) return SwordGrantResult.AlreadyOwned;
        if (!inventory.CanAdd(FarmingItemIds.StarterSword, 1, items)) return SwordGrantResult.InventoryFull;
        AddExact(inventory, items, FarmingItemIds.StarterSword, 1);
        return SwordGrantResult.Granted;
    }

    public void RecordDefeat(GreenGel defeated)
    {
        if (!_byId.TryGetValue(defeated.Id, out ArenaEnemyLife? enemy)
            || !ReferenceEquals(enemy, defeated.Life) || !enemy.Health.IsDefeated)
            return;
        if (enemy.DeathRecorded) return;
        enemy.DeathRecorded = true;

        // O executor só chama na transição para zero. A caixa de 8 px cabe dentro da
        // hurtbox que acabou de ser alcançada pelo golpe e respeita o terreno na borda.
        enemy.Pickup = new ArenaPickup(enemy.Spawn.Id, enemy.Definition.RewardItemId,
            enemy.Definition.RewardQuantity, defeated.Hurtbox.Center);
    }

    public int Collect(Vector2 center, ICollisionSource collision, Inventory inventory, ItemCatalog items)
    {
        int collected = 0;
        foreach (ArenaEnemyLife enemy in _enemies)
        {
            if (enemy.Pickup is not ArenaPickup pickup
                || Vector2.DistanceSquared(center, pickup.Center) > PickupReach * PickupReach
                || !CombatActionExecutor.HasLineOfSight(collision, center, pickup.Center)
                || !inventory.CanAdd(pickup.ItemId, pickup.Quantity, items)) continue;
            AddExact(inventory, items, pickup.ItemId, pickup.Quantity);
            enemy.Pickup = null;
            collected += pickup.Quantity;
        }
        return collected;
    }

    private static void AddExact(Inventory inventory, ItemCatalog items, string id, int quantity)
    {
        if (inventory.Add(id, quantity, items) != quantity)
            throw new InvalidOperationException("A capacidade pré-validada do inventário mudou durante a inserção.");
    }

    public ArenaVisitSaveData Capture()
    {
        var enemies = new ArenaEnemySaveData[_enemies.Length];
        var pickups = new List<ArenaPickupSaveData>();
        for (int i = 0; i < _enemies.Length; i++)
        {
            ArenaEnemyLife enemy = _enemies[i];
            enemies[i] = new ArenaEnemySaveData
            {
                InstanceId = enemy.Spawn.Id,
                Health = enemy.Health.CurrentHealth,
                Defeated = enemy.Health.IsDefeated,
                X = enemy.Position.X,
                Y = enemy.Position.Y,
            };
            if (enemy.Pickup is ArenaPickup pickup)
                pickups.Add(new ArenaPickupSaveData
                {
                    EnemyId = pickup.EnemyId,
                    ItemId = pickup.ItemId,
                    Quantity = pickup.Quantity,
                    X = pickup.Center.X,
                    Y = pickup.Center.Y,
                });
        }
        return new ArenaVisitSaveData { AreaId = AreaId, Enemies = enemies, Pickups = pickups.ToArray() };
    }

    public static ArenaVisit Restore(EnemyCatalog catalog, ArenaVisitSaveData? snapshot,
        ICollisionSource collision)
    {
        var visit = new ArenaVisit(catalog);
        if (snapshot is null)
        {
            foreach (ArenaEnemyLife enemy in visit._enemies)
            {
                // Colocações válidas do 19B podiam cobrir o spawn autorado. Para iniciar
                // a visita legada, use a célula válida mais próxima com desempate por linha.
                if (TileCollision.IsBlocked(collision, enemy.Position, enemy.Definition.FootprintSize))
                    enemy.Position = FindFreeSpawn(collision, enemy);
            }
            return visit;
        }
        if (snapshot.AreaId != EncounterAreaId
            || snapshot.Enemies is null || snapshot.Enemies.Length != visit._enemies.Length
            || snapshot.Pickups is null || snapshot.Pickups.Length > visit._enemies.Length)
            throw new InvalidDataException("Área ou número de inimigos e recompensas inválido na expedição.");

        var restored = new HashSet<string>(StringComparer.Ordinal);
        foreach (ArenaEnemySaveData state in snapshot.Enemies)
        {
            if (state?.InstanceId is null || !restored.Add(state.InstanceId)
                || !visit._byId.TryGetValue(state.InstanceId, out ArenaEnemyLife? enemy)
                || state.Health < 0 || state.Health > enemy.Health.MaximumHealth
                || state.Defeated != (state.Health == 0))
                throw new InvalidDataException("Identidade, vida ou derrota inválida na expedição.");
            enemy.Position = new Vector2(state.X, state.Y);
            ValidatePosition(collision, enemy);
            enemy.Health.Restore(state.Health);
            enemy.DeathRecorded = state.Defeated;
        }
        foreach (ArenaPickupSaveData state in snapshot.Pickups)
        {
            if (state?.EnemyId is null || !visit._byId.TryGetValue(state.EnemyId, out ArenaEnemyLife? enemy)
                || !enemy.Health.IsDefeated || enemy.Pickup is not null
                || state.ItemId != enemy.Definition.RewardItemId || state.Quantity != enemy.Definition.RewardQuantity
                || new Vector2(state.X, state.Y) != enemy.Position + enemy.Definition.FootprintSize * 0.5f)
                throw new InvalidDataException("Origem, posição ou conteúdo inválido na recompensa da expedição.");
            enemy.Pickup = new ArenaPickup(state.EnemyId, state.ItemId, state.Quantity, new Vector2(state.X, state.Y));
        }
        return visit;
    }

    private static Vector2 FindFreeSpawn(ICollisionSource collision, ArenaEnemyLife enemy)
    {
        Vector2 best = default;
        float distance = float.PositiveInfinity;
        for (int y = 0; y < collision.PixelSize.Y; y += collision.TileSize.Y)
        {
            for (int x = 0; x < collision.PixelSize.X; x += collision.TileSize.X)
            {
                var position = new Vector2(x, y);
                float candidateDistance = Vector2.DistanceSquared(position, enemy.Position);
                if (candidateDistance >= distance
                    || TileCollision.IsBlocked(collision, position, enemy.Definition.FootprintSize)) continue;
                best = position;
                distance = candidateDistance;
            }
        }
        if (!float.IsFinite(distance))
            throw new InvalidDataException($"Sem ponto inicial livre para '{enemy.Spawn.Id}'.");
        return best;
    }

    private static void ValidatePosition(ICollisionSource collision, ArenaEnemyLife enemy)
    {
        if (!float.IsFinite(enemy.Position.X) || !float.IsFinite(enemy.Position.Y)
            || TileCollision.IsBlocked(collision, enemy.Position, enemy.Definition.FootprintSize))
            throw new InvalidDataException($"Posição inválida para o inimigo '{enemy.Spawn.Id}'.");
    }
}

/// <summary>Reserva os spawns para o jogador, usando a grade dinâmica da cena como base.</summary>
internal sealed class ArenaEnemyCollision : ICollisionSource
{
    private readonly ICollisionSource _collision;
    private readonly HashSet<Point> _safeTiles = [];
    public Point TileSize => _collision.TileSize;
    public Point PixelSize => _collision.PixelSize;

    public ArenaEnemyCollision(ICollisionSource collision, IEnumerable<Vector2> spawns, Vector2 playerSize)
    {
        _collision = collision;
        foreach (Vector2 spawn in spawns)
        {
            for (int y = (int)MathF.Floor(spawn.Y / TileSize.Y); y < (spawn.Y + playerSize.Y) / TileSize.Y; y++)
                for (int x = (int)MathF.Floor(spawn.X / TileSize.X); x < (spawn.X + playerSize.X) / TileSize.X; x++)
                    _safeTiles.Add(new Point(x, y));
        }
    }

    public bool IsSolid(int column, int row) =>
        _safeTiles.Contains(new Point(column, row)) || _collision.IsSolid(column, row);
}
