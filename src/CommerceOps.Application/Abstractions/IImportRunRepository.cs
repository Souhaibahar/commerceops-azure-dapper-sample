using CommerceOps.Contracts.Responses;

namespace CommerceOps.Application.Abstractions;

public interface IImportRunRepository
{
    Task<Guid> CreateAcceptedRunAsync(
        ProductImportRunRecord run,
        OutboxMessageDraft outboxMessage,
        CancellationToken cancellationToken);

    Task<ImportStatusResponse?> GetStatusAsync(Guid importId, CancellationToken cancellationToken);

    Task UpdateProgressAsync(
        Guid importId,
        string status,
        int totalRows,
        int processedRows,
        int failedRows,
        DateTimeOffset? completedAtUtc,
        CancellationToken cancellationToken);
}

public sealed record ProductImportRunRecord(
    Guid Id,
    long SupplierId,
    string SourceFileName,
    string Status,
    int TotalRows,
    int ProcessedRows,
    int FailedRows,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    string CorrelationId,
    string IdempotencyKey);
