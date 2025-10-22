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
/// Tests for modifier key state tracking (Ctrl, Alt).
/// </summary>
[TestFixture]
public class KeyboardHookServiceModifierKeyTests
{
    private Mock<ILogger<KeyboardHookService>> mockLogger = null!;

    [SetUp]
    public void SetUp()
    {
        mockLogger = new Mock<ILogger<KeyboardHookService>>();
    }

    [Test]
    public void ModifierKeys_LeftCtrl_ShouldBeTracked()
    {
        // Arrange
        using var service = new KeyboardHookService(mockLogger.Object);
        var hookCallbackMethod = typeof(KeyboardHookService)
            .GetMethod("HookCallback", BindingFlags.NonPublic | BindingFlags.Instance);

        using var ctrlDown = KeyboardEventSimulator.KeyDown(KeyboardEventSimulator.VK_LCONTROL);
        using var ctrlUp = KeyboardEventSimulator.KeyUp(KeyboardEventSimulator.VK_LCONTROL);

        // Act - Press Ctrl
        hookCallbackMethod!.Invoke(service, new object[] { ctrlDown.NCode, ctrlDown.WParam, ctrlDown.LParam });

        // Get private field value
        var isCtrlPressed = GetPrivateFieldValue<bool>(service, "isCtrlPressed");

        // Assert
        isCtrlPressed.Should().BeTrue("Left Ctrl key down should set isCtrlPressed to true");

        // Act - Release Ctrl
        hookCallbackMethod.Invoke(service, new object[] { ctrlUp.NCode, ctrlUp.WParam, ctrlUp.LParam });
        isCtrlPressed = GetPrivateFieldValue<bool>(service, "isCtrlPressed");

        // Assert
        isCtrlPressed.Should().BeFalse("Left Ctrl key up should set isCtrlPressed to false");
    }

    [Test]
    public void ModifierKeys_RightCtrl_ShouldBeTracked()
    {
        // Arrange
        using var service = new KeyboardHookService(mockLogger.Object);
        var hookCallbackMethod = typeof(KeyboardHookService)
            .GetMethod("HookCallback", BindingFlags.NonPublic | BindingFlags.Instance);

        using var ctrlDown = KeyboardEventSimulator.KeyDown(KeyboardEventSimulator.VK_RCONTROL);
        using var ctrlUp = KeyboardEventSimulator.KeyUp(KeyboardEventSimulator.VK_RCONTROL);

        // Act & Assert - Press
        hookCallbackMethod!.Invoke(service, new object[] { ctrlDown.NCode, ctrlDown.WParam, ctrlDown.LParam });
        var isCtrlPressed = GetPrivateFieldValue<bool>(service, "isCtrlPressed");
        isCtrlPressed.Should().BeTrue("Right Ctrl key should be tracked");

        // Act & Assert - Release
        hookCallbackMethod.Invoke(service, new object[] { ctrlUp.NCode, ctrlUp.WParam, ctrlUp.LParam });
        isCtrlPressed = GetPrivateFieldValue<bool>(service, "isCtrlPressed");
        isCtrlPressed.Should().BeFalse("Right Ctrl release should be tracked");
    }

    [Test]
    public void ModifierKeys_LeftAlt_ShouldBeTracked()
    {
        // Arrange
        using var service = new KeyboardHookService(mockLogger.Object);
        var hookCallbackMethod = typeof(KeyboardHookService)
            .GetMethod("HookCallback", BindingFlags.NonPublic | BindingFlags.Instance);

        using var altDown = KeyboardEventSimulator.SysKeyDown(KeyboardEventSimulator.VK_LMENU);
        using var altUp = KeyboardEventSimulator.SysKeyUp(KeyboardEventSimulator.VK_LMENU);

        // Act & Assert - Press
        hookCallbackMethod!.Invoke(service, new object[] { altDown.NCode, altDown.WParam, altDown.LParam });
        var isAltPressed = GetPrivateFieldValue<bool>(service, "isAltPressed");
        isAltPressed.Should().BeTrue("Left Alt key should be tracked");

        // Act & Assert - Release
        hookCallbackMethod.Invoke(service, new object[] { altUp.NCode, altUp.WParam, altUp.LParam });
        isAltPressed = GetPrivateFieldValue<bool>(service, "isAltPressed");
        isAltPressed.Should().BeFalse("Left Alt release should be tracked");
    }

    [Test]
    public void ModifierKeys_RightAlt_ShouldBeTracked()
    {
        // Arrange
        using var service = new KeyboardHookService(mockLogger.Object);
        var hookCallbackMethod = typeof(KeyboardHookService)
            .GetMethod("HookCallback", BindingFlags.NonPublic | BindingFlags.Instance);

        using var altDown = KeyboardEventSimulator.SysKeyDown(KeyboardEventSimulator.VK_RMENU);
        using var altUp = KeyboardEventSimulator.SysKeyUp(KeyboardEventSimulator.VK_RMENU);

        // Act & Assert
        hookCallbackMethod!.Invoke(service, new object[] { altDown.NCode, altDown.WParam, altDown.LParam });
        var isAltPressed = GetPrivateFieldValue<bool>(service, "isAltPressed");
        isAltPressed.Should().BeTrue("Right Alt key should be tracked");

        hookCallbackMethod.Invoke(service, new object[] { altUp.NCode, altUp.WParam, altUp.LParam });
        isAltPressed = GetPrivateFieldValue<bool>(service, "isAltPressed");
        isAltPressed.Should().BeFalse("Right Alt release should be tracked");
    }

