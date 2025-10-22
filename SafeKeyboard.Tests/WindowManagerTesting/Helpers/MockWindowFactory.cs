using System.Windows;

using static SafeKeyboard.Helpers.NativeInterop;

namespace SafeKeyboard.Tests.WindowManagerTesting.Helpers;

/// <summary>
/// Mock window factory for testing.
/// </summary>
public class MockWindowFactory : IWindowFactory
{
    private readonly List<MockWindow> createdWindows = new();

    public int CreateWindowCallCount { get; private set; }
    public bool ShouldThrowOnCreate { get; set; }
    public Exception? ExceptionToThrow { get; set; }

    public IReadOnlyList<MockWindow> CreatedWindows => createdWindows.AsReadOnly();

    public Window CreateFullscreenWindow(MONITORINFO monitor)
    {
        CreateWindowCallCount++;

        if (ShouldThrowOnCreate)
        {
            throw ExceptionToThrow ?? new InvalidOperationException("Mock window creation failure");
        }

        var mockWindow = new MockWindow(monitor);
        createdWindows.Add(mockWindow);
        return mockWindow;
    }

    public void Reset()
    {
        CreateWindowCallCount = 0;
        ShouldThrowOnCreate = false;
        ExceptionToThrow = null;
        createdWindows.Clear();
    }
}

/// <summary>
/// Mock window for testing that doesn't require actual UI.
/// </summary>
public class MockWindow : Window
{
    public MONITORINFO MonitorInfo { get; }
    public bool IsShown { get; private set; }
    public bool IsClosed { get; private set; }
    public int ShowCallCount { get; private set; }
    public int CloseCallCount { get; private set; }

    public MockWindow(MONITORINFO monitor)
    {
        MonitorInfo = monitor;

        // Set properties as WindowManager would
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = monitor.RcMonitor.Left;
        Top = monitor.RcMonitor.Top;
        Width = monitor.RcMonitor.Width;
        Height = monitor.RcMonitor.Height;
        Topmost = true;
        WindowState = WindowState.Normal;
        ResizeMode = ResizeMode.NoResize;
        WindowStyle = WindowStyle.None;
        ShowInTaskbar = false;
        ShowActivated = true;
    }

    public new void Show()
    {
        ShowCallCount++;
        IsShown = true;
        // Don't call base.Show() to avoid actual window creation
    }

    public new void Close()
    {
        CloseCallCount++;
        IsClosed = true;
        IsShown = false;

        // Raise Closed event
        OnClosed(EventArgs.Empty);
    }
}