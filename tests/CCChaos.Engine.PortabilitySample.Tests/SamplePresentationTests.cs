using CCChaos.Engine.PortabilitySample;
using CCChaos.Engine.Rendering;
using CCChaos.Engine.Targeting;
using CCChaos.Engine.UI;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.PortabilitySample.Tests;

public sealed class SamplePresentationTests
{
    [Fact]
    public void HudLayoutFitsInternalResolutionAndHitTestsSlots()
    {
        var internalSize = new Point(SampleRules.InternalWidth, SampleRules.InternalHeight);
        var inventory = new SlotGridLayout(new Point(8, 202), new Point(14, 14), 2, 6, SampleRules.InventoryCapacity);
        var chest = new SlotGridLayout(new Point(130, 202), new Point(14, 14), 2, 4, SampleRules.ChestCapacity);

        Assert.Equal(new Rectangle(8, 202, 94, 14), inventory.Bounds);
        Assert.Equal(new Rectangle(130, 202, 62, 14), chest.Bounds);
        Assert.True(internalSize.X > 6 && internalSize.Y > inventory.Bounds.Bottom);
        Assert.True(inventory.Bounds.Right < chest.Bounds.Left);
        Assert.True(chest.Bounds.Right <= SampleRules.InternalWidth - 8);
        Assert.True(chest.Bounds.Bottom <= SampleRules.InternalHeight);

        for (int index = 0; index < inventory.Count; index++)
        {
            Rectangle bounds = inventory.GetBounds(index);
            var center = new Point(bounds.Center.X, bounds.Center.Y);
            Assert.Equal(index, inventory.HitTest(center));
        }
        for (int index = 0; index < chest.Count; index++)
        {
            Rectangle bounds = chest.GetBounds(index);
            var center = new Point(bounds.Center.X, bounds.Center.Y);
            Assert.Equal(index, chest.HitTest(center));
        }
        Assert.Equal(-1, inventory.HitTest(new Point(inventory.GetBounds(0).Right + 1, inventory.Bounds.Center.Y)));
        Assert.Equal(-1, inventory.HitTest(new Point(2, 2)));
        Assert.Equal(-1, chest.HitTest(new Point(SampleRules.InternalWidth - 1, SampleRules.InternalHeight - 1)));
    }

    [Fact]
    public void CameraLayoutAndCursorTargetingAgreeOnChestTile()
    {
        var driver = new SampleDriver();
        SampleWorldSession session = driver.Session;
        var internalSize = new Point(SampleRules.InternalWidth, SampleRules.InternalHeight);
        Assert.Equal(new Vector2(192, 112), session.Camera.GetVisibleWorldSize(internalSize));
        Assert.Equal(new Vector2(0, 32), session.Camera.Position);

        PresentationLayout layout = PresentationLayout.Calculate(
            internalSize, new DisplayMetrics(SampleRules.WindowWidth, SampleRules.WindowHeight), ScalingMode.Integer);
        Assert.Equal(new Rectangle(0, 0, SampleRules.WindowWidth, SampleRules.WindowHeight), layout.Destination);
        Assert.Equal(new Vector2(2, 2), layout.DestinationScale);

        Vector2 chestCenter = session.Targets.GetWorldTarget(new Vector2(24, 88)) is TileTarget worldTarget
            ? new Vector2(worldTarget.TilePosition.X * 16 + 8, worldTarget.TilePosition.Y * 16 + 8)
            : throw new InvalidOperationException("Alvo mundial do baú não resolvido.");
        Vector2 internalPosition = session.Camera.WorldToInternal(chestCenter);
        Assert.Equal(new Vector2(48, 112), internalPosition);
        Vector2 screenPosition = layout.InternalToScreen(internalPosition);
        Assert.Equal(new Vector2(96, 224), screenPosition);

        TileTarget? mouseTarget = session.Targets.GetMouseTarget(screenPosition, session.Camera, layout);
        Assert.NotNull(mouseTarget);
        Assert.Equal(new Point(1, 5), mouseTarget!.Value.TilePosition);
        Assert.Equal(SampleRules.ChestId, mouseTarget.Value.PlacedObject?.DefinitionId);

        TileTarget? cursorTarget = session.Targets.GetCursorTarget(
            new Vector2(96, 224), new Point(SampleRules.WindowWidth, SampleRules.WindowHeight),
            session.Camera, layout, session.Actor.Position + session.Actor.Size * 0.5f, SampleRules.InteractionRange);
        Assert.NotNull(cursorTarget);
        Assert.Equal(new Point(1, 5), cursorTarget!.Value.TilePosition);
        Assert.Equal(SampleRules.ChestId, cursorTarget.Value.PlacedObject?.DefinitionId);
        Assert.Equal(new Vector2(0, 64), session.Camera.InternalToWorld(new Vector2(0, 64)));

        driver.Move(SampleAction.MoveRight, 40);
        Assert.True(session.Camera.Position.X >= 0 && session.Camera.Position.Y >= 0);
        Assert.True(session.Camera.Position.X <= 384 - 192 && session.Camera.Position.Y <= 224 - 112);
        TileTarget? directional = session.Targets.GetDirectionalTarget(session.Actor, session.Facing);
        Assert.NotNull(directional);
        Assert.False(directional!.Value.HasInteractable);
    }

