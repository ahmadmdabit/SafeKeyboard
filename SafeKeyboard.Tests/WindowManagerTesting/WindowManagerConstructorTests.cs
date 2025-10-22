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

namespace SafeKeyboard.Tests.WindowManagerTesting;



/// <summary>
/// Tests for WindowManager constructor and initialization.
/// </summary>
[TestFixture]
public class WindowManagerConstructorTests
{
    private Mock<ILogger<WindowManager>> mockLogger = null!;

    [SetUp]
    public void SetUp()
    {
        mockLogger = new Mock<ILogger<WindowManager>>();
    }

    [Test]
    public void Constructor_WithValidLogger_ShouldInitializeSuccessfully()
    {
        // Arrange & Act
        using var manager = new WindowManager(mockLogger.Object);

        // Assert
        manager.Should().NotBeNull();
        manager.WindowCount.Should().Be(0);
    }

    [Test]
    public void Constructor_WithNullLogger_ShouldThrowArgumentNullException()
    {
        // Arrange & Act
        Action act = () => new WindowManager(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("logger");
    }

    [Test]
    public void WindowCount_InitialState_ShouldBeZero()
    {
        // Arrange
        using var manager = new WindowManager(mockLogger.Object);

        // Act
        var count = manager.WindowCount;

        // Assert
        count.Should().Be(0, "no windows should be created initially");
    }

    [Test]
    public void WindowCount_ShouldBeThreadSafe()
    {
        // Arrange
        using var manager = new WindowManager(mockLogger.Object);
        var exceptions = new System.Collections.Concurrent.ConcurrentBag<Exception>();

        // Act - Access WindowCount from multiple threads
        var tasks = Enumerable.Range(0, 100).Select(_ => Task.Run(() =>
        {
            try
            {
                var count = manager.WindowCount;
            }
            catch (Exception ex)
            {
                exceptions.Add(ex);
            }
        })).ToArray();

        Task.WaitAll(tasks);

        // Assert
        exceptions.Should().BeEmpty("WindowCount should be thread-safe");
    }
}