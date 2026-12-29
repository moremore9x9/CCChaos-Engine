using CCChaos.Engine.Collision;
using CCChaos.Engine.Combat;
using CCChaos.Engine.Entities;
using CCChaos.Engine.Simulation;
using CCChaos.Engine.World;
using CCChaos.Game.Calendar;
using CCChaos.Game.Persistence;
using CCChaos.Game.Combat;
using CCChaos.Game.Containers;
using System.Text.Json;
using System.Text.Json.Serialization;
using CCChaos.Game.Farming;
using CCChaos.Game.Farming.FruitTrees;
using CCChaos.Game.Farming.Greenhouse;
using CCChaos.Game.Economy;
using CCChaos.Game.Fishing;
using CCChaos.Game.Foraging;
using CCChaos.Game.Resources;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

// O slot captura a área ativa e o estado persistente das áreas modificadas.
internal sealed record DemoSaveData
{
    public const long SimulationRateNumerator = 600;
    public const long SimulationRateDenominator = 7;

    /// <summary>Versão do contrato de calendário embutida no save principal; não é a versão do envelope.</summary>
    public const int CurrentCalendarVersion = 1;

    /// <summary>Revisão global dos mapas autorados usada pelo formato atual; ausente em saves reconhecidos como legado.</summary>
    public const string CurrentContentRevision = "phase32-1";

    /// <summary>Revisão imediatamente anterior, ainda com a casa no layout 32×22.</summary>
    public const string PreviousContentRevision = "phase29-2";

    /// <summary>Revisão anterior à redução da casa, com o viajante e sem o comerciante itinerante como NPC.</summary>
    public const string TravelerOnlyContentRevision = "phase29-1";

    /// <summary>Revisão anterior aos dois NPCs adicionados na Fase 29.</summary>
    public const string EarlierContentRevision = "phase25-1";

    public required string AreaId { get; init; }
    public required EntityState Player { get; init; }
    public required DemoNpc.State[] Npcs { get; init; }
    public required DemoAudioSettings Audio { get; init; }
    public AreaSaveData[]? Areas { get; init; } = [];
    public SimulationClockState WorldTime { get; init; } =
        new(0, 0, SimulationRateNumerator, SimulationRateDenominator);

    /// <summary>Versão 0 representa saves contínuos anteriores ao calendário 06:00–26:00.</summary>
    public int CalendarVersion { get; init; }

    /// <summary>Estado de farming embutido; saves anteriores ao 17B não possuem este campo.</summary>
    public FarmingStateSaveData? Farming { get; init; }

    /// <summary>Estado persistente da estufa; ausente em saves anteriores à Fase 28.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public GreenhouseSaveData? Greenhouse { get; init; }

    /// <summary>Árvores frutíferas persistidas; ausente em saves anteriores à Fase 28.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public FruitTreesSaveData? FruitTrees { get; init; }

    /// <summary>
    /// Estado dos recursos conversíveis; saves anteriores ao 18C não possuem este campo e
    /// restauram todas as instâncias no estado autoral intacto.
    /// </summary>
    public ResourceSaveData? Resources { get; init; }

    /// <summary>Marcador de conteúdo/mapa; ausente em saves anteriores à Fase 25.</summary>
    public string? ContentRevision { get; init; }

    /// <summary>Baús persistidos por ID. Ausente só é aceitável em save legado reconhecido.</summary>
    public ChestCollectionSaveData? Chests { get; init; }

    private readonly WalletSaveData? _wallet;

    /// <summary>Carteira persistida; ausência é save legado e restaura o ouro inicial. Nulo explícito é inválido.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public WalletSaveData? Wallet
    {
        get => _wallet;
        init => _wallet = value ?? throw new JsonException("O estado da carteira presente não pode ser nulo.");
    }

    private readonly ShippingBinSaveData? _shippingBin;

    /// <summary>Caixa de remessa persistida; ausência restaura uma caixa vazia. Nulo explícito é inválido.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ShippingBinSaveData? ShippingBin
    {
        get => _shippingBin;
        init => _shippingBin = value ?? throw new JsonException("O estado da remessa presente não pode ser nulo.");
    }

    private readonly ShippingSummarySaveData? _shippingSummary;

    /// <summary>Resumo da última remessa paga, exibido ao despertar até ser dispensado.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ShippingSummarySaveData? ShippingSummary
    {
        get => _shippingSummary;
        init => _shippingSummary = value ?? throw new JsonException("O resumo da remessa presente não pode ser nulo.");
    }

    private readonly CommerceStateSaveData? _commerce;

    /// <summary>Estado comercial persistido; ausência indica save anterior à Fase 29 e restaura o estado inicial do dia.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CommerceStateSaveData? Commerce
    {
        get => _commerce;
        init => _commerce = value ?? throw new JsonException("O estado comercial presente não pode ser nulo.");
    }

    private readonly FishingSaveData? _fishing;

    /// <summary>Estado de pesca persistido; ausência indica save anterior à Fase 30 e restaura registros/covos vazios.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public FishingSaveData? Fishing
    {
        get => _fishing;
        init => _fishing = value ?? throw new JsonException("O estado de pesca presente não pode ser nulo.");
    }

