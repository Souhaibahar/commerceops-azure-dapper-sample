namespace CommerceOps.Contracts.Responses;

public sealed record ProcurementRunAcceptedResponse(
    Guid ForecastRunId,
    string Status,
    string CorrelationId);
