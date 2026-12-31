using System.Text.Json;
using CCChaos.Engine.Containers;
using CCChaos.Engine.Navigation;
using CCChaos.Engine.PortabilitySample;
using CCChaos.Engine.Rendering;
using CCChaos.Engine.World;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.PortabilitySample.Tests;

public sealed class SampleWorldSessionTests
{
    [Fact]
    public void NewGameLoadsOwnMapsAndInitialState()
    {
        SampleWorldSession session = SampleFixture.NewSession();

        Assert.Equal(SampleRules.CourtyardArea, session.ActiveAreaId);
        Assert.Equal(new Vector2(34, 82), session.Actor.Position);
        Assert.Equal(new Point(-1, 0), session.Facing);
        Assert.Equal(2, session.World.Areas.Count);
        Assert.Equal(3, session.ActiveArea.Count);
        Assert.True(session.World.TryGet(SampleRules.TerraceArea, out AreaWorldState? terrace));
        Assert.NotNull(terrace);
        Assert.Equal(1, terrace!.Count);
        Assert.Equal(0, session.Inventory.Count(SampleRules.PebbleId));
        Assert.Equal(3, session.Chest.Count(SampleRules.PebbleId));
        Assert.Equal(0, session.PulseCount);
        Assert.Equal(0, session.Clock.WorldTicks);
        Assert.Equal(0, session.Timeline.TotalSteps);
        Assert.False(session.IsSimulationPaused);
        Assert.Empty(session.LitObjectIds);
        Assert.True(session.ActiveMap.Width == 24 && session.ActiveMap.Height == 14);
        Assert.Equal(new Point(16, 16), session.ActiveMap.TileSize);
        Assert.Equal(GridPathStatus.Found, session.PlanRoute(new Point(4, 3)).Status);
    }

    [Fact]
    public void ChestTransfersAtomicallyAndDialogueBlocksInput()
    {
        var driver = new SampleDriver();
        SampleWorldSession session = driver.Session;

        driver.Frame(SampleAction.Interact);
        Assert.True(session.Dialogue.IsOpen);
        Assert.Equal(1, session.Dialogue.PageCount);
        Assert.Equal("A SMOOTH PEBBLE DROPS INTO YOUR PACK.", session.Dialogue.CurrentText);
        Assert.Equal(2, session.Chest.Count(SampleRules.PebbleId));
        Assert.Equal(1, session.Inventory.Count(SampleRules.PebbleId));
        Assert.Equal(0, session.Clock.WorldTicks);
        Assert.Equal(0, session.Timeline.TotalSteps);

        Vector2 frozenPosition = session.Actor.Position;
        driver.Frame();
        driver.Frame(SampleAction.MoveRight);
        Assert.Equal(frozenPosition, session.Actor.Position);
        Assert.Equal(0, session.Clock.WorldTicks);
        Assert.Equal(0, session.Timeline.TotalSteps);
        Assert.True(session.Dialogue.IsOpen);

        driver.Frame(SampleAction.Confirm);
        Assert.False(session.Dialogue.IsOpen);
        Assert.Equal(0, session.Clock.WorldTicks);

        driver.Frame(SampleAction.MoveRight);
        Assert.Equal(frozenPosition, session.Actor.Position);
        Assert.Equal(0, session.Timeline.TotalSteps);

        driver.Frame();
        Assert.Equal(frozenPosition, session.Actor.Position);
        Assert.Equal(0, session.Timeline.TotalSteps);

        driver.Frame(SampleAction.MoveRight);
        Assert.True(session.Actor.Position.X > frozenPosition.X);
        Assert.Equal(1, session.Timeline.TotalSteps);
        Assert.True(session.Clock.WorldTicks > 0);
        driver.Frame();
    }

