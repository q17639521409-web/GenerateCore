using System.Reflection;
using Scriban;

namespace GenerateCore.Cli.Infrastructure;

/// <summary>
/// Scriban 模板渲染 + 落盘。已存在文件时拒绝覆盖，避免冲掉手写代码。
/// </summary>
public sealed class CodeGenerator
{
    private readonly Assembly _assembly = typeof(CodeGenerator).Assembly;
    private readonly List<string> _written = new();

    public IReadOnlyList<string> WrittenFiles => _written;

    /// <summary>渲染嵌入模板（Templates/{name}.sbn）并写入目标路径。</summary>
    public void RenderToFile(string templateName, string targetPath, object model)
    {
        if (File.Exists(targetPath))
        {
            throw new InvalidOperationException($"文件已存在，已中止：{targetPath}");
        }

        var directory = Path.GetDirectoryName(targetPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var content = Render(templateName, model);
        File.WriteAllText(targetPath, content);
        _written.Add(targetPath);
    }

    public string Render(string templateName, object model)
    {
        var resourceName = $"GenerateCore.Cli.Templates.{templateName}.sbn";
        using var stream = _assembly.GetManifestResourceStream(resourceName)
                           ?? throw new InvalidOperationException($"模板资源缺失：{resourceName}");
        using var reader = new StreamReader(stream);
        var template = Template.Parse(reader.ReadToEnd());
        if (template.HasErrors)
        {
            throw new InvalidOperationException(
                $"模板 {templateName} 解析失败：{string.Join("; ", template.Messages)}");
        }

        // 模板用 snake_case 访问模型属性（Scriban 默认成员重命名规则）
        return template.Render(model);
    }

    /// <summary>批量渲染时先检查全部目标路径，避免写一半失败。</summary>
    public void EnsureNotExists(params string[] paths)
    {
        var exists = paths.Where(File.Exists).ToList();
        if (exists.Count > 0)
        {
            throw new InvalidOperationException($"以下文件已存在，已中止：{string.Join(", ", exists)}");
        }
    }
}