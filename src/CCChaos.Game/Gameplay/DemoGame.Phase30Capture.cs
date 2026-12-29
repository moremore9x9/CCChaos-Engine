using CCChaos.Engine.Rendering;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;
using CCChaos.Game.Farming.FruitTrees;
using CCChaos.Game.Fishing;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>
/// Modo opt-in de evidências visuais da Fase 30 — Pesca. Monta fixtures reais em um processo
/// isolado e grava HUDs, minijogo, inventário e coleção pelos passes normais do jogo.
/// A arte provisória não substitui a revisão estética do proprietário.
/// </summary>
internal sealed partial class DemoGame
{
    private const int Phase30CaptureCount = 9;
    private const long Phase30CaptureDay = 5;
    private const long Phase30CollectionDay = 130;
    private const long Phase30SummerDay = 33;
    private const int Phase30CaptureHour = 10;

    private static readonly (string ItemId, int Quantity)[] Phase30GearItems =
    [
        ("carbonRod", 1), ("bambooRod", 1), ("fiberglassRod", 1), ("bait", 12),
        ("lureBait", 8), ("treasureBait", 4), ("bobber", 1), ("spinnerTackle", 1),
        ("crabPot", 2), ("sunkenChest", 1), ("ancientCoin", 1), ("oldBoot", 1),
    ];

    private static readonly (string ItemId, int Quantity)[] Phase30ScaledItems =
    [
        ("fiberglassRod", 1), ("bait", 9), ("lureBait", 6), ("treasureBait", 3),
        ("bobber", 1), ("spinnerTackle", 1), ("crabPot", 1), ("oldBoot", 1),
        ("discardedCan", 1), ("driftwood", 1), ("greenAlgae", 2), ("seaweed", 2),
    ];

    private static readonly (string ItemId, int Count, double SizeCm, CropQuality Quality, long Day,
        string RegionId, FishingCatchMethod Method)[] Phase30CollectionRecords =
    [
        ("carp", 4, 56.4, CropQuality.Gold, 12, "farm.lake", FishingCatchMethod.CrabPot),
        ("sunfish", 3, 34.8, CropQuality.Gold, 9, "farm.eastPond", FishingCatchMethod.Rod),
        ("bass", 2, 61.2, CropQuality.Gold, 16, "farm.lake", FishingCatchMethod.Rod),
        ("catfish", 2, 76.5, CropQuality.Gold, 60, "farm.lake", FishingCatchMethod.Rod),
        ("trout", 2, 64.0, CropQuality.Silver, 40, "farm.lake", FishingCatchMethod.Rod),
        ("pike", 2, 84.7, CropQuality.Gold, 46, "farm.lake", FishingCatchMethod.Rod),
        ("salmon", 1, 93.5, CropQuality.Gold, 62, "farm.lake", FishingCatchMethod.Rod),
        ("sturgeon", 1, 138.2, CropQuality.Gold, 42, "farm.lake", FishingCatchMethod.Rod),
        ("flounder", 2, 54.6, CropQuality.Silver, 10, "farm.eastPond", FishingCatchMethod.Rod),
        ("herring", 2, 49.1, CropQuality.Gold, 100, "farm.eastPond", FishingCatchMethod.Rod),
        ("perch", 3, 46.3, CropQuality.Gold, 104, "farm.eastPond", FishingCatchMethod.CrabPot),
        ("eel", 1, 88.8, CropQuality.Gold, 58, "farm.lake", FishingCatchMethod.Rod),
        ("moonfish", 1, 104.5, CropQuality.Iridium, 74, "farm.lake", FishingCatchMethod.Rod),
        ("goldenKoi", 1, 97.6, CropQuality.Iridium, 38, "farm.lake", FishingCatchMethod.Rod),
    ];

    private readonly string? _phase30CaptureDirectory;
    private string _phase30CaptureFileName = "";
    private int _phase30CaptureIndex = -1;
    private bool _phase30CapturePending;
    private bool _phase30CaptureFinished;

    private bool Phase30CaptureCompleted => _phase30CaptureFinished;

    private void UpdatePhase30Capture()
    {
        if (_phase30CaptureFinished || _phase30CapturePending) return;
        int next = _phase30CaptureIndex + 1;
        if (next >= Phase30CaptureCount) return;
        _phase30CaptureIndex = next;
        PreparePhase30Capture(next);
        _phase30CapturePending = true;
    }

