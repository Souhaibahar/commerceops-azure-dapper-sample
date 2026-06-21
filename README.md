# CommerceOps Azure Dapper Sample

A production-style .NET/Azure backend sample for e-commerce catalog imports and procurement forecasting, focused on Dapper, Azure SQL, asynchronous workflows, reliability patterns, and AI-generated code review.

This repository is intentionally small, but the boundaries mirror a production backend:

- Dapper-first SQL access with explicit query ownership
- Azure SQL schema, indexes, seed data, and reviewable SQL
- API endpoints for catalog reads, supplier imports, and procurement forecasts
- Outbox and idempotency patterns for Service Bus-style processing
- Buildable Functions-style orchestration skeleton for long-running imports
- Redis/search and SignalR progress abstractions
- Architecture, reliability, security, performance, and AI-agent review notes

## Current Target Framework

The projects target `net9.0` because this workstation has SDK `9.0.308` installed. The code avoids framework-specific tricks and is ready to retarget to `net10.0` after installing the .NET 10 SDK by changing the project `TargetFramework` values and CI SDK version.

## Architecture

```mermaid
flowchart LR
    admin["Admin or integration client"]
    api["CommerceOps.Api\nMinimal API"]
    sql["Azure SQL\nDapper repositories"]
    outbox["OutboxMessages"]
    bus["Service Bus queues/topics"]
    functions["CommerceOps.Functions\nDurable-style orchestration"]
    redis["Redis / RediSearch"]
    signalr["SignalR progress"]

    admin --> api
    api --> sql
    api --> outbox
    outbox --> bus
    bus --> functions
    functions --> sql
    functions --> redis
    functions --> signalr
    signalr --> admin
```

## API Surface

- `GET /api/products`
- `GET /api/products/{id}`
- `POST /api/imports/supplier-products`
- `GET /api/imports/{importId}/status`
- `POST /api/procurement/run-forecast`
- `GET /api/procurement/recommendations`
- `GET /healthz`

Example import request:

```json
{
  "supplierId": 12,
  "sourceFileName": "supplier-feed-2026-06.csv",
  "correlationId": "demo-import-001",
  "idempotencyKey": "supplier-12-feed-2026-06"
}
```

## Run Locally

Start SQL Server and Redis:

```powershell
docker compose up -d
```

Apply the SQL scripts in order:

```powershell
sqlcmd -S localhost,1433 -U sa -P "CommerceOps!2026" -d master -i database/schema.sql
sqlcmd -S localhost,1433 -U sa -P "CommerceOps!2026" -d CommerceOps -i database/indexes.sql
sqlcmd -S localhost,1433 -U sa -P "CommerceOps!2026" -d CommerceOps -i database/seed.sql
```

Run the API:

```powershell
dotnet run --project src/CommerceOps.Api/CommerceOps.Api.csproj
```

Run tests:

```powershell
dotnet test CommerceOps.sln
```

## Important Design Choices

- API requests do not perform long-running work directly.
- SQL state changes and outgoing integration messages are persisted together.
- Service Bus consumers are designed around idempotency keys.
- Cache and search updates happen after durable state changes.
- Public product DTOs do not expose supplier cost data.
- Import failures are isolated per row where possible.
- Correlation IDs connect API requests, SQL rows, messages, and worker logs.

## Review Notes

The most important documentation files are:

- [docs/architecture.md](docs/architecture.md)
- [docs/reliability-notes.md](docs/reliability-notes.md)
- [docs/ai-agent-review.md](docs/ai-agent-review.md)
- [docs/code-review-checklist.md](docs/code-review-checklist.md)
- [docs/demo-script.md](docs/demo-script.md)
