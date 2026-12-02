using System.Text.Json;
using System.Text.Json.Nodes;
using CCChaos.Engine.Collision;
using CCChaos.Engine.Combat;
using CCChaos.Engine.Entities;
using CCChaos.Engine.Maps;
using CCChaos.Engine.Persistence;
using CCChaos.Engine.Rendering;
using CCChaos.Engine.Simulation;
using CCChaos.Engine.Targeting;
using CCChaos.Engine.World;
using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Combat;
using CCChaos.Game.Farming;
using CCChaos.Game.Resources;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Testes de integração headless do 19A usando os mesmos contratos e executores chamados por
/// DemoScene/DemoGame (ItemCatalog, CombatActionExecutor, TrainingDummy, CombatAtlas, Inventory e Save).
/// Não instancia DemoScene/DemoGame por exigirem GraphicsDevice.
/// </summary>
public sealed class CombatIntegrationTests
{
    private static readonly Vector2 PlayerSize = new(16, 16);

    private static (MapAssets.Definition Room, TileMap RoomMap, DynamicObstacleGrid Grid, TrainingDummy Dummy)
        LoadRoomCombatContext()
    {
        string root = FarmingTestData.ContentRoot();
        PropAssets.Definition propDoc;
        using (FileStream stream = File.OpenRead(Path.Combine(root, "Data", "props.json")))
            propDoc = PropAssets.ReadDocument(stream);
        Dictionary<string, PropAssets.PropDefinition> props = PropAssets.BuildDefinitions(propDoc, textureSize: null);
        TileMap roomMap = TiledMapReader.Load(Path.Combine(root, "Data", "Maps", "Room.tmj"));
        MapAssets.Definition room = MapAssets.Definition.Read(roomMap, "Data/Maps/Room.tmj", 16, PlayerSize,
            id => props[id]);
        Assert.NotNull(room.TrainingDummy);
        var grid = new DynamicObstacleGrid(roomMap);
        var dummy = new TrainingDummy(room.TrainingDummy!.Value);
        return (room, roomMap, grid, dummy);
    }

    private static CombatUpdateResult ExecuteFullSwing(CombatActionExecutor executor, ItemDefinition weapon,
        Vector2 origin, Point facing, Vector2? pointerWorld = null)
    {
        Assert.True(executor.TryBegin(weapon, origin, PlayerSize, facing, pointerWorld));
        CombatUpdateResult prep = executor.Advance(TimeSpan.FromMilliseconds(79));
        Assert.False(prep.Hit);
        Assert.False(prep.ActiveWindowTouched);
        Assert.Equal(AttackPhase.Preparation, executor.Phase);

        CombatUpdateResult active = executor.Advance(TimeSpan.FromMilliseconds(1));
        Assert.True(active.ActiveWindowTouched);
        Assert.Equal(AttackPhase.Active, executor.Phase);

        // Avançar dentro da janela ativa não reaplica dano do mesmo golpe.
        CombatUpdateResult activeRepeat = executor.Advance(TimeSpan.FromMilliseconds(50));
        Assert.False(activeRepeat.Hit);

        CombatUpdateResult recovery = executor.Advance(TimeSpan.FromMilliseconds(50));
        Assert.False(recovery.Hit);
        Assert.Equal(AttackPhase.Recovery, executor.Phase);

        // Novo golpe durante recuperação é recusado.
        Assert.False(executor.TryBegin(weapon, origin, PlayerSize, facing, pointerWorld));

        CombatUpdateResult end = executor.Advance(TimeSpan.FromMilliseconds(220));
        Assert.False(end.Hit);
        Assert.True(end.Completed);
        Assert.False(executor.IsAttacking);
        Assert.Equal(AttackPhase.Idle, executor.Phase);
        return active;
    }

