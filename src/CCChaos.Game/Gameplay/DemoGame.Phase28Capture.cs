using CCChaos.Engine.Rendering;
using CCChaos.Engine.Simulation;
using CCChaos.Engine.World;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;
using CCChaos.Game.Farming.FruitTrees;
using CCChaos.Game.Farming.Greenhouse;
using CCChaos.Game.Fishing;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>
/// Modo opt-in de evidências visuais da Fase 28. Prepara fixtures reais em um processo
/// isolado, renderiza cada estado pelos passes normais do jogo e grava um PNG por cenário.
/// Não altera as regras de gameplay nem substitui a revisão visual do proprietário.
/// </summary>
internal sealed partial class DemoGame
{
    private const int Phase28CaptureCount = 15;

    private static readonly string[] Phase28FertilizerItems =
    [
        "fertilizerQualityBasic", "fertilizerQualityQuality", "fertilizerQualityDeluxe",
        "fertilizerSpeedBasic", "fertilizerSpeedQuality", "fertilizerSpeedDeluxe",
        "fertilizerRetainingBasic", "fertilizerRetainingQuality", "fertilizerRetainingDeluxe",
    ];

    private static readonly string[] Phase28SaplingItems =
    [
        "apricotSapling", "cherrySapling", "bananaSapling", "mangoSapling",
        "orangeSapling", "peachSapling", "appleSapling", "pomegranateSapling",
    ];

    private static readonly string[] Phase28FruitItems =
    [
        "apricot", "cherry", "banana", "mango", "orange", "peach", "apple", "pomegranate",
    ];

    private readonly string? _phase28CaptureDirectory;
    private readonly string[] _phase28CaptureLines = ["", ""];
    private string _phase28CaptureFileName = "";
    private int _phase28CaptureIndex = -1;
    private bool _phase28CapturePending;
    private bool _phase28CaptureFinished;

    private bool Phase28CaptureCompleted => _phase28CaptureFinished;

    private void UpdatePhase28Capture()
    {
        if (_phase28CaptureFinished || _phase28CapturePending) return;
        int next = _phase28CaptureIndex + 1;
        if (next >= Phase28CaptureCount) return;
        _phase28CaptureIndex = next;
        PreparePhase28Capture(next);
        _phase28CapturePending = true;
    }

    private void PreparePhase28Capture(int stage)
    {
        _phase28CaptureFileName = stage switch
        {
            0 => "01-fertilizers-inventory.png",
            1 => "02-sprinklers-inventory.png",
            2 => "03-farm-sprinklers-working.png",
            3 => "04-saplings-inventory.png",
            4 => "05-farm-fruit-tree-stages.png",
            5 => "06-fruits-inventory.png",
            6 => "07-greenhouse-accessible-farm.png",
            7 => "08-greenhouse-restored-interior.png",
            8 => "09-narrative-gate-unrestored.png",
            9 => "10-narrative-gate-restored.png",
            10 => "11-outdoor-dead-crop-after-season.png",
            11 => "12-outdoor-multiseason-crop-survived.png",
            12 => "13-outdoor-fertilizer-expired.png",
            13 => "14-greenhouse-fertilizer-persisted.png",
            14 => "15-greenhouse-peripheral-trees.png",
            _ => throw new ArgumentOutOfRangeException(nameof(stage)),
        };
        switch (stage)
        {
            case 0: PrepareFertilizerInventory(); break;
            case 1: PrepareSprinklerInventory(); break;
            case 2: PrepareWorkingSprinklers(); break;
            case 3: PrepareSaplingInventory(); break;
            case 4: PrepareFruitTreeStages(); break;
            case 5: PrepareFruitInventory(); break;
            case 6: PrepareGreenhouseExterior(); break;
            case 7: PrepareGreenhouseRestoredInterior(); break;
            case 8: PrepareNarrativeGateBlocked(); break;
            case 9: PrepareNarrativeGateRestoredTechnical(); break;
            case 10: PrepareDeadOutdoorCrop(); break;
            case 11: PrepareSurvivingMultiseasonCrop(); break;
            case 12: PrepareExpiredOutdoorFertilizer(); break;
            case 13: PreparePersistentGreenhouseFertilizer(); break;
            case 14: PrepareGreenhousePeripheralTrees(); break;
            default: throw new ArgumentOutOfRangeException(nameof(stage));
        }
    }

