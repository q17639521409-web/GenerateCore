using System.Diagnostics;
using System.Text.Json.Nodes;
using GenerateCore.Cli.Infrastructure;
using Spectre.Console;
using Spectre.Console.Cli;

namespace GenerateCore.Cli.Commands;

public sealed class NewSettings : CommandSettings
{
    [CommandArgument(0, "[name]")]
    public string Name { get; set; }

    [CommandOption("-d|--db <CONNECTION>")]
    public string Db { get; set; }

    [CommandOption("-t|--db-type <TYPE>")]
    public string DbType { get; set; }

    [CommandOption("-p|--port <PORT>")]
    public int? Port { get; set; }

    [CommandOption("-o|--output <DIR>")]
    public string Output { get; set; }

    [CommandOption("--no-tests")]
    public bool NoTests { get; set; }
}

/// <summary>
/// gcore new：输入项目名 + 数据库地址，一键生成可运行的服务骨架。
/// </summary>
public sealed class NewCommand : Command<NewSettings>
{
    public override int Execute(CommandContext context, NewSettings settings)
    {
        var name = settings.Name;
        if (string.IsNullOrWhiteSpace(name))
        {
            name = AnsiConsole.Ask<string>("项目名（PascalCase，例如 [green]OrderService[/]）：").Trim();
        }

        if (string.IsNullOrWhiteSpace(name) || !IsValidName(name))
        {
            AnsiConsole.MarkupLine("[red]项目名不合法：只能是字母开头、由字母数字组成的 PascalCase 名称。[/]");
            return 1;
        }

        var db = settings.Db;
        if (string.IsNullOrWhiteSpace(db))
        {
            db = AnsiConsole.Ask<string>("数据库连接串（PG：PORT=...;DATABASE=...；SQLite：DataSource=app.db）：").Trim();
        }

        if (!ConnectionStringValidator.TryNormalizeDbType(settings.DbType, out var dbTypeCode, out var dbTypeError))
        {
            AnsiConsole.MarkupLine($"[red]{dbTypeError}[/]");
            return 1;
        }

        if (!ConnectionStringValidator.TryValidate(db, settings.DbType, out var error))
        {
            AnsiConsole.MarkupLine($"[red]{error}[/]");
            return 1;
        }

        var output = Path.GetFullPath(settings.Output ?? Path.Combine(Directory.GetCurrentDirectory(), name));
        if (Directory.Exists(output) && Directory.EnumerateFileSystemEntries(output).Any())
        {
            AnsiConsole.MarkupLine($"[red]输出目录非空，已中止：{output}[/]");
            return 2;
        }

        var registry = PortRegistry.Load();
        int port;
        try
        {
            port = registry.AllocatePort(settings.Port);
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]{ex.Message}[/]");
            return 1;
        }

        if (!TryRunDotnetNew(name, dbTypeCode, port, output, settings.NoTests, out var runError))
        {
            AnsiConsole.MarkupLine($"[red]模板生成失败：{runError}[/]");
            return 2;
        }

        RewriteAppSettings(Path.Combine(output, "src", $"{name}.WebApi", "appsettings.json"), db, dbTypeCode);

        try
        {
            registry.Register(name, port, output);
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[yellow]端口登记写入失败（不影响已生成的项目）：{ex.Message}[/]");
        }

        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine($"[green]已生成 {name}[/]：{output}");
        AnsiConsole.MarkupLine($"端口 {port}，数据库类型 {(dbTypeCode == 2 ? "SQLite" : "PostgreSQL")}，JWT Secret 已随机生成");
        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine("下一步：");
        AnsiConsole.MarkupLine($"  cd {output}");
        AnsiConsole.MarkupLine("  dotnet restore");
        AnsiConsole.MarkupLine($"  dotnet run --project src/{name}.WebApi");
        AnsiConsole.MarkupLine($"  Swagger: http://localhost:{port}/index.html");
        return 0;
    }

    private static bool IsValidName(string name)
    {
        if (!char.IsLetter(name[0]) || !char.IsUpper(name[0]))
        {
            return false;
        }

        return name.All(char.IsLetterOrDigit);
    }

    private static bool TryRunDotnetNew(string name, int dbTypeCode, int port, string output, bool noTests, out string error)
    {
        error = null;

        var startInfo = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };

        // 连接串不经过模板做文本替换：模板的 replaces 是纯文本替换，Windows 绝对路径里的
        // 反斜杠会写进 JSON 变成非法转义（C:\data → \d）。这里先塞回占位符（等价于不替换），
        // 生成完成后再用 JsonNode 写回，转义由序列化器负责。
        foreach (var argument in new[]
                 {
                     "new", "gcore-api",
                     "-n", name,
                     "-o", output,
                     "-db", "__DB_CONNECTION__",
                     "--dbType", dbTypeCode.ToString(),
                     "-p", port.ToString()
                 })
        {
            startInfo.ArgumentList.Add(argument);
        }

        if (noTests)
        {
            startInfo.ArgumentList.Add("-te");
            startInfo.ArgumentList.Add("false");
        }

        try
        {
            using var process = Process.Start(startInfo);
            var stdout = process.StandardOutput.ReadToEnd();
            var stderr = process.StandardError.ReadToEnd();
            process.WaitForExit();

            if (process.ExitCode != 0)
            {
                error = string.IsNullOrWhiteSpace(stderr) ? stdout : stderr;
                if (error.Contains("gcore-api", StringComparison.OrdinalIgnoreCase)
                    && error.Contains("未找到", StringComparison.OrdinalIgnoreCase))
                {
                    error += Environment.NewLine + "提示：先安装模板 dotnet new install <GenerateCore 仓库>\\templates\\gcore-api";
                }

                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    /// <summary>
    /// 回写 appsettings.json：连接串、数据库类型、随机 JWT 密钥。
    /// 全部走 JsonNode，避免任何字符（反斜杠、引号、分号）破坏 JSON 结构。
    /// </summary>
    private static void RewriteAppSettings(string appSettingsPath, string db, int dbTypeCode)
    {
        if (!File.Exists(appSettingsPath))
        {
            return;
        }

        try
        {
            var root = JsonNode.Parse(File.ReadAllText(appSettingsPath));
            if (root?["Audience"] is JsonObject audience)
            {
                audience["Secret"] = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N")[..8];
            }

            if (root?["DBS"] is JsonArray dbs && dbs.Count > 0 && dbs[0] is JsonObject main)
            {
                main["Connection"] = db;
                main["DBType"] = dbTypeCode;
            }

            File.WriteAllText(appSettingsPath, root.ToJsonString(JsonOptions));
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[yellow]回写 appsettings.json 失败（请手工填写 DBS[0].Connection 与 DBType）：{ex.Message}[/]");
        }
    }

    private static readonly System.Text.Json.JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };
}