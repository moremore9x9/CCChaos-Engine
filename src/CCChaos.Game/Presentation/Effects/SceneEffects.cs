using CCChaos.Engine.Animation;
using CCChaos.Engine.Rendering;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;
using CCChaos.Game.Resources;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CCChaos.Game;

internal enum EffectFrame { Dust, Drop, Leaf, Chip, Stone, Spark, Rain, Snow, ForecastBoard }
internal enum ToolPose { Hoe, Water, Axe, Pickaxe, Sword }

internal static class EffectArt
{
    public const string ParticleAsset = "Textures/Atmosphere";
    public const string PoseAsset = "Textures/ToolPoses";
    public static Rectangle ParticleFrame(EffectFrame frame) => new((int)frame * 16, 0, 16, 16);
    public static Rectangle PoseFrame(ToolPose tool, int phase, Point facing)
    {
        int direction = facing.Y > 0 ? 0 : facing.Y < 0 ? 1 : facing.X < 0 ? 2 : 3;
        return new Rectangle(direction * 32, ((int)tool * 3 + phase) * 32, 32, 32);
    }

    public static ToolPose? ForItem(string? id) => id switch
    {
        FarmingItemIds.Hoe => ToolPose.Hoe,
        FarmingItemIds.WateringCan => ToolPose.Water,
        FarmingItemIds.Axe => ToolPose.Axe,
        FarmingItemIds.Pickaxe => ToolPose.Pickaxe,
        FarmingItemIds.StarterSword => ToolPose.Sword,
        _ => null,
    };
}

/// <summary>Estado descartável da cena. Os eventos chegam somente após confirmação dos executores.</summary>
internal sealed class SceneEffects
{
    private static readonly AnimationClip ToolClip = new([1, 2], TimeSpan.FromMilliseconds(105), loop: false);
    private readonly AnimationPlayer _pose = new(ToolClip);
    private ToolPose? _tool;
    private Point _facing;
    private uint _rng = 0x127CB31D;
    private float _weatherEmission;
    private float _splashes;
    private float _stepDistance;
    private readonly FloatingText[] _text = new FloatingText[16];
    private int _textCount;
    private readonly string[] _damage;
    private readonly string[] _pickup;
    private readonly ParticlePool _world;
    private readonly ParticlePool _air;

    public int Count => _world.Count + _air.Count;
    internal ReadOnlySpan<Particle> WorldParticles => _world.Active;
    public int Peak { get; private set; }
    public long Dropped => _world.Dropped + _air.Dropped;
    public int Events { get; private set; }

    public SceneEffects(int worldCapacity, int atmosphereCapacity, string[] damageText, string[] pickupText)
    {
        _world = new ParticlePool(worldCapacity);
        _air = new ParticlePool(atmosphereCapacity);
        _damage = damageText;
        _pickup = pickupText;
    }

    public void Clear()
    {
        _world.Clear();
        _air.Clear();
        _textCount = 0;
        _tool = null;
        _weatherEmission = _splashes = _stepDistance = 0;
    }

    public void CancelPose() => _tool = null;

    public Rectangle? Pose(string? selection)
    {
        if (_tool is not ToolPose tool || _pose.IsCompleted || EffectArt.ForItem(selection) != tool)
        {
            _tool = null;
            return null;
        }
        return EffectArt.PoseFrame(tool, _pose.FrameIndex, _facing);
    }

    public void Tool(string? item, Point facing)
    {
        if (EffectArt.ForItem(item) is not ToolPose tool) return;
        _tool = tool;
        _facing = facing;
        _pose.Play(ToolClip, restart: true);
    }

    public void Farming(FarmingActionResult result, string? item, Vector2 at, Point facing, bool harvest = false)
    {
        if (!result.Succeeded) return;
        Events++;
        Tool(item, facing);
        bool water = item == FarmingItemIds.WateringCan;
        EffectFrame frame = harvest ? EffectFrame.Spark : water ? EffectFrame.Drop
            : item == FarmingItemIds.Hoe ? EffectFrame.Dust : EffectFrame.Leaf;
        Color color = harvest ? Color.Khaki : water ? Color.LightSkyBlue
            : item == FarmingItemIds.Hoe ? new Color(184, 127, 81) : Color.LightGreen;
        Burst(at, frame, color, water ? 12 : 7, water ? facing.ToVector2() * 19 : Vector2.Zero);
    }