    private readonly ForagingSaveData? _foraging;

    /// <summary>Estado ecológico persistido; ausência indica save anterior à Fase 31 e restaura sessão inicial segura.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ForagingSaveData? Foraging
    {
        get => _foraging;
        init => _foraging = value ?? throw new JsonException("O estado de forragem presente não pode ser nulo.");
    }

    private readonly DroppedItemsSaveData? _droppedItems;

    /// <summary>Itens largados no chão; ausência em saves anteriores equivale a uma coleção vazia.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DroppedItemsSaveData? DroppedItems
    {
        get => _droppedItems;
        init => _droppedItems = value ?? throw new JsonException("O estado de itens no chão presente não pode ser nulo.");
    }

    private readonly PlayerProfile? _profile;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PlayerProfile? Profile
    {
        get => _profile;
        init => _profile = value ?? throw new JsonException("O perfil presente não pode ser nulo.");
    }

    private readonly ValleyWeather? _weather;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ValleyWeather? Weather
    {
        get => _weather;
        init => _weather = value ?? throw new JsonException("O clima presente não pode ser nulo.");
    }

    private readonly CombatSaveData? _combat;

    /// <summary>A ausência é legado. Um campo explicitamente nulo é um save inválido.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CombatSaveData? Combat
    {
        get => _combat;
        init => _combat = value ?? throw new JsonException("O estado de combate presente não pode ser nulo.");
    }

    private readonly EnergySaveData? _energy;

    /// <summary>A ausência é legado; energia explícita inválida impede a publicação do save.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public EnergySaveData? Energy
    {
        get => _energy;
        init => _energy = value ?? throw new JsonException("O estado de energia presente não pode ser nulo.");
    }

    internal int SavedPlayerHealth => Combat?.PlayerHealth ?? PlayerCombatState.MaximumHealth;

    /// <summary>Save legado sem energia começa com 270/270 e sem exaustão.</summary>
    internal float SavedPlayerEnergy => Energy?.Current ?? PlayerEnergyState.StartingMaximumEnergy;
    internal float SavedPlayerMaximumEnergy => Energy?.Maximum ?? PlayerEnergyState.StartingMaximumEnergy;
    internal bool SavedPlayerExhausted => Energy?.IsExhausted ?? false;

    /// <summary>
    /// Migra uma única vez o horário contínuo legado para a janela jogável, preservando o dia e o
    /// dia processado pelo farming. O save sem farming permanece versão 0 para continuar tolerante.
    /// </summary>
    internal DemoSaveData MigrateCalendar()
    {
        if (CalendarVersion >= CurrentCalendarVersion) return this;
        if (CalendarVersion != 0)
            throw new InvalidDataException($"Versão de calendário desconhecida: {CalendarVersion}.");
        if (WorldTime.WorldTicks < 0) return this;

        long migratedTicks = GameCalendar.ClampToPlayable(WorldTime.WorldTicks);
        AreaSaveData[]? migratedAreas = null;
        if (Areas is not null)
        {
            migratedAreas = new AreaSaveData[Areas.Length];
            for (int index = 0; index < Areas.Length; index++)
            {
                AreaSaveData? area = Areas[index];
                migratedAreas[index] = area is null || area.LastProcessedWorldTicks <= migratedTicks
                    ? area!
                    : area with { LastProcessedWorldTicks = migratedTicks };
            }
        }

        return this with
        {
            CalendarVersion = Farming is null ? 0 : CurrentCalendarVersion,
            WorldTime = WorldTime with { WorldTicks = migratedTicks },
            Areas = migratedAreas ?? Areas,
        };
    }

