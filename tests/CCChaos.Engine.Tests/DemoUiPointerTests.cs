using CCChaos.Engine.Rendering;
using CCChaos.Game;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class DemoUiPointerTests
{
    private static readonly Point InternalSize = new(480, 270);
    private static readonly Point WindowSize = new(960, 540);
    private static readonly DemoHudLayout Hud = DemoHudLayout.Create(InternalSize);
    private static readonly Rectangle Menu = new(162, 75, 156, 120);

    private static PresentationLayout Layout() => PresentationLayout.Calculate(
        InternalSize, new DisplayMetrics(WindowSize.X, WindowSize.Y), ScalingMode.Integer);

    private static bool Consumed(Point internalPosition, bool dialogueOpen = false, bool menuOpen = false,
        bool diagnosticsVisible = false, bool sceneActive = true, Rectangle menuBounds = default,
        bool sleepPromptOpen = false, bool headerVisible = true) =>
        DemoUiPointer.IsConsumedByUi(Layout(), Hud, new Vector2(internalPosition.X * 2, internalPosition.Y * 2),
            WindowSize, dialogueOpen, menuOpen, diagnosticsVisible, sceneActive, menuBounds, sleepPromptOpen,
            headerVisible: headerVisible);

    private static DemoHudLayout HudAt(int percent)
    {
        Point logical = UiScaleTransform.FromPercent(percent).GetLogicalSize(InternalSize);
        return DemoHudLayout.Create(logical, new[] { "WASD: mover", "E: menu", "F12: diagnósticos" }, 12, 7);
    }

    private static bool ConsumedAtScale(int percent, Point logicalPosition, bool menuOpen = false,
        Rectangle menuBounds = default)
    {
        PresentationLayout layout = Layout();
        UiScaleTransform transform = UiScaleTransform.FromPercent(percent);
        Vector2 windowPosition = layout.InternalToScreen(transform.ToInternal(logicalPosition.ToVector2()));
        return DemoUiPointer.IsConsumedByUi(layout, HudAt(percent), windowPosition, WindowSize,
            dialogueOpen: false, menuOpen: menuOpen, diagnosticsVisible: false, sceneActive: true,
            menuBounds: menuBounds, uiScale: transform.Scale);
    }

    [Fact]
    public void DialogueOpenConsumesEveryClickEvenOutsideThePresentation()
    {
        PresentationLayout letterboxed = PresentationLayout.Calculate(
            InternalSize, new DisplayMetrics(960, 600), ScalingMode.Integer);

        Assert.True(DemoUiPointer.IsConsumedByUi(letterboxed, Hud, new Vector2(5, 5), new Point(960, 600),
            dialogueOpen: true, menuOpen: false, diagnosticsVisible: false, sceneActive: true,
            menuBounds: Menu));
    }

    [Fact]
    public void SleepPromptConsumesEveryClickEvenOutsideTheHud()
    {
        Assert.True(Consumed(new Point(200, 130), sleepPromptOpen: true));
        Assert.True(Consumed(new Point(3, 3), sleepPromptOpen: true));
        Assert.True(Consumed(new Point(200, 220), sleepPromptOpen: true));
        Assert.True(Consumed(new Point(200, 240), sleepPromptOpen: true));

        PresentationLayout letterboxed = PresentationLayout.Calculate(
            InternalSize, new DisplayMetrics(960, 600), ScalingMode.Integer);
        Assert.True(DemoUiPointer.IsConsumedByUi(letterboxed, Hud, new Vector2(5, 5), new Point(960, 600),
            dialogueOpen: false, menuOpen: false, diagnosticsVisible: false, sceneActive: true,
            menuBounds: Menu, sleepPromptOpen: true));
    }

    [Fact]
    public void FailedWindowConversionConsumesTheClick()
    {
        PresentationLayout letterboxed = PresentationLayout.Calculate(
            InternalSize, new DisplayMetrics(960, 600), ScalingMode.Integer);

        Assert.True(DemoUiPointer.IsConsumedByUi(letterboxed, Hud, new Vector2(5, 5), new Point(960, 600),
            dialogueOpen: false, menuOpen: false, diagnosticsVisible: false, sceneActive: true,
            menuBounds: Menu));
        Assert.True(DemoUiPointer.IsConsumedByUi(letterboxed, Hud, new Vector2(5, 29), new Point(960, 600),
            dialogueOpen: false, menuOpen: false, diagnosticsVisible: false, sceneActive: true,
            menuBounds: Menu));
        Assert.True(DemoUiPointer.IsConsumedByUi(letterboxed, Hud, new Vector2(960, 300), new Point(960, 600),
            dialogueOpen: false, menuOpen: false, diagnosticsVisible: false, sceneActive: true,
            menuBounds: Menu));
        Assert.True(DemoUiPointer.IsConsumedByUi(letterboxed, Hud, new Vector2(0, 600), new Point(960, 600),
            dialogueOpen: false, menuOpen: false, diagnosticsVisible: false, sceneActive: true,
            menuBounds: Menu));
    }

    [Fact]
    public void HeaderConsumesClicksWithAndWithoutDiagnostics()
    {
        Assert.True(Consumed(new Point(4, 21)));
        Assert.True(Consumed(new Point(475, 21)));
        Assert.False(Consumed(new Point(3, 21)));
        Assert.False(Consumed(new Point(476, 21)));
        Assert.False(Consumed(new Point(4, 20)));
        Assert.True(Consumed(new Point(4, 71)));
        Assert.False(Consumed(new Point(4, 72)));

        Assert.True(Consumed(new Point(4, 72), diagnosticsVisible: true));
        Assert.True(Consumed(new Point(4, 100), diagnosticsVisible: true));
        Assert.False(Consumed(new Point(4, 101), diagnosticsVisible: true));
    }

    [Fact]
    public void HeaderFloorsTheInternalPointer()
    {
        Assert.True(DemoUiPointer.IsConsumedByUi(Layout(), Hud, new Vector2(9, 42), WindowSize,
            dialogueOpen: false, menuOpen: false, diagnosticsVisible: false, sceneActive: true,
            menuBounds: Rectangle.Empty));
        Assert.False(DemoUiPointer.IsConsumedByUi(Layout(), Hud, new Vector2(7, 42), WindowSize,
            dialogueOpen: false, menuOpen: false, diagnosticsVisible: false, sceneActive: true,
            menuBounds: Rectangle.Empty));
        Assert.False(DemoUiPointer.IsConsumedByUi(Layout(), Hud, new Vector2(9, 40), WindowSize,
            dialogueOpen: false, menuOpen: false, diagnosticsVisible: false, sceneActive: true,
            menuBounds: Rectangle.Empty));
    }

    [Fact]
    public void HintStripConsumesClicksOnlyWhenASceneIsActive()
    {
        Assert.True(Consumed(new Point(4, 4)));
        Assert.True(Consumed(new Point(475, 4)));
        Assert.True(Consumed(new Point(200, 4)));
        Assert.True(Consumed(new Point(200, 16)));
        Assert.False(Consumed(new Point(3, 4)));
        Assert.False(Consumed(new Point(476, 4)));
        Assert.False(Consumed(new Point(200, 3)));
        Assert.False(Consumed(new Point(200, 17)));
        Assert.False(Consumed(new Point(200, 4), sceneActive: false));
        Assert.True(Consumed(new Point(200, 4), dialogueOpen: true));
    }

    [Fact]
    public void ClicksOutsideTheHudAreNotConsumed()
    {
        Assert.False(Consumed(new Point(200, 19)));
        Assert.False(Consumed(new Point(200, 100)));
        Assert.False(Consumed(new Point(200, 220)));
        Assert.False(Consumed(new Point(50, 248)));
        Assert.False(Consumed(new Point(400, 248)));
        Assert.False(Consumed(new Point(200, 220), diagnosticsVisible: true));
    }

    [Fact]
    public void HotbarConsumesSlotsGapsAndPadding()
    {
        Assert.True(Consumed(new Point(100, 240)));
        Assert.True(Consumed(new Point(119, 240)));
        Assert.True(Consumed(new Point(94, 237)));
        Assert.True(Consumed(new Point(93, 236)));
        Assert.True(Consumed(new Point(386, 265)));
        Assert.False(Consumed(new Point(387, 240)));
        Assert.False(Consumed(new Point(92, 240)));
        Assert.False(Consumed(new Point(100, 235)));
        Assert.False(Consumed(new Point(100, 266)));
    }

    [Fact]
    public void ElevatedHotbarConsumesRaisedBoundsAndReleasesTheBase()
    {
        var raised = new Rectangle(93, 4, 294, 30);
        PresentationLayout layout = Layout();
        bool ConsumedAt(Point position) => DemoUiPointer.IsConsumedByUi(layout, Hud,
            new Vector2(position.X * 2, position.Y * 2), WindowSize, dialogueOpen: false, menuOpen: false,
            diagnosticsVisible: false, sceneActive: true, menuBounds: Rectangle.Empty,
            headerVisible: false, hotbarBounds: raised);

        Assert.True(ConsumedAt(new Point(100, 10)));
        Assert.True(ConsumedAt(new Point(93, 4)));
        Assert.True(ConsumedAt(new Point(386, 33)));
        Assert.False(ConsumedAt(new Point(100, 240)));
        Assert.False(ConsumedAt(new Point(100, 3)));
    }

    [Fact]
    public void HotbarDoesNotConsumeWithoutAnActiveScene()
    {
        Assert.False(Consumed(new Point(100, 240), sceneActive: false));
    }

    [Fact]
    public void MenuPanelConsumesSlotsGapsAndPadding()
    {
        Assert.True(Consumed(new Point(185, 98), menuOpen: true, menuBounds: Menu));
        Assert.True(Consumed(new Point(203, 98), menuOpen: true, menuBounds: Menu));
        Assert.True(Consumed(new Point(163, 76), menuOpen: true, menuBounds: Menu));
        Assert.True(Consumed(new Point(162, 75), menuOpen: true, menuBounds: Menu));
        Assert.True(Consumed(new Point(317, 194), menuOpen: true, menuBounds: Menu));
        Assert.False(Consumed(new Point(161, 100), menuOpen: true, menuBounds: Menu));
        Assert.False(Consumed(new Point(318, 194), menuOpen: true, menuBounds: Menu));
    }

    [Fact]
    public void MenuPanelDoesNotConsumeWhenClosed()
    {
        Assert.False(Consumed(new Point(185, 98), menuOpen: false, menuBounds: Menu));
    }

    [Fact]
    public void HiddenHeaderStopsConsumingClicksAndHidesHintStrip()
    {
        var header = new Point(200, 30);
        Assert.True(Consumed(header, diagnosticsVisible: false));
        Assert.True(Consumed(header, diagnosticsVisible: true));
        Assert.False(Consumed(header, diagnosticsVisible: false, headerVisible: false));
        Assert.False(Consumed(header, diagnosticsVisible: true, headerVisible: false));

        // Quando o cabeçalho/diagnósticos estão ocultos, a barra de dicas também é oculta e não consome cliques.
        Assert.False(Consumed(new Point(200, 10), headerVisible: false));
        // A hotbar continua consumindo cliques mesmo com o cabeçalho oculto.
        Assert.True(Consumed(new Point(100, 245), headerVisible: false));
    }

    [Fact]
    public void MenuOpenLeavesClicksOutsideThePanelUnconsumed()
    {
        Assert.False(Consumed(new Point(100, 100), menuOpen: true, menuBounds: Menu));
    }

    [Fact]
    public void HotbarRemainsConsumedWhileTheMenuIsOpen()
    {
        Assert.True(Consumed(new Point(100, 240), menuOpen: true, menuBounds: Menu));
    }

    [Fact]
    public void ScaledHeaderAndHotbarUseLogicalGeometry()
    {
        DemoHudLayout layout = HudAt(150);
        Point firstSlot = layout.HotbarLayout.GetBounds(0).Center;
        Point lastSlot = layout.HotbarLayout.GetBounds(11).Center;

        Assert.True(ConsumedAtScale(150, new Point(4, 26)));
        Assert.False(ConsumedAtScale(150, new Point(3, 26)));
        Assert.True(ConsumedAtScale(150, firstSlot));
        Assert.True(ConsumedAtScale(150, lastSlot));
        Assert.False(ConsumedAtScale(150, new Point(layout.HotbarBounds.Left - 1, firstSlot.Y)));
    }

    [Fact]
    public void ScaledMenuPanelConsumesItsLogicalBoundsAndNotTheOutside()
    {
        var state = new DemoUiState(new Point(480, 270), 150);
        Assert.True(state.OpenMenu());
        Point inside = state.MenuBounds.Center;
        Point outside = new(state.MenuBounds.Left - 1, state.MenuBounds.Bottom + 1);

        Assert.True(ConsumedAtScale(150, inside, menuOpen: true, menuBounds: state.MenuBounds));
        Assert.False(ConsumedAtScale(150, outside, menuOpen: true, menuBounds: state.MenuBounds));
    }

    [Fact]
    public void LetterboxStillConsumesAtNonDefaultUiScale()
    {
        PresentationLayout layout = PresentationLayout.Calculate(
            InternalSize, new DisplayMetrics(803, 487), ScalingMode.Integer);
        DemoHudLayout hud = HudAt(150);

        Assert.True(DemoUiPointer.IsConsumedByUi(layout, hud, new Vector2(5, 5), new Point(803, 487),
            dialogueOpen: false, menuOpen: false, diagnosticsVisible: false, sceneActive: true,
            menuBounds: Rectangle.Empty, uiScale: 1.5f));
        Assert.False(DemoUiPointer.IsConsumedByUi(layout, hud, new Vector2(170, 110), new Point(803, 487),
            dialogueOpen: false, menuOpen: false, diagnosticsVisible: false, sceneActive: true,
            menuBounds: Rectangle.Empty, uiScale: 1.5f));
    }
}
