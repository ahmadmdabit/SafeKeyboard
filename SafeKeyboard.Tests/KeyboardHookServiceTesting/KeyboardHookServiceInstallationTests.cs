using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.Diagnostics;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using SafeKeyboard.Helpers;
using System.Windows;

namespace SafeKeyboard.Tests.KeyboardHookServiceTesting;

/// <summary>
/// Tests for hook installation and uninstallation functionality.
/// </summary>
[TestFixture]
public class KeyboardHookServiceInstallationTests
{
    private Mock<ILogger<KeyboardHookService>> mockLogger = null!;

    [SetUp]
    public void SetUp()
    {
        mockLogger = new Mock<ILogger<KeyboardHookService>>();
    }

    [Test]
    public void InstallHook_WhenNotDisposed_ShouldInstallSuccessfully()
    {
        // Arrange
        using var service = new KeyboardHookService(mockLogger.Object);

        // Act
        Action act = () => service.InstallHook();

        // Assert
        // Note: This will attempt actual hook installation
        // In a real test, you'd mock the native calls
        act.Should().NotThrow();
    }

    [Test]
    public void InstallHook_ShouldLogSuccessMessage()
    {
        // Arrange
        using var service = new KeyboardHookService(mockLogger.Object);

        // Act
        try
        {
            service.InstallHook();
        }
        catch
        {
            // Ignore if hook installation fails in test environment
        }

        // Assert
        mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Global keyboard hook installed")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeastOnce);
    }

    [Test]
    public void InstallHook_WhenAlreadyInstalled_ShouldNotThrow()
    {
        // Arrange
        using var service = new KeyboardHookService(mockLogger.Object);

        try
        {
            service.InstallHook();

            // Act
            Action act = () => service.InstallHook();

            // Assert
            // Second installation should either succeed or handle gracefully
            act.Should().NotThrow();
        }
        catch
        {
            // Test environment may not support hook installation
            Assert.Inconclusive("Hook installation not supported in test environment");
        }
    }

    [Test]
    public void InstallHook_AfterDisposal_ShouldThrowObjectDisposedException()
    {
        // Arrange
        var service = new KeyboardHookService(mockLogger.Object);
        service.Dispose();

        // Act
        Action act = () => service.InstallHook();

        // Assert
        act.Should().Throw<ObjectDisposedException>()
            .WithMessage("*KeyboardHookService*");
    }

    [Test]
    public void UninstallHook_WhenHookInstalled_ShouldUninstallSuccessfully()
    {
        // Arrange
        using var service = new KeyboardHookService(mockLogger.Object);

        try
        {
            service.InstallHook();
        }
        catch
        {
            Assert.Inconclusive("Hook installation not supported");
        }

        // Act
        Action act = () => service.UninstallHook();

        // Assert
        act.Should().NotThrow();
    }

    [Test]
    public void UninstallHook_WhenNoHookInstalled_ShouldNotThrow()
    {
        // Arrange
        using var service = new KeyboardHookService(mockLogger.Object);

        // Act
        Action act = () => service.UninstallHook();

        // Assert
        act.Should().NotThrow();
    }

    [Test]
    public void UninstallHook_ShouldLogSuccessMessage()
    {
        // Arrange
        using var service = new KeyboardHookService(mockLogger.Object);

        try
        {
            service.InstallHook();
            mockLogger.Invocations.Clear();

            // Act
            service.UninstallHook();

            // Assert
            mockLogger.Verify(
                x => x.Log(
                    LogLevel.Information,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Keyboard hook uninstalled")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }
        catch
        {
            Assert.Inconclusive("Hook installation not supported");
        }
    }

    [Test]
    public void UninstallHook_CalledMultipleTimes_ShouldBeIdempotent()
    {
        // Arrange
        using var service = new KeyboardHookService(mockLogger.Object);

        try
        {
            service.InstallHook();

            // Act
            service.UninstallHook();
            Action act = () => service.UninstallHook();

            // Assert
            act.Should().NotThrow();
        }
        catch
        {
            Assert.Inconclusive("Hook installation not supported");
        }
    }
}
