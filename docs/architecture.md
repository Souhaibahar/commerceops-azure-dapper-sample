# Architecture

CommerceOps models a small e-commerce operations backend. The API accepts short user-facing requests, persists durable state in SQL, and records outgoing work in an outbox table. A publisher would move outbox messages to Service Bus. Function workers then process long-running product imports or procurement forecasts.

## Boundaries

- `CommerceOps.Api`: HTTP entry point and dependency composition.
- `CommerceOps.Contracts`: request, response, and event DTOs shared across processes.
- `CommerceOps.Application`: use cases, validation, orchestration-independent business logic.
- `CommerceOps.Infrastructure`: Dapper repositories, SQL connection factory, cache/search adapters.
- `CommerceOps.Functions`: buildable worker/orchestrator skeleton that maps to Azure Functions and Durable Functions.

## Import Flow

1. API receives `POST /api/imports/supplier-products`.
2. Application validates the request and creates an idempotency key.
3. SQL transaction inserts `ProductImportRuns`, `IdempotencyKeys`, and `OutboxMessages`.
4. Outbox publisher sends `product-import-requested` to Service Bus.
5. Worker starts a Durable-style import workflow.
6. Activities validate rows, upsert products, update offers, refresh cache/search, and notify progress.
7. Status remains queryable through `GET /api/imports/{importId}/status`.

## Procurement Flow

1. API receives `POST /api/procurement/run-forecast`.
2. SQL transaction inserts `ProcurementForecastRuns`, `IdempotencyKeys`, and an outbox message.
3. Worker loads inventory and sales velocity signals with explicit Dapper SQL.
4. Application calculator generates reorder recommendations.
5. Recommendations are saved for dashboard/API reads.
