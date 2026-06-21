# Performance Notes

- Product list queries avoid `SELECT *` and include only API read-model fields.
- Indexes match the query shapes used by product reads, import status, outbox polling, and procurement recommendations.
- Dashboard/cache keys should be explicit, for example `product:{productId}`, `dashboard:kpis:{date}`, and `search:products`.
- Cache product read models, not write models.
- Invalidate cache/search after SQL commit through outbox-driven work.
- Batch import writes when feed size grows; avoid one SQL round trip per supplier row.
- Use short TTLs for dashboard aggregates and avoid caching supplier cost in public read models.
