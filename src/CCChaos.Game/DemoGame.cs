using System.Diagnostics;
using System.Globalization;
using System.Text;
using CCChaos.Engine.Diagnostics;
using CCChaos.Engine.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace CCChaos.Game;

internal sealed class DemoGame : Microsoft.Xna.Framework.Game
{
    private const int WorldColumns = 96;
    private const int WorldRows = 64;
    private readonly DemoConfiguration _configuration;
    private readonly int? _frameLimit;
    private readonly FrameDiagnostics _diagnostics = new();
    private readonly StringBuilder _diagnosticsText = new(512);
    private readonly GraphicsDeviceManager _graphics;
    private readonly Camera2D _camera = new();
    private SpriteRenderer? _renderer;
    private Texture2D? _markerTexture;
    private bool _markerInvalid;
    private bool _resizing;
    private SpriteFont? _font;
    private KeyboardState _previousKeyboard;
    private bool _diagnosticsVisible;
    private long _intervalStarted;
    private int _lastGen0;
    private int _lastGen1;
    private int _lastGen2;

    public long DrawCount { get; private set; }
    public long UpdateCount { get; private set; }

    public DemoGame(DemoConfiguration configuration, int? frameLimit)
    {
        _configuration = configuration;
        _frameLimit = frameLimit;
        _diagnosticsVisible = configuration.DiagnosticsVisible;
        // Game possui o manager registrado em seus serviços e o descarta ao encerrar.
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = configuration.Window.Width,
            PreferredBackBufferHeight = configuration.Window.Height,
            IsFullScreen = configuration.Window.Fullscreen,
            SynchronizeWithVerticalRetrace = configuration.Window.VSync,
        };

