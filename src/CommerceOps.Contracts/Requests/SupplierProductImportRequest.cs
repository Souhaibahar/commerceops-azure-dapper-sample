namespace CommerceOps.Contracts.Requests;

public sealed record SupplierProductImportRequest(
    long SupplierId,
    string SourceFileName,
    string? CorrelationId,
    string? IdempotencyKey);
