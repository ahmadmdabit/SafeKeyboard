using System.Runtime.InteropServices;

using SafeKeyboard.Helpers;

namespace SafeKeyboard.Tests.NativeInteropTesting;

[TestFixture]
[Category("Safety")]
public class NativeInteropSafetyTests
{
    [Test]
    [Category("Safety")]
    public void Constants_AreImmutable()
    {
        // Verify that constants cannot be modified (compile-time check)
        // This test ensures the constants are truly constant
        const uint expectedPopup = 0x80000000;
        Assert.That(NativeInterop.WS_POPUP, Is.EqualTo(expectedPopup));
    }

    [Test]
    [Category("Safety")]
    public void StructureSizes_AreConsistent()
    {
        var pointSize = Marshal.SizeOf<NativeInterop.POINT>();
        var rectSize = Marshal.SizeOf<NativeInterop.RECT>();
        var monitorInfoSize = Marshal.SizeOf<NativeInterop.MONITORINFO>();
        var hookStructSize = Marshal.SizeOf<NativeInterop.KBDLLHOOKSTRUCT>();

        Assert.That(pointSize, Is.GreaterThan(0));
        Assert.That(rectSize, Is.GreaterThan(0));
        Assert.That(monitorInfoSize, Is.GreaterThan(0));
        Assert.That(hookStructSize, Is.GreaterThan(0));
    }

    [Test]
    [Category("Safety")]
    public void HelperMethods_DoNotThrowExceptions()
    {
        var testCases = new uint[] { 0, 1, 0x11, 0x12, 0x5B, 0xFF, 0x100, 0xFFFF };

        foreach (var testCase in testCases)
        {
            Assert.DoesNotThrow(() => NativeInterop.IsControlKey(testCase));
            Assert.DoesNotThrow(() => NativeInterop.IsAltKey(testCase));
        }
    }
}