    [Fact]
    public void ChestStopsWhenEmptyAndWhenPackIsFull()
    {
        var driver = new SampleDriver();
        SampleWorldSession session = driver.Session;

        for (int transfer = 0; transfer < 3; transfer++)
        {
            driver.Frame(SampleAction.Interact);
            Assert.Equal("A SMOOTH PEBBLE DROPS INTO YOUR PACK.", session.Dialogue.CurrentText);
            driver.Frame(SampleAction.Confirm);
            driver.Frame();
        }
        Assert.Equal(0, session.Chest.Count(SampleRules.PebbleId));
        Assert.Equal(3, session.Inventory.Count(SampleRules.PebbleId));

        driver.Frame(SampleAction.Interact);
        Assert.Equal("THE CHEST IS EMPTY.", session.Dialogue.CurrentText);
        driver.Frame(SampleAction.Confirm);
        driver.Frame();

        var fullDriver = new SampleDriver();
        var fullInventory = new ItemStack?[SampleRules.InventoryCapacity];
        for (int index = 0; index < fullInventory.Length; index++)
            fullInventory[index] = new ItemStack(SampleRules.SparkId, 1);
        fullDriver.Session.Inventory.Restore(fullInventory);

        fullDriver.Frame(SampleAction.Interact);
        Assert.Equal("YOUR PACK IS FULL.", fullDriver.Session.Dialogue.CurrentText);
        Assert.Equal(3, fullDriver.Session.Chest.Count(SampleRules.PebbleId));
        Assert.Equal(0, fullDriver.Session.Inventory.Count(SampleRules.PebbleId));
        Assert.Equal(6, fullDriver.Session.Inventory.Count(SampleRules.SparkId));
    }

    [Fact]
    public void BeaconLightsOnceAndGrantsOneSpark()
    {
        var driver = new SampleDriver();
        SampleWorldSession session = driver.Session;
        MoveToBeacon(driver);
        Assert.Equal(new Point(0, -1), session.Facing);

        driver.Frame(SampleAction.Interact);
        Assert.Equal(2, session.Dialogue.PageCount);
        Assert.Equal("THE BEACON WAKES WITH A WARM HUM.", session.Dialogue.CurrentText);
        Assert.Single(session.LitObjectIds);
        Assert.Equal(1, session.Inventory.Count(SampleRules.SparkId));

        driver.Frame();
        driver.Frame(SampleAction.Confirm);
        Assert.Equal("A SMALL SPARK SETTLES INTO YOUR PACK.", session.Dialogue.CurrentText);
        driver.Frame();
        driver.Frame(SampleAction.Confirm);
        Assert.False(session.Dialogue.IsOpen);
        driver.Frame();

        driver.Frame(SampleAction.Interact);
        Assert.Equal("THE BEACON BURNS STEADILY.", session.Dialogue.CurrentText);
        Assert.Single(session.LitObjectIds);
        Assert.Equal(1, session.Inventory.Count(SampleRules.SparkId));

        var fullDriver = new SampleDriver();
        var fullInventory = new ItemStack?[SampleRules.InventoryCapacity];
        for (int index = 0; index < fullInventory.Length; index++)
            fullInventory[index] = new ItemStack(SampleRules.SparkId, SampleRules.MaxStack);
        fullDriver.Session.Inventory.Restore(fullInventory);
        MoveToBeacon(fullDriver);

        fullDriver.Frame(SampleAction.Interact);
        Assert.Equal("THE BEACON HUMS, BUT YOUR PACK IS FULL.", fullDriver.Session.Dialogue.CurrentText);
        Assert.Empty(fullDriver.Session.LitObjectIds);
        Assert.Equal(SampleRules.InventoryCapacity * SampleRules.MaxStack,
            fullDriver.Session.Inventory.Count(SampleRules.SparkId));
    }

