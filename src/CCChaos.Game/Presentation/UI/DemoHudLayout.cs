using CCChaos.Engine.UI;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>
/// Fonte única da geometria do HUD em coordenadas lógicas da UI. Desenho, hit testing, consumo de
/// ponteiro e testes usam as mesmas regiões; não depende de Game, GraphicsDevice nem de estado mutável.
/// Em 100% o HUD mantém as margens e a hotbar históricas, com barras verticais de vida/energia no
/// canto inferior direito. Em escalas maiores, o cabeçalho reflui as instruções, limita o bloco de
/// diagnósticos antes da hotbar e as barras sobem quando colidiriam com ela.
/// </summary>
internal sealed class DemoHudLayout
{
    public const int EdgeMargin = 4;
    public const float HintStripTextScale = 0.75f;
    public const float HeaderTextScale = 0.75f;
    public const float DiagnosticsTextScale = HeaderTextScale;
    public const int HeaderGap = 4;
    public const int HeaderTitleOffsetY = 4;
    public const int HeaderInstructionsGapY = 2;
    public const int HotbarSlotSize = 22;
    public const int HotbarGap = 2;
    public const int HotbarPadding = 4;
    public const int HotbarBottomMargin = 4;
    public const int HintStripTextInsetX = 4;
    public const int HintStripTextInsetY = 2;
    public const int HeaderTextInsetX = 4;
    public const int DiagnosticsTitleGapY = 2;
    public const int DiagnosticsBottomPadding = 2;
    public const int HudCardMinWidth = 148;
    public const int HudCardMainHeight = 30;
    public const int HudCardFooterHeight = 18;
    public const int HudCardHeight = HudCardMainHeight + HudCardFooterHeight;
    public const int HudCardWeatherBoxSize = 20;
    public const int HudCardWeatherRight = 5;
    public const int HudCardDateX = 28;
    public const int HudCardDateGap = 4;
    public const int HudCardCoinX = 4;
    public const int HudCardCoinSize = 16;
    public const int HudCardGoldRight = 6;
    public const int HudCardGoldGap = 4;
    public const int HudCardMeterGap = 2;
    public const int PlayerMeterWidth = 12;
    public const int PlayerMeterGap = 2;
    public const int PlayerEnergyMeterHeight = 72;
    public const int PlayerHealthMeterHeight = 54;
    public const int PlayerMeterTooltipGap = 4;
    public const int PlayerMeterTooltipOffsetY = 10;
    public const int PickupNoticeHeight = 24;
    public const int PickupNoticeGap = 4;
    public const int PickupNoticeStackStep = 28;
    public const int PickupNoticeIconWidth = 26;
    public const int PickupNoticeTextOffsetX = 30;
    public const int PickupNoticeRightPadding = 6;
    public const int PickupNoticeMinimumWidth = PickupNoticeTextOffsetX + PickupNoticeRightPadding;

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

    public int HeaderInstructionsOffsetY => HeaderTitleOffsetY + HeaderLineSpacing + HeaderInstructionsGapY;

    public int HeaderLineSpacing { get; }

    /// <summary>Offset da linha de áudio; pode não ser desenhada quando o espaço é insuficiente.</summary>
    public int HeaderAudioOffsetY { get; }

    public int HeaderDiagnosticsOffsetY { get; }

    public int HeaderDiagnosticsLineSpacing { get; }

    public bool ShowAudioLine { get; }

    public int HeaderCompactHeight { get; }

    public int HeaderDiagnosticsHeight { get; }

    /// <summary>Quantidade de linhas de diagnóstico que cabem antes da hotbar; pode ser zero.</summary>
    public int VisibleDiagnosticsLineCount { get; }

    /// <summary>Base das notificações de item, logo acima da hotbar.</summary>
    public int PickupNoticeBottom => HotbarBounds.Top - PickupNoticeGap;

    /// <summary>Limite superior para as notificações não encostarem no cabeçalho visível.</summary>
    public int PickupNoticeTopLimit => HeaderTop + Math.Max(HeaderCompactHeight, HeaderDiagnosticsHeight)
        + PickupNoticeGap;

    /// <summary>Quantidade de caixas de item que cabem empilhadas acima da hotbar.</summary>
    public int VisiblePickupNoticeCount => Math.Max(0,
        (PickupNoticeBottom - PickupNoticeTopLimit) / PickupNoticeStackStep);

