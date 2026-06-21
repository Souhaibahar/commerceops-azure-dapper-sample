namespace CommerceOps.Contracts.Events;

public sealed record IntegrationMessageEnvelope<TPayload>(
    Guid MessageId,
    string CorrelationId,
    string CausationId,
    DateTimeOffset OccurredAtUtc,
    string IdempotencyKey,
    TPayload Payload);
