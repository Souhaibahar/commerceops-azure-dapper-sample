using CommerceOps.Application.Abstractions;

namespace CommerceOps.Application.Procurement;

public static class ProcurementCalculator
{
    public static IReadOnlyList<ProcurementRecommendationDraft> Calculate(
        IReadOnlyList<InventorySignal> signals,
        DateTimeOffset createdAtUtc)
    {
        return signals
            .Where(ShouldReorder)
            .Select(signal =>
            {
                var coverDays = signal.DailySalesVelocity <= 0
                    ? 999m
                    : signal.CurrentOnHand / signal.DailySalesVelocity;
                var targetCoverDays = signal.SupplierLeadTimeDays + 14;
                var targetQuantity = Math.Ceiling(signal.DailySalesVelocity * targetCoverDays);
                var recommendedQuantity = Math.Max(
                    signal.ReorderPoint - signal.CurrentOnHand,
                    (int)targetQuantity - signal.CurrentOnHand);

                return new ProcurementRecommendationDraft(
                    signal.ProductId,
                    signal.Sku,
                    signal.ProductName,
                    signal.CurrentOnHand,
                    signal.DailySalesVelocity,
                    signal.SupplierLeadTimeDays,
                    RecommendedOrderQuantity: Math.Max(recommendedQuantity, 1),
                    EstimatedStockoutDays: Math.Round(coverDays, 2),
                    EstimatedOrderCost: Math.Round(Math.Max(recommendedQuantity, 1) * signal.UnitCost, 2),
                    CreatedAtUtc: createdAtUtc);
            })
            .OrderBy(recommendation => recommendation.EstimatedStockoutDays)
            .ThenBy(recommendation => recommendation.Sku, StringComparer.Ordinal)
            .ToArray();
    }

    private static bool ShouldReorder(InventorySignal signal)
    {
        if (signal.DailySalesVelocity <= 0)
        {
            return signal.CurrentOnHand <= signal.ReorderPoint;
        }

        var daysUntilStockout = signal.CurrentOnHand / signal.DailySalesVelocity;
        return signal.CurrentOnHand <= signal.ReorderPoint
            || daysUntilStockout <= signal.SupplierLeadTimeDays + 7;
    }
}
