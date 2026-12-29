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
        Assert.Equal(new Rectangle(4, 4, 472, 13), layout.HintStripBounds);
        Assert.Equal(21, layout.HeaderTop);
        Assert.Equal(new Rectangle(4, 21, 472, 51), layout.GetHeaderBounds(diagnosticsVisible: false));
        Assert.Equal(new Rectangle(4, 21, 472, 80), layout.GetHeaderBounds(diagnosticsVisible: true));
        Assert.Equal(9, layout.HeaderLineSpacing);
        Assert.Equal(9, layout.HeaderDiagnosticsLineSpacing);
        Assert.True(layout.HeaderDiagnosticsHeight <= layout.LogicalSize.Y / 2);
        Assert.Equal(new Rectangle(93, 236, 294, 30), layout.HotbarBounds);
        Assert.Equal(new Rectangle(97, 240, 286, 22), layout.HotbarLayout.Bounds);
        Assert.Equal(266, layout.HotbarBounds.Bottom);
        Assert.Equal(new Rectangle(450, 212, 12, 54), layout.PlayerHealthBounds);
        Assert.Equal(new Rectangle(464, 194, 12, 72), layout.PlayerEnergyBounds);
        Assert.Equal(2, layout.PlayerEnergyBounds.Left - layout.PlayerHealthBounds.Right);
        Assert.Equal(layout.PlayerEnergyBounds.Bottom, layout.PlayerHealthBounds.Bottom);
        Assert.Equal(layout.HotbarBounds.Bottom, layout.PlayerEnergyBounds.Bottom);
        Assert.Equal(layout.LogicalBounds.Right - DemoHudLayout.EdgeMargin, layout.PlayerEnergyBounds.Right);
    }

    [Fact]
    public void PrimaryHudElementsDoNotOverlapInsideScreen()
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
        Assert.False(health.Intersects(headerCompact));
        Assert.False(health.Intersects(hotbar));
        Assert.False(energy.Intersects(strip));
        Assert.False(energy.Intersects(headerCompact));
        Assert.False(energy.Intersects(hotbar));
        Assert.False(energy.Intersects(health));
        // Em 480×270 o painel de diagnósticos compacto termina acima das barras e da hotbar.
    }

    [Fact]
    public void HudCardStaysAtTopRightInsideScreenAndSeparateFromMetersAndHotbar()
    {
        DemoHudLayout layout = DemoHudLayout.Create(InternalSize);
        Rectangle card = layout.GetHudCardBounds(82, 21);

        Assert.Equal(new Rectangle(328, 21, 148, 48), card);
        Assert.Equal(DemoHudLayout.HudCardHeight, card.Height);
        Assert.True(layout.LogicalBounds.Contains(card));
        Assert.True(card.X > layout.LogicalBounds.Center.X);
        Assert.Equal(layout.HeaderTop, card.Top);
        Assert.False(card.Intersects(layout.HotbarBounds));
        Assert.False(card.Intersects(layout.PlayerEnergyBounds));
        Assert.False(card.Intersects(layout.PlayerHealthBounds));
        Assert.Throws<ArgumentOutOfRangeException>(() => layout.GetHudCardBounds(-1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => layout.GetHudCardBounds(0, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => layout.GetHudCardBounds(1000, 0));
    }

    [Fact]
    public void HudCardExpandsForWideDateOrGoldAndAvoidsMetersWhenShiftedAtHighScale()
    {
        DemoHudLayout layout = DemoHudLayout.Create(InternalSize);

        Assert.Equal(new Rectangle(269, 21, 207, 48), layout.GetHudCardBounds(150, 21));
        Assert.Equal(new Rectangle(246, 21, 230, 48), layout.GetHudCardBounds(21, 200));
        Assert.Equal(new Rectangle(246, 21, 230, 48), layout.GetHudCardBounds(150, 200));

        Point logicalSize = UiScaleTransform.FromPercent(150).GetLogicalSize(InternalSize);
        DemoHudLayout highScale = DemoHudLayout.Create(logicalSize);
        Rectangle unshifted = highScale.GetHudCardBounds(82, 21);
        Assert.Equal(new Rectangle(168, 21, 148, 48), unshifted);
        Assert.False(unshifted.Intersects(highScale.PlayerEnergyBounds));
        Assert.False(unshifted.Intersects(highScale.PlayerHealthBounds));

        Rectangle shifted = highScale.GetHudCardBounds(82, 21, 17);
        Assert.Equal(new Rectangle(140, 38, 148, 48), shifted);
        Assert.True(highScale.LogicalBounds.Contains(shifted));
        Assert.False(shifted.Intersects(highScale.PlayerEnergyBounds));
        Assert.False(shifted.Intersects(highScale.PlayerHealthBounds));
        Assert.Equal(highScale.PlayerHealthBounds.Left - DemoHudLayout.HudCardMeterGap, shifted.Right);
    }

    [Fact]
    public void TextPositionsMatchLayoutSpecifications()
    {
        DemoHudLayout layout = DemoHudLayout.Create(InternalSize);

        Assert.Equal(new Point(8, 6), layout.GetHintStripTextPosition());
        Assert.Equal(new Point(8, 25), layout.GetHeaderTextPosition(DemoHudLayout.HeaderTitleOffsetY));
        Assert.Equal(new Point(8, 36), layout.GetHeaderTextPosition(layout.HeaderInstructionsOffsetY));
        Assert.Equal(new Point(8, 63), layout.GetHeaderTextPosition(layout.HeaderAudioOffsetY));
        Assert.Equal(new Point(8, 36), layout.GetHeaderTextPosition(layout.HeaderDiagnosticsOffsetY));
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
        Rectangle card = layout.GetHudCardBounds(82, 21);
        Assert.True(layout.LogicalBounds.Contains(card));
        Assert.False(card.Intersects(layout.PlayerEnergyBounds));
        Assert.False(card.Intersects(layout.PlayerHealthBounds));
        Assert.False(card.Intersects(layout.HotbarBounds));
        Assert.False(layout.HintStripBounds.Intersects(layout.HotbarBounds));
        Assert.False(layout.GetHeaderBounds(diagnosticsVisible: true).Intersects(layout.HotbarBounds));
        Assert.False(layout.PlayerEnergyBounds.Intersects(layout.PlayerHealthBounds));
        Assert.False(layout.PlayerEnergyBounds.Intersects(layout.HotbarBounds));
        Assert.False(layout.PlayerHealthBounds.Intersects(layout.HotbarBounds));
        Assert.Equal(DemoHudLayout.PlayerMeterWidth, layout.PlayerEnergyBounds.Width);
        Assert.Equal(DemoHudLayout.PlayerMeterWidth, layout.PlayerHealthBounds.Width);
        Assert.Equal(logicalSize.X - DemoHudLayout.EdgeMargin, layout.PlayerEnergyBounds.Right);
        Assert.Equal(DemoHudLayout.PlayerMeterGap,
            layout.PlayerEnergyBounds.Left - layout.PlayerHealthBounds.Right);
        Assert.Equal(layout.PlayerEnergyBounds.Bottom, layout.PlayerHealthBounds.Bottom);
        Assert.True(layout.HotbarBounds.Bottom <= logicalSize.Y);

        var readoutSize = new Point(38, 10);
        Rectangle energyReadout = layout.GetPlayerMeterTooltipBounds(PlayerMeterHover.Energy, true, readoutSize);
        Assert.True(layout.LogicalBounds.Contains(energyReadout));
        Assert.False(energyReadout.Intersects(layout.PlayerEnergyBounds));
        Assert.False(energyReadout.Intersects(layout.PlayerHealthBounds));
        Assert.False(energyReadout.Intersects(layout.HotbarBounds));
        Rectangle healthReadout = layout.GetPlayerMeterTooltipBounds(PlayerMeterHover.Health, true, readoutSize);
        Assert.True(layout.LogicalBounds.Contains(healthReadout));
        Assert.False(healthReadout.Intersects(layout.PlayerHealthBounds));
        Assert.False(healthReadout.Intersects(layout.HotbarBounds));
    }

    [Fact]
    public void PlayerMeterHitTestDetectsOnlyVisibleBarBounds()
    {
        DemoHudLayout layout = DemoHudLayout.Create(InternalSize);

        Assert.Equal(PlayerMeterHover.Energy, layout.HitTestPlayerMeters(new Point(464, 194), false));
        Assert.Equal(PlayerMeterHover.Energy, layout.HitTestPlayerMeters(new Point(475, 265), true));
        Assert.Equal(PlayerMeterHover.None, layout.HitTestPlayerMeters(new Point(450, 212), false));
        Assert.Equal(PlayerMeterHover.Health, layout.HitTestPlayerMeters(new Point(450, 212), true));
        Assert.Equal(PlayerMeterHover.Health, layout.HitTestPlayerMeters(new Point(461, 265), true));
        Assert.Equal(PlayerMeterHover.None, layout.HitTestPlayerMeters(new Point(449, 212), true));
        Assert.Equal(PlayerMeterHover.None, layout.HitTestPlayerMeters(new Point(450, 211), true));
        Assert.Equal(PlayerMeterHover.None, layout.HitTestPlayerMeters(new Point(463, 212), true));
        Assert.Equal(PlayerMeterHover.None, layout.HitTestPlayerMeters(new Point(464, 266), true));
    }

    [Fact]
    public void PlayerMeterReadoutSitsLeftOfVisibleBarsNearTheirTop()
    {
        DemoHudLayout layout = DemoHudLayout.Create(InternalSize);
        var size = new Point(38, 10);

        Rectangle energyReadout = layout.GetPlayerMeterTooltipBounds(PlayerMeterHover.Energy, false, size);
        Assert.Equal(new Rectangle(422, 204, 38, 10), energyReadout);
        Assert.Equal(layout.PlayerEnergyBounds.Left - DemoHudLayout.PlayerMeterTooltipGap,
            energyReadout.Right);

        Rectangle energyWithHealth = layout.GetPlayerMeterTooltipBounds(PlayerMeterHover.Energy, true, size);
        Assert.Equal(new Rectangle(408, 204, 38, 10), energyWithHealth);
        Assert.Equal(layout.PlayerHealthBounds.Left - DemoHudLayout.PlayerMeterTooltipGap,
            energyWithHealth.Right);

        Rectangle healthReadout = layout.GetPlayerMeterTooltipBounds(PlayerMeterHover.Health, true, size);
        Assert.Equal(new Rectangle(408, 222, 38, 10), healthReadout);
        Assert.Equal(layout.PlayerHealthBounds.Left - DemoHudLayout.PlayerMeterTooltipGap,
            healthReadout.Right);
        Assert.Equal(layout.PlayerHealthBounds.Top + DemoHudLayout.PlayerMeterTooltipOffsetY,
            healthReadout.Top);
        Assert.Throws<ArgumentOutOfRangeException>(
            () => layout.GetPlayerMeterTooltipBounds(PlayerMeterHover.None, true, size));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => layout.GetPlayerMeterTooltipBounds(PlayerMeterHover.Energy, true, new Point(0, 10)));
    }

    [Fact]
    public void PlayerMeterReadoutTracksBarsAboveHotbarAtHighScale()
    {
        Point logicalSize = UiScaleTransform.FromPercent(150).GetLogicalSize(InternalSize);
        DemoHudLayout layout = DemoHudLayout.Create(logicalSize);
        var size = new Point(38, 10);

        Rectangle energyReadout = layout.GetPlayerMeterTooltipBounds(PlayerMeterHover.Energy, true, size);
        Assert.Equal(new Rectangle(248, 80, 38, 10), energyReadout);
        Assert.False(energyReadout.Intersects(layout.PlayerHealthBounds));
        Assert.False(energyReadout.Intersects(layout.HotbarBounds));

        Rectangle healthReadout = layout.GetPlayerMeterTooltipBounds(PlayerMeterHover.Health, true, size);
        Assert.Equal(new Rectangle(248, 98, 38, 10), healthReadout);
        Assert.False(healthReadout.Intersects(layout.PlayerHealthBounds));
        Assert.False(healthReadout.Intersects(layout.HotbarBounds));
    }

    [Fact]
    public void VerticalMetersMoveAboveHotbarWhenBottomRightWouldOverlapAtHighScale()
    {
        Point logicalSize = UiScaleTransform.FromPercent(150).GetLogicalSize(InternalSize);
        DemoHudLayout layout = DemoHudLayout.Create(logicalSize);

        Assert.Equal(new Point(320, 180), logicalSize);
        Assert.Equal(new Rectangle(290, 88, 12, 54), layout.PlayerHealthBounds);
        Assert.Equal(new Rectangle(304, 70, 12, 72), layout.PlayerEnergyBounds);
        Assert.Equal(layout.HotbarBounds.Top - DemoHudLayout.EdgeMargin, layout.PlayerEnergyBounds.Bottom);
        Assert.False(layout.PlayerEnergyBounds.Intersects(layout.HotbarBounds));
        Assert.False(layout.PlayerHealthBounds.Intersects(layout.HotbarBounds));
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
            "F11: captura",
            "F12: diagnósticos",
            "Del: remover",
            "P: colocar",
        };

        DemoHudLayout layout = DemoHudLayout.Create(logicalSize, instructions, 12, 7);

        Assert.Equal(11, layout.InstructionLines.Count);
        Assert.False(layout.ShowAudioLine);
        Assert.InRange(layout.VisibleDiagnosticsLineCount, 1, 7);
        Assert.True(layout.GetHeaderBounds(diagnosticsVisible: true).Bottom <= layout.HotbarBounds.Top);
        Assert.True(layout.LogicalBounds.Contains(layout.GetHeaderBounds(diagnosticsVisible: true)));
    }


    [Fact]
    public void PickupNoticesSitAboveHotbarInsideScreenAndClearOtherHudRegions()
    {
        DemoHudLayout layout = DemoHudLayout.Create(InternalSize);

        Assert.Equal(232, layout.PickupNoticeBottom);
        Assert.Equal(4, layout.VisiblePickupNoticeCount);
        Assert.Equal(442, layout.PickupNoticeMaxWidth);
        Assert.Equal(406, layout.PickupNoticeMaxTextWidth);
        Assert.Equal(new Rectangle(4, 208, 120, 24), layout.GetPickupNoticeBounds(0, 120));
        Assert.Equal(new Rectangle(4, 180, 120, 24), layout.GetPickupNoticeBounds(1, 120));
        Assert.Equal(new Rectangle(4, 124, 36, 24), layout.GetPickupNoticeBounds(3, 36));

        for (int row = 0; row < layout.VisiblePickupNoticeCount; row++)
        {
            Rectangle notice = layout.GetPickupNoticeBounds(row, layout.PickupNoticeMaxWidth);
            Assert.True(layout.LogicalBounds.Contains(notice));
            Assert.False(notice.Intersects(layout.HotbarBounds));
            Assert.False(notice.Intersects(layout.HintStripBounds));
            Assert.False(notice.Intersects(layout.GetHeaderBounds(diagnosticsVisible: false)));
            Assert.False(notice.Intersects(layout.GetHeaderBounds(diagnosticsVisible: true)));
            Assert.False(notice.Intersects(layout.PlayerHealthBounds));
            Assert.False(notice.Intersects(layout.PlayerEnergyBounds));
        }
        Assert.Throws<ArgumentOutOfRangeException>(() => layout.GetPickupNoticeBounds(-1, 120));
        Assert.Throws<ArgumentOutOfRangeException>(() => layout.GetPickupNoticeBounds(4, 120));
        Assert.Throws<ArgumentOutOfRangeException>(() => layout.GetPickupNoticeBounds(0, 35));
        Assert.Throws<ArgumentOutOfRangeException>(() => layout.GetPickupNoticeBounds(0, 443));
    }

    [Theory]
    [MemberData(nameof(UiScales))]
    public void PickupNoticesFitEveryValidUiScaleWithoutOverlappingHud(int percent)
    {
        Point logicalSize = UiScaleTransform.FromPercent(percent).GetLogicalSize(InternalSize);
        DemoHudLayout layout = DemoHudLayout.Create(logicalSize);

        Assert.True(layout.VisiblePickupNoticeCount >= 1);
        Assert.True(layout.PickupNoticeMaxWidth >= DemoHudLayout.PickupNoticeMinimumWidth);
        Assert.True(layout.PickupNoticeMaxTextWidth > 0);
        for (int row = 0; row < layout.VisiblePickupNoticeCount; row++)
        {
            Rectangle notice = layout.GetPickupNoticeBounds(row, layout.PickupNoticeMaxWidth);
            Assert.True(layout.LogicalBounds.Contains(notice));
            Assert.False(notice.Intersects(layout.HotbarBounds));
            Assert.False(notice.Intersects(layout.HintStripBounds));
            Assert.False(notice.Intersects(layout.GetHeaderBounds(diagnosticsVisible: true)));
            Assert.False(notice.Intersects(layout.PlayerHealthBounds));
            Assert.False(notice.Intersects(layout.PlayerEnergyBounds));
            if (row > 0)
                Assert.False(notice.Intersects(layout.GetPickupNoticeBounds(row - 1, layout.PickupNoticeMaxWidth)));
        }
    }

    [Fact]
    public void TooManyInstructionLinesAreRejectedInsteadOfOverlappingTheHotbar()
    {
        Point logicalSize = UiScaleTransform.FromPercent(150).GetLogicalSize(InternalSize);
        string[] instructions = Enumerable.Repeat("linha de instrução", 13).ToArray();

        Assert.Throws<ArgumentOutOfRangeException>(() => DemoHudLayout.Create(logicalSize, instructions, 12, 7));
    }
}