    /// <summary>
    /// Reconcilia um save anterior à revisão de conteúdo. Áreas de teste aposentadas usam o
    /// spawn seguro do destino; atores e recursos sem correspondência autoral são retirados,
    /// mas inventário, relógio, clima, farming e progresso independentes são preservados.
    /// Um save do formato atual não passa por esta rota.
    /// </summary>
    internal DemoSaveData MigrateLegacyContent(IReadOnlyList<MapAssets.Definition> maps,
        ResourceCatalog? resources = null, Vector2? playerSize = null,
        Func<string, PropAssets.PropDefinition>? getProp = null)
    {
        ArgumentNullException.ThrowIfNull(maps);
        if (!SaveMigrationGuard.IsLegacyRevision(ContentRevision)) return this;

        var byId = maps.ToDictionary(map => map.Id, StringComparer.Ordinal);
        string targetAreaId = AreaId switch
        {
            "courtyard" => "farm",
            "arena" => "farm",
            "room" => "farmhouse",
            _ => AreaId,
        };
        if (!byId.TryGetValue(targetAreaId, out MapAssets.Definition? targetArea))
            throw new InvalidDataException($"Save legado aponta para área desconhecida: '{AreaId}'.");
        bool moved = !string.Equals(targetAreaId, AreaId, StringComparison.Ordinal);
        Vector2 position = moved
            ? targetArea.GetSpawn("start")
            : new Vector2(Player.X, Player.Y);

        var knownNpcs = maps.SelectMany(map => map.Npcs).ToDictionary(npc => npc.Id, StringComparer.Ordinal);
        var npcStates = Npcs
            .Where(state => state?.Entity is not null && knownNpcs.ContainsKey(state.Entity.Id))
            .Select(state => state.AreaId is "courtyard" or "arena" or "room"
                ? state with { AreaId = state.AreaId == "room" ? "farmhouse" : "farm" }
                : state)
            .ToList();
        var present = npcStates.Select(state => state.Entity.Id).ToHashSet(StringComparer.Ordinal);
        foreach (MapAssets.NpcDefinition npc in targetArea.Npcs)
        {
            if (!present.Add(npc.Id)) continue;
            npcStates.Add(new DemoNpc.State(
                new EntityState(npc.Id, npc.Position.X, npc.Position.Y), 0) { AreaId = targetAreaId });
        }

        AreaSaveData[]? migratedAreas = null;
        if (Areas is not null)
        {
            var mappedAreas = new List<AreaSaveData>();
            foreach (AreaSaveData? area in Areas)
            {
                if (area is null) continue;
                string areaId = area.AreaId switch
                {
                    "courtyard" or "arena" => "farm",
                    "room" => "farmhouse",
                    _ => area.AreaId,
                };
                if (!byId.ContainsKey(areaId)) continue;
                if (!string.Equals(areaId, area.AreaId, StringComparison.Ordinal)
                    && area.PlacedObjects.Length > 0)
                    throw new InvalidDataException(
                        $"O save legado contém objetos posicionados na área aposentada '{area.AreaId}'; "
                        + "preserve o arquivo original e remova-os antes de migrar.");
                AreaSaveData target = area with { AreaId = areaId };
                int existing = mappedAreas.FindIndex(candidate => candidate.AreaId == areaId);
                if (existing < 0) mappedAreas.Add(target);
                else if (target.LastProcessedWorldTicks > mappedAreas[existing].LastProcessedWorldTicks)
                    mappedAreas[existing] = mappedAreas[existing] with
                    {
                        LastProcessedWorldTicks = target.LastProcessedWorldTicks,
                    };
            }
            migratedAreas = mappedAreas.ToArray();
        }

        ResourceSaveData? migratedResources = null;
        if (Resources is not null && resources is not null)
        {
            migratedResources = new ResourceSaveData
            {
                Instances = Resources.Instances
                    .Where(instance => instance is not null
                        && resources.TryGetInstance(instance.InstanceId, out ResourceInstanceDefinition? definition)
                        && definition is not null
                        && string.Equals(definition.AreaId, instance.AreaId, StringComparison.Ordinal))
                    .ToArray(),
            };
        }

        DemoSaveData migrated = this with
        {
            AreaId = targetAreaId,
            Player = moved ? new EntityState(Player.Id, position.X, position.Y) : Player,
            Npcs = npcStates.ToArray(),
            Areas = migratedAreas ?? Areas,
            Resources = migratedResources ?? Resources,
            ContentRevision = CurrentContentRevision,
        };
        return migrated.ReconcileFarmhouseLayout(maps, playerSize, getProp);
    }

    /// <summary>
    /// Reconcilia saves das revisões anteriores com os NPCs autorados introduzidos depois e com
    /// o layout compacto da casa. `phase25-1` recebe `farm.traveler` e `farm.itinerant`;
    /// `phase29-1` recebe apenas `farm.itinerant`; `phase29-2` não recebe NPCs novos e apenas
    /// reconcilia a casa. Posições inválidas no interior e objetos colocados antigos são
    /// reconciliados antes da validação estrita.
    /// </summary>
    internal DemoSaveData MigrateContentRevision(IReadOnlyList<MapAssets.Definition> maps,
        Vector2? playerSize = null, Func<string, PropAssets.PropDefinition>? getProp = null)
    {
        ArgumentNullException.ThrowIfNull(maps);
        bool fromEarlier = string.Equals(ContentRevision, EarlierContentRevision, StringComparison.Ordinal);
        bool fromTravelerOnly = string.Equals(ContentRevision, TravelerOnlyContentRevision, StringComparison.Ordinal);
        bool fromPrevious = string.Equals(ContentRevision, PreviousContentRevision, StringComparison.Ordinal);
        if (!fromEarlier && !fromTravelerOnly && !fromPrevious) return this;
        ArgumentNullException.ThrowIfNull(Npcs);

        var npcStates = Npcs.ToList();
        if (fromEarlier || fromTravelerOnly)
        {
            HashSet<string> additions = fromEarlier
                ? new(StringComparer.Ordinal) { "farm.traveler", "farm.itinerant" }
                : new(StringComparer.Ordinal) { "farm.itinerant" };
            var present = new HashSet<string>(StringComparer.Ordinal);
            foreach (DemoNpc.State state in npcStates)
            {
                if (state?.Entity is not null) present.Add(state.Entity.Id);
            }
            foreach (MapAssets.Definition map in maps)
            {
                foreach (MapAssets.NpcDefinition npc in map.Npcs)
                {
                    if (!additions.Contains(npc.Id) || !present.Add(npc.Id)) continue;
                    npcStates.Add(new DemoNpc.State(
                        new EntityState(npc.Id, npc.Position.X, npc.Position.Y), 0) { AreaId = map.Id });
                }
            }
        }
        DemoSaveData migrated = this with { Npcs = npcStates.ToArray(), ContentRevision = CurrentContentRevision };
        return migrated.ReconcileFarmhouseLayout(maps, playerSize, getProp);
    }

