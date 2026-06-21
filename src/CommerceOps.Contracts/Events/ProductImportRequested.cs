namespace CommerceOps.Contracts.Events;

public sealed record ProductImportRequested(
    Guid ImportId,
    long SupplierId,
    string SourceFileName);
