using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.Windows.Threading;

namespace SafeKeyboard.Tests.Helpers;

/// <summary>
/// Provides a testable dispatcher for WPF threading tests.
/// </summary>
public class TestDispatcher
{
    private readonly Dispatcher dispatcher;

    public TestDispatcher()
    {
        // Create a dispatcher on the current thread for testing
        dispatcher = Dispatcher.CurrentDispatcher;
    }

    /// <summary>
    /// Gets the test dispatcher instance.
    /// </summary>
    public Dispatcher Dispatcher => dispatcher;

    /// <summary>
    /// Runs the dispatcher until all pending operations are processed.
    /// </summary>
    public void ProcessPendingEvents()
    {
        var frame = new DispatcherFrame();
        Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    /// <summary>
    /// Executes an action on the dispatcher and waits for completion.
    /// </summary>
    public void InvokeAndWait(Action action, TimeSpan timeout)
    {
        var completed = false;
        var exception = null as Exception;

        Dispatcher.BeginInvoke(() =>
        {
            try
            {
                action();
                completed = true;
            }
            catch (Exception ex)
            {
                exception = ex;
                completed = true;
            }
        });

        var stopwatch = Stopwatch.StartNew();
        while (!completed && stopwatch.Elapsed < timeout)
        {
            ProcessPendingEvents();
            Thread.Sleep(10);
        }

        if (exception != null)
            throw exception;

        if (!completed)
            throw new TimeoutException("Operation did not complete within timeout period");
    }
}