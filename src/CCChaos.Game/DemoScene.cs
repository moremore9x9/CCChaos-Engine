using System.Globalization;
using CCChaos.Engine.Collision;
using CCChaos.Engine.Entities;
using CCChaos.Engine.Input;
using CCChaos.Engine.Rendering;
using CCChaos.Engine.Scenes;
using CCChaos.Engine.Simulation;
using CCChaos.Engine.Targeting;
using CCChaos.Engine.World;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CCChaos.Game;

internal sealed class DemoScene : IScene
{
    private readonly GraphicsDevice _graphicsDevice;
    private readonly SpriteRenderer _renderer;
    private readonly DemoConfiguration _configuration;
    private readonly ActionInput<DemoAction> _input;
    private readonly IMouseInputState _mouseInput;
    private readonly Func<Point> _getWindowSize;
    private readonly Func<Vector2, Point, bool> _isMouseInputConsumed;
    private readonly SceneResourceCounts _resources;
    private readonly MapAssets _area;
    private readonly Action<MapAssets.Transition> _requestTransition;
    private readonly Func<DemoNpc, bool> _tryOpenDialogue;
    private readonly EntityCollection _entities = new();
    private readonly DemoCharacter _player;
    private readonly DemoNpc[] _npcs;
    private readonly Entity[] _npcEntities;
    private readonly PropAssets _propAssets;
    private readonly AreaWorldState _areaState;
    private readonly DynamicObstacleGrid _collisionGrid;
    private readonly TargetResolver _targetResolver;
    private readonly FarmingSession _farming;
    private readonly Texture2D _farmingTexture;
    private readonly Func<string?> _getSelectedItemId;
    private readonly FarmSlot[] _farmSlots;
    private readonly DrawItem[] _farmDrawOrder;
    private DrawItem[] _drawOrder;
    private int _drawCount;
    private int _farmDrawCount;
    private DemoNpc? _interactionTarget;
    private DemoNpc? _respondingNpc;
    private TileTarget? _selectedTarget;
    private TileTarget? _farmTarget;
    private string? _selectedTargetStatusText;
    private string? _farmingStatusText;
    private Texture2D? _markerTexture;
    private bool _markerInvalid;
    private bool _entered;
    private bool _disposed;
    private bool _skipRestoredUpdate;

    public Camera2D Camera { get; } = new();
    public bool FreeCamera { get; private set; }
    public Vector2 PlayerPosition => _player.Entity.Position;
    public int EntityCount => _npcs.Length + 1;
    public TileTarget? SelectedTarget => _selectedTarget;
    internal AreaWorldState AreaState => _areaState;
    public string StatusText
    {
        get
        {
            if (_farmingStatusText is string farmingText) return farmingText;
            if (_selectedTargetStatusText is string selectionText) return selectionText;

            if (_respondingNpc is { ResponseVisible: true }) return _respondingNpc.ResponseText;
            if (_interactionTarget is not null) return _configuration.Text.InteractionHint;
            if (string.Equals(_areaState.AreaId, DemoTemporalProgression.MarkerAreaId, StringComparison.Ordinal))
                return DemoTemporalProgression.IsMarkerReached(_areaState)
                    ? _configuration.Text.TemporalMarkerReached
                    : _configuration.Text.TemporalMarkerPending;
            return _configuration.Text.NoInteractionHint;
        }
    }

