using CommerceOps.Application.Abstractions;
using CommerceOps.Application.Imports;
using CommerceOps.Contracts.Common;
using CommerceOps.Contracts.Requests;
using CommerceOps.Contracts.Responses;

namespace CommerceOps.Tests.Unit;

public sealed class ProductImportServiceTests
{
    [Fact]
    public async Task AcceptSupplierImportAsync_persists_run_with_outbox_message()
    {
        var repository = new RecordingImportRunRepository();
        var service = new ProductImportService(
            repository,
            new FixedClock(new DateTimeOffset(2026, 6, 21, 10, 0, 0, TimeSpan.Zero)));

        var response = await service.AcceptSupplierImportAsync(
            new SupplierProductImportRequest(12, "supplier-feed.csv", "demo-import-001", null),
            CancellationToken.None);

        Assert.Equal(ImportRunStatus.Accepted, response.Status);
        Assert.Equal("demo-import-001", response.CorrelationId);
        Assert.NotEqual(Guid.Empty, response.ImportId);
        Assert.NotNull(repository.LastRun);
        Assert.NotNull(repository.LastOutboxMessage);
        Assert.Contains("commerceops.product-import.requested.v1", repository.LastOutboxMessage.MessageType);
        Assert.Contains("demo-import-001", repository.LastOutboxMessage.Payload);
    }

    [Fact]
    public async Task AcceptSupplierImportAsync_reuses_existing_import_for_same_idempotency_key()
    {
        var existingImportId = Guid.Parse("2bdad7a9-3e20-4bd6-a893-c19427d5e98d");
        var repository = new RecordingImportRunRepository(existingImportId);
        var service = new ProductImportService(
            repository,
            new FixedClock(new DateTimeOffset(2026, 6, 21, 10, 0, 0, TimeSpan.Zero)));

        var response = await service.AcceptSupplierImportAsync(
            new SupplierProductImportRequest(12, "supplier-feed.csv", "demo-import-001", "same-feed"),
            CancellationToken.None);

        Assert.Equal(existingImportId, response.ImportId);
    }

    private sealed class FixedClock(DateTimeOffset utcNow) : IDateTimeProvider
    {
        public DateTimeOffset UtcNow => utcNow;
    }

    private sealed class RecordingImportRunRepository(Guid? existingImportId = null) : IImportRunRepository
    {
        public ProductImportRunRecord? LastRun { get; private set; }
        public OutboxMessageDraft? LastOutboxMessage { get; private set; }

        public Task<Guid> CreateAcceptedRunAsync(
            ProductImportRunRecord run,
            OutboxMessageDraft outboxMessage,
            CancellationToken cancellationToken)
        {
            LastRun = run;
            LastOutboxMessage = outboxMessage;
            return Task.FromResult(existingImportId ?? run.Id);
        }

        public Task<ImportStatusResponse?> GetStatusAsync(
            Guid importId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<ImportStatusResponse?>(null);
        }

        public Task UpdateProgressAsync(
            Guid importId,
            string status,
            int totalRows,
            int processedRows,
            int failedRows,
            DateTimeOffset? completedAtUtc,
            CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}
