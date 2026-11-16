using CCChaos.Game;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class DemoHudLayoutTests
{
    private static readonly Point InternalSize = new(480, 270);

    [Fact]
    public void HudLayoutCalculatesExpectedGeometryForStandardResolution()
    {
        DemoHudLayout layout = DemoHudLayout.Create(InternalSize);

        Assert.Equal(new Rectangle(0, 0, 480, 270), layout.InternalBounds);
        Assert.Equal(new Rectangle(4, 4, 472, 18), layout.HintStripBounds);
        Assert.Equal(26, layout.HeaderTop);
        Assert.Equal(new Rectangle(4, 26, 472, 68), layout.GetHeaderBounds(diagnosticsVisible: false));
        Assert.Equal(new Rectangle(4, 26, 472, 180), layout.GetHeaderBounds(diagnosticsVisible: true));
        Assert.Equal(new Rectangle(93, 236, 294, 30), layout.HotbarBounds);
        Assert.Equal(new Rectangle(97, 240, 286, 22), layout.HotbarLayout.Bounds);
        Assert.Equal(266, layout.HotbarBounds.Bottom);
    }

    [Fact]
    public void HudElementsNeverOverlapInsideScreen()
    {
        DemoHudLayout layout = DemoHudLayout.Create(InternalSize);
        Rectangle screen = layout.InternalBounds;
        Rectangle strip = layout.HintStripBounds;
        Rectangle headerCompact = layout.GetHeaderBounds(diagnosticsVisible: false);
        Rectangle headerDiag = layout.GetHeaderBounds(diagnosticsVisible: true);
        Rectangle hotbar = layout.HotbarBounds;

        Assert.True(screen.Contains(strip));
        Assert.True(screen.Contains(headerCompact));
        Assert.True(screen.Contains(headerDiag));
        Assert.True(screen.Contains(hotbar));

        Assert.False(strip.Intersects(headerCompact));
        Assert.False(strip.Intersects(headerDiag));
        Assert.False(strip.Intersects(hotbar));
        Assert.False(headerCompact.Intersects(hotbar));
        Assert.False(headerDiag.Intersects(hotbar));
    }

    [Fact]
    public void TextPositionsMatchLayoutSpecifications()
    {
        DemoHudLayout layout = DemoHudLayout.Create(InternalSize);

        Assert.Equal(new Point(8, 6), layout.GetHintStripTextPosition());
        Assert.Equal(new Point(8, 30), layout.GetHeaderTextPosition(DemoHudLayout.HeaderTitleOffsetY));
        Assert.Equal(new Point(8, 46), layout.GetHeaderTextPosition(DemoHudLayout.HeaderInstructionsOffsetY));
        Assert.Equal(new Point(8, 82), layout.GetHeaderTextPosition(DemoHudLayout.HeaderAudioOffsetY));
        Assert.Equal(new Point(8, 98), layout.GetHeaderTextPosition(DemoHudLayout.HeaderDiagnosticsOffsetY));
    }

    [Fact]
    public void HudLayoutRejectsTooSmallResolution()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DemoHudLayout.Create(new Point(8, 8)));
        Assert.Throws<ArgumentOutOfRangeException>(() => DemoHudLayout.Create(new Point(480, 50)));
    }

    [Fact]
    public void DefaultDiagnosticsVisibleIsFalseAndScriptedIsTrue()
    {
        Assert.False(DemoGame.DefaultDiagnosticsVisible);
        Assert.True(DemoGame.ScriptedDiagnosticsVisible);
        Assert.False(DemoGame.ResolveDiagnosticsVisible(scriptedMode: false));
        Assert.True(DemoGame.ResolveDiagnosticsVisible(scriptedMode: true));
    }
}
