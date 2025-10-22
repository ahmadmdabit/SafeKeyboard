using System.Runtime.InteropServices;

using SafeKeyboard.Helpers;
using SafeKeyboard.Tests.NativeInteropTesting.Helpers;

namespace SafeKeyboard.Tests.NativeInteropTesting;

[TestFixture]
[Category("NativeInterop")]
[Platform(Include = "Win", Reason = "Native interop only works on Windows")]
public class NativeInteropTests
{
    private INativeInteropWrapper _nativeInterop;

    [SetUp]
    public void SetUp()
    {
        _nativeInterop = new NativeInteropWrapper();
    }

    [Test]
    [Category("Constants")]
    public void WindowStyles_Constants_AreCorrect()
    {
        Assert.That(NativeInterop.WS_POPUP, Is.EqualTo(0x80000000u));
        Assert.That(NativeInterop.WS_VISIBLE, Is.EqualTo(0x10000000));
        Assert.That(NativeInterop.WS_CHILD, Is.EqualTo(0x40000000));
    }

    [Test]
    [Category("Constants")]
    public void ExtendedWindowStyles_Constants_AreCorrect()
    {
        Assert.That(NativeInterop.WS_EX_TOPMOST, Is.EqualTo(0x00000008));
        Assert.That(NativeInterop.WS_EX_TOOLWINDOW, Is.EqualTo(0x00000080));
    }

    [Test]
    [Category("Constants")]
    public void WindowMessages_Constants_AreCorrect()
    {
        Assert.That(NativeInterop.WM_KEYDOWN, Is.EqualTo(0x0100));
        Assert.That(NativeInterop.WM_KEYUP, Is.EqualTo(0x0101));
        Assert.That(NativeInterop.WM_SYSKEYDOWN, Is.EqualTo(0x0104));
        Assert.That(NativeInterop.WM_SYSKEYUP, Is.EqualTo(0x0105));
    }

    [Test]
    [Category("Constants")]
    public void VirtualKeys_Constants_AreCorrect()
    {
        Assert.That(NativeInterop.VK_LWIN, Is.EqualTo(0x5B));
        Assert.That(NativeInterop.VK_RWIN, Is.EqualTo(0x5C));
        Assert.That(NativeInterop.VK_APPS, Is.EqualTo(0x5D));
        Assert.That(NativeInterop.VK_CONTROL, Is.EqualTo(0x11));
        Assert.That(NativeInterop.VK_LCONTROL, Is.EqualTo(0xA2));
        Assert.That(NativeInterop.VK_RCONTROL, Is.EqualTo(0xA3));
        Assert.That(NativeInterop.VK_MENU, Is.EqualTo(0x12));
        Assert.That(NativeInterop.VK_LMENU, Is.EqualTo(0xA4));
        Assert.That(NativeInterop.VK_RMENU, Is.EqualTo(0xA5));
        Assert.That(NativeInterop.VK_F4, Is.EqualTo(0x73));
    }

    [Test]
    [Category("Constants")]
    public void HookConstants_AreCorrect()
    {
        Assert.That(NativeInterop.WH_KEYBOARD_LL, Is.EqualTo(13));
    }

    [Test]
    [Category("Constants")]
    public void MonitorConstants_AreCorrect()
    {
        Assert.That(NativeInterop.MONITOR_DEFAULTTONULL, Is.EqualTo(0));
        Assert.That(NativeInterop.MONITOR_DEFAULTTOPRIMARY, Is.EqualTo(1));
    }

    [Test]
    [Category("Constants")]
    public void SetWindowPosFlags_AreCorrect()
    {
        Assert.That(NativeInterop.SWP_NOZORDER, Is.EqualTo(0x0004u));
        Assert.That(NativeInterop.SWP_NOACTIVATE, Is.EqualTo(0x0010u));
    }

    [Test]
    [Category("Helper Methods")]
    [TestCase(NativeInterop.VK_CONTROL)]
    [TestCase(NativeInterop.VK_LCONTROL)]
    [TestCase(NativeInterop.VK_RCONTROL)]
    public void IsControlKey_ReturnsTrue_ForControlKeys(uint controlKey)
    {
        bool result = _nativeInterop.IsControlKey(controlKey);
        Assert.That(result, Is.True, $"Key code {controlKey} should be recognized as a control key");
    }

    [Test]
    [Category("Helper Methods")]
    [TestCase(NativeInterop.VK_MENU)]
    [TestCase(NativeInterop.VK_LMENU)]
    [TestCase(NativeInterop.VK_RMENU)]
    public void IsAltKey_ReturnsTrue_ForAltKeys(uint altKey)
    {
        bool result = _nativeInterop.IsAltKey(altKey);
        Assert.That(result, Is.True, $"Key code {altKey} should be recognized as an alt key");
    }

    [Test]
    [Category("Helper Methods")]
    [TestCase(0x41u)] // 'A' key
    [TestCase(0x5Au)] // 'Z' key
    [TestCase(0x1Bu)] // ESC key
    [TestCase(0x08u)] // Backspace key
    public void IsControlKey_ReturnsFalse_ForNonControlKeys(uint nonControlKey)
    {
        bool result = _nativeInterop.IsControlKey(nonControlKey);
        Assert.That(result, Is.False, $"Key code {nonControlKey} should not be recognized as a control key");
    }