    private void PreparePhase30Capture(int stage)
    {
        _phase30CaptureFileName = stage switch
        {
            0 => "01-hud-espera-lago-960x540.png",
            1 => "02-hud-mordida-lago-leste-960x540.png",
            2 => "03-minijogo-peixe-tesouro-960x540.png",
            3 => "04-inventario-equipamento-960x540.png",
            4 => "05-colecoes-peixes-960x540.png",
            5 => "06-inventario-ui150-960x540.png",
            6 => "07-colecoes-peixes-ui75-960x540.png",
            7 => "08-minijogo-peixe-tesouro-480x270.png",
            8 => "09-carregamento-lancamento-960x540.png",
            _ => throw new ArgumentOutOfRangeException(nameof(stage)),
        };

        switch (stage)
        {
            case 0:
                PreparePhase30WorldHud(960, 540, 100, Phase30CaptureDay, 10,
                    FishingPhase.Waiting, "bass", "farm.lake",
                    16, 50, 2, 3.2, 47.5, new Vector2(16 * 16, 48 * 16),
                    new Vector2(16.5f * 16, 51.5f * 16), TimeSpan.FromSeconds(2.6));
                break;
            case 1:
                PreparePhase30WorldHud(960, 540, 100, Phase30CaptureDay, 10,
                    FishingPhase.BiteWindow, "sunfish", "farm.eastPond",
                    83, 44, 1, 0.8, 31.2, new Vector2(83 * 16, 43 * 16),
                    new Vector2(83.5f * 16, 46.5f * 16), TimeSpan.FromSeconds(0.62));
                break;
            case 2:
                PreparePhase30Minigame(960, 540, 100, Phase30CaptureDay, 10,
                    "bass", "farm.lake", 16, 50, 2, 61.2,
                    new Vector2(16 * 16, 48 * 16), new Vector2(16.5f * 16, 51.5f * 16));
                break;
            case 3:
                PreparePhase30InventoryMenu(960, 540, 100, Phase30CaptureDay, Phase30GearItems);
                break;
            case 4:
                PreparePhase30CollectionsMenu(960, 540, 100, Phase30CollectionDay);
                break;
            case 5:
                PreparePhase30InventoryMenu(960, 540, 150, Phase30CaptureDay, Phase30ScaledItems);
                break;
            case 6:
                PreparePhase30CollectionsMenu(960, 540, 75, Phase30CollectionDay);
                break;
            case 7:
                PreparePhase30Minigame(480, 270, 100, Phase30SummerDay, 10,
                    "goldenKoi", "farm.lake", 16, 52, 4, 97.6,
                    new Vector2(16 * 16, 48 * 16), new Vector2(16.5f * 16, 51.5f * 16));
                break;
            case 8:
                PreparePhase30Casting(960, 540, 100, Phase30CaptureDay, 10,
                    new Vector2(16 * 16, 48 * 16), new Vector2(16.5f * 16, 51.5f * 16), 0.995f);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(stage));
        }
    }

    private void ApplyPhase30GraphicsAndScale(int width, int height, int scale)
    {
        ClosePlayerMenu();
        if (!_graphics.IsFullScreen)
        {
            _graphics.PreferredBackBufferWidth = width;
            _graphics.PreferredBackBufferHeight = height;
            _graphics.ApplyChanges();
        }
        if (_uiState.UiScalePercent != scale) RebuildUiScale(scale);
    }

    private void SetPhase30CaptureClock(long dayIndex, int hour)
    {
        long ticks = checked(dayIndex * GameCalendar.DayLengthTicks
            + (hour - GameCalendar.StartHour) * TimeSpan.TicksPerHour);
        _simulationClock.RestoreState(_simulationClock.CaptureState() with { WorldTicks = ticks });
        _weather = ValleyWeather.Create(0x556AEDC1u, dayIndex).OverrideToday(WeatherKind.Sunny);
        RefreshCalendarText(force: true);
    }

    private void PreparePhase30WorldInventory()
    {
        _farming = CreateCaptureSession(Phase30CaptureDay, Phase30GearItems);
        _fruitTrees = FruitTreeCollection.Create();
        _uiState.ResetHotbar();
        RefreshCaptureUi();
        _uiState.SelectHotbar(0);
    }

    private void PreparePhase30WorldHud(int width, int height, int scale, long dayIndex, int hour,
        FishingPhase phase, string speciesId, string regionId, int tileX, int tileY,
        int depth, double biteSeconds, double sizeCm, Vector2 position, Vector2 lookAt, TimeSpan timer)
    {
        ApplyPhase30GraphicsAndScale(width, height, scale);
        SetPhase30CaptureClock(dayIndex, hour);
        _simulationClock.Pause();
        PreparePhase30WorldInventory();
        _fishing = CreatePhase30FishingState();
        FishingEncounter encounter = CreatePhase30Encounter(speciesId, regionId, tileX, tileY, depth,
            biteSeconds, sizeCm, dayIndex, hour, 0x30A1UL);
        int farmIndex = FindCaptureMap("farm");
        DemoScene scene = PublishCaptureScene(farmIndex, position, _fishing);
        _playerProfile = new PlayerProfile(1, "Produtor", "Fazenda", "Frutas", 0);
        scene.CaptureSetFishing(phase, encounter, null, timer, new Point(0, 1));
        scene.CaptureLookAt(lookAt);
    }

    private void PreparePhase30Casting(int width, int height, int scale, long dayIndex, int hour,
        Vector2 position, Vector2 lookAt, float castPower)
    {
        ApplyPhase30GraphicsAndScale(width, height, scale);
        SetPhase30CaptureClock(dayIndex, hour);
        _simulationClock.Pause();
        PreparePhase30WorldInventory();
        _fishing = CreatePhase30FishingState();
        int farmIndex = FindCaptureMap("farm");
        DemoScene scene = PublishCaptureScene(farmIndex, position, _fishing);
        _playerProfile = new PlayerProfile(1, "Produtor", "Fazenda", "Frutas", 0);
        scene.CaptureSetFishing(FishingPhase.Casting, null, null, TimeSpan.Zero, new Point(0, 1), castPower);
        scene.CaptureLookAt(lookAt);
    }

    private void PreparePhase30Minigame(int width, int height, int scale, long dayIndex, int hour,
        string speciesId, string regionId, int tileX, int tileY, int depth, double sizeCm,
        Vector2 position, Vector2 lookAt)
    {
        ApplyPhase30GraphicsAndScale(width, height, scale);
        SetPhase30CaptureClock(dayIndex, hour);
        _simulationClock.Pause();
        PreparePhase30WorldInventory();
        _fishing = CreatePhase30FishingState();
        (FishingEncounter encounter, FishingMinigame minigame) = CreatePhase30MinigameFixture(
            speciesId, regionId, tileX, tileY, depth, dayIndex, sizeCm);
        int farmIndex = FindCaptureMap("farm");
        DemoScene scene = PublishCaptureScene(farmIndex, position, _fishing);
        _playerProfile = new PlayerProfile(1, "Produtor", "Fazenda", "Frutas", 0);
        scene.CaptureSetFishing(FishingPhase.Minigame, encounter, minigame, TimeSpan.Zero, new Point(0, 1));
        scene.CaptureLookAt(lookAt);
    }

    private void PreparePhase30InventoryMenu(int width, int height, int scale, long dayIndex,
        (string ItemId, int Quantity)[] items)
    {
        ApplyPhase30GraphicsAndScale(width, height, scale);
        SetPhase30CaptureClock(dayIndex, Phase30CaptureHour);
        _simulationClock.Pause();
        _fishing = FishingState.CreateEmpty();
        _farming = CreateCaptureSession(dayIndex, items);
        _fruitTrees = FruitTreeCollection.Create();
        _uiState.ResetHotbar();
        RefreshCaptureUi();
        _uiState.SelectHotbar(0);
        int farmIndex = FindCaptureMap("farm");
        DemoScene scene = PublishCaptureScene(farmIndex, new Vector2(16 * 16, 48 * 16), _fishing);
        scene.CaptureLookAt(new Vector2(16.5f * 16, 51.5f * 16));
        _playerProfile = new PlayerProfile(1, "Produtor", "Fazenda", "Frutas", 0);
        OpenPhase30Menu(PlayerMenuPage.Inventory, 0);
    }

    private void PreparePhase30CollectionsMenu(int width, int height, int scale, long dayIndex)
    {
        ApplyPhase30GraphicsAndScale(width, height, scale);
        SetPhase30CaptureClock(dayIndex, Phase30CaptureHour);
        _simulationClock.Pause();
        _fishing = CreatePhase30FishingState();
        PopulatePhase30CollectionRecords(_fishing);
        _farming = CreateCaptureSession(dayIndex, Phase30GearItems);
        _fruitTrees = FruitTreeCollection.Create();
        _uiState.ResetHotbar();
        RefreshCaptureUi();
        int farmIndex = FindCaptureMap("farm");
        DemoScene scene = PublishCaptureScene(farmIndex, new Vector2(16 * 16, 48 * 16), _fishing);
        scene.CaptureLookAt(new Vector2(16.5f * 16, 51.5f * 16));
        _playerProfile = new PlayerProfile(1, "Produtor", "Fazenda", "Frutas", 0);
        OpenPhase30Menu(PlayerMenuPage.Collections, 1);
    }

    private void OpenPhase30Menu(PlayerMenuPage page, int category)
    {
        ClosePlayerMenu();
        OpenPlayerMenu();
        _playerMenu.SelectPage(page);
        _playerMenu.Category = category;
        _playerMenu.Pointer = null;
        _playerMenu.Focus = -1;
        _playerMenu.Prompt = PlayerMenuPrompt.None;
    }

    private FishingState CreatePhase30FishingState()
    {
        FishingCatalog catalog = _fishingCatalog
            ?? throw new InvalidOperationException("Catálogo de pesca indisponível na captura da Fase 30.");
        FishingState state = FishingState.CreateEmpty();
        state.TryEquipRod("carbonRod", catalog);
        state.TryAttachBait("treasureBait", catalog);
        state.TryAttachTackle("bobber", catalog);
        return state;
    }

    private void PopulatePhase30CollectionRecords(FishingState state)
    {
        foreach ((string itemId, int count, double sizeCm, CropQuality quality, long day,
            string regionId, FishingCatchMethod method) in Phase30CollectionRecords)
        {
            for (int index = 0; index < count; index++)
                state.RecordCatch(itemId, sizeCm, quality, regionId, day, method);
        }
    }

    private FishingEncounter CreatePhase30Encounter(string speciesId, string regionId, int tileX, int tileY,
        int depth, double biteSeconds, double sizeCm, long dayIndex, int hour, ulong seed)
    {
        FishingCatalog catalog = _fishingCatalog
            ?? throw new InvalidOperationException("Catálogo de pesca indisponível na captura da Fase 30.");
        if (!catalog.TryGetSpecies(speciesId, out FishingSpeciesDefinition? species) || species is null)
            throw new InvalidOperationException($"Espécie '{speciesId}' ausente na fixture da Fase 30.");
        int minuteOfDay = (hour - GameCalendar.StartHour) * 60;
        return new FishingEncounter(seed, 1, regionId, tileX, tileY, depth, species, biteSeconds, sizeCm,
            dayIndex, GameDate.FromDayIndex(dayIndex).SeasonIndex, minuteOfDay, WeatherKind.Sunny);
    }

    private (FishingEncounter Encounter, FishingMinigame Minigame) CreatePhase30MinigameFixture(
        string speciesId, string regionId, int tileX, int tileY, int depth, long dayIndex, double sizeCm)
    {
        FishingCatalog catalog = _fishingCatalog
            ?? throw new InvalidOperationException("Catálogo de pesca indisponível na captura da Fase 30.");
        if (!catalog.TryGetSpecies(speciesId, out FishingSpeciesDefinition? species) || species is null)
            throw new InvalidOperationException($"Espécie '{speciesId}' ausente na fixture da Fase 30.");
        FishingBehaviorDefinition profile = catalog.GetBehavior(species.Behavior);
        FishingMinigame? selected = null;
        ulong selectedSeed = 1;
        for (ulong seed = 1; seed <= 4096 && selected is null; seed++)
        {
            var candidate = new FishingMinigame(seed, catalog.Minigame, species, 0.05, 0.85, profile,
                treasureChanceBonus: 1.0);
            if (!candidate.TreasureScheduled) continue;
            for (int step = 0; step < 300 && !candidate.IsFinished; step++)
            {
                if (candidate.Progress is >= 0.48 and <= 0.76 && candidate.TreasurePresent
                    && !candidate.TreasureCollected && candidate.TreasureElapsed < 5.2
                    && Math.Abs(candidate.TreasureY - candidate.FishY) > 0.16
                    && Math.Abs(candidate.TreasureY - candidate.BarY) > 0.10)
                {
                    selected = candidate;
                    selectedSeed = seed;
                    break;
                }
                candidate.Step(Phase30MinigameHeld(candidate));
            }
        }
        if (selected is null)
        {
            selectedSeed = 1;
            selected = new FishingMinigame(selectedSeed, catalog.Minigame, species, 0.05, 0.85, profile,
                treasureChanceBonus: 1.0);
            for (int step = 0; step < 300 && !selected.IsFinished; step++)
            {
                if (selected.TreasurePresent && selected.Progress >= 0.5) break;
                selected.Step(Phase30MinigameHeld(selected));
            }
        }
        FishingEncounter encounter = CreatePhase30Encounter(speciesId, regionId, tileX, tileY, depth,
            3.1, sizeCm, dayIndex, Phase30CaptureHour, selectedSeed);
        return (encounter, selected);
    }

    private static bool Phase30MinigameHeld(FishingMinigame minigame) =>
        (minigame.FishY - minigame.BarY) - 0.25 * minigame.BarVelocity < 0;

    private void CapturePhase30Frame(SpriteRenderer renderer)
    {
        if (_phase30CaptureDirectory is null || !_phase30CapturePending) return;
        string path = Path.Combine(_phase30CaptureDirectory, _phase30CaptureFileName);
        using (var stream = new FileStream(path, FileMode.CreateNew))
            renderer.CaptureFrame(stream);
        _phase30CapturePending = false;
        if (_phase30CaptureIndex == Phase30CaptureCount - 1) _phase30CaptureFinished = true;
    }
}
