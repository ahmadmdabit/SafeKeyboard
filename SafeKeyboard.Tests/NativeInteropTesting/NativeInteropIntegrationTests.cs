using System.Runtime.InteropServices;

using SafeKeyboard.Helpers;

namespace SafeKeyboard.Tests.NativeInteropTesting;

[TestFixture]
[Category("Integration")]
[Platform(Include = "Win")]
public class NativeInteropIntegrationTests
{
    [Test]
    [Category("Integration")]
    [Explicit("Requires Windows and may have side effects")]
    public void GetModuleHandle_ReturnsValidHandle()
    {
        var handle = NativeInterop.GetModuleHandle(null);

        Assert.That(handle, Is.Not.EqualTo(nint.Zero));
    }

    [Test]
    [Category("Integration")]
    [Explicit("Requires Windows and may have side effects")]
    public void GetCursorPos_ReturnsValidPoint()
    {
        bool result = NativeInterop.GetCursorPos(out var point);

        Assert.That(result, Is.True);
        // Point coordinates should be reasonable (non-negative)
        Assert.That(point.X, Is.GreaterThanOrEqualTo(0));
        Assert.That(point.Y, Is.GreaterThanOrEqualTo(0));
    }

    [Test]
    [Category("Integration")]
    [Explicit("Requires Windows and may have side effects")]
    public void MONITORINFO_Create_SetsCorrectSize()
    {
        var monitorInfo = NativeInterop.MONITORINFO.Create();
        var expectedSize = (uint)Marshal.SizeOf<NativeInterop.MONITORINFO>();

        Assert.That(monitorInfo.CbSize, Is.EqualTo(expectedSize));
    }
}
