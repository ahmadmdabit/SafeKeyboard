using System.Runtime.InteropServices;
using System.Windows;

using Microsoft.Extensions.Logging;

using SafeKeyboard.Views;

using static SafeKeyboard.Helpers.NativeInterop;

namespace SafeKeyboard.Helpers;

/// <summary>
/// Manages the creation, display, and lifecycle of fullscreen windows across multiple monitors.
/// </summary>
/// <remarks>
/// This class uses native Windows API calls to enumerate monitors and creates topmost fullscreen
/// windows on each detected display. It maintains references to all created windows for proper
/// cleanup and disposal. Implements <see cref="IDisposable"/> to ensure proper resource cleanup.
/// </remarks>
public sealed class WindowManager : IDisposable
{
    private readonly ILogger<WindowManager> logger;
    private readonly object lockObject = new();
    private readonly List<Window> windows = [];
    private bool disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="WindowManager"/> class.
    /// </summary>
    /// <param name="logger">The logger instance for diagnostic output.</param>
    /// <exception cref="ArgumentNullException">Thrown when logger is null.</exception>
    public WindowManager(ILogger<WindowManager> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        this.logger = logger;
    }

    /// <summary>
    /// Gets the count of currently managed windows.
    /// </summary>
    public int WindowCount
    {
        get
        {
            lock (lockObject)
            {
                return windows.Count;
            }
        }
    }

    /// <summary>
    /// Creates and displays fullscreen windows on all detected monitors.
    /// </summary>
    /// <exception cref="ObjectDisposedException">Thrown when the manager has been disposed.</exception>
    /// <exception cref="NoMonitorsDetectedException">Thrown when no monitors are detected.</exception>
    /// <exception cref="InvalidOperationException">Thrown when window creation fails.</exception>
    /// <remarks>
    /// This method enumerates all available monitors using native Windows API and creates
    /// a <see cref="BlackWindow"/> instance for each monitor, positioned to cover the entire
    /// monitor area. This method is thread-safe and ensures execution on the UI thread.
    /// </remarks>
    public void CreateWindowsForAllMonitors()
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        if (!Application.Current.Dispatcher.CheckAccess())
        {
            Application.Current.Dispatcher.Invoke(() => CreateWindowsForAllMonitors());
            return;
        }