    [Fact]
    public void KeeperEntityRespondsThroughDialogue()
    {
        var driver = new SampleDriver();
        SampleWorldSession session = driver.Session;
        driver.Move(SampleAction.MoveRight, 20);
        driver.Move(SampleAction.MoveUp, 10);
        Assert.Equal(new Point(0, -1), session.Facing);

        driver.Frame(SampleAction.Interact);
        Assert.True(session.Dialogue.IsOpen);
        Assert.Equal("THE KEEPER OF LANTERNS NODS QUIETLY.", session.Dialogue.CurrentText);
        Vector2 position = session.Actor.Position;
        driver.Frame(SampleAction.MoveLeft);
        Assert.Equal(position, session.Actor.Position);
        driver.Frame(SampleAction.Confirm);
        Assert.False(session.Dialogue.IsOpen);
    }

    [Fact]
    public void PortalUsesFadeArcAreaGraphAndBlocksGameplay()
    {
        var driver = new SampleDriver();
        SampleWorldSession session = driver.Session;
        driver.Move(SampleAction.MoveRight, 120);
        driver.Move(SampleAction.MoveUp, 40);
        driver.Frame(SampleAction.MoveRight);
        Assert.Equal(new Point(1, 0), session.Facing);

        driver.Frame(SampleAction.Interact);
        Assert.Equal(ScreenFadePhase.FadeOut, session.Fade.Phase);
        Assert.True(session.Fade.BlocksGameplay);
        Assert.Equal(SampleRules.CourtyardArea, session.ActiveAreaId);
        long clockBeforeFade = session.Clock.WorldTicks;
        Vector2 positionBeforeFade = session.Actor.Position;

        driver.Move(SampleAction.MoveLeft, 25);
        Assert.Equal(ScreenFadePhase.FadeOut, session.Fade.Phase);
        Assert.Equal(SampleRules.CourtyardArea, session.ActiveAreaId);
        Assert.Equal(positionBeforeFade, session.Actor.Position);
        Assert.Equal(clockBeforeFade, session.Clock.WorldTicks);

        driver.Frame();
        Assert.Equal(SampleRules.TerraceArea, session.ActiveAreaId);
        Assert.Equal(ScreenFadePhase.FadeIn, session.Fade.Phase);
        Assert.Equal(new Vector2(34, 114), session.Actor.Position);
        Assert.Equal(clockBeforeFade, session.Clock.WorldTicks);

        driver.Move(SampleAction.MoveRight, 19);
        Assert.Equal(ScreenFadePhase.FadeIn, session.Fade.Phase);
        Assert.Equal(new Vector2(34, 114), session.Actor.Position);
        driver.Frame();
        Assert.Equal(ScreenFadePhase.None, session.Fade.Phase);
        Assert.Equal(new Vector2(34, 114), session.Actor.Position);
        Assert.Equal(clockBeforeFade, session.Clock.WorldTicks);
        driver.Frame();

        driver.Move(SampleAction.MoveLeft, 10);
        Assert.Equal(new Point(-1, 0), session.Facing);
        driver.Frame(SampleAction.Interact);
        Assert.Equal(ScreenFadePhase.FadeOut, session.Fade.Phase);
        Assert.Equal(SampleRules.TerraceArea, session.ActiveAreaId);
        driver.Move(SampleAction.MoveUp, 26);
        Assert.Equal(SampleRules.CourtyardArea, session.ActiveAreaId);
        Assert.Equal(ScreenFadePhase.FadeIn, session.Fade.Phase);
        Assert.Equal(new Vector2(34, 82), session.Actor.Position);
        driver.Move(SampleAction.MoveUp, 20);
        Assert.Equal(ScreenFadePhase.None, session.Fade.Phase);
    }

