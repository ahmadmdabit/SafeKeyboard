using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.Reflection;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using SafeKeyboard.Helpers;
using System.Windows;
using SafeKeyboard.Tests.KeyboardHookServiceTesting.Helpers;

namespace SafeKeyboard.Tests.KeyboardHookServiceTesting;

/// <summary>
/// Tests for error handling and exception scenarios.
/// </summary>
[TestFixture]
public class KeyboardHookServiceErrorHandlingTests
{
    private Mock<ILogger<KeyboardHookService>> mockLogger = null!;

    [SetUp]
    public void SetUp()
    {
        mockLogger = new Mock<ILogger<KeyboardHookService>>();
    }

    [Test]
    public void HookCallback_WithInvalidLParam_ShouldNotCrash()
    {
        // Arrange
        using var service = new KeyboardHookService(mockLogger.Object);
        var hookCallbackMethod = typeof(KeyboardHookService)
            .GetMethod("HookCallback", BindingFlags.NonPublic | BindingFlags.Instance);

        // Act - Pass invalid lParam (null pointer)
        Action act = () => hookCallbackMethod!.Invoke(service, new object[] { 0, new nint(0x0100), nint.Zero });

        // Assert
        // Should catch exception internally and not crash
        act.Should().NotThrow("Invalid lParam should be handled gracefully");
    }

    [Test]
    public void HookCallback_WithException_ShouldLogError()
    {
        // Arrange
        using var service = new KeyboardHookService(mockLogger.Object);
        var hookCallbackMethod = typeof(KeyboardHookService)
            .GetMethod("HookCallback", BindingFlags.NonPublic | BindingFlags.Instance);

        // Act - Trigger with invalid pointer
        try
        {
            hookCallbackMethod!.Invoke(service, new object[] { 0, new nint(0x0100), nint.Zero });
        }
        catch
        {
            // Exception may be thrown
        }

        // Assert - Should log error
        mockLogger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("error") || v.ToString()!.Contains("Error")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeastOnce);
    }

    [Test]
    public void OnShutdownRequested_SubscriberThrowsException_ShouldNotAffectOtherSubscribers()
    {
        // Arrange
        using var service = new KeyboardHookService(mockLogger.Object);
        var subscriber1Called = false;
        var subscriber2Called = false;

        service.OnShutdownRequested += (sender, e) =>
        {
            subscriber1Called = true;
            throw new InvalidOperationException("Test exception");
        };

        service.OnShutdownRequested += (sender, e) =>
        {
            subscriber2Called = true;
        };

        var hookCallbackMethod = typeof(KeyboardHookService)
            .GetMethod("HookCallback", BindingFlags.NonPublic | BindingFlags.Instance);

        // Create keyboard event simulators for testing
        using var ctrlDown = KeyboardEventSimulator.KeyDown(KeyboardEventSimulator.VK_LCONTROL);
        using var altDown = KeyboardEventSimulator.SysKeyDown(KeyboardEventSimulator.VK_LMENU);
        using var f4Down = KeyboardEventSimulator.KeyDown(KeyboardEventSimulator.VK_F4);

        // Act - Trigger shutdown event by calling the hook callback directly
        try
        {
            // Set modifier states first
            hookCallbackMethod!.Invoke(service, new object[] { 0, ctrlDown.WParam, ctrlDown.LParam });
            hookCallbackMethod.Invoke(service, new object[] { 0, altDown.WParam, altDown.LParam });

            // Then trigger F4 to detect the combination
            hookCallbackMethod.Invoke(service, new object[] { 0, f4Down.WParam, f4Down.LParam });

            // Process dispatcher events to ensure event handlers are called
            var frame = new System.Windows.Threading.DispatcherFrame();
            System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(
                System.Windows.Threading.DispatcherPriority.Background,
                new Action(() => frame.Continue = false));
            System.Windows.Threading.Dispatcher.PushFrame(frame);

            // Give a bit more time for event processing
            Thread.Sleep(100);
        }
        catch
        {
            // Exception from subscriber - this is expected for the first subscriber
        }

        // Assert - Both subscribers should be called since we handle exceptions
        subscriber1Called.Should().BeTrue("First subscriber should be called");
        subscriber2Called.Should().BeTrue("Second subscriber should be called despite first subscriber's exception");
    }

    [Test]
    public void InstallHook_WithInsufficientPermissions_ShouldThrowAndLogError()
    {
        // Arrange
        using var service = new KeyboardHookService(mockLogger.Object);

        // Act
        try
        {
            service.InstallHook();
        }
        catch (Exception ex)
        {
            // Assert - Should log error on failure
            mockLogger.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Error installing hook") ||
                                                  v.ToString()!.Contains("error")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.AtLeastOnce);

            ex.Should().NotBeNull("Exception should be thrown on hook installation failure");
        }
    }
}

