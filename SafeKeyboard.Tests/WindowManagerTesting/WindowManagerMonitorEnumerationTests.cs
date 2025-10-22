using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using FluentAssertions;

using Microsoft.Extensions.Logging;

using Moq;

using NUnit.Framework;

using SafeKeyboard.Helpers;
using SafeKeyboard.Tests.Helpers;
using SafeKeyboard.Tests.WindowManagerTesting.Helpers;

namespace SafeKeyboard.Tests.WindowManagerTesting;



/// <summary>
/// Tests for monitor enumeration functionality.
/// </summary>
[TestFixture]
public class WindowManagerMonitorEnumerationTests
{
    private Mock<ILogger<WindowManager>> mockLogger = null!;
    private MockNativeInteropWrapper mockNativeInterop = null!;
    private MockWindowFactory mockWindowFactory = null!;

    [SetUp]
    public void SetUp()
    {
        mockLogger = new Mock<ILogger<WindowManager>>();
        mockNativeInterop = new MockNativeInteropWrapper();
        mockWindowFactory = new MockWindowFactory();
    }

    [TearDown]
    public void TearDown()
    {
        mockNativeInterop.Reset();
        mockWindowFactory.Reset();
    }

    [Test]
    public void EnumerateMonitors_WithSingleMonitor_ShouldDetectOne()
    {
        // Arrange
        mockNativeInterop.AddMockMonitor(0, 0, 1920, 1080);

        using var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        // Act
        System.Windows.Application.Current.Dispatcher.Invoke(() => manager.CreateWindowsForAllMonitors());

        // Assert
        manager.WindowCount.Should().Be(1);
        mockNativeInterop.EnumDisplayMonitorsCallCount.Should().Be(1);
        mockNativeInterop.GetMonitorInfoCallCount.Should().Be(1);
    }

    [Test]
    public void EnumerateMonitors_WithMultipleMonitors_ShouldDetectAll()
    {
        // Arrange
        mockNativeInterop.AddMockMonitor(0, 0, 1920, 1080);
        mockNativeInterop.AddMockMonitor(1920, 0, 1920, 1080);
        mockNativeInterop.AddMockMonitor(3840, 0, 2560, 1440);

        using var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        // Act
        System.Windows.Application.Current.Dispatcher.Invoke(() => manager.CreateWindowsForAllMonitors());

        // Assert
        manager.WindowCount.Should().Be(3);
        mockNativeInterop.GetMonitorInfoCallCount.Should().Be(3);
    }

    [Test]
    public void EnumerateMonitors_WithNoMonitors_ShouldThrowNoMonitorsDetectedException()
    {
        // Arrange
        using var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        // Act
        Action act = () => System.Windows.Application.Current.Dispatcher.Invoke(() => manager.CreateWindowsForAllMonitors());

        // Assert
        act.Should().Throw<NoMonitorsDetectedException>()
            .WithMessage("*No monitors were detected*");
    }

    [Test]
    public void EnumerateMonitors_WhenGetMonitorInfoFails_ShouldLogWarning()
    {
        // Arrange
        mockNativeInterop.AddMockMonitor(0, 0, 1920, 1080);
        mockNativeInterop.ShouldFailGetMonitorInfo = true;

        using var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        // Act
        Action act = () => System.Windows.Application.Current.Dispatcher.Invoke(() => manager.CreateWindowsForAllMonitors());

        // Assert
        act.Should().Throw<NoMonitorsDetectedException>();

        mockLogger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Failed to get monitor info")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeastOnce);
    }

    [Test]
    public void EnumerateMonitors_ShouldLogMonitorCount()
    {
        // Arrange
        mockNativeInterop.AddMockMonitor(0, 0, 1920, 1080);
        mockNativeInterop.AddMockMonitor(1920, 0, 1920, 1080);

        using var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        // Act
        System.Windows.Application.Current.Dispatcher.Invoke(() => manager.CreateWindowsForAllMonitors());

        // Assert
        mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Detected") && v.ToString()!.Contains("2")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}