    public bool Resource(ResourceActionResult result, bool tree, string? item, Vector2 at, Point facing)
    {
        if (!result.Accepted) return false;
        Events++;
        Tool(item, facing);
        Burst(at, tree ? EffectFrame.Chip : EffectFrame.Stone,
            tree ? new Color(198, 144, 95) : new Color(187, 198, 206), result.StateChanged ? 18 : 8, Vector2.Zero);
        if (tree) Burst(at - new Vector2(0, 9), EffectFrame.Leaf, Color.LightGreen, result.StateChanged ? 12 : 4, Vector2.Zero);
        return result.Outcome == ResourceHitResult.BecameStump;
    }

    public void Damage(Vector2 at, int damage, bool player, bool defeated)
    {
        Events++;
        Burst(at, defeated ? EffectFrame.Leaf : EffectFrame.Spark,
            defeated ? Color.LightGreen : Color.PaleGoldenrod, defeated ? 18 : 7, Vector2.Zero);
        AddText(at, _damage[Math.Min(damage, _damage.Length - 1)], player ? Color.Salmon : Color.Wheat);
    }

    public void Guard(Vector2 at)
    {
        Events++;
        Burst(at, EffectFrame.Spark, Color.LightSkyBlue, 8, Vector2.Zero);
        AddText(at, "Guarda", Color.LightSkyBlue);
    }

    public void Pickup(Vector2 at, int count)
    {
        if (count <= 0) return;
        Events++;
        Burst(at, EffectFrame.Spark, Color.LightGreen, 8, Vector2.Zero);
        AddText(at, _pickup[Math.Min(count, _pickup.Length - 1)], Color.LightGreen);
    }

    public void Walk(Vector2 previous, Vector2 current, bool wet)
    {
        float distance = Math.Min(64, Vector2.Distance(previous, current));
        _stepDistance += distance;
        if (_stepDistance < 13) return;
        _stepDistance %= 13;
        Burst(current, wet ? EffectFrame.Drop : EffectFrame.Dust,
            wet ? new Color(138, 184, 223) : new Color(165, 133, 98), 3, Vector2.Zero);
    }

    public void Update(TimeSpan elapsed, WeatherKind weather, int season, Point viewport, Rectangle worldView, Func<Vector2, bool>? canSplash = null)
    {
        _world.Update(elapsed);
        _air.Update(elapsed);
        _pose.Update(elapsed);
        float dt = (float)elapsed.TotalSeconds;
        int alive = 0;
        for (int i = 0; i < _textCount; i++)
        {
            FloatingText text = _text[i] with { Age = _text[i].Age + dt };
            if (text.Age < .75f) _text[alive++] = text;
        }
        _textCount = alive;
        if (weather != WeatherKind.Sunny)
        {
            bool rain = weather is WeatherKind.Rain or WeatherKind.Storm;
            float rate = weather switch { WeatherKind.Storm => 148, WeatherKind.Rain => 105, WeatherKind.Snow => 39, _ => 28 };
            int count = ParticlePool.CountDue(ref _weatherEmission, elapsed, rate, 20);
            for (int i = 0; i < count; i++)
            {
                EffectFrame frame = rain ? EffectFrame.Rain : weather == WeatherKind.Snow
                    ? EffectFrame.Snow : season == 2 ? EffectFrame.Leaf : EffectFrame.Spark;
                Color color = rain ? new Color(140, 180, 218) : weather == WeatherKind.Snow
                    ? Color.AliceBlue : season == 2 ? Color.SandyBrown : Color.Khaki;
                var position = new Vector2(Next() * (viewport.X + 64) - 32, -Next() * 38 - 4);
                _air.Emit(new Particle
                {
                    Position = position,
                    Velocity = rain ? new Vector2(-65, 230 + Next() * 65)
                        : new Vector2((Next() - .3f) * 54, 58 + Next() * 46),
                    Lifetime = rain ? 1.2f : 3.2f,
                    Rotation = rain ? 0 : Next(), Spin = rain ? 0 : Next() * 2,
                    Frame = (int)frame, Color = color, Space = ParticleSpace.Internal,
                });
            }
            if (rain)
            {
                int splashCount = ParticlePool.CountDue(ref _splashes, elapsed, 9, 4);
                for (int i = 0; i < splashCount; i++)
                {
                    Vector2 at = new(worldView.X + Next() * worldView.Width, worldView.Y + Next() * worldView.Height);
                    if (canSplash?.Invoke(at) != false)
                        Burst(at, EffectFrame.Drop, new Color(104, 150, 194), 2, Vector2.Zero);
                }
            }
        }
        Peak = Math.Max(Peak, Count);
    }

