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
/// Tests for exception handling scenarios.
/// </summary>

[TestFixture]
public class WindowManagerExceptionHandlingTests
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
    public void CreateWindowsForAllMonitors_WhenNoMonitors_ShouldThrowNoMonitorsDetectedException()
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
            .WithMessage("No monitors were detected on this system.");
    }

    [Test]
    public void CreateWindowsForAllMonitors_WhenNoMonitors_ShouldLogError()
    {
        // Arrange
        using var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        // Act
        try
        {
            System.Windows.Application.Current.Dispatcher.Invoke(() => manager.CreateWindowsForAllMonitors());
        }
        catch (NoMonitorsDetectedException)
        {
            // Expected
        }

        // Assert
        mockLogger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("No monitors detected")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Test]
    public void CreateWindowsForAllMonitors_WhenWindowCreationFails_ShouldThrowInvalidOperationException()
    {
        // Arrange
        mockNativeInterop.AddMockMonitor(0, 0, 1920, 1080);
        mockWindowFactory.ShouldThrowOnCreate = true;

        using var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        // Act
        Action act = () => System.Windows.Application.Current.Dispatcher.Invoke(() => manager.CreateWindowsForAllMonitors());

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("Failed to create windows for monitors.")
            .WithInnerException<InvalidOperationException>();
    }

    [Test]
    public void CreateWindowsForAllMonitors_WhenWindowCreationFails_ShouldCleanupPartialWindows()
    {
        // Arrange
        mockNativeInterop.AddMockMonitor(0, 0, 1920, 1080);
        mockNativeInterop.AddMockMonitor(1920, 0, 1920, 1080);

        mockWindowFactory = new MockWindowFactory();

        using var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        // Act - Make second window fail
        mockWindowFactory.ShouldThrowOnCreate = false;

        try
        {
            System.Windows.Application.Current.Dispatcher.Invoke(() => manager.CreateWindowsForAllMonitors());
        }
        catch
        {
            // Expected
        }

        // Assert
        manager.WindowCount.Should().Be(0, "failed windows should be cleaned up");
    }

    [Test]
    public void CreateWindowsForAllMonitors_WhenExceptionOccurs_ShouldLogError()
    {
        // Arrange
        mockNativeInterop.AddMockMonitor(0, 0, 1920, 1080);
        mockWindowFactory.ShouldThrowOnCreate = true;

        using var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        // Act
        try
        {
            System.Windows.Application.Current.Dispatcher.Invoke(() => manager.CreateWindowsForAllMonitors());
        }
        catch
        {
            // Expected
        }

        // Assert
        mockLogger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Error creating windows")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Test]
    public void NoMonitorsDetectedException_Constructors_ShouldWorkCorrectly()
    {
        // Test default constructor
        var ex1 = new NoMonitorsDetectedException();
        ex1.Message.Should().Contain("No monitors were detected");

        // Test constructor with message
        var ex2 = new NoMonitorsDetectedException("Custom message");
        ex2.Message.Should().Be("Custom message");

        // Test constructor with message and inner exception
        var innerEx = new InvalidOperationException("Inner");
        var ex3 = new NoMonitorsDetectedException("Custom message", innerEx);
        ex3.Message.Should().Be("Custom message");
        ex3.InnerException.Should().Be(innerEx);
    }
}