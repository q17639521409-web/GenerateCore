namespace GenerateCore.Cli.Infrastructure;

/// <summary>
/// 连接串校验。按数据库类型分别校验：
/// PostgreSQL 需要 HOST / PORT / DATABASE / USER ID / PASSWORD；SQLite 只需要 DataSource。
/// </summary>
public static class ConnectionStringValidator
{
    private static readonly string[] PostgresKeys = { "HOST", "PORT", "DATABASE", "USER ID", "PASSWORD" };

    /// <summary>数据库类型取值：postgres / 4，sqlite / 2。</summary>
    public static bool TryNormalizeDbType(string dbType, out int dbTypeCode, out string error)
    {
        error = null;
        dbTypeCode = 4; // PostgreSQL

        if (string.IsNullOrWhiteSpace(dbType))
        {
            return true;
        }

        switch (dbType.Trim().ToLowerInvariant())
        {
            case "postgres":
            case "postgresql":
            case "pg":
            case "4":
                dbTypeCode = 4;
                return true;
            case "sqlite":
            case "2":
                dbTypeCode = 2;
                return true;
            default:
                error = $"不支持的数据库类型：{dbType}（当前支持 postgres / sqlite）";
                return false;
        }
    }

    public static bool TryValidate(string connectionString, string dbType, out string error)
    {
        error = null;

        if (!TryNormalizeDbType(dbType, out var dbTypeCode, out error))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            error = "连接串不能为空";
            return false;
        }

        var parts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var segment in connectionString.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var index = segment.IndexOf('=');
            if (index <= 0)
            {
                continue;
            }

            var key = segment[..index].Trim();
            var value = segment[(index + 1)..].Trim();
            parts[key] = value;
        }

        if (dbTypeCode == 2)
        {
            // SQLite：只认 DataSource（或 Filename），数据库文件路径由框架 SqlSugar 直接打开
            var hasDataSource = parts.ContainsKey("DataSource")
                                || parts.ContainsKey("Data Source")
                                || parts.ContainsKey("Filename");
            if (!hasDataSource)
            {
                error = "SQLite 连接串需要 DataSource，例如：DataSource=app.db";
                return false;
            }

            return true;
        }

        var missing = PostgresKeys.Where(k => !parts.ContainsKey(k) || string.IsNullOrWhiteSpace(parts[k])).ToList();
        if (missing.Count > 0)
        {
            error = $"PostgreSQL 连接串缺少键：{string.Join(", ", missing)}（格式：PORT=5432;DATABASE=db;HOST=host;USER ID=user;PASSWORD=pwd）";
            return false;
        }

        if (!int.TryParse(parts["PORT"], out var port) || port < 1 || port > 65535)
        {
            error = $"PORT 取值非法：{parts["PORT"]}（应为 1-65535）";
            return false;
        }

        return true;
    }
}