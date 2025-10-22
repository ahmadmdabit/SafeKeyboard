using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

using SafeKeyboard.Helpers;
using static SafeKeyboard.Helpers.NativeInterop;

namespace SafeKeyboard.Tests.WindowManagerTesting.Helpers;

/// <summary>
/// Testable wrapper around native interop for mocking in tests.
/// </summary>
public interface INativeInteropWrapper
{
    bool EnumDisplayMonitors(
        nint hdc,
        nint lprcClip,
        EnumMonitorsDelegate lpfnEnum,
        nint dwData);

    bool GetMonitorInfo(nint hMonitor, ref MONITORINFO lpmi);
}

/// <summary>
/// Mock implementation of native interop for testing.
/// </summary>
public class MockNativeInteropWrapper : INativeInteropWrapper
{
    private readonly List<MONITORINFO> mockMonitors = new();

    public int EnumDisplayMonitorsCallCount { get; private set; }
    public int GetMonitorInfoCallCount { get; private set; }
    public bool ShouldFailGetMonitorInfo { get; set; }

    public void AddMockMonitor(int left, int top, int width, int height)
    {
        mockMonitors.Add(new MONITORINFO
        {
            CbSize = (uint)Marshal.SizeOf(typeof(MONITORINFO)),
            RcMonitor = new RECT
            {
                Left = left,
                Top = top,
                Right = left + width,
                Bottom = top + height
            },
            RcWork = new RECT
            {
                Left = left,
                Top = top,
                Right = left + width,
                Bottom = top + height
            },
            DwFlags = 0
        });
    }

    public void ClearMockMonitors()
    {
        mockMonitors.Clear();
    }

    public bool EnumDisplayMonitors(
        nint hdc,
        nint lprcClip,
        EnumMonitorsDelegate lpfnEnum,
        nint dwData)
    {
        EnumDisplayMonitorsCallCount++;

        foreach (var monitor in mockMonitors)
        {
            var rect = monitor.RcMonitor;
            var hMonitor = new nint(mockMonitors.IndexOf(monitor) + 1);

            if (!lpfnEnum(hMonitor, nint.Zero, ref rect, dwData))
            {
                return false;
            }
        }

        return true;
    }

    public bool GetMonitorInfo(nint hMonitor, ref MONITORINFO lpmi)
    {
        GetMonitorInfoCallCount++;

        if (ShouldFailGetMonitorInfo)
            return false;

        int index = (int)hMonitor - 1;
        if (index >= 0 && index < mockMonitors.Count)
        {
            lpmi = mockMonitors[index];
            return true;
        }

        return false;
    }

    public void Reset()
    {
        EnumDisplayMonitorsCallCount = 0;
        GetMonitorInfoCallCount = 0;
        ShouldFailGetMonitorInfo = false;
        mockMonitors.Clear();
    }
}
