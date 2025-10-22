using SafeKeyboard.Helpers;

namespace SafeKeyboard.Tests.NativeInteropTesting;

[TestFixture]
[Category("Regression")]
public class NativeInteropRegressionTests
{
    [Test]
    [Category("Regression")]
    public void IsControlKey_RegressionTest()
    {
        // Test cases that previously might have failed
        Assert.That(NativeInterop.IsControlKey(0), Is.False); // Edge case
        Assert.That(NativeInterop.IsControlKey(0xFF), Is.False); // Max single byte
        Assert.That(NativeInterop.IsControlKey(NativeInterop.VK_CONTROL), Is.True);
        Assert.That(NativeInterop.IsControlKey(NativeInterop.VK_LCONTROL), Is.True);
        Assert.That(NativeInterop.IsControlKey(NativeInterop.VK_RCONTROL), Is.True);
    }

    [Test]
    [Category("Regression")]
    public void IsAltKey_RegressionTest()
    {
        // Test cases that previously might have failed
        Assert.That(NativeInterop.IsAltKey(0), Is.False); // Edge case
        Assert.That(NativeInterop.IsAltKey(0xFF), Is.False); // Max single byte
        Assert.That(NativeInterop.IsAltKey(NativeInterop.VK_MENU), Is.True);
        Assert.That(NativeInterop.IsAltKey(NativeInterop.VK_LMENU), Is.True);
        Assert.That(NativeInterop.IsAltKey(NativeInterop.VK_RMENU), Is.True);
    }
}