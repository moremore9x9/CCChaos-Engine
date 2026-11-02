using System.Diagnostics;
using System.Globalization;
using System.Text;
using CCChaos.Engine.Diagnostics;
using CCChaos.Engine.Input;
using CCChaos.Engine.Rendering;
using CCChaos.Engine.Scenes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CCChaos.Game;

internal sealed class DemoGame : Microsoft.Xna.Framework.Game
{
    private readonly DemoConfiguration _configuration;
    private readonly int? _frameLimit;
    private readonly FrameDiagnostics _diagnostics = new();
    private readonly StringBuilder _diagnosticsText = new(512);
    private readonly GraphicsDeviceManager _graphics;
    private readonly SceneManager _scenes = new();
    private readonly SceneResourceCounts _sceneResources = new();
    private readonly KeyboardInputSource<DemoAction> _keyboardSource;
    private readonly ActionInput<DemoAction> _input;
    private readonly GameplayInputGate _gameplayInput = new();
    private readonly SceneStressCheck? _sceneCheck;
    private int _sceneIndex;
    private SpriteRenderer? _renderer;
    private bool _resizing;
    private SpriteFont? _font;
    private PlayerAssets? _playerAssets;
    private DemoDialogue? _dialogue;
    private DialogueCatalog? _dialogues;
    private MapAssets[] _maps = [];
    private MapAssets.Transition? _pendingAreaTransition;
    private bool _diagnosticsVisible;
    private long _intervalStarted;
    private int _lastGen0;
    private int _lastGen1;
    private int _lastGen2;

    public long DrawCount { get; private set; }
    public long UpdateCount { get; private set; }
    public bool SceneCheckCompleted => _sceneCheck?.Completed ?? false;

    public DemoGame(DemoConfiguration configuration, int? frameLimit, int? sceneCycles, IInputSource<DemoAction>? inputSource = null)
    {
        _configuration = configuration;
        _frameLimit = frameLimit;
        _keyboardSource = new KeyboardInputSource<DemoAction>(configuration.Bindings);
        // A fonte alternativa é emprestada e permite exercitar o host com input determinístico, sem simular teclas do desktop.
        _input = new ActionInput<DemoAction>(inputSource ?? _keyboardSource);
        if (sceneCycles.HasValue) _sceneCheck = new SceneStressCheck(sceneCycles.Value);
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
        // Content possui fonte e atlas compartilhados; as cenas apenas os emprestam e possuem sua textura procedural.
        _font = Content.Load<SpriteFont>("Fonts/Diagnostics");
        _dialogue = new DemoDialogue(_font, _configuration);
        _dialogues = DialogueCatalog.Load(_font, _dialogue);
        _playerAssets = PlayerAssets.Load(Content);
        _maps = new MapAssets[_configuration.MapFiles.Length];
        for (int i = 0; i < _maps.Length; i++)
            _maps[i] = MapAssets.Load(Content, _configuration.MapFiles[i], _configuration.TileSize, _playerAssets.Sheet.FrameSize.ToVector2());
        MapAssets.ValidateLinks(_maps, _configuration.InitialSpawn);
        foreach (MapAssets area in _maps)
            foreach (MapAssets.NpcDefinition npc in area.Npcs) _ = _dialogues.Get(npc.DialogueId);
        _renderer = new SpriteRenderer(GraphicsDevice, _configuration.Rendering);
        _scenes.RequestChange(CreateScene());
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

        _keyboardSource.Enabled = IsActive;
        _input.Update();
        if (_input.IsPressed(DemoAction.ToggleDiagnostics)) _diagnosticsVisible = !_diagnosticsVisible;
        if (_input.IsPressed(DemoAction.ToggleScaling))
            _renderer!.ScalingMode = _renderer.ScalingMode == ScalingMode.Integer ? ScalingMode.Fit : ScalingMode.Integer;

        bool modalActive = _dialogue!.IsOpen;
        bool gameplayEnabled = _gameplayInput.Update(modalActive, AnyGameplayActionHeld());
        if (modalActive)
        {
            if (_input.IsPressed(DemoAction.Exit)) _dialogue.Close();
            else if (_input.IsPressed(DemoAction.AdvanceDialogue)) _dialogue.Advance();
        }
        if (gameplayEnabled)
        {
            if (_input.IsHeld(DemoAction.Exit)) Exit();
            if (_scenes.Current is not null && (_sceneCheck is not null
                ? !_sceneCheck.Completed : _input.IsPressed(DemoAction.SwitchScene)))
            {
                _pendingAreaTransition = null;
                _sceneIndex = (_sceneIndex + 1) % _configuration.Text.SceneNames.Length;
                _scenes.RequestChange(CreateScene());
            }
            else if (_pendingAreaTransition is MapAssets.Transition transition)
            {
                _pendingAreaTransition = null;
                _sceneIndex = 0;
                while (_sceneIndex < _maps.Length && _maps[_sceneIndex].Id != transition.TargetMap) _sceneIndex++;
                if (_sceneIndex == _maps.Length) throw new InvalidOperationException("O destino validado não está mais registrado.");
                _scenes.RequestChange(CreateScene(transition.TargetSpawn));
            }
            _scenes.Update(gameTime.ElapsedGameTime);
        }
        _sceneCheck?.Observe(_scenes.TransitionCount - 1, _sceneResources, _maps[_sceneIndex].Npcs.Count + 1);
        UpdateCount++;
        base.Update(gameTime);

        long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
        _diagnostics.RecordUpdate(Stopwatch.GetElapsedTime(started), allocatedBytes);
    }

