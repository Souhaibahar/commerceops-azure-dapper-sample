namespace CommerceOps.Contracts.Events;

public sealed record ProcurementForecastRequested(
    Guid ForecastRunId,
    DateOnly ForecastDate);