    [Fact]
    public void ScreenFadeSignalsBlackOnceAndRespectsDurations()
    {
        var fade = new ScreenFade();
        Assert.Equal(ScreenFadePhase.None, fade.Phase);
        Assert.False(fade.IsActive);

        fade.Start();
        fade.Start();
        Assert.Equal(ScreenFadePhase.FadeOut, fade.Phase);
        fade.Update(TimeSpan.FromMilliseconds(419));
        Assert.Equal(ScreenFadePhase.FadeOut, fade.Phase);
        Assert.InRange(fade.Opacity, 0.99f, 1f);
        Assert.False(fade.ReadyToTransition);

        fade.Update(TimeSpan.FromMilliseconds(1));
        Assert.Equal(ScreenFadePhase.Black, fade.Phase);
        Assert.Equal(1f, fade.Opacity);
        Assert.True(fade.ReadyToTransition);
        Assert.True(fade.ConsumeTransitionReady());
        Assert.False(fade.ConsumeTransitionReady());
        Assert.False(fade.ConsumeTransitionReady());

        fade.FadeIn();
        Assert.Equal(ScreenFadePhase.FadeIn, fade.Phase);
        fade.Update(TimeSpan.FromMilliseconds(319));
        Assert.Equal(ScreenFadePhase.FadeIn, fade.Phase);
        Assert.True(fade.Opacity > 0f);
        fade.Update(TimeSpan.FromMilliseconds(1));
        Assert.Equal(ScreenFadePhase.None, fade.Phase);
        Assert.Equal(0f, fade.Opacity);
        Assert.False(fade.IsActive);
    }

    [Fact]
    public void BeaconLightDataIsValidForRendering()
    {
        var driver = new SampleDriver();
        SampleWorldSession session = driver.Session;
        driver.Move(SampleAction.MoveUp, 50);
        driver.Frame(SampleAction.Interact);
        Assert.Single(session.LitObjectIds);

        var beaconLight = new Light2D(new Vector2(2 * SampleRules.TileSize + 8, 0 * SampleRules.TileSize + 8),
            64f, new Color(255, 206, 120), 0.95f);
        Assert.True(beaconLight.IsValid);
        Assert.True(beaconLight.TryProject(session.Camera, new Point(SampleRules.InternalWidth, SampleRules.InternalHeight),
            out Rectangle bounds));
        Assert.True(bounds.Width > 0 && bounds.Height > 0);
        Assert.True(beaconLight.TryProject(session.Camera, new Point(SampleRules.InternalWidth, SampleRules.InternalHeight),
            out _));
    }
}