    /// <summary>Largura máxima da caixa, sem invadir as barras do jogador.</summary>
    public int PickupNoticeMaxWidth => Math.Max(PickupNoticeMinimumWidth,
        Math.Min(LogicalSize.X - EdgeMargin * 2,
            Math.Min(PlayerHealthBounds.Left, PlayerEnergyBounds.Left) - EdgeMargin - PickupNoticeGap));

    public int PickupNoticeMaxTextWidth =>
        PickupNoticeMaxWidth - PickupNoticeTextOffsetX - PickupNoticeRightPadding;

    private DemoHudLayout(Point logicalSize, Rectangle hintStripBounds, SlotGridLayout hotbarLayout,
        Rectangle hotbarBounds, Rectangle playerHealthBounds, Rectangle playerEnergyBounds,
        IReadOnlyList<string> instructionLines, int lineSpacing, int headerLineSpacing,
        int audioOffset, int diagnosticsOffset, int diagnosticsLineSpacing, bool showAudioLine,
        int compactHeight, int diagnosticsHeight, int visibleDiagnosticsLineCount)
    {
        LogicalSize = logicalSize;
        LogicalBounds = new Rectangle(Point.Zero, logicalSize);
        HintStripBounds = hintStripBounds;
        HotbarLayout = hotbarLayout;
        HotbarBounds = hotbarBounds;
        PlayerHealthBounds = playerHealthBounds;
        PlayerEnergyBounds = playerEnergyBounds;
        InstructionLines = instructionLines;
        LineSpacing = lineSpacing;
        HeaderLineSpacing = headerLineSpacing;
        HeaderAudioOffsetY = audioOffset;
        HeaderDiagnosticsOffsetY = diagnosticsOffset;
        HeaderDiagnosticsLineSpacing = diagnosticsLineSpacing;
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

        int hintLineSpacing = ScaledLineSpacing(lineSpacing, HintStripTextScale);
        int hintStripHeight = hintLineSpacing + HintStripTextInsetY * 2;
        var hintStripBounds = new Rectangle(EdgeMargin, EdgeMargin, logicalSize.X - EdgeMargin * 2, hintStripHeight);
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
        (Rectangle playerHealthBounds, Rectangle playerEnergyBounds) =
            CalculatePlayerMeterBounds(logicalSize, hotbarBounds);

        int headerTop = hintStripBounds.Bottom + HeaderGap;
        int headerLineSpacing = ScaledLineSpacing(lineSpacing, HeaderTextScale);
        int instructionsOffset = HeaderTitleOffsetY + headerLineSpacing + HeaderInstructionsGapY;
        int instructionsBottom = instructionsOffset + instructionLines.Count * headerLineSpacing;
        int available = barY - headerTop;

        // O cabeçalho compacto mostra título, instruções e áudio em escala reduzida; o modo de
        // diagnósticos substitui instruções/áudio pelas métricas logo abaixo do título.
        int audioOffset = instructionsBottom;
        int audioBottom = audioOffset + headerLineSpacing;
        bool showAudio = available >= audioBottom + HeaderGap * 2;
        int compactHeight = showAudio ? audioBottom : instructionsBottom;
        int diagnosticsLineSpacing = ScaledLineSpacing(lineSpacing, DiagnosticsTextScale);
        int diagnosticsOffset = HeaderTitleOffsetY + diagnosticsLineSpacing + DiagnosticsTitleGapY;
        int diagnosticsHeight = Math.Min(available,
            diagnosticsOffset + diagnosticsLineCount * diagnosticsLineSpacing + DiagnosticsBottomPadding);
        int visibleDiagnostics = VisibleLines(diagnosticsHeight, diagnosticsOffset,
            diagnosticsLineSpacing, diagnosticsLineCount);

        if (diagnosticsLineCount == 0)
        {
            diagnosticsHeight = compactHeight;
        }

        var headerCompactBounds = new Rectangle(EdgeMargin, headerTop, logicalSize.X - EdgeMargin * 2, compactHeight);
        var headerDiagnosticsBounds = new Rectangle(EdgeMargin, headerTop, logicalSize.X - EdgeMargin * 2,
            diagnosticsHeight);
        if (!InternalFits(logicalSize, hintStripBounds, hotbarBounds, headerCompactBounds,
            headerDiagnosticsBounds, playerHealthBounds, playerEnergyBounds))
        {
            throw new ArgumentOutOfRangeException(nameof(logicalSize),
                "A viewport lógica não comporta a barra de dicas, o cabeçalho, a hotbar e as barras do jogador.");
        }

        return new DemoHudLayout(logicalSize, hintStripBounds, hotbarLayout, hotbarBounds,
            playerHealthBounds, playerEnergyBounds, instructionLines, lineSpacing, headerLineSpacing,
            audioOffset, diagnosticsOffset, diagnosticsLineSpacing, showAudio, compactHeight,
            diagnosticsHeight, visibleDiagnostics);
    }