    private DemoSaveData ReconcileFarmhouseLayout(IReadOnlyList<MapAssets.Definition> maps,
        Vector2? playerSize, Func<string, PropAssets.PropDefinition>? getProp)
    {
        MapAssets.Definition? farmhouse = null;
        foreach (MapAssets.Definition map in maps)
        {
            if (string.Equals(map.Id, "farmhouse", StringComparison.Ordinal))
            {
                farmhouse = map;
                break;
            }
        }
        if (farmhouse is null) return this;

        Vector2 size = playerSize ?? new Vector2(16f, 16f);
        Vector2 safe = farmhouse.GetSpawn("start");
        EntityState player = Player;
        Vector2 playerPosition = new(player.X, player.Y);
        if (string.Equals(AreaId, "farmhouse", StringComparison.Ordinal)
            && IsInvalidActorPosition(farmhouse, playerPosition, size))
        {
            player = new EntityState(Player.Id, safe.X, safe.Y);
            playerPosition = safe;
        }

        DemoNpc.State[] npcs = Npcs;
        bool npcChanged = false;
        for (int index = 0; index < Npcs.Length; index++)
        {
            DemoNpc.State state = Npcs[index];
            if (state?.Entity is null) continue;
            string stateAreaId = state.AreaId ?? AreaId;
            if (!string.Equals(stateAreaId, "farmhouse", StringComparison.Ordinal)) continue;
            if (!IsInvalidActorPosition(farmhouse, new Vector2(state.Entity.X, state.Entity.Y), size)) continue;
            npcs[index] = state with { Entity = new EntityState(state.Entity.Id, safe.X, safe.Y) };
            npcChanged = true;
        }

        AreaSaveData[]? areas = Areas;
        if (Areas is not null)
        {
            bool playerInFarmhouse = string.Equals(AreaId, "farmhouse", StringComparison.Ordinal);
            bool areasChanged = false;
            var reconciledAreas = new AreaSaveData[Areas.Length];
            for (int index = 0; index < Areas.Length; index++)
            {
                AreaSaveData area = Areas[index];
                if (area is null
                    || !string.Equals(area.AreaId, "farmhouse", StringComparison.Ordinal)
                    || area.PlacedObjects.Length == 0)
                {
                    reconciledAreas[index] = area!;
                    continue;
                }
                PlacedObjectState[] objects = ReconcilePlacedObjects(area, farmhouse,
                    playerInFarmhouse, playerPosition, size, getProp);
                if (!ReferenceEquals(objects, area.PlacedObjects))
                {
                    reconciledAreas[index] = area with { PlacedObjects = objects };
                    areasChanged = true;
                }
                else
                {
                    reconciledAreas[index] = area;
                }
            }
            if (areasChanged) areas = reconciledAreas;
        }

        if (ReferenceEquals(player, Player) && !npcChanged && ReferenceEquals(areas, Areas)) return this;
        return this with { Player = player, Npcs = npcs, Areas = areas };
    }

    private static bool IsInvalidActorPosition(MapAssets.Definition map, Vector2 position, Vector2 size) =>
        TileCollision.IsBlocked(map.Map, position, size)
        || map.Transitions.Any(transition => transition.Region.Intersects(position, size));

    private static PlacedObjectState[] ReconcilePlacedObjects(AreaSaveData area, MapAssets.Definition farmhouse,
        bool playerInFarmhouse, Vector2 playerPosition, Vector2 playerSize,
        Func<string, PropAssets.PropDefinition>? getProp)
    {
        PlacedObjectState[] objects = area.PlacedObjects;
        int count = objects.Length;
        var footprints = new (int Width, int Height)[count];
        var kept = new bool[count];
        var occupied = new HashSet<Point>();
        for (int index = 0; index < count; index++)
        {
            PlacedObjectState obj = objects[index];
            footprints[index] = ResolveFootprint(obj.DefinitionId, farmhouse, getProp);
            if (!IsValidPlacement(farmhouse, obj.TileX, obj.TileY, footprints[index].Width,
                footprints[index].Height, occupied, playerInFarmhouse, playerPosition, playerSize))
                continue;
            kept[index] = true;
            Reserve(occupied, obj.TileX, obj.TileY, footprints[index].Width, footprints[index].Height);
        }

        var result = new PlacedObjectState[count];
        bool changed = false;
        for (int index = 0; index < count; index++)
        {
            PlacedObjectState obj = objects[index];
            if (kept[index])
            {
                result[index] = obj;
                continue;
            }
            (int width, int height) = footprints[index];
            bool found = false;
            for (int tileY = 0; tileY <= farmhouse.Map.Height - height && !found; tileY++)
            {
                for (int tileX = 0; tileX <= farmhouse.Map.Width - width && !found; tileX++)
                {
                    if (!IsValidPlacement(farmhouse, tileX, tileY, width, height, occupied,
                        playerInFarmhouse, playerPosition, playerSize))
                        continue;
                    result[index] = obj with { TileX = tileX, TileY = tileY };
                    Reserve(occupied, tileX, tileY, width, height);
                    changed = true;
                    found = true;
                }
            }
            if (!found)
                throw new InvalidDataException(
                    $"Não há espaço livre no mapa 'farmhouse' para realocar o objeto salvo '{obj.Id}'.");
        }
        return changed ? result : objects;
    }

