namespace CommerceOps.Contracts.Responses;

public sealed record ImportStatusResponse(
    Guid ImportId,
    long SupplierId,
    string SourceFileName,
    string Status,
    int TotalRows,
    int ProcessedRows,
    int FailedRows,
    string CorrelationId,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? CompletedAtUtc);