    [Fact]
    public void FourValidHitsDefeatRoomDummyAndFifthHasNoEffect()
    {
        (_, _, DynamicObstacleGrid grid, TrainingDummy dummy) = LoadRoomCombatContext();
        ItemCatalog items = FarmingTestData.Items();
        ItemDefinition sword = items.Get(FarmingItemIds.StarterSword);
        var executor = new CombatActionExecutor(dummy, grid);

        // Quatro direções cardinais ao redor do boneco em Room.tmj (320, 272).
        (Vector2 Origin, Point Facing, int ExpectedHp)[] attacks =
        [
            (new Vector2(320, 256), new Point(0, 1), 9),   // norte atacando para baixo
            (new Vector2(320, 288), new Point(0, -1), 6),  // sul atacando para cima
            (new Vector2(304, 272), new Point(1, 0), 3),   // oeste atacando para direita
            (new Vector2(336, 272), new Point(-1, 0), 0),  // leste atacando para esquerda
        ];

        for (int index = 0; index < attacks.Length; index++)
        {
            (Vector2 origin, Point facing, int expectedHp) = attacks[index];
            CombatUpdateResult result = ExecuteFullSwing(executor, sword, origin, facing);
            Assert.True(result.Hit);
            Assert.Equal(3, result.AppliedDamage);
            Assert.Equal(expectedHp == 0, result.Defeated);
            Assert.Equal(expectedHp, dummy.Health.CurrentHealth);
            Assert.True(dummy.IsFlashing);
            Assert.NotNull(result.Message);
            dummy.Update(TimeSpan.FromMilliseconds(200));
            Assert.False(dummy.IsFlashing);
        }

        Assert.True(dummy.IsDefeated);

        CombatUpdateResult fifth = ExecuteFullSwing(executor, sword, new Vector2(304, 272), new Point(1, 0));
        Assert.False(fifth.Hit);
        Assert.Equal(0, fifth.AppliedDamage);
        Assert.False(fifth.Defeated);
        Assert.Null(fifth.Message);
        Assert.Equal(0, dummy.Health.CurrentHealth);
    }

    [Fact]
    public void OutOfReachBehindAndThroughSolidWallDoNotHit()
    {
        (_, _, DynamicObstacleGrid grid, TrainingDummy dummy) = LoadRoomCombatContext();
        ItemDefinition sword = FarmingTestData.Items().Get(FarmingItemIds.StarterSword);
        var executor = new CombatActionExecutor(dummy, grid);

        // Alcance 24 a partir da borda direita (x=280 + 16 = 296 -> right = 320, tangente ao boneco em x=320).
        CombatUpdateResult tangent = ExecuteFullSwing(executor, sword, new Vector2(280, 272), new Point(1, 0));
        Assert.False(tangent.Hit);

        // Atrás do jogador (boneco à direita, jogador olhando para esquerda).
        CombatUpdateResult behind = ExecuteFullSwing(executor, sword, new Vector2(304, 272), new Point(-1, 0));
        Assert.False(behind.Hit);

        // Parede sólida entre o atacante e o boneco impede atravessar obstáculo.
        grid.AddObstacle(19, 17);
        CombatUpdateResult blockedByWall = ExecuteFullSwing(executor, sword, new Vector2(288, 272), new Point(1, 0));
        Assert.False(blockedByWall.Hit);
        grid.RemoveObstacle(19, 17);

        // Sem parede e dentro do alcance, acerta normalmente.
        CombatUpdateResult clear = ExecuteFullSwing(executor, sword, new Vector2(288, 272), new Point(1, 0));
        Assert.True(clear.Hit);
        Assert.Equal(9, dummy.Health.CurrentHealth);
    }

