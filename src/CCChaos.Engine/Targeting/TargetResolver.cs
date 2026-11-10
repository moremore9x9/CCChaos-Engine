using CCChaos.Engine.Collision;
using CCChaos.Engine.Entities;
using CCChaos.Engine.Rendering;
using CCChaos.Engine.World;
using Microsoft.Xna.Framework;

namespace CCChaos.Engine.Targeting;

/// <summary>
/// Resolve tiles e candidatos espaciais sem alterar o estado do mundo.
/// A faixa direcional é medida em tiles cardinais; a faixa do cursor é medida
/// em pixels, do centro lógico do ator ao centro do tile.
/// </summary>
public sealed class TargetResolver
{
    private readonly ICollisionSource _collisionSource;
    private readonly AreaWorldState _areaState;
    private readonly IReadOnlyList<Entity> _entities;
    private readonly int _tileSize;
    private readonly float _interactionRange;
    private readonly int _width;
    private readonly int _height;

    /// <summary>
    /// Cria um resolvedor vinculado à geometria e aos candidatos da área ativa.
    /// </summary>
    /// <param name="collisionSource">Fonte de colisão usada apenas para limites e dimensões do mapa.</param>
    /// <param name="areaState">Estado persistente da área ativa.</param>
    /// <param name="entities">Entidades ativas da cena.</param>
    /// <param name="tileSize">Tamanho dos tiles quadrados, em pixels.</param>
    /// <param name="interactionRange">Faixa padrão do targeting pelo cursor, em pixels.</param>
    public TargetResolver(ICollisionSource collisionSource, AreaWorldState areaState,
        IReadOnlyList<Entity> entities, int tileSize, float interactionRange)
    {
        ArgumentNullException.ThrowIfNull(collisionSource);
        ArgumentNullException.ThrowIfNull(areaState);
        ArgumentNullException.ThrowIfNull(entities);
        if (tileSize <= 0) throw new ArgumentOutOfRangeException(nameof(tileSize));
        if (collisionSource.TileSize.X != tileSize || collisionSource.TileSize.Y != tileSize)
            throw new ArgumentException("O tamanho do tile deve corresponder à fonte de colisão.", nameof(tileSize));
        if (!float.IsFinite(interactionRange) || interactionRange < 0)
            throw new ArgumentOutOfRangeException(nameof(interactionRange));
        if (collisionSource.PixelSize.X <= 0 || collisionSource.PixelSize.Y <= 0
            || collisionSource.PixelSize.X % tileSize != 0 || collisionSource.PixelSize.Y % tileSize != 0)
        {
            throw new ArgumentException("As dimensões do mapa devem ser positivas e divisíveis pelo tamanho do tile.",
                nameof(collisionSource));
        }

        _collisionSource = collisionSource;
        _areaState = areaState;
        _entities = entities;
        _tileSize = tileSize;
        _interactionRange = interactionRange;
        _width = collisionSource.PixelSize.X / tileSize;
        _height = collisionSource.PixelSize.Y / tileSize;
    }

    /// <summary>
    /// Resolve o tile indicado pelo centro lógico do ator e por uma direção cardinal.
    /// Direções neutras, diagonais, range não positivo, ator inativo e tiles fora do mapa falham.
    /// </summary>
    public TileTarget? GetDirectionalTarget(Entity actor, Point facingDirection, int range = 1)
    {
        ArgumentNullException.ThrowIfNull(actor);
        if (!actor.IsActive || range <= 0 || !IsCardinal(facingDirection)) return null;

        Vector2 actorCenter = actor.Position + actor.Size * 0.5f;
        if (!TryWorldToTile(actorCenter, out Point actorTile)) return null;

        long targetX = actorTile.X + (long)facingDirection.X * range;
        long targetY = actorTile.Y + (long)facingDirection.Y * range;
        if (!IsValidTile(targetX, targetY)) return null;

        return ResolveTileTarget((int)targetX, (int)targetY, actor);
    }

    /// <summary>
    /// Converte um ponto de mundo em tile e resolve os candidatos daquele tile.
    /// As bordas superior/esquerda são inclusivas; inferior/direita são exclusivas.
    /// </summary>
    public TileTarget? GetWorldTarget(Vector2 worldPosition)
    {
        if (!TryWorldToTile(worldPosition, out Point tilePosition)) return null;
        return ResolveTileTarget(tilePosition.X, tilePosition.Y, null);
    }

