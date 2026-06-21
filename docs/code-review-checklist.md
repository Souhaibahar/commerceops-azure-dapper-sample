# Code Review Checklist

## SQL / Dapper

- No `SELECT *`.
- All queries are parameterized.
- Command timeout is specified.
- `CancellationToken` is propagated.
- Query shape matches index strategy.
- Hidden N+1 query patterns are rejected.
- Transactions cover only the necessary consistency boundary.

## Messaging

- Every message has `messageId`, `correlationId`, `causationId`, and `idempotencyKey`.
- Consumers are idempotent.
- Poison messages go to a dead-letter queue.
- Retries are bounded.
- Validation errors are not retried forever.

## Caching

- Cache is not the source of truth.
- Cache invalidation happens after SQL commit.
- Keys are explicit and documented.
- Sensitive procurement data is not cached in public read models.

## AI-Agent Review

- Generated code is checked for false assumptions.
- Edge cases are reviewed manually.
- Tests do not replace architecture review.
- Plausible-looking code is not accepted without data-flow review.
