namespace CommerceOps.Application.Abstractions;

public interface IProgressNotifier
{
    Task NotifyImportProgressAsync(ImportProgressUpdate update, CancellationToken cancellationToken);
}

public sealed record ImportProgressUpdate(
    Guid ImportId,
    string Status,
    int TotalRows,
    int ProcessedRows,
    int FailedRows,
    string CorrelationId);