    /// <summary>Resolve o tile e seus candidatos, excluindo o ator da busca por entidades.</summary>
    public TileTarget? GetWorldTarget(Vector2 worldPosition, Entity excludeActor)
    {
        ArgumentNullException.ThrowIfNull(excludeActor);
        if (!excludeActor.IsActive || !TryWorldToTile(worldPosition, out Point tilePosition)) return null;
        return ResolveTileTarget(tilePosition.X, tilePosition.Y, excludeActor);
    }

    /// <summary>Converte um ponto de mundo em coordenadas de tile dentro do mapa.</summary>
    public bool TryWorldToTile(Vector2 worldPosition, out Point tilePosition)
    {
        tilePosition = default;
        Point pixelSize = _collisionSource.PixelSize;
        if (!float.IsFinite(worldPosition.X) || !float.IsFinite(worldPosition.Y)
            || worldPosition.X < 0 || worldPosition.Y < 0
            || worldPosition.X >= pixelSize.X || worldPosition.Y >= pixelSize.Y)
        {
            return false;
        }

        int column = (int)Math.Floor((double)worldPosition.X / _tileSize);
        int row = (int)Math.Floor((double)worldPosition.Y / _tileSize);
        if (!IsValidTile(column, row)) return false;

        tilePosition = new Point(column, row);
        return true;
    }

    /// <summary>
    /// Converte coordenadas da área cliente da janela para mundo usando o layout apresentado
    /// e a mesma posição arredondada da câmera utilizada pelo renderer.
    /// </summary>
    public bool TryCursorToWorld(Vector2 windowPosition, Point windowSize, Camera2D camera,
        PresentationLayout layout, out Vector2 worldPosition)
    {
        ArgumentNullException.ThrowIfNull(camera);
        worldPosition = default;
        if (!layout.TryWindowToInternal(windowPosition, windowSize, out Vector2 internalPosition)) return false;

        worldPosition = camera.InternalToWorld(internalPosition);
        if (float.IsFinite(worldPosition.X) && float.IsFinite(worldPosition.Y)) return true;

        worldPosition = default;
        return false;
    }

    /// <summary>
    /// Resolve uma posição de tela expressa em pixels do backbuffer.
    /// Para posições de cursor da janela, use <see cref="GetCursorTarget(Vector2, Point, Camera2D, PresentationLayout)"/>.
    /// </summary>
    public TileTarget? GetMouseTarget(Vector2 screenPosition, Camera2D camera, PresentationLayout layout)
    {
        ArgumentNullException.ThrowIfNull(camera);
        if (!layout.TryScreenToInternal(screenPosition, out Vector2 internalPosition)) return null;

        Vector2 worldPosition = camera.InternalToWorld(internalPosition);
        return GetWorldTarget(worldPosition);
    }

    /// <summary>Resolve o tile sob o cursor, sem aplicar faixa de interação.</summary>
    public TileTarget? GetCursorTarget(Vector2 windowPosition, Point windowSize, Camera2D camera,
        PresentationLayout layout)
    {
        if (!TryCursorToWorld(windowPosition, windowSize, camera, layout, out Vector2 worldPosition)) return null;
        return GetWorldTarget(worldPosition);
    }

    /// <summary>Resolve o tile sob o cursor usando a faixa padrão configurada para o ator.</summary>
    public TileTarget? GetCursorTarget(Vector2 windowPosition, Point windowSize, Camera2D camera,
        PresentationLayout layout, Entity actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        if (!actor.IsActive) return null;
        Vector2 actorCenter = actor.Position + actor.Size * 0.5f;
        ValidateRange(actorCenter, _interactionRange);
        if (!TryCursorToWorld(windowPosition, windowSize, camera, layout, out Vector2 worldPosition)
            || !TryWorldToTile(worldPosition, out Point tilePosition))
        {
            return null;
        }

        Vector2 targetCenter = GetTileCenter(tilePosition);
        if (!IsWithinRange(actorCenter, targetCenter, _interactionRange)) return null;
        return ResolveTileTarget(tilePosition.X, tilePosition.Y, actor);
    }

