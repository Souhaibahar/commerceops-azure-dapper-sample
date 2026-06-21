using CommerceOps.Contracts.Events;
using CommerceOps.Functions.Orchestrators;

namespace CommerceOps.Functions;

public sealed class ProductImportFunctions(ProductImportOrchestrator orchestrator)
{
    public Task HandleProductImportRequestedAsync(
        IntegrationMessageEnvelope<ProductImportRequested> message,
        CancellationToken cancellationToken)
    {
        return orchestrator.RunAsync(message, cancellationToken);
    }
}
