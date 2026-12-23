using CCChaos.Game.Farming;

namespace CCChaos.Game.Economy;

/// <summary>Linha imutável do relatório; preços e totais vêm do snapshot, nunca do catálogo atual.</summary>
internal sealed record ShippingSummaryReportLine(
    string ItemId,
    ItemDefinition? Item,
    CropQuality Quality,
    int Quantity,
    long UnitPrice,
    long TotalPrice,
    string CategoryId);

/// <summary>Categoria não vazia do relatório, com suas linhas e total reconciliado.</summary>
internal sealed record ShippingSummaryCategoryReport(
    ShippingCategoryDefinition Definition,
    IReadOnlyList<ShippingSummaryReportLine> Lines,
    int TotalQuantity,
    long TotalGold);

/// <summary>
/// Projeção somente-leitura de um snapshot liquidado. A construção não recebe preços nem
/// carteira e não recalcula valores: apenas agrupa linhas idênticas e soma os totais persistidos.
/// </summary>
internal sealed record ShippingSummaryReport(
    string SummaryId,
    long ShipmentDate,
    long PresentationDate,
    string SettlementTransactionId,
    ShippingSummaryPresentationState PresentationState,
    long TotalGold,
    long? BalanceBefore,
    long? BalanceAfter,
    long? DirectSaleGold,
    IReadOnlyList<ShippingSummaryCategoryReport> Categories)
{
    public bool IsPending => PresentationState == ShippingSummaryPresentationState.Pending;

    public static ShippingSummaryReport Create(ShippingSummarySaveData summary, ItemCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(summary);
        ArgumentNullException.ThrowIfNull(catalog);
        summary.ValidateStructure();

        var groups = new Dictionary<(string CategoryId, string ItemId, CropQuality Quality, long UnitPrice),
            (ItemDefinition? Item, long Quantity, long TotalPrice, int Sequence)>();
        var sequence = 0;
        foreach (ShippingSummaryLineSaveData line in summary.Items)
        {
            catalog.TryGet(line.ItemId, out ItemDefinition? item);
            string categoryId = line.CategoryId ?? ShippingCategoryCatalog.Classify(item).Id;
            ShippingCategoryDefinition definition = ShippingCategoryCatalog.Resolve(categoryId);
            var key = (definition.Id, line.ItemId, line.Quality, line.UnitPrice);
            if (groups.TryGetValue(key, out var existing))
            {
                try
                {
                    groups[key] = (existing.Item,
                        checked(existing.Quantity + line.Quantity),
                        checked(existing.TotalPrice + line.TotalPrice), existing.Sequence);
                }
                catch (OverflowException)
                {
                    throw new InvalidDataException("O agrupamento do resumo de remessa excede os limites inteiros.");
                }
            }
            else
            {
                groups.Add(key, (item, line.Quantity, line.TotalPrice, sequence++));
            }
        }

        var categoryLines = new Dictionary<string, List<ShippingSummaryReportLine>>(StringComparer.Ordinal);
        var categoryGold = new Dictionary<string, long>(StringComparer.Ordinal);
        var categoryQuantity = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (((string categoryId, string itemId, CropQuality quality, long unitPrice), var value) in groups
                     .OrderBy(pair => ShippingCategoryCatalog.Resolve(pair.Key.CategoryId).Order)
                     .ThenBy(pair => pair.Value.Sequence))
        {
            ShippingCategoryDefinition definition = ShippingCategoryCatalog.Resolve(categoryId);
            int quantity = value.Quantity > int.MaxValue ? int.MaxValue : (int)value.Quantity;
            var reportLine = new ShippingSummaryReportLine(itemId, value.Item, quality, quantity,
                unitPrice, value.TotalPrice, definition.Id);
            if (!categoryLines.TryGetValue(definition.Id, out List<ShippingSummaryReportLine>? lines))
            {
                lines = [];
                categoryLines.Add(definition.Id, lines);
                categoryGold.Add(definition.Id, 0);
                categoryQuantity.Add(definition.Id, 0);
            }
            lines.Add(reportLine);
            try
            {
                categoryGold[definition.Id] = checked(categoryGold[definition.Id] + value.TotalPrice);
                categoryQuantity[definition.Id] = checked(categoryQuantity[definition.Id] + quantity);
            }
            catch (OverflowException)
            {
                throw new InvalidDataException("Os totais do resumo de remessa excedem os limites inteiros.");
            }
        }

        var categories = new List<ShippingSummaryCategoryReport>();
        long grandTotal = 0;
        foreach (ShippingCategoryDefinition definition in ShippingCategoryCatalog.Ordered)
        {
            if (!categoryLines.TryGetValue(definition.Id, out List<ShippingSummaryReportLine>? lines)) continue;
            long total = categoryGold[definition.Id];
            categories.Add(new ShippingSummaryCategoryReport(definition, lines.AsReadOnly(),
                categoryQuantity[definition.Id], total));
            grandTotal = checked(grandTotal + total);
        }
        if (grandTotal != summary.TotalGold)
            throw new InvalidDataException("Os totais por categoria não reconciliam com o total da remessa.");

        return new ShippingSummaryReport(
            summary.ResolveSummaryId(),
            summary.ResolveShipmentDate(),
            summary.ResolvePresentationDate(),
            summary.ResolveSettlementTransactionId(),
            summary.PresentationState,
            summary.TotalGold,
            summary.BalanceBefore,
            summary.BalanceAfter,
            summary.DirectSaleGold,
            categories.AsReadOnly());
    }
}
