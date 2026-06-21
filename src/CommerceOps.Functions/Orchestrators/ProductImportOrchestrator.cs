using CommerceOps.Contracts.Events;
using CommerceOps.Functions.Activities;

namespace CommerceOps.Functions.Orchestrators;

public sealed class ProductImportOrchestrator(ProductImportActivities activities)
{
    public async Task RunAsync(
        IntegrationMessageEnvelope<ProductImportRequested> message,
        CancellationToken cancellationToken)
    {
        var rows = await activities.LoadImportBatchAsync(message.Payload, cancellationToken);
        var validation = await activities.ValidateProductRowsAsync(rows, cancellationToken);
        await activities.UpsertProductsAsync(rows, cancellationToken);
        await activities.CompleteImportAsync(message, validation, cancellationToken);
    }
}