    [Fact]
    public void PauseFreezesClockTimelineRandomAndMovement()
    {
        var driver = new SampleDriver();
        SampleWorldSession session = driver.Session;
        driver.Move(SampleAction.MoveRight, 14);
        long clock = session.Clock.WorldTicks;
        long steps = session.Timeline.TotalSteps;
        ulong random = session.RandomState;
        Vector2 position = session.Actor.Position;
        int pulses = session.PulseCount;

        driver.Frame(SampleAction.PauseGame);
        Assert.True(session.Pauses.IsPaused);
        Assert.True(session.Clock.IsPaused);
        Assert.True(session.IsSimulationPaused);
        Assert.Equal(clock, session.Clock.WorldTicks);
        Assert.Equal(steps, session.Timeline.TotalSteps);
        Assert.Equal(random, session.RandomState);
        Assert.Equal(position, session.Actor.Position);

        driver.Move(SampleAction.MoveRight, 20);
        Assert.Equal(clock, session.Clock.WorldTicks);
        Assert.Equal(steps, session.Timeline.TotalSteps);
        Assert.Equal(random, session.RandomState);
        Assert.Equal(position, session.Actor.Position);
        Assert.Equal(pulses, session.PulseCount);

        driver.Frame(SampleAction.PauseGame);
        Assert.False(session.Pauses.IsPaused);
        Assert.False(session.Clock.IsPaused);
        Assert.Equal(clock, session.Clock.WorldTicks);
        Assert.Equal(position, session.Actor.Position);

        driver.Frame(SampleAction.MoveRight);
        Assert.Equal(clock, session.Clock.WorldTicks);
        Assert.Equal(position, session.Actor.Position);
        driver.Frame();
        Assert.Equal(clock, session.Clock.WorldTicks);
        Assert.Equal(position, session.Actor.Position);
        driver.Frame(SampleAction.MoveRight);
        Assert.True(session.Actor.Position.X > position.X);
        Assert.Equal(steps + 1, session.Timeline.TotalSteps);
        Assert.True(session.Clock.WorldTicks > clock);
    }

    [Fact]
    public void PulsesAreDeterministicAndContinueAfterSaveRestore()
    {
        var first = new SampleDriver();
        var second = new SampleDriver();
        first.Move(SampleAction.MoveUp, 5);
        first.Move(SampleAction.MoveUp, 190);
        second.Update(TimeSpan.FromTicks(SampleRules.FixedStepTicks * 195));

        Assert.Equal(3, first.Session.PulseCount);
        Assert.Equal(second.Session.RandomState, first.Session.RandomState);
        Assert.Equal(second.Session.Clock.WorldTicks, first.Session.Clock.WorldTicks);
        Assert.Equal(second.Session.AmbientPaletteIndex, first.Session.AmbientPaletteIndex);
        Assert.Equal(second.Session.AmbientPhase, first.Session.AmbientPhase);

        SampleSaveData saved = first.Session.CaptureSave();
        SampleWorldSession restored = SampleFixture.NewSession();
        restored.Restore(saved);
        Assert.Equal(JsonSerializer.Serialize(saved), JsonSerializer.Serialize(restored.CaptureSave()));

        var restoredDriver = new SampleDriver(restored);
        first.Move(SampleAction.MoveRight, 90);
        restoredDriver.Move(SampleAction.MoveRight, 90);
        Assert.Equal(4, restored.PulseCount);
        Assert.Equal(JsonSerializer.Serialize(first.Session.CaptureSave()),
            JsonSerializer.Serialize(restored.CaptureSave()));

        var differentSeed = new SampleDriver(SampleFixture.NewSession(SampleRules.DefaultSeed + 1));
        differentSeed.Move(SampleAction.MoveRight, 90);
        Assert.NotEqual(first.Session.RandomState, differentSeed.Session.RandomState);
    }

    private static void MoveToBeacon(SampleDriver driver)
    {
        driver.Move(SampleAction.MoveUp, 50);
        Assert.Equal(new Point(0, -1), driver.Session.Facing);
        Assert.Equal(1, (int)MathF.Floor((driver.Session.Actor.Position.Y + SampleRules.ActorSize * 0.5f) / SampleRules.TileSize));
    }
}