    private void SetCaptureAnnotation(string line1, string line2)
    {
        float maxWidth = _uiState.LogicalSize.X - 8;
        _phase28CaptureLines[0] = FitCaptureLine(line1, maxWidth);
        _phase28CaptureLines[1] = FitCaptureLine(line2, maxWidth);
        _playerProfile = new PlayerProfile(1, "Produtor", "Fazenda", "Frutas", 0);
    }

    /// <summary>
    /// Em escalas altas da UI a largura lógica cai (320 em 150%); encurta apenas a legenda
    /// diagnóstica para caber no raster, sem alterar o cenário capturado.
    /// </summary>
    private string FitCaptureLine(string line, float maxWidth)
    {
        if (_font!.MeasureString(line).X <= maxWidth) return line;
        const string ellipsis = "...";
        for (int end = line.Length; end > 0; end--)
        {
            string candidate = line[..end].TrimEnd() + ellipsis;
            if (_font.MeasureString(candidate).X <= maxWidth) return candidate;
        }
        return ellipsis;
    }

    private void SetCaptureDay(long dayIndex)
    {
        SimulationClockState state = _simulationClock.CaptureState() with
        {
            WorldTicks = checked(dayIndex * GameCalendar.DayLengthTicks),
        };
        _simulationClock.RestoreState(state);
        RefreshCalendarText(force: true);
    }

    private void DrawPhase28CaptureAnnotation(SpriteRenderer renderer)
    {
        if (_phase28CaptureDirectory is null || !_phase28CapturePending) return;
        Rectangle bounds = new(0, 0, _uiState.LogicalSize.X, 25);
        renderer.DrawRectangle(bounds, new Color(0, 0, 0, 225));
        renderer.DrawText(_font!, _phase28CaptureLines[0], new Vector2(4, 2), Color.White);
        renderer.DrawText(_font!, _phase28CaptureLines[1], new Vector2(4, 13), Color.LightYellow);
    }

    private void CapturePhase28Frame(SpriteRenderer renderer)
    {
        if (_phase28CaptureDirectory is null || !_phase28CapturePending) return;
        string path = Path.Combine(_phase28CaptureDirectory, _phase28CaptureFileName);
        using (var stream = new FileStream(path, FileMode.CreateNew))
            renderer.CaptureFrame(stream);
        _phase28CapturePending = false;
        if (_phase28CaptureIndex == Phase28CaptureCount - 1) _phase28CaptureFinished = true;
    }

    private FarmingSession CreateCaptureSession(long lastProcessedDay,
        params (string ItemId, int Quantity)[] items)
    {
        if (items.Length > Inventory.SlotCount)
            throw new InvalidOperationException("Fixture de inventário excede os 12 slots.");
        FarmingAssets assets = _farmingAssets!;
        var slots = new InventorySlotSaveData[Inventory.SlotCount];
        for (int index = 0; index < slots.Length; index++)
        {
            slots[index] = new InventorySlotSaveData();
            if (index < items.Length)
                slots[index] = new InventorySlotSaveData
                {
                    ItemId = items[index].ItemId,
                    Quantity = items[index].Quantity,
                };
        }
        var state = new FarmingStateSaveData
        {
            LastProcessedDay = lastProcessedDay,
            Inventory = new InventorySaveData { Slots = slots },
            Areas = [],
        };
        return FarmingSession.Restore(state, assets.Items, assets.Crops, assets.Farmland, assets.Messages);
    }

    private static (string ItemId, int Quantity)[] CaptureTools(bool includePickaxe = true) =>
        includePickaxe
            ? [("hoe", 1), ("wateringCan", 1), ("axe", 1), ("pickaxe", 1)]
            : [("hoe", 1), ("wateringCan", 1), ("axe", 1)];

    private void ResetCaptureWorld()
    {
        _worldState = new WorldState();
        InitializeWorldAreas(_worldState);
    }

    private int FindCaptureMap(string mapId)
    {
        for (int index = 0; index < _maps.Length; index++)
            if (string.Equals(_maps[index].Id, mapId, StringComparison.Ordinal)) return index;
        throw new InvalidOperationException($"Mapa '{mapId}' não encontrado.");
    }

