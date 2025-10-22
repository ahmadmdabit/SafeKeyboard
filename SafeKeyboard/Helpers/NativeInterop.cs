using System.Runtime.InteropServices;

namespace SafeKeyboard.Helpers;

/// <summary>
/// Provides native Windows API interop functionality for keyboard hooking, window management,
/// and monitor operations. This class wraps user32.dll and kernel32.dll functions required
/// for low-level keyboard interception and window positioning.
/// </summary>
/// <remarks>
/// <para>
/// This class is platform-specific and only works on Windows operating systems.
/// All P/Invoke methods use SetLastError=true to enable Win32 error retrieval via
/// <see cref="Marshal.GetLastWin32Error"/>.
/// </para>
/// <para>
/// Thread Safety: The keyboard hook callbacks must be thread-safe as they execute
/// on the thread that installed the hook. Window operations should be performed
/// on the UI thread in WPF applications.
/// </para>
/// <para>
/// Security: Low-level keyboard hooks have security implications. Ensure proper
/// cleanup via <see cref="UnhookWindowsHookEx"/> to prevent hook leaks. Administrator
/// privileges may be required in some Windows configurations.
/// </para>
/// </remarks>
public static class NativeInterop
{
    #region Window Styles

    /// <summary>
    /// Creates a pop-up window. Cannot be used with WS_CHILD.
    /// </summary>
    /// <remarks>
    /// See: https://learn.microsoft.com/en-us/windows/win32/winmsg/window-styles
    /// </remarks>
    public const uint WS_POPUP = 0x80000000;

    /// <summary>
    /// Creates a window that is initially visible.
    /// </summary>
    /// <remarks>
    /// See: https://learn.microsoft.com/en-us/windows/win32/winmsg/window-styles
    /// </remarks>
    public const int WS_VISIBLE = 0x10000000;

    /// <summary>
    /// Creates a child window. Cannot be used with WS_POPUP.
    /// </summary>
    /// <remarks>
    /// See: https://learn.microsoft.com/en-us/windows/win32/winmsg/window-styles
    /// </remarks>
    public const int WS_CHILD = 0x40000000;

    #endregion Window Styles

    #region Extended Window Styles

    /// <summary>
    /// Specifies that a window created with this style should be placed above all non-topmost
    /// windows and should stay above them, even when the window is deactivated.
    /// </summary>
    /// <remarks>
    /// See: https://learn.microsoft.com/en-us/windows/win32/winmsg/extended-window-styles
    /// </remarks>
    public const int WS_EX_TOPMOST = 0x00000008;

    /// <summary>
    /// Creates a tool window with a smaller title bar. A tool window does not appear in the
    /// taskbar or in the dialog that appears when the user presses ALT+TAB.
    /// </summary>
    /// <remarks>
    /// Commonly used for floating palettes and utility windows in WPF applications.
    /// See: https://learn.microsoft.com/en-us/windows/win32/winmsg/extended-window-styles
    /// </remarks>
    public const int WS_EX_TOOLWINDOW = 0x00000080;

    #endregion Extended Window Styles

    #region Window Messages

    /// <summary>
    /// Posted to the window with the keyboard focus when a nonsystem key is pressed.
    /// A nonsystem key is a key that is pressed when the ALT key is not pressed.
    /// </summary>
    /// <remarks>
    /// See: https://learn.microsoft.com/en-us/windows/win32/inputdev/wm-keydown
    /// </remarks>
    public const int WM_KEYDOWN = 0x0100;

    /// <summary>
    /// Posted to the window with the keyboard focus when a nonsystem key is released.
    /// </summary>
    /// <remarks>
    /// See: https://learn.microsoft.com/en-us/windows/win32/inputdev/wm-keyup
    /// </remarks>
    public const int WM_KEYUP = 0x0101;

    /// <summary>
    /// Posted to the window with the keyboard focus when the user presses the F10 key
    /// (activates the menu bar) or holds down the ALT key and then presses another key.
    /// </summary>
    /// <remarks>
    /// See: https://learn.microsoft.com/en-us/windows/win32/inputdev/wm-syskeydown
    /// </remarks>
    public const int WM_SYSKEYDOWN = 0x0104;

    /// <summary>
    /// Posted to the window with the keyboard focus when the user releases a key that was
    /// pressed while the ALT key was held down.
    /// </summary>
    /// <remarks>
    /// See: https://learn.microsoft.com/en-us/windows/win32/inputdev/wm-syskeyup
    /// </remarks>
    public const int WM_SYSKEYUP = 0x0105;

    #endregion Window Messages

    #region Virtual Keys

