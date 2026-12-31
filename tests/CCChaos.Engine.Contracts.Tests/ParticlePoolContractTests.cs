using CCChaos.Engine.Rendering;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Contracts.Tests;

/// <summary>Limites, entradas não finitas, saturação e acumulação determinística do ParticlePool.</summary>
public sealed class ParticlePoolContractTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(4097)]
    public void ConstructorRejectsOutOfRangeCapacity(int capacity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ParticlePool(capacity));
    }

    [Fact]
    public void EmitRejectsNonFiniteOrInvalidFieldsWithoutChangingState()
    {
        var pool = new ParticlePool(4);
        Particle valid = Valid();
        Assert.True(pool.Emit(valid));

        Particle[] invalid =
        [
            valid with { Lifetime = 0 },
            valid with { Lifetime = 121 },
            valid with { Lifetime = float.NaN },
            valid with { Lifetime = float.PositiveInfinity },
            valid with { Position = new Vector2(float.NaN, 0) },
            valid with { Position = new Vector2(0, float.PositiveInfinity) },
            valid with { Velocity = new Vector2(float.NegativeInfinity, 0) },
            valid with { Acceleration = new Vector2(0, float.NaN) },
            valid with { Rotation = float.NaN },
            valid with { Spin = float.PositiveInfinity },
            valid with { DepthY = float.NaN },
            valid with { Frame = -1 },
            valid with { Space = (ParticleSpace)99 },
        ];
        foreach (Particle particle in invalid)
            Assert.Throws<ArgumentOutOfRangeException>(() => pool.Emit(particle));

        Assert.Equal(1, pool.Count);
        Assert.Equal(1, pool.Peak);
        Assert.Equal(0, pool.Dropped);
    }

    [Fact]
    public void SaturationIncrementsDroppedAndUpdateExpiresParticles()
    {
        var pool = new ParticlePool(1);
        Assert.True(pool.Emit(Valid()));
        Assert.False(pool.Emit(Valid()));
        Assert.Equal(1, pool.Count);
        Assert.Equal(1, pool.Peak);
        Assert.Equal(1, pool.Dropped);

        Assert.Throws<ArgumentOutOfRangeException>(() => pool.Update(TimeSpan.FromMilliseconds(-1)));
        pool.Update(TimeSpan.Zero);
        Assert.Equal(1, pool.Count);
        pool.Update(TimeSpan.FromSeconds(2));
        Assert.Equal(0, pool.Count);
        Assert.Equal(1, pool.Peak);
        Assert.Equal(1, pool.Dropped);
    }

    [Fact]
    public void CountDueValidatesArgumentsAndKeepsRemainderInHalfOpenRange()
    {
        float remainder = 0;
        Assert.Throws<ArgumentOutOfRangeException>(() => ParticlePool.CountDue(ref remainder, TimeSpan.FromSeconds(-1), 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => ParticlePool.CountDue(ref remainder, TimeSpan.Zero, float.NaN, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => ParticlePool.CountDue(ref remainder, TimeSpan.Zero, float.PositiveInfinity, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => ParticlePool.CountDue(ref remainder, TimeSpan.Zero, 0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => ParticlePool.CountDue(ref remainder, TimeSpan.Zero, 1, 0));
        remainder = -0.1f;
        Assert.Throws<ArgumentOutOfRangeException>(() => ParticlePool.CountDue(ref remainder, TimeSpan.Zero, 1, 1));
        remainder = 1f;
        Assert.Throws<ArgumentOutOfRangeException>(() => ParticlePool.CountDue(ref remainder, TimeSpan.Zero, 1, 1));
        remainder = 0;

        int first = ParticlePool.CountDue(ref remainder, TimeSpan.FromSeconds(0.25), 2, 10);
        int second = ParticlePool.CountDue(ref remainder, TimeSpan.FromSeconds(0.25), 2, 10);
        Assert.Equal(0, first);
        Assert.Equal(1, second);
        Assert.InRange(remainder, 0f, 1f);
        Assert.True(remainder < 1f);

        remainder = 0;
        Assert.Equal(3, ParticlePool.CountDue(ref remainder, TimeSpan.FromSeconds(10), 5, 3));
        Assert.InRange(remainder, 0f, 1f);
    }

    private static Particle Valid() => new()
    {
        Position = Vector2.Zero,
        Velocity = Vector2.One,
        Acceleration = Vector2.Zero,
        Lifetime = 1f,
        Rotation = 0f,
        Spin = 0f,
        Color = Color.White,
        Frame = 0,
        Space = ParticleSpace.World,
        DepthY = 0f,
    };
}
