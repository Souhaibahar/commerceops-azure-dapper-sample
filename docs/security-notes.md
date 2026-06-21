# Security Notes

- Secrets are not committed. `appsettings.example.json` shows the shape only.
- Supplier cost is not returned from public product endpoints.
- SQL is parameterized through Dapper `CommandDefinition`.
- Public request DTOs are separated from internal procurement and supplier data.
- Correlation IDs help incident review without logging sensitive payloads.
- Authorization is intentionally omitted from the demo API but should be enforced at the admin/integration boundary in production.
