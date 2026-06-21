using CommerceOps.Application.Abstractions;
using CommerceOps.Contracts.Responses;
using CommerceOps.Infrastructure.Dapper;
using Dapper;
using Microsoft.Data.SqlClient;

namespace CommerceOps.Infrastructure.Sql;

public sealed class ProcurementRepository(ISqlConnectionFactory connectionFactory) : IProcurementRepository
{
    public async Task<Guid> CreateForecastRunAsync(
        ProcurementForecastRunRecord run,
        OutboxMessageDraft outboxMessage,
        CancellationToken cancellationToken)
    {
        const string existingSql = """
            SELECT ResourceId
            FROM dbo.IdempotencyKeys
            WHERE OperationName = @OperationName
              AND IdempotencyKey = @IdempotencyKey;
            """;
        const string idempotencySql = """
            INSERT INTO dbo.IdempotencyKeys
                (OperationName, IdempotencyKey, ResourceId, CreatedAtUtc)
            VALUES
                (@OperationName, @IdempotencyKey, @ResourceId, @CreatedAtUtc);
            """;
        const string runSql = """
            INSERT INTO dbo.ProcurementForecastRuns
                (Id, ForecastDate, Status, CreatedAtUtc, CompletedAtUtc, CorrelationId)
            VALUES
                (@Id, @ForecastDate, @Status, @CreatedAtUtc, @CompletedAtUtc, @CorrelationId);
            """;
        const string outboxSql = """
            INSERT INTO dbo.OutboxMessages
                (Id, MessageType, Payload, Status, CreatedAtUtc, ProcessedAtUtc, RetryCount)
            VALUES
                (@Id, @MessageType, @Payload, 'Pending', @CreatedAtUtc, NULL, 0);
            """;

        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);

        var operation = "procurement-forecast";
        var existingId = await connection.QuerySingleOrDefaultAsync<Guid?>(
            new CommandDefinition(
                existingSql,
                new { OperationName = operation, run.IdempotencyKey },
                commandTimeout: 30,
                cancellationToken: cancellationToken));

        if (existingId is not null)
        {
            return existingId.Value;
        }

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            await connection.ExecuteAsync(
                new CommandDefinition(
                    idempotencySql,
                    new
                    {
                        OperationName = operation,
                        run.IdempotencyKey,
                        ResourceId = run.Id,
                        run.CreatedAtUtc
                    },
                    transaction,
                    commandTimeout: 30,
                    cancellationToken: cancellationToken));

            await connection.ExecuteAsync(
                new CommandDefinition(
                    runSql,
                    run,
                    transaction,
                    commandTimeout: 30,
                    cancellationToken: cancellationToken));

            await connection.ExecuteAsync(
                new CommandDefinition(
                    outboxSql,
                    outboxMessage,
                    transaction,
                    commandTimeout: 30,
                    cancellationToken: cancellationToken));

