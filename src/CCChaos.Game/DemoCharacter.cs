using CCChaos.Engine.Animation;
using CCChaos.Engine.Collision;
using CCChaos.Engine.Entities;
using CCChaos.Engine.Maps;
using CCChaos.Engine.Rendering;
using Microsoft.Xna.Framework;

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

    public DemoCharacter(string id, Vector2 position, PlayerAssets assets, Color tint)
    {
        Entity = new Entity(id, position, assets.Sheet.FrameSize.ToVector2());
        _assets = assets;
        Tint = tint;
        _animation = new AnimationPlayer(assets[_idleClip]);
    }

    public void Move(TileMap map, Vector2 displacement) => Entity.Position = TileCollision.Move(map, Entity.Position, Entity.Size, displacement);

    public void UpdateAnimation(Vector2 direction, bool moving, TimeSpan elapsed)
    {
        if (!Entity.IsActive) throw new InvalidOperationException("O personagem precisa estar ativo para atualizar.");
        if (direction != Vector2.Zero)
        {
            // A pose vertical tem prioridade na diagonal, como nas fases anteriores.
            (_walkClip, _idleClip) = direction.Y switch
            {
                < 0 => ("walkUp", "idleUp"),
                > 0 => ("walkDown", "idleDown"),
                _ => direction.X < 0 ? ("walkLeft", "idleLeft") : ("walkRight", "idleRight"),
            };
        }
        _animation.Play(_assets[moving ? _walkClip : _idleClip]);
        _animation.Update(elapsed);
    }

    public void RestoreState(EntityState state)
    {
        Entity.RestoreState(state);
        _idleClip = "idleDown";
        _walkClip = "walkDown";
        _animation.Play(_assets[_idleClip], restart: true);
    }

    public void Draw(SpriteRenderer renderer)
    {
        if (!Entity.IsActive) return;
        var position = new Vector2(MathF.Round(Entity.Position.X, MidpointRounding.AwayFromZero),
            MathF.Round(Entity.Position.Y, MidpointRounding.AwayFromZero));
        renderer.DrawSprite(_assets.Texture, position, Tint, _assets.Sheet.GetFrameRectangle(_animation.FrameIndex));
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