    private DemoScene PublishCaptureScene(int mapIndex, Vector2? initialPosition = null,
        FishingState? fishing = null)
    {
        DemoScene scene = CreateScene(sceneIndex: mapIndex, farming: _farming,
            fruitTrees: _fruitTrees, worldState: _worldState, initialPosition: initialPosition,
            fishing: fishing ?? _fishing);
        scene.HideDemoMarkers = true;
        PublishScene(scene, mapIndex);
        _uiState.RefreshInventory(_farming!.Inventory, _farming.Items);
        RefreshCalendarText(force: true);
        return scene;
    }

    private void RefreshCaptureUi()
    {
        _uiState.RefreshInventory(_farming!.Inventory, _farming.Items);
        RefreshCalendarText(force: true);
    }

    private void SetCaptureFarmTile(string areaId, int tileX, int tileY, FarmTileState state)
    {
        _farming!.State.SetTile(areaId, tileX, tileY, state,
            _farmingAssets!.Crops, _farmingAssets.Farmland);
    }

    private static AreaClimate CaptureClimate(string areaId) =>
        string.Equals(areaId, GreenhouseDefinition.AreaId, StringComparison.Ordinal)
            ? AreaClimate.Protected
            : AreaClimate.Outdoor;

    private Point? FindClearFarmBlock(DemoScene scene, int width, int height)
    {
        foreach (FarmRegionDefinition region in _farmingAssets!.Farmland.Regions)
        {
            if (!string.Equals(region.AreaId, "farm", StringComparison.Ordinal)) continue;
            for (int tileY = region.TileY; tileY + height <= region.TileY + region.Height; tileY++)
                for (int tileX = region.TileX; tileX + width <= region.TileX + region.Width; tileX++)
                    if (IsClearBlock(scene, tileX, tileY, width, height)) return new Point(tileX, tileY);
        }
        return null;
    }

    private Point? FindClearGreenhouseBlock(DemoScene scene, int width, int height)
    {
        foreach (FarmRegionDefinition region in _farmingAssets!.Farmland.Regions)
        {
            if (!string.Equals(region.AreaId, GreenhouseDefinition.AreaId, StringComparison.Ordinal)) continue;
            for (int tileY = region.TileY; tileY + height <= region.TileY + region.Height; tileY++)
                for (int tileX = region.TileX; tileX + width <= region.TileX + region.Width; tileX++)
                    if (IsClearBlock(scene, tileX, tileY, width, height)) return new Point(tileX, tileY);
        }
        return null;
    }

    private bool IsClearBlock(DemoScene scene, int tileX, int tileY, int width, int height)
    {
        for (int y = tileY; y < tileY + height; y++)
            for (int x = tileX; x < tileX + width; x++)
                if (scene.CaptureIsSolid(x, y) || scene.CaptureIsOccupied(x, y)) return false;
        return true;
    }

    private Point[]? FindClearTreeRow(DemoScene scene, int count, int spacing)
    {
        foreach (FarmRegionDefinition region in _farmingAssets!.Farmland.Regions)
        {
            if (!string.Equals(region.AreaId, "farm", StringComparison.Ordinal)) continue;
            for (int tileY = region.TileY + 1; tileY <= region.TileY + region.Height - 2; tileY++)
                for (int tileX = region.TileX + 1;
                    tileX + (count - 1) * spacing <= region.TileX + region.Width - 2; tileX++)
                {
                    bool clear = true;
                    for (int index = 0; index < count && clear; index++)
                    {
                        int centerX = tileX + index * spacing;
                        for (int dy = -1; dy <= 1 && clear; dy++)
                            for (int dx = -1; dx <= 1; dx++)
                                if (scene.CaptureIsSolid(centerX + dx, tileY + dy)
                                    || scene.CaptureIsOccupied(centerX + dx, tileY + dy))
                                {
                                    clear = false;
                                    break;
                                }
                    }
                    if (clear)
                        return Enumerable.Range(0, count)
                            .Select(index => new Point(tileX + index * spacing, tileY)).ToArray();
                }
        }
        return null;
    }

    private void PrepareInventoryMenu(long day, (string ItemId, int Quantity)[] items,
        string line1, string line2)
    {
        _farming = CreateCaptureSession(day, items);
        _fruitTrees = FruitTreeCollection.Create();
        RefreshCaptureUi();
        ClosePlayerMenu();
        OpenPlayerMenu();
        _playerMenu.SelectPage(PlayerMenuPage.Inventory);
        _playerMenu.Pointer = null;
        _playerMenu.Focus = -1;
        SetCaptureAnnotation(line1, line2);
    }