    /// <summary>
    /// Left Windows key (Natural keyboard) - Virtual-Key code.
    /// </summary>
    /// <remarks>
    /// Used to detect Windows logo key presses for blocking or handling.
    /// See: https://learn.microsoft.com/en-us/windows/win32/inputdev/virtual-key-codes
    /// </remarks>
    public const uint VK_LWIN = 0x5B;

    /// <summary>
    /// Right Windows key (Natural keyboard) - Virtual-Key code.
    /// </summary>
    /// <remarks>
    /// See: https://learn.microsoft.com/en-us/windows/win32/inputdev/virtual-key-codes
    /// </remarks>
    public const uint VK_RWIN = 0x5C;

    /// <summary>
    /// Applications key (Natural keyboard) - Virtual-Key code.
    /// </summary>
    /// <remarks>
    /// Also known as the context menu key, typically located between the right Windows key and right Control key.
    /// See: https://learn.microsoft.com/en-us/windows/win32/inputdev/virtual-key-codes
    /// </remarks>
    public const uint VK_APPS = 0x5D;

    /// <summary>
    /// CTRL key (generic, either left or right) - Virtual-Key code.
    /// </summary>
    /// <remarks>
    /// See: https://learn.microsoft.com/en-us/windows/win32/inputdev/virtual-key-codes
    /// </remarks>
    public const uint VK_CONTROL = 0x11;

    /// <summary>
    /// Left CTRL key - Virtual-Key code.
    /// </summary>
    /// <remarks>
    /// See: https://learn.microsoft.com/en-us/windows/win32/inputdev/virtual-key-codes
    /// </remarks>
    public const uint VK_LCONTROL = 0xA2;

    /// <summary>
    /// Right CTRL key - Virtual-Key code.
    /// </summary>
    /// <remarks>
    /// See: https://learn.microsoft.com/en-us/windows/win32/inputdev/virtual-key-codes
    /// </remarks>
    public const uint VK_RCONTROL = 0xA3;

    /// <summary>
    /// ALT key (generic, either left or right) - Virtual-Key code.
    /// </summary>
    /// <remarks>
    /// Also known as the MENU key in Windows API terminology.
    /// See: https://learn.microsoft.com/en-us/windows/win32/inputdev/virtual-key-codes
    /// </remarks>
    public const uint VK_MENU = 0x12;

    /// <summary>
    /// Left ALT key - Virtual-Key code.
    /// </summary>
    /// <remarks>
    /// See: https://learn.microsoft.com/en-us/windows/win32/inputdev/virtual-key-codes
    /// </remarks>
    public const uint VK_LMENU = 0xA4;

    /// <summary>
    /// Right ALT key (also known as AltGr on international keyboards) - Virtual-Key code.
    /// </summary>
    /// <remarks>
    /// See: https://learn.microsoft.com/en-us/windows/win32/inputdev/virtual-key-codes
    /// </remarks>
    public const uint VK_RMENU = 0xA5;

    /// <summary>
    /// F4 function key - Virtual-Key code.
    /// </summary>
    /// <remarks>
    /// Commonly used with ALT+F4 to close windows. Value is 0x73 (115 decimal).
    /// See: https://learn.microsoft.com/en-us/windows/win32/inputdev/virtual-key-codes
    /// </remarks>
    public const uint VK_F4 = 0x73;

    #endregion Virtual Keys

    #region Hook Constants

    /// <summary>
    /// Installs a hook procedure that monitors low-level keyboard input events.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This hook is called in the context of the thread that installed it.
    /// The callback is called before the message is placed in the message queue.
    /// </para>
    /// <para>
    /// For more information, see: https://learn.microsoft.com/en-us/windows/win32/winmsg/about-hooks
    /// </para>
    /// </remarks>
    public const int WH_KEYBOARD_LL = 13;

    #endregion Hook Constants

    #region Monitor Constants

    /// <summary>
    /// Returns NULL if the point is not contained within any display monitor.
    /// </summary>
    /// <remarks>
    /// Used with <see cref="MonitorFromPoint"/> to determine monitor behavior.
    /// See: https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-monitorfrompoint
    /// </remarks>
    public const int MONITOR_DEFAULTTONULL = 0;

    /// <summary>
    /// Returns a handle to the primary display monitor if the point is not contained
    /// within any display monitor.
    /// </summary>
    /// <remarks>
    /// Used with <see cref="MonitorFromPoint"/> to default to primary monitor.
    /// See: https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-monitorfrompoint
    /// </remarks>
    public const int MONITOR_DEFAULTTOPRIMARY = 1;

    #endregion Monitor Constants

    #region SetWindowPos Flags

