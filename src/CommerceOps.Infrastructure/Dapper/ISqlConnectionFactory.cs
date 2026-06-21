using Microsoft.Data.SqlClient;

namespace CommerceOps.Infrastructure.Dapper;

public interface ISqlConnectionFactory
{
    Task<SqlConnection> OpenConnectionAsync(CancellationToken cancellationToken);
}
