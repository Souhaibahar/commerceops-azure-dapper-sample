using CommerceOps.Application.Abstractions;
using CommerceOps.Contracts.Responses;
using CommerceOps.Infrastructure.Dapper;
using Dapper;

namespace CommerceOps.Infrastructure.Sql;

public sealed class ProductRepository(ISqlConnectionFactory connectionFactory) : IProductRepository
{
    public async Task<IReadOnlyList<ProductListItem>> ListAsync(
        int pageSize,
        string? continuationToken,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT TOP (@PageSize)
                p.Id,
                p.Sku,
                p.Name,
                p.Brand,
                p.Status,
                p.CurrentPrice,
                COALESCE(inv.QuantityOnHand, 0) AS AvailableQuantity,
                p.UpdatedAtUtc
            FROM dbo.Products p
            OUTER APPLY
            (
                SELECT TOP (1) i.QuantityOnHand
                FROM dbo.InventorySnapshots i
                WHERE i.ProductId = p.Id
                ORDER BY i.SnapshotAtUtc DESC
            ) inv
            WHERE (@ContinuationToken IS NULL OR p.Sku > @ContinuationToken)
            ORDER BY p.Sku;
            """;

        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);

        var rows = await connection.QueryAsync<ProductListItem>(
            new CommandDefinition(
                sql,
                new { PageSize = pageSize, ContinuationToken = continuationToken },
                commandTimeout: 30,
                cancellationToken: cancellationToken));

        return rows.AsList();
    }

    public async Task<ProductDetails?> GetByIdAsync(long productId, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT
                p.Id,
                p.Sku,
                p.Name,
                p.Brand,
                p.Description,
                p.Status,
                p.CurrentPrice,
                COALESCE(inv.QuantityOnHand, 0) AS AvailableQuantity,
                p.UpdatedAtUtc
            FROM dbo.Products p
            OUTER APPLY
            (
                SELECT TOP (1) i.QuantityOnHand
                FROM dbo.InventorySnapshots i
                WHERE i.ProductId = p.Id
                ORDER BY i.SnapshotAtUtc DESC
            ) inv
            WHERE p.Id = @ProductId;
            """;

        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<ProductDetails>(
            new CommandDefinition(
                sql,
                new { ProductId = productId },
                commandTimeout: 30,
                cancellationToken: cancellationToken));
    }
}
