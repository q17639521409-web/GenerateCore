using System.Text.Json;

namespace GenerateCore.Cli.Infrastructure;

/// <summary>
/// 端口登记表：<c>%USERPROFILE%\.gcore\registry.json</c>。单机单用户工具，不做文件锁。
/// </summary>
public sealed class PortRegistry
{
    private const int FirstPort = 19101;

    public int NextPort { get; set; } = FirstPort;

    public List<PortRegistryEntry> Services { get; set; } = new();

    public static string RegistryPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".gcore", "registry.json");

    public static PortRegistry Load()
    {
        try
        {
            if (File.Exists(RegistryPath))
            {
                var json = File.ReadAllText(RegistryPath);
                var registry = JsonSerializer.Deserialize<PortRegistry>(json, JsonOptions);
                if (registry != null)
                {
                    if (registry.NextPort < FirstPort)
                    {
                        registry.NextPort = FirstPort;
                    }

                    return registry;
                }
            }
        }
        catch
        {
            // 文件损坏时按空表开始，避免阻塞生成
        }

        return new PortRegistry();
    }

    /// <summary>取一个不与已登记服务冲突的端口；显式指定时校验是否被占用。</summary>
    public int AllocatePort(int? explicitPort)
    {
        if (explicitPort.HasValue)
        {
            var taken = Services.FirstOrDefault(s => s.Port == explicitPort.Value);
            if (taken != null)
            {
                throw new InvalidOperationException($"端口 {explicitPort.Value} 已被服务 {taken.Name} 使用，请换一个。");
            }

            return explicitPort.Value;
        }

        var port = Math.Max(NextPort, FirstPort);
        while (Services.Any(s => s.Port == port))
        {
            port++;
        }

        return port;
    }

    /// <summary>登记生成成功的服务，并把 NextPort 顺延。</summary>
    public void Register(string name, int port, string path)
    {
        Services.RemoveAll(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase));
        Services.Add(new PortRegistryEntry
        {
            Name = name,
            Port = port,
            Path = path,
            CreatedAt = DateTime.Now
        });

        NextPort = Math.Max(NextPort, port + 1);
        Save();
    }

    public void Save()
    {
        var directory = Path.GetDirectoryName(RegistryPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(RegistryPath, JsonSerializer.Serialize(this, JsonOptions));
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };
}

public sealed class PortRegistryEntry
{
    public string Name { get; set; }

    public int Port { get; set; }

    public string Path { get; set; }

    public DateTime CreatedAt { get; set; }
}