using WanNengPaste.Native;

namespace WanNengPaste.Services;

/// <summary>
/// 全局热键服务：同时管理启动和停止两个热键
/// </summary>
public class GlobalHotkeyService
{
    private IntPtr _windowHandle;
    private bool _startRegistered;
    private bool _stopRegistered;

    public string CurrentStartHotkey { get; private set; } = string.Empty;
    public string CurrentStopHotkey { get; private set; } = string.Empty;

    public void Initialize(IntPtr windowHandle)
    {
        _windowHandle = windowHandle;
    }

    /// <summary>
    /// 注册启动热键
    /// </summary>
    public bool RegisterStart(string hotkeyString)
    {
        UnregisterStart();
        if (!TryParseHotkey(hotkeyString, out uint modifiers, out uint vk))
            return false;

        CurrentStartHotkey = hotkeyString;
        _startRegistered = Win32.RegisterHotKey(_windowHandle, Win32.HOTKEY_ID_START, modifiers, vk);
        return _startRegistered;
    }

    /// <summary>
    /// 注册停止热键
    /// </summary>
    public bool RegisterStop(string hotkeyString)
    {
        UnregisterStop();
        if (!TryParseHotkey(hotkeyString, out uint modifiers, out uint vk))
            return false;

        CurrentStopHotkey = hotkeyString;
        _stopRegistered = Win32.RegisterHotKey(_windowHandle, Win32.HOTKEY_ID_STOP, modifiers, vk);
        return _stopRegistered;
    }

    public void UnregisterStart()
    {
        if (_startRegistered)
        {
            Win32.UnregisterHotKey(_windowHandle, Win32.HOTKEY_ID_START);
            _startRegistered = false;
        }
    }

    public void UnregisterStop()
    {
        if (_stopRegistered)
        {
            Win32.UnregisterHotKey(_windowHandle, Win32.HOTKEY_ID_STOP);
            _stopRegistered = false;
        }
    }

    /// <summary>
    /// 注销所有热键
    /// </summary>
    public void UnregisterAll()
    {
        UnregisterStart();
        UnregisterStop();
    }

    /// <summary>
    /// 解析热键字符串为修饰键标志和虚拟键码
    /// </summary>
    public static bool TryParseHotkey(string hotkeyString, out uint modifiers, out uint vk)
    {
        modifiers = 0;
        vk = 0;

        if (string.IsNullOrWhiteSpace(hotkeyString))
            return false;

        var parts = hotkeyString.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length < 2) return false;

        string triggerKey = string.Empty;

        foreach (var part in parts)
        {
            switch (part.ToLowerInvariant())
            {
                case "ctrl":
                case "control":
                    modifiers |= Win32.MOD_CONTROL;
                    break;
                case "alt":
                    modifiers |= Win32.MOD_ALT;
                    break;
                case "shift":
                    modifiers |= Win32.MOD_SHIFT;
                    break;
                case "win":
                case "windows":
                    modifiers |= Win32.MOD_WIN;
                    break;
                default:
                    triggerKey = part;
                    break;
            }
        }

        if (string.IsNullOrEmpty(triggerKey))
            return false;

        vk = ParseTriggerKey(triggerKey);
        return vk != 0;
    }

    private static uint ParseTriggerKey(string key)
    {
        if (key.Length == 1 && char.IsLetter(key[0]))
            return (uint)char.ToUpperInvariant(key[0]);

        if (key.Length == 1 && char.IsDigit(key[0]))
            return (uint)key[0];

        if (key.StartsWith("F", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(key[1..], out int fNum) && fNum >= 1 && fNum <= 12)
            return Win32.VK_F1 + (uint)(fNum - 1);

        return key switch
        {
            "Space" => (uint)Keys.Space,
            "Tab" => (uint)Keys.Tab,
            "Enter" => (uint)Keys.Enter,
            "Back" => (uint)Keys.Back,
            "Escape" or "Esc" => (uint)Keys.Escape,
            "Delete" => (uint)Keys.Delete,
            "Insert" => (uint)Keys.Insert,
            "Home" => (uint)Keys.Home,
            "End" => (uint)Keys.End,
            "PageUp" => (uint)Keys.PageUp,
            "PageDown" => (uint)Keys.PageDown,
            "Up" => (uint)Keys.Up,
            "Down" => (uint)Keys.Down,
            "Left" => (uint)Keys.Left,
            "Right" => (uint)Keys.Right,
            _ => 0
        };
    }
}