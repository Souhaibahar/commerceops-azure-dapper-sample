using CommerceOps.Application.Abstractions;
using CommerceOps.Contracts.Common;
using CommerceOps.Contracts.Events;

namespace CommerceOps.Functions.Activities;

public sealed class ProductImportActivities(
    IImportRunRepository importRuns,
    IProgressNotifier progressNotifier)
{
    public async Task<IReadOnlyList<SupplierProductRow>> LoadImportBatchAsync(
        ProductImportRequested request,
        CancellationToken cancellationToken)
    {
        await importRuns.UpdateProgressAsync(
            request.ImportId,
            ImportRunStatus.Processing,
            totalRows: 3,
            processedRows: 0,
            failedRows: 0,
            completedAtUtc: null,
            cancellationToken);

        return
        [
            new SupplierProductRow("SKU-100", "Travel Backpack", "Northwind", 74.95m, 42),
            new SupplierProductRow("SKU-200", "Insulated Bottle", "Contoso", 21.50m, 200),
            new SupplierProductRow("SKU-300", "Laptop Sleeve", "Fabrikam", 32.00m, 81)
        ];
    }

    public Task<ValidationSummary> ValidateProductRowsAsync(
        IReadOnlyList<SupplierProductRow> rows,
        CancellationToken cancellationToken)
    {
        var failedRows = rows.Count(row =>
            string.IsNullOrWhiteSpace(row.Sku)
            || string.IsNullOrWhiteSpace(row.Name)
            || row.Price <= 0);

        return Task.FromResult(new ValidationSummary(rows.Count, failedRows));
    }

    public Task UpsertProductsAsync(
        IReadOnlyList<SupplierProductRow> rows,
        CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public async Task CompleteImportAsync(
        IntegrationMessageEnvelope<ProductImportRequested> message,
        ValidationSummary validation,
        CancellationToken cancellationToken)
    {
        var status = validation.FailedRows == validation.TotalRows
            ? ImportRunStatus.Failed
            : ImportRunStatus.Completed;

        await importRuns.UpdateProgressAsync(
            message.Payload.ImportId,
            status,
            validation.TotalRows,
            processedRows: validation.TotalRows - validation.FailedRows,
            validation.FailedRows,
            DateTimeOffset.UtcNow,
            cancellationToken);

        await progressNotifier.NotifyImportProgressAsync(
            new ImportProgressUpdate(
                message.Payload.ImportId,
                status,
                validation.TotalRows,
                validation.TotalRows - validation.FailedRows,
                validation.FailedRows,
                message.CorrelationId),
            cancellationToken);
    }
}

public sealed record SupplierProductRow(
    string Sku,
    string Name,
    string Brand,
    decimal Price,
    int QuantityOnHand);

public sealed record ValidationSummary(int TotalRows, int FailedRows);