    private void PrepareFertilizerInventory()
    {
        var items = new List<(string, int)>();
        foreach (string id in Phase28FertilizerItems) items.Add((id, 1));
        items.Add(("hoe", 1));
        items.Add(("wateringCan", 1));
        items.Add(("pickaxe", 1));
        PrepareInventoryMenu(0, items.ToArray(),
            "Cenario 1: inventario real (fixture isolada) - 9 fertilizantes",
            "Qualidade, Velocidade e Retencao x Basico/Qualidade/Deluxe (icones 0-8)");
    }

    private void PrepareSprinklerInventory()
    {
        (string, int)[] items =
        [
            ("hoe", 1), ("wateringCan", 1), ("axe", 1), ("pickaxe", 1),
            ("sprinklerBasic", 1), ("sprinklerQuality", 1), ("sprinklerIridium", 1),
            ("cropASeed", 6), ("cropBSeed", 4), ("wood", 3), ("stone", 3), ("slime", 2),
        ];
        PrepareInventoryMenu(0, items,
            "Cenario 2: inventario real (fixture isolada) - 3 aspersores",
            "Basico, Qualidade e Iridio (icones 9-11) + ferramentas e itens reais");
    }

    private void PrepareSaplingInventory()
    {
        var items = new List<(string, int)>();
        foreach (string id in Phase28SaplingItems) items.Add((id, 1));
        items.AddRange(CaptureTools());
        PrepareInventoryMenu(0, items.ToArray(),
            "Cenario 4: inventario real (fixture isolada) - 8 mudas de arvores frutiferas",
            "Apricot, Cherry, Banana, Mango, Orange, Peach, Apple, Pomegranate");
    }

    private void PrepareFruitInventory()
    {
        var items = new List<(string, int)>();
        foreach (string id in Phase28FruitItems) items.Add((id, 1));
        items.AddRange(CaptureTools());
        PrepareInventoryMenu(0, items.ToArray(),
            "Cenario 6: inventario real (fixture isolada) - 8 frutos",
            "Apricot..Pomegranate (icones 20-27) na ordem do catalogo real");
    }

    private void PrepareWorkingSprinklers()
    {
        (string, int)[] items =
        [
            ("hoe", 1), ("wateringCan", 1), ("axe", 1), ("pickaxe", 1),
            ("sprinklerBasic", 1), ("sprinklerQuality", 1), ("sprinklerIridium", 1),
            ("cropASeed", 6), ("cropBSeed", 4),
        ];
        _farming = CreateCaptureSession(0, items);
        _fruitTrees = FruitTreeCollection.Create();
        _greenhouse = GreenhouseState.CreateUnrestored();
        ClosePlayerMenu();
        ResetCaptureWorld();
        int farmIndex = FindCaptureMap("farm");
        DemoScene scene = PublishCaptureScene(farmIndex);
        Point origin = FindClearFarmBlock(scene, 10, 5)
            ?? throw new InvalidOperationException("Não foi encontrado bloco claro na Fazenda para os aspersores.");
        for (int row = 0; row < 5; row++)
            for (int column = 0; column < 9; column++)
                SetCaptureFarmTile("farm", origin.X + column, origin.Y + row,
                    new FarmTileState { IsTilled = true });
        bool placedBasic = scene.CaptureTryPlaceSprinkler(new Point(origin.X + 1, origin.Y + 2), "sprinklerBasic");
        bool placedQuality = scene.CaptureTryPlaceSprinkler(new Point(origin.X + 4, origin.Y + 2), "sprinklerQuality");
        bool placedIridium = scene.CaptureTryPlaceSprinkler(new Point(origin.X + 7, origin.Y + 2), "sprinklerIridium");
        int watered = SprinklerIrrigation.Apply(_farming.State, _farmingAssets!.Crops,
            _farmingAssets.Farmland, _worldState);
        RefreshCaptureUi();
        scene.Camera.Zoom = 2f;
        scene.CaptureLookAt(new Vector2((origin.X + 4.5f) * 16f, (origin.Y + 2.5f) * 16f), 140f);
        SetCaptureAnnotation(
            "Cenario 3: 3 aspersores reais colocados na Fazenda (basico/qualidade/iridio)",
            $"Colocados={placedBasic && placedQuality && placedIridium}; rega real: {watered} tiles umedecidos");
    }