    /// <summary>
    /// Retains the current Z order (ignores the hWndInsertAfter parameter).
    /// </summary>
    /// <remarks>
    /// See: https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowpos
    /// </remarks>
    public const uint SWP_NOZORDER = 0x0004;

    /// <summary>
    /// Does not activate the window. If this flag is not set, the window is activated
    /// and moved to the top of either the topmost or non-topmost group.
    /// </summary>
    /// <remarks>
    /// See: https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowpos
    /// </remarks>
    public const uint SWP_NOACTIVATE = 0x0010;

    #endregion SetWindowPos Flags

    /// <summary>
    /// Determines whether the specified virtual key code represents any variant of the Control key.
    /// </summary>
    /// <param name="keyCode">The virtual key code to check.</param>
    /// <returns>
    /// <c>true</c> if <paramref name="keyCode"/> is <see cref="VK_CONTROL"/>, 
    /// <see cref="VK_LCONTROL"/>, or <see cref="VK_RCONTROL"/>; otherwise, <c>false</c>.
    /// </returns>
    /// <remarks>
    /// This method checks for both the generic Control key code and the left/right specific codes,
    /// which is useful for handling keyboard input uniformly regardless of which Control key was pressed.
    /// </remarks>
    /// <example>
    /// <code>
    /// if (NativeInterop.IsControlKey(vkCode))
    /// {
    ///     // Handle Control key press
    /// }
    /// </code>
    /// </example>
    public static bool IsControlKey(uint keyCode)
    {
        return keyCode == VK_CONTROL ||
               keyCode == VK_LCONTROL ||
               keyCode == VK_RCONTROL;
    }

    /// <summary>
    /// Determines whether the specified virtual key code represents any variant of the Alt key.
    /// </summary>
    /// <param name="keyCode">The virtual key code to check.</param>
    /// <returns>
    /// <c>true</c> if <paramref name="keyCode"/> is <see cref="VK_MENU"/>, 
    /// <see cref="VK_LMENU"/>, or <see cref="VK_RMENU"/>; otherwise, <c>false</c>.
    /// </returns>
    /// <remarks>
    /// <para>
    /// This method checks for both the generic Alt key code (VK_MENU) and the left/right specific codes,
    /// which is useful for handling keyboard input uniformly regardless of which Alt key was pressed.
    /// </para>
    /// <para>
    /// Note: The right Alt key (VK_RMENU) is also known as AltGr on international keyboards and may
    /// have special behavior in some keyboard layouts.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// if (NativeInterop.IsAltKey(vkCode))
    /// {
    ///     // Handle Alt key press
    /// }
    /// </code>
    /// </example>
    public static bool IsAltKey(uint keyCode)
    {
        return keyCode == VK_MENU ||
               keyCode == VK_LMENU ||
               keyCode == VK_RMENU;
    }

    #region P/Invoke Declarations

