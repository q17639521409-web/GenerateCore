namespace GenerateCore.Cli.Infrastructure;

/// <summary>
/// 生成实体四件套所需的模型（供 Scriban 模板使用，模板里按 snake_case 访问）。
/// </summary>
public sealed class EntitySpec
{
    public string ServiceName { get; set; }

    public string EntityName { get; set; }

    public string Plural { get; set; }

    public string TableName { get; set; }

    public string KeyProperty { get; set; }

    /// <summary>查询条件里的主键过滤表达式（按主键类型生成，避免对值类型主键写 != null）。</summary>
    public string KeyFilter { get; set; } = "x.Id != null";

    public List<ColumnSpec> Columns { get; set; } = new();

    public static EntitySpec CreateDefault(string serviceName, string entityName, string schema, string table)
    {
        var spec = new EntitySpec
        {
            ServiceName = serviceName,
            EntityName = entityName,
            Plural = Pluralize(entityName),
            TableName = string.IsNullOrWhiteSpace(schema) ? table : $"{schema}.{table}",
            KeyProperty = "Id"
        };

        spec.Columns.Add(new ColumnSpec { PropertyName = "Id", ColumnName = "id", ClrType = "string", IsKey = true });
        spec.Columns.Add(new ColumnSpec { PropertyName = "Name", ColumnName = "name", ClrType = "string" });
        spec.Columns.Add(new ColumnSpec { PropertyName = "CrtDatetime", ColumnName = "crt_datetime", ClrType = "DateTime?", IsCreated = true });
        spec.Columns.Add(new ColumnSpec { PropertyName = "ModDatetime", ColumnName = "mod_datetime", ClrType = "DateTime?", IsModified = true });

        return spec;
    }

    /// <summary>极简复数化：仅用于目录/命名空间分组（Entity → Entities / Order → Orders）。</summary>
    public static string Pluralize(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return name;
        }

        if (name.EndsWith("y", StringComparison.OrdinalIgnoreCase) && name.Length > 1)
        {
            return name[..^1] + "ies";
        }

        if (name.EndsWith("s", StringComparison.OrdinalIgnoreCase))
        {
            return name + "es";
        }

        return name + "s";
    }
}

public sealed class ColumnSpec
{
    public string PropertyName { get; set; }

    public string ColumnName { get; set; }

    public string ClrType { get; set; }

    public bool IsKey { get; set; }

    public bool IsCreated { get; set; }

    public bool IsModified { get; set; }
}