    private void PrepareFruitTreeStages()
    {
        _farming = CreateCaptureSession(0, CaptureTools());
        _fruitTrees = FruitTreeCollection.Create();
        _greenhouse = GreenhouseState.CreateUnrestored();
        ClosePlayerMenu();
        ResetCaptureWorld();
        int farmIndex = FindCaptureMap("farm");
        DemoScene scene = PublishCaptureScene(farmIndex);
        Point[] sites = FindClearTreeRow(scene, 5, 4)
            ?? throw new InvalidOperationException("Não foi encontrada fileira clara para as árvores frutíferas.");
        FruitTreeDefinition[] definitions = FruitTreeCatalog.Default.All.Take(5).ToArray();
        int[] progress = [0, 7, 14, 21, 42];
        int[] fruits = [0, 0, 0, 0, 3];
        var trees = new FruitTreeState[sites.Length];
        for (int index = 0; index < sites.Length; index++)
            trees[index] = new FruitTreeState(definitions[index], "farm", sites[index].X, sites[index].Y,
                CropQuality.Normal, progress[index], CropQuality.Normal, fruits[index], 0);
        _fruitTrees = FruitTreeCollection.Restore(FruitTreeCatalog.Default, trees, lastAdvancedDay: 0);
        ResetCaptureWorld();
        scene = PublishCaptureScene(farmIndex);
        scene.Camera.Zoom = 1.5f;
        float centerTileX = sites[0].X + (sites[^1].X - sites[0].X) * 0.5f;
        scene.CaptureLookAt(new Vector2((centerTileX + 0.5f) * 16f, (sites[0].Y + 0.5f) * 16f - 4f), 140f);
        SetCaptureAnnotation(
            "Cenario 5: arvores frutiferas reais na Fazenda - progresso 0, 7, 14, 21 e 42",
            "Estagios 0, 1, 2, 3 imaturo e maduro (3 frutos) usando o catalogo real");
    }

    private void PrepareGreenhouseExterior()
    {
        _farming = CreateCaptureSession(0, CaptureTools());
        _fruitTrees = FruitTreeCollection.Create();
        _greenhouse = GreenhouseState.Default;
        ClosePlayerMenu();
        ResetCaptureWorld();
        int farmIndex = FindCaptureMap("farm");
        DemoScene scene = PublishCaptureScene(farmIndex);
        // Enquadra a estufa à esquerda e a casa à direita, lado a lado como na Standard Farm.
        scene.CaptureLookAt(new Vector2(79.5f * 16f, 9f * 16f), 135f);
        SetCaptureAnnotation(
            "Cenario 7: Estufa a esquerda da casa - arte provisoria real",
            $"Default Restored: CanEnterInterior={GreenhouseRules.CanEnterInterior(_greenhouse)}; porta por CheckAction");
    }

    private void PrepareGreenhouseRestoredInterior()
    {
        _greenhouse = GreenhouseState.CreateUnrestored().Unlock();
        _farming = CreateCaptureSession(0, CaptureTools().Append(("cropASeed", 6)).ToArray());
        CropDefinition cropA = _farmingAssets!.Crops.Get("cropA");
        CropDefinition cropB = _farmingAssets.Crops.Get("cropB");
        for (int row = 0; row < 2; row++)
            for (int offset = 0; offset < 3; offset++)
                SetCaptureFarmTile(GreenhouseDefinition.AreaId, 8 + offset, 7 + row,
                    new FarmTileState { IsTilled = true, IsWatered = true }
                        .Plant(row == 0 ? cropA : cropB));
        _fruitTrees = FruitTreeCollection.Create();
        ClosePlayerMenu();
        ResetCaptureWorld();
        int greenhouseIndex = FindCaptureMap(GreenhouseDefinition.AreaId);
        DemoScene scene = PublishCaptureScene(greenhouseIndex);
        scene.Camera.Zoom = 0.72f;
        scene.CaptureLookAt(new Vector2(160f, 128f), 140f);
        SetCaptureAnnotation(
            "Cenario 8: Estufa Restored (interior real) - estado persistido restaurado",
            $"CanEnterInterior={GreenhouseRules.CanEnterInterior(_greenhouse)}; 6 tiles cropA/cropB (fixture)");
    }

