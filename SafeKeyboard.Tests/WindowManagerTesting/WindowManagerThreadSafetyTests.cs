using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Concurrent;

using FluentAssertions;

using Microsoft.Extensions.Logging;

using Moq;

using NUnit.Framework;

using SafeKeyboard.Helpers;
using SafeKeyboard.Tests.Helpers;
using SafeKeyboard.Tests.WindowManagerTesting.Helpers;

namespace SafeKeyboard.Tests.WindowManagerTesting;



/// <summary>
/// Tests for thread safety and dispatcher marshaling.
/// </summary>
[TestFixture]
public class WindowManagerThreadSafetyTests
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
    public void CreateWindowsForAllMonitors_FromBackgroundThread_ShouldMarshalToUIThread()
    {
        // Arrange
        using var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        var threadId = -1;
        var uiThreadId = System.Windows.Application.Current.Dispatcher.Invoke(() => Thread.CurrentThread.ManagedThreadId);

        // Act - Call from background thread
        var task = Task.Run(() =>
        {
            threadId = Thread.CurrentThread.ManagedThreadId;
            manager.CreateWindowsForAllMonitors();
        });

        task.Wait(TimeSpan.FromSeconds(5));

        // Assert
        threadId.Should().NotBe(uiThreadId, "should be called from background thread");
        manager.WindowCount.Should().Be(1, "window should still be created via dispatcher");
    }

    [Test]
    public void CloseAllWindows_FromBackgroundThread_ShouldMarshalToUIThread()
    {
        // Arrange
        using var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        System.Windows.Application.Current.Dispatcher.Invoke(() => manager.CreateWindowsForAllMonitors());

        // Act - Close from background thread
        var task = Task.Run(() => manager.CloseAllWindows());
        task.Wait(TimeSpan.FromSeconds(5));

        // Assert
        manager.WindowCount.Should().Be(0);
    }

    [Test]
    public void WindowCount_ConcurrentAccess_ShouldBeThreadSafe()
    {
        // Arrange
        using var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        System.Windows.Application.Current.Dispatcher.Invoke(() => manager.CreateWindowsForAllMonitors());

        var exceptions = new ConcurrentBag<Exception>();
        var counts = new ConcurrentBag<int>();

        // Act - Access from multiple threads
        var tasks = Enumerable.Range(0, 100).Select(_ => Task.Run(() =>
        {
            try
            {
                var count = manager.WindowCount;
                counts.Add(count);
            }
            catch (Exception ex)
            {
                exceptions.Add(ex);
            }
        })).ToArray();

        Task.WaitAll(tasks);

        // Assert
        exceptions.Should().BeEmpty();
        counts.Should().OnlyContain(c => c == 1, "count should be consistent");
    }

    [Test]
    public void ConcurrentCreateAndClose_ShouldBeThreadSafe()
    {
        // Arrange
        mockNativeInterop.AddMockMonitor(1920, 0, 1920, 1080);

        using var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        var exceptions = new ConcurrentBag<Exception>();

        // Act - Concurrent create and close operations
        var tasks = new List<Task>();

        for (int i = 0; i < 10; i++)
        {
            tasks.Add(Task.Run(() =>
            {
                try
                {
                    manager.CreateWindowsForAllMonitors();
                    Thread.Sleep(10);
                    manager.CloseAllWindows();
                }
                catch (Exception ex)
                {
                    exceptions.Add(ex);
                }
            }));
        }

        Task.WaitAll(tasks.ToArray(), TimeSpan.FromSeconds(10));

        // Assert
        exceptions.Should().BeEmpty("operations should be thread-safe");
    }

    [Test]
    public void CreateWindows_WhileAnotherThreadIsCreating_ShouldBeSerialize()
    {
        // Arrange
        using var manager = new TestableWindowManager(
            mockLogger.Object,
            mockWindowFactory,
            mockNativeInterop);

        var createCount = 0;
        var exceptions = new ConcurrentBag<Exception>();

        // Act - Multiple threads trying to create windows simultaneously
        var tasks = Enumerable.Range(0, 5).Select(_ => Task.Run(() =>
        {
            try
            {
                manager.CreateWindowsForAllMonitors();
                Interlocked.Increment(ref createCount);
            }
            catch (Exception ex)
            {
                exceptions.Add(ex);
            }
        })).ToArray();

        Task.WaitAll(tasks, TimeSpan.FromSeconds(10));

        // Assert
        exceptions.Should().BeEmpty();
        createCount.Should().Be(5, "all create operations should complete");
        manager.WindowCount.Should().Be(1, "only one set of windows should exist");
    }
}