    [Test]
    public void ModifierKeys_BothCtrlAndAlt_ShouldBeTrackedIndependently()
    {
        // Arrange
        using var service = new KeyboardHookService(mockLogger.Object);
        var hookCallbackMethod = typeof(KeyboardHookService)
            .GetMethod("HookCallback", BindingFlags.NonPublic | BindingFlags.Instance);

        using var ctrlDown = KeyboardEventSimulator.KeyDown(KeyboardEventSimulator.VK_LCONTROL);
        using var altDown = KeyboardEventSimulator.SysKeyDown(KeyboardEventSimulator.VK_LMENU);
        using var ctrlUp = KeyboardEventSimulator.KeyUp(KeyboardEventSimulator.VK_LCONTROL);

        // Act - Press Ctrl
        hookCallbackMethod!.Invoke(service, new object[] { ctrlDown.NCode, ctrlDown.WParam, ctrlDown.LParam });
        var isCtrlPressed = GetPrivateFieldValue<bool>(service, "isCtrlPressed");
        var isAltPressed = GetPrivateFieldValue<bool>(service, "isAltPressed");

        // Assert
        isCtrlPressed.Should().BeTrue();
        isAltPressed.Should().BeFalse();

        // Act - Press Alt (while Ctrl is held)
        hookCallbackMethod.Invoke(service, new object[] { altDown.NCode, altDown.WParam, altDown.LParam });
        isCtrlPressed = GetPrivateFieldValue<bool>(service, "isCtrlPressed");
        isAltPressed = GetPrivateFieldValue<bool>(service, "isAltPressed");

        // Assert
        isCtrlPressed.Should().BeTrue();
        isAltPressed.Should().BeTrue();

        // Act - Release Ctrl (Alt still held)
        hookCallbackMethod.Invoke(service, new object[] { ctrlUp.NCode, ctrlUp.WParam, ctrlUp.LParam });
        isCtrlPressed = GetPrivateFieldValue<bool>(service, "isCtrlPressed");
        isAltPressed = GetPrivateFieldValue<bool>(service, "isAltPressed");

        // Assert
        isCtrlPressed.Should().BeFalse();
        isAltPressed.Should().BeTrue();
    }

    [Test]
    public void ModifierKeys_StateReset_AfterKeySequence()
    {
        // Arrange
        using var service = new KeyboardHookService(mockLogger.Object);
        var hookCallbackMethod = typeof(KeyboardHookService)
            .GetMethod("HookCallback", BindingFlags.NonPublic | BindingFlags.Instance);

        using var ctrlDown = KeyboardEventSimulator.KeyDown(KeyboardEventSimulator.VK_LCONTROL);
        using var altDown = KeyboardEventSimulator.SysKeyDown(KeyboardEventSimulator.VK_LMENU);
        using var f4Down = KeyboardEventSimulator.KeyDown(KeyboardEventSimulator.VK_F4);
        using var ctrlUp = KeyboardEventSimulator.KeyUp(KeyboardEventSimulator.VK_LCONTROL);
        using var altUp = KeyboardEventSimulator.SysKeyUp(KeyboardEventSimulator.VK_LMENU);
        using var f4Up = KeyboardEventSimulator.KeyUp(KeyboardEventSimulator.VK_F4);

        // Act - Full key sequence
        hookCallbackMethod!.Invoke(service, new object[] { ctrlDown.NCode, ctrlDown.WParam, ctrlDown.LParam });
        hookCallbackMethod.Invoke(service, new object[] { altDown.NCode, altDown.WParam, altDown.LParam });
        hookCallbackMethod.Invoke(service, new object[] { f4Down.NCode, f4Down.WParam, f4Down.LParam });
        hookCallbackMethod.Invoke(service, new object[] { f4Up.NCode, f4Up.WParam, f4Up.LParam });
        hookCallbackMethod.Invoke(service, new object[] { altUp.NCode, altUp.WParam, altUp.LParam });
        hookCallbackMethod.Invoke(service, new object[] { ctrlUp.NCode, ctrlUp.WParam, ctrlUp.LParam });

        // Assert - All modifiers released
        var isCtrlPressed = GetPrivateFieldValue<bool>(service, "isCtrlPressed");
        var isAltPressed = GetPrivateFieldValue<bool>(service, "isAltPressed");

        isCtrlPressed.Should().BeFalse("Ctrl should be released after sequence");
        isAltPressed.Should().BeFalse("Alt should be released after sequence");
    }

    private T GetPrivateFieldValue<T>(object obj, string fieldName)
    {
        var field = obj.GetType().GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);
        field.Should().NotBeNull($"Field '{fieldName}' should exist");
        return (T)field!.GetValue(obj)!;
    }
}
