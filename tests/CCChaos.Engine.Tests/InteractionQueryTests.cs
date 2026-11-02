using CCChaos.Engine.Entities;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class InteractionQueryTests
{
    [Fact]
    public void MeasuresDistanceBetweenEdgesAndIncludesTheExactRange()
    {
        var world = new EntityCollection();
        var actor = new Entity("player", Vector2.Zero, new Vector2(16));
        var npc = new Entity("npc", new Vector2(40, 0), new Vector2(16));
        world.Add(actor);
        world.Add(npc);

        Assert.True(InteractionQuery.IsWithinRange(actor, npc, 24));
        Assert.Same(npc, InteractionQuery.FindNearest(actor, world.Items, 24));
        Assert.Null(InteractionQuery.FindNearest(actor, world.Items, 23.9f));
        npc.Position = new Vector2(16, 0);
        Assert.True(InteractionQuery.IsWithinRange(actor, npc, 0));
        npc.Position = Vector2.Zero;
        Assert.True(InteractionQuery.IsWithinRange(actor, npc, 0));
        npc.Position = new Vector2(19, 20);
        Assert.True(InteractionQuery.IsWithinRange(actor, npc, 5));
        Assert.False(InteractionQuery.IsWithinRange(actor, npc, 4.99f));
    }

    [Fact]
    public void ChoosesNearestThenOrdinalIdentityIndependentlyOfCandidateOrder()
    {
        var world = new EntityCollection();
        var actor = new Entity("player", Vector2.Zero, new Vector2(16));
        var first = new Entity("b", new Vector2(32, 0), new Vector2(16));
        var second = new Entity("a", new Vector2(0, 32), new Vector2(16));
        world.Add(actor);
        world.Add(first);
        world.Add(second);

        Assert.Same(second, InteractionQuery.FindNearest(actor, new[] { first, second }, 40));
        Assert.Same(second, InteractionQuery.FindNearest(actor, new[] { second, first }, 40));
        first.Position = new Vector2(30, 0);
        Assert.Same(first, InteractionQuery.FindNearest(actor, world.Items, 40));
    }

    [Fact]
    public void IgnoresSelfInactiveCandidatesAndEntitiesInAnotherWorld()
    {
        var world = new EntityCollection();
        var other = new EntityCollection();
        var actor = new Entity("player", Vector2.Zero, new Vector2(16));
        var npc = new Entity("npc", Vector2.Zero, new Vector2(16));
        world.Add(actor);
        Assert.False(InteractionQuery.IsWithinRange(actor, actor, 40));
        Assert.False(InteractionQuery.IsWithinRange(actor, npc, 40));
        other.Add(npc);
        Assert.False(InteractionQuery.IsWithinRange(actor, npc, 40));
        Assert.Null(InteractionQuery.FindNearest(actor, new[] { actor, npc }, 40));
        other.Remove(npc.Id);
        world.Add(npc);
        Assert.Same(npc, InteractionQuery.FindNearest(actor, world.Items, 40));
        world.Remove(actor.Id);
        Assert.Null(InteractionQuery.FindNearest(actor, world.Items, 40));
    }

    [Fact]
    public void RejectsInvalidRangeAndHandlesLargeFiniteCoordinatesWithoutOverflow()
    {
        var world = new EntityCollection();
        var actor = new Entity("player", new Vector2(-float.MaxValue), new Vector2(16));
        var npc = new Entity("npc", new Vector2(float.MaxValue), new Vector2(16));
        world.Add(actor);
        world.Add(npc);

        Assert.Null(InteractionQuery.FindNearest(actor, world.Items, float.MaxValue));
        Assert.Throws<ArgumentOutOfRangeException>(() => InteractionQuery.FindNearest(actor, world.Items, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => InteractionQuery.IsWithinRange(actor, npc, float.NaN));
        Assert.Throws<ArgumentNullException>(() => InteractionQuery.FindNearest(actor, null!, 24));
    }
}
