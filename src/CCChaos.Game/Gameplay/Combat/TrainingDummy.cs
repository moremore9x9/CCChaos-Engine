using CCChaos.Engine.Combat;
using Microsoft.Xna.Framework;

namespace CCChaos.Game.Combat;

/// <summary>
/// Alvo inerte da demonstração. A vida é transitória: recriar a cena restaura o boneco,
/// sem gravar estado de combate no save.
/// </summary>
internal sealed class TrainingDummy : ICombatTarget
{
    public const int MaximumHealth = 12;
    public const int FrameWidth = 16;
    public const int FrameHeight = 24;
    public const int VisualOffsetY = -8;
    private static readonly TimeSpan HitFlashDuration = TimeSpan.FromMilliseconds(140);
    private TimeSpan _hitFlashRemaining;

    public string Id { get; }
    public string DisplayName => "Boneco de treino";
    public int Defense => 0;
    public Vector2 Position { get; }
    public Vector2 Size { get; }
    public HealthState Health { get; }
    public CombatBox Hurtbox => CombatBox.FromPosition(Position, Size);
    public bool IsDefeated => Health.IsDefeated;
    public bool IsFlashing => _hitFlashRemaining > TimeSpan.Zero;

    public TrainingDummy(MapAssets.TrainingDummyPlacement placement)
    {
        Id = placement.Id;
        Position = placement.Position;
        Size = placement.Size;
        Health = new HealthState(MaximumHealth);
    }

    public DamageResult ApplyHit(int damage)
    {
        DamageResult result = Health.ApplyDamage(damage);
        if (result.Accepted) _hitFlashRemaining = HitFlashDuration;
        return result;
    }

    public CombatHitResult ApplyAttack(int damage, Vector2 impactOrigin)
    {
        DamageResult result = ApplyHit(damage);
        return new CombatHitResult(result.Accepted, !result.Accepted, result.AppliedDamage,
            result.RemainingHealth, Health.MaximumHealth, result.DefeatedNow);
    }

    public void Update(TimeSpan elapsed)
    {
        if (elapsed < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(elapsed));
        _hitFlashRemaining = elapsed >= _hitFlashRemaining ? TimeSpan.Zero : _hitFlashRemaining - elapsed;
    }
}
