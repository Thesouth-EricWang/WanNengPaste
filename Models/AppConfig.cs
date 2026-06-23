namespace WanNengPaste.Models;

/// <summary>
/// 应用配置模型
/// </summary>
public class AppConfig
{
    /// <summary>
    /// 启动粘贴快捷键，如 "Ctrl+Shift+V"
    /// </summary>
    public string StartHotkey { get; set; } = "Ctrl+Shift+V";

    /// <summary>
    /// 停止粘贴快捷键，如 "Ctrl+Shift+X"
    /// </summary>
    public string StopHotkey { get; set; } = "Ctrl+Shift+X";

    /// <summary>
    /// 打字间隔（毫秒），每个字符之间的延迟
    /// </summary>
    public int TypingDelayMs { get; set; } = 10;

    /// <summary>
    /// 是否开机自启
    /// </summary>
    public bool AutoStart { get; set; } = false;

    /// <summary>
    /// 主窗口 X 坐标（-1 表示使用默认位置）
    /// </summary>
    public int WindowX { get; set; } = -1;

    /// <summary>
    /// 主窗口 Y 坐标
    /// </summary>
    public int WindowY { get; set; } = -1;

    /// <summary>
    /// 主窗口宽度
    /// </summary>
    public int WindowWidth { get; set; } = 560;

    /// <summary>
    /// 主窗口高度
    /// </summary>
    public int WindowHeight { get; set; } = 620;

    /// <summary>
    /// 历史记录最大保留条数
    /// </summary>
    public int MaxHistoryCount { get; set; } = 5;
}