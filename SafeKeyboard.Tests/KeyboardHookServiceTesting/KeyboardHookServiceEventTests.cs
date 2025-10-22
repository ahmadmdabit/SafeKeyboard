using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using SafeKeyboard.Helpers;
using SafeKeyboard.Tests.Helpers;
using SafeKeyboard.Tests.KeyboardHookServiceTesting.Helpers;

namespace SafeKeyboard.Tests.KeyboardHookServiceTesting;

/// <summary>
/// Tests for keyboard event processing and shutdown event firing.
/// </summary>
[TestFixture]
public class KeyboardHookServiceEventTests
{
    private Mock<ILogger<KeyboardHookService>> mockLogger = null!;
    private TestDispatcher? testDispatcher;

    [SetUp]
    public void SetUp()
    {
        mockLogger = new Mock<ILogger<KeyboardHookService>>();
        testDispatcher = new TestDispatcher();
    }

    [Test]
    public void HookCallback_WithCtrlAltF4_ShouldRaiseShutdownEvent()
    {
        // Arrange
        using var service = new KeyboardHookService(mockLogger.Object);
        var shutdownEventRaised = false;
        service.OnShutdownRequested += (sender, e) => shutdownEventRaised = true;

        // Get the private HookCallback method
        var hookCallbackMethod = typeof(KeyboardHookService)
            .GetMethod("HookCallback", BindingFlags.NonPublic | BindingFlags.Instance);

        hookCallbackMethod.Should().NotBeNull("HookCallback method should exist");

        // Simulate key presses: Ctrl down, Alt down, F4 down
        using var ctrlDown = KeyboardEventSimulator.KeyDown(KeyboardEventSimulator.VK_LCONTROL);
        using var altDown = KeyboardEventSimulator.SysKeyDown(KeyboardEventSimulator.VK_LMENU);
        using var f4Down = KeyboardEventSimulator.KeyDown(KeyboardEventSimulator.VK_F4);

        // Act
        hookCallbackMethod!.Invoke(service, new object[] { ctrlDown.NCode, ctrlDown.WParam, ctrlDown.LParam });
        hookCallbackMethod.Invoke(service, new object[] { altDown.NCode, altDown.WParam, altDown.LParam });
        hookCallbackMethod.Invoke(service, new object[] { f4Down.NCode, f4Down.WParam, f4Down.LParam });

        // Process dispatcher events
        testDispatcher?.ProcessPendingEvents();
        Thread.Sleep(100); // Give time for async dispatcher invoke

        // Assert
        shutdownEventRaised.Should().BeTrue("Ctrl+Alt+F4 should raise shutdown event");
    }

    [Test]
    public void HookCallback_WithOnlyCtrl_ShouldNotRaiseShutdownEvent()
    {
        // Arrange
        using var service = new KeyboardHookService(mockLogger.Object);
        var shutdownEventRaised = false;
        service.OnShutdownRequested += (sender, e) => shutdownEventRaised = true;

        var hookCallbackMethod = typeof(KeyboardHookService)
            .GetMethod("HookCallback", BindingFlags.NonPublic | BindingFlags.Instance);

        using var ctrlDown = KeyboardEventSimulator.KeyDown(KeyboardEventSimulator.VK_LCONTROL);

        // Act
        hookCallbackMethod!.Invoke(service, new object[] { ctrlDown.NCode, ctrlDown.WParam, ctrlDown.LParam });
        testDispatcher?.ProcessPendingEvents();
        Thread.Sleep(50);

        // Assert
        shutdownEventRaised.Should().BeFalse("Ctrl alone should not raise shutdown event");
    }

    [Test]
    public void HookCallback_WithRegularKey_ShouldNotRaiseShutdownEvent()
    {
        // Arrange
        using var service = new KeyboardHookService(mockLogger.Object);
        var shutdownEventRaised = false;
        service.OnShutdownRequested += (sender, e) => shutdownEventRaised = true;

        var hookCallbackMethod = typeof(KeyboardHookService)
            .GetMethod("HookCallback", BindingFlags.NonPublic | BindingFlags.Instance);

        using var keyDown = KeyboardEventSimulator.KeyDown(KeyboardEventSimulator.VK_A);

        // Act
        hookCallbackMethod!.Invoke(service, new object[] { keyDown.NCode, keyDown.WParam, keyDown.LParam });
        testDispatcher?.ProcessPendingEvents();
        Thread.Sleep(50);

        // Assert
        shutdownEventRaised.Should().BeFalse("Regular key should not raise shutdown event");
    }

