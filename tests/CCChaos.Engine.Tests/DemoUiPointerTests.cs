using CCChaos.Engine.Rendering;
using CCChaos.Game;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class DemoUiPointerTests
{
    private static readonly Point InternalSize = new(480, 270);
    private static readonly Point WindowSize = new(960, 540);
    private static readonly Rectangle Hotbar = new(93, 214, 294, 30);
    private static readonly Rectangle Menu = new(162, 75, 156, 120);

    private static PresentationLayout Layout() => PresentationLayout.Calculate(
        InternalSize, new DisplayMetrics(WindowSize.X, WindowSize.Y), ScalingMode.Integer);

    private static bool Consumed(Point internalPosition, bool dialogueOpen = false, bool menuOpen = false,
        bool diagnosticsVisible = false, bool sceneActive = true, Rectangle menuBounds = default,
        Rectangle hotbarBounds = default) =>
        DemoUiPointer.IsConsumedByUi(Layout(), new Vector2(internalPosition.X * 2, internalPosition.Y * 2),
            WindowSize, dialogueOpen, menuOpen, diagnosticsVisible, sceneActive, menuBounds, hotbarBounds);

    [Fact]
    public void DialogueOpenConsumesEveryClickEvenOutsideThePresentation()
    {
        PresentationLayout letterboxed = PresentationLayout.Calculate(
            InternalSize, new DisplayMetrics(960, 600), ScalingMode.Integer);

        Assert.True(DemoUiPointer.IsConsumedByUi(letterboxed, new Vector2(5, 5), new Point(960, 600),
            dialogueOpen: true, menuOpen: false, diagnosticsVisible: false, sceneActive: true,
            menuBounds: Menu, hotbarBounds: Hotbar));
    }

    [Fact]
    public void FailedWindowConversionConsumesTheClick()
    {
        PresentationLayout letterboxed = PresentationLayout.Calculate(
            InternalSize, new DisplayMetrics(960, 600), ScalingMode.Integer);

        Assert.True(DemoUiPointer.IsConsumedByUi(letterboxed, new Vector2(5, 5), new Point(960, 600),
            dialogueOpen: false, menuOpen: false, diagnosticsVisible: false, sceneActive: true,
            menuBounds: Menu, hotbarBounds: Hotbar));
        Assert.True(DemoUiPointer.IsConsumedByUi(letterboxed, new Vector2(5, 29), new Point(960, 600),
            dialogueOpen: false, menuOpen: false, diagnosticsVisible: false, sceneActive: true,
            menuBounds: Menu, hotbarBounds: Hotbar));
        Assert.True(DemoUiPointer.IsConsumedByUi(letterboxed, new Vector2(960, 300), new Point(960, 600),
            dialogueOpen: false, menuOpen: false, diagnosticsVisible: false, sceneActive: true,
            menuBounds: Menu, hotbarBounds: Hotbar));
        Assert.True(DemoUiPointer.IsConsumedByUi(letterboxed, new Vector2(0, 600), new Point(960, 600),
            dialogueOpen: false, menuOpen: false, diagnosticsVisible: false, sceneActive: true,
            menuBounds: Menu, hotbarBounds: Hotbar));
    }

    [Fact]
    public void HeaderConsumesClicksWithAndWithoutDiagnostics()
    {
        Assert.True(Consumed(new Point(4, 4)));
        Assert.True(Consumed(new Point(475, 4)));
        Assert.False(Consumed(new Point(3, 4)));
        Assert.False(Consumed(new Point(476, 4)));
        Assert.True(Consumed(new Point(4, 71)));
        Assert.False(Consumed(new Point(4, 72)));

        Assert.True(Consumed(new Point(4, 72), diagnosticsVisible: true));
        Assert.True(Consumed(new Point(4, 183), diagnosticsVisible: true));
        Assert.False(Consumed(new Point(4, 184), diagnosticsVisible: true));
    }

    [Fact]
    public void HeaderFloorsTheInternalPointer()
    {
        Assert.True(DemoUiPointer.IsConsumedByUi(Layout(), new Vector2(9, 9), WindowSize,
            dialogueOpen: false, menuOpen: false, diagnosticsVisible: false, sceneActive: true,
            menuBounds: Rectangle.Empty, hotbarBounds: Rectangle.Empty));
        Assert.False(DemoUiPointer.IsConsumedByUi(Layout(), new Vector2(7, 9), WindowSize,
            dialogueOpen: false, menuOpen: false, diagnosticsVisible: false, sceneActive: true,
            menuBounds: Rectangle.Empty, hotbarBounds: Rectangle.Empty));
        Assert.False(DemoUiPointer.IsConsumedByUi(Layout(), new Vector2(9, 7), WindowSize,
            dialogueOpen: false, menuOpen: false, diagnosticsVisible: false, sceneActive: true,
            menuBounds: Rectangle.Empty, hotbarBounds: Rectangle.Empty));
    }

    [Fact]
    public void FooterConsumesClicksOnlyWhenASceneIsActive()
    {
        Assert.True(Consumed(new Point(200, 248)));
        Assert.True(Consumed(new Point(200, 265)));
        Assert.False(Consumed(new Point(200, 247)));
        Assert.False(Consumed(new Point(200, 266)));
        Assert.False(Consumed(new Point(200, 248), sceneActive: false));
        Assert.True(Consumed(new Point(200, 248), dialogueOpen: true));
    }

    [Fact]
    public void ClicksOutsideTheHudAreNotConsumed()
    {
        Assert.False(Consumed(new Point(200, 100)));
        Assert.False(Consumed(new Point(200, 200)));
        Assert.False(Consumed(new Point(200, 200), diagnosticsVisible: true));
    }

    [Fact]
    public void HotbarConsumesSlotsGapsAndPadding()
    {
        Assert.True(Consumed(new Point(100, 220), hotbarBounds: Hotbar));
        Assert.True(Consumed(new Point(119, 220), hotbarBounds: Hotbar));
        Assert.True(Consumed(new Point(94, 215), hotbarBounds: Hotbar));
        Assert.True(Consumed(new Point(93, 214), hotbarBounds: Hotbar));
        Assert.True(Consumed(new Point(386, 243), hotbarBounds: Hotbar));
        Assert.False(Consumed(new Point(387, 220), hotbarBounds: Hotbar));
        Assert.False(Consumed(new Point(100, 213), hotbarBounds: Hotbar));
        Assert.False(Consumed(new Point(100, 244), hotbarBounds: Hotbar));
    }

    [Fact]
    public void HotbarDoesNotConsumeWithoutAnActiveScene()
    {
        Assert.False(Consumed(new Point(100, 220), sceneActive: false, hotbarBounds: Hotbar));
    }

    [Fact]
    public void MenuPanelConsumesSlotsGapsAndPadding()
    {
        Assert.True(Consumed(new Point(185, 98), menuOpen: true, menuBounds: Menu));
        Assert.True(Consumed(new Point(203, 98), menuOpen: true, menuBounds: Menu));
        Assert.True(Consumed(new Point(163, 76), menuOpen: true, menuBounds: Menu));
        Assert.True(Consumed(new Point(162, 75), menuOpen: true, menuBounds: Menu));
        Assert.True(Consumed(new Point(317, 194), menuOpen: true, menuBounds: Menu));
        Assert.False(Consumed(new Point(161, 75), menuOpen: true, menuBounds: Menu));
        Assert.False(Consumed(new Point(318, 194), menuOpen: true, menuBounds: Menu));
    }

    [Fact]
    public void MenuPanelDoesNotConsumeWhenClosed()
    {
        Assert.False(Consumed(new Point(185, 98), menuOpen: false, menuBounds: Menu));
    }

    [Fact]
    public void MenuOpenLeavesClicksOutsideThePanelUnconsumed()
    {
        Assert.False(Consumed(new Point(100, 100), menuOpen: true, menuBounds: Menu));
    }

    [Fact]
    public void HotbarRemainsConsumedWhileTheMenuIsOpen()
    {
        Assert.True(Consumed(new Point(100, 220), menuOpen: true, menuBounds: Menu, hotbarBounds: Hotbar));
    }
}