    private static (int Width, int Height) ResolveFootprint(string definitionId, MapAssets.Definition map,
        Func<string, PropAssets.PropDefinition>? getProp)
    {
        Point tileSize = map.Map.TileSize;
        Vector2 footprint;
        if (PlaceableCatalog.TryGetByPlacedId(definitionId, out PlaceableDefinition? placeable)
            && placeable is not null)
        {
            footprint = new Vector2(placeable.FootprintTiles.X * tileSize.X,
                placeable.FootprintTiles.Y * tileSize.Y);
        }
        else if (getProp is not null)
        {
            footprint = getProp(definitionId).FootprintSize;
        }
        else
        {
            footprint = new Vector2(tileSize.X, tileSize.Y);
        }
        return (Math.Max(1, (int)(footprint.X / tileSize.X)),
            Math.Max(1, (int)(footprint.Y / tileSize.Y)));
    }

    private static bool IsValidPlacement(MapAssets.Definition map, int tileX, int tileY, int tilesX, int tilesY,
        HashSet<Point> occupied, bool playerInFarmhouse, Vector2 playerPosition, Vector2 playerSize)
    {
        if (tileX < 0 || tileY < 0
            || tileX > map.Map.Width - tilesX || tileY > map.Map.Height - tilesY)
            return false;
        for (int dy = 0; dy < tilesY; dy++)
        {
            for (int dx = 0; dx < tilesX; dx++)
            {
                int cellX = tileX + dx;
                int cellY = tileY + dy;
                if (occupied.Contains(new Point(cellX, cellY)) || map.Map.IsSolid(cellX, cellY))
                    return false;
            }
        }
        Point tileSize = map.Map.TileSize;
        var objectRect = new Rectangle(tileX * tileSize.X, tileY * tileSize.Y,
            tilesX * tileSize.X, tilesY * tileSize.Y);
        Vector2 objectPosition = new(objectRect.X, objectRect.Y);
        Vector2 objectSize = new(objectRect.Width, objectRect.Height);
        foreach (MapAssets.Transition transition in map.Transitions)
        {
            if (transition.Region.Intersects(objectPosition, objectSize)) return false;
        }
        foreach (Vector2 spawn in map.Spawns.Values)
        {
            var spawnRect = new Rectangle((int)spawn.X, (int)spawn.Y, tileSize.X, tileSize.Y);
            if (objectRect.Intersects(spawnRect)) return false;
        }
        if (playerInFarmhouse
            && CombatBox.FromPosition(playerPosition, playerSize)
                .Intersects(CombatBox.FromPosition(objectPosition, objectSize)))
            return false;
        return true;
    }

    private static void Reserve(HashSet<Point> occupied, int tileX, int tileY, int tilesX, int tilesY)
    {
        for (int dy = 0; dy < tilesY; dy++)
        {
            for (int dx = 0; dx < tilesX; dx++)
                occupied.Add(new Point(tileX + dx, tileY + dy));
        }
    }

    public int Validate(MapAssets[] maps, Vector2 playerSize, PropAssets propAssets, SimulationClock clock,
        FarmlandCatalog? farmland = null, ResourceCatalog? resources = null)
    {
        return Validate(maps, playerSize, propAssets, clock, farmland, resources,
            out _);
    }

    internal int Validate(MapAssets[] maps, Vector2 playerSize, PropAssets propAssets, SimulationClock clock,
        FarmlandCatalog? farmland, ResourceCatalog? resources, out ResourceSession? restoredResources)
    {
        ArgumentNullException.ThrowIfNull(maps);
        ArgumentNullException.ThrowIfNull(propAssets);
        var definitions = new MapAssets.Definition[maps.Length];
        for (int i = 0; i < maps.Length; i++)
        {
            ArgumentNullException.ThrowIfNull(maps[i]);
            definitions[i] = maps[i].Data;
        }
        return Validate(definitions, playerSize, propAssets.Get, clock, farmland, resources,
            out restoredResources);
    }

    /// <summary>
    /// Variante usada por testes e validações headless que já resolveram as definições sem textura.
    /// O delegado deve lançar para IDs desconhecidos, como <see cref="PropAssets.Get"/>.
    /// </summary>
    internal int Validate(IReadOnlyList<MapAssets.Definition> maps, Vector2 playerSize,
        Func<string, PropAssets.PropDefinition> getProp, SimulationClock clock,
        FarmlandCatalog? farmland = null, ResourceCatalog? resources = null)
    {
        return Validate(maps, playerSize, getProp, clock, farmland, resources, out _);
    }

