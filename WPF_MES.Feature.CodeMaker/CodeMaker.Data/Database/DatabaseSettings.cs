using System.Text;

namespace CodeMaker.Data.Database;

/// <summary>
/// 数据库连接参数。密码仅保存在本机配置文件中，不会上传到任何位置。
/// </summary>
public sealed class DatabaseSettings
{
    public DatabaseProvider Provider { get; set; } = DatabaseProvider.SqlServer;

    public string Server { get; set; } = "localhost";

    public string Database { get; set; } = string.Empty;

    public string UserId { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public int Port { get; set; } = 1433;

    public string SqliteFile { get; set; } = string.Empty;

    public string OdbcDsn { get; set; } = string.Empty;

    /// <summary>Oracle 连接描述符，例如 10.240.144.17:1521/SAJET。</summary>
    public string OracleDsn { get; set; } = string.Empty;

    public string ExtraParameters { get; set; } = string.Empty;

    public int ConnectionTimeout { get; set; } = 10;

    public string DefaultQuery { get; set; } = "SELECT code AS 条码内容, name AS 显示文本 FROM your_table;";

    public string ValueColumn { get; set; } = string.Empty;

    public string LabelColumn { get; set; } = string.Empty;

    public string BuildConnectionString()
    {
        var builder = new StringBuilder();
        var timeout = Math.Clamp(ConnectionTimeout, 1, 300);

        switch (Provider)
        {
            case DatabaseProvider.SqlServer:
                builder.Append($"Server={Server};Database={Database};");
                if (string.IsNullOrWhiteSpace(UserId))
                    builder.Append("Integrated Security=True;TrustServerCertificate=True;");
                else
                    builder.Append($"User Id={UserId};Password={Password};TrustServerCertificate=True;Encrypt=False;");
                builder.Append($"Connect Timeout={timeout};");
                break;

            case DatabaseProvider.MySql:
                var port = Port > 0 ? Port : 3306;
                builder.Append($"Server={Server};Port={port};Database={Database};Uid={UserId};Pwd={Password};");
                builder.Append($"CharSet=utf8mb4;Connection Timeout={timeout};AllowUserVariables=True;");
                break;

            case DatabaseProvider.SQLite:
                builder.Append($"Data Source={SqliteFile};");
                break;

            case DatabaseProvider.Oracle:
                builder.Append($"User Id={UserId};Password={Password};Data Source={OracleDsn};");
                builder.Append($"Connection Timeout={timeout};Pooling=True;");
                break;

            case DatabaseProvider.Odbc:
                builder.Append($"DSN={OdbcDsn};Uid={UserId};Pwd={Password};");
                break;
        }

        if (!string.IsNullOrWhiteSpace(ExtraParameters))
        {
            var extra = ExtraParameters.Trim().TrimEnd(';');
            builder.Append(extra).Append(';');
        }

        return builder.ToString();
    }
}
