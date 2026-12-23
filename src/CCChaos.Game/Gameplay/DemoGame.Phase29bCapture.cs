using CCChaos.Engine.Containers;
using CCChaos.Engine.Rendering;
using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>
/// Modo opt-in de evidências visuais da Fase 29-B. Monta remessas reais pelo fluxo de
/// liquidação, sem save pessoal, e grava o modal renderizado pelos passes normais do jogo.
/// </summary>
internal sealed partial class DemoGame
{
    private const int Phase29bCaptureCount = 8;
    private const long Phase29bCaptureDay = 5;

    private readonly string? _phase29bCaptureDirectory;
    private string _phase29bCaptureFileName = "";
    private int _phase29bCaptureIndex = -1;
    private bool _phase29bCapturePending;
    private bool _phase29bCaptureFinished;

    private bool Phase29bCaptureCompleted => _phase29bCaptureFinished;

    private void UpdatePhase29bCapture()
    {
        if (_phase29bCaptureFinished || _phase29bCapturePending) return;
        int next = _phase29bCaptureIndex + 1;
        if (next >= Phase29bCaptureCount) return;
        _phase29bCaptureIndex = next;
        PreparePhase29bCapture(next);
        _phase29bCapturePending = true;
    }

    private void PreparePhase29bCapture(int stage)
    {
        _phase29bCaptureFileName = stage switch
        {
            0 => "01-overview-960x540.png",
            1 => "02-detail-crops-page1-960x540.png",
            2 => "03-detail-crops-page2-960x540.png",
            3 => "04-overview-480x270.png",
            4 => "05-overview-ui150-page2-960x540.png",
            5 => "06-detail-crops-ui150-page2-960x540.png",
            6 => "07-overview-ui75-960x540.png",
            7 => "08-detail-crops-ui75-page1-960x540.png",
            _ => throw new ArgumentOutOfRangeException(nameof(stage)),
        };

        (int width, int height, int scale, ShippingSummaryViewMode view, int categoryPage,
            int detailPage, int selectedCategory, int selectedLine) = stage switch
        {
            0 => (960, 540, 100, ShippingSummaryViewMode.Overview, 0, 0, 0, 0),
            1 => (960, 540, 100, ShippingSummaryViewMode.CategoryDetail, 0, 0, 0, 0),
            2 => (960, 540, 100, ShippingSummaryViewMode.CategoryDetail, 0, 1, 0, 4),
            3 => (480, 270, 100, ShippingSummaryViewMode.Overview, 0, 0, 0, 0),
            4 => (960, 540, 150, ShippingSummaryViewMode.Overview, 1, 0, 4, 0),
            5 => (960, 540, 150, ShippingSummaryViewMode.CategoryDetail, 0, 1, 0, 4),
            6 => (960, 540, 75, ShippingSummaryViewMode.Overview, 0, 0, 0, 0),
            7 => (960, 540, 75, ShippingSummaryViewMode.CategoryDetail, 0, 0, 0, 0),
            _ => throw new ArgumentOutOfRangeException(nameof(stage)),
        };

        if (!_graphics.IsFullScreen)
        {
            _graphics.PreferredBackBufferWidth = width;
            _graphics.PreferredBackBufferHeight = height;
            _graphics.ApplyChanges();
        }
        if (_uiState.UiScalePercent != scale) RebuildUiScale(scale);

        ShippingBin bin = ShippingBin.Create(_farmingAssets!.Items);
        AddStack("apple", 2);
        AddStack("apricot", 3);
        AddStack("banana", 1);
        AddStack("cherry", 2);
        AddStack("cropAProduce", 3);
        AddStack("cropAProduce", 2, CropQuality.Silver);
        AddStack("cropAProduce", 1, CropQuality.Gold);
        AddStack("cropAProduce", 1, CropQuality.Iridium);
        AddStack("cropBProduce", 4);
        AddStack("cropBProduce", 2, CropQuality.Gold);
        AddStack("mango", 1);
        AddStack("orange", 2);
        AddStack("peach", 1);
        AddStack("pomegranate", 1);
        AddStack("cropASeed", 3);
        AddStack("cropBSeed", 2);
        AddStack("fertilizerQualityBasic", 2);
        AddStack("fertilizerSpeedBasic", 1);
        AddStack("fertilizerRetainingQuality", 1);
        AddStack("sprinklerBasic", 1);
        AddStack("sprinklerQuality", 1);
        AddStack("apricotSapling", 1);
        AddStack("cherrySapling", 1);
        AddStack("wood", 5);
        AddStack("stone", 2);
        AddStack("slime", 3);

        Wallet wallet = Wallet.Create(_economyPricing!);
        ShippingSale sale = ShippingBin.SellAll(bin, wallet, _economyPricing!, _farmingAssets.Items,
            Phase29bCaptureDay);
        if (sale.Summary is null)
            throw new InvalidOperationException("A fixture da Fase 29-B não produziu um resumo de remessa.");
        SetCaptureDay(Phase29bCaptureDay);
        _wallet = sale.Wallet;
        RefreshEconomyHud();
        _simulationClock.Pause();
        SetShippingSummary(sale.Summary);

        ShippingSummaryReport report = _shippingSummaryReport
            ?? throw new InvalidOperationException("O relatório da Fase 29-B não foi criado.");
        int cropsIndex = -1;
        for (int index = 0; index < report.Categories.Count; index++)
            if (report.Categories[index].Definition.Id == ShippingCategoryCatalog.Crops) cropsIndex = index;
        if (cropsIndex < 0)
            throw new InvalidOperationException("A fixture da Fase 29-B não contém a categoria de culturas.");

        _shippingSummaryView = view;
        _shippingSummaryCategoryIndex = view == ShippingSummaryViewMode.CategoryDetail ? cropsIndex : 0;
        _shippingSummaryCategoryPage = categoryPage;
        _shippingSummaryDetailPage = detailPage;
        _shippingSummarySelectedCategory = selectedCategory;
        _shippingSummarySelectedLine = selectedLine;
        _shippingSummaryPointer = null;
        EnsureShippingSummaryState(report);

        void AddStack(string itemId, int quantity, CropQuality quality = CropQuality.Normal) =>
            bin.Append(new ItemStack(itemId, quantity, InventoryQuality.ToAttributes(quality)));
    }

    private void CapturePhase29bFrame(SpriteRenderer renderer)
    {
        if (_phase29bCaptureDirectory is null || !_phase29bCapturePending) return;
        string path = Path.Combine(_phase29bCaptureDirectory, _phase29bCaptureFileName);
        using (var stream = new FileStream(path, FileMode.CreateNew))
            renderer.CaptureFrame(stream);
        _phase29bCapturePending = false;
        if (_phase29bCaptureIndex == Phase29bCaptureCount - 1) _phase29bCaptureFinished = true;
    }
}