    internal int Validate(IReadOnlyList<MapAssets.Definition> maps, Vector2 playerSize,
        Func<string, PropAssets.PropDefinition> getProp, SimulationClock clock,
        FarmlandCatalog? farmland, ResourceCatalog? resources, out ResourceSession? restoredResources)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(AreaId);
        Combat?.Validate(AreaId);
        Energy?.Validate();
        Wallet?.Validate();
        ShippingBin?.ValidateStructure();
        ShippingSummary?.ValidateStructure();
        Commerce?.ValidateStructure();
        Fishing?.ValidateStructure();
        Foraging?.ValidateStructure();
        Profile?.Validate();
        ArgumentNullException.ThrowIfNull(maps);
        DroppedItemCollection.ValidateSaveStructure(DroppedItems, maps);
        ArgumentNullException.ThrowIfNull(Player);
        ArgumentNullException.ThrowIfNull(Npcs);
        ArgumentNullException.ThrowIfNull(Audio);
        ArgumentNullException.ThrowIfNull(getProp);
        ArgumentNullException.ThrowIfNull(clock);
        restoredResources = null;
        if (resources is not null)
        {
            // A validação usa o estado restaurado, não o catálogo autoral: uma árvore removida
            // não pode bloquear o jogador nem um objeto salvo na antiga célula do tronco.
            restoredResources = ResourceSession.Restore(resources, Resources);
        }
        else if (Resources is not null)
        {
            throw new InvalidDataException(
                "O save contém estado de recursos, mas nenhum catálogo foi fornecido para validá-lo.");
        }
        ValidateCalendarState();
        Weather?.Validate(GameCalendar.DayIndex(WorldTime.WorldTicks));
        ValidateTemporalState(clock);
        Audio.Validate();
        int index = -1;
        for (int i = 0; i < maps.Count; i++)
        {
            if (maps[i].Id != AreaId) continue;
            index = i;
            break;
        }
        if (index < 0) throw new InvalidDataException($"Área salva não existe: '{AreaId}'.");
        MapAssets.Definition area = maps[index];
        var playerPosition = new Vector2(Player.X, Player.Y);
        if (Player.Id != "player" || TileCollision.IsBlocked(area.Map, playerPosition, playerSize)
            || ResourceBlocks(restoredResources, area, playerPosition, playerSize))
            throw new InvalidDataException("Identidade/posição do jogador salvo inválida.");
        foreach (MapAssets.Transition transition in area.Transitions)
            if (transition.Region.Intersects(playerPosition, playerSize)) throw new InvalidDataException("Jogador salvo sobre um portal.");
        // O save atual grava o roster lógico completo. Saves anteriores gravavam apenas os NPCs
        // da área ativa; estados ausentes são aceitos e o runtime os restaura na posição autorada.
        var knownNpcs = new Dictionary<string, (MapAssets.Definition Area, MapAssets.NpcDefinition Npc)>(
            StringComparer.Ordinal);
        var npcAreas = new Dictionary<string, MapAssets.Definition>(StringComparer.Ordinal);
        foreach (MapAssets.Definition map in maps)
        {
            npcAreas.TryAdd(map.Id, map);
            foreach (MapAssets.NpcDefinition npc in map.Npcs)
            {
                if (!knownNpcs.TryAdd(npc.Id, (map, npc)))
                    throw new InvalidDataException($"NPC definido em mais de uma área: '{npc.Id}'.");
            }
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (DemoNpc.State state in Npcs)
        {
            ArgumentNullException.ThrowIfNull(state);
            ArgumentNullException.ThrowIfNull(state.Entity);
            if (!ids.Add(state.Entity.Id) || !knownNpcs.ContainsKey(state.Entity.Id))
                throw new InvalidDataException("Estado de NPC salvo inválido, desconhecido ou repetido.");
            if (state.InteractionCount < 0)
                throw new InvalidDataException($"Contador de interação inválido para o NPC '{state.Entity.Id}'.");

            string stateAreaId = state.AreaId ?? AreaId;
            if (state.AreaId is not null)
                ArgumentException.ThrowIfNullOrWhiteSpace(state.AreaId);
            if (!npcAreas.TryGetValue(stateAreaId, out MapAssets.Definition? stateArea))
                throw new InvalidDataException($"Área do NPC salvo não existe: '{stateAreaId}'.");

            if (TileCollision.IsBlocked(stateArea.Map, new Vector2(state.Entity.X, state.Entity.Y), playerSize)
                || ResourceBlocks(restoredResources, stateArea, new Vector2(state.Entity.X, state.Entity.Y), playerSize))
                throw new InvalidDataException($"Posição salva do NPC '{state.Entity.Id}' está obstruída em '{stateAreaId}'.");
        }

        // A área ativa continua exigindo todos os seus atores; atores inativos podem faltar em saves legados.
        foreach (MapAssets.NpcDefinition npc in area.Npcs)
        {
            if (!ids.Contains(npc.Id))
                throw new InvalidDataException($"O save não contém o estado do NPC ativo '{npc.Id}'.");
        }

        if (Areas is not null)
        {
            var areaIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (AreaSaveData areaSave in Areas)
            {
                ArgumentNullException.ThrowIfNull(areaSave);
                ArgumentException.ThrowIfNullOrWhiteSpace(areaSave.AreaId);
                if (!areaIds.Add(areaSave.AreaId))
                    throw new InvalidDataException($"Área duplicada no save: '{areaSave.AreaId}'.");

                MapAssets.Definition? targetMap = null;
                for (int i = 0; i < maps.Count; i++)
                {
                    if (maps[i].Id != areaSave.AreaId) continue;
                    targetMap = maps[i];
                    break;
                }
                if (targetMap is null)
                    throw new InvalidDataException($"Área com objetos salvos não existe: '{areaSave.AreaId}'.");

                if (areaSave.PlacedObjects is null)
                    throw new InvalidDataException($"Coleção de objetos nula na área '{areaSave.AreaId}'.");

                var objectIds = new HashSet<string>(StringComparer.Ordinal);
                var occupiedPositions = new HashSet<Point>();

                foreach (PlacedObjectState obj in areaSave.PlacedObjects)
                {
                    ArgumentNullException.ThrowIfNull(obj);
                    ArgumentException.ThrowIfNullOrWhiteSpace(obj.Id);
                    ArgumentException.ThrowIfNullOrWhiteSpace(obj.DefinitionId);
                    if (!objectIds.Add(obj.Id))
                        throw new InvalidDataException($"ID de objeto colocado repetido no save: '{obj.Id}'.");

                    PlaceableDefinition? placeable = PlaceableCatalog.TryGetByPlacedId(obj.DefinitionId,
                        out PlaceableDefinition? resolvedPlaceable) ? resolvedPlaceable : null;
                    PropAssets.PropDefinition? def = placeable is null ? getProp(obj.DefinitionId) : null;
                    int tilesX = placeable?.FootprintTiles.X
                        ?? (int)(def!.FootprintSize.X / targetMap.Map.TileSize.X);
                    int tilesY = placeable?.FootprintTiles.Y
                        ?? (int)(def!.FootprintSize.Y / targetMap.Map.TileSize.Y);

                    if (obj.TileX < 0 || obj.TileY < 0
                        || obj.TileX > targetMap.Map.Width - tilesX || obj.TileY > targetMap.Map.Height - tilesY)
                        throw new InvalidDataException($"Objeto '{obj.Id}' fora dos limites do mapa '{areaSave.AreaId}'.");

                    for (int y = obj.TileY; y < obj.TileY + tilesY; y++)
                    {
                        for (int x = obj.TileX; x < obj.TileX + tilesX; x++)
                        {
                            var pt = new Point(x, y);
                            if (!occupiedPositions.Add(pt))
                                throw new InvalidDataException($"Sobreposição de objetos salvos na célula ({x}, {y}) do mapa '{areaSave.AreaId}'.");

                            if (targetMap.Map.IsSolid(x, y)
                                || restoredResources?.BlocksCell(areaSave.AreaId, x, y) == true)
                                throw new InvalidDataException($"Objeto salvo '{obj.Id}' sobrepõe terreno sólido no mapa '{areaSave.AreaId}'.");
                            if (placeable is null && farmland?.FindRegion(areaSave.AreaId, x, y) is not null)
                                throw new InvalidDataException($"Objeto salvo '{obj.Id}' ocupa farmland na célula ({x}, {y}) da área '{areaSave.AreaId}'.");
                        }
                    }

                    var objectRect = new Rectangle(obj.TileX * targetMap.Map.TileSize.X,
                        obj.TileY * targetMap.Map.TileSize.Y, tilesX * targetMap.Map.TileSize.X,
                        tilesY * targetMap.Map.TileSize.Y);
                    foreach (MapAssets.NpcDefinition npc in targetMap.Npcs)
                    {
                        if (NpcPlacementProtection.IntersectsProtectedArea(npc, npc.Position, playerSize, objectRect))
                            throw new InvalidDataException(
                                $"Objeto salvo '{obj.Id}' invade a área protegida do NPC '{npc.Id}' na área '{areaSave.AreaId}'.");
                    }

                    foreach (MapAssets.Transition transition in targetMap.Transitions)
                    {
                        if (transition.Region.Intersects(new Vector2(objectRect.X, objectRect.Y),
                                new Vector2(objectRect.Width, objectRect.Height)))
                            throw new InvalidDataException(
                                $"Objeto salvo '{obj.Id}' sobrepõe o portal '{transition.Region.Name}' na área '{areaSave.AreaId}'.");
                    }

                    foreach ((string spawnName, Vector2 spawn) in targetMap.Spawns)
                    {
                        var spawnRect = new Rectangle((int)spawn.X, (int)spawn.Y,
                            targetMap.Map.TileSize.X, targetMap.Map.TileSize.Y);
                        if (objectRect.Intersects(spawnRect))
                            throw new InvalidDataException(
                                $"Objeto salvo '{obj.Id}' sobrepõe o spawn '{spawnName}' na área '{areaSave.AreaId}'.");
                    }

                    if (areaSave.AreaId == AreaId
                        && CombatBox.FromPosition(playerPosition, playerSize).Intersects(CombatBox.FromPosition(
                            new Vector2(objectRect.X, objectRect.Y), new Vector2(objectRect.Width, objectRect.Height))))
                        throw new InvalidDataException($"Objeto salvo '{obj.Id}' sobrepõe a posição salva do jogador.");
                }
            }
        }

        Weather?.ValidateSoil(Farming, maps);
        Greenhouse?.Validate();
        FruitTrees?.Validate(FruitTreeCatalog.Default);
        return index;
    }