    public DemoScene(GraphicsDevice graphicsDevice, SpriteRenderer renderer, DemoConfiguration configuration,
        ActionInput<DemoAction> input, IMouseInputState mouseInput, Func<Point> getWindowSize,
        Func<Vector2, Point, bool> isMouseInputConsumed,
        SceneResourceCounts resources, PlayerAssets playerAssets, PropAssets propAssets,
        MapAssets area, string spawn, Action<MapAssets.Transition> requestTransition, Func<DemoNpc, bool> tryOpenDialogue,
        AreaWorldState areaState, Texture2D farmingTexture, FarmingSession farming,
        Func<string?> getSelectedItemId, DemoSaveData? state = null)
    {
        _graphicsDevice = graphicsDevice;
        _renderer = renderer;
        _configuration = configuration;
        _input = input;
        _mouseInput = mouseInput;
        _getWindowSize = getWindowSize;
        _isMouseInputConsumed = isMouseInputConsumed;
        _resources = resources;
        _area = area;
        _propAssets = propAssets;
        _requestTransition = requestTransition;
        _tryOpenDialogue = tryOpenDialogue;
        _areaState = areaState;
        _farmingTexture = farmingTexture;
        _farming = farming;
        _getSelectedItemId = getSelectedItemId;
        _farmSlots = CreateFarmSlots(farming.Farmland, area.Id, configuration.TileSize);
        _farmDrawOrder = new DrawItem[Math.Max(1, _farmSlots.Length)];
        _collisionGrid = new DynamicObstacleGrid(_area.Map);
        _targetResolver = new TargetResolver(_collisionGrid, _areaState, _entities.Items,
            _configuration.TileSize, _configuration.InteractionRange);

        foreach (PlacedObjectState placed in _areaState.GetAll())
        {
            PropAssets.PropDefinition def = _propAssets.Get(placed.DefinitionId);
            int tilesX = (int)(def.FootprintSize.X / _configuration.TileSize);
            int tilesY = (int)(def.FootprintSize.Y / _configuration.TileSize);
            _collisionGrid.AddObstacle(new Point(placed.TileX, placed.TileY), new Point(tilesX, tilesY));
        }

        _player = new DemoCharacter("player", area.GetSpawn(spawn), playerAssets, Color.White);
        _npcs = new DemoNpc[area.Npcs.Count];
        _npcEntities = new Entity[_npcs.Length];

        int totalItems = _npcs.Length + 1 + area.Props.Count + _areaState.Count;
        _drawOrder = new DrawItem[Math.Max(16, totalItems)];
        _drawCount = totalItems;
        _drawOrder[0] = new DrawItem(_player, null);
        TimeSpan responseDuration = TimeSpan.FromSeconds(configuration.InteractionResponseSeconds);
        for (int i = 0; i < _npcs.Length; i++)
        {
            _npcs[i] = new DemoNpc(area, area.Npcs[i], playerAssets, configuration.InteractionRange,
                responseDuration, _collisionGrid);
            _npcEntities[i] = _npcs[i].Character.Entity;
            _drawOrder[i + 1] = new DrawItem(_npcs[i].Character, null);
        }
        for (int i = 0; i < area.Props.Count; i++)
            _drawOrder[_npcs.Length + 1 + i] = new DrawItem(null, area.Props[i]);

        int placedIndex = _npcs.Length + 1 + area.Props.Count;
        foreach (PlacedObjectState placed in _areaState.GetAll())
        {
            PropAssets.PropDefinition def = _propAssets.Get(placed.DefinitionId);
            Vector2 pixelPos = new Vector2(placed.TileX * _configuration.TileSize, placed.TileY * _configuration.TileSize);
            _drawOrder[placedIndex++] = new DrawItem(null, new MapAssets.PropPlacement(placed.Id, pixelPos, def));
        }

        if (state is not null)
        {
            _player.RestoreState(state.Player);
            foreach (DemoNpc npc in _npcs)
                npc.RestoreState(Array.Find(state.Npcs, saved => saved.Entity.Id == npc.Character.Entity.Id)!);
            FollowPlayer();
            _skipRestoredUpdate = true;
        }
    }