    private void PrepareNarrativeGateBlocked()
    {
        _greenhouse = GreenhouseState.CreateUnrestored();
        _farming = CreateCaptureSession(0, CaptureTools().Append(("cropASeed", 6)).ToArray());
        _fruitTrees = FruitTreeCollection.Create();
        ClosePlayerMenu();
        ResetCaptureWorld();
        int greenhouseIndex = FindCaptureMap(GreenhouseDefinition.AreaId);
        DemoScene scene = PublishCaptureScene(greenhouseIndex);
        SetCaptureFarmTile(GreenhouseDefinition.AreaId, 8, 7, new FarmTileState { IsTilled = true });
        FarmingActionResult result = scene.CapturePlantSeed(new Point(8, 7), "cropASeed");
        RefreshCaptureUi();
        scene.Camera.Zoom = 1.3f;
        scene.CaptureLookAt(new Vector2(136f, 120f), 140f);
        SetCaptureAnnotation(
            "Cenario 9: Unrestored bloqueia plantio (gate tecnico)",
            $"Aceito={result.Succeeded}; mensagem: {result.Message}");
    }

    private void PrepareNarrativeGateRestoredTechnical()
    {
        _greenhouse = GreenhouseState.CreateUnrestored().Unlock();
        _farming = CreateCaptureSession(0, CaptureTools().Append(("cropASeed", 6)).ToArray());
        _fruitTrees = FruitTreeCollection.Create();
        ClosePlayerMenu();
        ResetCaptureWorld();
        int greenhouseIndex = FindCaptureMap(GreenhouseDefinition.AreaId);
        DemoScene scene = PublishCaptureScene(greenhouseIndex);
        for (int row = 0; row < 2; row++)
            for (int offset = 0; offset < 3; offset++)
                SetCaptureFarmTile(GreenhouseDefinition.AreaId, 8 + offset, 7 + row,
                    new FarmTileState { IsTilled = true });
        int accepted = 0;
        for (int row = 0; row < 2; row++)
            for (int offset = 0; offset < 3; offset++)
                if (scene.CapturePlantSeed(new Point(8 + offset, 7 + row), "cropASeed").Succeeded) accepted++;
        RefreshCaptureUi();
        scene.Camera.Zoom = 1.5f;
        scene.CaptureLookAt(new Vector2(152f, 120f), 140f);
        SetCaptureAnnotation(
            "Cenario 10: Restored aceita plantio real (gate tecnico)",
            $"Plantio aceito={accepted}/6; estado tecnico Restored sem narrativa definida");
    }

    private void PrepareDeadOutdoorCrop()
    {
        _greenhouse = GreenhouseState.CreateUnrestored();
        _farming = CreateCaptureSession(83, CaptureTools().Append(("cropASeed", 6)).ToArray());
        CropDefinition cropA = _farmingAssets!.Crops.Get("cropA");
        _fruitTrees = FruitTreeCollection.Create();
        ClosePlayerMenu();
        ResetCaptureWorld();
        int farmIndex = FindCaptureMap("farm");
        DemoScene scene = PublishCaptureScene(farmIndex);
        Point origin = FindClearFarmBlock(scene, 3, 3)
            ?? throw new InvalidOperationException("Não foi encontrado bloco claro para a cultura morta.");
        for (int offset = 0; offset < 3; offset++)
            SetCaptureFarmTile("farm", origin.X + offset, origin.Y + 1,
                new FarmTileState { IsTilled = true, IsWatered = true }
                    .Plant(cropA).WithFertilizer("fertilizerQualityBasic"));
        _farming.AdvanceToDay(84, CaptureClimate);
        SetCaptureDay(84);
        bool dead = true, fertilizerCleared = true, tilled = true;
        for (int offset = 0; offset < 3; offset++)
        {
            FarmTileState tile = _farming.State.GetTile("farm", origin.X + offset, origin.Y + 1);
            dead &= tile.Crop?.IsDead == true;
            fertilizerCleared &= tile.FertilizerId is null;
            tilled &= tile.IsTilled;
        }
        RefreshCaptureUi();
        scene.Camera.Zoom = 3f;
        scene.CaptureLookAt(new Vector2((origin.X + 1.5f) * 16f, (origin.Y + 1.5f) * 16f), 135f);
        SetCaptureAnnotation(
            "Cenario 11: virada Fall->Winter (83->84) matou cropA externo",
            $"IsDead={dead}; fertilizante limpo={fertilizerCleared}; solo preparado={tilled}");
    }