    /// <summary>
    /// Monta o DTO a partir do estado autoritativo sem gravar nada. Áreas sem objetos e sem
    /// progresso temporal são omitidas; o chamador continua responsável por validar o candidato.
    /// </summary>
    internal static DemoSaveData Capture(string areaId, EntityState player, DemoNpc.State[] npcs,
        DemoAudioSettings audio, WorldState worldState, SimulationClockState worldTime,
        FarmingStateSaveData? farming, ResourceSaveData? resources, int calendarVersion,
        GreenhouseSaveData? greenhouse = null, FruitTreesSaveData? fruitTrees = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(areaId);
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(npcs);
        ArgumentNullException.ThrowIfNull(audio);
        ArgumentNullException.ThrowIfNull(worldState);

        var areas = new List<AreaSaveData>();
        foreach (AreaWorldState areaState in worldState.Areas.Values)
        {
            if (areaState.Count > 0 || areaState.LastProcessedWorldTicks > 0)
            {
                areas.Add(new AreaSaveData
                {
                    AreaId = areaState.AreaId,
                    PlacedObjects = areaState.GetAll().ToArray(),
                    LastProcessedWorldTicks = areaState.LastProcessedWorldTicks,
                });
            }
        }

        return new DemoSaveData
        {
            AreaId = areaId,
            Player = player,
            Npcs = npcs,
            Audio = audio,
            Areas = areas.ToArray(),
            WorldTime = worldTime,
            CalendarVersion = calendarVersion,
            Farming = farming,
            Resources = resources,
            Greenhouse = greenhouse,
            FruitTrees = fruitTrees,
        };
    }

