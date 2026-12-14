namespace GenerateCore.Cli.Infrastructure;

/// <summary>
/// 按固定套路生成「实体 + 服务接口 + 服务实现 + 控制器」四件套。
/// </summary>
public static class EntityFileGenerator
{
    public static IReadOnlyList<string> Generate(ServiceLayout layout, EntitySpec spec)
    {
        var generator = new CodeGenerator();

        var entityPath = Path.Combine(layout.DomainDir, spec.Plural, $"{spec.EntityName}.cs");
        var interfacePath = Path.Combine(layout.ApplicationDir, spec.Plural, $"I{spec.EntityName}Service.cs");
        var servicePath = Path.Combine(layout.ApplicationDir, spec.Plural, $"{spec.EntityName}Service.cs");
        var controllerPath = Path.Combine(layout.WebApiDir, "Controllers", $"{spec.EntityName}Controller.cs");

        // 先整体检查，避免写一半失败
        generator.EnsureNotExists(entityPath, interfacePath, servicePath, controllerPath);

        generator.RenderToFile("Entity", entityPath, spec);
        generator.RenderToFile("IService", interfacePath, spec);
        generator.RenderToFile("Service", servicePath, spec);
        generator.RenderToFile("Controller", controllerPath, spec);

        return generator.WrittenFiles;
    }
}