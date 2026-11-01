using CCChaos.Engine.Animation;
using CCChaos.Engine.Collision;
using CCChaos.Engine.Input;
using CCChaos.Engine.Rendering;
using CCChaos.Engine.Scenes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CCChaos.Game;

internal sealed class DemoScene : IScene
{
    private readonly GraphicsDevice _graphicsDevice;
    private readonly SpriteRenderer _renderer;
    private readonly DemoConfiguration _configuration;
    private readonly ActionInput<DemoAction> _input;
    private readonly SceneResourceCounts _resources;
    private readonly MapAssets _area;
    private readonly Action<MapAssets.Transition> _requestTransition;
    private readonly PlayerAssets _playerAssets;
    private readonly AnimationPlayer _animation;
    private string _idleClip = "idleDown";
    private Texture2D? _markerTexture;
    private bool _markerInvalid;
    private bool _entered;
    private bool _disposed;
    private Vector2 _playerPosition;

    public Camera2D Camera { get; } = new();
    public bool FreeCamera { get; private set; }

    public DemoScene(GraphicsDevice graphicsDevice, SpriteRenderer renderer, DemoConfiguration configuration,
        ActionInput<DemoAction> input, SceneResourceCounts resources, PlayerAssets playerAssets, MapAssets area,
        string spawn, Action<MapAssets.Transition> requestTransition)
    {
        _graphicsDevice = graphicsDevice;
        _renderer = renderer;
        _configuration = configuration;
        _input = input;
        _resources = resources;
        _area = area;
        _requestTransition = requestTransition;
        _playerAssets = playerAssets;
        _animation = new AnimationPlayer(playerAssets[_idleClip]);
        _playerPosition = area.GetSpawn(spawn);
    }

    public void Enter()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_entered) throw new InvalidOperationException("A cena já está ativa.");
        RecreateMarkerTexture();
        _graphicsDevice.DeviceReset += OnDeviceReset;
        _entered = true;
        _resources.SceneEntered();
    }

    public void Exit()
    {
        if (!_entered) return;
        _graphicsDevice.DeviceReset -= OnDeviceReset;
        _entered = false;
        _resources.SceneExited();
    }

    public void Update(TimeSpan elapsed)
    {
        if (!_entered) throw new InvalidOperationException("A cena precisa estar ativa para atualizar.");
        if (_input.IsPressed(DemoAction.ToggleCamera)) FreeCamera = !FreeCamera;
        Vector2 direction = _input.GetMovement(DemoAction.MoveLeft, DemoAction.MoveRight, DemoAction.MoveUp, DemoAction.MoveDown);
        float deltaTime = (float)elapsed.TotalSeconds;
        Vector2 maximumCamera = new(
            Math.Max(0, _area.Map.PixelSize.X - _configuration.Rendering.InternalWidth),
            Math.Max(0, _area.Map.PixelSize.Y - _configuration.Rendering.InternalHeight));
        if (FreeCamera)
        {
            Camera.Position = Vector2.Clamp(Camera.Position + direction * _configuration.CameraSpeed * deltaTime,
                Vector2.Zero, maximumCamera);
        }
        else
        {
            Vector2 size = _playerAssets.Sheet.FrameSize.ToVector2();
            _playerPosition = TileCollision.Move(_area.Map, _playerPosition, size,
                direction * _configuration.PlayerSpeed * deltaTime);
            // Mantém o personagem abaixo do painel de diagnóstico, sem mudar a câmera da engine.
            var anchor = new Vector2(_configuration.Rendering.InternalWidth * 0.5f, _configuration.Rendering.InternalHeight * 0.8f);
            Camera.Position = Vector2.Clamp(_playerPosition - anchor, Vector2.Zero, maximumCamera);
            for (int i = 0; i < _area.Transitions.Count; i++)
            {
                MapAssets.Transition transition = _area.Transitions[i];
                if (transition.Region.Intersects(_playerPosition, size))
                {
                    _requestTransition(transition);
                    break;
                }
            }
        }

        string clip = _idleClip;
        if (!FreeCamera && direction != Vector2.Zero)
        {
            // Na diagonal, a direção vertical define a pose; isso não altera o vetor normalizado de movimento.
            (clip, _idleClip) = direction.Y switch
            {
                < 0 => ("walkUp", "idleUp"),
                > 0 => ("walkDown", "idleDown"),
                _ => direction.X < 0 ? ("walkLeft", "idleLeft") : ("walkRight", "idleRight"),
            };
        }
        _animation.Play(_playerAssets[clip]);
        _animation.Update(elapsed);
    }

    public void Draw()
    {
        if (!_entered) throw new InvalidOperationException("A cena precisa estar ativa para desenhar.");
        if (_markerInvalid) RecreateMarkerTexture();
        int tileSize = _configuration.TileSize;
        var viewport = new Point(_configuration.Rendering.InternalWidth, _configuration.Rendering.InternalHeight);
        _renderer.BeginWorld(Camera, RenderLayer.Background);
        _area.Renderer.DrawLayer(_renderer, Camera, viewport, RenderLayer.Background);
        _renderer.EndPass();
        _renderer.BeginWorld(Camera, RenderLayer.World);
        _area.Renderer.DrawLayer(_renderer, Camera, viewport, RenderLayer.World);
        _renderer.DrawSprite(_markerTexture!, new Vector2(tileSize * 5 + 4, tileSize * 12 + 4), Color.White);
        _renderer.DrawSprite(_markerTexture!, new Vector2(tileSize * 15 + 4, tileSize * 13 + 4), Color.White);
        _renderer.DrawSprite(_markerTexture!, new Vector2(tileSize * 25 + 4, tileSize * 12 + 4), Color.White);
        var playerDrawPosition = new Vector2(MathF.Round(_playerPosition.X, MidpointRounding.AwayFromZero),
            MathF.Round(_playerPosition.Y, MidpointRounding.AwayFromZero));
        _renderer.DrawSprite(_playerAssets.Texture, playerDrawPosition, Color.White,
            _playerAssets.Sheet.GetFrameRectangle(_animation.FrameIndex));
        _renderer.EndPass();
        _renderer.BeginWorld(Camera, RenderLayer.Foreground);
        _area.Renderer.DrawLayer(_renderer, Camera, viewport, RenderLayer.Foreground);
        _renderer.DrawRectangle(new Rectangle(tileSize * 5 + 8, tileSize * 11, 1, tileSize * 3), Color.Yellow);
        _renderer.EndPass();
    }

    private void OnDeviceReset(object? sender, EventArgs e) => _markerInvalid = true;

    private void RecreateMarkerTexture()
    {
        var texture = new Texture2D(_graphicsDevice, 8, 8);
        try
        {
            var pixels = new Color[64];
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                    pixels[y * 8 + x] = ((x + y) & 1) == 0 ? Color.OrangeRed : Color.White;
            texture.SetData(pixels);
        }
        catch
        {
            texture.Dispose();
            throw;
        }

        _resources.TextureCreated();
        if (_markerTexture is not null)
        {
            _markerTexture.Dispose();
            _resources.TextureDisposed();
        }
        _markerTexture = texture;
        _markerInvalid = false;
    }

    public void Dispose()
    {
        if (_disposed) return;
        Exit();
        if (_markerTexture is not null)
        {
            _markerTexture.Dispose();
            _markerTexture = null;
            _resources.TextureDisposed();
        }
        _disposed = true;
    }
}
