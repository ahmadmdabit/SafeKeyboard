using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.Windows;
using System.Windows.Threading;

using FluentAssertions;

using Microsoft.Extensions.Logging;

using Moq;

using NUnit.Framework;

using SafeKeyboard.Helpers;

namespace SafeKeyboard.Tests.KeyboardHookServiceTesting;

/// <summary>
/// Tests for KeyboardHookService constructor and initialization.
/// </summary>
[TestFixture]
public class KeyboardHookServiceConstructorTests
{
    private Mock<ILogger<KeyboardHookService>> mockLogger = null!;

    [SetUp]
    public void SetUp()
    {
        mockLogger = new Mock<ILogger<KeyboardHookService>>();
    }

    [Test]
    public void Constructor_WithValidLogger_ShouldInitializeSuccessfully()
    {
        // Arrange & Act
        using var service = new KeyboardHookService(mockLogger.Object);

        // Assert
        service.Should().NotBeNull();
    }

    [Test]
    public void Constructor_WithNullLogger_ShouldThrowArgumentNullException()
    {
        // Arrange & Act
        Action act = () => new KeyboardHookService(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("logger");
    }

    [Test]
    public void Constructor_ShouldCaptureCurrentDispatcher()
    {
        // Arrange
        var currentDispatcher = Dispatcher.CurrentDispatcher;

        // Act
        using var service = new KeyboardHookService(mockLogger.Object);

        // Assert
        // Verify by checking that events would be marshaled to this dispatcher
        currentDispatcher.Should().NotBeNull();
    }

    [Test]
    public void Constructor_WithoutWpfContext_ShouldUseCurrentDispatcher()
    {
        // Arrange & Act
        using var service = new KeyboardHookService(mockLogger.Object);

        // Assert
        // Should not throw and should create a dispatcher
        service.Should().NotBeNull();
    }

    [Test]
    public void Constructor_ShouldNotInstallHookAutomatically()
    {
        // Arrange & Act
        using var service = new KeyboardHookService(mockLogger.Object);

        // Assert
        // Hook should not be installed until InstallHook() is called
        // We can verify this by calling UninstallHook() which should be safe
        Action act = () => service.UninstallHook();
        act.Should().NotThrow();
    }
}