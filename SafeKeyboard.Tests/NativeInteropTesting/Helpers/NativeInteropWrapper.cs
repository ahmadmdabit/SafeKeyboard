using SafeKeyboard.Helpers;

namespace SafeKeyboard.Tests.NativeInteropTesting.Helpers;

// Interface for abstraction to enable testing
public interface INativeInteropWrapper
{
    bool IsControlKey(uint keyCode);

    bool IsAltKey(uint keyCode);

    nint SetWindowsHookEx(int idHook, NativeInterop.LowLevelKeyboardProc lpfn, nint hMod, uint dwThreadId);

    bool UnhookWindowsHookEx(nint hhk);

    nint CallNextHookEx(nint hhk, int nCode, nint wParam, nint lParam);

    nint GetModuleHandle(string? lpModuleName);

    bool GetCursorPos(out NativeInterop.POINT lpPoint);

    nint MonitorFromPoint(NativeInterop.POINT pt, uint dwFlags);

    bool GetMonitorInfo(nint hMonitor, ref NativeInterop.MONITORINFO lpmi);

    bool EnumDisplayMonitors(nint hdc, nint lprcClip, NativeInterop.EnumMonitorsDelegate lpfnEnum, nint dwData);

    bool SetWindowPos(nint hWnd, nint hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    bool SetForegroundWindow(nint hWnd);
}

// Implementation wrapper
public class NativeInteropWrapper : INativeInteropWrapper
{
    public bool IsControlKey(uint keyCode) => NativeInterop.IsControlKey(keyCode);

    public bool IsAltKey(uint keyCode) => NativeInterop.IsAltKey(keyCode);

    public nint SetWindowsHookEx(int idHook, NativeInterop.LowLevelKeyboardProc lpfn, nint hMod, uint dwThreadId) =>
        NativeInterop.SetWindowsHookEx(idHook, lpfn, hMod, dwThreadId);

    public bool UnhookWindowsHookEx(nint hhk) => NativeInterop.UnhookWindowsHookEx(hhk);

    public nint CallNextHookEx(nint hhk, int nCode, nint wParam, nint lParam) =>
        NativeInterop.CallNextHookEx(hhk, nCode, wParam, lParam);

    public nint GetModuleHandle(string? lpModuleName) => NativeInterop.GetModuleHandle(lpModuleName);

    public bool GetCursorPos(out NativeInterop.POINT lpPoint) => NativeInterop.GetCursorPos(out lpPoint);

    public nint MonitorFromPoint(NativeInterop.POINT pt, uint dwFlags) =>
        NativeInterop.MonitorFromPoint(pt, dwFlags);

    public bool GetMonitorInfo(nint hMonitor, ref NativeInterop.MONITORINFO lpmi) =>
        NativeInterop.GetMonitorInfo(hMonitor, ref lpmi);

    public bool EnumDisplayMonitors(nint hdc, nint lprcClip, NativeInterop.EnumMonitorsDelegate lpfnEnum, nint dwData) =>
        NativeInterop.EnumDisplayMonitors(hdc, lprcClip, lpfnEnum, dwData);

    public bool SetWindowPos(nint hWnd, nint hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags) =>
        NativeInterop.SetWindowPos(hWnd, hWndInsertAfter, X, Y, cx, cy, uFlags);

    public bool SetForegroundWindow(nint hWnd) => NativeInterop.SetForegroundWindow(hWnd);
}
