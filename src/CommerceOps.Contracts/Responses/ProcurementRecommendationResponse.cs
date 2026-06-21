namespace CommerceOps.Contracts.Responses;

public sealed record ProcurementRecommendationResponse(
    Guid RecommendationId,
    long ProductId,
    string Sku,
    string ProductName,
    int CurrentOnHand,
    decimal DailySalesVelocity,
    int SupplierLeadTimeDays,
    int RecommendedOrderQuantity,
    decimal EstimatedStockoutDays,
    DateTimeOffset CreatedAtUtc);
