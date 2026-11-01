using CCChaos.Engine.Animation;
using CCChaos.Engine.Input;
using CCChaos.Engine.Rendering;
using CCChaos.Engine.Scenes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CCChaos.Game;

internal sealed class DemoScene : IScene
{
    private const int WorldColumns = 96;
    private const int WorldRows = 64;
    private readonly GraphicsDevice _graphicsDevice;
    private readonly SpriteRenderer _renderer;
    private readonly DemoConfiguration _configuration;
    private readonly ActionInput<DemoAction> _input;
    private readonly SceneResourceCounts _resources;
    private readonly int _index;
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
        ActionInput<DemoAction> input, SceneResourceCounts resources, int index, PlayerAssets playerAssets)
    {
        _graphicsDevice = graphicsDevice;
        _renderer = renderer;
        _configuration = configuration;
        _input = input;
        _resources = resources;
        _index = index;
        _playerAssets = playerAssets;
        _animation = new AnimationPlayer(playerAssets[_idleClip]);
        _playerPosition = new Vector2(configuration.TileSize * 15, configuration.TileSize * 13);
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
            Math.Max(0, _configuration.TileSize * (float)WorldColumns - _configuration.Rendering.InternalWidth),
            Math.Max(0, _configuration.TileSize * (float)WorldRows - _configuration.Rendering.InternalHeight));
        if (FreeCamera)
        {
            Camera.Position = Vector2.Clamp(Camera.Position + direction * _configuration.CameraSpeed * deltaTime,
                Vector2.Zero, maximumCamera);
        }
        else
        {
            Vector2 maximumPlayer = new(_configuration.TileSize * (float)WorldColumns - _playerAssets.Sheet.FrameSize.X,
                _configuration.TileSize * (float)WorldRows - _playerAssets.Sheet.FrameSize.Y);
            _playerPosition = Vector2.Clamp(_playerPosition + direction * _configuration.PlayerSpeed * deltaTime,
                Vector2.Zero, maximumPlayer);
            // Mantém o personagem abaixo do painel de diagnóstico, sem mudar a câmera da engine.
            var anchor = new Vector2(_configuration.Rendering.InternalWidth * 0.5f, _configuration.Rendering.InternalHeight * 0.8f);
            Camera.Position = Vector2.Clamp(_playerPosition - anchor, Vector2.Zero, maximumCamera);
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
        Vector2 cameraPosition = Camera.DrawPosition;
        int firstColumn = Math.Clamp((int)MathF.Floor(cameraPosition.X / tileSize), 0, WorldColumns - 1);
        int firstRow = Math.Clamp((int)MathF.Floor(cameraPosition.Y / tileSize), 0, WorldRows - 1);
        int lastColumn = Math.Min(WorldColumns, (int)MathF.Ceiling((cameraPosition.X + _configuration.Rendering.InternalWidth) / tileSize));
        int lastRow = Math.Min(WorldRows, (int)MathF.Ceiling((cameraPosition.Y + _configuration.Rendering.InternalHeight) / tileSize));
        _renderer.BeginWorld(Camera, RenderLayer.Background);
        for (int row = firstRow; row < lastRow; row++)
        {
            for (int column = firstColumn; column < lastColumn; column++)
            {
                int worldX = column * tileSize;
                int worldY = row * tileSize;
                bool alternate = ((column + row) & 1) != 0;
                Color color = (_index & 1) == 0
                    ? (alternate ? new Color(42, 60, 68) : new Color(32, 46, 55))
                    : (alternate ? new Color(74, 52, 40) : new Color(58, 41, 34));
                _renderer.DrawRectangle(new Rectangle(worldX, worldY, tileSize, tileSize), color);
                _renderer.DrawRectangle(new Rectangle(worldX, worldY, tileSize, 1), new Color(72, 90, 100));
                _renderer.DrawRectangle(new Rectangle(worldX, worldY, 1, tileSize), new Color(72, 90, 100));
            }
        }

        _renderer.EndPass();
        _renderer.BeginWorld(Camera, RenderLayer.World);
        _renderer.DrawSprite(_markerTexture!, new Vector2(tileSize * 5 + 4, tileSize * 12 + 4), Color.White);
        _renderer.DrawSprite(_markerTexture!, new Vector2(tileSize * 15 + 4, tileSize * 13 + 4), Color.White);
        _renderer.DrawSprite(_markerTexture!, new Vector2(tileSize * 25 + 4, tileSize * 12 + 4), Color.White);
        var playerDrawPosition = new Vector2(MathF.Round(_playerPosition.X), MathF.Round(_playerPosition.Y));
        _renderer.DrawSprite(_playerAssets.Texture, playerDrawPosition, Color.White,
            _playerAssets.Sheet.GetFrameRectangle(_animation.FrameIndex));
        _renderer.EndPass();
        _renderer.BeginWorld(Camera, RenderLayer.Foreground);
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
