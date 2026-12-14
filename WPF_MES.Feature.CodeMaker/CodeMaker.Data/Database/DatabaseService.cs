using System.Data.Common;
using System.Diagnostics;

namespace CodeMaker.Data.Database;

/// <summary>
/// 统一的连接测试与查询入口，支持 SQL Server / MySQL / SQLite / ODBC。
/// </summary>
public sealed class DatabaseService
{
    public static DbConnection CreateConnection(DatabaseSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var connectionString = settings.BuildConnectionString();

        return settings.Provider switch
        {
            DatabaseProvider.SqlServer => new Microsoft.Data.SqlClient.SqlConnection(connectionString),
            DatabaseProvider.MySql => new MySqlConnector.MySqlConnection(connectionString),
            DatabaseProvider.SQLite => new Microsoft.Data.Sqlite.SqliteConnection(connectionString),
            DatabaseProvider.Oracle => new Oracle.ManagedDataAccess.Client.OracleConnection(connectionString),
            DatabaseProvider.Odbc => new System.Data.Odbc.OdbcConnection(connectionString),
            _ => throw new ArgumentOutOfRangeException(nameof(settings), "不支持的数据库类型。")
        };
    }

    public async Task<DatabaseConnectionTestResult> TestConnectionAsync(DatabaseSettings settings, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            await using var connection = CreateConnection(settings);
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            string? version = null;
            try { version = connection.ServerVersion; }
            catch (Exception) { /* 某些驱动不提供版本号 */ }
            stopwatch.Stop();
            return new DatabaseConnectionTestResult(true, "连接成功。", stopwatch.Elapsed, version);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            return new DatabaseConnectionTestResult(false, ex.Message, stopwatch.Elapsed);
        }
    }

    public async Task<QueryResult> QueryAsync(DatabaseSettings settings, string sql, int maxRows = 2000, CancellationToken cancellationToken = default)
    {
        ValidateQuery(sql);
        await using var connection = CreateConnection(settings);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.CommandTimeout = Math.Max(10, settings.ConnectionTimeout * 3);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var columns = Enumerable.Range(0, reader.FieldCount)
            .Select(i => reader.GetName(i))
            .ToArray();
        var rows = new List<object?[]>();

        while (rows.Count < maxRows && await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var values = new object?[reader.FieldCount];
            for (var i = 0; i < reader.FieldCount; i++)
                values[i] = await reader.IsDBNullAsync(i, cancellationToken).ConfigureAwait(false) ? null : reader.GetValue(i);
            rows.Add(values);
        }

        return new QueryResult(columns, rows);
    }

    private static void ValidateQuery(string sql)
    {
        if (string.IsNullOrWhiteSpace(sql))
            throw new ArgumentException("查询语句不能为空。", nameof(sql));

        var text = sql.Trim().TrimEnd(';').Trim();
        var isReadonly = text.StartsWith("select", StringComparison.OrdinalIgnoreCase)
                         || text.StartsWith("with", StringComparison.OrdinalIgnoreCase);
        if (!isReadonly)
            throw new InvalidOperationException("出于安全考虑，仅支持 SELECT 或 WITH 开头的查询语句。");
        if (text.Contains(';'))
            throw new InvalidOperationException("一次只能执行一条查询语句。");
    }
}
