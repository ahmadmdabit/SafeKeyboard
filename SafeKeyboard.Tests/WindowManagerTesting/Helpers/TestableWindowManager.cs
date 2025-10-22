using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;

using Microsoft.Extensions.Logging;

using SafeKeyboard.Views;
using SafeKeyboard.Helpers;
using SafeKeyboard.Tests.NativeInteropTesting.Helpers;
using static SafeKeyboard.Helpers.NativeInterop;

namespace SafeKeyboard.Tests.WindowManagerTesting.Helpers;

/// <summary>
/// Testable version of WindowManager that allows injection of window factory and native interop.
/// </summary>
public class TestableWindowManager : IDisposable
{
    private readonly ILogger<WindowManager> logger;
    private readonly IWindowFactory windowFactory;
    private readonly INativeInteropWrapper nativeInterop;
    private readonly object lockObject = new();
    private readonly List<Window> windows = new();
    private bool disposed;

    public TestableWindowManager(
        ILogger<WindowManager> logger,
        IWindowFactory windowFactory,
        INativeInteropWrapper nativeInterop)
    {
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        this.windowFactory = windowFactory ?? throw new ArgumentNullException(nameof(windowFactory));
        this.nativeInterop = nativeInterop ?? throw new ArgumentNullException(nameof(nativeInterop));
    }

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

    public void CreateWindowsForAllMonitors()
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        if (Application.Current?.Dispatcher != null && !Application.Current.Dispatcher.CheckAccess())
        {
            Application.Current.Dispatcher.Invoke(() => CreateWindowsForAllMonitors());
            return;
        }

        lock (lockObject)
        {
            List<Window> createdWindows = new();

            try
            {
                if (windows.Count > 0)
                {
                    logger.LogInformation("Clearing {Count} existing window(s)", windows.Count);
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
                    var window = windowFactory.CreateFullscreenWindow(monitor);
                    window.Closed += OnWindowClosed;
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
                logger.LogError(ex, "Error creating windows");

                foreach (var window in createdWindows)
                {
                    try
                    {
                        window.Close();
                    }
                    catch (Exception cleanupEx)
                    {
                        logger.LogWarning(cleanupEx, "Error during cleanup");
                    }
                }

                throw new InvalidOperationException("Failed to create windows for monitors.", ex);
            }
        }
    }

    private List<MONITORINFO> EnumerateMonitors()
    {
        List<MONITORINFO> monitors = new();

        nativeInterop.EnumDisplayMonitors(
            nint.Zero,
            nint.Zero,
            (nint hMonitor, nint hdcMonitor, ref RECT lprcMonitor, nint dwData) =>
            {
                MONITORINFO mi = new()
                {
                    CbSize = (uint)Marshal.SizeOf(typeof(MONITORINFO))
                };

                if (nativeInterop.GetMonitorInfo(hMonitor, ref mi))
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

    private void OnWindowClosed(object? sender, EventArgs e)
    {
        if (sender is Window window)
        {
            window.Closed -= OnWindowClosed;

            lock (lockObject)
            {
                windows.Remove(window);
                logger.LogDebug("Window removed (closed externally)");
            }
        }
    }

    public void CloseAllWindows()
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        if (Application.Current?.Dispatcher != null && !Application.Current.Dispatcher.CheckAccess())
        {
            Application.Current.Dispatcher.Invoke(() => CloseAllWindows());
            return;
        }

        lock (lockObject)
        {
            CloseAllWindowsInternal();
        }
    }

    private void CloseAllWindowsInternal()
    {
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
/// Factory interface for creating windows (for mocking).
/// </summary>
public interface IWindowFactory
{
    Window CreateFullscreenWindow(MONITORINFO monitor);
}
