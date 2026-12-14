namespace GenerateCore.Cli.Infrastructure;

/// <summary>
/// PostgreSQL 连接串校验：必须包含 HOST / PORT / DATABASE / USER ID / PASSWORD 五个键。
/// </summary>
public static class ConnectionStringValidator
{
    private static readonly string[] RequiredKeys = { "HOST", "PORT", "DATABASE", "USER ID", "PASSWORD" };

    public static bool TryValidate(string connectionString, out string error)
    {
        error = null;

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

        var missing = RequiredKeys.Where(k => !parts.ContainsKey(k) || string.IsNullOrWhiteSpace(parts[k])).ToList();
        if (missing.Count > 0)
        {
            error = $"连接串缺少键：{string.Join(", ", missing)}（需要的格式：PORT=5432;DATABASE=db;HOST=host;USER ID=user;PASSWORD=pwd）";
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