            await transaction.CommitAsync(cancellationToken);
            return run.Id;
        }
        catch (SqlException ex) when (IsUniqueConstraintViolation(ex))
        {
            await transaction.RollbackAsync(CancellationToken.None);

            existingId = await connection.QuerySingleOrDefaultAsync<Guid?>(
                new CommandDefinition(
                    existingSql,
                    new { OperationName = operation, run.IdempotencyKey },
                    commandTimeout: 30,
                    cancellationToken: cancellationToken));

            return existingId ?? throw new InvalidOperationException(
                "An idempotency key collision occurred but no existing forecast run could be found.");
        }
    }

    public async Task<IReadOnlyList<InventorySignal>> GetInventorySignalsAsync(CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT
                p.Id AS ProductId,
                p.Sku,
                p.Name AS ProductName,
                COALESCE(inv.QuantityOnHand, 0) AS CurrentOnHand,
                p.ReorderPoint,
                COALESCE(velocity.DailySalesVelocity, 0) AS DailySalesVelocity,
                COALESCE(offer.LeadTimeDays, 7) AS SupplierLeadTimeDays,
                COALESCE(offer.UnitCost, 0) AS UnitCost
            FROM dbo.Products p
            OUTER APPLY
            (
                SELECT TOP (1) i.QuantityOnHand
                FROM dbo.InventorySnapshots i
                WHERE i.ProductId = p.Id
                ORDER BY i.SnapshotAtUtc DESC
            ) inv
            OUTER APPLY
            (
                SELECT TOP (1)
                    so.LeadTimeDays,
                    so.UnitCost
                FROM dbo.SupplierOffers so
                WHERE so.ProductId = p.Id
                  AND so.IsPreferred = 1
                ORDER BY so.UpdatedAtUtc DESC
            ) offer
            OUTER APPLY
            (
                SELECT AVG(CAST(s.QuantitySold AS decimal(18, 4))) AS DailySalesVelocity
                FROM dbo.SalesVelocitySnapshots s
                WHERE s.ProductId = p.Id
                  AND s.SnapshotDate >= DATEADD(day, -14, CONVERT(date, SYSUTCDATETIME()))
            ) velocity
            WHERE p.Status = 'Active';
            """;

        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);

        var rows = await connection.QueryAsync<InventorySignal>(
            new CommandDefinition(
                sql,
                commandTimeout: 45,
                cancellationToken: cancellationToken));

        return rows.AsList();
    }

    public async Task SaveRecommendationsAsync(
        Guid forecastRunId,
        IReadOnlyList<ProcurementRecommendationDraft> recommendations,
        CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO dbo.ProcurementRecommendations
                (Id, ForecastRunId, ProductId, Sku, ProductName, CurrentOnHand, DailySalesVelocity,
                 SupplierLeadTimeDays, RecommendedOrderQuantity, EstimatedStockoutDays,
                 EstimatedOrderCost, CreatedAtUtc)
            VALUES
                (@Id, @ForecastRunId, @ProductId, @Sku, @ProductName, @CurrentOnHand, @DailySalesVelocity,
                 @SupplierLeadTimeDays, @RecommendedOrderQuantity, @EstimatedStockoutDays,
                 @EstimatedOrderCost, @CreatedAtUtc);
            """;
        const string runSql = """
            UPDATE dbo.ProcurementForecastRuns
            SET Status = 'Completed',
                CompletedAtUtc = SYSUTCDATETIME()
            WHERE Id = @ForecastRunId;
            """;

        var rows = recommendations.Select(recommendation => new
        {
            Id = Guid.NewGuid(),
            ForecastRunId = forecastRunId,
            recommendation.ProductId,
            recommendation.Sku,
            recommendation.ProductName,
            recommendation.CurrentOnHand,
            recommendation.DailySalesVelocity,
            recommendation.SupplierLeadTimeDays,
            recommendation.RecommendedOrderQuantity,
            recommendation.EstimatedStockoutDays,
            recommendation.EstimatedOrderCost,
            recommendation.CreatedAtUtc
        });

        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        if (recommendations.Count > 0)
        {
            await connection.ExecuteAsync(
                new CommandDefinition(sql, rows, transaction, commandTimeout: 45, cancellationToken: cancellationToken));
        }

        await connection.ExecuteAsync(
            new CommandDefinition(runSql, new { ForecastRunId = forecastRunId }, transaction, commandTimeout: 30, cancellationToken: cancellationToken));

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ProcurementRecommendationResponse>> ListRecommendationsAsync(
        int pageSize,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT TOP (@PageSize)
                Id AS RecommendationId,
                ProductId,
                Sku,
                ProductName,
                CurrentOnHand,
                DailySalesVelocity,
                SupplierLeadTimeDays,
                RecommendedOrderQuantity,
                EstimatedStockoutDays,
                CreatedAtUtc
            FROM dbo.ProcurementRecommendations
            ORDER BY EstimatedStockoutDays ASC, CreatedAtUtc DESC;
            """;

        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);

        var rows = await connection.QueryAsync<ProcurementRecommendationResponse>(
            new CommandDefinition(
                sql,
                new { PageSize = pageSize },
                commandTimeout: 30,
                cancellationToken: cancellationToken));

        return rows.AsList();
    }

    private static bool IsUniqueConstraintViolation(SqlException exception)
    {
        return exception.Number is 2601 or 2627;
    }
}
