using CCChaos.Engine.Maps;
using CCChaos.Engine.Rendering;
using CCChaos.Engine.Simulation;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;
using CCChaos.Game.Farming.FruitTrees;
using CCChaos.Game.Foraging;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>
/// Modo opt-in de evidências visuais da Fase 31 — Coleta Silvestre e Ecologia Sazonal.
/// Monta sessões reais pelo mesmo catálogo/serviço do jogo, percorre o mapa ecológico nas
/// quatro estações e grava capturas pelos passes normais de renderização. A arte provisional
/// não substitui a revisão estética do proprietário.
/// </summary>
internal sealed partial class DemoGame
{
    private const string Phase31CaptureMapId = "ecologyGrove";
    private const int Phase31CaptureCount = 12;
    private const int Phase31CaptureHour = 10;
    private const int Phase31TileSize = 16;

    private static readonly Vector2 Phase31ClearingLook = new(14.5f * 16, 8.5f * 16);
    private static readonly Vector2 Phase31GroveLook = new(36.5f * 16, 8.5f * 16);
    private static readonly Vector2 Phase31ShadedLook = new(12.5f * 16, 27.5f * 16);
    private static readonly Vector2 Phase31BushesLook = new(29.5f * 16, 22.5f * 16);
    private static readonly Vector2 Phase31CoastLook = new(49.5f * 16, 27.5f * 16);
    private static readonly Vector2 Phase31EventLook = new(52.5f * 16, 8.5f * 16);
    private static readonly Vector2 Phase31PlantingLook = new(31.5f * 16, 34.5f * 16);

    private static readonly (string ItemId, int Quantity)[] Phase31Tools =
    [
        ("hoe", 1), ("wateringCan", 1), ("axe", 1), ("pickaxe", 1),
    ];

    private static readonly (string ItemId, int Quantity)[] Phase31FullInventory =
    [
        ("hoe", 1), ("wateringCan", 1), ("axe", 1), ("pickaxe", 1),
        ("stone", 99), ("wood", 99), ("fertilizerQualityBasic", 999),
        ("slime", 99), ("cropAProduce", 99), ("cropBProduce", 99),
        ("sunwillowSeed", 99), ("ironoakSeed", 99),
    ];

    private static readonly (string ItemId, int Quantity)[] Phase31MenuItems =
    [
        ("hoe", 1), ("axe", 1), ("dawnClover", 2), ("meadowViolet", 1),
        ("sunPeach", 1), ("amberMorel", 2), ("fireCaps", 1), ("duneLily", 1),
        ("tideGlass", 1), ("winterRoot", 2), ("treeMoss", 3), ("sunwillowSeed", 2),
    ];

    private readonly string? _phase31CaptureDirectory;
    private string _phase31CaptureFileName = "";
    private int _phase31CaptureIndex = -1;
    private bool _phase31CapturePending;
    private bool _phase31CaptureFinished;

    private bool Phase31CaptureCompleted => _phase31CaptureFinished;

    private void UpdatePhase31Capture()
    {
        if (_phase31CaptureFinished || _phase31CapturePending) return;
        int next = _phase31CaptureIndex + 1;
        if (next >= Phase31CaptureCount) return;
        _phase31CaptureIndex = next;
        PreparePhase31Capture(next);
        _phase31CapturePending = true;
    }