    /// <summary>
    /// Resolve o tile sob o cursor se o centro do tile estiver dentro da faixa euclidiana informada,
    /// medida a partir do centro lógico do ator.
    /// </summary>
    public TileTarget? GetCursorTarget(Vector2 windowPosition, Point windowSize, Camera2D camera,
        PresentationLayout layout, Vector2 actorCenter, float maxRange)
    {
        ValidateRange(actorCenter, maxRange);
        if (!TryCursorToWorld(windowPosition, windowSize, camera, layout, out Vector2 worldPosition)
            || !TryWorldToTile(worldPosition, out Point tilePosition))
        {
            return null;
        }

        Vector2 targetCenter = GetTileCenter(tilePosition);
        if (!IsWithinRange(actorCenter, targetCenter, maxRange)) return null;
        return ResolveTileTarget(tilePosition.X, tilePosition.Y, null);
    }

    /// <summary>
    /// Resolve o tile sob uma posição do backbuffer com validação de faixa euclidiana.
    /// </summary>
    public TileTarget? GetMouseTarget(Vector2 screenPosition, Camera2D camera, PresentationLayout layout,
        Vector2 actorCenter, float maxRange)
    {
        ValidateRange(actorCenter, maxRange);
        ArgumentNullException.ThrowIfNull(camera);
        if (!layout.TryScreenToInternal(screenPosition, out Vector2 internalPosition)) return null;

        Vector2 worldPosition = camera.InternalToWorld(internalPosition);
        if (!TryWorldToTile(worldPosition, out Point tilePosition)) return null;

        Vector2 targetCenter = GetTileCenter(tilePosition);
        if (!IsWithinRange(actorCenter, targetCenter, maxRange)) return null;
        return ResolveTileTarget(tilePosition.X, tilePosition.Y, null);
    }

    private TileTarget ResolveTileTarget(int tileX, int tileY, Entity? excludeActor)
    {
        var tilePosition = new Point(tileX, tileY);
        Entity? entity = FindEntityAt(tileX, tileY, excludeActor);
        PlacedObjectState? placedObject = _areaState.TryGetAt(tilePosition, out PlacedObjectState? found)
            ? found
            : null;

        return new TileTarget(tilePosition, GetTileCenter(tilePosition), entity, placedObject);
    }

    private Entity? FindEntityAt(int tileX, int tileY, Entity? exclude)
    {
        double tileLeft = (double)tileX * _tileSize;
        double tileTop = (double)tileY * _tileSize;
        double tileRight = tileLeft + _tileSize;
        double tileBottom = tileTop + _tileSize;
        Entity? selected = null;

        for (int i = 0; i < _entities.Count; i++)
        {
            Entity entity = _entities[i];
            if (ReferenceEquals(entity, exclude) || !entity.IsActive) continue;

            double left = entity.Position.X;
            double top = entity.Position.Y;
            double right = left + entity.Size.X;
            double bottom = top + entity.Size.Y;
            bool intersects = left < tileRight && right > tileLeft && top < tileBottom && bottom > tileTop;
            if (intersects && (selected is null || string.CompareOrdinal(entity.Id, selected.Id) < 0))
                selected = entity;
        }

        return selected;
    }

    private Vector2 GetTileCenter(Point tilePosition) => new(
        ((float)tilePosition.X + 0.5f) * _tileSize,
        ((float)tilePosition.Y + 0.5f) * _tileSize);

    private bool IsValidTile(long column, long row) =>
        column >= 0 && column < _width && row >= 0 && row < _height;

    private static bool IsCardinal(Point direction) =>
        (direction.X == 0 && (direction.Y == -1 || direction.Y == 1))
        || (direction.Y == 0 && (direction.X == -1 || direction.X == 1));

    private static void ValidateRange(Vector2 actorCenter, float maxRange)
    {
        if (!float.IsFinite(actorCenter.X) || !float.IsFinite(actorCenter.Y))
            throw new ArgumentOutOfRangeException(nameof(actorCenter));
        if (!float.IsFinite(maxRange) || maxRange < 0)
            throw new ArgumentOutOfRangeException(nameof(maxRange));
    }

    private static bool IsWithinRange(Vector2 origin, Vector2 target, float range)
    {
        double dx = (double)origin.X - target.X;
        double dy = (double)origin.Y - target.Y;
        double distanceSquared = dx * dx + dy * dy;
        double rangeSquared = (double)range * range;
        return distanceSquared <= rangeSquared;
    }
}
