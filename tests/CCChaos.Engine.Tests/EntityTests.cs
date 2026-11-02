using System.Text.Json;
using CCChaos.Engine.Entities;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class EntityTests
{
    [Fact]
    public void CapturesImmutableSerializableStateWithoutRuntimeReferences()
    {
        var entity = new Entity("courtyard.greeter", new Vector2(12.5f, 32), new Vector2(16));
        var collection = new EntityCollection();
        collection.Add(entity);
        EntityState state = entity.CaptureState();
        entity.Position = new Vector2(40);
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        string json = JsonSerializer.Serialize(state, options);
        using JsonDocument document = JsonDocument.Parse(json);

        Assert.Equal(3, document.RootElement.EnumerateObject().Count());
        Assert.Equal("courtyard.greeter", document.RootElement.GetProperty("id").GetString());
        Assert.Equal(state, JsonSerializer.Deserialize<EntityState>(json, options));
        Assert.Equal(12.5f, state.X);
        entity.RestoreState(state);
        Assert.Equal(new Vector2(12.5f, 32), entity.Position);
        Assert.Equal(new Vector2(16), entity.Size);
        Assert.True(entity.IsActive);
    }

    [Fact]
    public void RejectsStateOfAnotherIdentityWithoutChangingPositionOrMembership()
    {
        var entity = new Entity("player", new Vector2(10), new Vector2(16));
        Assert.Throws<ArgumentException>(() => entity.RestoreState(new EntityState("npc", 5, 6)));
        Assert.Throws<ArgumentNullException>(() => entity.RestoreState(null!));
        Assert.Equal(new Vector2(10), entity.Position);
        Assert.False(entity.IsActive);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void RejectsInvalidIdentity(string? id)
    {
        Assert.ThrowsAny<ArgumentException>(() => new Entity(id!, Vector2.Zero, new Vector2(16)));
        Assert.ThrowsAny<ArgumentException>(() => new EntityState(id!, 0, 0));
    }

    [Theory]
    [InlineData(0, 16)]
    [InlineData(-1, 16)]
    [InlineData(float.NaN, 16)]
    [InlineData(16, float.PositiveInfinity)]
    public void RejectsInvalidBodySize(float width, float height)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Entity("npc", Vector2.Zero, new Vector2(width, height)));
    }

    [Fact]
    public void RejectsInvalidPositionAndKeepsThePreviousPosition()
    {
        var entity = new Entity("player", new Vector2(10), new Vector2(16));
        Assert.Throws<ArgumentOutOfRangeException>(() => entity.Position = new Vector2(float.NaN, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new EntityState("npc", 0, float.PositiveInfinity));
        Assert.Equal(new Vector2(10), entity.Position);
    }

    [Fact]
    public void RegistersUniqueIdentitiesAndPreservesInsertionOrderAcrossRemoval()
    {
        var entities = new EntityCollection();
        var first = new Entity("b", Vector2.Zero, new Vector2(16));
        var second = new Entity("a", Vector2.Zero, new Vector2(16));
        entities.Add(first);
        entities.Add(second);
        Assert.True(first.IsActive);
        Assert.Same(first, entities.Items[0]);
        Assert.True(entities.TryGet("a", out Entity? found));
        Assert.Same(second, found);
        Assert.False(entities.TryGet("missing", out _));
        Assert.False(entities.Remove("missing"));
        Assert.True(entities.Remove("b"));
        Assert.False(first.IsActive);
        Assert.Same(second, entities.Items[0]);
        entities.Add(first);
        Assert.Same(first, entities.Items[1]);
        var readOnly = Assert.IsAssignableFrom<IList<Entity>>(entities.Items);
        Assert.Throws<NotSupportedException>(() => readOnly.Clear());
    }

    [Fact]
    public void RejectedRegistrationDoesNotTransferOwnershipOrReplaceExistingIdentity()
    {
        var first = new EntityCollection();
        var second = new EntityCollection();
        var entity = new Entity("npc", Vector2.Zero, new Vector2(16));
        var duplicate = new Entity("npc", new Vector2(20), new Vector2(16));
        first.Add(entity);

        Assert.Throws<InvalidOperationException>(() => second.Add(entity));
        Assert.Throws<ArgumentException>(() => first.Add(duplicate));
        Assert.False(duplicate.IsActive);
        Assert.Same(entity, first.Items[0]);
        Assert.Equal(0, second.Count);
        Assert.True(first.Remove("npc"));
        second.Add(entity);
        Assert.True(entity.IsActive);
        Assert.Equal(1, second.Count);
    }

    [Fact]
    public void RepeatedClearReleasesMembershipAndSupportsStableIdsOnRecreation()
    {
        var entities = new EntityCollection();
        for (int i = 0; i < 10000; i++)
        {
            var entity = new Entity("npc", new Vector2(i, 0), new Vector2(16));
            entities.Add(entity);
            entities.Clear();
            entities.Clear();
            Assert.False(entity.IsActive);
            Assert.Empty(entities.Items);
            Assert.False(entities.TryGet("npc", out _));
        }
    }
}
