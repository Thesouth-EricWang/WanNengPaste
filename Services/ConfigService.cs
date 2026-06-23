using WanNengPaste.Models;

namespace WanNengPaste.Services;

/// <summary>
/// 配置服务：纯内存运行，不产生配置文件（绿色免安装）
/// </summary>
public class ConfigService
{
    private AppConfig _current = new();

    /// <summary>
    /// 加载配置——始终返回默认值，不读写磁盘
    /// </summary>
    public AppConfig Load()
    {
        _current = new AppConfig();
        return _current;
    }

    /// <summary>
    /// 保存配置——仅更新内存中的值，不写磁盘
    /// </summary>
    public void Save(AppConfig config)
    {
        _current = config;
    }
}