using System.Runtime.InteropServices;
using WanNengPaste.Native;

namespace WanNengPaste.Services;

/// <summary>
/// 键盘模拟服务。
/// 打字前用 ImmAssociateContext 解绑输入法 → 打字 → 恢复绑定。
/// 字符用 KEYEVENTF_UNICODE 双事件，换行用 Shift+Enter。
/// </summary>
public class KeyboardSimulator
{
    private readonly int _sizeOfInput = Marshal.SizeOf<Win32.INPUT>();

    public async Task TypeTextAsync(string text, int delayMs, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(text)) return;

        // 将前台窗口与输入法解绑（完全绕过 IME）
        var hwnd = Win32.GetForegroundWindow();
        var oldContext = hwnd != IntPtr.Zero ? Win32.ImmAssociateContext(hwnd, IntPtr.Zero) : IntPtr.Zero;

        try
        {
            foreach (char c in text)
            {
                if (cancellationToken.IsCancellationRequested) break;

                SendChar(c);

                if (delayMs > 0)
                {
                    try { await Task.Delay(delayMs, cancellationToken); }
                    catch (TaskCanceledException) { break; }
                }
            }
        }
        finally
        {
            // 恢复输入法绑定
            if (hwnd != IntPtr.Zero)
                Win32.ImmAssociateContext(hwnd, oldContext);
        }
    }

    private void SendChar(char c)
    {
        switch (c)
        {
            case '\n':
                SendShiftEnter();
                break;
            case '\r':
                break;
            default:
                SendUnicodeChar(c);
                break;
        }
    }

    private void SendUnicodeChar(char c)
    {
        var inputs = new Win32.INPUT[2];

        inputs[0] = new Win32.INPUT
        {
            type = Win32.INPUT_KEYBOARD,
            ki = new Win32.KEYBDINPUT { wScan = (ushort)c, dwFlags = Win32.KEYEVENTF_UNICODE }
        };

        inputs[1] = new Win32.INPUT
        {
            type = Win32.INPUT_KEYBOARD,
            ki = new Win32.KEYBDINPUT { wScan = (ushort)c, dwFlags = Win32.KEYEVENTF_UNICODE | Win32.KEYEVENTF_KEYUP }
        };

        Win32.SendInput(2, inputs, _sizeOfInput);
    }

    /// <summary>Shift+Enter：避免 Enter 在微信等应用中触发发送</summary>
    private void SendShiftEnter()
    {
        var inputs = new Win32.INPUT[4];

        inputs[0].type = Win32.INPUT_KEYBOARD;
        inputs[0].ki.wVk = (ushort)Keys.ShiftKey;

        inputs[1].type = Win32.INPUT_KEYBOARD;
        inputs[1].ki.wVk = (ushort)Keys.Enter;

        inputs[2].type = Win32.INPUT_KEYBOARD;
        inputs[2].ki.wVk = (ushort)Keys.Enter;
        inputs[2].ki.dwFlags = Win32.KEYEVENTF_KEYUP;

        inputs[3].type = Win32.INPUT_KEYBOARD;
        inputs[3].ki.wVk = (ushort)Keys.ShiftKey;
        inputs[3].ki.dwFlags = Win32.KEYEVENTF_KEYUP;

        Win32.SendInput(4, inputs, _sizeOfInput);
    }
}