    private static int ScaledLineSpacing(int lineSpacing, float scale) =>
        Math.Max(1, (int)MathF.Ceiling(lineSpacing * scale));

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
    /// Retângulo do cartão superior de data, estação, clima, horário e ouro no canto direito.
    /// A largura cresce para acomodar a data e o ouro medidos, sem encostar na caixa de clima
    /// nem na moeda; quando o deslocamento vertical o aproxima das barras do jogador, o cartão
    /// recua para a esquerda delas. Não sobrepõe a hotbar na base nem quando deslocado.
    /// </summary>
    public Rectangle GetHudCardBounds(int dateTextWidth, int goldTextWidth, int offsetY = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(dateTextWidth);
        ArgumentOutOfRangeException.ThrowIfNegative(goldTextWidth);
        int dateRequired = HudCardDateX + dateTextWidth + HudCardDateGap
            + HudCardWeatherBoxSize + HudCardWeatherRight;
        int goldRequired = HudCardCoinX + HudCardCoinSize + HudCardGoldGap
            + goldTextWidth + HudCardGoldRight;
        int width = Math.Max(HudCardMinWidth, Math.Max(dateRequired, goldRequired));
        int top = HeaderTop + offsetY;
        int right = LogicalSize.X - EdgeMargin;
        var card = new Rectangle(right - width, top, width, HudCardHeight);
        if (card.Intersects(PlayerHealthBounds) || card.Intersects(PlayerEnergyBounds))
        {
            int meterLeft = Math.Min(PlayerHealthBounds.Left, PlayerEnergyBounds.Left);
            card.X = meterLeft - HudCardMeterGap - width;
        }
        if (!LogicalBounds.Contains(card))
        {
            throw new ArgumentOutOfRangeException(nameof(dateTextWidth),
                "O cartão superior do HUD não cabe na viewport lógica com as dimensões de texto informadas.");
        }
        return card;
    }

    /// <summary>
    /// Identifica sobre qual barra visível do jogador o ponteiro está. A vida só participa quando
    /// está realmente exibida; o vão de 2 px entre as barras não ativa nenhuma leitura.
    /// </summary>
    public PlayerMeterHover HitTestPlayerMeters(Point pointer, bool healthVisible)
    {
        if (healthVisible && PlayerHealthBounds.Contains(pointer))
        {
            return PlayerMeterHover.Health;
        }

        return PlayerEnergyBounds.Contains(pointer) ? PlayerMeterHover.Energy : PlayerMeterHover.None;
    }

    /// <summary>
    /// Retângulo do texto atual/máximo exibido ao pairar sobre uma barra, como no HUD de Stardew
    /// Valley: à esquerda de todas as barras visíveis, próximo ao topo da barra sob o ponteiro e
    /// sempre dentro da margem lógica da tela.
    /// </summary>
    public Rectangle GetPlayerMeterTooltipBounds(PlayerMeterHover hover, bool healthVisible, Point size)
    {
        if (hover is not (PlayerMeterHover.Energy or PlayerMeterHover.Health))
        {
            throw new ArgumentOutOfRangeException(nameof(hover), "É necessário escolher uma barra visível.");
        }

        if (size.X <= 0 || size.Y <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(size), "O texto de leitura precisa de dimensões positivas.");
        }