    [Test]
    [Category("Helper Methods")]
    [TestCase(0x41u)] // 'A' key
    [TestCase(0x5Au)] // 'Z' key
    [TestCase(0x1Bu)] // ESC key
    [TestCase(0x08u)] // Backspace key
    public void IsAltKey_ReturnsFalse_ForNonAltKeys(uint nonAltKey)
    {
        bool result = _nativeInterop.IsAltKey(nonAltKey);
        Assert.That(result, Is.False, $"Key code {nonAltKey} should not be recognized as an alt key");
    }

    [Test]
    [Category("Helper Methods")]
    [TestCase(0x100u)] // Outside valid virtual key range
    [TestCase(0x200u)] // Outside valid virtual key range
    [TestCase(0x300u)] // Outside valid virtual key range
    public void IsControlKey_ReturnsFalse_ForInvalidKeyCodes(uint invalidKeyCode)
    {
        bool result = _nativeInterop.IsControlKey(invalidKeyCode);
        Assert.That(result, Is.False, $"Invalid key code {invalidKeyCode} should not be recognized as a control key");
    }

    [Test]
    [Category("Helper Methods")]
    [TestCase(0x100u)] // Outside valid virtual key range
    [TestCase(0x200u)] // Outside valid virtual key range
    [TestCase(0x300u)] // Outside valid virtual key range
    public void IsAltKey_ReturnsFalse_ForInvalidKeyCodes(uint invalidKeyCode)
    {
        bool result = _nativeInterop.IsAltKey(invalidKeyCode);
        Assert.That(result, Is.False, $"Invalid key code {invalidKeyCode} should not be recognized as an alt key");
    }

    [Test]
    [Category("Structures")]
    public void POINT_Structure_HasCorrectLayout()
    {
        var point = new NativeInterop.POINT { X = 10, Y = 20 };

        Assert.That(point.X, Is.EqualTo(10));
        Assert.That(point.Y, Is.EqualTo(20));
    }

    [Test]
    [Category("Structures")]
    public void RECT_Structure_HasCorrectLayout()
    {
        var rect = new NativeInterop.RECT { Left = 0, Top = 0, Right = 100, Bottom = 50 };

        Assert.That(rect.Left, Is.EqualTo(0));
        Assert.That(rect.Top, Is.EqualTo(0));
        Assert.That(rect.Right, Is.EqualTo(100));
        Assert.That(rect.Bottom, Is.EqualTo(50));
        Assert.That(rect.Width, Is.EqualTo(100));
        Assert.That(rect.Height, Is.EqualTo(50));
    }

    [Test]
    [Category("Structures")]
    public void RECT_Width_CalculatesCorrectly()
    {
        var rect = new NativeInterop.RECT { Left = 10, Right = 50 };
        Assert.That(rect.Width, Is.EqualTo(40));
    }

    [Test]
    [Category("Structures")]
    public void RECT_Height_CalculatesCorrectly()
    {
        var rect = new NativeInterop.RECT { Top = 15, Bottom = 35 };
        Assert.That(rect.Height, Is.EqualTo(20));
    }

    [Test]
    [Category("Structures")]
    public void MONITORINFO_CreateMethod_SetsCorrectSize()
    {
        var monitorInfo = NativeInterop.MONITORINFO.Create();
        var expectedSize = (uint)Marshal.SizeOf<NativeInterop.MONITORINFO>();

        Assert.That(monitorInfo.CbSize, Is.EqualTo(expectedSize));
    }

    [Test]
    [Category("Structures")]
    public void KBDLLHOOKSTRUCT_HasCorrectLayout()
    {
        var hookStruct = new NativeInterop.KBDLLHOOKSTRUCT
        {
            VkCode = 0x41,
            ScanCode = 0x1E,
            Flags = 0,
            Time = 12345,
            DwExtraInfo = nint.Zero
        };

        Assert.That(hookStruct.VkCode, Is.EqualTo(0x41u));
        Assert.That(hookStruct.ScanCode, Is.EqualTo(0x1Eu));
        Assert.That(hookStruct.Flags, Is.EqualTo(0u));
        Assert.That(hookStruct.Time, Is.EqualTo(12345u));
        Assert.That(hookStruct.DwExtraInfo, Is.EqualTo(nint.Zero));
    }

    [Test]
    [Category("Edge Cases")]
    public void IsControlKey_HandlesEdgeCase_Zero()
    {
        bool result = _nativeInterop.IsControlKey(0);
        Assert.That(result, Is.False);
    }

    [Test]
    [Category("Edge Cases")]
    public void IsAltKey_HandlesEdgeCase_Zero()
    {
        bool result = _nativeInterop.IsAltKey(0);
        Assert.That(result, Is.False);
    }

    [Test]
    [Category("Performance")]
    public void IsControlKey_PerformanceTest()
    {
        const int iterations = 100000;
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        for (int i = 0; i < iterations; i++)
        {
            _ = _nativeInterop.IsControlKey(0x11); // VK_CONTROL
        }

        stopwatch.Stop();
        var elapsedPerCall = stopwatch.Elapsed.TotalMilliseconds / iterations;

        Assert.That(elapsedPerCall, Is.LessThan(0.01),
            $"Performance test failed: {elapsedPerCall:F4}ms per call");
    }

    [Test]
    [Category("Performance")]
    public void IsAltKey_PerformanceTest()
    {
        const int iterations = 100000;
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        for (int i = 0; i < iterations; i++)
        {
            _ = _nativeInterop.IsAltKey(0x12); // VK_MENU
        }

        stopwatch.Stop();
        var elapsedPerCall = stopwatch.Elapsed.TotalMilliseconds / iterations;

        Assert.That(elapsedPerCall, Is.LessThan(0.01),
            $"Performance test failed: {elapsedPerCall:F4}ms per call");
    }
}
