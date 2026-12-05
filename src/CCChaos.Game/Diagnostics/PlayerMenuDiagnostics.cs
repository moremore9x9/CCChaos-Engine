using System.Diagnostics;
using System.Text.Json;
using CCChaos.Engine.Rendering;
using Microsoft.Xna.Framework.Input;

namespace CCChaos.Game;

/// <summary>Roteiro limitado no loop real. Injeta estados de teclado e captura o render target
/// publicado. A gestão dos slots sintéticos continua no roteiro do título.</summary>
internal sealed class PlayerMenuDiagnostics(string? captureDirectory)
{
    private static readonly KeyboardState MenuKey = new(Keys.E);
    private static readonly KeyboardState PageKey = new(Keys.Tab);
    private static readonly KeyboardState BlockedWorldKeys = new(Keys.F3, Keys.F5, Keys.F9, Keys.F10, Keys.C);
    private readonly List<double> _stableFrames = new(240);
    private readonly List<double> _actionFrames = new(2600);
    private int _cycles;
    private int _tabsInCycle;
    private int _tabs;
    private int _samples;
    private bool _released = true;
    private bool _started;
    private bool _checkedMenu;
    private long? _pausedAt;
    private string? _nextCapture;
    private bool _capturePending;
    private long _stableUntilDraw;
    private long _lastDraw;
    private int _inactive;
    private int _updates;
    private int _draws;
    private int _stableUpdates;
    private int _stableInactive;
    private long _captureBytes;
    private bool _captureThisDraw;
    private long _stableUpdateBytes;
    private long _stableDrawBytes;
    private long _actionUpdateBytes;
    private long _actionDrawBytes;
    private bool _stable;
    private bool _expectOpen;

    public KeyboardState KeyState { get; private set; }
    public bool Finished { get; private set; }
    public bool Running => _started && !Finished;
    public bool ShowingSamples => Running && _cycles == 0 && _tabsInCycle == 10 && _samples is > 0 and <= 8;

    public void Start() => _started = true;

    public void BeforeInput(DemoGame game)
    {
        KeyState = default;
        if (!Running) return;
        if (!_checkedMenu)
        {
            _checkedMenu = true;
            return;
        }
        if (_capturePending) return;
        if (!_released)
        {
            _released = true;
            return;
        }
        if (!_expectOpen)
        {
            if (_cycles == 200) { Finished = true; return; }
            _expectOpen = true;
            _tabsInCycle = 0;
            KeyState = MenuKey;
            if (_cycles == 0) ScheduleCapture("menu-00-inventory");
        }
        else if (_tabsInCycle < (_cycles == 0 ? 10 : _cycles >= 195 ? 4 : 5))
        {
            _tabsInCycle++;
            _tabs++;
            KeyState = PageKey;
            if (_cycles == 0 && _tabsInCycle < 10)
                ScheduleCapture($"menu-{_tabsInCycle:00}-{(PlayerMenuPage)_tabsInCycle}");
        }
        else if (_cycles == 0 && _samples < 8)
        {
            game.PreparePlayerMenuSample(_samples);
            if (_samples == 2)
            {
                KeyState = BlockedWorldKeys;
                _released = false;
            }
            else ScheduleCapture(_samples switch
            {
                0 => "menu-compact-150",
                1 => "menu-item-held",
                3 => "menu-item-tooltip",
                4 => "menu-options-scrolled",
                5 => "menu-exit-confirm",
                6 => "menu-compact-pt",
                _ => "menu-return-gameplay",
            });
            _samples++;
            return;
        }
        else
        {
            if (_cycles == 0 && _stableUntilDraw == 0)
                _stableUntilDraw = game.DrawCount + 180;
            if (_cycles == 0 && game.DrawCount < _stableUntilDraw)
            {
                _stable = true;
                return;
            }
            _stable = false;
            _cycles++;
            _expectOpen = false;
            KeyState = MenuKey;
        }
        _released = false;
    }

    public void AfterUpdate(DemoGame game, long bytes, bool active)
    {
        if (!Running) return;
        _updates++;
        if (!active) _inactive++;
        if (_stable) { _stableUpdates++; _stableUpdateBytes += bytes; if (!active) _stableInactive++; }
        else _actionUpdateBytes += bytes;
        if (ShowingSamples && _samples == 3 && (game.MenuFixtureHasSave || !game.PlayerMenuItemHeld))
            throw new InvalidOperationException("O cursor ou o save mudou por input de mundo durante o menu.");
        if (game.IsPlayerMenuOpen != _expectOpen)
            throw new InvalidOperationException("O input sintético não abriu ou fechou o menu conforme esperado.");
        if (_expectOpen)
        {
            if (_pausedAt is long tick && game.MenuWorldTicks != tick)
                throw new InvalidOperationException("O relógio avançou sob o menu modal.");
            _pausedAt = game.MenuWorldTicks;
            if (_tabsInCycle == 0 && game.MenuPage != PlayerMenuPage.Inventory)
                throw new InvalidOperationException("A abertura não voltou ao Inventário.");
        }
        else _pausedAt = null;
    }

    public void AfterDraw(long bytes)
    {
        if (!Running) return;
        _draws++;
        long now = Stopwatch.GetTimestamp();
        if (_stable) _stableDrawBytes += bytes;
        else if (_captureThisDraw) _captureBytes += bytes;
        else _actionDrawBytes += bytes;
        if (_lastDraw != 0 && !_captureThisDraw)
        {
            var intervals = _stable ? _stableFrames : _actionFrames;
            if (intervals.Count < 5000) intervals.Add(Stopwatch.GetElapsedTime(_lastDraw, now).TotalMilliseconds);
        }
        _captureThisDraw = false;
        _lastDraw = now;
    }

    private void ScheduleCapture(string name)
    {
        _nextCapture = name;
        _capturePending = captureDirectory is not null;
    }

    public void Capture(SpriteRenderer renderer)
    {
        if (!_capturePending) return;
        using var stream = new FileStream(Path.Combine(captureDirectory!, _nextCapture + ".png"), FileMode.CreateNew);
        renderer.CaptureFrame(stream);
        _capturePending = false;
        _captureThisDraw = true;
    }

    public void Report()
    {
        if (!Finished || _cycles != 200 || _tabs != 1000)
            throw new InvalidOperationException("Roteiro de menu incompleto.");
        Console.WriteLine("PLAYER_MENU " + JsonSerializer.Serialize(new
        {
            cycles = _cycles, tabs = _tabs, updates = _updates, draws = _draws, inactiveUpdates = _inactive,
            stable = new { updates = _stableUpdates, draws = _stableFrames.Count, inactiveUpdates = _stableInactive, updateBytes = _stableUpdateBytes,
                drawBytes = _stableDrawBytes, timing = Summarize(_stableFrames) },
            captureDrawBytes = _captureBytes,
            interacting = new { updateBytes = _actionUpdateBytes, drawBytes = _actionDrawBytes, timing = Summarize(_actionFrames) },
        }));
    }

    private static object Summarize(List<double> values)
    {
        values.Sort();
        return values.Count == 0 ? new { p50 = 0d, p95 = 0d, max = 0d }
            : new { p50 = values[(values.Count - 1) / 2], p95 = values[(values.Count * 95 + 99) / 100 - 1], max = values[^1] };
    }
}