    /// <summary>Valida só o contrato de calendário, sem exigir mapas ou recursos gráficos.</summary>
    internal void ValidateCalendarState()
    {
        if (CalendarVersion < 0 || CalendarVersion > CurrentCalendarVersion)
            throw new InvalidDataException($"Versão de calendário inválida: {CalendarVersion}.");
        if (CalendarVersion < CurrentCalendarVersion) return;
        if (!GameCalendar.IsPlayable(WorldTime.WorldTicks))
            throw new InvalidDataException("O horário salvo está fora da janela jogável 06:00–26:00.");
        if (Farming is null)
            throw new InvalidDataException("O save do calendário atual exige o estado de farming.");
        if (Farming.LastProcessedDay < 0
            || Farming.LastProcessedDay > GameCalendar.DayIndex(WorldTime.WorldTicks))
            throw new InvalidDataException("O farming salvo está à frente do dia do calendário.");
    }

    internal void ValidateTemporalState(SimulationClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        clock.ValidateState(WorldTime);
        if (Areas is null) return;

        foreach (AreaSaveData areaSave in Areas)
        {
            ArgumentNullException.ThrowIfNull(areaSave);
            if (areaSave.LastProcessedWorldTicks < 0 || areaSave.LastProcessedWorldTicks > WorldTime.WorldTicks)
                throw new InvalidDataException($"Progresso temporal inválido na área '{areaSave.AreaId}'.");
        }
    }

    internal WorldState CreateWorldState()
    {
        var restored = new WorldState();
        if (Areas is null) return restored;

        foreach (AreaSaveData areaData in Areas)
        {
            ArgumentNullException.ThrowIfNull(areaData);
            restored.GetOrCreate(areaData.AreaId)
                .Restore(areaData.PlacedObjects, areaData.LastProcessedWorldTicks);
        }

        return restored;
    }

    internal (SimulationClock Clock, WorldState World) CreateRestoredState(SimulationClock clockTemplate)
    {
        ValidateTemporalState(clockTemplate);
        var restoredClock = new SimulationClock(clockTemplate.RateNumerator, clockTemplate.RateDenominator);
        restoredClock.RestoreState(WorldTime);
        return (restoredClock, CreateWorldState());
    }

    /// <summary>
    /// Consulta a colisão do estado restaurado. Save legado sem recursos usa a sessão intacta,
    /// portanto qualquer célula autoral continua bloqueada.
    /// </summary>
    private static bool ResourceBlocks(ResourceSession? resources, MapAssets.Definition area,
        Vector2 position, Vector2 size)
    {
        if (resources is null) return false;
        Point tileSize = area.Map.TileSize;
        int left = (int)MathF.Floor(position.X / tileSize.X);
        int top = (int)MathF.Floor(position.Y / tileSize.Y);
        int right = (int)MathF.Ceiling((position.X + size.X) / tileSize.X) - 1;
        int bottom = (int)MathF.Ceiling((position.Y + size.Y) / tileSize.Y) - 1;
        for (int y = top; y <= bottom; y++)
            for (int x = left; x <= right; x++)
                if (resources.BlocksCell(area.Id, x, y)) return true;
        return false;
    }
}

internal sealed record AreaSaveData
{
    public required string AreaId { get; init; }
    public required PlacedObjectState[] PlacedObjects { get; init; }
    public long LastProcessedWorldTicks { get; init; }
}