    private void PreparePhase31Capture(int stage)
    {
        _phase31CaptureFileName = stage switch
        {
            0 => "01-primavera-clareira-960x540.png",
            1 => "02-primavera-bosque-musgo-960x540.png",
            2 => "03-verao-clareira-960x540.png",
            3 => "04-outono-sombra-cogumelos-960x540.png",
            4 => "05-inverno-arbustos-960x540.png",
            5 => "06-costa-chuva-960x540.png",
            6 => "07-evento-florescimento-ambar-960x540.png",
            7 => "08-plantio-silvestre-960x540.png",
            8 => "09-inventario-cheio-fonte-preservada-960x540.png",
            9 => "10-fonte-indisponivel-arbusto-960x540.png",
            10 => "11-inventario-coletaveis-960x540.png",
            11 => "12-clareira-nativa-480x270.png",
            _ => throw new ArgumentOutOfRangeException(nameof(stage)),
        };

        switch (stage)
        {
            case 0:
                PreparePhase31ZoneSpring(960, 540, 100, dayIndex: 12, season: 0, "clearing",
                    extra: null, Phase31ClearingLook);
                break;
            case 1:
                PreparePhase31GroveMoss();
                break;
            case 2:
                PreparePhase31ZoneSpring(960, 540, 100, dayIndex: 39, season: 1, "clearing",
                    extra: null, Phase31ClearingLook);
                break;
            case 3:
                PreparePhase31ShadedAutumn();
                break;
            case 4:
                PreparePhase31WinterBushes();
                break;
            case 5:
                PreparePhase31CoastRain();
                break;
            case 6:
                PreparePhase31Event();
                break;
            case 7:
                PreparePhase31Planting();
                break;
            case 8:
                PreparePhase31InventoryFull();
                break;
            case 9:
                PreparePhase31UnavailableBush();
                break;
            case 10:
                PreparePhase31InventoryMenu();
                break;
            case 11:
                PreparePhase31ZoneSpring(480, 270, 100, dayIndex: 12, season: 0, "clearing",
                    extra: null, Phase31ClearingLook);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(stage));
        }
    }

    private void PreparePhase31ZoneSpring(int width, int height, int scale, long dayIndex, int season,
        string zoneKind, Func<ActiveForageView, bool>? extra, Vector2 lookAt)
    {
        uint selectedSeed = 0;
        ForagingSession? selected = null;
        int best = 0;
        int target = season == 0 ? 3 : 4;
        for (uint seed = 1; seed <= 192; seed++)
        {
            WeatherKind weather = ValleyWeather.Forecast(seed, dayIndex);
            if (weather is not (WeatherKind.Sunny or WeatherKind.Wind)) continue;
            ForagingSession session = BuildPhase31Session(seed, dayIndex);
            int count = session.ActiveForMap(Phase31CaptureMapId).Count(item =>
                Phase31InZone(Phase31CaptureMapId, zoneKind, item.TileX, item.TileY)
                && (extra is null || extra(item)));
            if (count > best)
            {
                best = count;
                selectedSeed = seed;
                selected = session;
            }
            if (best >= target) break;
        }
        if (selected is null)
            throw new InvalidOperationException($"Fixture da Fase 31 não encontrou spawn em {zoneKind} no dia {dayIndex}.");
        MapAssets.Definition map = Phase31Map();
        ForagingSession sessionForLayout = selected;
        Point playerTile = Phase31OpenTile(sessionForLayout, map, zoneKind,
            zoneKind == "clearing" ? 13 : 36, zoneKind == "clearing" ? 10 : 8);
        var items = season == 0
            ? new[] { ("hoe", 1), ("wateringCan", 1), ("axe", 1), ("dawnClover", 2), ("meadowViolet", 1) }
            : new[] { ("hoe", 1), ("wateringCan", 1), ("axe", 1), ("dawnClover", 3), ("sunPeach", 1) };
        PublishPhase31Scene(width, height, scale, dayIndex, selectedSeed,
            selected, items, playerTile, lookAt, anchorY: 150f);
    }

    private void PreparePhase31GroveMoss()
    {
        const long dayIndex = 14;
        uint selectedSeed = 0;
        ForagingSession? selected = null;
        int best = 0;
        for (uint seed = 1; seed <= 192; seed++)
        {
            ForagingSession session = BuildPhase31Session(seed, dayIndex);
            int mossy = session.TreesForMap(Phase31CaptureMapId).Count(tree => tree.MossLevel > 0);
            if (mossy == 0) continue;
            int items = session.ActiveForMap(Phase31CaptureMapId).Count(item =>
                Phase31InZone(Phase31CaptureMapId, "grove", item.TileX, item.TileY));
            if (items == 0) continue;
            int score = items * 3 + mossy;
            if (score > best)
            {
                best = score;
                selectedSeed = seed;
                selected = session;
            }
            if (items >= 2 && mossy >= 2) break;
        }
        if (selected is null)
            throw new InvalidOperationException("Fixture da Fase 31 não encontrou bosque com musgo e item no dia 14.");
        Point playerTile = Phase31OpenTile(selected, Phase31Map(), "grove", 35, 10);
        PublishPhase31Scene(960, 540, 100, dayIndex, selectedSeed, selected,
            [("hoe", 1), ("axe", 1), ("sunPeach", 1), ("treeMoss", 2), ("sunwillowSeed", 1)],
            playerTile, Phase31GroveLook, anchorY: 150f);
    }

    private void PreparePhase31ShadedAutumn()
    {
        const long dayIndex = 63;
        uint selectedSeed = 0;
        ForagingSession? selected = null;
        int best = 0;
        for (uint seed = 1; seed <= 192; seed++)
        {
            ForagingSession session = BuildPhase31Session(seed, dayIndex);
            ActiveForageView[] visible = session.ActiveForMap(Phase31CaptureMapId)
                .Where(item => Phase31InZone(Phase31CaptureMapId, "shaded", item.TileX, item.TileY)
                    && item.TileY is >= 20 and <= 29).ToArray();
            if (!visible.Any(item => item.ItemId is "amberMorel" or "fireCaps")) continue;
            if (visible.Length > best)
            {
                best = visible.Length;
                selectedSeed = seed;
                selected = session;
            }
            if (visible.Length >= 2) break;
        }
        if (selected is null)
            throw new InvalidOperationException("Fixture da Fase 31 não encontrou cogumelos na sombra no outono.");
        Point playerTile = Phase31OpenTile(selected, Phase31Map(), "shaded", 11, 27);
        PublishPhase31Scene(960, 540, 100, dayIndex, selectedSeed, selected,
            [("hoe", 1), ("axe", 1), ("amberMorel", 1), ("fireCaps", 1), ("goldenFern", 2)],
            playerTile, Phase31ShadedLook, anchorY: 150f);
    }

    private void PreparePhase31WinterBushes()
    {
        const long dayIndex = 97;
        const uint seed = 31;
        ForagingSession session = BuildPhase31Session(seed, dayIndex);
        Point playerTile = Phase31OpenTile(session, Phase31Map(), "bushes", 33, 23);
        PublishPhase31Scene(960, 540, 100, dayIndex, seed, session,
            [("hoe", 1), ("axe", 1), ("winterRoot", 2), ("winterberry", 1), ("goldenFern", 1)],
            playerTile, Phase31BushesLook, anchorY: 150f);
    }

    private void PreparePhase31CoastRain()
    {
        uint selectedSeed = 0;
        long selectedDay = 0;
        ForagingSession? selected = null;
        int best = 0;
        for (uint seed = 1; seed <= 128; seed++)
        {
            for (long day = 10; day <= 20; day++)
            {
                WeatherKind weather = ValleyWeather.Forecast(seed, day);
                if (weather is not (WeatherKind.Rain or WeatherKind.Storm)) continue;
                ForagingSession session = BuildPhase31Session(seed, day);
                ActiveForageView[] visible = session.ActiveForMap(Phase31CaptureMapId)
                    .Where(item => Phase31InZone(Phase31CaptureMapId, "coast", item.TileX, item.TileY)
                        && item.TileY is >= 20 and <= 31).ToArray();
                if (visible.Length == 0) continue;
                bool tideGlass = visible.Any(item => item.ItemId == "tideGlass");
                int score = visible.Length * 2 + (tideGlass ? 3 : 0);
                if (score > best)
                {
                    best = score;
                    selectedSeed = seed;
                    selectedDay = day;
                    selected = session;
                }
                if (visible.Length >= 2 && tideGlass) break;
            }
            if (selected is not null && best >= 7) break;
        }
        if (selected is null)
            throw new InvalidOperationException("Fixture da Fase 31 não encontrou costa chuvosa com coletáveis.");
        Point playerTile = Phase31OpenTile(selected, Phase31Map(), "coast", 47, 29);
        PublishPhase31Scene(960, 540, 100, selectedDay, selectedSeed, selected,
            [("hoe", 1), ("axe", 1), ("tideGlass", 1), ("duneLily", 1), ("goldenFern", 1)],
            playerTile, Phase31CoastLook, anchorY: 85f);
    }

    private void PreparePhase31Event()
    {
        uint selectedSeed = 0;
        long selectedDay = 0;
        ForagingSession? selected = null;
        for (uint seed = 1; seed <= 128 && selected is null; seed++)
        {
            ForagingSession session = ForagingSession.CreateStarting(_foragingCatalog!, MapDefinitions(), seed, 0);
            for (long day = 1; day <= 22; day++)
            {
                WeatherKind weather = ValleyWeather.Forecast(seed, day);
                session.AdvanceDay(day, weather);
                if (!session.IsEventActive(day)) continue;
                int count = session.ActiveForMap(Phase31CaptureMapId).Count(item =>
                    item.EventOnly && Phase31InZone(Phase31CaptureMapId, "event", item.TileX, item.TileY));
                if (count >= 2)
                {
                    selectedSeed = seed;
                    selectedDay = day;
                    selected = session;
                    break;
                }
            }
        }
        if (selected is null)
            throw new InvalidOperationException("Fixture da Fase 31 não encontrou evento ecológico com dois itens ativos.");
        Point playerTile = Phase31OpenTile(selected, Phase31Map(), "event", 51, 9);
        DemoScene scene = PublishPhase31Scene(960, 540, 100, selectedDay, selectedSeed, selected,
            [("hoe", 1), ("axe", 1), ("amberMorel", 1), ("springberry", 1)],
            playerTile, Phase31EventLook, anchorY: 150f);
        ActiveForageView target = selected.ActiveForMap(Phase31CaptureMapId)
            .First(item => item.EventOnly
                && Phase31InZone(Phase31CaptureMapId, "event", item.TileX, item.TileY));
        ForageActionOutcome outcome = scene.CaptureCollectForage(new Point(target.TileX, target.TileY));
        if (outcome.Result != ForageActionResult.Collected)
            throw new InvalidOperationException("A coleta de evento da captura da Fase 31 falhou.");
        _uiState.RefreshInventory(_farming!.Inventory, _farming.Items);
    }

    private void PreparePhase31Planting()
    {
        const long dayIndex = 16;
        uint selectedSeed = 0;
        ForagingSession? selected = null;
        for (uint seed = 1; seed <= 64 && selected is null; seed++)
        {
            ForagingSession candidate = BuildPlantingPhase31Session(seed, dayIndex);
            WildTreeView[] planted = candidate.TreesForMap(Phase31CaptureMapId).Where(tree => tree.Planted).ToArray();
            if (planted.Length < 3) continue;
            if (!planted.Any(tree => tree.Mature) || !planted.Any(tree => !tree.Mature)) continue;
            if (!candidate.TreesForMap(Phase31CaptureMapId).Any(tree => tree.MossLevel > 0)) continue;
            selectedSeed = seed;
            selected = candidate;
        }
        if (selected is null)
            throw new InvalidOperationException("Fixture da Fase 31 não encontrou plantio com estágios e musgo.");
        Point playerTile = Phase31OpenTile(selected, Phase31Map(), "planting", 30, 34);
        PublishPhase31Scene(960, 540, 100, dayIndex, selectedSeed, selected,
            [("hoe", 1), ("axe", 1), ("sunwillowSeed", 2), ("ironoakSeed", 1), ("mistpineSeed", 1)],
            playerTile, Phase31PlantingLook, anchorY: 150f);
    }

    private void PreparePhase31InventoryFull()
    {
        const long dayIndex = 12;
        uint selectedSeed = 0;
        ForagingSession? selected = null;
        ActiveForageView? target = null;
        for (uint seed = 1; seed <= 192 && selected is null; seed++)
        {
            ForagingSession session = BuildPhase31Session(seed, dayIndex);
            ActiveForageView? candidate = session.ActiveForMap(Phase31CaptureMapId)
                .FirstOrDefault(item => Phase31InZone(Phase31CaptureMapId, "clearing", item.TileX, item.TileY));
            if (candidate is null) continue;
            selectedSeed = seed;
            selected = session;
            target = candidate;
        }
        if (selected is null || target is null)
            throw new InvalidOperationException("Fixture da Fase 31 não encontrou item na clareira para inventário cheio.");
        MapAssets.Definition map = Phase31Map();
        Point playerTile = Phase31AdjacentOpenTile(selected, map, target.TileX, target.TileY);
        Vector2 lookAt = new((target.TileX + 0.5f) * Phase31TileSize, (target.TileY + 0.5f) * Phase31TileSize);
        DemoScene scene = PublishPhase31Scene(960, 540, 100, dayIndex, selectedSeed, selected,
            Phase31FullInventory, playerTile, lookAt, anchorY: 150f);
        ForageActionOutcome outcome = scene.CaptureCollectForage(new Point(target.TileX, target.TileY));
        if (outcome.Result != ForageActionResult.InventoryFull)
            throw new InvalidOperationException($"Esperado inventário cheio na captura, obtido {outcome.Result}.");
    }

    private void PreparePhase31UnavailableBush()
    {
        const long dayIndex = 12;
        const uint seed = 31;
        ForagingSession session = BuildPhase31Session(seed, dayIndex);
        Point playerTile = Phase31OpenTile(session, Phase31Map(), "bushes", 29, 22);
        DemoScene scene = PublishPhase31Scene(960, 540, 100, dayIndex, seed, session,
            [("hoe", 1), ("axe", 1), ("springberry", 2)], playerTile, Phase31BushesLook, anchorY: 150f);
        // Arbusto de outono fora da janela sazonal: o feedback real explica a indisponibilidade.
        ForageActionOutcome outcome = scene.CaptureCollectForage(new Point(30, 22));
        if (outcome.Result != ForageActionResult.Unavailable)
            throw new InvalidOperationException("Esperado arbusto fora de estação na captura da Fase 31.");
    }

    private void PreparePhase31InventoryMenu()
    {
        const long dayIndex = 12;
        const uint seed = 31;
        ForagingSession session = BuildPhase31Session(seed, dayIndex);
        Point playerTile = Phase31OpenTile(session, Phase31Map(), "clearing", 13, 10);
        PublishPhase31Scene(960, 540, 100, dayIndex, seed, session,
            Phase31MenuItems, playerTile, Phase31ClearingLook, anchorY: 150f);
        OpenPhase31Menu();
    }

    private void OpenPhase31Menu()
    {
        ClosePlayerMenu();
        OpenPlayerMenu();
        _playerMenu.SelectPage(PlayerMenuPage.Inventory);
        _playerMenu.Category = 0;
        _playerMenu.Pointer = null;
        _playerMenu.Focus = 2;
        _playerMenu.Prompt = PlayerMenuPrompt.None;
    }

    private DemoScene PublishPhase31Scene(int width, int height, int scale, long dayIndex, uint seed,
        ForagingSession session, (string ItemId, int Quantity)[] items, Point playerTile,
        Vector2 lookAt, float anchorY)
    {
        if (!_graphics.IsFullScreen)
        {
            _graphics.PreferredBackBufferWidth = width;
            _graphics.PreferredBackBufferHeight = height;
            _graphics.ApplyChanges();
        }
        if (_uiState.UiScalePercent != scale) RebuildUiScale(scale);
        ClosePlayerMenu();
        long ticks = checked(dayIndex * GameCalendar.DayLengthTicks
            + (Phase31CaptureHour - GameCalendar.StartHour) * TimeSpan.TicksPerHour);
        _simulationClock.RestoreState(_simulationClock.CaptureState() with { WorldTicks = ticks });
        _simulationClock.Pause();
        _weather = ValleyWeather.Create(seed, dayIndex);
        RefreshCalendarText(force: true);
        _farming = CreateCaptureSession(dayIndex, items);
        _fruitTrees = FruitTreeCollection.Create();
        _foraging = session;
        _uiState.ResetHotbar();
        RefreshCaptureUi();
        _uiState.SelectHotbar(0);
        _playerProfile = new PlayerProfile(1, "Produtor", "Fazenda", "Frutas", 0);
        int mapIndex = FindCaptureMap(Phase31CaptureMapId);
        Vector2 position = new(playerTile.X * Phase31TileSize, playerTile.Y * Phase31TileSize);
        DemoScene scene = PublishCaptureScene(mapIndex, position);
        scene.CaptureLookAt(lookAt, anchorY);
        if (_weather.Today != WeatherKind.Sunny)
            scene.CaptureWarmVisuals(TimeSpan.FromMilliseconds(33), 30);
        return scene;
    }

    private MapAssets.Definition Phase31Map() =>
        _maps[FindCaptureMap(Phase31CaptureMapId)].Data;

    private ForagingSession BuildPhase31Session(uint seed, long dayIndex)
    {
        ForagingSession session = ForagingSession.CreateStarting(_foragingCatalog!, MapDefinitions(), seed, 0);
        for (long day = 1; day <= dayIndex; day++)
            session.AdvanceDay(day, ValleyWeather.Forecast(seed, day));
        return session;
    }

    private ForagingSession BuildPlantingPhase31Session(uint seed, long dayIndex)
    {
        MapAssets.Definition map = Phase31Map();
        ForagingSession session = ForagingSession.CreateStarting(_foragingCatalog!, MapDefinitions(), seed, 0);
        Inventory seeds = CreateCaptureSession(0, ("sunwillowSeed", 1), ("ironoakSeed", 1), ("mistpineSeed", 1)).Inventory;
        PlantPhase31Wild(session, map, seeds, "sunwillowSeed", day: 0);
        for (long day = 1; day <= dayIndex; day++)
        {
            session.AdvanceDay(day, ValleyWeather.Forecast(seed, day));
            if (day == 5) PlantPhase31Wild(session, map, seeds, "ironoakSeed", day);
            if (day == 13) PlantPhase31Wild(session, map, seeds, "mistpineSeed", day);
        }
        return session;
    }

    private void PlantPhase31Wild(ForagingSession session, MapAssets.Definition map, Inventory seeds,
        string seedItemId, long day)
    {
        MapAssets.ForageZoneDefinition? zone = map.ForageZones.FirstOrDefault(candidate =>
            string.Equals(candidate.ZoneKind, "planting", StringComparison.Ordinal));
        if (zone is null) throw new InvalidOperationException("Zona de plantio ausente no mapa ecológico.");
        for (int y = zone.TileBounds.Top; y < zone.TileBounds.Bottom; y++)
        {
            for (int x = zone.TileBounds.Left; x < zone.TileBounds.Right; x++)
            {
                if (TerrainSemantics.GetCell(map.Map, x, y).Id != "soil") continue;
                if (map.Map.IsSolid(x, y) || session.IsTileReserved(Phase31CaptureMapId, x, y)) continue;
                if (session.ActiveForMap(Phase31CaptureMapId).Any(item => item.TileX == x && item.TileY == y))
                    continue;
                if (session.TreesForMap(Phase31CaptureMapId).Any(tree =>
                        Math.Abs(tree.TileX - x) <= 2 && Math.Abs(tree.TileY - y) <= 2)) continue;
                ForageActionOutcome outcome = session.PlantWildSeed(Phase31CaptureMapId, x, y, seedItemId,
                    day, seeds, _farmingAssets!.Items);
                if (outcome.Result == ForageActionResult.Planted) return;
            }
        }
        throw new InvalidOperationException($"Não foi possível plantar '{seedItemId}' na fixture da Fase 31.");
    }

    private bool Phase31InZone(string mapId, string zoneKind, int tileX, int tileY)
    {
        MapAssets.Definition map = Phase31Map();
        if (!string.Equals(map.Id, mapId, StringComparison.Ordinal)) return false;
        return map.ForageZones.Any(zone => string.Equals(zone.ZoneKind, zoneKind, StringComparison.Ordinal)
            && zone.TileBounds.Contains(tileX, tileY));
    }

    private Point Phase31OpenTile(ForagingSession session, MapAssets.Definition map, string zoneKind,
        int preferredX, int preferredY) =>
        Phase31FindOpenTile(session, map, zoneKind, preferredX, preferredY, requireClearNeighbors: true);

    private Point Phase31AdjacentOpenTile(ForagingSession session, MapAssets.Definition map,
        int targetX, int targetY)
    {
        foreach (int dy in new[] { 0, -1, 1, -2, 2 })
        {
            foreach (int dx in new[] { -1, 1, 0, -2, 2 })
            {
                int x = targetX + dx;
                int y = targetY + dy;
                if (map.Map.IsSolid(x, y) || session.IsTileReserved(Phase31CaptureMapId, x, y)) continue;
                if (Phase31IsOccupied(session, map, x, y)) continue;
                return new Point(x, y);
            }
        }
        return new Point(targetX, targetY);
    }

    private Point Phase31FindOpenTile(ForagingSession session, MapAssets.Definition map, string zoneKind,
        int preferredX, int preferredY, bool requireClearNeighbors)
    {
        MapAssets.ForageZoneDefinition? zone = map.ForageZones.FirstOrDefault(candidate =>
            string.Equals(candidate.ZoneKind, zoneKind, StringComparison.Ordinal));
        if (zone is null) throw new InvalidOperationException($"Zona '{zoneKind}' ausente no mapa ecológico.");
        Point? best = null;
        int bestDistance = int.MaxValue;
        for (int y = zone.TileBounds.Top; y < zone.TileBounds.Bottom; y++)
        {
            for (int x = zone.TileBounds.Left; x < zone.TileBounds.Right; x++)
            {
                if (map.Map.IsSolid(x, y) || session.IsTileReserved(Phase31CaptureMapId, x, y)) continue;
                if (Phase31IsOccupied(session, map, x, y)) continue;
                if (requireClearNeighbors)
                {
                    bool clear = true;
                    for (int ny = y - 1; ny <= y + 1 && clear; ny++)
                        for (int nx = x - 1; nx <= x + 1; nx++)
                            if (Phase31IsOccupied(session, map, nx, ny) || map.Map.IsSolid(nx, ny))
                            {
                                clear = false;
                                break;
                            }
                    if (!clear) continue;
                }
                int distance = Math.Abs(x - preferredX) + Math.Abs(y - preferredY);
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = new Point(x, y);
            }
        }
        if (best is null) throw new InvalidOperationException($"Nenhum tile livre em '{zoneKind}'.");
        return best.Value;
    }

    private static bool Phase31IsOccupied(ForagingSession session, MapAssets.Definition map, int x, int y)
    {
        if (x < 0 || y < 0 || x >= map.Map.Width || y >= map.Map.Height) return true;
        if (session.TreesForMap(Phase31CaptureMapId).Any(tree => tree.Stage >= 1
                && tree.TileX == x && tree.TileY == y)) return true;
        if (session.ActiveForMap(Phase31CaptureMapId).Any(item => item.TileX == x && item.TileY == y))
            return true;
        return map.ForageBushes.Any(bush => bush.TileX == x && bush.TileY == y);
    }

    private void CapturePhase31Frame(SpriteRenderer renderer)
    {
        if (_phase31CaptureDirectory is null || !_phase31CapturePending) return;
        string path = Path.Combine(_phase31CaptureDirectory, _phase31CaptureFileName);
        using (var stream = new FileStream(path, FileMode.CreateNew))
            renderer.CaptureFrame(stream);
        _phase31CapturePending = false;
        if (_phase31CaptureIndex == Phase31CaptureCount - 1) _phase31CaptureFinished = true;
    }
}
