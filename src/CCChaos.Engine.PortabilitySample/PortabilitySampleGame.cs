using System.Diagnostics;
using CCChaos.Engine.Containers;
using CCChaos.Engine.Diagnostics;
using CCChaos.Engine.Input;
using CCChaos.Engine.Maps;
using CCChaos.Engine.Persistence;
using CCChaos.Engine.Rendering;
using CCChaos.Engine.UI;
using CCChaos.Engine.World;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace CCChaos.Engine.PortabilitySample;

/// <summary>
/// Host MonoGame mínimo da amostra. Compõe a Engine, cria recursos procedurais próprios e
/// executa um fluxo completo sem qualquer referência a CCChaos.Game.
/// </summary>
public sealed class PortabilitySampleGame : Game
{
    private static readonly Color[] AmbientPalette =
    [
        new(92, 108, 138),
        new(108, 96, 130),
        new(82, 118, 120),
        new(126, 108, 86),
    ];

    private readonly GraphicsDeviceManager _graphics;
    private readonly SampleGameOptions _options;
    private readonly FrameDiagnostics _diagnostics = new();
    private readonly SampleWorldSession _session;
    private readonly JsonSaveStore<SampleSaveData> _saveStore;
    private readonly SlotSelection _selection = new(SampleRules.InventoryCapacity);
    private readonly Light2D[] _lights = new Light2D[4];

    private SpriteRenderer? _renderer;
    private Texture2D? _tilesTexture;
    private Texture2D? _spritesTexture;
    private readonly Dictionary<string, TileMapRenderer> _mapRenderers = new(StringComparer.Ordinal);
    private ActionInput<SampleAction>? _input;
    private SlotGridLayout? _inventoryGrid;
    private SlotGridLayout? _chestGrid;
    private string _loadStatus = "Missing";
    private string _saveStatus = "NotSaved";
    private bool _loadedFromSave;
    private bool _saved;
    private bool _summaryPrinted;
    private bool _rendererWasCreated;
    private int _texturesCreated;
    private int _lightingOwned;
    private int _frame;
    private int _updates;
    private int _drawCount;
    private int _tilesDrawn;
    private int _captureFrame;
    private bool _captured;
    private int _scriptFrame = -1;
    private int _routeToKeeper;

    public int ExitCode { get; private set; }

    public PortabilitySampleGame(SampleGameOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        var window = new WindowSettings
        {
            Width = SampleRules.WindowWidth,
            Height = SampleRules.WindowHeight,
            Title = SampleRules.Identity,
            VSync = true,
            Resizable = true,
        };
        window.Validate();
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = window.Width,
            PreferredBackBufferHeight = window.Height,
            SynchronizeWithVerticalRetrace = window.VSync && !options.Scripted,
        };
        Window.Title = window.Title;
        Window.AllowUserResizing = window.Resizable;
        IsMouseVisible = true;
        IsFixedTimeStep = false;
        InactiveSleepTime = TimeSpan.Zero;
        Content.RootDirectory = "Content";

