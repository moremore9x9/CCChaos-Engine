using CCChaos.Engine.UI;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>
/// Fonte única da geometria do HUD em coordenadas lógicas da UI. Desenho, hit testing, consumo de
/// ponteiro e testes usam as mesmas regiões; não depende de Game, GraphicsDevice nem de estado mutável.
/// Em 100% a geometria histórica é preservada. Em escalas maiores, o cabeçalho reflui as instruções
/// e limita o bloco de diagnósticos antes da hotbar.
/// </summary>
internal sealed class DemoHudLayout
{
    public const int EdgeMargin = 4;
    public const int HintStripHeight = 18;
    public const int HeaderGap = 4;
    public const int HeaderTitleOffsetY = 4;
    public const int HeaderInstructionsGapY = 4;
    public const int HotbarSlotSize = 22;
    public const int HotbarGap = 2;
    public const int HotbarPadding = 4;
    public const int HotbarBottomMargin = 4;
    public const int HintStripTextInsetX = 4;
    public const int HintStripTextInsetY = 2;
    public const int HeaderTextInsetX = 4;
    public const int DiagnosticsBottomPadding = 24;
    public const int WeatherIconSize = 16;
    public const int GoldGapY = 2;
    public const int GoldPaddingX = 3;
    public const int GoldPaddingY = 2;

    private static readonly string[] DefaultInstructionLines = ["", "", ""];

    public Point LogicalSize { get; }
    public Rectangle LogicalBounds { get; }
    public Rectangle HintStripBounds { get; }
    public SlotGridLayout HotbarLayout { get; }
    public Rectangle HotbarBounds { get; }
    public Rectangle PlayerHealthBounds { get; }
    public Rectangle PlayerEnergyBounds { get; }
    public IReadOnlyList<string> InstructionLines { get; }
    public int LineSpacing { get; }

    /// <summary>Topo do cabeçalho, imediatamente abaixo da barra de dicas com um gap de 4 px.</summary>
    public int HeaderTop => HintStripBounds.Bottom + HeaderGap;

    public int HeaderInstructionsOffsetY => HeaderTitleOffsetY + LineSpacing + HeaderInstructionsGapY;

    /// <summary>Offset da linha de áudio; pode não ser desenhada quando o espaço é insuficiente.</summary>
    public int HeaderAudioOffsetY { get; }

    public int HeaderDiagnosticsOffsetY { get; }

    public bool ShowAudioLine { get; }

    public int HeaderCompactHeight { get; }

    public int HeaderDiagnosticsHeight { get; }

    /// <summary>Quantidade de linhas de diagnóstico que cabem antes da hotbar; pode ser zero.</summary>
    public int VisibleDiagnosticsLineCount { get; }

    private DemoHudLayout(Point logicalSize, Rectangle hintStripBounds, SlotGridLayout hotbarLayout,
        Rectangle hotbarBounds, IReadOnlyList<string> instructionLines, int lineSpacing, int audioOffset,
        int diagnosticsOffset, bool showAudioLine, int compactHeight, int diagnosticsHeight,
        int visibleDiagnosticsLineCount)
    {
        LogicalSize = logicalSize;
        LogicalBounds = new Rectangle(Point.Zero, logicalSize);
        HintStripBounds = hintStripBounds;
        HotbarLayout = hotbarLayout;
        HotbarBounds = hotbarBounds;
        const int healthHeight = 14;
        int healthWidth = Math.Min(96, logicalSize.X / 3);
        PlayerHealthBounds = new Rectangle(logicalSize.X - EdgeMargin - healthWidth,
            hotbarBounds.Top - EdgeMargin - healthHeight, healthWidth, healthHeight);
        PlayerEnergyBounds = new Rectangle(PlayerHealthBounds.X - 2 - healthWidth,
            PlayerHealthBounds.Top, healthWidth, healthHeight);
        InstructionLines = instructionLines;
        LineSpacing = lineSpacing;
        HeaderAudioOffsetY = audioOffset;
        HeaderDiagnosticsOffsetY = diagnosticsOffset;
        ShowAudioLine = showAudioLine;
        HeaderCompactHeight = compactHeight;
        HeaderDiagnosticsHeight = diagnosticsHeight;
        VisibleDiagnosticsLineCount = visibleDiagnosticsLineCount;
    }

