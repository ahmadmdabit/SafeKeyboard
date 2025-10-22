using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;

using Microsoft.Extensions.Logging;

using static SafeKeyboard.Helpers.NativeInterop;

namespace SafeKeyboard.Helpers;

/// <summary>
/// Provides a global low-level keyboard hook service that intercepts and blocks all keyboard input
/// except for the Ctrl+Alt+F4 combination, which triggers a shutdown request event.
/// </summary>
/// <remarks>
/// <para>
/// This class implements a Windows low-level keyboard hook (WH_KEYBOARD_LL) to monitor and control
/// keyboard input at the system level. All keyboard input is suppressed except for the specific
/// Ctrl+Alt+F4 combination, which raises the <see cref="OnShutdownRequested"/> event.
/// </para>
/// <para>
/// The hook callback executes on a Windows message thread and marshals events to the WPF UI thread
/// using the dispatcher pattern to ensure thread safety.
/// </para>
/// <para>
/// <strong>Important:</strong> This class must be properly disposed to release native resources.
/// Call <see cref="Dispose"/> or use within a <c>using</c> statement.
/// </para>
/// </remarks>
/// <threadsafety>
/// This class is thread-safe. Hook callbacks execute on a separate Windows message thread,
/// but internal state is protected using locks and volatile fields. Events are marshaled
/// to the WPF dispatcher thread.
/// </threadsafety>
/// <example>
/// <code>
/// using (var keyboardHook = new KeyboardHookService())
/// {
///     keyboardHook.OnShutdownRequested += (sender, e) =>
///     {
///         // Handle shutdown request
///         Application.Current.Shutdown();
///     };
///
///     keyboardHook.InstallHook();
///
///     // Application runs with hook active
///     // ...
///
///     // Hook is automatically uninstalled when disposed
/// }
/// </code>
/// </example>
public sealed class KeyboardHookService : IDisposable
{
    private readonly ILogger<KeyboardHookService> logger;

    #region Constants

    /// <summary>
    /// Return value for the hook callback indicating the key should be suppressed
    /// and not passed to other applications or the system.
    /// </summary>
    private const nint SUPPRESS_KEY = (nint)1;

    /// <summary>
    /// Return value for the hook callback indicating the key should be passed
    /// to the next hook in the chain or the system.
    /// </summary>
    /// <remarks>
    /// Currently unused as this implementation blocks all keys except Ctrl+Alt+F4.
    /// </remarks>
    private const nint PASS_KEY = (nint)0;

    #endregion Constants

    #region Fields

    /// <summary>
    /// Handle to the installed keyboard hook. Zero indicates no hook is installed.
    /// </summary>
    private nint hookId = nint.Zero;

    /// <summary>
    /// Delegate reference to the keyboard hook callback procedure.
    /// Must be kept alive to prevent garbage collection while the native hook is active.
    /// </summary>
    private readonly LowLevelKeyboardProc keyboardProc;

    /// <summary>
    /// GC handle that pins the keyboard procedure delegate to prevent premature collection.
    /// </summary>
    /// <remarks>
    /// Native code holds a pointer to the managed delegate. This handle ensures the delegate
    /// remains in memory for the lifetime of the hook.
    /// </remarks>
    private GCHandle gcHandle;

    /// <summary>
    /// WPF dispatcher used to marshal hook callback events to the UI thread.
    /// </summary>
    private readonly Dispatcher dispatcher;

    /// <summary>
    /// Synchronization object for protecting access to modifier key state flags.
    /// </summary>
    private readonly object lockObject = new object();

    /// <summary>
    /// Indicates whether any Ctrl key (left or right) is currently pressed.
    /// </summary>
    /// <remarks>
    /// Marked as volatile to ensure visibility across threads without explicit locks for reads.
    /// </remarks>
    private volatile bool isCtrlPressed;

    /// <summary>
    /// Indicates whether any Alt key (left or right) is currently pressed.
    /// </summary>
    /// <remarks>
    /// Marked as volatile to ensure visibility across threads without explicit locks for reads.
    /// </remarks>
    private volatile bool isAltPressed;

    /// <summary>
    /// Tracks whether this instance has been disposed.
    /// </summary>
    private bool disposed = false;

    #endregion Fields

    #region Events

    /// <summary>
    /// Occurs when the Ctrl+Alt+F4 keyboard combination is detected.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This event is raised on the WPF dispatcher thread, making it safe to interact with UI elements.
    /// The event is fired after the key combination is detected and before the key press is suppressed.
    /// </para>
    /// <para>
    /// Subscribers should handle application shutdown or cleanup operations in response to this event.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// keyboardHook.OnShutdownRequested += (sender, e) =>
    /// {
    ///     var result = MessageBox.Show(
    ///         "Shutdown requested. Exit application?",
    ///         "Confirm",
    ///         MessageBoxButton.YesNo);
    ///
    ///     if (result == MessageBoxResult.Yes)
    ///     {
    ///         Application.Current.Shutdown();
    ///     }
    /// };
    /// </code>
    /// </example>
    public event EventHandler? OnShutdownRequested;

