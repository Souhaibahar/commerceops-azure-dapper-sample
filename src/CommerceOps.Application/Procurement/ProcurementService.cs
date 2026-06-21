using System.Text.Json;
using CommerceOps.Application.Abstractions;
using CommerceOps.Contracts.Common;
using CommerceOps.Contracts.Events;
using CommerceOps.Contracts.Requests;
using CommerceOps.Contracts.Responses;

namespace CommerceOps.Application.Procurement;

public sealed class ProcurementService(
    IProcurementRepository procurement,
    IDateTimeProvider clock)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<ProcurementRunAcceptedResponse> RequestForecastAsync(
        RunProcurementForecastRequest request,
        CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var runId = Guid.NewGuid();
        var forecastDate = request.ForecastDate ?? DateOnly.FromDateTime(now.UtcDateTime);
        var correlationId = string.IsNullOrWhiteSpace(request.CorrelationId)
            ? runId.ToString("N")
            : request.CorrelationId.Trim();
        var idempotencyKey = string.IsNullOrWhiteSpace(request.IdempotencyKey)
            ? $"procurement-forecast:{forecastDate:yyyy-MM-dd}"
            : request.IdempotencyKey.Trim();

        var run = new ProcurementForecastRunRecord(
            runId,
            forecastDate,
            ImportRunStatus.Accepted,
            now,
            CompletedAtUtc: null,
            correlationId,
            idempotencyKey);

        var envelope = new IntegrationMessageEnvelope<ProcurementForecastRequested>(
            MessageId: Guid.NewGuid(),
            CorrelationId: correlationId,
            CausationId: "api.procurement.run-forecast",
            OccurredAtUtc: now,
            IdempotencyKey: idempotencyKey,
            Payload: new ProcurementForecastRequested(runId, forecastDate));

        var outboxMessage = new OutboxMessageDraft(
            envelope.MessageId,
            MessageTypes.ProcurementForecastRequested,
            JsonSerializer.Serialize(envelope, JsonOptions),
            now);

        var acceptedRunId = await procurement.CreateForecastRunAsync(
            run,
            outboxMessage,
            cancellationToken);

        return new ProcurementRunAcceptedResponse(
            acceptedRunId,
            ImportRunStatus.Accepted,
            correlationId);
    }

    public async Task<int> GenerateRecommendationsAsync(
        Guid forecastRunId,
        CancellationToken cancellationToken)
    {
        var signals = await procurement.GetInventorySignalsAsync(cancellationToken);
        var recommendations = ProcurementCalculator.Calculate(signals, clock.UtcNow);
        await procurement.SaveRecommendationsAsync(forecastRunId, recommendations, cancellationToken);
        return recommendations.Count;
    }

    public Task<IReadOnlyList<ProcurementRecommendationResponse>> ListRecommendationsAsync(
        int pageSize,
        CancellationToken cancellationToken)
    {
        return procurement.ListRecommendationsAsync(Math.Clamp(pageSize, 1, 100), cancellationToken);
    }
}
