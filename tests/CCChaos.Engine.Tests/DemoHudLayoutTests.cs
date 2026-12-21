using CCChaos.Engine.Rendering;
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

        Assert.Equal(new Rectangle(0, 0, 480, 270), layout.LogicalBounds);
        Assert.Equal(new Rectangle(4, 4, 472, 18), layout.HintStripBounds);
        Assert.Equal(26, layout.HeaderTop);
        Assert.Equal(new Rectangle(4, 26, 472, 68), layout.GetHeaderBounds(diagnosticsVisible: false));
        Assert.Equal(new Rectangle(4, 26, 472, 180), layout.GetHeaderBounds(diagnosticsVisible: true));
        Assert.Equal(new Rectangle(93, 236, 294, 30), layout.HotbarBounds);
        Assert.Equal(new Rectangle(97, 240, 286, 22), layout.HotbarLayout.Bounds);
        Assert.Equal(266, layout.HotbarBounds.Bottom);
        Assert.Equal(new Rectangle(380, 218, 96, 14), layout.PlayerHealthBounds);
        Assert.Equal(new Rectangle(282, 218, 96, 14), layout.PlayerEnergyBounds);
    }

    [Fact]
    public void HudElementsNeverOverlapInsideScreen()
    {
        DemoHudLayout layout = DemoHudLayout.Create(InternalSize);
        Rectangle screen = layout.LogicalBounds;
        Rectangle strip = layout.HintStripBounds;
        Rectangle headerCompact = layout.GetHeaderBounds(diagnosticsVisible: false);
        Rectangle headerDiag = layout.GetHeaderBounds(diagnosticsVisible: true);
        Rectangle hotbar = layout.HotbarBounds;
        Rectangle health = layout.PlayerHealthBounds;
        Rectangle energy = layout.PlayerEnergyBounds;

        Assert.True(screen.Contains(strip));
        Assert.True(screen.Contains(headerCompact));
        Assert.True(screen.Contains(headerDiag));
        Assert.True(screen.Contains(hotbar));
        Assert.True(screen.Contains(health));
        Assert.True(screen.Contains(energy));

        Assert.False(strip.Intersects(headerCompact));
        Assert.False(strip.Intersects(headerDiag));
        Assert.False(strip.Intersects(hotbar));
        Assert.False(headerCompact.Intersects(hotbar));
        Assert.False(headerDiag.Intersects(hotbar));
        Assert.False(health.Intersects(strip));
        Assert.False(health.Intersects(headerDiag));
        Assert.False(health.Intersects(hotbar));
        Assert.False(energy.Intersects(strip));
        Assert.False(energy.Intersects(headerDiag));
        Assert.False(energy.Intersects(hotbar));
        Assert.False(energy.Intersects(health));
    }

    [Fact]
    public void GoldCounterStaysAtTopRightBelowCalendarAndSeparateFromHotbar()
    {
        DemoHudLayout layout = DemoHudLayout.Create(InternalSize);
        Rectangle gold = layout.GetPlayerGoldBounds(42);

        Assert.Equal(new Rectangle(424, 48, 48, 16), gold);
        Assert.True(layout.LogicalBounds.Contains(gold));
        Assert.True(gold.X > layout.LogicalBounds.Center.X);
        Assert.True(gold.Y > layout.HeaderTop + DemoHudLayout.HeaderTitleOffsetY);
        Assert.False(gold.Intersects(layout.HotbarBounds));
        Assert.False(gold.Intersects(layout.PlayerEnergyBounds));
        Assert.False(gold.Intersects(layout.PlayerHealthBounds));
        Assert.Throws<ArgumentOutOfRangeException>(() => layout.GetPlayerGoldBounds(-1));
    }

    [Fact]
    public void TextPositionsMatchLayoutSpecifications()
    {
        DemoHudLayout layout = DemoHudLayout.Create(InternalSize);

        Assert.Equal(new Point(8, 6), layout.GetHintStripTextPosition());
        Assert.Equal(new Point(8, 30), layout.GetHeaderTextPosition(DemoHudLayout.HeaderTitleOffsetY));
        Assert.Equal(new Point(8, 46), layout.GetHeaderTextPosition(layout.HeaderInstructionsOffsetY));
        Assert.Equal(new Point(8, 82), layout.GetHeaderTextPosition(layout.HeaderAudioOffsetY));
        Assert.Equal(new Point(8, 98), layout.GetHeaderTextPosition(layout.HeaderDiagnosticsOffsetY));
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

    public static IEnumerable<object[]> UiScales()
    {
        for (int percent = 75; percent <= 150; percent += 5)
        {
            yield return [percent];
        }
    }

    [Theory]
    [MemberData(nameof(UiScales))]
    public void HudFitsEveryValidUiScaleInsideTheLogicalViewport(int percent)
    {
        Point logicalSize = UiScaleTransform.FromPercent(percent).GetLogicalSize(InternalSize);
        var instructions = new[] { "WASD: mover", "E: menu", "F12: diagnósticos" };
        DemoHudLayout layout = DemoHudLayout.Create(logicalSize, instructions, 12, 7);

        Assert.Equal(logicalSize, layout.LogicalSize);
        Assert.True(layout.LogicalBounds.Contains(layout.HintStripBounds));
        Assert.True(layout.LogicalBounds.Contains(layout.GetHeaderBounds(diagnosticsVisible: false)));
        Assert.True(layout.LogicalBounds.Contains(layout.GetHeaderBounds(diagnosticsVisible: true)));
        Assert.True(layout.LogicalBounds.Contains(layout.HotbarBounds));
        Assert.True(layout.LogicalBounds.Contains(layout.PlayerHealthBounds));
        Assert.True(layout.LogicalBounds.Contains(layout.PlayerEnergyBounds));
        Assert.False(layout.HintStripBounds.Intersects(layout.HotbarBounds));
        Assert.False(layout.GetHeaderBounds(diagnosticsVisible: true).Intersects(layout.HotbarBounds));
        Assert.False(layout.PlayerEnergyBounds.Intersects(layout.PlayerHealthBounds));
        Assert.False(layout.PlayerEnergyBounds.Intersects(layout.HotbarBounds));
        Assert.True(layout.HotbarBounds.Bottom <= logicalSize.Y);
    }

    [Fact]
    public void HighScaleCompactsAudioAndDiagnosticsBeforeTheHotbar()
    {
        Point logicalSize = UiScaleTransform.FromPercent(150).GetLogicalSize(InternalSize);
        var instructions = new[]
        {
            "WASD: mover | Shift: correr",
            "Clique esq./C: usar",
            "Clique dir./X: interagir",
            "E/Esc: menu | roda: hotbar",
            "F2/F4: escala/câmera",
            "F5/F9: salvar/carregar | F12: diagnósticos",
            "F10: sair",
        };

        DemoHudLayout layout = DemoHudLayout.Create(logicalSize, instructions, 12, 7);

        Assert.Equal(7, layout.InstructionLines.Count);
        Assert.False(layout.ShowAudioLine);
        Assert.InRange(layout.VisibleDiagnosticsLineCount, 1, 7);
        Assert.True(layout.GetHeaderBounds(diagnosticsVisible: true).Bottom <= layout.HotbarBounds.Top);
        Assert.True(layout.LogicalBounds.Contains(layout.GetHeaderBounds(diagnosticsVisible: true)));
    }

    [Fact]
    public void TooManyInstructionLinesAreRejectedInsteadOfOverlappingTheHotbar()
    {
        Point logicalSize = UiScaleTransform.FromPercent(150).GetLogicalSize(InternalSize);
        string[] instructions = Enumerable.Repeat("linha de instrução", 10).ToArray();

        Assert.Throws<ArgumentOutOfRangeException>(() => DemoHudLayout.Create(logicalSize, instructions, 12, 7));
    }
}
