using System.Text.Json.Nodes;
using GenerateCore.Cli.Infrastructure;
using Spectre.Console;
using Spectre.Console.Cli;
using SqlSugar;

namespace GenerateCore.Cli.Commands;

public sealed class DbFirstSettings : CommandSettings
{
    [CommandOption("--tables <TABLES>")]
    public string Tables { get; set; }

    [CommandOption("--db <CONNECTION>")]
    public string Db { get; set; }

    [CommandOption("--project-dir <DIR>")]
    public string ProjectDir { get; set; }

    [CommandOption("--prefix <PREFIX>")]
    public string Prefix { get; set; }
}

/// <summary>
/// gcore db-first：从 PostgreSQL 逆向表结构生成实体四件套。
/// </summary>
public sealed class DbFirstCommand : Command<DbFirstSettings>
{
    public override int Execute(CommandContext context, DbFirstSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.Tables))
        {
            AnsiConsole.MarkupLine("[red]请用 --tables 指定表名，多表用逗号分隔，例如 --tables plat.order_mstr,plat.order_det[/]");
            return 1;
        }

        try
        {
            var layout = ServiceLayout.Discover(settings.ProjectDir);
            var (connection, dbTypeCode) = ReadAppSettings(layout);
            if (!string.IsNullOrWhiteSpace(settings.Db))
            {
                connection = settings.Db;
            }

            if (dbTypeCode == 2)
            {
                AnsiConsole.MarkupLine("[yellow]db-first 目前只支持 PostgreSQL 逆向；SQLite 请用 gcore add entity 手工建模。[/]");
                return 1;
            }

            if (string.IsNullOrWhiteSpace(connection))
            {
                AnsiConsole.MarkupLine("[red]未找到数据库连接串：请用 --db 指定，或确认项目 appsettings.json 的 DBS[0].Connection 已配置。[/]");
                return 1;
            }

            if (!ConnectionStringValidator.TryValidate(connection, "postgres", out var error))
            {
                AnsiConsole.MarkupLine($"[red]{error}[/]");
                return 1;
            }

            using var db = new SqlSugarClient(new ConnectionConfig
            {
                ConnectionString = connection,
                DbType = DbType.PostgreSQL,
                IsAutoCloseConnection = true
            });

            foreach (var rawTable in settings.Tables.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                var tableName = rawTable.Trim();
                var columns = db.DbMaintenance.GetColumnInfosByTableName(tableName, false);
                if (columns == null || columns.Count == 0)
                {
                    AnsiConsole.MarkupLine($"[yellow]跳过 {tableName}：读取不到列信息（表不存在或没有权限）。[/]");
                    continue;
                }

                var spec = BuildSpec(layout.ServiceName, tableName, columns, settings.Prefix);
                var files = EntityFileGenerator.Generate(layout, spec);

                AnsiConsole.MarkupLine($"[green]{tableName} → {spec.EntityName}（{spec.Columns.Count} 列）：[/]");
                foreach (var file in files)
                {
                    AnsiConsole.MarkupLine($"  {file}");
                }
            }

            return 0;
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]{ex.Message}[/]");
            return 2;
        }
    }

    private static EntitySpec BuildSpec(string serviceName, string tableName, List<DbColumnInfo> columns, string prefix)
    {
        // 表名去掉 schema 与公共前缀后再做实体名，例如 plat.demo_order → DemoOrder
        var bareTable = tableName.Contains('.') ? tableName[(tableName.LastIndexOf('.') + 1)..] : tableName;
        if (!string.IsNullOrWhiteSpace(prefix) && bareTable.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            bareTable = bareTable[prefix.Length..];
        }

        var entityName = ToPascal(bareTable);
        var keyColumn = columns.FirstOrDefault(c => c.IsPrimarykey) ?? columns[0];
        var keyProperty = ToPascal(keyColumn.DbColumnName);

        var spec = new EntitySpec
        {
            ServiceName = serviceName,
            EntityName = entityName,
            Plural = EntitySpec.Pluralize(entityName),
            TableName = tableName,
            KeyProperty = keyProperty
        };

        foreach (var column in columns)
        {
            var clrType = MapType(column.DataType, column.IsNullable);
            var isCreated = column.DbColumnName.Contains("crt", StringComparison.OrdinalIgnoreCase)
                            || column.DbColumnName.Contains("create", StringComparison.OrdinalIgnoreCase);

            // 主键列沿用列名做属性名，其余列做 PascalCase
            var propertyName = ReferenceEquals(column, keyColumn) ? keyProperty : ToPascal(column.DbColumnName);

            spec.Columns.Add(new ColumnSpec
            {
                PropertyName = propertyName,
                ColumnName = column.DbColumnName,
                ClrType = clrType,
                IsKey = column.IsPrimarykey,
                IsCreated = isCreated,
                IsModified = column.DbColumnName.Contains("mod", StringComparison.OrdinalIgnoreCase)
                             || column.DbColumnName.Contains("update", StringComparison.OrdinalIgnoreCase)
            });
        }

        var keyClrType = spec.Columns.First(c => c.IsKey || c.PropertyName == keyProperty).ClrType.TrimEnd('?');
        spec.KeyFilter = keyClrType switch
        {
            "Guid" => $"x.{keyProperty} != Guid.Empty",
            "int" or "long" or "short" or "decimal" or "double" or "float" => $"x.{keyProperty} != 0",
            _ => $"x.{keyProperty} != null"
        };

        return spec;
    }

    private static string MapType(string dataType, bool isNullable)
    {
        var type = (dataType ?? string.Empty).ToLowerInvariant();

        var clr = type switch
        {
            _ when type.Contains("bigint") || type.Contains("int8") => "long?",
            _ when type.Contains("smallint") || type.Contains("int2") => "short?",
            _ when type.Contains("integer") || type.Contains("int4") || type == "int" => "int?",
            _ when type.Contains("numeric") || type.Contains("decimal") || type.Contains("money")
                   || type.Contains("double") || type.Contains("real") || type.Contains("float") => "decimal?",
            _ when type.Contains("timestamp") || type.Contains("date") || type.Contains("time") => "DateTime?",
            _ when type.Contains("bool") => "bool?",
            _ when type.Contains("uuid") => "Guid?",
            _ when type.Contains("bytea") || type.Contains("blob") => "byte[]",
            _ => "string"
        };

        // string 引用类型不需要 ?（包内 Nullable 关闭）
        return clr == "string" ? "string" : clr;
    }

    private static string ToPascal(string name)
    {
        var parts = (name ?? string.Empty).Split(new[] { '_', '-', '.' }, StringSplitOptions.RemoveEmptyEntries);
        var builder = new System.Text.StringBuilder();
        foreach (var part in parts)
        {
            builder.Append(char.ToUpperInvariant(part[0]));
            if (part.Length > 1)
            {
                builder.Append(part[1..]);
            }
        }

        var result = builder.ToString();
        return string.IsNullOrEmpty(result) ? "Column" : result;
    }

    private static (string Connection, int DbTypeCode) ReadAppSettings(ServiceLayout layout)
    {
        var path = Path.Combine(layout.WebApiDir, "appsettings.json");
        if (!File.Exists(path))
        {
            return (null, 4);
        }

        var root = JsonNode.Parse(File.ReadAllText(path));
        if (root?["DBS"] is not JsonArray dbs || dbs.Count == 0)
        {
            return (null, 4);
        }

        var connection = dbs[0]?["Connection"]?.GetValue<string>();
        var dbTypeCode = dbs[0]?["DBType"]?.GetValue<int>() ?? 4;
        return (connection, dbTypeCode);
    }
}