    [Fact]
    public void PointerLocksDirectionAtStartWithoutExtendingReachAndFallsBackDeterministically()
    {
        (_, _, DynamicObstacleGrid grid, TrainingDummy dummy) = LoadRoomCombatContext();
        ItemDefinition sword = FarmingTestData.Items().Get(FarmingItemIds.StarterSword);
        var executor = new CombatActionExecutor(dummy, grid);

        // Cursor distante à direita (x=1000) não teleporta nem amplia o alcance de 24 px.
        CombatUpdateResult farCursor = ExecuteFullSwing(executor, sword, new Vector2(250, 272), new Point(0, 1),
            new Vector2(1000, 280));
        Assert.False(farCursor.Hit);
        Assert.Equal(12, dummy.Health.CurrentHealth);

        // Cursor em diagonal exata (delta.X == delta.Y): desempate determinístico escolhe horizontal.
        Assert.True(executor.TryBegin(sword, new Vector2(304, 272), PlayerSize, new Point(0, -1),
            new Vector2(362, 330)));
        Assert.Equal(new Point(1, 0), executor.Direction);
        executor.Cancel();

        // Cursor exatamente no centro do ator (delta nulo) usa facing atual.
        Assert.True(executor.TryBegin(sword, new Vector2(304, 272), PlayerSize, new Point(0, -1),
            new Vector2(312, 280)));
        Assert.Equal(new Point(0, -1), executor.Direction);
        executor.Cancel();

        // Direção fica travada durante o golpe: outro TryBegin com nova direção falha até concluir.
        Assert.True(executor.TryBegin(sword, new Vector2(304, 272), PlayerSize, new Point(1, 0), null));
        Assert.False(executor.TryBegin(sword, new Vector2(304, 272), PlayerSize, new Point(-1, 0), null));
        Assert.Equal(new Point(1, 0), executor.Direction);
        executor.Cancel();
    }

    [Fact]
    public void SelectionChangeAndAreaOrModalCancelPreventLeakedHitsAndEmptySwingConsumesCooldown()
    {
        (_, _, DynamicObstacleGrid grid, TrainingDummy dummy) = LoadRoomCombatContext();
        ItemCatalog items = FarmingTestData.Items();
        ItemDefinition sword = items.Get(FarmingItemIds.StarterSword);
        ItemDefinition hoe = items.Get(FarmingItemIds.Hoe);
        var executor = new CombatActionExecutor(dummy, grid);

        // Golpe vazio longe do boneco consome toda a janela de 400 ms antes de aceitar novo golpe.
        Assert.True(executor.TryBegin(sword, new Vector2(200, 200), PlayerSize, new Point(1, 0), null));
        Assert.False(executor.Advance(TimeSpan.FromMilliseconds(200)).Completed);
        Assert.False(executor.TryBegin(sword, new Vector2(200, 200), PlayerSize, new Point(1, 0), null));
        Assert.True(executor.Advance(TimeSpan.FromMilliseconds(200)).Completed);

        // Trocar de item durante preparação cancela o golpe sem causar dano.
        Assert.True(executor.TryBegin(sword, new Vector2(304, 272), PlayerSize, new Point(1, 0), null));
        Assert.True(executor.CancelIfSelectionChanged(hoe));
        Assert.False(executor.IsAttacking);
        Assert.False(executor.Advance(TimeSpan.FromMilliseconds(150)).Hit);
        Assert.Equal(12, dummy.Health.CurrentHealth);

        // Cancelamento explícito (troca de cena / F3 / F9 / sono) zera o golpe em curso.
        Assert.True(executor.TryBegin(sword, new Vector2(304, 272), PlayerSize, new Point(1, 0), null));
        executor.Cancel();
        Assert.False(executor.IsAttacking);
        Assert.Null(executor.Hitbox);
        Assert.False(executor.Advance(TimeSpan.FromMilliseconds(150)).Hit);
        Assert.Equal(12, dummy.Health.CurrentHealth);
    }