    [Test]
    public void HookCallback_WithNegativeNCode_ShouldNotProcessKey()
    {
        // Arrange
        using var service = new KeyboardHookService(mockLogger.Object);
        var shutdownEventRaised = false;
        service.OnShutdownRequested += (sender, e) => shutdownEventRaised = true;

        var hookCallbackMethod = typeof(KeyboardHookService)
            .GetMethod("HookCallback", BindingFlags.NonPublic | BindingFlags.Instance);

        using var keyDown = KeyboardEventSimulator.KeyDown(KeyboardEventSimulator.VK_F4);

        // Act - nCode < 0 should skip processing
        var result = hookCallbackMethod!.Invoke(service, new object[] { -1, keyDown.WParam, keyDown.LParam });

        // Assert
        shutdownEventRaised.Should().BeFalse("Negative nCode should not process key");
    }

    [Test]
    public void HookCallback_ShouldSuppressAllKeys()
    {
        // Arrange
        using var service = new KeyboardHookService(mockLogger.Object);

        var hookCallbackMethod = typeof(KeyboardHookService)
            .GetMethod("HookCallback", BindingFlags.NonPublic | BindingFlags.Instance);

        using var keyDown = KeyboardEventSimulator.KeyDown(KeyboardEventSimulator.VK_A);

        // Act
        var result = (nint)hookCallbackMethod!.Invoke(service, new object[] { 0, keyDown.WParam, keyDown.LParam })!;

        // Assert
        result.Should().Be(new nint(1), "All keys should be suppressed (return 1)");
    }

    [Test]
    public void OnShutdownRequested_WithMultipleSubscribers_ShouldNotifyAll()
    {
        // Arrange
        using var service = new KeyboardHookService(mockLogger.Object);
        var subscriber1Called = false;
        var subscriber2Called = false;

        service.OnShutdownRequested += (sender, e) => subscriber1Called = true;
        service.OnShutdownRequested += (sender, e) => subscriber2Called = true;

        var hookCallbackMethod = typeof(KeyboardHookService)
            .GetMethod("HookCallback", BindingFlags.NonPublic | BindingFlags.Instance);

        // Simulate Ctrl+Alt+F4
        using var ctrlDown = KeyboardEventSimulator.KeyDown(KeyboardEventSimulator.VK_LCONTROL);
        using var altDown = KeyboardEventSimulator.SysKeyDown(KeyboardEventSimulator.VK_LMENU);
        using var f4Down = KeyboardEventSimulator.KeyDown(KeyboardEventSimulator.VK_F4);

        // Act
        hookCallbackMethod!.Invoke(service, new object[] { ctrlDown.NCode, ctrlDown.WParam, ctrlDown.LParam });
        hookCallbackMethod.Invoke(service, new object[] { altDown.NCode, altDown.WParam, altDown.LParam });
        hookCallbackMethod.Invoke(service, new object[] { f4Down.NCode, f4Down.WParam, f4Down.LParam });

        testDispatcher?.ProcessPendingEvents();
        Thread.Sleep(100);

        // Assert
        subscriber1Called.Should().BeTrue("First subscriber should be notified");
        subscriber2Called.Should().BeTrue("Second subscriber should be notified");
    }

    [Test]
    public void HookCallback_ShouldLogShutdownDetection()
    {
        // Arrange
        using var service = new KeyboardHookService(mockLogger.Object);

        var hookCallbackMethod = typeof(KeyboardHookService)
            .GetMethod("HookCallback", BindingFlags.NonPublic | BindingFlags.Instance);

        using var ctrlDown = KeyboardEventSimulator.KeyDown(KeyboardEventSimulator.VK_LCONTROL);
        using var altDown = KeyboardEventSimulator.SysKeyDown(KeyboardEventSimulator.VK_LMENU);
        using var f4Down = KeyboardEventSimulator.KeyDown(KeyboardEventSimulator.VK_F4);

        // Act
        hookCallbackMethod!.Invoke(service, new object[] { ctrlDown.NCode, ctrlDown.WParam, ctrlDown.LParam });
        hookCallbackMethod.Invoke(service, new object[] { altDown.NCode, altDown.WParam, altDown.LParam });
        hookCallbackMethod.Invoke(service, new object[] { f4Down.NCode, f4Down.WParam, f4Down.LParam });

        Thread.Sleep(100);

        // Assert
        mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Ctrl+Alt+F4 detected")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeastOnce);
    }
}