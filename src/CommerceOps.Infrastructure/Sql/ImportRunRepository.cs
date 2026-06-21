using CommerceOps.Application.Abstractions;
using CommerceOps.Contracts.Responses;
using CommerceOps.Infrastructure.Dapper;
using Dapper;
using Microsoft.Data.SqlClient;

namespace CommerceOps.Infrastructure.Sql;

public sealed class ImportRunRepository(ISqlConnectionFactory connectionFactory) : IImportRunRepository
{
    public async Task<Guid> CreateAcceptedRunAsync(
        ProductImportRunRecord run,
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
        const string importSql = """
            INSERT INTO dbo.ProductImportRuns
                (Id, SupplierId, SourceFileName, Status, TotalRows, ProcessedRows, FailedRows,
                 CreatedAtUtc, CompletedAtUtc, CorrelationId)
            VALUES
                (@Id, @SupplierId, @SourceFileName, @Status, @TotalRows, @ProcessedRows, @FailedRows,
                 @CreatedAtUtc, @CompletedAtUtc, @CorrelationId);
            """;
        const string outboxSql = """
            INSERT INTO dbo.OutboxMessages
                (Id, MessageType, Payload, Status, CreatedAtUtc, ProcessedAtUtc, RetryCount)
            VALUES
                (@Id, @MessageType, @Payload, 'Pending', @CreatedAtUtc, NULL, 0);
            """;

        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);

        var operation = "supplier-product-import";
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
                    importSql,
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
                "An idempotency key collision occurred but no existing import run could be found.");
        }
    }

    public async Task<ImportStatusResponse?> GetStatusAsync(Guid importId, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT
                Id AS ImportId,
                SupplierId,
                SourceFileName,
                Status,
                TotalRows,
                ProcessedRows,
                FailedRows,
                CorrelationId,
                CreatedAtUtc,
                CompletedAtUtc
            FROM dbo.ProductImportRuns
            WHERE Id = @ImportId;
            """;

        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<ImportStatusResponse>(
            new CommandDefinition(
                sql,
                new { ImportId = importId },
                commandTimeout: 30,
                cancellationToken: cancellationToken));
    }

    public async Task UpdateProgressAsync(
        Guid importId,
        string status,
        int totalRows,
        int processedRows,
        int failedRows,
        DateTimeOffset? completedAtUtc,
        CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.ProductImportRuns
            SET Status = @Status,
                TotalRows = @TotalRows,
                ProcessedRows = @ProcessedRows,
                FailedRows = @FailedRows,
                CompletedAtUtc = @CompletedAtUtc
            WHERE Id = @ImportId;
            """;

        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new
                {
                    ImportId = importId,
                    Status = status,
                    TotalRows = totalRows,
                    ProcessedRows = processedRows,
                    FailedRows = failedRows,
                    CompletedAtUtc = completedAtUtc
                },
                commandTimeout: 30,
                cancellationToken: cancellationToken));
    }

    private static bool IsUniqueConstraintViolation(SqlException exception)
    {
        return exception.Number is 2601 or 2627;
    }
}
