using Timer = System.Windows.Forms.Timer;

namespace WanNengPaste.Services;

/// <summary>
/// 剪贴板监控服务：用 Windows.Forms.Timer 在 UI 线程轮询
/// </summary>
public class ClipboardService : IDisposable
{
    private readonly Timer _timer;
    private string _lastText = string.Empty;

    public event Action<string>? ClipboardChanged;

    public ClipboardService(int intervalMs = 500)
    {
        _timer = new Timer { Interval = intervalMs };
        _timer.Tick += OnTimerTick;
    }

    public void Start()
    {
        try { _lastText = Clipboard.GetText() ?? string.Empty; } catch { }
        _timer.Start();
    }

    public void Stop() => _timer.Stop();

    private void OnTimerTick(object? sender, EventArgs e)
    {
        try
        {
            var currentText = Clipboard.GetText() ?? string.Empty;
            if (currentText != _lastText)
            {
                _lastText = currentText;
                ClipboardChanged?.Invoke(currentText);
            }
        }
        catch { }
    }

    public void Dispose() => _timer.Dispose();
}