        string contentRoot = Path.Combine(AppContext.BaseDirectory, "Content");
        _session = new SampleWorldSession(contentRoot);
        _saveStore = new JsonSaveStore<SampleSaveData>(new SampleStorageLocation(options.SaveDirectory), "drift-save.json", 1, 64 * 1024);
        SaveLoadResult<SampleSaveData> load = _saveStore.Load();
        _loadStatus = load.Status.ToString();
        if (load.Status == SaveLoadStatus.Loaded && load.Value is not null)
        {
            try
            {
                _session.Restore(load.Value);
                _loadedFromSave = true;
            }
            catch (InvalidDataException exception)
            {
                _loadStatus = "InvalidContent";
                Console.Error.WriteLine($"Aviso: save carregado rejeitado: {exception.Message}");
            }
        }
        else if (load.Error is not null)
        {
            Console.Error.WriteLine($"Aviso: save não carregado ({load.Status}): {load.Error}");
        }
        _routeToKeeper = _session.PlanRoute(new Point(4, 3)).Waypoints.Length;
    }

    protected override void LoadContent()
    {
        _graphics.PreferredBackBufferWidth = SampleRules.WindowWidth;
        _graphics.PreferredBackBufferHeight = SampleRules.WindowHeight;
        _graphics.SynchronizeWithVerticalRetrace = !_options.Scripted;
        _graphics.ApplyChanges();

        var rendering = new RenderingSettings
        {
            InternalWidth = SampleRules.InternalWidth,
            InternalHeight = SampleRules.InternalHeight,
            ScalingMode = ScalingMode.Integer,
        };
        rendering.Validate();
        _renderer = new SpriteRenderer(GraphicsDevice, rendering, enableLighting: true);
        _lightingOwned = _renderer.OwnedLightingResources;

        _tilesTexture = CreateTileTexture(GraphicsDevice);
        _spritesTexture = CreateSpriteTexture(GraphicsDevice);
        _texturesCreated = 2;
        foreach ((string areaId, TileMap map) in _session.World.Areas.Select(pair => (pair.Key, _session.GetMap(pair.Key))))
            _mapRenderers.Add(areaId, new TileMapRenderer(map, [_tilesTexture]));

        var keyBindings = new Dictionary<SampleAction, Keys[]>
        {
            [SampleAction.MoveLeft] = [Keys.A, Keys.Left],
            [SampleAction.MoveRight] = [Keys.D, Keys.Right],
            [SampleAction.MoveUp] = [Keys.W, Keys.Up],
            [SampleAction.MoveDown] = [Keys.S, Keys.Down],
            [SampleAction.Interact] = [Keys.E, Keys.Space],
            [SampleAction.Confirm] = [Keys.Enter],
            [SampleAction.CycleSlot] = [Keys.Q, Keys.Tab],
            [SampleAction.PauseGame] = [Keys.P, Keys.Escape],
        };
        KeyboardInputSource<SampleAction>.ValidateBindings(keyBindings);
        var mouseBindings = new Dictionary<SampleAction, MouseButton>
        {
            [SampleAction.Interact] = MouseButton.Left,
            [SampleAction.Confirm] = MouseButton.Right,
        };
        MouseInputSource<SampleAction>.ValidateBindings(mouseBindings);

        KeyboardInputSource<SampleAction> keyboard = _options.Scripted
            ? new KeyboardInputSource<SampleAction>(keyBindings, ReadScriptedKeyboardState)
            : new KeyboardInputSource<SampleAction>(keyBindings);
        MouseInputSource<SampleAction> mouse = _options.Scripted
            ? new MouseInputSource<SampleAction>(mouseBindings, static () => default)
            : new MouseInputSource<SampleAction>(mouseBindings);
        _input = new ActionInput<SampleAction>(new CompositeInputSource<SampleAction>(keyboard, mouse));

        _inventoryGrid = new SlotGridLayout(new Point(8, 202), new Point(14, 14), 2, 6, SampleRules.InventoryCapacity);
        _chestGrid = new SlotGridLayout(new Point(130, 202), new Point(14, 14), 2, 4, SampleRules.ChestCapacity);
        _captureFrame = _options.FrameLimit is int limit ? Math.Min(limit, 240) : 1;
        base.LoadContent();
    }

    protected override void Update(GameTime gameTime)
    {
        long start = Stopwatch.GetTimestamp();
        long allocatedStart = GC.GetAllocatedBytesForCurrentThread();
        _scriptFrame = _frame++;
        TimeSpan elapsed = _options.Scripted
            ? TimeSpan.FromTicks(SampleRules.FixedStepTicks)
            : TimeSpan.FromMilliseconds(Math.Min(100, gameTime.ElapsedGameTime.TotalMilliseconds));
        ActionInput<SampleAction> input = _input!;
        input.Update();
        if (input.IsPressed(SampleAction.CycleSlot))
            _selection.Move(1, SlotSelectionPolicy.Wrap);
        _session.Update(elapsed, input);
        _updates++;
        _diagnostics.RecordUpdate(Stopwatch.GetElapsedTime(start), GC.GetAllocatedBytesForCurrentThread() - allocatedStart);

        if (_options.FrameLimit is int limit && _frame >= limit)
        {
            SaveStateIfNeeded();
            Exit();
        }
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        long start = Stopwatch.GetTimestamp();
        long allocatedStart = GC.GetAllocatedBytesForCurrentThread();
        SpriteRenderer renderer = _renderer!;
        Texture2D tiles = _tilesTexture!;
        Texture2D sprites = _spritesTexture!;
        DisplayMetrics display = new(GraphicsDevice.PresentationParameters.BackBufferWidth,
            GraphicsDevice.PresentationParameters.BackBufferHeight);
        Color ambient = AmbientPalette[Math.Clamp(_session.AmbientPaletteIndex, 0, AmbientPalette.Length - 1)];

        int lightCount = FillLights();
        bool drawable = renderer.BeginFrame(display, new Color(8, 12, 22), Color.Black, _session.Camera, ambient,
            _lights.AsSpan(0, lightCount), 1f);
        if (drawable)
        {
            var internalSize = new Point(SampleRules.InternalWidth, SampleRules.InternalHeight);
            renderer.BeginWorld(_session.Camera, RenderLayer.Background);
            _tilesDrawn += _mapRenderers[_session.ActiveAreaId]
                .DrawLayer(renderer, _session.Camera, internalSize, RenderLayer.Background);
            renderer.EndPass();

            renderer.BeginWorld(_session.Camera, RenderLayer.World);
            DrawPlacedObjects(renderer, sprites);
            DrawActor(renderer, sprites);
            renderer.EndPass();
            renderer.ComposeLighting();

            renderer.BeginUi();
            DrawHud(renderer, sprites);
            renderer.EndPass();

            if (_options.CapturePath is string capturePath && !_captured && _frame >= _captureFrame)
            {
                string? directory = Path.GetDirectoryName(capturePath);
                if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
                using FileStream stream = File.Create(capturePath);
                renderer.CaptureFrame(stream);
                _captured = true;
                Console.WriteLine($"PortabilitySample captura: {capturePath}");
            }
            renderer.EndFrame();
            _drawCount++;
        }
        _diagnostics.RecordDraw(Stopwatch.GetElapsedTime(start), GC.GetAllocatedBytesForCurrentThread() - allocatedStart);
        base.Draw(gameTime);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (!_saved) SaveStateIfNeeded();
            _session.Entities.Clear();
            _renderer?.Dispose();
            _rendererWasCreated = true;
            _tilesTexture?.Dispose();
            _spritesTexture?.Dispose();
            _tilesTexture = null;
            _spritesTexture = null;
            _renderer = null;
            PrintSummary();
        }
        base.Dispose(disposing);
    }

    private int FillLights()
    {
        int count = 0;
        foreach (PlacedObjectState placed in _session.ActiveArea.Enumerate())
        {
            if (placed.DefinitionId != SampleRules.BeaconId || !_session.IsBeaconLit(placed.Id)) continue;
            if (count >= _lights.Length - 1) break;
            _lights[count++] = new Light2D(
                new Vector2(placed.TileX * SampleRules.TileSize + 8, placed.TileY * SampleRules.TileSize + 8),
                64f, new Color(255, 206, 120), 0.95f);
        }
        Vector2 actorCenter = _session.Actor.Position + _session.Actor.Size * 0.5f;
        _lights[count++] = new Light2D(actorCenter, 36f, new Color(146, 210, 230), 0.58f);
        return count;
    }

    private void DrawPlacedObjects(SpriteRenderer renderer, Texture2D sprites)
    {
        foreach (PlacedObjectState placed in _session.ActiveArea.Enumerate())
        {
            Rectangle source;
            Color tint = Color.White;
            switch (placed.DefinitionId)
            {
                case SampleRules.ChestId:
                    source = new Rectangle(32, 0, 16, 16);
                    break;
                case SampleRules.BeaconId:
                    source = new Rectangle(48, 0, 16, 16);
                    tint = _session.IsBeaconLit(placed.Id) ? Color.White : new Color(170, 170, 190);
                    break;
                case SampleRules.PortalId:
                    source = new Rectangle(64, 0, 16, 16);
                    break;
                default:
                    continue;
            }
            var destination = new Rectangle(placed.TileX * SampleRules.TileSize,
                placed.TileY * SampleRules.TileSize, 16, 16);
            renderer.DrawSprite(sprites, destination, tint, source);
        }
    }

    private void DrawActor(SpriteRenderer renderer, Texture2D sprites)
    {
        DrawCharacter(renderer, sprites, _session.Keeper, new Rectangle(16, 0, 16, 16));
        DrawCharacter(renderer, sprites, _session.Actor, new Rectangle(0, 0, 16, 16));
        Vector2 center = _session.Actor.Position + _session.Actor.Size * 0.5f;
        var pointer = new Rectangle((int)MathF.Round(center.X + _session.Facing.X * 5 - 1),
            (int)MathF.Round(center.Y + _session.Facing.Y * 5 - 1), 2, 2);
        renderer.DrawRectangle(pointer, new Color(255, 240, 190));
    }

    private static void DrawCharacter(SpriteRenderer renderer, Texture2D sprites,
        CCChaos.Engine.Entities.Entity entity, Rectangle source)
    {
        var destination = new Rectangle((int)MathF.Round(entity.Position.X) - 2,
            (int)MathF.Round(entity.Position.Y) - 2, 16, 16);
        renderer.DrawSprite(sprites, destination, Color.White, source);
    }

    private void DrawHud(SpriteRenderer renderer, Texture2D sprites)
    {
        renderer.DrawRectangle(new Rectangle(6, 6, 176, 28), new Color(10, 16, 28, 220));
        PixelText.Draw(renderer, $"AREA {_session.ActiveAreaId}  PULSES {_session.PulseCount}",
            new Point(11, 10), new Color(238, 226, 190), 1);
        long seconds = _session.Clock.WorldTicks / TimeSpan.TicksPerSecond;
        PixelText.Draw(renderer, $"TIME {seconds}S  SEED {_session.PulseCount % 10}",
            new Point(11, 20), new Color(154, 196, 208), 1);

        renderer.DrawRectangle(new Rectangle(6, 190, 372, 30), new Color(10, 16, 28, 220));
        PixelText.Draw(renderer, "PACK", new Point(8, 194), new Color(200, 205, 214), 1);
        PixelText.Draw(renderer, "CHEST", new Point(130, 194), new Color(200, 205, 214), 1);
        DrawSlots(renderer, sprites, _inventoryGrid!, _session.Inventory, _selection.Index);
        DrawSlots(renderer, sprites, _chestGrid!, _session.Chest, -1);

        if (_session.Dialogue.IsOpen)
        {
            renderer.DrawRectangle(new Rectangle(16, 122, 352, 58), new Color(12, 18, 30, 235));
            renderer.DrawRectangle(new Rectangle(16, 122, 352, 2), new Color(222, 190, 116));
            string page = _session.Dialogue.CurrentText ?? string.Empty;
            PixelText.Draw(renderer, page, new Point(26, 132), new Color(244, 238, 218), 2);
            PixelText.Draw(renderer, $"PAGE {_session.Dialogue.PageIndex + 1}/{_session.Dialogue.PageCount}  ENTER",
                new Point(26, 164), new Color(154, 196, 208), 1);
        }

        if (_session.Pauses.IsPaused)
        {
            renderer.DrawRectangle(new Rectangle(114, 86, 156, 50), new Color(8, 12, 22, 240));
            PixelText.Draw(renderer, "PAUSED", new Point(144, 94), new Color(255, 238, 190), 2);
            PixelText.Draw(renderer, "P OR ESC TO RESUME", new Point(124, 118), new Color(154, 196, 208), 1);
        }

        float fade = _session.Fade.Opacity;
        if (fade > 0f)
            renderer.DrawRectangle(new Rectangle(0, 0, SampleRules.InternalWidth, SampleRules.InternalHeight), Color.Black * fade);
    }

    private static void DrawSlots(SpriteRenderer renderer, Texture2D sprites, SlotGridLayout grid,
        ItemContainer container, int selectedIndex)
    {
        for (int index = 0; index < grid.Count; index++)
        {
            Rectangle bounds = grid.GetBounds(index);
            renderer.DrawRectangle(bounds, index == selectedIndex ? new Color(214, 190, 120) : new Color(74, 86, 108));
            renderer.DrawRectangle(new Rectangle(bounds.X + 1, bounds.Y + 1, bounds.Width - 2, bounds.Height - 2),
                new Color(25, 32, 46));
            ItemStack? stack = container.Slots[index];
            if (stack is null) continue;
            Color itemColor = stack.ItemId == SampleRules.SparkId ? new Color(255, 208, 108) : new Color(166, 134, 104);
            renderer.DrawRectangle(new Rectangle(bounds.X + 4, bounds.Y + 4, 6, 6), itemColor);
            PixelText.Draw(renderer, stack.Quantity.ToString(), new Point(bounds.X + 1, bounds.Y + 1),
                new Color(244, 238, 218), 1);
        }
    }

    private void SaveStateIfNeeded()
    {
        if (_saved) return;
        try
        {
            SampleSaveData data = _session.CaptureSave();
            SaveWriteResult result = _saveStore.Save(data, out SaveWriteMetrics metrics);
            if (result.Succeeded)
            {
                _saved = true;
                _saveStatus = "Saved";
                Console.WriteLine($"PortabilitySample save: {_saveStore.FilePath} ({metrics.Bytes} bytes)");
            }
            else
            {
                _saveStatus = "Failed";
                ExitCode = 1;
                Console.Error.WriteLine($"PortabilitySample save falhou: {result.Error}");
            }
        }
        catch (Exception exception)
        {
            _saveStatus = "Failed";
            ExitCode = 1;
            Console.Error.WriteLine($"PortabilitySample save falhou: {exception.Message}");
        }
    }

    private void PrintSummary()
    {
        if (_summaryPrinted) return;
        _summaryPrinted = true;
        DiagnosticsTotals totals = _diagnostics.CaptureTotals();
        Console.WriteLine($"PortabilitySample resumo: updates={_updates}; frames={_drawCount}; area={_session.ActiveAreaId}; " +
            $"actor={_session.Actor.Position.X:0.0},{_session.Actor.Position.Y:0.0}; facing={_session.Facing.X},{_session.Facing.Y}");
        Console.WriteLine($"PortabilitySample estado: load={_loadStatus}; loadedFromSave={_loadedFromSave}; save={_saveStatus}; " +
            $"inventory=[{Describe(_session.Inventory)}]; chest=[{Describe(_session.Chest)}]; lit={_session.LitObjectIds.Count}; " +
            $"pulses={_session.PulseCount}; clockTicks={_session.Clock.WorldTicks}; timelineSteps={_session.Timeline.TotalSteps}; " +
            $"randomState=0x{_session.RandomState:X16}; routeToKeeper={_routeToKeeper}; paused={_session.Pauses.IsPaused}");
        Console.WriteLine($"PortabilitySample recursos: renderer={(_rendererWasCreated ? 1 : 0)}/1; texturas={(_texturesCreated == 2 && _tilesTexture is null && _spritesTexture is null ? 2 : 0)}/2; " +
            $"lightingOwned={_lightingOwned}; entidadesAtivas={_session.Entities.Count}; tilesDrawn={_tilesDrawn}; " +
            $"diagnosticsUpdates={totals.UpdateCount}; diagnosticsDraws={totals.DrawCount}; updateAlloc={totals.UpdateAllocatedBytes}; drawAlloc={totals.DrawAllocatedBytes}");
    }

    private static string Describe(ItemContainer container)
    {
        var parts = new List<string>();
        for (int index = 0; index < container.Capacity; index++)
        {
            ItemStack? stack = container.Slots[index];
            if (stack is not null) parts.Add($"{stack.ItemId}x{stack.Quantity}");
        }
        return string.Join(",", parts);
    }

    private KeyboardState ReadScriptedKeyboardState()
    {
        int frame = _scriptFrame;
        var pressed = new List<Keys>(2);
        if (frame == 2) pressed.Add(Keys.E);
        if (frame == 4) pressed.Add(Keys.Enter);
        if (frame is >= 6 and <= 55) pressed.Add(Keys.W);
        if (frame == 58) pressed.Add(Keys.E);
        if (frame is 61 or 63) pressed.Add(Keys.Enter);
        if (frame is >= 66 and <= 185) pressed.Add(Keys.D);
        if (frame == 187) pressed.Add(Keys.E);
        if (frame is >= 236 and <= 245) pressed.Add(Keys.A);
        if (frame == 247) pressed.Add(Keys.E);
        if (frame is 300 or 316) pressed.Add(Keys.P);
        return new KeyboardState([.. pressed]);
    }

    private static Texture2D CreateTileTexture(GraphicsDevice device)
    {
        var pixels = new Color[64 * 16];
        for (int tile = 0; tile < 4; tile++)
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    Color color = tile switch
                    {
                        0 => ((x + y) % 8 == 0) ? new Color(66, 82, 106) : new Color(54, 68, 90),
                        1 => ((x * 7 + y * 11) % 13 == 0) ? new Color(92, 128, 106) : new Color(64, 96, 88),
                        2 => (y % 8 == 0 || (x + (y / 8) * 8) % 16 == 0) ? new Color(48, 36, 50) : new Color(76, 54, 72),
                        _ => (Math.Abs(x - 7) + Math.Abs(y - 7) < 5) ? new Color(214, 174, 104) : new Color(106, 84, 66),
                    };
                    pixels[y * 64 + tile * 16 + x] = color;
                }
        var texture = new Texture2D(device, 64, 16);
        texture.SetData(pixels);
        return texture;
    }

    private static Texture2D CreateSpriteTexture(GraphicsDevice device)
    {
        var pixels = new Color[80 * 16];
        Array.Fill(pixels, Color.Transparent);
        FillRect(pixels, 80, 2, 2, 12, 12, new Color(42, 156, 166));
        FillRect(pixels, 80, 4, 1, 8, 6, new Color(236, 210, 180));
        FillRect(pixels, 80, 3, 9, 10, 5, new Color(24, 82, 102));
        FillRect(pixels, 80, 18, 2, 12, 12, new Color(220, 206, 166));
        FillRect(pixels, 80, 20, 1, 8, 6, new Color(92, 72, 62));
        FillRect(pixels, 80, 19, 8, 10, 6, new Color(128, 94, 82));
        FillRect(pixels, 80, 34, 4, 12, 9, new Color(112, 74, 48));
        FillRect(pixels, 80, 35, 3, 10, 3, new Color(154, 112, 70));
        FillRect(pixels, 80, 39, 7, 2, 3, new Color(244, 206, 112));
        FillRect(pixels, 80, 52, 12, 8, 4, new Color(74, 68, 86));
        FillRect(pixels, 80, 54, 4, 4, 9, new Color(92, 84, 104));
        FillRect(pixels, 80, 51, 2, 10, 4, new Color(255, 202, 96));
        FillRect(pixels, 80, 54, 3, 4, 3, new Color(255, 242, 190));
        FillRect(pixels, 80, 65, 1, 14, 14, new Color(92, 68, 146));
        FillRect(pixels, 80, 67, 3, 10, 10, new Color(164, 126, 226));
        FillRect(pixels, 80, 70, 6, 4, 4, new Color(238, 220, 255));
        var texture = new Texture2D(device, 80, 16);
        texture.SetData(pixels);
        return texture;
    }

    private static void FillRect(Color[] pixels, int stride, int x, int y, int width, int height, Color color)
    {
        for (int row = y; row < y + height; row++)
            for (int column = x; column < x + width; column++)
                pixels[row * stride + column] = color;
    }
}