    protected override void Draw(GameTime gameTime)
    {
        long started = Stopwatch.GetTimestamp();
        long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

        SpriteRenderer renderer = _renderer!;
        var presentation = GraphicsDevice.PresentationParameters;
        Rectangle clientBounds = Window.ClientBounds;
        var display = clientBounds.Width <= 0 || clientBounds.Height <= 0
            ? default
            : new DisplayMetrics(presentation.BackBufferWidth, presentation.BackBufferHeight);
        if (renderer.BeginFrame(display, new Color(20, 24, 32), Color.Black))
        {
            _scenes.Draw();
            renderer.BeginUi();
            renderer.DrawRectangle(new Rectangle(4, 4, _configuration.Rendering.InternalWidth - 8,
                _diagnosticsVisible ? 180 : 68), new Color(0, 0, 0, 210));
            renderer.DrawText(_font!, _configuration.Text.Heading, new Vector2(8, 8), Color.White);
            renderer.DrawText(_font!, _configuration.Text.Instructions, new Vector2(8, 24), Color.LightGray);
            if (_diagnosticsVisible)
            {
                renderer.DrawText(_font!, _diagnosticsText, new Vector2(8, 76), Color.LightGreen);
            }

            if (_scenes.Current is DemoScene scene && !_dialogue!.IsOpen)
            {
                renderer.DrawRectangle(new Rectangle(4, _configuration.Rendering.InternalHeight - 22,
                    _configuration.Rendering.InternalWidth - 8, 18), new Color(0, 0, 0, 210));
                string status = _gameplayInput.WaitingForRelease ? _configuration.Text.DialogueReleaseHint : scene.StatusText;
                renderer.DrawText(_font!, status, new Vector2(8, _configuration.Rendering.InternalHeight - 20), Color.White);
            }
            _dialogue!.Draw(renderer);
            renderer.EndPass();
            renderer.EndFrame();
        }

        base.Draw(gameTime);
        DrawCount++;

        long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
        _diagnostics.RecordDraw(Stopwatch.GetElapsedTime(started), allocatedBytes);

        // Texto e log são atualizados fora dos trechos medidos; o intervalo real inclui esse custo.
        bool finished = (_frameLimit.HasValue && DrawCount >= _frameLimit.Value) || SceneCheckCompleted;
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
        var activeScene = _scenes.Current as DemoScene;
        Vector2 cameraPosition = activeScene?.Camera.DrawPosition ?? Vector2.Zero;
        _diagnosticsText.Clear();
        _diagnosticsText.AppendFormat(CultureInfo.InvariantCulture, _configuration.Text.DiagnosticsFormat,
            snapshot.FramesPerSecond, snapshot.UpdatesPerSecond, snapshot.FrameIntervalMilliseconds,
            snapshot.UpdateMilliseconds, snapshot.DrawMilliseconds,
            snapshot.UpdateAllocatedBytes, snapshot.DrawAllocatedBytes,
            gen0 - _lastGen0, gen1 - _lastGen1, gen2 - _lastGen2,
            cameraPosition.X, cameraPosition.Y,
            _renderer!.ScalingMode == ScalingMode.Integer ? _configuration.Text.IntegerScaleLabel : _configuration.Text.FitScaleLabel,
            _configuration.Text.SceneNames[_sceneIndex], _sceneResources.ActiveScenes, _sceneResources.Textures,
            _scenes.TransitionCount - 1,
            activeScene?.FreeCamera == true ? _configuration.Text.FreeCameraLabel : _configuration.Text.FollowCameraLabel, _sceneResources.Entities);
        if (_configuration.LogDiagnostics)
        {
            Console.WriteLine(_diagnosticsText.ToString());
        }

        _lastGen0 = gen0;
        _lastGen1 = gen1;
        _lastGen2 = gen2;
        _intervalStarted = now;
    }

    private DemoScene CreateScene(string? spawn = null) => new(GraphicsDevice, _renderer!, _configuration, _input, _sceneResources,
        _playerAssets!, _maps[_sceneIndex], spawn ?? _configuration.InitialSpawn, RequestAreaTransition, TryOpenDialogue);

    private bool TryOpenDialogue(DemoNpc npc)
    {
        if (_pendingAreaTransition.HasValue || _dialogue!.IsOpen || _sceneCheck is not null) return false;
        _dialogue.Open(_dialogues!.Get(npc.DialogueId));
        return true;
    }

    private bool AnyGameplayActionHeld() => _input.IsHeld(DemoAction.Interact) || _input.IsHeld(DemoAction.AdvanceDialogue)
        || _input.IsHeld(DemoAction.Exit) || _input.IsHeld(DemoAction.SwitchScene) || _input.IsHeld(DemoAction.ToggleCamera)
        || _input.IsHeld(DemoAction.MoveLeft) || _input.IsHeld(DemoAction.MoveRight)
        || _input.IsHeld(DemoAction.MoveUp) || _input.IsHeld(DemoAction.MoveDown);

    private void RequestAreaTransition(MapAssets.Transition transition)
    {
        if (_pendingAreaTransition.HasValue) throw new InvalidOperationException("Já existe uma transição de área pendente.");
        _pendingAreaTransition = transition;
    }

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
                try
                {
                    _dialogue?.Close();
                    _scenes.Dispose();
                    if (_sceneResources.ActiveScenes != 0 || _sceneResources.Textures != 0 || _sceneResources.Entities != 0)
                        throw new InvalidOperationException("Restaram recursos de cena após o descarte.");
                    Console.WriteLine("Recursos de cena após descarte: cenas=0; texturas=0; entidades=0.");
                }
                finally
                {
                    _renderer?.Dispose();
                    _renderer = null;
                }
            }
        }
        finally
        {
            base.Dispose(disposing);
        }
    }
}
