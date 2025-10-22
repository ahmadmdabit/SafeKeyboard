using System.Collections.Concurrent;
using System.Reflection;
using System.Windows;

using FluentAssertions;

using Microsoft.Extensions.Logging;

using Moq;

using SafeKeyboard.Helpers;
using SafeKeyboard.Tests.KeyboardHookServiceTesting.Helpers;

namespace SafeKeyboard.Tests.KeyboardHookServiceTesting;

/// <summary>
/// Tests for thread safety of the KeyboardHookService.
/// </summary>
[TestFixture]
public class KeyboardHookServiceThreadSafetyTests
{
    private Mock<ILogger<KeyboardHookService>> mockLogger = null!;

    [SetUp]
    public void SetUp()
    {
        mockLogger = new Mock<ILogger<KeyboardHookService>>();
    }
    [Test]
    public void HookCallback_FromMultipleThreads_ShouldHandleConcurrentCalls()
    {
        // Arrange
        using var service = new KeyboardHookService(mockLogger.Object);
        var hookCallbackMethod = typeof(KeyboardHookService)
            .GetMethod("HookCallback", BindingFlags.NonPublic | BindingFlags.Instance);

        var exceptions = new ConcurrentBag<Exception>();
        var callCount = 100;
        var threads = new List<Thread>();

        // Act - Simulate concurrent hook callbacks from multiple threads
        for (int i = 0; i < callCount; i++)
        {
            var thread = new Thread(() =>
            {
                try
                {
                    using var keyDown = KeyboardEventSimulator.KeyDown(KeyboardEventSimulator.VK_A);
                    hookCallbackMethod!.Invoke(service, new object[] { 0, keyDown.WParam, keyDown.LParam });
                }
                catch (Exception ex)
                {
                    exceptions.Add(ex);
                }
            });

            threads.Add(thread);
            thread.Start();
        }

        // Wait for all threads to complete
        foreach (var thread in threads)
        {
            thread.Join(TimeSpan.FromSeconds(5));
        }

        // Assert
        exceptions.Should().BeEmpty("No exceptions should occur during concurrent access");
    }

    [Test]
    public void ModifierKeyState_ConcurrentAccess_ShouldBeThreadSafe()
    {
        // Arrange
        using var service = new KeyboardHookService(mockLogger.Object);
        var hookCallbackMethod = typeof(KeyboardHookService)
            .GetMethod("HookCallback", BindingFlags.NonPublic | BindingFlags.Instance);

        var exceptions = new ConcurrentBag<Exception>();
        var iterationCount = 50;

        // Act - Rapidly toggle Ctrl key state from multiple threads
        var tasks = new List<Task>();
        for (int i = 0; i < iterationCount; i++)
        {
            tasks.Add(Task.Run(() =>
            {
                try
                {
                    using var ctrlDown = KeyboardEventSimulator.KeyDown(KeyboardEventSimulator.VK_LCONTROL);
                    using var ctrlUp = KeyboardEventSimulator.KeyUp(KeyboardEventSimulator.VK_LCONTROL);

                    hookCallbackMethod!.Invoke(service, new object[] { 0, ctrlDown.WParam, ctrlDown.LParam });
                    hookCallbackMethod.Invoke(service, new object[] { 0, ctrlUp.WParam, ctrlUp.LParam });
                }
                catch (Exception ex)
                {
                    exceptions.Add(ex);
                }
            }));
        }

        Task.WaitAll(tasks.ToArray(), TimeSpan.FromSeconds(10));

        // Assert
        exceptions.Should().BeEmpty("Thread-safe access to modifier state should not throw");
    }

    [Test]
    public void EventRaising_FromMultipleThreads_ShouldBeMarshaled()
    {
        // Arrange
        using var service = new KeyboardHookService(mockLogger.Object);
        var eventCallCount = 0;
        var callThreadIds = new ConcurrentBag<int>();

        service.OnShutdownRequested += (sender, e) =>
        {
            Interlocked.Increment(ref eventCallCount);
            callThreadIds.Add(Thread.CurrentThread.ManagedThreadId);
        };

        var hookCallbackMethod = typeof(KeyboardHookService)
            .GetMethod("HookCallback", BindingFlags.NonPublic | BindingFlags.Instance);

        // Act - Simulate Ctrl+Alt+F4 from background thread
        var backgroundThread = new Thread(() =>
        {
            using var ctrlDown = KeyboardEventSimulator.KeyDown(KeyboardEventSimulator.VK_LCONTROL);
            using var altDown = KeyboardEventSimulator.SysKeyDown(KeyboardEventSimulator.VK_LMENU);
            using var f4Down = KeyboardEventSimulator.KeyDown(KeyboardEventSimulator.VK_F4);

            hookCallbackMethod!.Invoke(service, new object[] { 0, ctrlDown.WParam, ctrlDown.LParam });
            hookCallbackMethod.Invoke(service, new object[] { 0, altDown.WParam, altDown.LParam });
            hookCallbackMethod.Invoke(service, new object[] { 0, f4Down.WParam, f4Down.LParam });
        });

        backgroundThread.Start();
        backgroundThread.Join(TimeSpan.FromSeconds(2));

        // Process dispatcher events
        var frame = new System.Windows.Threading.DispatcherFrame();
        System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(
            System.Windows.Threading.DispatcherPriority.Background,
            new Action(() => frame.Continue = false));
        System.Windows.Threading.Dispatcher.PushFrame(frame);

        Thread.Sleep(200); // Allow time for dispatcher

        // Assert
        eventCallCount.Should().BeGreaterThan(0, "Event should be raised");
    }

    [Test]
    public void DisposeFromMultipleThreads_ShouldBeThreadSafe()
    {
        // Arrange
        var service = new KeyboardHookService(mockLogger.Object);
        var exceptions = new ConcurrentBag<Exception>();

        // Act - Attempt to dispose from multiple threads simultaneously
        var tasks = Enumerable.Range(0, 10).Select(_ => Task.Run(() =>
        {
            try
            {
                service.Dispose();
            }
            catch (Exception ex)
            {
                exceptions.Add(ex);
            }
        })).ToArray();

        Task.WaitAll(tasks, TimeSpan.FromSeconds(5));

        // Assert
        exceptions.Should().BeEmpty("Concurrent disposal should be safe");
    }
}