        lock (lockObject)
        {
            List<Window> createdWindows = [];

            try
            {
                // Clear any existing windows first
                if (windows.Count > 0)
                {
                    logger.LogInformation("Clearing {Count} existing window(s) before creating new ones", windows.Count);
                    CloseAllWindowsInternal();
                }

                List<MONITORINFO> monitors = EnumerateMonitors();

                if (monitors.Count == 0)
                {
                    logger.LogError("No monitors detected");
                    throw new NoMonitorsDetectedException();
                }

                logger.LogInformation("Detected {MonitorCount} monitor(s)", monitors.Count);

                foreach (var monitor in monitors)
                {
                    var window = CreateFullscreenWindow(monitor);
                    createdWindows.Add(window);
                    windows.Add(window);
                }

                logger.LogInformation("Successfully created {Count} window(s)", windows.Count);
            }
            catch (NoMonitorsDetectedException)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error creating windows for monitors");

                // Cleanup any windows that were successfully created
                foreach (var window in createdWindows)
                {
                    try
                    {
                        window.Close();
                    }
                    catch (Exception cleanupEx)
                    {
                        logger.LogWarning(cleanupEx, "Error during window cleanup");
                    }
                }

                // Explicitly clear the list to reset the state after a failed attempt
                windows.Clear();

                throw new InvalidOperationException("Failed to create windows for monitors.", ex);
            }
        }
    }

    /// <summary>
    /// Enumerates all available monitors using native Windows API.
    /// </summary>
    /// <returns>
    /// A list of <see cref="MONITORINFO"/> structures containing information about each monitor.
    /// Returns an empty list if no monitors are found.
    /// </returns>
    /// <remarks>
    /// This method uses the Win32 EnumDisplayMonitors function via P/Invoke to discover
    /// all connected display devices.
    /// </remarks>
    private List<MONITORINFO> EnumerateMonitors()
    {
        List<MONITORINFO> monitors = [];

        EnumDisplayMonitors(
            nint.Zero,
            nint.Zero,
            (nint hMonitor, nint hdcMonitor, ref RECT lprcMonitor, nint dwData) =>
            {
                MONITORINFO mi = new()
                {
                    CbSize = (uint)Marshal.SizeOf(typeof(MONITORINFO))
                };

                if (GetMonitorInfo(hMonitor, ref mi))
                {
                    monitors.Add(mi);
                }
                else
                {
                    logger.LogWarning("Failed to get monitor info for handle {Handle}", hMonitor);
                }

                return true;
            },
            nint.Zero
        );

        return monitors;
    }

    /// <summary>
    /// Creates a fullscreen window for the specified monitor.
    /// </summary>
    /// <param name="monitor">The monitor information structure containing position and size data.</param>
    /// <returns>The created window instance.</returns>
    /// <exception cref="ArgumentNullException">Thrown when monitor is null.</exception>
    /// <remarks>
    /// The created window is configured as topmost, borderless, and non-resizable to ensure
    /// it covers the entire monitor surface without user interference.
    /// </remarks>
    private Window CreateFullscreenWindow(MONITORINFO monitor)
    {

        var window = new BlackWindow
        {
            // Set window owner if available (but be careful with topmost windows)
            Owner = null, // Topmost windows shouldn't have owners

            // Set window properties
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = monitor.RcMonitor.Left,
            Top = monitor.RcMonitor.Top,
            Width = monitor.RcMonitor.Width,
            Height = monitor.RcMonitor.Height,

            // Force topmost and fullscreen
            Topmost = true,
            WindowState = WindowState.Normal,
            ResizeMode = ResizeMode.NoResize,
            WindowStyle = WindowStyle.None,
            ShowInTaskbar = false,
            ShowActivated = true
        };

        // Subscribe to window events
        window.Closed += OnWindowClosed;

        window.Show();

        logger.LogDebug(
            "Window created for monitor at ({Left}, {Top}) - Size: {Width}x{Height}",
            monitor.RcMonitor.Left,
            monitor.RcMonitor.Top,
            monitor.RcMonitor.Width,
            monitor.RcMonitor.Height);

        return window;
    }

    /// <summary>
    /// Handles the Closed event of managed windows.
    /// </summary>
    /// <param name="sender">The window that was closed.</param>
    /// <param name="e">Event arguments.</param>
    private void OnWindowClosed(object? sender, EventArgs e)
    {
        if (sender is Window window)
        {
            window.Closed -= OnWindowClosed;

            lock (lockObject)
            {
                windows.Remove(window);
                logger.LogDebug("Window removed from management (closed externally)");
            }
        }
    }

    /// <summary>
    /// Closes all managed windows and clears the internal collection.
    /// </summary>
    /// <remarks>
    /// This method attempts to close each window gracefully. If a window fails to close,
    /// the error is logged but the method continues processing remaining windows.
    /// All window references are cleared after the operation completes.
    /// This method is thread-safe and ensures execution on the UI thread.
    /// </remarks>
    public void CloseAllWindows()
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        if (!Application.Current.Dispatcher.CheckAccess())
        {
            Application.Current.Dispatcher.Invoke(() => CloseAllWindows());
            return;
        }

        lock (lockObject)
        {
            CloseAllWindowsInternal();
        }
    }

    /// <summary>
    /// Internal method to close all windows. Must be called within a lock.
    /// </summary>
    private void CloseAllWindowsInternal()
    {
        // Create a copy to avoid modification during enumeration
        var windowsToClose = windows.ToList();

        foreach (var window in windowsToClose)
        {
            try
            {
                if (window != null)
                {
                    window.Closed -= OnWindowClosed;
                    window.Close();
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Error closing window");
            }
        }

        windows.Clear();
        logger.LogInformation("All windows closed");
    }

    /// <summary>
    /// Releases all resources used by the <see cref="WindowManager"/>.
    /// </summary>
    public void Dispose()
    {
        if (disposed)
            return;

        try
        {
            CloseAllWindows();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during disposal");
        }
        finally
        {
            disposed = true;
        }
    }
}

/// <summary>
/// Exception thrown when no monitors are detected.
/// </summary>
public sealed class NoMonitorsDetectedException : InvalidOperationException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NoMonitorsDetectedException"/> class.
    /// </summary>
    public NoMonitorsDetectedException()
        : base("No monitors were detected on this system.")
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NoMonitorsDetectedException"/> class with a specified error message.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public NoMonitorsDetectedException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NoMonitorsDetectedException"/> class with a specified error message
    /// and a reference to the inner exception that is the cause of this exception.
    /// </summary>
    /// <param name="message">The error message that explains the reason for the exception.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public NoMonitorsDetectedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}