using CCChaos.Engine.UI;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>
/// Fonte única da geometria do HUD da demo na resolução interna. Desenho, hit testing, consumo de
/// ponteiro e testes usam as mesmas regiões; não depende de Game, GraphicsDevice nem de estado mutável.
/// </summary>
internal sealed class DemoHudLayout
{
    public const int EdgeMargin = 4;
    public const int HintStripHeight = 18;
    public const int HeaderGap = 4;
    public const int HeaderCompactHeight = 68;
    public const int HeaderDiagnosticsHeight = 180;
    public const int HotbarSlotSize = 22;
    public const int HotbarGap = 2;
    public const int HotbarPadding = 4;
    public const int HotbarBottomMargin = 4;
    public const int HintStripTextInsetX = 4;
    public const int HintStripTextInsetY = 2;
    public const int HeaderTextInsetX = 4;
    public const int HeaderTitleOffsetY = 4;
    public const int HeaderInstructionsOffsetY = 20;
    public const int HeaderAudioOffsetY = 56;
    public const int HeaderDiagnosticsOffsetY = 72;

    public Point InternalSize { get; }
    public Rectangle InternalBounds { get; }
    public Rectangle HintStripBounds { get; }
    public SlotGridLayout HotbarLayout { get; }
    public Rectangle HotbarBounds { get; }

    /// <summary>Topo do cabeçalho, imediatamente abaixo da barra de dicas com um gap de 4 px.</summary>
    public int HeaderTop => HintStripBounds.Bottom + HeaderGap;

    private DemoHudLayout(Point internalSize, Rectangle hintStripBounds, SlotGridLayout hotbarLayout,
        Rectangle hotbarBounds)
    {
        InternalSize = internalSize;
        InternalBounds = new Rectangle(Point.Zero, internalSize);
        HintStripBounds = hintStripBounds;
        HotbarLayout = hotbarLayout;
        HotbarBounds = hotbarBounds;
    }

    /// <summary>Cria a geometria do HUD para a resolução interna informada.</summary>
    public static DemoHudLayout Create(Point internalSize)
    {
        if (internalSize.X <= EdgeMargin * 2 || internalSize.Y <= EdgeMargin * 2)
        {
            throw new ArgumentOutOfRangeException(nameof(internalSize), "A resolução interna deve comportar as margens do HUD.");
        }

        var hintStripBounds = new Rectangle(EdgeMargin, EdgeMargin, internalSize.X - EdgeMargin * 2, HintStripHeight);
        int gridWidth = DemoHotbarContent.SlotCount * HotbarSlotSize
            + (DemoHotbarContent.SlotCount - 1) * HotbarGap;
        int gridHeight = HotbarSlotSize;
        int barHeight = gridHeight + HotbarPadding * 2;
        int barX = (internalSize.X - gridWidth) / 2 - HotbarPadding;
        int barY = internalSize.Y - HotbarBottomMargin - barHeight;
        var hotbarBounds = new Rectangle(barX, barY, gridWidth + HotbarPadding * 2, barHeight);
        var hotbarLayout = new SlotGridLayout(
            new Point(barX + HotbarPadding, barY + HotbarPadding),
            new Point(HotbarSlotSize, HotbarSlotSize), HotbarGap,
            DemoHotbarContent.SlotCount, DemoHotbarContent.SlotCount);
        int headerTop = hintStripBounds.Bottom + HeaderGap;
        var headerBounds = new Rectangle(EdgeMargin, headerTop, internalSize.X - EdgeMargin * 2, HeaderCompactHeight);
        if (!InternalFits(internalSize, hintStripBounds, hotbarBounds, headerBounds))
        {
            throw new ArgumentOutOfRangeException(nameof(internalSize), "A resolução interna não comporta a barra de dicas, o cabeçalho e a hotbar.");
        }

        return new DemoHudLayout(internalSize, hintStripBounds, hotbarLayout, hotbarBounds);
    }

    /// <summary>Retângulo do cabeçalho; a altura depende de o overlay de diagnósticos estar visível.</summary>
    public Rectangle GetHeaderBounds(bool diagnosticsVisible) => new(
        EdgeMargin, HeaderTop, InternalSize.X - EdgeMargin * 2,
        diagnosticsVisible ? HeaderDiagnosticsHeight : HeaderCompactHeight);

    /// <summary>Posição do texto da barra de dicas.</summary>
    public Point GetHintStripTextPosition() => new(
        HintStripBounds.X + HintStripTextInsetX, HintStripBounds.Y + HintStripTextInsetY);

    /// <summary>Posição do texto do cabeçalho, relativa ao topo do cabeçalho.</summary>
    public Point GetHeaderTextPosition(int offsetY) => new(
        EdgeMargin + HeaderTextInsetX, HeaderTop + offsetY);

    private static bool InternalFits(Point internalSize, Rectangle hintStrip, Rectangle hotbar, Rectangle header) =>
        hintStrip.Left >= 0 && hintStrip.Top >= 0
        && hintStrip.Right <= internalSize.X && hintStrip.Bottom <= internalSize.Y
        && header.Left >= 0 && header.Top >= 0
        && header.Right <= internalSize.X && header.Bottom <= internalSize.Y
        && hotbar.Left >= 0 && hotbar.Top >= 0
        && hotbar.Right <= internalSize.X && hotbar.Bottom <= internalSize.Y
        && !hintStrip.Intersects(header)
        && !hintStrip.Intersects(hotbar)
        && !header.Intersects(hotbar);
}
