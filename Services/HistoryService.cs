using WanNengPaste.Models;

namespace WanNengPaste.Services;

/// <summary>
/// 粘贴历史记录服务：纯内存运行，不产生文件
/// </summary>
public class HistoryService
{
    private List<HistoryEntry> _entries = new();
    private int _maxCount = 5;

    public IReadOnlyList<HistoryEntry> Entries => _entries.AsReadOnly();

    public void Load(int maxCount = 5)
    {
        _maxCount = maxCount;
        _entries = new();
    }

    public void Add(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;

        _entries.Insert(0, new HistoryEntry { Text = text, Timestamp = DateTime.Now });

        if (_entries.Count > _maxCount)
            _entries = _entries.Take(_maxCount).ToList();
    }

    public void Clear()
    {
        _entries.Clear();
    }
}