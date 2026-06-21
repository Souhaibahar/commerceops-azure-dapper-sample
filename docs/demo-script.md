# Demo Script

## 1. Start the API

Run SQL/Redis with Docker Compose, apply SQL scripts, then run the API.

## 2. Create Supplier Import

Call `POST /api/imports/supplier-products`. The API creates an import run and returns `202 Accepted` immediately.

## 3. Review Database State

Check `ProductImportRuns`, `IdempotencyKeys`, and `OutboxMessages`. This shows that the request is persisted before async processing begins.

## 4. Process Import

The Functions project shows the Durable-style import steps: load, validate, upsert, complete, and notify.

## 5. Check Status

Call `GET /api/imports/{importId}/status` to see processed rows, failed rows, and current status.

## 6. Run Procurement Forecast

Call `POST /api/procurement/run-forecast`. The workflow loads inventory and sales velocity signals and creates reorder recommendations.

## 7. Review Architecture Notes

Open `docs/ai-agent-review.md` to discuss production risks a coding agent might miss.
