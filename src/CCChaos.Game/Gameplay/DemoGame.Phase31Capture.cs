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
/// Monta sessões reais pelo mesmo catálogo/serviço do jogo e percorre os sete mapas
/// ecológicos focados (prado sazonal, bosque, viveiro, bosque sombrio, sebe, praia e
/// clareira âmbar), gravando capturas pelos passes normais de renderização. As árvores
/// silvestres reutilizam o sprite existente de FarmProps.png; a arte provisional restante
/// não substitui a revisão estética do proprietário.
/// </summary>
internal sealed partial class DemoGame
{
    private const string Phase31MeadowId = "ecologyMeadow";
    private const string Phase31GroveId = "ecologyGrove";
    private const string Phase31NurseryId = "ecologyNursery";
    private const string Phase31ShadedId = "ecologyShaded";
    private const string Phase31BrambleId = "ecologyBramble";
    private const string Phase31BeachId = "ecologyBeach";
    private const string Phase31AmberId = "ecologyAmberGlade";
    private const int Phase31CaptureCount = 15;
    private const int Phase31CaptureHour = 10;
    private const int Phase31TileSize = 16;

    private static readonly Vector2 Phase31MeadowHubLook = new(17f * 16, 11f * 16);
    private static readonly Vector2 Phase31MeadowLook = new(24f * 16, 16f * 16);
    private static readonly Vector2 Phase31GroveLook = new(21f * 16, 15f * 16);
    private static readonly Vector2 Phase31NurseryLook = new(16f * 16, 15f * 16);
    private static readonly Vector2 Phase31ShadedLook = new(21f * 16, 15f * 16);
    private static readonly Vector2 Phase31BrambleLook = new(27f * 16, 15f * 16);
    private static readonly Vector2 Phase31BrambleUnavailableLook = new(27f * 16, 13f * 16);
    private static readonly Vector2 Phase31BeachLook = new(24f * 16, 24f * 16);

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
            0 => "01-prado-primavera-hub-960x540.png",
            1 => "02-prado-verao-clareira-960x540.png",
            2 => "03-prado-outono-clareira-960x540.png",
            3 => "04-prado-inverno-clareira-960x540.png",
            4 => "05-bosque-arvores-musgo-960x540.png",
            5 => "06-viveiro-plantio-silvestre-960x540.png",
            6 => "07-bosque-sombrio-cogumelos-960x540.png",
            7 => "08-sebe-arbustos-inverno-960x540.png",
            8 => "09-sebe-arbusto-indisponivel-960x540.png",
            9 => "10-praia-costa-seca-960x540.png",
            10 => "11-praia-costa-chuva-960x540.png",
            11 => "12-clareira-ambar-evento-960x540.png",
            12 => "13-inventario-cheio-fonte-preservada-960x540.png",
            13 => "14-inventario-coletaveis-960x540.png",
            14 => "15-visao-nativa-480x270.png",
            _ => throw new ArgumentOutOfRangeException(nameof(stage)),
        };

        switch (stage)
        {
            case 0:
                PreparePhase31MeadowSeason(960, 540, 100, dayIndex: 12, season: 0,
                    Phase31MeadowHubLook,
                    [("hoe", 1), ("wateringCan", 1), ("axe", 1), ("dawnClover", 2), ("meadowViolet", 1)]);
                break;
            case 1:
                PreparePhase31MeadowSeason(960, 540, 100, dayIndex: 39, season: 1,
                    Phase31MeadowLook,
                    [("hoe", 1), ("wateringCan", 1), ("axe", 1), ("dawnClover", 3), ("meadowViolet", 1), ("sunPeach", 1)]);
                break;
            case 2:
                PreparePhase31MeadowSeason(960, 540, 100, dayIndex: 63, season: 2,
                    Phase31MeadowLook,
                    [("hoe", 1), ("wateringCan", 1), ("axe", 1), ("goldenFern", 2), ("russetPear", 1)]);
                break;
            case 3:
                PreparePhase31MeadowSeason(960, 540, 100, dayIndex: 91, season: 3,
                    Phase31MeadowLook,
                    [("hoe", 1), ("wateringCan", 1), ("axe", 1), ("winterRoot", 2), ("snowTrumpet", 1)]);
                break;
            case 4:
                PreparePhase31Grove(960, 540, 100);
                break;
            case 5:
                PreparePhase31Planting();
                break;
            case 6:
                PreparePhase31ShadedAutumn();
                break;
            case 7:
                PreparePhase31WinterBushes();
                break;
            case 8:
                PreparePhase31UnavailableBush();
                break;
            case 9:
                PreparePhase31Beach(dry: true);
                break;
            case 10:
                PreparePhase31Beach(dry: false);
                break;
            case 11:
                PreparePhase31Event();
                break;
            case 12:
                PreparePhase31InventoryFull();
                break;
            case 13:
                PreparePhase31InventoryMenu();
                break;
            case 14:
                PreparePhase31Grove(480, 270, 100);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(stage));
        }
    }

    private void PreparePhase31MeadowSeason(int width, int height, int scale, long dayIndex, int season,
        Vector2 lookAt, (string ItemId, int Quantity)[] items)
    {
        uint selectedSeed = 0;
        ForagingSession? selected = null;
        ActiveForageView? target = null;
        int best = 0;
        for (uint seed = 1; seed <= 64; seed++)
        {
            WeatherKind weather = ValleyWeather.Forecast(seed, dayIndex);
            if (weather is not (WeatherKind.Sunny or WeatherKind.Wind)) continue;
            ForagingSession session = BuildPhase31Session(seed, dayIndex);
            ActiveForageView[] visible = session.ActiveForMap(Phase31MeadowId)
                .Where(item => Phase31InZone(Phase31MeadowId, "clearing", item.TileX, item.TileY)
                    && Phase31InView(item.TileX, item.TileY, lookAt))
                .ToArray();
            if (visible.Length == 0) continue;
            int score = visible.Length * 4 + visible.Select(item => item.ItemId).Distinct().Count() * 2;
            if (score > best)
            {
                best = score;
                selectedSeed = seed;
                selected = session;
                target = visible.OrderBy(item => Math.Abs(item.TileX - 24) + Math.Abs(item.TileY - 16)).First();
            }
            if (visible.Length >= 2) break;
        }
        if (selected is null || target is null)
            throw new InvalidOperationException($"Fixture da Fase 31 não encontrou spawn visível no prado na estação {season}.");
        MapAssets.Definition map = Phase31Map(Phase31MeadowId);
        Point playerTile = Phase31AdjacentOpenTile(selected, Phase31MeadowId, map, target.TileX, target.TileY);
        PublishPhase31Scene(Phase31MeadowId, width, height, scale, dayIndex, selectedSeed,
            selected, items, playerTile, lookAt, anchorY: 150f);
    }

    private void PreparePhase31Grove(int width, int height, int scale)
    {
        const long dayIndex = 14;
        uint selectedSeed = 0;
        ForagingSession? selected = null;
        ActiveForageView? target = null;
        int best = 0;
        for (uint seed = 1; seed <= 64; seed++)
        {
            ForagingSession session = BuildPhase31Session(seed, dayIndex);
            ActiveForageView[] visibleItems = session.ActiveForMap(Phase31GroveId)
                .Where(item => Phase31InZone(Phase31GroveId, "grove", item.TileX, item.TileY)
                    && Phase31InView(item.TileX, item.TileY, Phase31GroveLook))
                .ToArray();
            if (visibleItems.Length == 0) continue;
            int visibleMossy = session.TreesForMap(Phase31GroveId)
                .Count(tree => tree.MossLevel > 0 && Phase31InView(tree.TileX, tree.TileY, Phase31GroveLook));
            if (visibleMossy == 0) continue;
            int score = visibleItems.Length * 4 + visibleMossy * 2
                + (visibleItems.Any(item => item.ItemId == "sunPeach") ? 2 : 0);
            if (score > best)
            {
                best = score;
                selectedSeed = seed;
                selected = session;
                target = visibleItems.OrderBy(item =>
                    Math.Abs(item.TileX - 21) + Math.Abs(item.TileY - 15)).First();
            }
            if (visibleItems.Length >= 2 && visibleMossy >= 2) break;
        }
        if (selected is null || target is null)
            throw new InvalidOperationException("Fixture da Fase 31 não encontrou bosque com musgo e item visíveis no dia 14.");
        MapAssets.Definition map = Phase31Map(Phase31GroveId);
        Point playerTile = Phase31AdjacentOpenTile(selected, Phase31GroveId, map, target.TileX, target.TileY);
        PublishPhase31Scene(Phase31GroveId, width, height, scale, dayIndex, selectedSeed, selected,
            [("hoe", 1), ("axe", 1), ("sunPeach", 1), ("treeMoss", 2), ("sunwillowSeed", 1)],
            playerTile, Phase31GroveLook, anchorY: 150f);
    }

    private void PreparePhase31ShadedAutumn()
    {
        const long dayIndex = 63;
        uint selectedSeed = 0;
        ForagingSession? selected = null;
        ActiveForageView? target = null;
        int best = 0;
        for (uint seed = 1; seed <= 64; seed++)
        {
            ForagingSession session = BuildPhase31Session(seed, dayIndex);
            ActiveForageView[] visible = session.ActiveForMap(Phase31ShadedId)
                .Where(item => Phase31InZone(Phase31ShadedId, "shaded", item.TileX, item.TileY)
                    && Phase31InView(item.TileX, item.TileY, Phase31ShadedLook)
                    && item.ItemId is "amberMorel" or "fireCaps")
                .ToArray();
            if (visible.Length == 0) continue;
            int score = visible.Length * 3 + visible.Select(item => item.ItemId).Distinct().Count() * 2;
            if (score > best)
            {
                best = score;
                selectedSeed = seed;
                selected = session;
                target = visible.OrderBy(item =>
                    Math.Abs(item.TileX - 21) + Math.Abs(item.TileY - 15)).First();
            }
            if (visible.Length >= 2 && visible.Any(item => item.ItemId == "amberMorel")
                && visible.Any(item => item.ItemId == "fireCaps")) break;
        }
        if (selected is null || target is null)
            throw new InvalidOperationException("Fixture da Fase 31 não encontrou cogumelos visíveis no bosque sombrio no outono.");
        MapAssets.Definition map = Phase31Map(Phase31ShadedId);
        Point playerTile = Phase31AdjacentOpenTile(selected, Phase31ShadedId, map, target.TileX, target.TileY);
        PublishPhase31Scene(Phase31ShadedId, 960, 540, 100, dayIndex, selectedSeed, selected,
            [("hoe", 1), ("axe", 1), ("amberMorel", 1), ("fireCaps", 1), ("goldenFern", 2)],
            playerTile, Phase31ShadedLook, anchorY: 150f);
    }

    private void PreparePhase31WinterBushes()
    {
        const long dayIndex = 97;
        uint selectedSeed = 31;
        ForagingSession selected = BuildPhase31Session(selectedSeed, dayIndex);
        int best = -1;
        for (uint seed = 1; seed <= 32; seed++)
        {
            ForagingSession session = BuildPhase31Session(seed, dayIndex);
            int visible = session.ActiveForMap(Phase31BrambleId).Count(item =>
                Phase31InZone(Phase31BrambleId, "bushes", item.TileX, item.TileY)
                && Phase31InView(item.TileX, item.TileY, Phase31BrambleLook));
            if (visible > best)
            {
                best = visible;
                selectedSeed = seed;
                selected = session;
            }
            if (visible >= 2) break;
        }
        MapAssets.Definition map = Phase31Map(Phase31BrambleId);
        ActiveForageView? target = selected.ActiveForMap(Phase31BrambleId)
            .Where(item => Phase31InZone(Phase31BrambleId, "bushes", item.TileX, item.TileY)
                && Phase31InView(item.TileX, item.TileY, Phase31BrambleLook))
            .OrderBy(item => Math.Abs(item.TileX - 27) + Math.Abs(item.TileY - 15))
            .Cast<ActiveForageView?>()
            .FirstOrDefault();
        Point playerTile = target is { } pick
            ? Phase31AdjacentOpenTile(selected, Phase31BrambleId, map, pick.TileX, pick.TileY)
            : Phase31OpenTile(selected, Phase31BrambleId, map, "bushes", 27, 15);
        PublishPhase31Scene(Phase31BrambleId, 960, 540, 100, dayIndex, selectedSeed, selected,
            [("hoe", 1), ("axe", 1), ("winterRoot", 2), ("winterberry", 1), ("goldenFern", 1)],
            playerTile, Phase31BrambleLook, anchorY: 150f);
    }

    private void PreparePhase31UnavailableBush()
    {
        const long dayIndex = 12;
        const uint seed = 31;
        ForagingSession session = BuildPhase31Session(seed, dayIndex);
        MapAssets.Definition map = Phase31Map(Phase31BrambleId);
        Point playerTile = Phase31AdjacentOpenTile(session, Phase31BrambleId, map, 24, 10);
        DemoScene scene = PublishPhase31Scene(Phase31BrambleId, 960, 540, 100, dayIndex, seed, session,
            [("hoe", 1), ("axe", 1), ("springberry", 2)], playerTile, Phase31BrambleUnavailableLook, anchorY: 150f);
        // Arbusto de outono em (24,10) fora da janela sazonal: o feedback real explica a indisponibilidade.
        ForageActionOutcome outcome = scene.CaptureCollectForage(new Point(24, 10));
        if (outcome.Result != ForageActionResult.Unavailable)
            throw new InvalidOperationException("Esperado arbusto fora de estação na captura da Fase 31.");
    }

    private void PreparePhase31Beach(bool dry)
    {
        uint selectedSeed = 0;
        long selectedDay = 0;
        ForagingSession? selected = null;
        ActiveForageView? target = null;
        int best = 0;
        if (dry)
        {
            for (uint seed = 1; seed <= 64; seed++)
            {
                const long day = 10;
                WeatherKind weather = ValleyWeather.Forecast(seed, day);
                if (weather is not (WeatherKind.Sunny or WeatherKind.Wind)) continue;
                ForagingSession session = BuildPhase31Session(seed, day);
                ActiveForageView[] visible = session.ActiveForMap(Phase31BeachId)
                    .Where(item => Phase31InZone(Phase31BeachId, "coast", item.TileX, item.TileY)
                        && Phase31InView(item.TileX, item.TileY, Phase31BeachLook))
                    .ToArray();
                if (visible.Length == 0) continue;
                if (visible.Length > best)
                {
                    best = visible.Length;
                    selectedSeed = seed;
                    selectedDay = day;
                    selected = session;
                    target = visible.OrderBy(item =>
                        Math.Abs(item.TileX - 24) + Math.Abs(item.TileY - 22)).First();
                }
                if (visible.Length >= 2) break;
            }
        }
        else
        {
            for (uint seed = 1; seed <= 64 && selected is null; seed++)
            {
                for (long day = 10; day <= 20; day++)
                {
                    WeatherKind weather = ValleyWeather.Forecast(seed, day);
                    if (weather is not (WeatherKind.Rain or WeatherKind.Storm)) continue;
                    ForagingSession session = BuildPhase31Session(seed, day);
                    ActiveForageView[] visible = session.ActiveForMap(Phase31BeachId)
                        .Where(item => Phase31InZone(Phase31BeachId, "coast", item.TileX, item.TileY)
                            && Phase31InView(item.TileX, item.TileY, Phase31BeachLook))
                        .ToArray();
                    if (visible.Length == 0) continue;
                    bool tideGlass = visible.Any(item => item.ItemId == "tideGlass");
                    int score = visible.Length * 2 + (tideGlass ? 3 : 0);
                    if (score > best)
                    {
                        best = score;
                        selectedSeed = seed;
                        selectedDay = day;
                        selected = session;
                        target = visible.OrderBy(item =>
                            Math.Abs(item.TileX - 24) + Math.Abs(item.TileY - 22)).First();
                    }
                    if (visible.Length >= 2 && tideGlass) break;
                }
            }
        }
        if (selected is null || target is null)
            throw new InvalidOperationException($"Fixture da Fase 31 não encontrou coletáveis visíveis na praia ({(dry ? "seca" : "chuva")}).");
        MapAssets.Definition map = Phase31Map(Phase31BeachId);
        Point playerTile = Phase31AdjacentOpenTile(selected, Phase31BeachId, map, target.TileX, target.TileY);
        PublishPhase31Scene(Phase31BeachId, 960, 540, 100, selectedDay, selectedSeed, selected,
            [("hoe", 1), ("axe", 1), ("tideGlass", 1), ("duneLily", 1), ("goldenFern", 1)],
            playerTile, Phase31BeachLook, anchorY: 130f);
    }

    private void PreparePhase31Event()
    {
        uint selectedSeed = 0;
        long selectedDay = 0;
        ForagingSession? selected = null;
        ActiveForageView? target = null;
        int best = 0;
        for (uint seed = 1; seed <= 48 && best < 2; seed++)
        {
            ForagingSession session = ForagingSession.CreateStarting(_foragingCatalog!, MapDefinitions(), seed, 0);
            for (long day = 1; day <= 22; day++)
            {
                WeatherKind weather = ValleyWeather.Forecast(seed, day);
                session.AdvanceDay(day, weather);
                if (!session.IsEventActive(day)) continue;
                ActiveForageView[] eventItems = session.ActiveForMap(Phase31AmberId)
                    .Where(item => item.EventOnly
                        && Phase31InZone(Phase31AmberId, "event", item.TileX, item.TileY))
                    .ToArray();
                if (eventItems.Length == 0) continue;
                if (eventItems.Length > best)
                {
                    best = eventItems.Length;
                    selectedSeed = seed;
                    selectedDay = day;
                    selected = session;
                    target = eventItems.OrderBy(item =>
                        Math.Abs(item.TileX - 20) + Math.Abs(item.TileY - 15)).First();
                }
                if (best >= 2) break;
            }
        }
        if (selected is null || target is null)
            throw new InvalidOperationException("Fixture da Fase 31 não encontrou evento ecológico com item ativo na clareira âmbar.");
        MapAssets.Definition map = Phase31Map(Phase31AmberId);
        Point playerTile = Phase31AdjacentOpenTile(selected, Phase31AmberId, map, target.TileX, target.TileY);
        Vector2 lookAt = new((target.TileX + 0.5f) * Phase31TileSize,
            (target.TileY + 0.5f) * Phase31TileSize);
        DemoScene scene = PublishPhase31Scene(Phase31AmberId, 960, 540, 100, selectedDay, selectedSeed, selected,
            [("hoe", 1), ("axe", 1), ("amberMorel", 1), ("springberry", 1)],
            playerTile, lookAt, anchorY: 150f);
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
        for (uint seed = 1; seed <= 48 && selected is null; seed++)
        {
            ForagingSession candidate = BuildPlantingPhase31Session(seed, dayIndex);
            WildTreeView[] planted = candidate.TreesForMap(Phase31NurseryId).Where(tree => tree.Planted).ToArray();
            if (planted.Length < 3) continue;
            if (!planted.Any(tree => tree.Mature) || !planted.Any(tree => !tree.Mature)) continue;
            if (!candidate.TreesForMap(Phase31NurseryId).Any(tree => tree.MossLevel > 0)) continue;
            selectedSeed = seed;
            selected = candidate;
        }
        if (selected is null)
            throw new InvalidOperationException("Fixture da Fase 31 não encontrou plantio com estágios e musgo no viveiro.");
        MapAssets.Definition map = Phase31Map(Phase31NurseryId);
        Point playerTile = Phase31OpenTile(selected, Phase31NurseryId, map, "planting", 17, 15);
        PublishPhase31Scene(Phase31NurseryId, 960, 540, 100, dayIndex, selectedSeed, selected,
            [("hoe", 1), ("axe", 1), ("sunwillowSeed", 2), ("ironoakSeed", 1), ("mistpineSeed", 1)],
            playerTile, Phase31NurseryLook, anchorY: 150f);
    }

    private void PreparePhase31InventoryFull()
    {
        const long dayIndex = 12;
        uint selectedSeed = 0;
        ForagingSession? selected = null;
        ActiveForageView? target = null;
        for (uint seed = 1; seed <= 96 && selected is null; seed++)
        {
            ForagingSession session = BuildPhase31Session(seed, dayIndex);
            ActiveForageView? candidate = session.ActiveForMap(Phase31MeadowId)
                .FirstOrDefault(item => Phase31InZone(Phase31MeadowId, "clearing", item.TileX, item.TileY));
            if (candidate is null) continue;
            selectedSeed = seed;
            selected = session;
            target = candidate;
        }
        if (selected is null || target is null)
            throw new InvalidOperationException("Fixture da Fase 31 não encontrou item no prado para inventário cheio.");
        MapAssets.Definition map = Phase31Map(Phase31MeadowId);
        Point playerTile = Phase31AdjacentOpenTile(selected, Phase31MeadowId, map, target.TileX, target.TileY);
        Vector2 lookAt = new((target.TileX + 0.5f) * Phase31TileSize, (target.TileY + 0.5f) * Phase31TileSize);
        DemoScene scene = PublishPhase31Scene(Phase31MeadowId, 960, 540, 100, dayIndex, selectedSeed, selected,
            Phase31FullInventory, playerTile, lookAt, anchorY: 150f);
        ForageActionOutcome outcome = scene.CaptureCollectForage(new Point(target.TileX, target.TileY));
        if (outcome.Result != ForageActionResult.InventoryFull)
            throw new InvalidOperationException($"Esperado inventário cheio na captura, obtido {outcome.Result}.");
    }

    private void PreparePhase31InventoryMenu()
    {
        const long dayIndex = 12;
        const uint seed = 31;
        ForagingSession session = BuildPhase31Session(seed, dayIndex);
        MapAssets.Definition map = Phase31Map(Phase31MeadowId);
        Point playerTile = Phase31OpenTile(session, Phase31MeadowId, map, "clearing", 17, 11);
        PublishPhase31Scene(Phase31MeadowId, 960, 540, 100, dayIndex, seed, session,
            Phase31MenuItems, playerTile, Phase31MeadowHubLook, anchorY: 150f);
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

    private DemoScene PublishPhase31Scene(string mapId, int width, int height, int scale, long dayIndex, uint seed,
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
        int mapIndex = FindCaptureMap(mapId);
        Vector2 position = new(playerTile.X * Phase31TileSize, playerTile.Y * Phase31TileSize);
        DemoScene scene = PublishCaptureScene(mapIndex, position);
        scene.CaptureLookAt(lookAt, anchorY);
        if (_weather.Today != WeatherKind.Sunny)
            scene.CaptureWarmVisuals(TimeSpan.FromMilliseconds(33), 30);
        return scene;
    }

    private MapAssets.Definition Phase31Map(string mapId) =>
        _maps[FindCaptureMap(mapId)].Data;

    private static bool Phase31InView(int tileX, int tileY, Vector2 lookAt)
    {
        int centerX = (int)MathF.Floor(lookAt.X / Phase31TileSize);
        int centerY = (int)MathF.Floor(lookAt.Y / Phase31TileSize);
        return Math.Abs(tileX - centerX) <= 13
            && tileY >= centerY - 8
            && tileY <= centerY + 7;
    }

    private ForagingSession BuildPhase31Session(uint seed, long dayIndex)
    {
        ForagingSession session = ForagingSession.CreateStarting(_foragingCatalog!, MapDefinitions(), seed, 0);
        for (long day = 1; day <= dayIndex; day++)
            session.AdvanceDay(day, ValleyWeather.Forecast(seed, day));
        return session;
    }

    private ForagingSession BuildPlantingPhase31Session(uint seed, long dayIndex)
    {
        MapAssets.Definition map = Phase31Map(Phase31NurseryId);
        ForagingSession session = ForagingSession.CreateStarting(_foragingCatalog!, MapDefinitions(), seed, 0);
        Inventory seeds = CreateCaptureSession(0, ("sunwillowSeed", 1), ("ironoakSeed", 1), ("mistpineSeed", 1)).Inventory;
        PlantPhase31Wild(session, Phase31NurseryId, map, seeds, "sunwillowSeed", day: 0);
        for (long day = 1; day <= dayIndex; day++)
        {
            session.AdvanceDay(day, ValleyWeather.Forecast(seed, day));
            if (day == 5) PlantPhase31Wild(session, Phase31NurseryId, map, seeds, "ironoakSeed", day);
            if (day == 13) PlantPhase31Wild(session, Phase31NurseryId, map, seeds, "mistpineSeed", day);
        }
        return session;
    }

    private void PlantPhase31Wild(ForagingSession session, string mapId, MapAssets.Definition map, Inventory seeds,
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
                if (map.Map.IsSolid(x, y) || session.IsTileReserved(mapId, x, y)) continue;
                if (session.ActiveForMap(mapId).Any(item => item.TileX == x && item.TileY == y))
                    continue;
                if (session.TreesForMap(mapId).Any(tree =>
                        Math.Abs(tree.TileX - x) <= 2 && Math.Abs(tree.TileY - y) <= 2)) continue;
                ForageActionOutcome outcome = session.PlantWildSeed(mapId, x, y, seedItemId,
                    day, seeds, _farmingAssets!.Items);
                if (outcome.Result == ForageActionResult.Planted) return;
            }
        }
        throw new InvalidOperationException($"Não foi possível plantar '{seedItemId}' na fixture da Fase 31.");
    }

    private bool Phase31InZone(string mapId, string zoneKind, int tileX, int tileY)
    {
        MapAssets.Definition map = Phase31Map(mapId);
        return map.ForageZones.Any(zone => string.Equals(zone.ZoneKind, zoneKind, StringComparison.Ordinal)
            && zone.TileBounds.Contains(tileX, tileY));
    }

    private Point Phase31OpenTile(ForagingSession session, string mapId, MapAssets.Definition map, string zoneKind,
        int preferredX, int preferredY) =>
        Phase31FindOpenTile(session, mapId, map, zoneKind, preferredX, preferredY, requireClearNeighbors: true);

    private Point Phase31AdjacentOpenTile(ForagingSession session, string mapId, MapAssets.Definition map,
        int targetX, int targetY)
    {
        foreach (int dy in new[] { 0, -1, 1, -2, 2 })
        {
            foreach (int dx in new[] { -1, 1, 0, -2, 2 })
            {
                int x = targetX + dx;
                int y = targetY + dy;
                if (map.Map.IsSolid(x, y) || session.IsTileReserved(mapId, x, y)) continue;
                if (Phase31IsOccupied(session, mapId, map, x, y)) continue;
                return new Point(x, y);
            }
        }
        return new Point(targetX, targetY);
    }

    private Point Phase31FindOpenTile(ForagingSession session, string mapId, MapAssets.Definition map, string zoneKind,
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
                if (map.Map.IsSolid(x, y) || session.IsTileReserved(mapId, x, y)) continue;
                if (Phase31IsOccupied(session, mapId, map, x, y)) continue;
                if (requireClearNeighbors)
                {
                    bool clear = true;
                    for (int ny = y - 1; ny <= y + 1 && clear; ny++)
                        for (int nx = x - 1; nx <= x + 1; nx++)
                            if (Phase31IsOccupied(session, mapId, map, nx, ny) || map.Map.IsSolid(nx, ny))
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

    private static bool Phase31IsOccupied(ForagingSession session, string mapId, MapAssets.Definition map, int x, int y)
    {
        if (x < 0 || y < 0 || x >= map.Map.Width || y >= map.Map.Height) return true;
        if (session.TreesForMap(mapId).Any(tree => tree.Stage >= 1
                && tree.TileX == x && tree.TileY == y)) return true;
        if (session.ActiveForMap(mapId).Any(item => item.TileX == x && item.TileY == y))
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
