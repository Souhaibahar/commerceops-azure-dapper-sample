# Tradeoffs

## Why Dapper Instead of EF Core?

The target stack emphasizes Dapper over Azure SQL. Dapper keeps SQL explicit, reviewable, and performance-aware. Query ownership stays close to the use case, and indexing assumptions are visible during review.

## Why an Outbox?

The API writes state changes and outgoing messages in one database transaction. This avoids the failure case where SQL commits but the message is never published, or a message is published for data that later rolls back.

## Why Durable-Style Functions?

Product imports are long-running and multi-step. Durable orchestration makes the workflow explicit and recoverable while each activity remains small and testable. This repo uses a buildable skeleton because the Azure Functions SDK is intentionally not required for local review.

## Why Redis Abstractions?

Redis and RediSearch are useful for read models and search, but SQL remains the source of truth. The sample keeps cache/search behind `IProductSearchIndex` so invalidation and sensitive-data rules are reviewable.
