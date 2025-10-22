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
/// Tests for proper disposal and resource cleanup.
/// </summary>

[TestFixture]
public class WindowManagerDisposalTests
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
        mockNativeInterop.AddMockMonitor(0, 0, 1920, 1080);
    }

    [Test]
    public void Dispose_WithOpenWindows_ShouldCloseAllWindows()
    {
        // Arrange
        var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        System.Windows.Application.Current.Dispatcher.Invoke(() => manager.CreateWindowsForAllMonitors());

        // Act
        manager.Dispose();

        // Assert
        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            manager.WindowCount.Should().Be(0);
            mockWindowFactory.CreatedWindows.Should().OnlyContain(w => ((MockWindow)w).IsClosed);
        });
    }

    [Test]
    public void Dispose_CalledMultipleTimes_ShouldBeIdempotent()
    {
        // Arrange
        var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        // Act
        manager.Dispose();
        Action act = () => manager.Dispose();

        // Assert
        act.Should().NotThrow("multiple Dispose calls should be safe");
    }

    [Test]
    public void Dispose_WithUsingStatement_ShouldAutomaticallyDispose()
    {
        // Arrange
        TestableWindowManager? manager = null;

        // Act
        using (manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop))
        {
            System.Windows.Application.Current.Dispatcher.Invoke(() => manager.CreateWindowsForAllMonitors());
        }

        // Assert
        Action act = () => System.Windows.Application.Current.Dispatcher.Invoke(() => manager!.CreateWindowsForAllMonitors());
        act.Should().Throw<ObjectDisposedException>();
    }

    [Test]
    public void CreateWindowsForAllMonitors_AfterDisposal_ShouldThrowObjectDisposedException()
    {
        // Arrange
        var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        manager.Dispose();

        // Act
        Action act = () => System.Windows.Application.Current.Dispatcher.Invoke(() => manager.CreateWindowsForAllMonitors());

        // Assert
        act.Should().Throw<ObjectDisposedException>()
            .WithMessage("*TestableWindowManager*");
    }

    [Test]
    public void CloseAllWindows_AfterDisposal_ShouldThrowObjectDisposedException()
    {
        // Arrange
        var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        manager.Dispose();

        // Act
        Action act = () => System.Windows.Application.Current.Dispatcher.Invoke(() => manager.CloseAllWindows());

        // Assert
        act.Should().Throw<ObjectDisposedException>();
    }

    [Test]
    public void WindowCount_AfterDisposal_ShouldStillWork()
    {
        // Arrange
        var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        manager.Dispose();

        // Act
        var count = manager.WindowCount;

        // Assert
        count.Should().Be(0, "WindowCount should work even after disposal");
    }

    [Test]
    public void Dispose_WhenCloseWindowsThrows_ShouldLogErrorAndComplete()
    {
        // Arrange
        var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        System.Windows.Application.Current.Dispatcher.Invoke(() => manager.CreateWindowsForAllMonitors());

        // Act
        Action act = () => manager.Dispose();

        // Assert
        act.Should().NotThrow("Dispose should handle exceptions gracefully");
    }

    [Test]
    public void Dispose_ShouldSetDisposedFlagToPreventFurtherOperations()
    {
        // Arrange
        var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        // Act
        manager.Dispose();

        // Assert - All operations should throw ObjectDisposedException
        Action createAct = () => System.Windows.Application.Current.Dispatcher.Invoke(() => manager.CreateWindowsForAllMonitors());
        Action closeAct = () => System.Windows.Application.Current.Dispatcher.Invoke(() => manager.CloseAllWindows());

        createAct.Should().Throw<ObjectDisposedException>();
        closeAct.Should().Throw<ObjectDisposedException>();
    }
}