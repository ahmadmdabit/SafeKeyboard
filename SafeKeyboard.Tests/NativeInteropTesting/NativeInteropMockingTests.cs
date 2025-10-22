using Moq;

using SafeKeyboard.Helpers;
using SafeKeyboard.Tests.NativeInteropTesting.Helpers;

namespace SafeKeyboard.Tests.NativeInteropTesting;

[TestFixture]
[Category("NativeInterop_Mocking")]
public class NativeInteropMockingTests
{
    private Mock<INativeInteropWrapper> _mockNativeInterop;

    [SetUp]
    public void SetUp()
    {
        _mockNativeInterop = new Mock<INativeInteropWrapper>();
    }

    [Test]
    [Category("Mocking")]
    public void Mock_IsControlKey_CanBeConfigured()
    {
        _mockNativeInterop.Setup(x => x.IsControlKey(It.IsAny<uint>())).Returns(true);

        bool result = _mockNativeInterop.Object.IsControlKey(0x11);

        Assert.That(result, Is.True);
        _mockNativeInterop.Verify(x => x.IsControlKey(0x11), Times.Once);
    }

    [Test]
    [Category("Mocking")]
    public void Mock_IsAltKey_CanBeConfigured()
    {
        _mockNativeInterop.Setup(x => x.IsAltKey(It.IsAny<uint>())).Returns(false);

        bool result = _mockNativeInterop.Object.IsAltKey(0x12);

        Assert.That(result, Is.False);
        _mockNativeInterop.Verify(x => x.IsAltKey(0x12), Times.Once);
    }

    [Test]
    [Category("Mocking")]
    public void Mock_SetWindowsHookEx_CanBeConfigured()
    {
        var expectedHandle = new nint(12345);
        _mockNativeInterop.Setup(x => x.SetWindowsHookEx(
            It.IsAny<int>(),
            It.IsAny<NativeInterop.LowLevelKeyboardProc>(),
            It.IsAny<nint>(),
            It.IsAny<uint>()))
            .Returns(expectedHandle);

        var result = _mockNativeInterop.Object.SetWindowsHookEx(13, null!, nint.Zero, 0);

        Assert.That(result, Is.EqualTo(expectedHandle));
    }
}
