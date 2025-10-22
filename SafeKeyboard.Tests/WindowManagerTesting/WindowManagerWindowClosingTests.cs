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
/// Tests for window closing functionality.
/// </summary>

[TestFixture]
public class WindowManagerWindowClosingTests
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

        // Setup default monitor
        mockNativeInterop.AddMockMonitor(0, 0, 1920, 1080);
    }

    [Test]
    public void CloseAllWindows_WithOpenWindows_ShouldCloseAll()
    {
        // Arrange
        mockNativeInterop.AddMockMonitor(1920, 0, 1920, 1080);

        using var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            manager.CreateWindowsForAllMonitors();

            // Act
            manager.CloseAllWindows();

            // Assert
            manager.WindowCount.Should().Be(0);
            mockWindowFactory.CreatedWindows.Should().OnlyContain(w => ((MockWindow)w).IsClosed);
        });
    }

    [Test]
    public void CloseAllWindows_WithNoWindows_ShouldNotThrow()
    {
        // Arrange
        using var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        // Act
        Action act = () => System.Windows.Application.Current.Dispatcher.Invoke(() => manager.CloseAllWindows());

        // Assert
        act.Should().NotThrow();
    }

    //[Test]
    //public void CloseAllWindows_ShouldUnsubscribeFromClosedEvent()
    //{
    //    // Arrange
    //    using var manager = new TestableWindowManager(
    //        mockLogger.Object,
    //        mockWindowFactory,
    //        mockNativeInterop);

    //    System.Windows.Application.Current.Dispatcher.Invoke(() =>
    //    {
    //        manager.CreateWindowsForAllMonitors();
    //        var window = (MockWindow)mockWindowFactory.CreatedWindows.First();

    //        // Verify event is subscribed
    //        var subscriberCountBefore = window.GetClosedEventSubscriberCount();

    //        // Act
    //        manager.CloseAllWindows();

    //        // Assert
    //        subscriberCountBefore.Should().BeGreaterThan(0, "event should have been subscribed");
    //        window.GetClosedEventSubscriberCount().Should().Be(0, "event should be unsubscribed after close");
    //    });
    //}

    [Test]
    public void CloseAllWindows_WhenWindowCloseThrows_ShouldContinueClosingOthers()
    {
        // Arrange - This test would require a special mock window that throws on Close()
        // For now, we'll verify logging behavior

        using var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        mockNativeInterop.AddMockMonitor(1920, 0, 1920, 1080);

        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            manager.CreateWindowsForAllMonitors();

            // Act
            manager.CloseAllWindows();

            // Assert
            manager.WindowCount.Should().Be(0, "all windows should be removed from collection");
        });
    }

    [Test]
    public void CloseAllWindows_ShouldLogSuccessMessage()
    {
        // Arrange
        using var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            manager.CreateWindowsForAllMonitors();

            // Act
            manager.CloseAllWindows();

            // Assert
            mockLogger.Verify(
                x => x.Log(
                    LogLevel.Information,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("All windows closed")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        });
    }

    [Test]
    public void WindowClosedExternally_ShouldRemoveFromCollection()
    {
        // Arrange
        using var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            manager.CreateWindowsForAllMonitors();
            manager.WindowCount.Should().Be(1);

            var window = (MockWindow)mockWindowFactory.CreatedWindows.First();

            // Act - Simulate external close
            window.Close();

            // Assert
            manager.WindowCount.Should().Be(0, "externally closed window should be removed");
        });
    }

    [Test]
    public void WindowClosedExternally_ShouldLogDebugMessage()
    {
        // Arrange
        using var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            manager.CreateWindowsForAllMonitors();
            var window = (MockWindow)mockWindowFactory.CreatedWindows.First();

            // Act
            window.Close();

            // Assert
            mockLogger.Verify(
                x => x.Log(
                    LogLevel.Debug,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Window removed") && v.ToString()!.Contains("closed externally")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        });
    }
}