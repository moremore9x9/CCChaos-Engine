using System.Diagnostics;
using System.Globalization;
using System.Text;
using CCChaos.Engine.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace CCChaos.Game;

internal sealed class DemoGame : Microsoft.Xna.Framework.Game
{
    private readonly DemoConfiguration _configuration;
    private readonly int? _frameLimit;
    private readonly FrameDiagnostics _diagnostics = new();
    private readonly StringBuilder _diagnosticsText = new(512);
    private SpriteBatch? _spriteBatch;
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
        _ = new GraphicsDeviceManager(this)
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

    protected override void LoadContent()
    {
        // Content possui a fonte; somente SpriteBatch pertence diretamente à demonstração.
        _font = Content.Load<SpriteFont>("Fonts/Diagnostics");
        _spriteBatch = new SpriteBatch(GraphicsDevice);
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

        GraphicsDevice.Clear(new Color(20, 24, 32));
        SpriteBatch spriteBatch = _spriteBatch!;
        SpriteFont font = _font!;
        spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        spriteBatch.DrawString(font, _configuration.Text.Heading, new Vector2(16, 16), Color.White);
        spriteBatch.DrawString(font, _configuration.Text.Instructions, new Vector2(16, 44), Color.LightGray);
        if (_diagnosticsVisible)
        {
            spriteBatch.DrawString(font, _diagnosticsText, new Vector2(16, 88), Color.LightGreen);
        }

        spriteBatch.End();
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
            gen0 - _lastGen0, gen1 - _lastGen1, gen2 - _lastGen2);
        if (_configuration.LogDiagnostics)
        {
            Console.WriteLine(_diagnosticsText.ToString());
        }

        _lastGen0 = gen0;
        _lastGen1 = gen1;
        _lastGen2 = gen2;
        _intervalStarted = now;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _spriteBatch?.Dispose();
            _spriteBatch = null;
        }

        base.Dispose(disposing);
    }
}