    [Fact]
    public void WeaponIsRejectedByResourceAndFarmingAndDoesNotBreakThem()
    {
        var harness = new ResourceGameplayHarness(ResourceGameplayHarness.LoadFarmMap(),
            ResourceGameplayHarness.LoadCatalog(), "farm");
        ResourceState tree = harness.Session.Get("farm.tree.west_b");

        // Espada não pode ser usada como ferramenta de recurso nem de farming.
        ResourceActionResult wrongResource = harness.Execute(tree, FarmingItemIds.StarterSword);
        Assert.False(wrongResource.StateChanged);
        Assert.Equal(harness.Farming.Messages.ResourceWrongTool, wrongResource.Message);
        Assert.Equal(10, tree.RemainingHits);

        FarmingActionResult wrongFarm = harness.Farming.UseTool("courtyard", 12, 20, FarmingItemIds.StarterSword);
        Assert.Equal(FarmingActionStatus.SelectTool, wrongFarm.Status);

        // Catálogo de recursos rejeita arma como toolItemId.
        string badResourceJson = FarmingTestData.MutateContentFile("Data/resources.json", root =>
            root["types"]![0]!["toolItemId"] = FarmingItemIds.StarterSword);
        ResourceCatalog badCatalog = FarmingTestData.Read(badResourceJson, ResourceCatalog.ReadDocument);
        var world = new DayTransitionTestWorld();
        IReadOnlyList<ResourceContentError> errors = ResourceValidator.Validate(badCatalog,
            [world.Maps[0]], FarmingTestData.Farmland(), PlayerSize, FarmingTestData.Items());
        Assert.Contains(errors, error => error.Message.Contains("não é uma ferramenta", StringComparison.Ordinal));

        // Ferramentas agrícolas e de recursos continuam independentes.
        Assert.Equal(FarmingActionStatus.Success,
            harness.Farming.UseTool("courtyard", 12, 20, FarmingItemIds.Hoe).Status);
        ResourceActionResult validAxe = harness.Execute(tree, FarmingItemIds.Axe);
        Assert.Equal(9, tree.RemainingHits);
        Assert.False(validAxe.StateChanged);
    }

    [Fact]
    public void InvalidWeaponDefinitionsAndCategoryMismatchesAreRejected()
    {
        string missingWeapon = FarmingTestData.MutateContentFile("Data/items.json", root =>
            root["items"]![10]!.AsObject().Remove("weapon"));
        Assert.Throws<JsonException>(() => FarmingTestData.Read(missingWeapon, ItemCatalog.ReadDocument));

        string badStack = FarmingTestData.MutateContentFile("Data/items.json", root =>
            root["items"]![10]!["maxStack"] = 2);
        Assert.Throws<JsonException>(() => FarmingTestData.Read(badStack, ItemCatalog.ReadDocument));

        string badCropId = FarmingTestData.MutateContentFile("Data/items.json", root =>
            root["items"]![10]!["cropId"] = "cropA");
        Assert.Throws<JsonException>(() => FarmingTestData.Read(badCropId, ItemCatalog.ReadDocument));

        string toolWithWeapon = FarmingTestData.MutateContentFile("Data/items.json", root =>
            root["items"]![0]!["weapon"] = JsonNode.Parse(
                """{"damage":3,"reach":24,"lateralExtension":8,"preparationMilliseconds":80,"activeMilliseconds":100,"recoveryMilliseconds":220}"""));
        Assert.Throws<JsonException>(() => FarmingTestData.Read(toolWithWeapon, ItemCatalog.ReadDocument));

        string zeroDamage = FarmingTestData.MutateContentFile("Data/items.json", root =>
            root["items"]![10]!["weapon"]!["damage"] = 0);
        Assert.Throws<JsonException>(() => FarmingTestData.Read(zeroDamage, ItemCatalog.ReadDocument));

        string zeroReach = FarmingTestData.MutateContentFile("Data/items.json", root =>
            root["items"]![10]!["weapon"]!["reach"] = 0);
        Assert.Throws<JsonException>(() => FarmingTestData.Read(zeroReach, ItemCatalog.ReadDocument));

        string negativeLateral = FarmingTestData.MutateContentFile("Data/items.json", root =>
            root["items"]![10]!["weapon"]!["lateralExtension"] = -1);
        Assert.Throws<JsonException>(() => FarmingTestData.Read(negativeLateral, ItemCatalog.ReadDocument));

        string excessiveTotal = FarmingTestData.MutateContentFile("Data/items.json", root =>
        {
            root["items"]![10]!["weapon"]!["preparationMilliseconds"] = 1000;
            root["items"]![10]!["weapon"]!["activeMilliseconds"] = 1000;
            root["items"]![10]!["weapon"]!["recoveryMilliseconds"] = 1001;
        });
        Assert.Throws<JsonException>(() => FarmingTestData.Read(excessiveTotal, ItemCatalog.ReadDocument));
    }