    public DemoSaveData CaptureState(DemoAudioSettings audio, WorldState worldState, SimulationClockState worldTime)
    {
        var areas = new List<AreaSaveData>();
        foreach (AreaWorldState areaState in worldState.Areas.Values)
        {
            if (areaState.Count > 0 || areaState.LastProcessedWorldTicks > 0)
            {
                areas.Add(new AreaSaveData
                {
                    AreaId = areaState.AreaId,
                    PlacedObjects = areaState.GetAll().ToArray(),
                    LastProcessedWorldTicks = areaState.LastProcessedWorldTicks,
                });
            }
        }

        return new DemoSaveData
        {
            AreaId = _area.Id,
            Player = _player.Entity.CaptureState(),
            Npcs = Array.ConvertAll(_npcs, npc => npc.CaptureState()),
            Audio = audio,
            Areas = areas.ToArray(),
            WorldTime = worldTime,
            Farming = _farming.State.CaptureState(),
        };
    }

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
        _selectedTarget = null;
        _selectedTargetStatusText = null;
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
            _player.Move(_collisionGrid, direction * _configuration.PlayerSpeed * (float)elapsed.TotalSeconds);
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
        _farmTarget = null;
        if (!FreeCamera)
        {
            TileTarget? directionalTarget = _targetResolver.GetDirectionalTarget(_player.Entity, _player.FacingDirection);
            if (_input.IsPressed(DemoAction.PlaceObject) || _input.IsPressed(DemoAction.RemoveObject))
            {
                if (directionalTarget is TileTarget resolved)
                {
                    if (_input.IsPressed(DemoAction.PlaceObject)) TryPlaceObject(resolved.TilePosition);
                    else if (resolved.PlacedObject is not null) TryRemoveObject(resolved);
                }
            }

            bool farmAction = _input.IsPressed(DemoAction.UseFarmingTool)
                || _input.IsPressed(DemoAction.PlantSeed)
                || _input.IsPressed(DemoAction.HarvestCrop);
            if (directionalTarget is TileTarget farmCandidate
                && _farming.IsFarmland(_area.Id, farmCandidate.TilePosition.X, farmCandidate.TilePosition.Y))
            {
                _farmTarget = farmCandidate;
            }

            if (farmAction) ExecuteFarmingAction(directionalTarget);
        }
        if (_input.IsPressed(DemoAction.SelectTarget)
            && !_isMouseInputConsumed(_mouseInput.Position, _getWindowSize()))
        {
            TileTarget? cursorTarget = _targetResolver.GetCursorTarget(_mouseInput.Position, _getWindowSize(),
                Camera, _renderer.Layout, _player.Entity);
            _selectedTarget = cursorTarget is TileTarget candidate && candidate.HasInteractable ? candidate : null;
            _selectedTargetStatusText = _selectedTarget is TileTarget selected ? FormatTargetStatus(selected) : null;
        }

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
        RevalidateSelectedTarget();
    }

    private void ExecuteFarmingAction(TileTarget? directionalTarget)
    {
        if (directionalTarget is not TileTarget target
            || !_farming.IsFarmland(_area.Id, target.TilePosition.X, target.TilePosition.Y))
        {
            _farmingStatusText = _farming.Messages.NotFarmland;
            return;
        }

        if (target.Entity is not null || target.PlacedObject is not null)
        {
            _farmingStatusText = _farming.Messages.Blocked;
            return;
        }

        Point tile = target.TilePosition;
        FarmingActionResult result = _input.IsPressed(DemoAction.UseFarmingTool)
            ? _farming.UseTool(_area.Id, tile.X, tile.Y, _getSelectedItemId())
            : _input.IsPressed(DemoAction.PlantSeed)
                ? _farming.Plant(_area.Id, tile.X, tile.Y, _getSelectedItemId())
                : _farming.Harvest(_area.Id, tile.X, tile.Y);
        _farmingStatusText = result.SecondaryMessage is null
            ? result.Message
            : $"{result.Message} {result.SecondaryMessage}";
    }

    private static FarmSlot[] CreateFarmSlots(FarmlandCatalog farmland, string areaId, int tileSize)
    {
        var slots = new List<FarmSlot>();
        foreach (FarmRegionDefinition region in farmland.Regions)
        {
            if (!string.Equals(region.AreaId, areaId, StringComparison.Ordinal)) continue;
            for (int y = region.TileY; y < region.TileY + region.Height; y++)
            {
                for (int x = region.TileX; x < region.TileX + region.Width; x++)
                {
                    var tile = new Point(x, y);
                    var position = new Vector2(x * tileSize, y * tileSize);
                    string id = string.Create(CultureInfo.InvariantCulture, $"farm:{x},{y}");
                    slots.Add(new FarmSlot(tile, position, id, (y + 1) * tileSize));
                }
            }
        }

        return slots.ToArray();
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
        DrawFarmSoil();
        DrawFarmSelection();
        _renderer.DrawSprite(_markerTexture!, new Vector2(tileSize * 5 + 4, tileSize * 12 + 4), Color.White);
        _renderer.DrawSprite(_markerTexture!, new Vector2(tileSize * 15 + 4, tileSize * 13 + 4), Color.White);
        _renderer.DrawSprite(_markerTexture!, new Vector2(tileSize * 25 + 4, tileSize * 12 + 4), Color.White);
        for (int i = 0; i < _drawCount; i++) _drawOrder[i].RefreshKey(i);
        Array.Sort(_drawOrder, 0, _drawCount);
        PrepareFarmDrawOrder();
        int propIndex = 0;
        int farmIndex = 0;
        while (propIndex < _drawCount || farmIndex < _farmDrawCount)
        {
            bool drawProp = farmIndex >= _farmDrawCount
                || (propIndex < _drawCount
                    && _drawOrder[propIndex].CompareTo(_farmDrawOrder[farmIndex]) <= 0);
            if (drawProp) _drawOrder[propIndex++].Draw(_renderer, _propAssets.Texture, _farmingTexture);
            else _farmDrawOrder[farmIndex++].Draw(_renderer, _propAssets.Texture, _farmingTexture);
        }
        _renderer.EndPass();
        _renderer.BeginWorld(Camera, RenderLayer.Foreground);
        _area.Renderer.DrawLayer(_renderer, Camera, viewport, RenderLayer.Foreground);
        _renderer.DrawRectangle(new Rectangle(tileSize * 5 + 8, tileSize * 11, 1, tileSize * 3), Color.Yellow);
        _renderer.EndPass();
    }

    private void DrawFarmSoil()
    {
        for (int i = 0; i < _farmSlots.Length; i++)
        {
            FarmSlot slot = _farmSlots[i];
            FarmTileState tile = _farming.State.GetTile(_area.Id, slot.Tile.X, slot.Tile.Y);
            if (!tile.IsTilled) continue;
            FarmAtlasCell cell = FarmingAtlas.GetCell(FarmingVisuals.SoilFrame(tile));
            _renderer.DrawSprite(_farmingTexture, slot.Position, Color.White,
                new Rectangle(cell.X, cell.Y, cell.Width, cell.Height));
        }
    }

    private void DrawFarmSelection()
    {
        if (_farmTarget is not TileTarget target) return;
        FarmAtlasCell cell = FarmingAtlas.GetCell(FarmingAtlas.SelectionFrame);
        var position = new Vector2(target.TilePosition.X * _configuration.TileSize,
            target.TilePosition.Y * _configuration.TileSize);
        _renderer.DrawSprite(_farmingTexture, position, Color.White,
            new Rectangle(cell.X, cell.Y, cell.Width, cell.Height));
    }

    private void PrepareFarmDrawOrder()
    {
        _farmDrawCount = 0;
        for (int i = 0; i < _farmSlots.Length; i++)
        {
            FarmSlot slot = _farmSlots[i];
            FarmTileState tile = _farming.State.GetTile(_area.Id, slot.Tile.X, slot.Tile.Y);
            if (tile.Crop is null) continue;
            int frame = FarmingVisuals.CropFrame(tile.Crop, _farming.Crops);
            _farmDrawOrder[_farmDrawCount++] = new DrawItem(slot, frame);
        }

        for (int i = 0; i < _farmDrawCount; i++) _farmDrawOrder[i].RefreshKey(i);
        Array.Sort(_farmDrawOrder, 0, _farmDrawCount);
    }

    private bool TryPlaceObject(Point targetTile)
    {
        int tileSize = _configuration.TileSize;
        const string definitionId = "tree";
        PropAssets.PropDefinition def = _propAssets.Get(definitionId);
        int tilesX = (int)(def.FootprintSize.X / tileSize);
        int tilesY = (int)(def.FootprintSize.Y / tileSize);
        Point footprintTiles = new Point(tilesX, tilesY);

        // 0. Farmland é reservado para solo e cultivos; props dinâmicos não podem ocupá-lo.
        if (_farming.OverlapsFarmland(_area.Id, targetTile.X, targetTile.Y, tilesX, tilesY)) return false;

        // 1. Validar limites e colisão estática/dinâmica
        if (!_collisionGrid.CanPlace(targetTile, footprintTiles)) return false;

        // 2. Validar contra a AABB do jogador (evita prender o jogador no objeto)
        var targetPixelRect = new Rectangle(targetTile.X * tileSize, targetTile.Y * tileSize,
            (int)def.FootprintSize.X, (int)def.FootprintSize.Y);
        var playerPixelRect = new Rectangle((int)_player.Entity.Position.X, (int)_player.Entity.Position.Y,
            (int)_player.Entity.Size.X, (int)_player.Entity.Size.Y);
        if (targetPixelRect.Intersects(playerPixelRect)) return false;

        // 3. Validar contra NPCs (posição atual e corredor de patrulha)
        for (int i = 0; i < _npcs.Length; i++)
        {
            DemoNpc npc = _npcs[i];
            if (NpcPlacementProtection.IntersectsProtectedArea(_area.Npcs[i], npc.Character.Entity.Position,
                npc.Character.Entity.Size, targetPixelRect))
                return false;
        }

        // 4. Validar contra transições de área (portais)
        for (int i = 0; i < _area.Transitions.Count; i++)
        {
            MapAssets.Transition transition = _area.Transitions[i];
            if (transition.Region.Intersects(new Vector2(targetPixelRect.X, targetPixelRect.Y),
                new Vector2(targetPixelRect.Width, targetPixelRect.Height)))
                return false;
        }

        // 5. Validar contra pontos de spawn protegidos
        foreach (Vector2 spawnPos in _area.Spawns.Values)
        {
            var spawnRect = new Rectangle((int)spawnPos.X, (int)spawnPos.Y, tileSize, tileSize);
            if (targetPixelRect.Intersects(spawnRect)) return false;
        }

        // 6. Persistir no estado autoritativo
        if (!_areaState.TryAdd(definitionId, targetTile, out PlacedObjectState? created)) return false;

        // 7. Atualizar colisão imediata
        _collisionGrid.AddObstacle(targetTile, footprintTiles);
        InvalidateNpcNavigation();

        // 8. Atualizar lista de renderização com capacidade controlada
        if (_drawCount == _drawOrder.Length)
        {
            Array.Resize(ref _drawOrder, Math.Max(_drawOrder.Length * 2, 4));
        }
        var pixelPos = new Vector2(targetTile.X * tileSize, targetTile.Y * tileSize);
        var placement = new MapAssets.PropPlacement(created!.Id, pixelPos, def);
        _drawOrder[_drawCount++] = new DrawItem(null, placement);

        return true;
    }

    private bool TryRemoveObject(TileTarget target)
    {
        int tileSize = _configuration.TileSize;
        if (target.PlacedObject is not PlacedObjectState expected
            || !_areaState.TryGetAt(target.TilePosition, out PlacedObjectState? current)
            || current is null || !string.Equals(current.Id, expected.Id, StringComparison.Ordinal))
        {
            return false;
        }

        if (!_areaState.TryRemoveAt(target.TilePosition, out PlacedObjectState? removed)) return false;

        PropAssets.PropDefinition def = _propAssets.Get(removed!.DefinitionId);
        int tilesX = (int)(def.FootprintSize.X / tileSize);
        int tilesY = (int)(def.FootprintSize.Y / tileSize);
        Point footprintTiles = new Point(tilesX, tilesY);

        _collisionGrid.RemoveObstacle(target.TilePosition, footprintTiles);
        InvalidateNpcNavigation();

        for (int i = 0; i < _drawCount; i++)
        {
            if (_drawOrder[i].Prop is { } prop && string.Equals(prop.Id, removed.Id, StringComparison.Ordinal))
            {
                int remaining = _drawCount - i - 1;
                if (remaining > 0)
                {
                    Array.Copy(_drawOrder, i + 1, _drawOrder, i, remaining);
                }
                _drawOrder[--_drawCount] = default;
                break;
            }
        }

        return true;
    }

    private void InvalidateNpcNavigation()
    {
        for (int i = 0; i < _npcs.Length; i++) _npcs[i].InvalidateNavigation();
    }

    private void RevalidateSelectedTarget()
    {
        if (_selectedTarget is not TileTarget selected) return;

        TileTarget? current = _targetResolver.GetWorldTarget(selected.WorldCenter, _player.Entity);
        if (current is not TileTarget resolved
            || !ReferenceEquals(selected.Entity, resolved.Entity)
            || selected.PlacedObject?.Id != resolved.PlacedObject?.Id)
        {
            _selectedTarget = null;
            _selectedTargetStatusText = null;
            return;
        }

        _selectedTarget = resolved;
    }

    private string FormatTargetStatus(TileTarget target)
    {
        string entityId = target.Entity?.Id ?? _configuration.Text.NoTargetLabel;
        string objectId = target.PlacedObject is PlacedObjectState placed
            ? string.Format(CultureInfo.InvariantCulture, _configuration.Text.PlacedObjectIdentityFormat,
                placed.DefinitionId, placed.Id)
            : _configuration.Text.NoTargetLabel;
        return string.Format(CultureInfo.InvariantCulture, _configuration.Text.TargetInspectionFormat,
            target.TilePosition.X, target.TilePosition.Y, entityId, objectId);
    }

    private readonly struct FarmSlot
    {
        public Point Tile { get; }
        public Vector2 Position { get; }
        public string Id { get; }
        public int FeetY { get; }

        public FarmSlot(Point tile, Vector2 position, string id, int feetY)
        {
            Tile = tile;
            Position = position;
            Id = id;
            FeetY = feetY;
        }
    }

    private struct DrawItem : IComparable<DrawItem>
    {
        public DepthSortKey Key;
        public readonly DemoCharacter? Character;
        public readonly MapAssets.PropPlacement? Prop;
        public readonly FarmSlot Farm;
        public readonly int FarmFrame;
        public readonly bool IsFarm;

        public DrawItem(DemoCharacter? character, MapAssets.PropPlacement? prop)
        {
            Key = default;
            Character = character;
            Prop = prop;
            Farm = default;
            FarmFrame = -1;
            IsFarm = false;
        }

        public DrawItem(FarmSlot farm, int frame)
        {
            Key = default;
            Character = null;
            Prop = null;
            Farm = farm;
            FarmFrame = frame;
            IsFarm = true;
        }

        public void RefreshKey(int sequence)
        {
            if (IsFarm)
            {
                Key = new DepthSortKey(Farm.FeetY, Farm.Id, sequence: sequence);
                return;
            }

            if (Character is not null)
            {
                Key = new DepthSortKey(Character.Entity.Position.Y + Character.Entity.Size.Y, Character.Entity.Id,
                    sequence: sequence);
                return;
            }

            MapAssets.PropPlacement prop = Prop!;
            Key = new DepthSortKey(prop.Position.Y + prop.Definition.FootprintSize.Y, prop.Id, sequence: sequence);
        }

        public readonly int CompareTo(DrawItem other) => DepthSort.Compare(Key, other.Key);

        public readonly void Draw(SpriteRenderer renderer, Texture2D propTexture, Texture2D farmTexture)
        {
            if (IsFarm)
            {
                FarmAtlasCell cell = FarmingAtlas.GetCell(FarmFrame);
                renderer.DrawSprite(farmTexture, Farm.Position, Color.White,
                    new Rectangle(cell.X, cell.Y, cell.Width, cell.Height));
                return;
            }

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
