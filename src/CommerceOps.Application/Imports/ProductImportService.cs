using System.Text.Json;
using CommerceOps.Application.Abstractions;
using CommerceOps.Contracts.Common;
using CommerceOps.Contracts.Events;
using CommerceOps.Contracts.Requests;
using CommerceOps.Contracts.Responses;

namespace CommerceOps.Application.Imports;

public sealed class ProductImportService(
    IImportRunRepository importRuns,
    IDateTimeProvider clock)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<ImportAcceptedResponse> AcceptSupplierImportAsync(
        SupplierProductImportRequest request,
        CancellationToken cancellationToken)
    {
        if (request.SupplierId <= 0)
        {
            throw new ArgumentException("SupplierId must be greater than zero.", nameof(request));
        }

        if (string.IsNullOrWhiteSpace(request.SourceFileName))
        {
            throw new ArgumentException("SourceFileName is required.", nameof(request));
        }

        var now = clock.UtcNow;
        var importId = Guid.NewGuid();
        var correlationId = string.IsNullOrWhiteSpace(request.CorrelationId)
            ? importId.ToString("N")
            : request.CorrelationId.Trim();
        var idempotencyKey = string.IsNullOrWhiteSpace(request.IdempotencyKey)
            ? $"supplier:{request.SupplierId}:source:{request.SourceFileName.Trim().ToLowerInvariant()}"
            : request.IdempotencyKey.Trim();

        var run = new ProductImportRunRecord(
            importId,
            request.SupplierId,
            request.SourceFileName.Trim(),
            ImportRunStatus.Accepted,
            TotalRows: 0,
            ProcessedRows: 0,
            FailedRows: 0,
            CreatedAtUtc: now,
            CompletedAtUtc: null,
            CorrelationId: correlationId,
            IdempotencyKey: idempotencyKey);

        var envelope = new IntegrationMessageEnvelope<ProductImportRequested>(
            MessageId: Guid.NewGuid(),
            CorrelationId: correlationId,
            CausationId: "api.imports.supplier-products",
            OccurredAtUtc: now,
            IdempotencyKey: idempotencyKey,
            Payload: new ProductImportRequested(importId, request.SupplierId, request.SourceFileName.Trim()));

        var outboxMessage = new OutboxMessageDraft(
            envelope.MessageId,
            MessageTypes.ProductImportRequested,
            JsonSerializer.Serialize(envelope, JsonOptions),
            now);

        var acceptedImportId = await importRuns.CreateAcceptedRunAsync(
            run,
            outboxMessage,
            cancellationToken);

        return new ImportAcceptedResponse(
            acceptedImportId,
            ImportRunStatus.Accepted,
            correlationId);
    }
}
