using System.Windows;
using System.Windows.Threading;

namespace SafeKeyboard.Tests.WindowManagerTesting.Helpers;

/// <summary>
/// Helper for WPF threading in tests. Ensures a single Application instance is shared across all tests.
/// </summary>
public class WpfTestContext : IDisposable
{
    // Static fields to hold the single WPF Application and Dispatcher instance
    private static Application? _application;
    private static Thread? _uiThread;
    private static Dispatcher? _dispatcher;
    private static readonly object Lock = new object();
    private static readonly AutoResetEvent DispatcherReadyEvent = new(false);

    public Dispatcher Dispatcher => _dispatcher ?? throw new InvalidOperationException("Dispatcher not initialized");

    public void Initialize()
    {
        lock (Lock)
        {
            // Only initialize if the application hasn't been created yet
            if (_application == null)
            {
                _uiThread = new Thread(() =>
                {
                    try
                    {
                        // Create WPF application on STA thread
                        _application = new Application();
                        _dispatcher = Dispatcher.CurrentDispatcher;

                        DispatcherReadyEvent.Set();

                        // Run dispatcher
                        Dispatcher.Run();
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error in WPF thread: {ex}");
                        DispatcherReadyEvent.Set(); // Set event even on error to unblock waiting thread
                        throw;
                    }
                });

                _uiThread.SetApartmentState(ApartmentState.STA);
                _uiThread.IsBackground = true;
                _uiThread.Start();

                // Wait for dispatcher to be ready
                if (!DispatcherReadyEvent.WaitOne(TimeSpan.FromSeconds(10)))
                {
                    throw new InvalidOperationException("WPF context initialization timed out");
                }

                // Ensure the application shuts down when the test process exits
                AppDomain.CurrentDomain.ProcessExit += (s, e) =>
                {
                    _dispatcher?.InvokeShutdown();
                };
            }
        }
    }

    public T Invoke<T>(Func<T> action)
    {
        return Dispatcher.Invoke(action);
    }

    public void Invoke(Action action)
    {
        Dispatcher.Invoke(action);
    }

    public void ProcessEvents()
    {
        Dispatcher.Invoke(() => { }, DispatcherPriority.Background);
    }

    public void Dispose()
    {
        // Dispose is now a no-op. The shared Application will be shut down on process exit.
        GC.SuppressFinalize(this);
    }
}