    /// <summary>
    /// Installs an application-defined hook procedure into a hook chain.
    /// </summary>
    /// <param name="idHook">
    /// The type of hook procedure to be installed. For low-level keyboard hooks, use <see cref="WH_KEYBOARD_LL"/>.
    /// </param>
    /// <param name="lpfn">
    /// A pointer to the hook procedure delegate. See <see cref="LowLevelKeyboardProc"/>.
    /// </param>
    /// <param name="hMod">
    /// A handle to the DLL containing the hook procedure. For low-level hooks in managed code,
    /// this should be obtained via <see cref="GetModuleHandle"/> with <c>null</c>.
    /// </param>
    /// <param name="dwThreadId">
    /// The identifier of the thread with which the hook procedure is to be associated.
    /// For low-level hooks, this parameter must be zero.
    /// </param>
    /// <returns>
    /// If the function succeeds, the return value is the handle to the hook procedure.
    /// If the function fails, the return value is <see cref="nint.Zero"/>. To get extended error information,
    /// call <see cref="Marshal.GetLastWin32Error"/>.
    /// </returns>
    /// <remarks>
    /// <para>
    /// The hook procedure must be kept alive for the entire duration of the hook installation.
    /// Store the delegate in a field to prevent garbage collection.
    /// </para>
    /// <para>
    /// Always call <see cref="UnhookWindowsHookEx"/> to unhook the procedure when it's no longer needed.
    /// </para>
    /// <para>
    /// See: https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowshookexw
    /// </para>
    /// </remarks>
    /// <exception cref="System.ComponentModel.Win32Exception">
    /// Thrown when the function fails and SetLastError is set.
    /// </exception>
    [DllImport("user32.dll", SetLastError = true)]
    public static extern nint SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, nint hMod, uint dwThreadId);

    /// <summary>
    /// Removes a hook procedure installed in a hook chain by the <see cref="SetWindowsHookEx"/> function.
    /// </summary>
    /// <param name="hhk">
    /// A handle to the hook to be removed. This parameter is a hook handle obtained by a previous call to
    /// <see cref="SetWindowsHookEx"/>.
    /// </param>
    /// <returns>
    /// <c>true</c> if the function succeeds; otherwise, <c>false</c>.
    /// To get extended error information, call <see cref="Marshal.GetLastWin32Error"/>.
    /// </returns>
    /// <remarks>
    /// <para>
    /// The hook procedure can be in the state of being called by another thread even after this function returns.
    /// If the hook procedure is not being called concurrently, it is removed immediately before this function returns.
    /// </para>
    /// <para>
    /// See: https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-unhookwindowshookex
    /// </para>
    /// </remarks>
    /// <exception cref="System.ComponentModel.Win32Exception">
    /// Thrown when the function fails and SetLastError is set.
    /// </exception>
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool UnhookWindowsHookEx(nint hhk);

    /// <summary>
    /// Passes the hook information to the next hook procedure in the current hook chain.
    /// </summary>
    /// <param name="hhk">
    /// This parameter is ignored. It can be set to <see cref="nint.Zero"/>.
    /// </param>
    /// <param name="nCode">
    /// The hook code passed to the current hook procedure. The next hook procedure uses this code
    /// to determine how to process the hook information.
    /// </param>
    /// <param name="wParam">
    /// The wParam value passed to the current hook procedure. The meaning of this parameter depends
    /// on the type of hook associated with the current hook chain.
    /// </param>
    /// <param name="lParam">
    /// The lParam value passed to the current hook procedure. The meaning of this parameter depends
    /// on the type of hook associated with the current hook chain.
    /// </param>
    /// <returns>
    /// This value is returned by the next hook procedure in the chain. The current hook procedure
    /// must also return this value. The meaning of the return value depends on the hook type.
    /// </returns>
    /// <remarks>
    /// <para>
    /// Hook procedures installed by <see cref="SetWindowsHookEx"/> can call this function either to
    /// pass control to the next procedure in the hook chain or to skip the next hook procedure.
    /// </para>
    /// <para>
    /// For keyboard hooks, if nCode is less than zero, the hook procedure must return the value
    /// returned by CallNextHookEx without further processing.
    /// </para>
    /// <para>
    /// See: https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-callnexthookex
    /// </para>
    /// </remarks>
    [DllImport("user32.dll", SetLastError = true)]
    public static extern nint CallNextHookEx(nint hhk, int nCode, nint wParam, nint lParam);

    /// <summary>
    /// Retrieves a module handle for the specified module. The module must have been loaded by the calling process.
    /// </summary>
    /// <param name="lpModuleName">
    /// The name of the loaded module (a .dll or .exe file). If this parameter is <c>null</c>,
    /// the function returns a handle to the file used to create the calling process (.exe file).
    /// </param>
    /// <returns>
    /// If the function succeeds, the return value is a handle to the specified module.
    /// If the function fails, the return value is <see cref="nint.Zero"/>.
    /// To get extended error information, call <see cref="Marshal.GetLastWin32Error"/>.
    /// </returns>
    /// <remarks>
    /// <para>
    /// This function is commonly used with <c>null</c> to get the current process handle when
    /// installing low-level hooks via <see cref="SetWindowsHookEx"/>.
    /// </para>
    /// <para>
    /// See: https://learn.microsoft.com/en-us/windows/win32/api/libloaderapi/nf-libloaderapi-getmodulehandlew
    /// </para>
    /// </remarks>
    /// <exception cref="System.ComponentModel.Win32Exception">
    /// Thrown when the function fails and SetLastError is set.
    /// </exception>
    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    public static extern nint GetModuleHandle(string? lpModuleName);

    /// <summary>
    /// Retrieves the position of the mouse cursor, in screen coordinates.
    /// </summary>
    /// <param name="lpPoint">
    /// A <see cref="POINT"/> structure that receives the screen coordinates of the cursor.
    /// </param>
    /// <returns>
    /// <c>true</c> if the function succeeds; otherwise, <c>false</c>.
    /// To get extended error information, call <see cref="Marshal.GetLastWin32Error"/>.
    /// </returns>
    /// <remarks>
    /// <para>
    /// The cursor position is always specified in screen coordinates and is not affected by
    /// the mapping mode of the window that contains the cursor.
    /// </para>
    /// <para>
    /// This function is useful for determining which monitor the cursor is currently on
    /// when combined with <see cref="MonitorFromPoint"/>.
    /// </para>
    /// <para>
    /// See: https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getcursorpos
    /// </para>
    /// </remarks>
    /// <exception cref="System.ComponentModel.Win32Exception">
    /// Thrown when the function fails and SetLastError is set.
    /// </exception>
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool GetCursorPos(out POINT lpPoint);

    /// <summary>
    /// Retrieves a handle to the display monitor that contains a specified point.
    /// </summary>
    /// <param name="pt">
    /// A <see cref="POINT"/> structure that specifies the point of interest in screen coordinates.
    /// </param>
    /// <param name="dwFlags">
    /// Determines the function's return value if the point is not contained within any display monitor.
    /// Use <see cref="MONITOR_DEFAULTTONULL"/> or <see cref="MONITOR_DEFAULTTOPRIMARY"/>.
    /// </param>
    /// <returns>
    /// If the point is contained by a display monitor, the return value is an HMONITOR handle to that display monitor.
    /// If the point is not contained by a display monitor, the return value depends on the value of <paramref name="dwFlags"/>.
    /// </returns>
    /// <remarks>
    /// <para>
    /// This function is useful in multi-monitor configurations to determine which monitor a window or cursor is on.
    /// </para>
    /// <para>
    /// See: https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-monitorfrompoint
    /// </para>
    /// </remarks>
    [DllImport("user32.dll", SetLastError = true)]
    public static extern nint MonitorFromPoint(POINT pt, uint dwFlags);

    /// <summary>
    /// Retrieves information about a display monitor.
    /// </summary>
    /// <param name="hMonitor">
    /// A handle to the display monitor of interest.
    /// </param>
    /// <param name="lpmi">
    /// A <see cref="MONITORINFO"/> structure that receives information about the specified display monitor.
    /// The <see cref="MONITORINFO.CbSize"/> member must be set before calling this function.
    /// </param>
    /// <returns>
    /// <c>true</c> if the function succeeds; otherwise, <c>false</c>.
    /// To get extended error information, call <see cref="Marshal.GetLastWin32Error"/>.
    /// </returns>
    /// <remarks>
    /// <para>
    /// Before calling this function, set the <see cref="MONITORINFO.CbSize"/> member to the size of the structure.
    /// Use <see cref="MONITORINFO.Create"/> for proper initialization.
    /// </para>
    /// <para>
    /// See: https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getmonitorinfow
    /// </para>
    /// </remarks>
    /// <exception cref="System.ComponentModel.Win32Exception">
    /// Thrown when the function fails and SetLastError is set.
    /// </exception>
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool GetMonitorInfo(nint hMonitor, ref MONITORINFO lpmi);

    /// <summary>
    /// Enumerates display monitors (including invisible pseudo-monitors associated with the mirroring drivers)
    /// that intersect a region formed by the intersection of a specified clipping rectangle and the visible region
    /// of a device context.
    /// </summary>
    /// <param name="hdc">
    /// A handle to a display device context that defines the visible region of interest.
    /// If this parameter is <see cref="nint.Zero"/>, the function enumerates all display monitors.
    /// </param>
    /// <param name="lprcClip">
    /// A pointer to a RECT structure that specifies a clipping rectangle. If this parameter is <see cref="nint.Zero"/>,
    /// all display monitors are enumerated.
    /// </param>
    /// <param name="lpfnEnum">
    /// A <see cref="EnumMonitorsDelegate"/> callback function that is called for each display monitor.
    /// </param>
    /// <param name="dwData">
    /// Application-defined data that is passed to the callback function.
    /// </param>
    /// <returns>
    /// <c>true</c> if the function succeeds; otherwise, <c>false</c>.
    /// To get extended error information, call <see cref="Marshal.GetLastWin32Error"/>.
    /// </returns>
    /// <remarks>
    /// <para>
    /// This function is useful for enumerating all monitors in a multi-monitor system.
    /// The callback function is called once for each monitor.
    /// </para>
    /// <para>
    /// See: https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-enumdisplaymonitors
    /// </para>
    /// </remarks>
    /// <exception cref="System.ComponentModel.Win32Exception">
    /// Thrown when the function fails and SetLastError is set.
    /// </exception>
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool EnumDisplayMonitors(nint hdc, nint lprcClip, EnumMonitorsDelegate lpfnEnum, nint dwData);

    /// <summary>
    /// Changes the size, position, and Z order of a child, pop-up, or top-level window.
    /// These windows are ordered according to their appearance on the screen.
    /// </summary>
    /// <param name="hWnd">
    /// A handle to the window.
    /// </param>
    /// <param name="hWndInsertAfter">
    /// A handle to the window to precede the positioned window in the Z order.
    /// Can be set to special values like HWND_TOP, HWND_BOTTOM, HWND_TOPMOST, or HWND_NOTOPMOST.
    /// </param>
    /// <param name="X">
    /// The new position of the left side of the window, in client coordinates.
    /// </param>
    /// <param name="Y">
    /// The new position of the top of the window, in client coordinates.
    /// </param>
    /// <param name="cx">
    /// The new width of the window, in pixels.
    /// </param>
    /// <param name="cy">
    /// The new height of the window, in pixels.
    /// </param>
    /// <param name="uFlags">
    /// The window sizing and positioning flags. Common values include <see cref="SWP_NOZORDER"/>
    /// and <see cref="SWP_NOACTIVATE"/>.
    /// </param>
    /// <returns>
    /// <c>true</c> if the function succeeds; otherwise, <c>false</c>.
    /// To get extended error information, call <see cref="Marshal.GetLastWin32Error"/>.
    /// </returns>
    /// <remarks>
    /// <para>
    /// In WPF applications, this function can be used to position windows precisely on specific monitors
    /// or to maintain topmost status without activating the window.
    /// </para>
    /// <para>
    /// See: https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowpos
    /// </para>
    /// </remarks>
    /// <exception cref="System.ComponentModel.Win32Exception">
    /// Thrown when the function fails and SetLastError is set.
    /// </exception>
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SetWindowPos(nint hWnd, nint hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    /// <summary>
    /// Brings the thread that created the specified window into the foreground and activates the window.
    /// Keyboard input is directed to the window, and various visual cues are changed for the user.
    /// </summary>
    /// <param name="hWnd">
    /// A handle to the window that should be activated and brought to the foreground.
    /// </param>
    /// <returns>
    /// <c>true</c> if the window was brought to the foreground; otherwise, <c>false</c>.
    /// To get extended error information, call <see cref="Marshal.GetLastWin32Error"/>.
    /// </returns>
    /// <remarks>
    /// <para>
    /// The system restricts which processes can set the foreground window. A process can set the
    /// foreground window only if one of the following conditions is true:
    /// <list type="bullet">
    /// <item><description>The process is the foreground process.</description></item>
    /// <item><description>The process was started by the foreground process.</description></item>
    /// <item><description>The process received the last input event.</description></item>
    /// <item><description>There is no foreground process.</description></item>
    /// <item><description>The foreground process is being debugged.</description></item>
    /// <item><description>The foreground is not locked.</description></item>
    /// <item><description>The foreground lock time-out has expired.</description></item>
    /// <item><description>No menus are active.</description></item>
    /// </list>
    /// </para>
    /// <para>
    /// In WPF applications, use <c>new WindowInteropHelper(window).Handle</c> to get the window handle.
    /// </para>
    /// <para>
    /// See: https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setforegroundwindow
    /// </para>
    /// </remarks>
    /// <exception cref="System.ComponentModel.Win32Exception">
    /// Thrown when the function fails and SetLastError is set.
    /// </exception>
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SetForegroundWindow(nint hWnd);

    #endregion P/Invoke Declarations

    #region Delegates

    /// <summary>
    /// Represents the method that will handle low-level keyboard events from a keyboard hook.
    /// </summary>
    /// <param name="nCode">
    /// A code the hook procedure uses to determine how to process the message.
    /// If nCode is less than zero, the hook procedure must pass the message to <see cref="CallNextHookEx"/>
    /// without further processing and should return the value returned by CallNextHookEx.
    /// </param>
    /// <param name="wParam">
    /// The identifier of the keyboard message. This can be one of the following values:
    /// <see cref="WM_KEYDOWN"/>, <see cref="WM_KEYUP"/>, <see cref="WM_SYSKEYDOWN"/>, or <see cref="WM_SYSKEYUP"/>.
    /// </param>
    /// <param name="lParam">
    /// A pointer to a <see cref="KBDLLHOOKSTRUCT"/> structure containing information about the keyboard event.
    /// Use <see cref="Marshal.PtrToStructure{T}(nint)"/> to convert this to a managed structure.
    /// </param>
    /// <returns>
    /// If nCode is less than zero, return the value from <see cref="CallNextHookEx"/>.
    /// If the hook procedure processed the message, return a non-zero value to prevent the system from
    /// passing the message to the rest of the hook chain or the target window procedure.
    /// If the hook procedure did not process the message, return the value from <see cref="CallNextHookEx"/>.
    /// </returns>
    /// <remarks>
    /// <para>
    /// This delegate must be kept alive (stored in a field) for the entire duration of the hook installation
    /// to prevent garbage collection.
    /// </para>
    /// <para>
    /// The hook procedure runs in the context of the thread that installed the hook and should execute quickly
    /// to avoid blocking other hook procedures.
    /// </para>
    /// <para>
    /// See: https://learn.microsoft.com/en-us/windows/win32/winmsg/lowlevelkeyboardproc
    /// </para>
    /// </remarks>
    public delegate nint LowLevelKeyboardProc(int nCode, nint wParam, nint lParam);

    /// <summary>
    /// Represents the method that will be called once for each display monitor enumerated by
    /// <see cref="EnumDisplayMonitors"/>.
    /// </summary>
    /// <param name="hMonitor">
    /// A handle to the display monitor.
    /// </param>
    /// <param name="hdcMonitor">
    /// A handle to a device context. This handle is not currently used and is always <see cref="nint.Zero"/>.
    /// </param>
    /// <param name="lprcMonitor">
    /// A reference to a <see cref="RECT"/> structure that contains the display monitor rectangle,
    /// expressed in virtual-screen coordinates.
    /// </param>
    /// <param name="dwData">
    /// Application-defined data that was passed to <see cref="EnumDisplayMonitors"/>.
    /// </param>
    /// <returns>
    /// To continue enumeration, return <c>true</c>. To stop enumeration, return <c>false</c>.
    /// </returns>
    /// <remarks>
    /// See: https://learn.microsoft.com/en-us/windows/win32/api/winuser/nc-winuser-monitorenumproc
    /// </remarks>
    public delegate bool EnumMonitorsDelegate(nint hMonitor, nint hdcMonitor, ref RECT lprcMonitor, nint dwData);

    #endregion Delegates

    #region Structures

    /// <summary>
    /// Represents a point in 2D space with X and Y coordinates, used for screen coordinates in Windows API calls.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This structure is used throughout the Windows API for representing positions on the screen.
    /// Coordinates are typically in pixels relative to the upper-left corner of the screen (0, 0).
    /// </para>
    /// <para>
    /// See: https://learn.microsoft.com/en-us/windows/win32/api/windef/ns-windef-point
    /// </para>
    /// </remarks>
    [StructLayout(LayoutKind.Sequential)]
    public struct POINT
    {
        /// <summary>
        /// The x-coordinate of the point, in pixels.
        /// </summary>
        public int X;

        /// <summary>
        /// The y-coordinate of the point, in pixels.
        /// </summary>
        public int Y;
    }

    /// <summary>
    /// Defines a rectangle by the coordinates of its upper-left and lower-right corners.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This structure is used extensively in Windows API calls for defining rectangular regions.
    /// The rectangle is defined by its left, top, right, and bottom coordinates in pixels.
    /// </para>
    /// <para>
    /// Note: By convention, the right and bottom edges of the rectangle are normally considered exclusive.
    /// In other words, the pixel at (right, bottom) lies immediately outside the rectangle.
    /// </para>
    /// <para>
    /// See: https://learn.microsoft.com/en-us/windows/win32/api/windef/ns-windef-rect
    /// </para>
    /// </remarks>
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        /// <summary>
        /// The x-coordinate of the upper-left corner of the rectangle, in pixels.
        /// </summary>
        public int Left;

        /// <summary>
        /// The y-coordinate of the upper-left corner of the rectangle, in pixels.
        /// </summary>
        public int Top;

        /// <summary>
        /// The x-coordinate of the lower-right corner of the rectangle, in pixels.
        /// </summary>
        public int Right;

        /// <summary>
        /// The y-coordinate of the lower-right corner of the rectangle, in pixels.
        /// </summary>
        public int Bottom;

        /// <summary>
        /// Gets the width of the rectangle in pixels.
        /// </summary>
        /// <value>
        /// The width, calculated as <see cref="Right"/> - <see cref="Left"/>.
        /// </value>
        public int Width => Right - Left;

        /// <summary>
        /// Gets the height of the rectangle in pixels.
        /// </summary>
        /// <value>
        /// The height, calculated as <see cref="Bottom"/> - <see cref="Top"/>.
        /// </value>
        public int Height => Bottom - Top;
    }

    /// <summary>
    /// Contains information about a display monitor, including its dimensions and work area.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Before passing this structure to <see cref="GetMonitorInfo"/>, set the <see cref="CbSize"/> member
    /// to the size of the structure using <see cref="Create"/>. The work area is the portion of the screen
    /// not obscured by the system taskbar or by application desktop toolbars.
    /// </para>
    /// <para>
    /// See: https://learn.microsoft.com/en-us/windows/win32/api/winuser/ns-winuser-monitorinfo
    /// </para>
    /// </remarks>
    [StructLayout(LayoutKind.Sequential)]
    public struct MONITORINFO
    {
        /// <summary>
        /// The size of the structure, in bytes. Set this member before calling <see cref="GetMonitorInfo"/>.
        /// </summary>
        /// <remarks>
        /// Use <see cref="Create"/> to properly initialize this value.
        /// </remarks>
        public uint CbSize;

        /// <summary>
        /// A <see cref="RECT"/> structure that specifies the display monitor rectangle,
        /// expressed in virtual-screen coordinates.
        /// </summary>
        /// <remarks>
        /// This is the entire display monitor, including portions obscured by toolbars.
        /// </remarks>
        public RECT RcMonitor;

        /// <summary>
        /// A <see cref="RECT"/> structure that specifies the work area rectangle of the display monitor,
        /// expressed in virtual-screen coordinates.
        /// </summary>
        /// <remarks>
        /// The work area is the portion of the screen not obscured by the system taskbar
        /// or by application desktop toolbars.
        /// </remarks>
        public RECT RcWork;

        /// <summary>
        /// A set of flags that represent attributes of the display monitor.
        /// </summary>
        /// <remarks>
        /// The primary monitor has the MONITORINFOF_PRIMARY (0x00000001) flag set.
        /// </remarks>
        public uint DwFlags;

        /// <summary>
        /// Creates and initializes a new <see cref="MONITORINFO"/> instance with the <see cref="CbSize"/>
        /// member properly set.
        /// </summary>
        /// <returns>
        /// A new <see cref="MONITORINFO"/> structure ready to be passed to <see cref="GetMonitorInfo"/>.
        /// </returns>
        /// <remarks>
        /// Always use this method to create a MONITORINFO instance before calling <see cref="GetMonitorInfo"/>,
        /// as the CbSize member must be set correctly for the function to succeed.
        /// </remarks>
        /// <example>
        /// <code>
        /// var monitorInfo = MONITORINFO.Create();
        /// if (GetMonitorInfo(hMonitor, ref monitorInfo))
        /// {
        ///     // Use monitorInfo...
        /// }
        /// </code>
        /// </example>
        public static MONITORINFO Create()
        {
            return new MONITORINFO { CbSize = (uint)Marshal.SizeOf<MONITORINFO>() };
        }
    }

    /// <summary>
    /// Contains information about a low-level keyboard input event.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This structure is used with the <see cref="WH_KEYBOARD_LL"/> hook procedure
    /// (<see cref="LowLevelKeyboardProc"/>). The lParam parameter of the hook procedure
    /// points to this structure.
    /// </para>
    /// <para>
    /// Use <see cref="Marshal.PtrToStructure{T}(nint)"/> to convert the lParam pointer
    /// to this managed structure type.
    /// </para>
    /// <para>
    /// See: https://learn.microsoft.com/en-us/windows/win32/api/winuser/ns-winuser-kbdllhookstruct
    /// </para>
    /// </remarks>
    [StructLayout(LayoutKind.Sequential)]
    public struct KBDLLHOOKSTRUCT
    {
        /// <summary>
        /// A virtual-key code. The code must be a value in the range 1 to 254.
        /// </summary>
        /// <remarks>
        /// Compare this value against the VK_* constants defined in this class to determine which key was pressed.
        /// </remarks>
        public uint VkCode;

        /// <summary>
        /// A hardware scan code for the key.
        /// </summary>
        /// <remarks>
        /// The scan code is hardware-specific and may differ between keyboard models.
        /// </remarks>
        public uint ScanCode;

        /// <summary>
        /// The extended-key flag, event-injected flags, context code, and transition-state flag.
        /// </summary>
        /// <remarks>
        /// <para>
        /// This member can be one or more of the following values:
        /// <list type="bullet">
        /// <item><description>LLKHF_EXTENDED (0x01): Test the extended-key flag.</description></item>
        /// <item><description>LLKHF_INJECTED (0x10): Test the event-injected flag.</description></item>
        /// <item><description>LLKHF_ALTDOWN (0x20): Test the context code.</description></item>
        /// <item><description>LLKHF_UP (0x80): Test the transition-state flag.</description></item>
        /// </list>
        /// </para>
        /// </remarks>
        public uint Flags;

        /// <summary>
        /// The time stamp for this message, in milliseconds.
        /// </summary>
        /// <remarks>
        /// This is the time elapsed since the system was started (GetTickCount).
        /// </remarks>
        public uint Time;

        /// <summary>
        /// Additional information associated with the message.
        /// </summary>
        /// <remarks>
        /// This is typically used for custom data and is application-specific.
        /// </remarks>
        public nint DwExtraInfo;
    }

    #endregion Structures
}