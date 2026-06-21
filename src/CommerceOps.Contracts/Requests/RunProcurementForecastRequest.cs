namespace CommerceOps.Contracts.Requests;

public sealed record RunProcurementForecastRequest(
    DateOnly? ForecastDate,
    string? CorrelationId,
    string? IdempotencyKey);
