# Review of AI-Generated Implementation: Risks Found and Corrections Made

This sample includes the review notes I would apply when using coding agents such as Codex or Claude Code. The goal is not only to generate code quickly, but to verify whether the generated implementation is correct for production.

## Issues I Would Reject

### Missing Idempotency on Message Consumers

Problem: Generated workers often process every Service Bus delivery as new work. If Azure redelivers a message, the same import or forecast can run twice.

Correction: Every command/event carries an idempotency key. SQL stores accepted keys in `dbo.IdempotencyKeys` and returns the existing resource ID on replay.

### Cache Invalidation Before Commit

Problem: Generated code can refresh Redis before the SQL transaction commits. If SQL rolls back, cache can expose data that does not exist.

Correction: Cache/search refresh belongs after durable state changes, normally through outbox-driven work.

### Unbounded Retries

Problem: Generated workers may retry validation errors forever.

Correction: Transient failures get bounded retries. Validation failures are recorded per row in `ProductImportItems`.

### Data Exposure

Problem: Generated product DTOs sometimes include supplier cost.

Correction: Public product read models exclude supplier cost. Procurement/internal models are separate.

### Inefficient SQL

Problem: Generated import code can perform one query per row.

Correction: Dapper queries are explicit and reviewable. Batch/set-based import operations should be used where data volume requires it.

### Missing Correlation IDs

Problem: Logs cannot connect API requests, messages, workflows, and SQL updates.

Correction: Requests and messages carry `correlationId`, `causationId`, `messageId`, and `idempotencyKey`.

### Ignored Cancellation Tokens

Problem: Generated code often accepts cancellation tokens but does not pass them to SQL calls.

Correction: API handlers, services, repositories, and Dapper `CommandDefinition` calls propagate `CancellationToken`.
