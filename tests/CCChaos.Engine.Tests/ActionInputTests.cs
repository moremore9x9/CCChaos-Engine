using CCChaos.Engine.Input;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class ActionInputTests
{
    [Fact]
    public void CapturesPressedHeldAndReleasedOncePerUpdate()
    {
        var source = new FakeSource<TestAction>();
        var input = new ActionInput<TestAction>(source);
        Assert.False(input.IsHeld(TestAction.Left));
        source.Held.Add(TestAction.Left);
        input.Update();
        Assert.True(input.IsPressed(TestAction.Left));
        Assert.True(input.IsHeld(TestAction.Left));
        Assert.False(input.WasHeld(TestAction.Left));
        input.Update();
        Assert.False(input.IsPressed(TestAction.Left));
        Assert.True(input.WasHeld(TestAction.Left));
        source.Held.Clear();
        input.Update();
        Assert.True(input.IsReleased(TestAction.Left));
        Assert.False(input.IsHeld(TestAction.Left));
        input.Update();
        Assert.False(input.IsReleased(TestAction.Left));
        Assert.Equal(4, source.PollCount);
    }

    [Fact]
    public void NormalizesDiagonalAndCancelsOppositeDirections()
    {
        var source = new FakeSource<TestAction>();
        var input = new ActionInput<TestAction>(source);
        source.Held.UnionWith(new[] { TestAction.Right, TestAction.Down });
        input.Update();
        Vector2 diagonal = input.GetMovement(TestAction.Left, TestAction.Right, TestAction.Up, TestAction.Down);
        Assert.Equal(1f, diagonal.Length(), 5);
        Assert.Equal(diagonal.X, diagonal.Y);
        source.Held.Add(TestAction.Left);
        input.Update();
        Assert.Equal(Vector2.UnitY, input.GetMovement(TestAction.Left, TestAction.Right, TestAction.Up, TestAction.Down));
        source.Held.Add(TestAction.Up);
        input.Update();
        Assert.Equal(Vector2.Zero, input.GetMovement(TestAction.Left, TestAction.Right, TestAction.Up, TestAction.Down));
    }

    [Fact]
    public void CompositeSourcePollsEveryDeviceAndCombinesActions()
    {
        var keyboard = new FakeSource<TestAction>();
        var mouse = new FakeSource<TestAction>();
        var input = new ActionInput<TestAction>(new CompositeInputSource<TestAction>(keyboard, mouse));
        keyboard.Held.Add(TestAction.Left);
        mouse.Held.Add(TestAction.Right);

        input.Update();

        Assert.True(input.IsPressed(TestAction.Left));
        Assert.True(input.IsPressed(TestAction.Right));
        Assert.Equal(1, keyboard.PollCount);
        Assert.Equal(1, mouse.PollCount);
    }

    [Fact]
    public void DuplicatePhysicalBindingsYieldOneLogicalEdgeUntilAllSourcesRelease()
    {
        var keyboard = new FakeSource<TestAction>();
        var mouse = new FakeSource<TestAction>();
        var input = new ActionInput<TestAction>(new CompositeInputSource<TestAction>(keyboard, mouse));
        keyboard.Held.Add(TestAction.Left);
        mouse.Held.Add(TestAction.Left);

        input.Update();
        Assert.True(input.IsPressed(TestAction.Left));
        Assert.True(input.IsHeld(TestAction.Left));

        input.Update();
        Assert.False(input.IsPressed(TestAction.Left));
        Assert.True(input.IsHeld(TestAction.Left));

        keyboard.Held.Clear();
        input.Update();
        Assert.True(input.IsHeld(TestAction.Left));
        Assert.False(input.IsReleased(TestAction.Left));

        mouse.Held.Clear();
        input.Update();
        Assert.False(input.IsHeld(TestAction.Left));
        Assert.True(input.IsReleased(TestAction.Left));
    }

    [Fact]
    public void SuppressionBlocksHeldActionsUntilAllDevicesAreReleased()
    {
        var source = new FakeSource<TestAction>();
        var input = new ActionInput<TestAction>(source);
        source.Held.Add(TestAction.Left);
        input.Update();
        Assert.True(input.IsPressed(TestAction.Left));

        input.SuppressUntilAllReleased();
        input.Update();
        Assert.False(input.IsHeld(TestAction.Left));
        Assert.False(input.IsPressed(TestAction.Left));
        source.Held.Add(TestAction.Right);
        input.Update();
        Assert.False(input.IsHeld(TestAction.Right));

        source.Held.Clear();
        input.Update();
        Assert.False(input.IsReleased(TestAction.Left));
        source.Held.Add(TestAction.Right);
        input.Update();
        Assert.True(input.IsPressed(TestAction.Right));
    }

    [Fact]
    public void RejectsUnknownActionsAndEnumAliases()
    {
        var input = new ActionInput<TestAction>(new FakeSource<TestAction>());
        Assert.Throws<ArgumentOutOfRangeException>(() => input.IsHeld((TestAction)999));
        Assert.Throws<ArgumentException>(() => new ActionInput<AliasedAction>(new FakeSource<AliasedAction>()));
    }

    [Fact]
    public void DisabledKeyboardSourceDoesNotPollTheDeviceOrKeepActionsHeld()
    {
        var source = new KeyboardInputSource<TestAction>(new Dictionary<TestAction, Keys[]>
        {
            [TestAction.Up] = new[] { Keys.W, Keys.Up },
        })
        { Enabled = false };
        source.Poll();
        Assert.False(source.IsDown(TestAction.Up));
        Assert.False(source.IsDown(TestAction.Left));
    }

    [Fact]
    public void RejectsMalformedKeyboardBindingsBeforePolling()
    {
        Assert.Throws<ArgumentException>(() => new KeyboardInputSource<TestAction>(new Dictionary<TestAction, Keys[]>
        {
            [TestAction.Up] = Array.Empty<Keys>(),
        }));
        Assert.Throws<ArgumentException>(() => new KeyboardInputSource<TestAction>(new Dictionary<TestAction, Keys[]>
        {
            [TestAction.Up] = new[] { Keys.None },
        }));
        Assert.Throws<ArgumentException>(() => new KeyboardInputSource<TestAction>(new Dictionary<TestAction, Keys[]>
        {
            [(TestAction)999] = new[] { Keys.W },
        }));
    }

    private sealed class FakeSource<T> : IInputSource<T> where T : struct, Enum
    {
        public HashSet<T> Held { get; } = new();
        public int PollCount { get; private set; }
        public void Poll() => PollCount++;
        public bool IsDown(T action) => Held.Contains(action);
    }

    private enum TestAction { Left = 10, Right = 20, Up = 30, Down = 40 }
    private enum AliasedAction { First, Alias = First }
}
