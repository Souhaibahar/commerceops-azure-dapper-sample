namespace CommerceOps.Application.Abstractions;

public interface IOutboxMessageStore
{
    Task MarkProcessedAsync(Guid messageId, CancellationToken cancellationToken);
}

public sealed record OutboxMessageDraft(
    Guid Id,
    string MessageType,
    string Payload,
    DateTimeOffset CreatedAtUtc);
