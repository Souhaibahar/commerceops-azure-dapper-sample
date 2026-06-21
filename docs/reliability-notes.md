# Reliability Notes

## Idempotency

Import and forecast requests include an idempotency key. The SQL repository checks `dbo.IdempotencyKeys` before creating new work and stores the accepted resource ID. Replayed API requests or redelivered messages should converge on the same resource instead of duplicating side effects.

## Outbox

The API does not publish directly to Service Bus. It writes durable state and `dbo.OutboxMessages` in the same transaction. A publisher can later send pending messages and mark them processed. This avoids the split-brain failure case where SQL commits but the message is lost, or a message is published for work that later rolls back.

## Retries and Dead Letters

Transient infrastructure failures should retry with a bounded policy. Validation failures should be stored on `ProductImportItems` and should not poison the full batch. Repeated message failures should move to a dead-letter queue with correlation ID, message ID, and idempotency key intact.

## Progress

The import status endpoint reads SQL as source of truth. SignalR-style notifications are an optimization for live dashboards, not the durable status record.
