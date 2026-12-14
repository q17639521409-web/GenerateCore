using GenerateCore.Cli.Infrastructure;
using Spectre.Console;
using Spectre.Console.Cli;

namespace GenerateCore.Cli.Commands;

public sealed class AddEventSettings : CommandSettings
{
    [CommandArgument(0, "<NAME>")]
    public string Name { get; set; }

    [CommandOption("--payload <PROPERTY>")]
    public string Payload { get; set; }

    [CommandOption("--group <PLURAL>")]
    public string Group { get; set; }

    [CommandOption("--project-dir <DIR>")]
    public string ProjectDir { get; set; }
}

/// <summary>
/// gcore add event：生成事件定义（Domain）+ 处理器骨架（Application）。
/// </summary>
public sealed class AddEventCommand : Command<AddEventSettings>
{
    public override int Execute(CommandContext context, AddEventSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.Name))
        {
            AnsiConsole.MarkupLine("[red]事件名不能为空。[/]");
            return 1;
        }

        try
        {
            var layout = ServiceLayout.Discover(settings.ProjectDir);
            var eventName = settings.Name.EndsWith("Event", StringComparison.OrdinalIgnoreCase)
                ? settings.Name
                : settings.Name + "Event";

            var group = settings.Group ?? "Events";
            var model = new
            {
                ServiceName = layout.ServiceName,
                Plural = group,
                EventName = eventName,
                PayloadName = string.IsNullOrWhiteSpace(settings.Payload) ? "Id" : settings.Payload
            };

            var generator = new CodeGenerator();
            var eventPath = Path.Combine(layout.DomainDir, group, $"{eventName}.cs");
            var handlerPath = Path.Combine(layout.ApplicationDir, group, $"{eventName}Handler.cs");

            generator.EnsureNotExists(eventPath, handlerPath);
            generator.RenderToFile("Event", eventPath, model);
            generator.RenderToFile("EventHandler", handlerPath, model);

            AnsiConsole.MarkupLine($"[green]已生成事件 {eventName}：[/]");
            foreach (var file in generator.WrittenFiles)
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
}