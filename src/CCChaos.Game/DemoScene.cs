using CCChaos.Engine.Entities;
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
    private readonly Func<DemoNpc, bool> _tryOpenDialogue;
    private static readonly Comparison<DrawItem> DrawComparison = CompareDrawItems;
    private readonly EntityCollection _entities = new();
    private readonly DemoCharacter _player;
    private readonly DemoNpc[] _npcs;
    private readonly Entity[] _npcEntities;
    private readonly DrawItem[] _drawOrder;
    private readonly PropAssets _propAssets;
    private DemoNpc? _interactionTarget;
    private DemoNpc? _respondingNpc;
    private Texture2D? _markerTexture;
    private bool _markerInvalid;
    private bool _entered;
    private bool _disposed;
    private bool _skipRestoredUpdate;

    public Camera2D Camera { get; } = new();
    public bool FreeCamera { get; private set; }
    public Vector2 PlayerPosition => _player.Entity.Position;
    public int EntityCount => _npcs.Length + 1;
    public string StatusText => _respondingNpc is { ResponseVisible: true } ? _respondingNpc.ResponseText
        : _interactionTarget is not null ? _configuration.Text.InteractionHint : _configuration.Text.NoInteractionHint;

    public DemoScene(GraphicsDevice graphicsDevice, SpriteRenderer renderer, DemoConfiguration configuration,
        ActionInput<DemoAction> input, SceneResourceCounts resources, PlayerAssets playerAssets, PropAssets propAssets,
        MapAssets area, string spawn, Action<MapAssets.Transition> requestTransition, Func<DemoNpc, bool> tryOpenDialogue,
        DemoSaveData? state = null)
    {
        _graphicsDevice = graphicsDevice;
        _renderer = renderer;
        _configuration = configuration;
        _input = input;
        _resources = resources;
        _area = area;
        _propAssets = propAssets;
        _requestTransition = requestTransition;
        _tryOpenDialogue = tryOpenDialogue;
        _player = new DemoCharacter("player", area.GetSpawn(spawn), playerAssets, Color.White);
        _npcs = new DemoNpc[area.Npcs.Count];
        _npcEntities = new Entity[_npcs.Length];
        _drawOrder = new DrawItem[_npcs.Length + 1 + area.Props.Count];
        _drawOrder[0] = new DrawItem(_player, null);
        TimeSpan responseDuration = TimeSpan.FromSeconds(configuration.InteractionResponseSeconds);
        for (int i = 0; i < _npcs.Length; i++)
        {
            _npcs[i] = new DemoNpc(area, area.Npcs[i], playerAssets, configuration.InteractionRange, responseDuration);
            _npcEntities[i] = _npcs[i].Character.Entity;
            _drawOrder[i + 1] = new DrawItem(_npcs[i].Character, null);
        }
        for (int i = 0; i < area.Props.Count; i++)
            _drawOrder[_npcs.Length + 1 + i] = new DrawItem(null, area.Props[i]);
        if (state is not null)
        {
            _player.RestoreState(state.Player);
            foreach (DemoNpc npc in _npcs)
                npc.RestoreState(Array.Find(state.Npcs, saved => saved.Entity.Id == npc.Character.Entity.Id)!);
            FollowPlayer();
            _skipRestoredUpdate = true;
        }
    }

    public DemoSaveData CaptureState(DemoAudioSettings audio) => new()
    {
        AreaId = _area.Id,
        Player = _player.Entity.CaptureState(),
        Npcs = Array.ConvertAll(_npcs, npc => npc.CaptureState()),
        Audio = audio,
    };

    public void Enter()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_entered) throw new InvalidOperationException("A cena já está ativa.");
        RecreateMarkerTexture();
        try
        {
            _entities.Add(_player.Entity);
            for (int i = 0; i < _npcs.Length; i++) _entities.Add(_npcs[i].Character.Entity);
            _graphicsDevice.DeviceReset += OnDeviceReset;
        }
        catch
        {
            _entities.Clear();
            throw;
        }
        _resources.EntitiesAdded(_entities.Count);
        _entered = true;
        _resources.SceneEntered();
    }

    public void Exit()
    {
        if (!_entered) return;
        _graphicsDevice.DeviceReset -= OnDeviceReset;
        _resources.EntitiesRemoved(_entities.Count);
        _entities.Clear();
        _interactionTarget = null;
        _respondingNpc = null;
        _entered = false;
        _resources.SceneExited();
    }

    public void Update(TimeSpan elapsed)
    {
        if (!_entered) throw new InvalidOperationException("A cena precisa estar ativa para atualizar.");
        // O primeiro update aplica a transição sem alterar o snapshot por teclas que já estavam mantidas.
        if (_skipRestoredUpdate) { _skipRestoredUpdate = false; return; }
        if (_input.IsPressed(DemoAction.ToggleCamera)) FreeCamera = !FreeCamera;
        Vector2 direction = _input.GetMovement(DemoAction.MoveLeft, DemoAction.MoveRight, DemoAction.MoveUp, DemoAction.MoveDown);
        var maximumCamera = new Vector2(
            Math.Max(0, _area.Map.PixelSize.X - _configuration.Rendering.InternalWidth),
            Math.Max(0, _area.Map.PixelSize.Y - _configuration.Rendering.InternalHeight));
        if (FreeCamera)
        {
            Camera.Position = Vector2.Clamp(Camera.Position + direction * _configuration.CameraSpeed * (float)elapsed.TotalSeconds,
                Vector2.Zero, maximumCamera);
        }
        else
        {
            _player.Move(_area.Map, direction * _configuration.PlayerSpeed * (float)elapsed.TotalSeconds);
            FollowPlayer();
            for (int i = 0; i < _area.Transitions.Count; i++)
            {
                MapAssets.Transition transition = _area.Transitions[i];
                if (transition.Region.Intersects(_player.Entity.Position, _player.Entity.Size))
                {
                    _requestTransition(transition);
                    break;
                }
            }
        }
        _player.UpdateAnimation(FreeCamera ? Vector2.Zero : direction, !FreeCamera && direction != Vector2.Zero, elapsed);
        // Update segue a ordem dos dados; ordenar o draw não muda a ordem dos comportamentos.
        for (int i = 0; i < _npcs.Length; i++) _npcs[i].Update(elapsed, _player);
        Entity? target = FreeCamera ? null : InteractionQuery.FindNearest(_player.Entity, _npcEntities, _configuration.InteractionRange);
        _interactionTarget = null;
        for (int i = 0; i < _npcs.Length; i++)
            if (ReferenceEquals(_npcs[i].Character.Entity, target)) _interactionTarget = _npcs[i];
        if (_interactionTarget is not null && _input.IsPressed(DemoAction.Interact) && _tryOpenDialogue(_interactionTarget))
        {
            _interactionTarget.Interact();
            _respondingNpc = _interactionTarget;
        }
        for (int i = 0; i < _npcs.Length; i++) _npcs[i].SetTarget(ReferenceEquals(_npcs[i], _interactionTarget));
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
        for (int i = 0; i < _drawOrder.Length; i++) _drawOrder[i].RefreshKey(i);
        Array.Sort(_drawOrder, DrawComparison);
        for (int i = 0; i < _drawOrder.Length; i++) _drawOrder[i].Draw(_renderer, _propAssets.Texture);
        _renderer.EndPass();
        _renderer.BeginWorld(Camera, RenderLayer.Foreground);
        _area.Renderer.DrawLayer(_renderer, Camera, viewport, RenderLayer.Foreground);
        _renderer.DrawRectangle(new Rectangle(tileSize * 5 + 8, tileSize * 11, 1, tileSize * 3), Color.Yellow);
        _renderer.EndPass();
    }

    private static int CompareDrawItems(DrawItem left, DrawItem right) => DepthSort.Compare(left.Key, right.Key);

    private struct DrawItem
    {
        public DepthSortKey Key;
        public readonly DemoCharacter? Character;
        public readonly MapAssets.PropPlacement? Prop;

        public DrawItem(DemoCharacter? character, MapAssets.PropPlacement? prop)
        {
            Key = default;
            Character = character;
            Prop = prop;
        }

        public void RefreshKey(int sequence)
        {
            if (Character is not null)
            {
                Key = new DepthSortKey(Character.Entity.Position.Y + Character.Entity.Size.Y, Character.Entity.Id,
                    sequence: sequence);
                return;
            }

            MapAssets.PropPlacement prop = Prop!;
            Key = new DepthSortKey(prop.Position.Y + prop.Definition.FootprintSize.Y, prop.Id, sequence: sequence);
        }

        public readonly void Draw(SpriteRenderer renderer, Texture2D propTexture)
        {
            if (Character is not null)
            {
                Character.Draw(renderer);
                return;
            }

            MapAssets.PropPlacement prop = Prop!;
            Vector2 position = prop.Position + prop.Definition.VisualOffset;
            position = new Vector2(MathF.Round(position.X, MidpointRounding.AwayFromZero),
                MathF.Round(position.Y, MidpointRounding.AwayFromZero));
            renderer.DrawSprite(propTexture, position, Color.White, prop.Definition.SourceRectangle);
        }
    }

    private void FollowPlayer()
    {
        // Mantém o personagem abaixo do painel sem alterar o contrato de câmera da engine.
        var anchor = new Vector2(_configuration.Rendering.InternalWidth * 0.5f, _configuration.Rendering.InternalHeight * 0.8f);
        var maximum = new Vector2(Math.Max(0, _area.Map.PixelSize.X - _configuration.Rendering.InternalWidth),
            Math.Max(0, _area.Map.PixelSize.Y - _configuration.Rendering.InternalHeight));
        Camera.Position = Vector2.Clamp(_player.Entity.Position - anchor, Vector2.Zero, maximum);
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
