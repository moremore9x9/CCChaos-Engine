using CCChaos.Game;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class NpcPlacementProtectionTests
{
    private static readonly MapAssets.NpcDefinition Definition = new(
        "courtyard.greeter", new Vector2(272, 208), 16, 12, "response", "dialogue");

    private static readonly Vector2 Size = new(16, 16);

    [Theory]
    [InlineData(272, 208, 16, 16)]
    [InlineData(288, 208, 16, 16)]
    [InlineData(264, 208, 16, 16)]
    [InlineData(296, 208, 8, 16)]
    [InlineData(272, 204, 16, 8)]
    public void BlocksTargetsThatOverlapTheAuthoredPatrolCorridor(int x, int y, int width, int height)
    {
        Assert.True(NpcPlacementProtection.IntersectsProtectedArea(
            Definition, Definition.Position, Size, new Rectangle(x, y, width, height)));
    }

    [Theory]
    [InlineData(256, 208, 16, 16)]
    [InlineData(304, 208, 16, 16)]
    [InlineData(272, 192, 16, 16)]
    [InlineData(272, 224, 16, 16)]
    public void AllowsTargetsFullyOutsideTheCorridorAndCurrentBounds(int x, int y, int width, int height)
    {
        Assert.False(NpcPlacementProtection.IntersectsProtectedArea(
            Definition, Definition.Position, Size, new Rectangle(x, y, width, height)));
    }

    [Fact]
    public void KeepsProtectingTheCurrentNpcBoundsEvenOutsideTheAuthoredCorridor()
    {
        var movedPosition = new Vector2(400, 400);

        Assert.True(NpcPlacementProtection.IntersectsProtectedArea(
            Definition, movedPosition, Size, new Rectangle(400, 400, 16, 16)));
        Assert.False(NpcPlacementProtection.IntersectsProtectedArea(
            Definition, movedPosition, Size, new Rectangle(416, 400, 16, 16)));
    }

    [Fact]
    public void RejectsNullDefinition()
    {
        Assert.Throws<ArgumentNullException>(() => NpcPlacementProtection.IntersectsProtectedArea(
            null!, Definition.Position, Size, new Rectangle(272, 208, 16, 16)));
    }
}
