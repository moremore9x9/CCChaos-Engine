using CCChaos.Engine.Combat;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Caracteriza o núcleo reutilizável do 19A: vida, geometria AABB, linha de tempo
/// do golpe e deduplicação por alvo, sem GraphicsDevice.
/// </summary>
public sealed class CombatCoreTests
{
    [Fact]
    public void HealthStartsFullAndClampsDamageWithOneDefeatTransition()
    {
        var health = new HealthState(12);

        DamageResult first = health.ApplyDamage(3);
        Assert.True(first.Accepted);
        Assert.Equal(3, first.AppliedDamage);
        Assert.Equal(9, first.RemainingHealth);
        Assert.False(first.DefeatedNow);

        health.ApplyDamage(3);
        health.ApplyDamage(3);
        DamageResult final = health.ApplyDamage(3);
        Assert.True(final.Accepted);
        Assert.Equal(3, final.AppliedDamage);
        Assert.Equal(0, final.RemainingHealth);
        Assert.True(final.DefeatedNow);
        Assert.True(health.IsDefeated);

        DamageResult afterDefeat = health.ApplyDamage(3);
        Assert.False(afterDefeat.Accepted);
        Assert.Equal(0, afterDefeat.AppliedDamage);
        Assert.Equal(0, afterDefeat.RemainingHealth);
        Assert.False(afterDefeat.DefeatedNow);
    }