    private void PrepareSurvivingMultiseasonCrop()
    {
        _greenhouse = GreenhouseState.CreateUnrestored();
        _farming = CreateCaptureSession(27, CaptureTools().Append(("cropASeed", 6)).ToArray());
        CropDefinition cropA = _farmingAssets!.Crops.Get("cropA");
        _fruitTrees = FruitTreeCollection.Create();
        ClosePlayerMenu();
        ResetCaptureWorld();
        int farmIndex = FindCaptureMap("farm");
        DemoScene scene = PublishCaptureScene(farmIndex);
        Point origin = FindClearFarmBlock(scene, 3, 3)
            ?? throw new InvalidOperationException("Não foi encontrado bloco claro para a cultura sobrevivente.");
        for (int offset = 0; offset < 3; offset++)
            SetCaptureFarmTile("farm", origin.X + offset, origin.Y + 1,
                new FarmTileState { IsTilled = true, IsWatered = true }
                    .Plant(cropA).WithFertilizer("fertilizerQualityBasic"));
        _farming.AdvanceToDay(28, CaptureClimate);
        SetCaptureDay(28);
        bool alive = true, fertilized = true;
        int phase = -1, days = -1;
        for (int offset = 0; offset < 3; offset++)
        {
            FarmTileState tile = _farming.State.GetTile("farm", origin.X + offset, origin.Y + 1);
            alive &= tile.Crop is { IsDead: false };
            fertilized &= string.Equals(tile.FertilizerId, "fertilizerQualityBasic", StringComparison.Ordinal);
            if (tile.Crop is not null)
            {
                phase = tile.Crop.Phase;
                days = tile.Crop.DaysInPhase;
            }
        }
        RefreshCaptureUi();
        scene.Camera.Zoom = 3f;
        scene.CaptureLookAt(new Vector2((origin.X + 1.5f) * 16f, (origin.Y + 1.5f) * 16f), 135f);
        SetCaptureAnnotation(
            "Cenario 12: virada Spring->Summer (27->28) - cropA multiestacao sobreviveu",
            $"Crop viva={alive}; fertilizante retido={fertilized}; Fase={phase}, Dias={days}");
    }

    private void PrepareExpiredOutdoorFertilizer()
    {
        _greenhouse = GreenhouseState.CreateUnrestored();
        _farming = CreateCaptureSession(83, CaptureTools());
        _fruitTrees = FruitTreeCollection.Create();
        ClosePlayerMenu();
        ResetCaptureWorld();
        int farmIndex = FindCaptureMap("farm");
        DemoScene scene = PublishCaptureScene(farmIndex);
        Point origin = FindClearFarmBlock(scene, 3, 3)
            ?? throw new InvalidOperationException("Não foi encontrado bloco claro para o fertilizante externo.");
        for (int offset = 0; offset < 3; offset++)
            SetCaptureFarmTile("farm", origin.X + offset, origin.Y + 1,
                new FarmTileState { IsTilled = true }.WithFertilizer("fertilizerQualityBasic"));
        _farming.AdvanceToDay(84, CaptureClimate);
        SetCaptureDay(84);
        bool cleared = true, tilled = true;
        for (int offset = 0; offset < 3; offset++)
        {
            FarmTileState tile = _farming.State.GetTile("farm", origin.X + offset, origin.Y + 1);
            cleared &= tile.FertilizerId is null && tile.Crop is null;
            tilled &= tile.IsTilled;
        }
        RefreshCaptureUi();
        scene.Camera.Zoom = 3f;
        scene.CaptureLookAt(new Vector2((origin.X + 1.5f) * 16f, (origin.Y + 1.5f) * 16f), 135f);
        SetCaptureAnnotation(
            "Cenario 13: virada Fall->Winter (83->84) - fertilizante externo expirou",
            $"Antes=fertilizerQualityBasic -> depois=None ({cleared}); preparado={tilled}");
    }