    [Fact]
    public void LegacySavesAndSwordSaveRoundTripWithoutSchemaOrReloadGrants()
    {
        string saveDir = Path.Combine(Path.GetTempPath(), "ccchaos-19a-save-" + Guid.NewGuid().ToString("N"));
        try
        {
            var world = new DayTransitionTestWorld();
            var store = new JsonSaveStore<DemoSaveData>(new DesktopStorageLocation(saveDir), "save.json", version: 1);

            // 1. Save novo contendo starterSword faz round-trip sem campo de combate.
            var dayTwoClock = new SimulationClockState(
                world.Farming.LastProcessedDay * GameCalendar.DayLengthTicks,
                0,
                DemoSaveData.SimulationRateNumerator,
                DemoSaveData.SimulationRateDenominator);
            MapAssets.NpcDefinition roomNpc = world.Maps[2].Npcs[0];
            DemoSaveData baseline = world.CaptureBaseline(dayTwoClock) with
            {
                Npcs = [new DemoNpc.State(new EntityState(roomNpc.Id, roomNpc.Position.X, roomNpc.Position.Y), 0)],
            };
            string json = JsonSerializer.Serialize(baseline);
            Assert.DoesNotContain("trainingDummy", json, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("health", json, StringComparison.OrdinalIgnoreCase);

            Assert.True(store.Save(baseline).Succeeded);
            SaveLoadResult<DemoSaveData> loaded = store.Load();
            Assert.Equal(SaveLoadStatus.Loaded, loaded.Status);
            _ = loaded.Value!.Validate(world.Maps, PlayerSize, world.GetProp, world.Clock,
                world.Farmland, world.Catalog);
            FarmingSession restored = FarmingSession.RestoreForWorldDay(loaded.Value!.Farming,
                world.Farming.Items, world.Farming.Crops, world.Farming.Farmland, world.Farming.Messages,
                currentDay: world.Farming.LastProcessedDay);
            Assert.Equal(1, restored.Inventory.Count(FarmingItemIds.StarterSword));

            // 2. Save legado sem bloco farming recebe ferramentas e sementes. A espada depende da placa.
            DemoSaveData withoutFarming = baseline with { Farming = null };
            FarmingSession fromNoFarming = FarmingSession.RestoreForWorldDay(withoutFarming.Farming,
                world.Farming.Items, world.Farming.Crops, world.Farming.Farmland, world.Farming.Messages,
                currentDay: 0);
            Assert.Equal(0, fromNoFarming.Inventory.Count(FarmingItemIds.StarterSword));
            Assert.Equal(1, fromNoFarming.Inventory.Count(FarmingItemIds.Hoe));

            // 3. Save com inventário persistido sem espada preserva o inventário e não concede espada no reload.
            var persistedSlots = Enumerable.Range(0, Inventory.SlotCount)
                .Select(_ => new InventorySlotSaveData())
                .ToArray();
            persistedSlots[0] = new InventorySlotSaveData { ItemId = FarmingItemIds.Hoe, Quantity = 1 };
            persistedSlots[1] = new InventorySlotSaveData { ItemId = FarmingItemIds.WateringCan, Quantity = 1 };
            persistedSlots[2] = new InventorySlotSaveData { ItemId = FarmingItemIds.CropASeed, Quantity = 6 };
            DemoSaveData persistedWithoutSword = baseline with
            {
                Farming = baseline.Farming! with
                {
                    Inventory = new InventorySaveData { Slots = persistedSlots },
                },
            };
            FarmingSession noSwordReloaded = FarmingSession.RestoreForWorldDay(persistedWithoutSword.Farming,
                world.Farming.Items, world.Farming.Crops, world.Farming.Farmland, world.Farming.Messages,
                currentDay: world.Farming.LastProcessedDay);
            noSwordReloaded.ReconcileLegacyToolsOnLoad();
            Assert.Equal(0, noSwordReloaded.Inventory.Count(FarmingItemIds.StarterSword));
            Assert.Equal(1, noSwordReloaded.Inventory.Count(FarmingItemIds.Axe));
            Assert.Equal(1, noSwordReloaded.Inventory.Count(FarmingItemIds.Pickaxe));

            // 4. Arma duplicada no save é rejeitada.
            var duplicatedSwordSlots = (InventorySlotSaveData[])persistedSlots.Clone();
            duplicatedSwordSlots[3] = new InventorySlotSaveData { ItemId = FarmingItemIds.StarterSword, Quantity = 1 };
            duplicatedSwordSlots[4] = new InventorySlotSaveData { ItemId = FarmingItemIds.StarterSword, Quantity = 1 };
            Assert.Throws<InvalidDataException>(() => Inventory.Restore(
                new InventorySaveData { Slots = duplicatedSwordSlots }, world.Farming.Items));
        }
        finally
        {
            if (Directory.Exists(saveDir)) Directory.Delete(saveDir, recursive: true);
        }
    }

    [Fact]
    public void CombatAtlasUiScaleAndTargetExtremesAreConsistent()
    {
        Assert.True(CombatAtlas.FitsTexture(new Point(CombatAtlas.TextureWidth, CombatAtlas.TextureHeight)));
        Assert.False(CombatAtlas.FitsTexture(new Point(64, 64)));
        Assert.Equal(CombatAtlas.SwingRightRect, CombatAtlas.GetSwingRect(new Point(1, 0)));
        Assert.Equal(CombatAtlas.SwingLeftRect, CombatAtlas.GetSwingRect(new Point(-1, 0)));
        Assert.Equal(CombatAtlas.SwingDownRect, CombatAtlas.GetSwingRect(new Point(0, 1)));
        Assert.Equal(CombatAtlas.SwingUpRect, CombatAtlas.GetSwingRect(new Point(0, -1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => CombatAtlas.GetSwingRect(new Point(1, 1)));

        ItemCatalog items = FarmingTestData.Items();
        Inventory inventory = Inventory.CreateStarting(items);
        foreach (int scalePercent in new[] { DemoUiScale.MinPercent, 100, DemoUiScale.MaxPercent })
        {
            var ui = new DemoUiState(new Point(480, 270), scalePercent);
            ui.RefreshInventory(inventory, items);
            Assert.True(ui.SelectHotbar(6));
            Assert.Equal(FarmingItemIds.StarterSword, ui.HotbarEntries[6].ItemId);
            Assert.Equal("Espada Simples", ui.HotbarEntries[6].DisplayName);
            Assert.Equal(FarmingAtlas.StarterSwordFrame, ui.HotbarEntries[6].AtlasFrame);

            // Clique na hotbar aos extremos de escala continua sendo consumido pela UI sem vazar para o mundo.
            PresentationLayout layout = PresentationLayout.Calculate(new Point(480, 270), new DisplayMetrics(960, 540),
                ScalingMode.Integer);
            float layoutScale = layout.Destination.Width / (float)layout.InternalSize.X;
            Rectangle slot6 = ui.HotbarLayout.GetBounds(6);
            Vector2 slotCenterWindow = new Vector2((slot6.X + slot6.Width * 0.5f) * ui.UiScale.Scale,
                (slot6.Y + slot6.Height * 0.5f) * ui.UiScale.Scale) * layoutScale + layout.Destination.Location.ToVector2();
            Assert.True(DemoUiPointer.IsConsumedByUi(layout, ui.HudLayout, slotCenterWindow, new Point(960, 540),
                dialogueOpen: false, menuOpen: false, diagnosticsVisible: false, sceneActive: true,
                ui.MenuBounds, uiScale: ui.UiScale.Scale));
        }

        // Culling e câmera nos extremos de zoom (75% e 200%).
        (_, _, _, TrainingDummy dummy) = LoadRoomCombatContext();
        var camera = new Camera2D();
        foreach (float zoom in new[] { 0.75f, 2.0f })
        {
            camera.Zoom = zoom;
            camera.Position = dummy.Position - new Vector2(100, 80);
            Rectangle bounds = camera.GetVisibleWorldBounds(new Point(480, 270));
            var dummyVisual = new Rectangle((int)dummy.Position.X, (int)dummy.Position.Y + TrainingDummy.VisualOffsetY,
                TrainingDummy.FrameWidth, TrainingDummy.FrameHeight);
            Assert.True(dummyVisual.Intersects(bounds));
        }
    }
}