    /// <summary>
    /// Cria a geometria do HUD para a viewport lógica. O overload sem linhas usa três linhas
    /// históricas e serve somente para estados iniciais antes da fonte estar disponível.
    /// </summary>
    public static DemoHudLayout Create(Point logicalSize) =>
        Create(logicalSize, DefaultInstructionLines, 12, 7);

    /// <summary>
    /// Cria a geometria do HUD com as linhas de instrução já quebradas para a largura lógica.
    /// As linhas e o espaçamento pertencem ao layout para desenho e posicionamento coerentes.
    /// </summary>
    public static DemoHudLayout Create(Point logicalSize, IReadOnlyList<string> instructionLines,
        int lineSpacing, int diagnosticsLineCount)
    {
        ArgumentNullException.ThrowIfNull(instructionLines);
        if (logicalSize.X <= EdgeMargin * 2 || logicalSize.Y <= EdgeMargin * 2)
        {
            throw new ArgumentOutOfRangeException(nameof(logicalSize), "A viewport lógica deve comportar as margens do HUD.");
        }

        if (instructionLines.Count == 0)
        {
            throw new ArgumentException("O HUD precisa de ao menos uma linha de instrução.", nameof(instructionLines));
        }

        if (lineSpacing <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(lineSpacing), "O espaçamento entre linhas deve ser positivo.");
        }