    private void PreparePersistentGreenhouseFertilizer()
    {
        _greenhouse = GreenhouseState.CreateUnrestored().Unlock();
        _farming = CreateCaptureSession(83, CaptureTools().Append(("cropASeed", 6)).ToArray());
        CropDefinition cropA = _farmingAssets!.Crops.Get("cropA");
        _fruitTrees = FruitTreeCollection.Create();
        ClosePlayerMenu();
        ResetCaptureWorld();
        int greenhouseIndex = FindCaptureMap(GreenhouseDefinition.AreaId);
        DemoScene scene = PublishCaptureScene(greenhouseIndex);
        Point origin = FindClearGreenhouseBlock(scene, 3, 2)
            ?? throw new InvalidOperationException("Não foi encontrado bloco claro na Estufa para o fertilizante.");
        SetCaptureFarmTile(GreenhouseDefinition.AreaId, origin.X, origin.Y + 1,
            new FarmTileState { IsTilled = true }.WithFertilizer("fertilizerQualityBasic"));
        for (int offset = 1; offset <= 2; offset++)
            SetCaptureFarmTile(GreenhouseDefinition.AreaId, origin.X + offset, origin.Y + 1,
                new FarmTileState { IsTilled = true, IsWatered = true }
                    .Plant(cropA).WithFertilizer("fertilizerQualityBasic"));
        _farming.AdvanceToDay(84, CaptureClimate);
        SetCaptureDay(84);
        bool fertilized = true, alive = true;
        for (int offset = 0; offset < 3; offset++)
        {
            FarmTileState tile = _farming.State.GetTile(GreenhouseDefinition.AreaId,
                origin.X + offset, origin.Y + 1);
            fertilized &= string.Equals(tile.FertilizerId, "fertilizerQualityBasic", StringComparison.Ordinal);
            alive &= offset == 0 || tile.Crop is { IsDead: false };
        }
        RefreshCaptureUi();
        scene.Camera.Zoom = 2.5f;
        scene.CaptureLookAt(new Vector2((origin.X + 1.5f) * 16f, (origin.Y + 1.5f) * 16f), 135f);
        SetCaptureAnnotation(
            "Cenario 14: Estufa Restored - fertilizante persistiu na virada 83->84",
            $"Fertilizante retido={fertilized}; cropA viva={alive}; solo vazio+plantado");
    }

    private void PrepareGreenhousePeripheralTrees()
    {
        _greenhouse = GreenhouseState.CreateUnrestored().Unlock();
        var items = new List<(string, int)>(CaptureTools());
        foreach (string sapling in Phase28SaplingItems) items.Add((sapling, 1));
        _farming = CreateCaptureSession(0, items.ToArray());
        _fruitTrees = FruitTreeCollection.Create();
        ClosePlayerMenu();
        ResetCaptureWorld();
        int greenhouseIndex = FindCaptureMap(GreenhouseDefinition.AreaId);
        DemoScene scene = PublishCaptureScene(greenhouseIndex);
        (Point Tile, string Sapling)[] placements =
        [
            (new Point(5, 0), "apricotSapling"), (new Point(11, 0), "cherrySapling"),
            (new Point(5, 15), "bananaSapling"), (new Point(11, 15), "mangoSapling"),
            (new Point(1, 4), "orangeSapling"), (new Point(1, 10), "peachSapling"),
            (new Point(18, 4), "appleSapling"), (new Point(18, 10), "pomegranateSapling"),
        ];
        int planted = 0;
        void PlantPair(int first)
        {
            for (int index = first; index < first + 2; index++)
                if (scene.CaptureTryPlantFruitTree(placements[index].Tile, placements[index].Sapling)) planted++;
        }
        void AdvanceRange(long firstDay, long lastDay)
        {
            for (long day = firstDay; day <= lastDay; day++)
                _fruitTrees.AdvanceDay(day, isGreenhouse: true);
        }
        PlantPair(0);
        AdvanceRange(1, 14);
        PlantPair(2);
        AdvanceRange(15, 21);
        PlantPair(4);
        AdvanceRange(22, 28);
        PlantPair(6);
        AdvanceRange(29, 35);
        SetCaptureDay(35);
        RefreshCaptureUi();
        scene.Camera.Zoom = 0.72f;
        scene.CaptureLookAt(new Vector2(160f, 128f), 140f);
        SetCaptureAnnotation(
            $"Cenario 15: {planted}/8 arvores reais plantadas nas 4 regioes perifericas",
            "N:(5,0)(11,0) S:(5,15)(11,15) O:(1,4)(1,10) L:(18,4)(18,10)");
    }
}