    #endregion Events

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="KeyboardHookService"/> class.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The constructor prepares the hook callback delegate and captures the current WPF dispatcher
    /// for marshaling events to the UI thread. The hook is not installed until <see cref="InstallHook"/>
    /// is called.
    /// </para>
    /// <para>
    /// The keyboard procedure delegate is pinned in memory using a <see cref="GCHandle"/> to prevent
    /// garbage collection while the native hook is active.
    /// </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Thrown if no WPF dispatcher is available (e.g., not called from a WPF application context).
    /// </exception>
    public KeyboardHookService(ILogger<KeyboardHookService> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        this.logger = logger;

        keyboardProc = HookCallback;
        gcHandle = GCHandle.Alloc(keyboardProc);
        dispatcher = Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;
    }

    #endregion Constructors

    #region Public Methods

    /// <summary>
    /// Installs the global keyboard hook to begin intercepting keyboard input.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This method registers a low-level keyboard hook (WH_KEYBOARD_LL) with Windows.
    /// Once installed, all keyboard input will be intercepted and blocked except for
    /// the Ctrl+Alt+F4 combination.
    /// </para>
    /// <para>
    /// The hook remains active until <see cref="UninstallHook"/> is called or the
    /// object is disposed.
    /// </para>
    /// <para>
    /// <strong>Note:</strong> Installing keyboard hooks may require appropriate permissions
    /// and can be blocked by security software.
    /// </para>
    /// </remarks>
    /// <exception cref="ObjectDisposedException">
    /// Thrown if this method is called after the object has been disposed.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown if the main module name cannot be retrieved from the current process.
    /// </exception>
    /// <exception cref="Exception">
    /// Thrown if the hook installation fails. The exception message contains the Windows error code.
    /// Common causes include:
    /// <list type="bullet">
    /// <item><description>Insufficient permissions</description></item>
    /// <item><description>Security software blocking hook installation</description></item>
    /// <item><description>Invalid module handle</description></item>
    /// </list>
    /// </exception>
    /// <example>
    /// <code>
    /// try
    /// {
    ///     keyboardHook.InstallHook();
    ///     Console.WriteLine("Keyboard hook installed successfully");
    /// }
    /// catch (Exception ex)
    /// {
    ///     Console.WriteLine($"Failed to install hook: {ex.Message}");
    /// }
    /// </code>
    /// </example>
    public void InstallHook()
    {
        if (disposed)
            throw new ObjectDisposedException(nameof(KeyboardHookService));

        try
        {
            var currentProcess = Process.GetCurrentProcess();
            var moduleName = currentProcess.MainModule?.ModuleName
                ?? throw new InvalidOperationException("Cannot retrieve main module name");

            nint moduleHandle = GetModuleHandle(moduleName);
            if (moduleHandle == nint.Zero)
            {
                throw new Exception($"Failed to get module handle. Error: {Marshal.GetLastWin32Error()}");
            }

            hookId = SetWindowsHookEx(WH_KEYBOARD_LL, keyboardProc, moduleHandle, 0);

            if (hookId == nint.Zero)
            {
                throw new Exception($"Failed to install keyboard hook. Error: {Marshal.GetLastWin32Error()}");
            }

            logger.LogInformation("✓ Global keyboard hook installed");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "✗ Error installing hook: {errorMessage}", ex.Message);
            throw;
        }
    }

    /// <summary>
    /// Uninstalls the global keyboard hook, restoring normal keyboard functionality.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This method safely removes the keyboard hook if one is installed. After calling this method,
    /// keyboard input will no longer be intercepted.
    /// </para>
    /// <para>
    /// It is safe to call this method multiple times or when no hook is installed.
    /// </para>
    /// <para>
    /// This method is automatically called by <see cref="Dispose"/>.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// // Install hook
    /// keyboardHook.InstallHook();
    ///
    /// // ... application logic ...
    ///
    /// // Manually uninstall when needed
    /// keyboardHook.UninstallHook();
    /// </code>
    /// </example>
    public void UninstallHook()
    {
        if (hookId != nint.Zero)
        {
            UnhookWindowsHookEx(hookId);
            hookId = nint.Zero;
            logger.LogInformation("✓ Keyboard hook uninstalled");
        }
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Callback procedure for the low-level keyboard hook.
    /// </summary>
    /// <param name="nCode">
    /// A code that the hook procedure uses to determine how to process the message.
    /// If nCode is less than zero, the hook procedure must pass the message to
    /// <see cref="CallNextHookEx"/> without further processing.
    /// </param>
    /// <param name="wParam">
    /// The identifier of the keyboard message. This can be one of the following messages:
    /// WM_KEYDOWN, WM_KEYUP, WM_SYSKEYDOWN, or WM_SYSKEYUP.
    /// </param>
    /// <param name="lParam">
    /// A pointer to a <see cref="KBDLLHOOKSTRUCT"/> structure containing details about the keyboard input.
    /// </param>
    /// <returns>
    /// Returns <see cref="SUPPRESS_KEY"/> (1) to block the key press from being passed to other applications,
    /// or the result of <see cref="CallNextHookEx"/> to pass the message along the hook chain.
    /// </returns>
    /// <remarks>
    /// <para>
    /// This method executes on a Windows message thread separate from the WPF UI thread.
    /// All state modifications are protected by locks to ensure thread safety.
    /// </para>
    /// <para>
    /// The method tracks the state of Ctrl and Alt keys and detects when all three modifiers
    /// plus F4 are pressed simultaneously. When this combination is detected, the
    /// <see cref="OnShutdownRequested"/> event is raised on the UI thread.
    /// </para>
    /// <para>
    /// All keyboard input except Ctrl+Alt+F4 is suppressed and not passed to other applications.
    /// </para>
    /// <para>
    /// Exceptions within this callback are caught and logged to prevent application crashes,
    /// as unhandled exceptions in hook callbacks can terminate the application.
    /// </para>
    /// </remarks>
    private nint HookCallback(int nCode, nint wParam, nint lParam)
    {
        try
        {
            if (nCode >= 0)
            {
                KBDLLHOOKSTRUCT keyStruct = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
                uint vkCode = keyStruct.VkCode;

                bool isKeyDown = wParam == WM_KEYDOWN || wParam == WM_SYSKEYDOWN;
                bool isKeyUp = wParam == WM_KEYUP || wParam == WM_SYSKEYUP;

                bool shouldShutdown = false;

                lock (lockObject)
                {
                    // Track Ctrl key state
                    if (IsControlKey(vkCode))
                    {
                        if (isKeyDown) isCtrlPressed = true;
                        else if (isKeyUp) isCtrlPressed = false;
                    }

                    // Track Alt key state
                    if (IsAltKey(vkCode))
                    {
                        if (isKeyDown) isAltPressed = true;
                        else if (isKeyUp) isAltPressed = false;
                    }

                    // Check for Ctrl+Alt+F4 combination
                    shouldShutdown = isKeyDown && isCtrlPressed && isAltPressed && vkCode == VK_F4;
                }

                if (shouldShutdown)
                {
                    logger.LogInformation("✓ Ctrl+Alt+F4 detected - initiating shutdown");

                    // Marshal to UI thread with exception handling
                    dispatcher.BeginInvoke(() =>
                    {
                        try
                        {
                            OnShutdownRequested?.Invoke(this, EventArgs.Empty);
                        }
                        catch (Exception ex)
                        {
                            logger.LogError(ex, "Exception in OnShutdownRequested event handler: {Message}", ex.Message);
                        }
                    });

                    return SUPPRESS_KEY;
                }

                // Block all other keys
                return SUPPRESS_KEY;
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "✗ Hook callback error: {errorMessage}", ex.Message);
        }

        return CallNextHookEx(hookId, nCode, wParam, lParam);
    }

    #endregion Private Methods

    #region IDisposable Implementation

    /// <summary>
    /// Releases all resources used by the <see cref="KeyboardHookService"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This method uninstalls the keyboard hook and releases the pinned delegate handle.
    /// After disposal, the object cannot be reused.
    /// </para>
    /// <para>
    /// It is safe to call this method multiple times; subsequent calls have no effect.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// // Using statement (recommended)
    /// using (var keyboardHook = new KeyboardHookService())
    /// {
    ///     keyboardHook.InstallHook();
    ///     // Hook is automatically disposed when leaving scope
    /// }
    ///
    /// // Manual disposal
    /// var keyboardHook = new KeyboardHookService();
    /// try
    /// {
    ///     keyboardHook.InstallHook();
    /// }
    /// finally
    /// {
    ///     keyboardHook.Dispose();
    /// }
    /// </code>
    /// </example>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Releases the unmanaged resources used by the <see cref="KeyboardHookService"/>
    /// and optionally releases the managed resources.
    /// </summary>
    /// <param name="disposing">
    /// <c>true</c> to release both managed and unmanaged resources;
    /// <c>false</c> to release only unmanaged resources.
    /// </param>
    /// <remarks>
    /// <para>
    /// This method is called by <see cref="Dispose()"/> and the finalizer.
    /// When <paramref name="disposing"/> is <c>true</c>, this method releases all resources
    /// held by managed objects referenced by this instance.
    /// </para>
    /// <para>
    /// When <paramref name="disposing"/> is <c>false</c>, this method releases only
    /// unmanaged resources (the keyboard hook and GC handle).
    /// </para>
    /// </remarks>
    private void Dispose(bool disposing)
    {
        if (!disposed)
        {
            // Dispose unmanaged resources
            UninstallHook();

            if (gcHandle.IsAllocated)
                gcHandle.Free();

            disposed = true;
        }
    }

    /// <summary>
    /// Finalizer for <see cref="KeyboardHookService"/>.
    /// </summary>
    /// <remarks>
    /// Ensures that unmanaged resources (keyboard hook and GC handle) are released
    /// even if <see cref="Dispose"/> is not called explicitly.
    /// However, explicit disposal via <c>using</c> statement or <see cref="Dispose"/>
    /// is strongly recommended.
    /// </remarks>
    ~KeyboardHookService()
    {
        Dispose(false);
    }

    #endregion IDisposable Implementation
}