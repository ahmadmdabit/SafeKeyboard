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
/// Tests for window creation functionality.
/// </summary>
[TestFixture]
public class WindowManagerWindowCreationTests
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

    [Test]
    public void CreateWindowsForAllMonitors_ShouldCreateWindowForEachMonitor()
    {
        // Arrange
        mockNativeInterop.AddMockMonitor(0, 0, 1920, 1080);
        mockNativeInterop.AddMockMonitor(1920, 0, 2560, 1440);

        using var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        // Act
        System.Windows.Application.Current.Dispatcher.Invoke(() => manager.CreateWindowsForAllMonitors());

        // Assert
        manager.WindowCount.Should().Be(2);
        mockWindowFactory.CreateWindowCallCount.Should().Be(2);
        mockWindowFactory.CreatedWindows.Should().HaveCount(2);
    }

    [Test]
    public void CreateWindowsForAllMonitors_ShouldConfigureWindowsCorrectly()
    {
        // Arrange
        mockNativeInterop.AddMockMonitor(100, 200, 1920, 1080);

        using var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        // Act & Assert
        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            manager.CreateWindowsForAllMonitors();

            var window = mockWindowFactory.CreatedWindows.First();
            window.Left.Should().Be(100);
            window.Top.Should().Be(200);
            window.Width.Should().Be(1920);
            window.Height.Should().Be(1080);
            window.Topmost.Should().BeTrue();
            window.WindowStyle.Should().Be(System.Windows.WindowStyle.None);
            window.ShowInTaskbar.Should().BeFalse();
        });
    }

    [Test]
    public void CreateWindowsForAllMonitors_WhenWindowCreationFails_ShouldCleanupAndThrow()
    {
        // Arrange
        mockNativeInterop.AddMockMonitor(0, 0, 1920, 1080);
        mockNativeInterop.AddMockMonitor(1920, 0, 1920, 1080);

        mockWindowFactory.ShouldThrowOnCreate = true;
        mockWindowFactory.ExceptionToThrow = new InvalidOperationException("Window creation failed");

        using var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        // Act
        Action act = () => System.Windows.Application.Current.Dispatcher.Invoke(() => manager.CreateWindowsForAllMonitors());

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Failed to create windows for monitors*");

        manager.WindowCount.Should().Be(0, "failed windows should be cleaned up");
    }

    [Test]
    public void CreateWindowsForAllMonitors_ShouldLogSuccessMessage()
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
        mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Successfully created") && v.ToString()!.Contains("window")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Test]
    public void CreateWindowsForAllMonitors_CalledTwice_ShouldCloseExistingWindowsFirst()
    {
        // Arrange
        mockNativeInterop.AddMockMonitor(0, 0, 1920, 1080);

        using var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        // Act & Assert
        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            manager.CreateWindowsForAllMonitors();
            var firstWindow = (MockWindow)mockWindowFactory.CreatedWindows.First();

            manager.CreateWindowsForAllMonitors();

            firstWindow.IsClosed.Should().BeTrue("existing windows should be closed");
            manager.WindowCount.Should().Be(1);
            mockWindowFactory.CreatedWindows.Should().HaveCount(2, "should have created 2 windows total");
        });
    }

    [Test]
    public void CreateWindowsForAllMonitors_WithDifferentMonitorSizes_ShouldCreateAppropriately()
    {
        // Arrange
        mockNativeInterop.AddMockMonitor(0, 0, 1920, 1080);     // Full HD
        mockNativeInterop.AddMockMonitor(1920, 0, 2560, 1440);  // 2K
        mockNativeInterop.AddMockMonitor(4480, 0, 3840, 2160);  // 4K

        using var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        // Act & Assert
        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            manager.CreateWindowsForAllMonitors();

            manager.WindowCount.Should().Be(3);

            var windows = mockWindowFactory.CreatedWindows.Cast<MockWindow>().ToList();
            windows[0].Width.Should().Be(1920);
            windows[0].Height.Should().Be(1080);

            windows[1].Width.Should().Be(2560);
            windows[1].Height.Should().Be(1440);

            windows[2].Width.Should().Be(3840);
            windows[2].Height.Should().Be(2160);
        });
    }
}
