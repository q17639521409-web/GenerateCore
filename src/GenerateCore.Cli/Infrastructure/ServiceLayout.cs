namespace GenerateCore.Cli.Infrastructure;

/// <summary>
/// 解析生成项目的目录结构与命名空间。
/// </summary>
public sealed class ServiceLayout
{
    public string Root { get; init; }

    public string ServiceName { get; init; }

    public string DomainDir => Path.Combine(Root, "src", $"{ServiceName}.Domain");

    public string ApplicationDir => Path.Combine(Root, "src", $"{ServiceName}.Application");

    public string WebApiDir => Path.Combine(Root, "src", $"{ServiceName}.WebApi");

    public string DomainNamespace => $"{ServiceName}.Domain";

    public string ApplicationNamespace => $"{ServiceName}.Application";

    public string WebApiNamespace => $"{ServiceName}.WebApi";

    /// <summary>
    /// 从指定目录向上定位项目根：优先找 <c>{服务名}.sln</c>，其次找 <c>src/*.Domain</c>。
    /// </summary>
    public static ServiceLayout Discover(string projectDir)
    {
        var root = Path.GetFullPath(string.IsNullOrWhiteSpace(projectDir) ? Directory.GetCurrentDirectory() : projectDir);
        if (!Directory.Exists(root))
        {
            throw new DirectoryNotFoundException($"目录不存在：{root}");
        }

        var sln = Directory.GetFiles(root, "*.sln").FirstOrDefault();
        if (sln != null)
        {
            var name = Path.GetFileNameWithoutExtension(sln);
            if (Directory.Exists(Path.Combine(root, "src", $"{name}.Domain")))
            {
                return new ServiceLayout { Root = root, ServiceName = name };
            }
        }

        var srcDir = Path.Combine(root, "src");
        if (Directory.Exists(srcDir))
        {
            var domainDir = Directory.GetDirectories(srcDir, "*.Domain").FirstOrDefault();
            if (domainDir != null)
            {
                var name = Path.GetFileName(domainDir)[..^".Domain".Length];
                return new ServiceLayout { Root = root, ServiceName = name };
            }
        }

        throw new InvalidOperationException(
            $"未在 {root} 找到 gcore 生成的项目结构（期望 {root}\\src\\<服务名>.Domain）。请用 --project-dir 指向项目根目录。");
    }
}