    public void DrawWorld(SpriteRenderer renderer, Texture2D atlas, Rectangle view) =>
        Draw(renderer, atlas, WorldParticles, view, 1, false, Color.White);

    public void DrawAir(SpriteRenderer renderer, Texture2D atlas, Point size, float snowOpacity, Color tint) =>
        Draw(renderer, atlas, _air.Active, new Rectangle(Point.Zero, size), snowOpacity, true, tint);

    public void DrawLabels(SpriteRenderer renderer, SpriteFont font, Rectangle view)
    {
        for (int i = 0; i < _textCount; i++)
        {
            FloatingText text = _text[i];
            if (!view.Contains(text.Position)) continue;
            Vector2 p = new(MathF.Round(text.Position.X - 6), MathF.Round(text.Position.Y - 10 - text.Age * 27));
            float opacity = Math.Clamp((.75f - text.Age) * 5, 0, 1);
            renderer.DrawText(font, text.Text, p + Vector2.One, Color.Black * opacity);
            renderer.DrawText(font, text.Text, p, text.Color * opacity);
        }
    }

    private static void Draw(SpriteRenderer renderer, Texture2D atlas, ReadOnlySpan<Particle> particles,
        Rectangle view, float snowOpacity, bool wrap, Color tint)
    {
        foreach (ref readonly Particle particle in particles)
        {
            int x = (int)MathF.Round(particle.Position.X);
            int y = (int)MathF.Round(particle.Position.Y);
            if (wrap) x = ((x + 8) % (view.Width + 16) + view.Width + 16) % (view.Width + 16) - 8;
            if (x < view.Left - 12 || x > view.Right + 12 || y < view.Top - 12 || y > view.Bottom + 12) continue;
            EffectFrame frame = (EffectFrame)particle.Frame;
            float opacity = frame == EffectFrame.Snow ? snowOpacity * .8f : frame == EffectFrame.Rain ? .62f : 1;
            renderer.DrawTransformedSprite(atlas, new Vector2(x, y), EffectArt.ParticleFrame(frame),
                Light2D.Compose(particle.Color, tint) * (particle.Opacity * opacity), particle.Rotation, new Vector2(8),
                new Vector2(wrap || frame == EffectFrame.Leaf ? 1 : .50f));
        }
    }

    private void Burst(Vector2 at, EffectFrame frame, Color color, int count, Vector2 bias)
    {
        for (int i = 0; i < count; i++)
            _world.Emit(new Particle
            {
                Position = at, Velocity = new Vector2((Next() - .5f) * 64, -Next() * 50) + bias,
                Acceleration = new Vector2(0, 107), Lifetime = .25f + Next() * .25f,
                Rotation = Next(), Spin = (Next() - .5f) * 7, Frame = (int)frame, Color = color,
            });
        Peak = Math.Max(Peak, Count);
    }

    private void AddText(Vector2 position, string text, Color color)
    {
        if (_textCount < _text.Length) _text[_textCount++] = new FloatingText(position, text, color, 0);
    }

    private float Next()
    {
        _rng ^= _rng << 13;
        _rng ^= _rng >> 17;
        _rng ^= _rng << 5;
        return (_rng >> 8) * (1f / 16777216);
    }

    private readonly record struct FloatingText(Vector2 Position, string Text, Color Color, float Age);
}
