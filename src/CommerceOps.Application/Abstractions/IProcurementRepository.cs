using CommerceOps.Contracts.Responses;

namespace CommerceOps.Application.Abstractions;

public interface IProcurementRepository
{
    Task<Guid> CreateForecastRunAsync(
        ProcurementForecastRunRecord run,
        OutboxMessageDraft outboxMessage,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<InventorySignal>> GetInventorySignalsAsync(CancellationToken cancellationToken);

    Task SaveRecommendationsAsync(
        Guid forecastRunId,
        IReadOnlyList<ProcurementRecommendationDraft> recommendations,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ProcurementRecommendationResponse>> ListRecommendationsAsync(
        int pageSize,
        CancellationToken cancellationToken);
}

public sealed record ProcurementForecastRunRecord(
    Guid Id,
    DateOnly ForecastDate,
    string Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    string CorrelationId,
    string IdempotencyKey);

public sealed record InventorySignal(
    long ProductId,
    string Sku,
    string ProductName,
    int CurrentOnHand,
    int ReorderPoint,
    decimal DailySalesVelocity,
    int SupplierLeadTimeDays,
    decimal UnitCost);

public sealed record ProcurementRecommendationDraft(
    long ProductId,
    string Sku,
    string ProductName,
    int CurrentOnHand,
    decimal DailySalesVelocity,
    int SupplierLeadTimeDays,
    int RecommendedOrderQuantity,
    decimal EstimatedStockoutDays,
    decimal EstimatedOrderCost,
    DateTimeOffset CreatedAtUtc);