        if (diagnosticsLineCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(diagnosticsLineCount), "A contagem de diagnósticos não pode ser negativa.");
        }

        var hintStripBounds = new Rectangle(EdgeMargin, EdgeMargin, logicalSize.X - EdgeMargin * 2, HintStripHeight);
        int gridWidth = DemoHotbarContent.SlotCount * HotbarSlotSize
            + (DemoHotbarContent.SlotCount - 1) * HotbarGap;
        int gridHeight = HotbarSlotSize;
        int barHeight = gridHeight + HotbarPadding * 2;
        int barX = (logicalSize.X - gridWidth) / 2 - HotbarPadding;
        int barY = logicalSize.Y - HotbarBottomMargin - barHeight;
        var hotbarBounds = new Rectangle(barX, barY, gridWidth + HotbarPadding * 2, barHeight);
        var hotbarLayout = new SlotGridLayout(
            new Point(barX + HotbarPadding, barY + HotbarPadding),
            new Point(HotbarSlotSize, HotbarSlotSize), HotbarGap,
            DemoHotbarContent.SlotCount, DemoHotbarContent.SlotCount);

        int headerTop = hintStripBounds.Bottom + HeaderGap;
        int instructionsOffset = HeaderTitleOffsetY + lineSpacing + HeaderInstructionsGapY;
        int instructionsBottom = instructionsOffset + instructionLines.Count * lineSpacing;
        int available = barY - headerTop;

        // Primeiro candidato: linha de áudio visível e diagnósticos abaixo dela.
        int audioOffset = instructionsBottom;
        int compactHeight = audioOffset + lineSpacing;
        int diagnosticsOffset = audioOffset + lineSpacing + HeaderGap;
        int diagnosticsHeight = Math.Min(available,
            diagnosticsOffset + diagnosticsLineCount * lineSpacing + DiagnosticsBottomPadding);
        int visibleDiagnostics = VisibleLines(diagnosticsHeight, diagnosticsOffset, lineSpacing, diagnosticsLineCount);
        bool showAudio = true;

        // Espaço insuficiente para ao menos uma linha de diagnóstico: compacta omitindo o áudio.
        if (visibleDiagnostics == 0 && diagnosticsLineCount > 0)
        {
            int compactDiagnosticsOffset = instructionsBottom + 2;
            int compactDiagnosticsHeight = Math.Min(available,
                compactDiagnosticsOffset + diagnosticsLineCount * lineSpacing + DiagnosticsBottomPadding);
            int compactVisible = VisibleLines(compactDiagnosticsHeight, compactDiagnosticsOffset, lineSpacing,
                diagnosticsLineCount);
            if (compactVisible > 0)
            {
                showAudio = false;
                compactHeight = instructionsBottom;
                diagnosticsOffset = compactDiagnosticsOffset;
                diagnosticsHeight = compactDiagnosticsHeight;
                visibleDiagnostics = compactVisible;
            }
        }

        if (diagnosticsLineCount == 0)
        {
            diagnosticsHeight = compactHeight;
        }

        var headerCompactBounds = new Rectangle(EdgeMargin, headerTop, logicalSize.X - EdgeMargin * 2, compactHeight);
        var headerDiagnosticsBounds = new Rectangle(EdgeMargin, headerTop, logicalSize.X - EdgeMargin * 2,
            diagnosticsHeight);
        if (!InternalFits(logicalSize, hintStripBounds, hotbarBounds, headerCompactBounds, headerDiagnosticsBounds))
        {
            throw new ArgumentOutOfRangeException(nameof(logicalSize),
                "A viewport lógica não comporta a barra de dicas, o cabeçalho e a hotbar.");
        }

        return new DemoHudLayout(logicalSize, hintStripBounds, hotbarLayout, hotbarBounds,
            instructionLines, lineSpacing, audioOffset, diagnosticsOffset, showAudio, compactHeight,
            diagnosticsHeight, visibleDiagnostics);
    }

    private static int VisibleLines(int height, int offset, int lineSpacing, int configuredLines)
    {
        if (configuredLines == 0 || height <= offset)
        {
            return 0;
        }

        return Math.Min(configuredLines, (height - offset) / lineSpacing);
    }

    /// <summary>Retângulo do cabeçalho; a altura depende de o overlay de diagnósticos estar visível.</summary>
    public Rectangle GetHeaderBounds(bool diagnosticsVisible) => new(
        EdgeMargin, HeaderTop, LogicalSize.X - EdgeMargin * 2,
        diagnosticsVisible ? HeaderDiagnosticsHeight : HeaderCompactHeight);

    /// <summary>
    /// Retângulo do contador de ouro diretamente abaixo do relógio no canto superior direito,
    /// como no HUD de Stardew Valley. Fica fora da hotbar e do bloco de energia.
    /// </summary>
    public Rectangle GetPlayerGoldBounds(int textWidth)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(textWidth);
        int width = textWidth + GoldPaddingX * 2;
        int height = LineSpacing + GoldPaddingY * 2;
        int right = LogicalSize.X - EdgeMargin - HeaderTextInsetX;
        int top = HeaderTop + HeaderTitleOffsetY + WeatherIconSize + GoldGapY;
        return new Rectangle(right - width, top, width, height);
    }

    /// <summary>Posição do texto da barra de dicas.</summary>
    public Rectangle GetPlayerHealthBounds(bool modalOpen) =>
        modalOpen ? new Rectangle(PlayerHealthBounds.X, HintStripBounds.Y,
            PlayerHealthBounds.Width, PlayerHealthBounds.Height) : PlayerHealthBounds;

    public Point GetHintStripTextPosition() => new(
        HintStripBounds.X + HintStripTextInsetX, HintStripBounds.Y + HintStripTextInsetY);

    /// <summary>Posição do texto do cabeçalho, relativa ao topo do cabeçalho.</summary>
    public Point GetHeaderTextPosition(int offsetY) => new(
        EdgeMargin + HeaderTextInsetX, HeaderTop + offsetY);

    private static bool InternalFits(Point logicalSize, Rectangle hintStrip, Rectangle hotbar,
        Rectangle headerCompact, Rectangle headerDiagnostics) =>
        hintStrip.Left >= 0 && hintStrip.Top >= 0
        && hintStrip.Right <= logicalSize.X && hintStrip.Bottom <= logicalSize.Y
        && headerCompact.Left >= 0 && headerCompact.Top >= 0
        && headerCompact.Right <= logicalSize.X && headerCompact.Bottom <= logicalSize.Y
        && headerDiagnostics.Left >= 0 && headerDiagnostics.Top >= 0
        && headerDiagnostics.Right <= logicalSize.X && headerDiagnostics.Bottom <= logicalSize.Y
        && hotbar.Left >= 0 && hotbar.Top >= 0
        && hotbar.Right <= logicalSize.X && hotbar.Bottom <= logicalSize.Y
        && !hintStrip.Intersects(headerCompact)
        && !hintStrip.Intersects(headerDiagnostics)
        && !hintStrip.Intersects(hotbar)
        && !headerCompact.Intersects(hotbar)
        && !headerDiagnostics.Intersects(hotbar);
}