    [Fact]
    public void HealthSaturatesLethalDamageAndValidatesRestore()
    {
        var health = new HealthState(12, 5);

        DamageResult result = health.ApplyDamage(20);
        Assert.True(result.Accepted);
        Assert.Equal(5, result.AppliedDamage);
        Assert.Equal(0, result.RemainingHealth);
        Assert.True(result.DefeatedNow);

        health.Restore(5);
        Assert.True(health.IsAlive);
        Assert.Equal(5, health.CurrentHealth);

        Assert.Throws<ArgumentOutOfRangeException>(() => health.Restore(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => health.Restore(13));
        Assert.Throws<ArgumentOutOfRangeException>(() => new HealthState(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new HealthState(12, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new HealthState(12, 13));
        Assert.Throws<ArgumentOutOfRangeException>(() => health.ApplyDamage(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => health.ApplyDamage(-1));
    }

    [Fact]
    public void CombatBoxesRequirePositiveAreaAndUseStrictIntersection()
    {
        var box = new CombatBox(10, 20, 16, 16);

        Assert.True(box.Intersects(new CombatBox(25, 21, 16, 16)));
        Assert.False(box.Intersects(new CombatBox(26, 20, 16, 16)));
        Assert.False(box.Intersects(new CombatBox(9, 20, 1, 16)));
        Assert.False(box.Intersects(new CombatBox(10, 36, 16, 16)));
        Assert.False(box.Intersects(new CombatBox(26, 20, 16, 16)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CombatBox(0, 0, 0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CombatBox(0, 0, 1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CombatBox(float.NaN, 0, 1, 1));
        Assert.Equal(new CombatBox(10, 20, 16, 16), CombatBox.FromPosition(new Vector2(10, 20), new Vector2(16, 16)));
    }

    [Fact]
    public void FrontalGeometryCoversCardinalDirectionsAndNoBackHit()
    {
        Vector2 position = new(10, 20);
        Vector2 size = new(16, 16);

        Assert.Equal(new CombatBox(26, 12, 24, 32),
            CombatGeometry.FrontalBox(position, size, new Point(1, 0), 24, 8));
        Assert.Equal(new CombatBox(-14, 12, 24, 32),
            CombatGeometry.FrontalBox(position, size, new Point(-1, 0), 24, 8));
        Assert.Equal(new CombatBox(2, 36, 32, 24),
            CombatGeometry.FrontalBox(position, size, new Point(0, 1), 24, 8));
        Assert.Equal(new CombatBox(2, -4, 32, 24),
            CombatGeometry.FrontalBox(position, size, new Point(0, -1), 24, 8));

        CombatBox right = CombatGeometry.FrontalBox(position, size, new Point(1, 0), 24, 8);
        Assert.False(right.Intersects(new CombatBox(-10, 20, 16, 16)));
        Assert.False(right.Intersects(new CombatBox(10, 20, 16, 16)));
        Assert.True(right.Intersects(new CombatBox(26.001f, 20, 1, 16)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CombatGeometry.FrontalBox(position, size, new Point(1, 1), 24, 8));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CombatGeometry.FrontalBox(position, size, new Point(0, 0), 24, 8));
    }

    [Fact]
    public void TimelineUsesSemiOpenWindowsAndCannotSkipActiveAtBoundaries()
    {
        var timeline = new AttackTimeline(
            TimeSpan.FromMilliseconds(80),
            TimeSpan.FromMilliseconds(100),
            TimeSpan.FromMilliseconds(220));

        Assert.True(timeline.Begin());
        Assert.Equal(AttackPhase.Preparation, timeline.Phase);

        AttackAdvance preparation = timeline.Advance(TimeSpan.FromMilliseconds(79));
        Assert.Equal(AttackPhase.Preparation, preparation.Phase);
        Assert.False(preparation.ActiveWindowTouched);

        AttackAdvance start = timeline.Advance(TimeSpan.FromMilliseconds(1));
        Assert.Equal(AttackPhase.Active, start.Phase);
        Assert.True(start.ActiveWindowTouched);

        AttackAdvance middle = timeline.Advance(TimeSpan.FromMilliseconds(99));
        Assert.Equal(AttackPhase.Active, middle.Phase);
        Assert.True(middle.ActiveWindowTouched);

        AttackAdvance end = timeline.Advance(TimeSpan.FromMilliseconds(1));
        Assert.Equal(AttackPhase.Recovery, end.Phase);
        Assert.True(end.ActiveWindowTouched);

        AttackAdvance complete = timeline.Advance(TimeSpan.FromMilliseconds(220));
        Assert.Equal(AttackPhase.Idle, complete.Phase);
        Assert.True(complete.Completed);
        Assert.False(timeline.IsAttacking);
        Assert.False(timeline.Advance(TimeSpan.Zero).Completed);
    }

    [Fact]
    public void TimelineResolvesOneLargeCatchUpAndRejectsExtraAttacks()
    {
        var timeline = new AttackTimeline(
            TimeSpan.FromMilliseconds(80),
            TimeSpan.FromMilliseconds(100),
            TimeSpan.FromMilliseconds(220));

        Assert.True(timeline.Begin());
        AttackAdvance catchUp = timeline.Advance(TimeSpan.FromMilliseconds(400));
        Assert.True(catchUp.ActiveWindowTouched);
        Assert.True(catchUp.Completed);
        Assert.Equal(AttackPhase.Idle, catchUp.Phase);
        Assert.Equal(TimeSpan.FromMilliseconds(400), timeline.Elapsed);

        Assert.True(timeline.Begin());
        Assert.False(timeline.Begin());
        Assert.Equal(AttackPhase.Preparation, timeline.Phase);
        timeline.Cancel();
        Assert.False(timeline.IsAttacking);
        Assert.Equal(TimeSpan.Zero, timeline.Elapsed);
        Assert.Throws<ArgumentOutOfRangeException>(() => timeline.Advance(TimeSpan.FromMilliseconds(-1)));
    }

    [Fact]
    public void TimelineCatchUpClampsToTotalAndReportsPhaseProgress()
    {
        var timeline = new AttackTimeline(
            TimeSpan.FromMilliseconds(80),
            TimeSpan.FromMilliseconds(100),
            TimeSpan.FromMilliseconds(220));

        timeline.Begin();
        timeline.Advance(TimeSpan.FromMilliseconds(80));
        Assert.Equal(AttackPhase.Active, timeline.Phase);
        Assert.Equal(TimeSpan.Zero, timeline.PhaseElapsed);
        Assert.Equal(TimeSpan.FromMilliseconds(100), timeline.PhaseDuration);

        timeline.Advance(TimeSpan.FromMilliseconds(50));
        Assert.Equal(TimeSpan.FromMilliseconds(50), timeline.PhaseElapsed);

        timeline.Advance(TimeSpan.FromMilliseconds(1000));
        Assert.Equal(TimeSpan.FromMilliseconds(400), timeline.Elapsed);
        Assert.False(timeline.IsAttacking);
    }

    [Fact]
    public void HitQueryDeduplicatesTargetsPerAttackAndResetsOnNextAttack()
    {
        var query = new HitQuery();
        query.BeginAttack();

        Assert.True(query.TryRegisterHit("dummy.room"));
        Assert.False(query.TryRegisterHit("dummy.room"));
        Assert.True(query.TryRegisterHit("dummy.other"));
        Assert.Equal(2, query.Count);
        Assert.True(query.HasHit("dummy.room"));

        query.BeginAttack();
        Assert.Equal(0, query.Count);
        Assert.True(query.TryRegisterHit("dummy.room"));
        Assert.Throws<ArgumentException>(() => query.TryRegisterHit(""));
    }

    [Fact]
    public void SingleAttackHitsMultipleDistinctTargetsOnceEvenOnReentryAndRespectsFractionalEdges()
    {
        var timeline = new AttackTimeline(
            TimeSpan.FromMilliseconds(80),
            TimeSpan.FromMilliseconds(100),
            TimeSpan.FromMilliseconds(220));
        var hits = new HitQuery();
        var targets = new (string Id, CombatBox Box, HealthState Health)[]
        {
            ("a", new CombatBox(30f, 20f, 16f, 16f), new HealthState(12)),
            ("b", new CombatBox(45.5f, 12.25f, 16f, 16f), new HealthState(6)),
            ("tangent", new CombatBox(50f, 20f, 16f, 16f), new HealthState(12)),
        };

        timeline.Begin();
        hits.BeginAttack();
        CombatBox hitbox = CombatGeometry.FrontalBox(new Vector2(10, 20), new Vector2(16, 16),
            new Point(1, 0), 24, 8);
        Assert.Equal(50f, hitbox.Right);

        AttackAdvance step1 = timeline.Advance(TimeSpan.FromMilliseconds(90));
        Assert.True(step1.ActiveWindowTouched);
        foreach ((string id, CombatBox box, HealthState health) in targets)
            if (hitbox.Intersects(box) && hits.TryRegisterHit(id))
                health.ApplyDamage(3);

        // Reentrada na mesma janela ativa não reaplica dano aos alvos já atingidos.
        AttackAdvance step2 = timeline.Advance(TimeSpan.FromMilliseconds(50));
        Assert.True(step2.ActiveWindowTouched);
        foreach ((string id, CombatBox box, HealthState health) in targets)
            if (hitbox.Intersects(box) && hits.TryRegisterHit(id))
                health.ApplyDamage(3);

        Assert.Equal(9, targets[0].Health.CurrentHealth);
        Assert.Equal(3, targets[1].Health.CurrentHealth);
        Assert.Equal(12, targets[2].Health.CurrentHealth);

        // Cancelamento no meio da janela ativa limpa estado e permite novo golpe independente.
        timeline.Cancel();
        hits.Reset();
        Assert.False(timeline.IsAttacking);
        Assert.Equal(0, hits.Count);

        timeline.Begin();
        hits.BeginAttack();
        Assert.True(hits.TryRegisterHit("a"));
    }
}