        Rectangle hoveredBar = hover == PlayerMeterHover.Health
            ? PlayerHealthBounds
            : PlayerEnergyBounds;
        Rectangle leftmostBar = healthVisible || hover == PlayerMeterHover.Health
            ? PlayerHealthBounds
            : PlayerEnergyBounds;
        int minimumX = LogicalBounds.Left + EdgeMargin;
        int maximumX = LogicalBounds.Right - EdgeMargin - size.X;
        int x = Math.Clamp(leftmostBar.Left - PlayerMeterTooltipGap - size.X,
            minimumX, Math.Max(minimumX, maximumX));
        int minimumY = LogicalBounds.Top + EdgeMargin;
        int maximumY = LogicalBounds.Bottom - EdgeMargin - size.Y;
        int y = Math.Clamp(hoveredBar.Top + PlayerMeterTooltipOffsetY,
            minimumY, Math.Max(minimumY, maximumY));
        return new Rectangle(x, y, size.X, size.Y);
    }

    public Point GetHintStripTextPosition() => new(
        HintStripBounds.X + HintStripTextInsetX, HintStripBounds.Y + HintStripTextInsetY);

    /// <summary>Posição do texto do cabeçalho, relativa ao topo do cabeçalho.</summary>
    public Point GetHeaderTextPosition(int offsetY) => new(
        EdgeMargin + HeaderTextInsetX, HeaderTop + offsetY);

    /// <summary>
    /// Retângulo de uma notificação de item; a linha 0 é a mais recente, junto à base.
    /// </summary>
    public Rectangle GetPickupNoticeBounds(int row, int width)
    {
        if (row < 0 || row >= VisiblePickupNoticeCount)
            throw new ArgumentOutOfRangeException(nameof(row));
        if (width < PickupNoticeMinimumWidth || width > PickupNoticeMaxWidth)
            throw new ArgumentOutOfRangeException(nameof(width));
        return new Rectangle(EdgeMargin,
            PickupNoticeBottom - PickupNoticeHeight - row * PickupNoticeStackStep, width,
            PickupNoticeHeight);
    }

    private static (Rectangle Health, Rectangle Energy) CalculatePlayerMeterBounds(
        Point logicalSize, Rectangle hotbar)
    {
        int bottom = logicalSize.Y - EdgeMargin;
        Rectangle energy = CreateEnergyMeterBounds(logicalSize, bottom);
        Rectangle health = CreateHealthMeterBounds(energy);
        if (energy.Intersects(hotbar) || health.Intersects(hotbar))
        {
            bottom = hotbar.Top - EdgeMargin;
            energy = CreateEnergyMeterBounds(logicalSize, bottom);
            health = CreateHealthMeterBounds(energy);
        }

        return (health, energy);
    }

    private static Rectangle CreateEnergyMeterBounds(Point logicalSize, int bottom) => new(
        logicalSize.X - EdgeMargin - PlayerMeterWidth,
        bottom - PlayerEnergyMeterHeight,
        PlayerMeterWidth,
        PlayerEnergyMeterHeight);

    private static Rectangle CreateHealthMeterBounds(Rectangle energy) => new(
        energy.Left - PlayerMeterGap - PlayerMeterWidth,
        energy.Bottom - PlayerHealthMeterHeight,
        PlayerMeterWidth,
        PlayerHealthMeterHeight);

    private static bool InternalFits(Point logicalSize, Rectangle hintStrip, Rectangle hotbar,
        Rectangle headerCompact, Rectangle headerDiagnostics, Rectangle playerHealth, Rectangle playerEnergy) =>
        hintStrip.Left >= 0 && hintStrip.Top >= 0
        && hintStrip.Right <= logicalSize.X && hintStrip.Bottom <= logicalSize.Y
        && headerCompact.Left >= 0 && headerCompact.Top >= 0
        && headerCompact.Right <= logicalSize.X && headerCompact.Bottom <= logicalSize.Y
        && headerDiagnostics.Left >= 0 && headerDiagnostics.Top >= 0
        && headerDiagnostics.Right <= logicalSize.X && headerDiagnostics.Bottom <= logicalSize.Y
        && hotbar.Left >= 0 && hotbar.Top >= 0
        && hotbar.Right <= logicalSize.X && hotbar.Bottom <= logicalSize.Y
        && playerHealth.Left >= 0 && playerHealth.Top >= 0
        && playerHealth.Right <= logicalSize.X && playerHealth.Bottom <= logicalSize.Y
        && playerEnergy.Left >= 0 && playerEnergy.Top >= 0
        && playerEnergy.Right <= logicalSize.X && playerEnergy.Bottom <= logicalSize.Y
        && !hintStrip.Intersects(headerCompact)
        && !hintStrip.Intersects(headerDiagnostics)
        && !hintStrip.Intersects(hotbar)
        && !hintStrip.Intersects(playerHealth)
        && !hintStrip.Intersects(playerEnergy)
        && !headerCompact.Intersects(hotbar)
        && !headerDiagnostics.Intersects(hotbar)
        && !playerHealth.Intersects(hotbar)
        && !playerEnergy.Intersects(hotbar)
        && !playerHealth.Intersects(playerEnergy);
}

internal enum PlayerMeterHover
{
    None,
    Energy,
    Health,
}
