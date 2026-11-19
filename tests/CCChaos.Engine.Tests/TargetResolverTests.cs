using CCChaos.Engine.Collision;
using CCChaos.Engine.Entities;
using CCChaos.Engine.Rendering;
using CCChaos.Engine.Targeting;
using CCChaos.Engine.World;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class TargetResolverTests
{
    private const int TileSize = 16;
    private readonly TestCollisionSource _collision = new(5, 5, new Point(TileSize));
    private readonly AreaWorldState _areaState = new("test");
    private readonly EntityCollection _entities = new();
    private readonly TargetResolver _resolver;

    public TargetResolverTests()
    {
        _resolver = new TargetResolver(_collision, _areaState, _entities.Items, TileSize, 48f);
    }

    [Theory]
    [InlineData(0, -1, 2, 1)]
    [InlineData(0, 1, 2, 3)]
    [InlineData(-1, 0, 1, 2)]
    [InlineData(1, 0, 3, 2)]
    public void DirectionalTarget_UsesAdjacentCardinalTile(int dx, int dy, int expectedX, int expectedY)
    {
        Entity actor = AddActor(new Point(2, 2));

        TileTarget? target = _resolver.GetDirectionalTarget(actor, new Point(dx, dy));

        Assert.NotNull(target);
        Assert.Equal(new Point(expectedX, expectedY), target.Value.TilePosition);
    }

    [Fact]
    public void DirectionalTarget_SupportsPositiveCardinalTileRange()
    {
        Entity actor = AddActor(new Point(2, 2));

        TileTarget? target = _resolver.GetDirectionalTarget(actor, new Point(1, 0), range: 2);

        Assert.NotNull(target);
        Assert.Equal(new Point(4, 2), target.Value.TilePosition);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(-1, -1)]
    [InlineData(2, 0)]
    public void DirectionalTarget_RejectsNeutralDiagonalAndNonUnitDirections(int dx, int dy)
    {
        Entity actor = AddActor(new Point(2, 2));

        Assert.Null(_resolver.GetDirectionalTarget(actor, new Point(dx, dy)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void DirectionalTarget_RejectsNonPositiveRange(int range)
    {
        Entity actor = AddActor(new Point(2, 2));

        Assert.Null(_resolver.GetDirectionalTarget(actor, new Point(1, 0), range));
    }

    [Fact]
    public void DirectionalTarget_RejectsOutOfBoundsAndInactiveActor()
    {
        Entity actor = AddActor(new Point(0, 0));
        Entity inactiveActor = new("inactive", new Vector2(32, 32), new Vector2(16));

        Assert.Null(_resolver.GetDirectionalTarget(actor, new Point(-1, 0)));
        Assert.Null(_resolver.GetDirectionalTarget(inactiveActor, new Point(1, 0)));
    }

    [Fact]
    public void WorldToTile_UsesFloorAndHalfOpenMapBounds()
    {
        Assert.True(_resolver.TryWorldToTile(Vector2.Zero, out Point first));
        Assert.Equal(Point.Zero, first);
        Assert.True(_resolver.TryWorldToTile(new Vector2(15.999f, 15.999f), out Point beforeEdge));
        Assert.Equal(Point.Zero, beforeEdge);
        Assert.True(_resolver.TryWorldToTile(new Vector2(16, 16), out Point onEdge));
        Assert.Equal(new Point(1, 1), onEdge);
        Assert.True(_resolver.TryWorldToTile(new Vector2(79.999f, 79.999f), out Point last));
        Assert.Equal(new Point(4, 4), last);

        Assert.False(_resolver.TryWorldToTile(new Vector2(-0.001f, 0), out _));
        Assert.False(_resolver.TryWorldToTile(new Vector2(0, -0.001f), out _));
        Assert.False(_resolver.TryWorldToTile(new Vector2(80, 0), out _));
        Assert.False(_resolver.TryWorldToTile(new Vector2(0, 80), out _));
        Assert.False(_resolver.TryWorldToTile(new Vector2(float.NaN, 0), out _));
    }

    [Fact]
    public void WorldTarget_ResolvesPlacedObjectAtItsRegisteredTile()
    {
        Assert.True(_areaState.TryAdd("tree", new Point(3, 2), out PlacedObjectState? placed));

        TileTarget? target = _resolver.GetWorldTarget(new Vector2(56, 40));

        Assert.NotNull(target);
        Assert.Same(placed, target.Value.PlacedObject);
        Assert.Equal(new Vector2(56, 40), target.Value.WorldCenter);
    }

    [Fact]
    public void TargetResolution_ReturnsEmptyTileWithoutChangingWorldState()
    {
        Assert.True(_areaState.TryAdd("tree", new Point(3, 2), out PlacedObjectState? placed));
        int countBefore = _areaState.Count;

        TileTarget? empty = _resolver.GetWorldTarget(new Vector2(8, 8));
        TileTarget? occupied = _resolver.GetWorldTarget(new Vector2(56, 40));

        Assert.NotNull(empty);
        Assert.False(empty.Value.HasInteractable);
        Assert.NotNull(occupied);
        Assert.Same(placed, occupied.Value.PlacedObject);
        Assert.Equal(countBefore, _areaState.Count);
        Assert.True(_areaState.TryGetAt(new Point(3, 2), out PlacedObjectState? current));
        Assert.Same(placed, current);
    }

    [Fact]
    public void DirectionalTarget_ResolvesActiveEntityAtAdjacentTile()
    {
        Entity actor = AddActor(new Point(2, 2));
        var npc = new Entity("npc", new Vector2(3 * TileSize, 2 * TileSize), new Vector2(16));
        _entities.Add(npc);

        TileTarget? target = _resolver.GetDirectionalTarget(actor, new Point(1, 0));

        Assert.NotNull(target);
        Assert.Same(npc, target.Value.Entity);
    }

    [Fact]
    public void TargetResolution_ChoosesOverlappingEntitiesByOrdinalId()
    {
        Entity actor = AddActor(new Point(2, 2));
        var laterId = new Entity("z-npc", new Vector2(48, 32), new Vector2(16));
        var earlierId = new Entity("a-npc", new Vector2(48, 32), new Vector2(16));
        _entities.Add(laterId);
        _entities.Add(earlierId);

        TileTarget? target = _resolver.GetDirectionalTarget(actor, new Point(1, 0));

        Assert.NotNull(target);
        Assert.Same(earlierId, target.Value.Entity);
    }

    [Fact]
    public void TargetResolution_ExposesEntityAndPlacedObjectAsSeparateCandidates()
    {
        Entity actor = AddActor(new Point(2, 2));
        var npc = new Entity("npc", new Vector2(48, 32), new Vector2(16));
        _entities.Add(npc);
        Assert.True(_areaState.TryAdd("tree", new Point(3, 2), out PlacedObjectState? placed));

        TileTarget? target = _resolver.GetDirectionalTarget(actor, new Point(1, 0));

        Assert.NotNull(target);
        Assert.Same(npc, target.Value.Entity);
        Assert.Same(placed, target.Value.PlacedObject);
    }

    [Fact]
    public void DirectionalAndCursorTarget_ResolveSamePlacedObjectIdentity()
    {
        Entity actor = AddActor(new Point(2, 2));
        Assert.True(_areaState.TryAdd("tree", new Point(3, 2), out PlacedObjectState? placed));
        var camera = new Camera2D();
        PresentationLayout layout = PresentationLayout.Calculate(new Point(480, 270),
            new DisplayMetrics(960, 540), ScalingMode.Integer);

        TileTarget? directional = _resolver.GetDirectionalTarget(actor, new Point(1, 0));
        TileTarget? cursor = _resolver.GetCursorTarget(new Vector2(112, 80), new Point(960, 540),
            camera, layout, actor);

        Assert.NotNull(directional);
        Assert.NotNull(cursor);
        Assert.Same(placed, directional.Value.PlacedObject);
        Assert.Equal(directional.Value.PlacedObject?.Id, cursor.Value.PlacedObject?.Id);
    }

    [Fact]
    public void CursorTarget_MapsWindowCoordinatesThroughScaleAndCameraSnap()
    {
        var camera = new Camera2D { Position = new Vector2(12.6f, -5.4f) };
        PresentationLayout layout = PresentationLayout.Calculate(new Point(480, 270),
            new DisplayMetrics(803, 487), ScalingMode.Fit);
        Vector2 internalPosition = camera.WorldToInternal(new Vector2(40, 40));
        Vector2 cursor = layout.InternalToScreen(internalPosition);

        TileTarget? target = _resolver.GetCursorTarget(cursor, new Point(803, 487), camera, layout);

        Assert.NotNull(target);
        Assert.Equal(new Point(2, 2), target.Value.TilePosition);
    }

    [Theory]
    [InlineData(ScalingMode.Integer, 0.75f)]
    [InlineData(ScalingMode.Integer, 1.25f)]
    [InlineData(ScalingMode.Fit, 0.75f)]
    [InlineData(ScalingMode.Fit, 1.25f)]
    [InlineData(ScalingMode.Fit, 2f)]
    public void CursorTarget_PreservesTheVisibleTileAtAnyZoom(ScalingMode mode, float zoom)
    {
        var camera = new Camera2D { Position = new Vector2(16, 16), Zoom = zoom };
        PresentationLayout layout = PresentationLayout.Calculate(new Point(480, 270),
            new DisplayMetrics(803, 487), mode);
        var worldPosition = new Vector2(56, 40);
        Vector2 cursor = layout.InternalToScreen(camera.WorldToInternal(worldPosition));

        TileTarget? target = _resolver.GetCursorTarget(cursor, new Point(803, 487), camera, layout);

        Assert.NotNull(target);
        Assert.Equal(new Point(3, 2), target.Value.TilePosition);
    }

    [Theory]
    [InlineData(0.75f)]
    [InlineData(2f)]
    public void CursorTarget_RejectsLetterboxAndRangeWithZoom(float zoom)
    {
        var camera = new Camera2D { Position = new Vector2(16, 16), Zoom = zoom };
        PresentationLayout layout = PresentationLayout.Calculate(new Point(480, 270),
            new DisplayMetrics(803, 487), ScalingMode.Integer);
        Vector2 cursor = layout.InternalToScreen(camera.WorldToInternal(new Vector2(72, 40)));

        Assert.Null(_resolver.GetCursorTarget(new Vector2(100, 200), new Point(803, 487), camera, layout));
        Assert.Null(_resolver.GetCursorTarget(cursor, new Point(803, 487), camera, layout,
            new Vector2(40, 40), 16));
        TileTarget? inRange = _resolver.GetCursorTarget(cursor, new Point(803, 487), camera, layout,
            new Vector2(40, 40), 32);
        Assert.NotNull(inRange);
        Assert.Equal(new Point(4, 2), inRange.Value.TilePosition);
    }

    [Fact]
    public void BackbufferMouseTarget_UsesPresentationLayoutAndCamera()
    {
        var camera = new Camera2D { Position = new Vector2(12, 8) };
        PresentationLayout layout = PresentationLayout.Calculate(new Point(480, 270),
            new DisplayMetrics(960, 540), ScalingMode.Integer);

        TileTarget? target = _resolver.GetMouseTarget(new Vector2(56, 64), camera, layout);

        Assert.NotNull(target);
        Assert.Equal(new Point(2, 2), target.Value.TilePosition);
    }

    [Fact]
    public void CursorTarget_AccountsForWindowToBackbufferSizeDifference()
    {
        var camera = new Camera2D();
        PresentationLayout layout = PresentationLayout.Calculate(new Point(480, 270),
            new DisplayMetrics(960, 540), ScalingMode.Integer);

        TileTarget? target = _resolver.GetCursorTarget(new Vector2(40, 40), new Point(480, 270),
            camera, layout);

        Assert.NotNull(target);
        Assert.Equal(new Point(2, 2), target.Value.TilePosition);
    }

    [Fact]
    public void CursorTarget_RejectsLetterboxAndWindowOutsideCoordinates()
    {
        var camera = new Camera2D();
        PresentationLayout layout = PresentationLayout.Calculate(new Point(480, 270),
            new DisplayMetrics(803, 487), ScalingMode.Integer);

        Assert.Null(_resolver.GetCursorTarget(new Vector2(100, 200), new Point(803, 487), camera, layout));
        Assert.Null(_resolver.GetCursorTarget(new Vector2(-1, 200), new Point(803, 487), camera, layout));
        Assert.Null(_resolver.GetCursorTarget(new Vector2(803, 200), new Point(803, 487), camera, layout));
    }

    [Fact]
    public void CursorTarget_RejectsWorldPositionOutsideMap()
    {
        var camera = new Camera2D();
        PresentationLayout layout = PresentationLayout.Calculate(new Point(480, 270),
            new DisplayMetrics(960, 540), ScalingMode.Integer);

        Assert.Null(_resolver.GetCursorTarget(new Vector2(400, 400), new Point(960, 540), camera, layout));
    }

    [Fact]
    public void CursorTarget_UsesEuclideanDistanceToTileCenter()
    {
        var camera = new Camera2D();
        PresentationLayout layout = PresentationLayout.Calculate(new Point(480, 270),
            new DisplayMetrics(960, 540), ScalingMode.Integer);
        Entity actor = AddActor(new Point(2, 2));

        TileTarget? inRange = _resolver.GetCursorTarget(new Vector2(80, 80), new Point(960, 540),
            camera, layout, actor);
        TileTarget? outOfRange = _resolver.GetCursorTarget(new Vector2(128, 80), new Point(960, 540),
            camera, layout, new Vector2(40, 40), 24);

        Assert.NotNull(inRange);
        Assert.Equal(new Point(2, 2), inRange.Value.TilePosition);
        Assert.Null(inRange.Value.Entity);
        Assert.Null(outOfRange);
    }

    [Fact]
    public void CursorTarget_IncludesExactRangeBoundary()
    {
        var camera = new Camera2D();
        PresentationLayout layout = PresentationLayout.Calculate(new Point(480, 270),
            new DisplayMetrics(960, 540), ScalingMode.Integer);

        TileTarget? target = _resolver.GetCursorTarget(new Vector2(96, 80), new Point(960, 540),
            camera, layout, new Vector2(40, 40), 16);

        Assert.NotNull(target);
        Assert.Equal(new Point(3, 2), target.Value.TilePosition);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void CursorTarget_RejectsInvalidRange(float range)
    {
        var camera = new Camera2D();
        PresentationLayout layout = PresentationLayout.Calculate(new Point(480, 270),
            new DisplayMetrics(960, 540), ScalingMode.Integer);

        Assert.Throws<ArgumentOutOfRangeException>(() => _resolver.GetCursorTarget(new Vector2(80, 80),
            new Point(960, 540), camera, layout, Vector2.Zero, range));
    }

    [Fact]
    public void Constructor_RejectsTileSizeThatDoesNotMatchCollisionSource()
    {
        Assert.Throws<ArgumentException>(() => new TargetResolver(_collision, _areaState, _entities.Items, 8, 48));
    }

    [Fact]
    public void TileTarget_ReportsWhetherItHasAnEligibleCandidate()
    {
        var empty = new TileTarget(new Point(1, 1), Vector2.Zero, TileSize);
        var placed = new PlacedObjectState { Id = "test", DefinitionId = "tree", TileX = 1, TileY = 1 };
        var objectTarget = new TileTarget(new Point(1, 1), Vector2.Zero, placed);

        Assert.False(empty.HasInteractable);
        Assert.True(objectTarget.HasInteractable);
    }

    private Entity AddActor(Point tile)
    {
        var actor = new Entity("player", new Vector2(tile.X * TileSize, tile.Y * TileSize), new Vector2(16));
        _entities.Add(actor);
        return actor;
    }

    private sealed class TestCollisionSource : ICollisionSource
    {
        private readonly int _width;
        private readonly int _height;

        public Point TileSize { get; }
        public Point PixelSize { get; }

        public TestCollisionSource(int width, int height, Point tileSize)
        {
            _width = width;
            _height = height;
            TileSize = tileSize;
            PixelSize = new Point(width * tileSize.X, height * tileSize.Y);
        }

        public bool IsSolid(int column, int row) =>
            (uint)column >= (uint)_width || (uint)row >= (uint)_height;
    }
}