        Window.Title = configuration.Window.Title;
        Window.AllowUserResizing = configuration.Window.Resizable;
        Content.RootDirectory = Path.Combine(AppContext.BaseDirectory, "Content");
        IsMouseVisible = true;
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1.0 / 60.0);
    }

    protected override void Initialize()
    {
        base.Initialize();
        Window.ClientSizeChanged += OnClientSizeChanged;
        EnforceMinimumWindowSize();
    }

    protected override void LoadContent()
    {
        // Content possui a fonte; a demonstração possui renderer e textura procedural.
        _font = Content.Load<SpriteFont>("Fonts/Diagnostics");
        _renderer = new SpriteRenderer(GraphicsDevice, _configuration.Rendering);
        RecreateMarkerTexture();
        GraphicsDevice.DeviceReset += OnDeviceReset;
        _diagnosticsText.Append(_configuration.Text.WarmingUp);
        _lastGen0 = GC.CollectionCount(0);
        _lastGen1 = GC.CollectionCount(1);
        _lastGen2 = GC.CollectionCount(2);
        _intervalStarted = Stopwatch.GetTimestamp();
        base.LoadContent();
    }

    protected override void Update(GameTime gameTime)
    {
        long started = Stopwatch.GetTimestamp();
        long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

        KeyboardState keyboard = Keyboard.GetState();
        if (keyboard.IsKeyDown(Keys.Escape))
        {
            Exit();
        }

        if (keyboard.IsKeyDown(Keys.F3) && !_previousKeyboard.IsKeyDown(Keys.F3))
        {
            _diagnosticsVisible = !_diagnosticsVisible;
        }

        if (keyboard.IsKeyDown(Keys.F2) && !_previousKeyboard.IsKeyDown(Keys.F2))
        {
            _renderer!.ScalingMode = _renderer.ScalingMode == ScalingMode.Integer ? ScalingMode.Fit : ScalingMode.Integer;
        }

        Vector2 direction = Vector2.Zero;
        if (keyboard.IsKeyDown(Keys.Left) || keyboard.IsKeyDown(Keys.A)) direction.X--;
        if (keyboard.IsKeyDown(Keys.Right) || keyboard.IsKeyDown(Keys.D)) direction.X++;
        if (keyboard.IsKeyDown(Keys.Up) || keyboard.IsKeyDown(Keys.W)) direction.Y--;
        if (keyboard.IsKeyDown(Keys.Down) || keyboard.IsKeyDown(Keys.S)) direction.Y++;
        if (direction != Vector2.Zero)
        {
            direction.Normalize();
            Vector2 maximum = new(
                Math.Max(0, _configuration.TileSize * (float)WorldColumns - _configuration.Rendering.InternalWidth),
                Math.Max(0, _configuration.TileSize * (float)WorldRows - _configuration.Rendering.InternalHeight));
            _camera.Position = Vector2.Clamp(
                _camera.Position + direction * _configuration.CameraSpeed * (float)gameTime.ElapsedGameTime.TotalSeconds,
                Vector2.Zero, maximum);
        }

        _previousKeyboard = keyboard;
        UpdateCount++;
        base.Update(gameTime);

        long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
        _diagnostics.RecordUpdate(Stopwatch.GetElapsedTime(started), allocatedBytes);
    }

    protected override void Draw(GameTime gameTime)
    {
        long started = Stopwatch.GetTimestamp();
        long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

        if (_markerInvalid)
        {
            RecreateMarkerTexture();
        }

        SpriteRenderer renderer = _renderer!;
        var presentation = GraphicsDevice.PresentationParameters;
        Rectangle clientBounds = Window.ClientBounds;
        var display = clientBounds.Width <= 0 || clientBounds.Height <= 0
            ? default
            : new DisplayMetrics(presentation.BackBufferWidth, presentation.BackBufferHeight);
        if (renderer.BeginFrame(display, new Color(20, 24, 32), Color.Black))
        {
            DrawWorld(renderer);
            renderer.BeginUi();
            renderer.DrawRectangle(new Rectangle(4, 4, _configuration.Rendering.InternalWidth - 8,
                _diagnosticsVisible ? 164 : 52), new Color(0, 0, 0, 210));
            renderer.DrawText(_font!, _configuration.Text.Heading, new Vector2(8, 8), Color.White);
            renderer.DrawText(_font!, _configuration.Text.Instructions, new Vector2(8, 24), Color.LightGray);
            if (_diagnosticsVisible)
            {
                renderer.DrawText(_font!, _diagnosticsText, new Vector2(8, 64), Color.LightGreen);
            }

            renderer.EndPass();
            renderer.EndFrame();
        }

        base.Draw(gameTime);
        DrawCount++;

        long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
        _diagnostics.RecordDraw(Stopwatch.GetElapsedTime(started), allocatedBytes);

        // Texto e log são atualizados fora dos trechos medidos; o intervalo real inclui esse custo.
        bool finished = _frameLimit.HasValue && DrawCount >= _frameLimit.Value;
        RefreshDiagnostics(finished);
        if (finished)
        {
            Exit();
        }
    }

    private void RefreshDiagnostics(bool force)
    {
        long now = Stopwatch.GetTimestamp();
        TimeSpan elapsed = Stopwatch.GetElapsedTime(_intervalStarted, now);
        if (elapsed <= TimeSpan.Zero || (!force && elapsed < TimeSpan.FromSeconds(1)))
        {
            return;
        }

        DiagnosticsSnapshot snapshot = _diagnostics.TakeSnapshot(elapsed);
        int gen0 = GC.CollectionCount(0);
        int gen1 = GC.CollectionCount(1);
        int gen2 = GC.CollectionCount(2);
        _diagnosticsText.Clear();
        _diagnosticsText.AppendFormat(CultureInfo.InvariantCulture, _configuration.Text.DiagnosticsFormat,
            snapshot.FramesPerSecond, snapshot.UpdatesPerSecond, snapshot.FrameIntervalMilliseconds,
            snapshot.UpdateMilliseconds, snapshot.DrawMilliseconds,
            snapshot.UpdateAllocatedBytes, snapshot.DrawAllocatedBytes,
            gen0 - _lastGen0, gen1 - _lastGen1, gen2 - _lastGen2,
            _camera.DrawPosition.X, _camera.DrawPosition.Y,
            _renderer!.ScalingMode == ScalingMode.Integer ? _configuration.Text.IntegerScaleLabel : _configuration.Text.FitScaleLabel);
        if (_configuration.LogDiagnostics)
        {
            Console.WriteLine(_diagnosticsText.ToString());
        }

        _lastGen0 = gen0;
        _lastGen1 = gen1;
        _lastGen2 = gen2;
        _intervalStarted = now;
    }

    private void DrawWorld(SpriteRenderer renderer)
    {
        int tileSize = _configuration.TileSize;
        Vector2 cameraPosition = _camera.DrawPosition;
        int firstColumn = Math.Clamp((int)MathF.Floor(cameraPosition.X / tileSize), 0, WorldColumns - 1);
        int firstRow = Math.Clamp((int)MathF.Floor(cameraPosition.Y / tileSize), 0, WorldRows - 1);
        int lastColumn = Math.Min(WorldColumns, (int)MathF.Ceiling((cameraPosition.X + _configuration.Rendering.InternalWidth) / tileSize));
        int lastRow = Math.Min(WorldRows, (int)MathF.Ceiling((cameraPosition.Y + _configuration.Rendering.InternalHeight) / tileSize));

        renderer.BeginWorld(_camera, RenderLayer.Background);
        for (int row = firstRow; row < lastRow; row++)
        {
            for (int column = firstColumn; column < lastColumn; column++)
            {
                int worldX = column * tileSize;
                int worldY = row * tileSize;
                Color color = ((column + row) & 1) == 0 ? new Color(32, 46, 55) : new Color(42, 60, 68);
                renderer.DrawRectangle(new Rectangle(worldX, worldY, tileSize, tileSize), color);
                renderer.DrawRectangle(new Rectangle(worldX, worldY, tileSize, 1), new Color(72, 90, 100));
                renderer.DrawRectangle(new Rectangle(worldX, worldY, 1, tileSize), new Color(72, 90, 100));
            }
        }

        renderer.EndPass();
        renderer.BeginWorld(_camera, RenderLayer.World);
        renderer.DrawSprite(_markerTexture!, new Vector2(tileSize * 5 + 4, tileSize * 12 + 4), Color.White);
        renderer.DrawSprite(_markerTexture!, new Vector2(tileSize * 15 + 4, tileSize * 13 + 4), Color.White);
        renderer.DrawSprite(_markerTexture!, new Vector2(tileSize * 25 + 4, tileSize * 12 + 4), Color.White);
        renderer.EndPass();
        renderer.BeginWorld(_camera, RenderLayer.Foreground);
        renderer.DrawRectangle(new Rectangle(tileSize * 5 + 8, tileSize * 11, 1, tileSize * 3), Color.Yellow);
        renderer.EndPass();
    }

    private void RecreateMarkerTexture()
    {
        var texture = new Texture2D(GraphicsDevice, 8, 8);
        try
        {
            var pixels = new Color[64];
            for (int y = 0; y < 8; y++)
            {
                for (int x = 0; x < 8; x++)
                {
                    pixels[y * 8 + x] = ((x + y) & 1) == 0 ? Color.OrangeRed : Color.White;
                }
            }

            texture.SetData(pixels);
        }
        catch
        {
            texture.Dispose();
            throw;
        }

        _markerTexture?.Dispose();
        _markerTexture = texture;
        _markerInvalid = false;
    }

    private void OnDeviceReset(object? sender, EventArgs e) => _markerInvalid = true;

    private void OnClientSizeChanged(object? sender, EventArgs e) => EnforceMinimumWindowSize();

    private void EnforceMinimumWindowSize()
    {
        Rectangle bounds = Window.ClientBounds;
        if (_resizing || bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        int minimumWidth = _configuration.Rendering.InternalWidth;
        int minimumHeight = _configuration.Rendering.InternalHeight;
        if (bounds.Width >= minimumWidth && bounds.Height >= minimumHeight)
        {
            return;
        }

        if (_graphics.IsFullScreen)
        {
            throw new NotSupportedException("O display não comporta a resolução interna configurada.");
        }

        _resizing = true;
        try
        {
            _graphics.PreferredBackBufferWidth = Math.Max(minimumWidth, bounds.Width);
            _graphics.PreferredBackBufferHeight = Math.Max(minimumHeight, bounds.Height);
            _graphics.ApplyChanges();
        }
        finally
        {
            _resizing = false;
        }
    }

    protected override void Dispose(bool disposing)
    {
        try
        {
            if (disposing)
            {
                Window.ClientSizeChanged -= OnClientSizeChanged;
                if (_renderer is not null)
                {
                    GraphicsDevice.DeviceReset -= OnDeviceReset;
                }

                _renderer?.Dispose();
                _renderer = null;
                _markerTexture?.Dispose();
                _markerTexture = null;
            }
        }
        finally
        {
            base.Dispose(disposing);
        }
    }
}
