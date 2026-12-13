using CCChaos.Engine.Animation;
using CCChaos.Engine.Collision;
using CCChaos.Engine.Entities;
using CCChaos.Engine.Maps;
using CCChaos.Engine.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CCChaos.Game;

// Compõe estado espacial e reprodução; empresta PlayerAssets. Content possui a textura, e os clips são dados gerenciados.
internal sealed class DemoCharacter
{
    private readonly PlayerAssets _assets;
    private readonly AnimationPlayer _animation;
    private string _idleClip = "idleDown";
    private string _walkClip = "walkDown";

    public Entity Entity { get; }
    public Color Tint { get; }
    public Color? OutlineColor { get; set; }
    public Point FacingDirection { get; private set; } = new(0, 1);

    public DemoCharacter(string id, Vector2 position, PlayerAssets assets, Color tint)
    {
        Entity = new Entity(id, position, assets.Sheet.FrameSize.ToVector2());
        _assets = assets;
        Tint = tint;
        _animation = new AnimationPlayer(assets[_idleClip]);
    }

    public void Move(ICollisionSource collision, Vector2 displacement) => Entity.Position = TileCollision.Move(collision, Entity.Position, Entity.Size, displacement);

    public void Move(TileMap map, Vector2 displacement) => Move((ICollisionSource)map, displacement);

    public void UpdateAnimation(Vector2 direction, bool moving, TimeSpan elapsed)
    {
        if (!Entity.IsActive) throw new InvalidOperationException("O personagem precisa estar ativo para atualizar.");
        if (direction != Vector2.Zero)
        {
            // A direção vertical vence na diagonal; sem movimento, mantém a última direção cardinal válida.
            SetFacing(direction.Y < 0 ? new Point(0, -1)
                : direction.Y > 0 ? new Point(0, 1)
                : direction.X < 0 ? new Point(-1, 0)
                : new Point(1, 0));
        }
        _animation.Play(_assets[moving ? _walkClip : _idleClip]);
        _animation.Update(elapsed);
    }

    /// <summary>
    /// Fixa a orientação sem exigir que a entidade esteja ativa. É usada quando a agenda define
    /// a direção de chegada e o ator ainda será projetado na cena de destino.
    /// </summary>
    public void Face(Point direction)
    {
        if (direction == Point.Zero) return;
        SetFacing(direction);
        _animation.Play(_assets[_idleClip]);
    }

    public void RestoreState(EntityState state)
    {
        Entity.RestoreState(state);
        SetFacing(new Point(0, 1));
        _animation.Play(_assets[_idleClip], restart: true);
    }

    private void SetFacing(Point direction)
    {
        if (direction.Y < 0)
        {
            _walkClip = "walkUp";
            _idleClip = "idleUp";
        }
        else if (direction.Y > 0)
        {
            _walkClip = "walkDown";
            _idleClip = "idleDown";
        }
        else if (direction.X < 0)
        {
            _walkClip = "walkLeft";
            _idleClip = "idleLeft";
        }
        else
        {
            _walkClip = "walkRight";
            _idleClip = "idleRight";
        }
        FacingDirection = direction;
    }

    public void Draw(SpriteRenderer renderer, Camera2D camera, Texture2D? poseTexture = null, Rectangle? pose = null)
    {
        if (!Entity.IsActive) return;
        // A posição autoritativa permanece contínua. A quantização ocorre só aqui, depois da
        // projeção da câmera, para não combinar dois arredondamentos em zooms fracionários.
        Vector2 position = camera.SnapWorldPosition(Entity.Position);
        if (poseTexture is not null && pose.HasValue)
            renderer.DrawSprite(poseTexture, position - new Vector2(8), Tint, pose);
        else renderer.DrawSprite(_assets.Texture, position, Tint, _assets.Sheet.GetFrameRectangle(_animation.FrameIndex));
        if (OutlineColor is Color color)
        {
            int x = (int)position.X - 1;
            int y = (int)position.Y - 1;
            int width = _assets.Sheet.FrameSize.X + 2;
            int height = _assets.Sheet.FrameSize.Y + 2;
            renderer.DrawRectangle(new Rectangle(x, y, width, 1), color);
            renderer.DrawRectangle(new Rectangle(x, y + height - 1, width, 1), color);
            renderer.DrawRectangle(new Rectangle(x, y, 1, height), color);
            renderer.DrawRectangle(new Rectangle(x + width - 1, y, 1, height), color);
        }
    }
}
