using GenerateCore.Cli.Infrastructure;
using Spectre.Console;
using Spectre.Console.Cli;

namespace GenerateCore.Cli.Commands;

public sealed class AddEntitySettings : CommandSettings
{
    [CommandArgument(0, "<NAME>")]
    public string Name { get; set; }

    [CommandOption("--table <TABLE>")]
    public string Table { get; set; }

    [CommandOption("--schema <SCHEMA>")]
    public string Schema { get; set; }

    [CommandOption("--project-dir <DIR>")]
    public string ProjectDir { get; set; }
}

/// <summary>
/// gcore add entity：在已有服务里生成四件套。
/// </summary>
public sealed class AddEntityCommand : Command<AddEntitySettings>
{
    public override int Execute(CommandContext context, AddEntitySettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.Name))
        {
            AnsiConsole.MarkupLine("[red]实体名不能为空。[/]");
            return 1;
        }

        try
        {
            var layout = ServiceLayout.Discover(settings.ProjectDir);
            var table = string.IsNullOrWhiteSpace(settings.Table) ? ToSnake(settings.Name) : settings.Table;
            var spec = EntitySpec.CreateDefault(layout.ServiceName, settings.Name, settings.Schema, table);

            var files = EntityFileGenerator.Generate(layout, spec);
            AnsiConsole.MarkupLine($"[green]已生成 {spec.EntityName} 四件套（{spec.Plural}）：[/]");
            foreach (var file in files)
            {
                AnsiConsole.MarkupLine($"  {file}");
            }

            return 0;
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]{ex.Message}[/]");
            return 2;
        }
    }

    internal static string ToSnake(string name)
    {
        var builder = new System.Text.StringBuilder();
        for (var i = 0; i < name.Length; i++)
        {
            var ch = name[i];
            if (char.IsUpper(ch))
            {
                if (i > 0)
                {
                    builder.Append('_');
                }

                builder.Append(char.ToLowerInvariant(ch));
            }
            else
            {
                builder.Append(ch);
            }
        }

        return builder.ToString();
    }
}