namespace WanNengPaste.Models;

/// <summary>
/// 粘贴历史记录条目
/// </summary>
public class HistoryEntry
{
    /// <summary>
    /// 粘贴的文本内容
    /// </summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>
    /// 粘贴时间
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.Now;

    /// <summary>
    /// 文本预览（前 50 个字符，用于列表显示）
    /// </summary>
    public string Preview
    {
        get
        {
            if (string.IsNullOrEmpty(Text)) return "(空)";
            // 第一个换行前截断，单行最多 50 字
            var firstLine = Text.Split('\n')[0];
            return firstLine.Length <= 50 ? firstLine : firstLine[..50] + "…";
        }
    }
}