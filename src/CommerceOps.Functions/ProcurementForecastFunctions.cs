using CommerceOps.Application.Procurement;
using CommerceOps.Contracts.Events;

namespace CommerceOps.Functions;

public sealed class ProcurementForecastFunctions(ProcurementService procurement)
{
    public Task<int> HandleProcurementForecastRequestedAsync(
        IntegrationMessageEnvelope<ProcurementForecastRequested> message,
        CancellationToken cancellationToken)
    {
        return procurement.GenerateRecommendationsAsync(
            message.Payload.ForecastRunId,
            cancellationToken);
    }
}
