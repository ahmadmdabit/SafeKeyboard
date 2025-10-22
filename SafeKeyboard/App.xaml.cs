using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using SafeKeyboard.Helpers;

using Serilog;
using Serilog.Events;

namespace SafeKeyboard;

/// <summary>
/// Main application class for SafeKeyboard, providing application lifecycle management,
/// dependency injection, and global keyboard hook functionality.
/// </summary>
/// <remarks>
/// <para>
/// This class initializes the application host with dependency injection, configures Serilog
/// for structured logging, and manages the lifecycle of core services including the keyboard
/// hook service and window manager.
/// </para>
/// <para>
/// The application creates fullscreen windows across all monitors and installs a global
/// keyboard hook to intercept and handle keyboard input.
/// </para>
/// <para>
/// <strong>Initialization Order:</strong>
/// <list type="number">
/// <item>Serilog bootstrap logger configuration</item>
/// <item>Dependency injection container setup</item>
/// <item>Service resolution and initialization</item>
/// <item>Fullscreen window creation</item>
/// <item>Global keyboard hook installation</item>
/// </list>
/// </para>
/// </remarks>
/// <example>
/// The App.xaml should reference this class:
/// <code>
/// &lt;Application x:Class="SafeKeyboard.App"
///              xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
///              xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"&gt;
/// &lt;/Application&gt;
/// </code>
/// </example>
public partial class App : Application
{
    #region Fields

    /// <summary>
    /// The application host providing dependency injection and service lifetime management.
    /// </summary>
    /// <remarks>
    /// This host is initialized in the constructor and started before the application
    /// begins processing. It is responsible for managing all registered services and
    /// their lifetimes.
    /// </remarks>
    private readonly IHost appHost;

    /// <summary>
    /// Logger instance for application-level diagnostic output.
    /// </summary>
    /// <remarks>
    /// Resolved from the dependency injection container after host initialization.
    /// Used for structured logging throughout the application lifecycle.
    /// </remarks>
    private readonly ILogger<App> logger;

    /// <summary>
    /// Service responsible for managing global keyboard hooks.
    /// </summary>
    /// <remarks>
    /// Intercepts keyboard input at the system level and provides the shutdown
    /// mechanism via configurable hotkey combinations.
    /// </remarks>
    private readonly KeyboardHookService keyboardHookService;

    /// <summary>
    /// Service responsible for creating and managing fullscreen windows across all monitors.
    /// </summary>
    /// <remarks>
    /// Creates borderless, topmost windows on each detected display device to prevent
    /// user interaction with the underlying desktop.
    /// </remarks>
    private readonly WindowManager windowManager;

    /// <summary>
    /// Flag indicating whether the application has been properly initialized.
    /// </summary>
    /// <remarks>
    /// Used to prevent cleanup operations if initialization fails.
    /// </remarks>
    private bool isInitialized;

    #endregion

    #region Properties

    /// <summary>
    /// Gets the application host providing dependency injection services.
    /// </summary>
    /// <value>
    /// An <see cref="IHost"/> instance containing the configured service provider
    /// and application services.
    /// </value>
    /// <remarks>
    /// <para>
    /// This property provides access to the dependency injection container for
    /// retrieving services. It should be used sparingly; prefer constructor injection
    /// where possible.
    /// </para>
    /// <para>
    /// <strong>Warning:</strong> Accessing this property before the constructor completes
    /// will return an uninitialized host.
    /// </para>
    /// </remarks>
    /// <example>
    /// Accessing a service from the host:
    /// <code>
    /// var myService = ((App)Application.Current).AppHost.Services.GetRequiredService&lt;IMyService&gt;();
    /// </code>
    /// </example>
    public IHost AppHost => appHost;

    #endregion

    #region Constructor

    /// <summary>
    /// Initializes a new instance of the <see cref="App"/> class.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This constructor performs the following initialization steps:
    /// <list type="number">
    /// <item><description>Configures Serilog bootstrap logger for early diagnostics</description></item>
    /// <item><description>Creates and configures the application host with DI</description></item>
    /// <item><description>Starts the host to initialize all services</description></item>
    /// <item><description>Resolves and stores references to core services</description></item>
    /// </list>
    /// </para>
    /// <para>
    /// <strong>Important:</strong> This constructor should complete quickly as it runs on
    /// the UI thread. Expensive operations should be deferred to <see cref="OnStartup"/>.
    /// </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the host fails to start or required services cannot be resolved.
    /// </exception>
    public App()
    {
        // Set explicit shutdown mode to manage lifecycle without a main window
        this.ShutdownMode = ShutdownMode.OnExplicitShutdown;

        // Configure bootstrap logger for early initialization logging
        // This provides diagnostics before the full logging infrastructure is available
        ConfigureBootstrapLogger();

        Log.Information("...... SafeKeyboard Application Initializing ......");
        Log.Information("OS: {OSVersion}, CLR: {ClrVersion}", Environment.OSVersion, Environment.Version);

        try
        {
            // Build the application host with dependency injection
            appHost = CreateApplicationHost();

            // Start the host (initializes all registered services)
            // Note: This is synchronous to ensure services are ready before UI operations
            appHost.Start();

            Log.Information("Application host started successfully");

            // Resolve core services from the DI container
            // These are stored as fields for quick access throughout the application lifecycle
            logger = appHost.Services.GetRequiredService<ILogger<App>>();
            keyboardHookService = appHost.Services.GetRequiredService<KeyboardHookService>();
            windowManager = appHost.Services.GetRequiredService<WindowManager>();

            logger.LogInformation("Core services resolved from dependency injection container");
        }
        catch (Exception ex)
        {
            // Log the fatal error and re-throw
            // The application cannot continue without these core services
            Log.Fatal(ex, "Failed to initialize application host");
            throw new InvalidOperationException("Application initialization failed. See logs for details.", ex);
        }
    }

    #endregion

    #region Application Lifecycle Overrides

    /// <summary>
    /// Raises the <see cref="Application.Startup"/> event and performs application initialization.
    /// </summary>
    /// <param name="e">
    /// A <see cref="StartupEventArgs"/> that contains the event data, including command-line arguments.
    /// </param>
    /// <remarks>
    /// <para>
    /// This method is called after the application has been constructed and before any windows
    /// are shown. It performs the following operations:
    /// <list type="number">
    /// <item><description>Registers the shutdown event handler</description></item>
    /// <item><description>Creates fullscreen windows on all detected monitors</description></item>
    /// <item><description>Installs the global keyboard hook</description></item>
    /// <item><description>Configures global exception handlers</description></item>
    /// </list>
    /// </para>
    /// <para>
    /// If any critical error occurs during startup, the application will shut down gracefully
    /// with appropriate error logging.
    /// </para>
    /// </remarks>
    /// <exception cref="Exception">
    /// Any unhandled exception during startup will cause application shutdown.
    /// </exception>
    protected override void OnStartup(StartupEventArgs e)
    {
        // Always call base implementation first to ensure proper event chain
        base.OnStartup(e);

        logger.LogInformation("Application startup initiated");

        try
        {
            // Configure global exception handlers to catch and log unhandled exceptions
            // This must be done early to capture any errors during startup
            ConfigureExceptionHandling();

            // Register the shutdown event handler
            // This allows the keyboard hook service to trigger application shutdown
            // via the configured hotkey combination
            keyboardHookService.OnShutdownRequested += OnShutdownRequested;
            logger.LogDebug("Shutdown event handler registered");

            // Create fullscreen overlay windows on all connected monitors
            // This prevents user interaction with the underlying desktop
            logger.LogInformation("Creating fullscreen windows on all monitors");
            windowManager.CreateWindowsForAllMonitors();
            logger.LogInformation("Fullscreen windows created successfully. Window count: {Count}",
                windowManager.WindowCount);

            // Install the global keyboard hook to intercept all keyboard input
            // This hook runs on a separate thread and communicates via events
            logger.LogInformation("Installing global keyboard hook");
            keyboardHookService.InstallHook();
            logger.LogInformation("Global keyboard hook installed successfully");

            // Mark initialization as complete
            isInitialized = true;

            logger.LogInformation("✓ Application startup completed successfully");
            logger.LogInformation("Press the configured hotkey combination to shut down");
        }
        catch (Exception ex)
        {
            // Log the critical error with full exception details
            logger.LogCritical(ex, "✗ Critical error during application startup: {Message}", ex.Message);

            // Show user-friendly error message before shutting down
            MessageBox.Show(
                $"""
                    A critical error occurred during startup:

                    { ex.Message}

                    The application will now close.
                    Please check the log file for details.
                """,
                "Startup Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error) ;

            // Shutdown the application gracefully
            // This will trigger OnExit for cleanup
            Shutdown(1); // Exit code 1 indicates error
        }
    }

    /// <summary>
    /// Raises the <see cref="Application.Exit"/> event and performs application cleanup.
    /// </summary>
    /// <param name="e">
    /// An <see cref="ExitEventArgs"/> that contains the event data, including the exit code.
    /// </param>
    /// <remarks>
    /// <para>
    /// This method is called when the application is shutting down. It performs cleanup
    /// operations in the following order:
    /// <list type="number">
    /// <item><description>Uninstalls the global keyboard hook</description></item>
    /// <item><description>Closes all managed windows</description></item>
    /// <item><description>Stops the application host</description></item>
    /// <item><description>Flushes and closes all log outputs</description></item>
    /// </list>
    /// </para>
    /// <para>
    /// <strong>Important:</strong> This method must be async void because it overrides
    /// a non-async base method. Exceptions are caught and logged to prevent shutdown failures.
    /// </para>
    /// </remarks>
    protected override async void OnExit(ExitEventArgs e)
    {
        logger.LogInformation("Application exit initiated with code: {ExitCode}", e.ApplicationExitCode);

        try
        {
            // Only perform cleanup if initialization completed successfully
            if (isInitialized)
            {
                // Uninstall keyboard hook first to stop capturing input
                if (keyboardHookService != null)
                {
                    logger.LogDebug("Uninstalling keyboard hook");
                    keyboardHookService.OnShutdownRequested -= OnShutdownRequested;
                    keyboardHookService.UninstallHook();
                    logger.LogInformation("Keyboard hook uninstalled");
                }

                // Close all fullscreen windows
                if (windowManager != null)
                {
                    logger.LogDebug("Closing all windows");
                    windowManager.CloseAllWindows();
                    logger.LogInformation("All windows closed");
                }
            }

            // Stop the application host and dispose of all services
            // Timeout ensures we don't hang on shutdown
            if (appHost != null)
            {
                logger.LogDebug("Stopping application host");
                await appHost.StopAsync(TimeSpan.FromSeconds(5));
                appHost.Dispose();
                logger.LogInformation("Application host stopped and disposed");
            }

            logger.LogInformation("✓ Application shutdown completed successfully");
        }
        catch (Exception ex)
        {
            // Log any errors during shutdown, but don't prevent exit
            logger?.LogError(ex, "Error during application shutdown: {Message}", ex.Message);
        }
        finally
        {
            // Always flush logs to ensure all messages are written
            Log.Information("...... SafeKeyboard Application Stopped ......");
            Log.CloseAndFlush();
        }

        // Call base implementation last to complete the exit process
        base.OnExit(e);
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Configures the Serilog bootstrap logger for early application diagnostics.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The bootstrap logger is a temporary logger used during application initialization
    /// before the full logging infrastructure is configured. It provides basic file and
    /// debug output for troubleshooting startup issues.
    /// </para>
    /// <para>
    /// This logger will be replaced by the full Serilog configuration when the application
    /// host is created.
    /// </para>
    /// <para>
    /// <strong>Note:</strong> The log level is set to Debug to capture all initialization
    /// messages. This can be adjusted for production builds.
    /// </para>
    /// </remarks>
    private static void ConfigureBootstrapLogger()
    {
        // Ensure logs directory exists
        var logsDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");
        Directory.CreateDirectory(logsDirectory);

        // Create bootstrap logger with basic configuration
        Log.Logger = new LoggerConfiguration()
            // Set minimum log level for the bootstrap phase
            .MinimumLevel.Debug()
            // Override Microsoft and System namespaces to reduce noise
            .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
            .MinimumLevel.Override("System", LogEventLevel.Warning)
            // Enrich with contextual information
            .Enrich.FromLogContext()
            .Enrich.WithThreadId()
            .Enrich.WithProcessId()
            // Write to Debug output for development diagnostics
            .WriteTo.Debug(
                outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
            // Write to rolling file for persistent logging
            .WriteTo.File(
                path: Path.Combine(logsDirectory, "app-bootstrap-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 7,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] [{ThreadId}] {Message:lj}{NewLine}{Exception}",
                shared: false) // Shared = false for better performance
            .CreateBootstrapLogger(); // Use bootstrap logger (not CreateLogger)

        Log.Debug("Bootstrap logger configured successfully");
    }

    /// <summary>
    /// Creates and configures the application host with dependency injection and services.
    /// </summary>
    /// <returns>
    /// A configured and built <see cref="IHost"/> instance ready to be started.
    /// </returns>
    /// <remarks>
    /// <para>
    /// This method creates the application host with the following configuration:
    /// <list type="bullet">
    /// <item><description>Serilog as the logging provider</description></item>
    /// <item><description>Dependency injection for all application services</description></item>
    /// <item><description>Configuration from appsettings.json (if present)</description></item>
    /// </list>
    /// </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the host cannot be built or configured.
    /// </exception>
    private static IHost CreateApplicationHost()
    {
        Log.Debug("Creating application host");

        return Host.CreateDefaultBuilder()
            // Integrate Serilog as the logging provider
            // This replaces the default Microsoft.Extensions.Logging with Serilog
            .UseSerilog((context, services, configuration) =>
            {
                // Configure Serilog with full production settings
                configuration
                    .MinimumLevel.Debug()
                    .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
                    .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
                    .MinimumLevel.Override("System", LogEventLevel.Warning)
                    .Enrich.FromLogContext()
                    .Enrich.WithMachineName()
                    .Enrich.WithThreadId()
                    .Enrich.WithProcessId()
                    .Enrich.WithProcessName()
                    .Enrich.WithProperty("Application", "SafeKeyboard")
                    // Debug sink for development
                    .WriteTo.Debug(
                        outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {SourceContext}{NewLine}    {Message:lj}{NewLine}{Exception}")
                    // File sink with async wrapper for performance
                    .WriteTo.Async(a => a.File(
                        path: Path.Combine("logs", "app-logs-.log"),
                        rollingInterval: RollingInterval.Day,
                        retainedFileCountLimit: 30,
                        rollOnFileSizeLimit: true,
                        fileSizeLimitBytes: 10 * 1024 * 1024, // 10 MB
                        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] [{SourceContext}] [{ThreadId}] {Message:lj}{NewLine}{Exception}",
                        shared: false));

                Log.Debug("Serilog production logger configured");
            })
            // Register application services in the DI container
            .ConfigureServices((context, services) =>
            {
                Log.Debug("Configuring application services");

                // Register WindowManager as singleton (one instance for application lifetime)
                // Singleton is appropriate because this service maintains state (list of windows)
                services.AddSingleton<WindowManager>();

                // Register KeyboardHookService as singleton
                // Singleton is required because the keyboard hook must be maintained
                // throughout the application lifetime
                services.AddSingleton<KeyboardHookService>();

                Log.Debug("Application services registered");
            })
            // Build the host (creates the service provider and initializes services)
            .Build();
    }

    /// <summary>
    /// Configures global exception handlers for unhandled exceptions across all threads.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This method sets up exception handlers for:
    /// <list type="bullet">
    /// <item><description>UI thread exceptions (DispatcherUnhandledException)</description></item>
    /// <item><description>Background thread exceptions (AppDomain.UnhandledException)</description></item>
    /// <item><description>Task exceptions (TaskScheduler.UnobservedTaskException)</description></item>
    /// </list>
    /// </para>
    /// <para>
    /// All exceptions are logged before the application decides whether to continue or terminate.
    /// </para>
    /// </remarks>
    private void ConfigureExceptionHandling()
    {
        // Handle exceptions from the UI thread (dispatcher)
        DispatcherUnhandledException += (sender, args) =>
        {
            logger.LogCritical(args.Exception,
                "Unhandled UI thread exception: {Message}",
                args.Exception.Message);

            // Show user-friendly error dialog
            MessageBox.Show(
                $"""
                    An unexpected error occurred:
                
                    {args.Exception.Message}
                    
                    The application will attempt to continue.
                    Please check the log file for details.
                """,
                "Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error) ;

            // Mark as handled to prevent application crash
            // Consider changing this to false in production if the error is critical
            args.Handled = true;
        };

        // Handle exceptions from background threads
        AppDomain.CurrentDomain.UnhandledException += (sender, args) =>
        {
            var exception = args.ExceptionObject as Exception;
            logger.LogCritical(exception,
                "Unhandled AppDomain exception. IsTerminating: {IsTerminating}",
                args.IsTerminating);

            // If the runtime is terminating, flush logs immediately
            if (args.IsTerminating)
            {
                Log.CloseAndFlush();
            }
        };

        // Handle exceptions from async/await operations that weren't observed
        TaskScheduler.UnobservedTaskException += (sender, args) =>
        {
            logger.LogError(args.Exception,
                "Unobserved task exception: {Message}",
                args.Exception.Message);

            // Mark as observed to prevent app crash
            args.SetObserved();
        };

        logger.LogDebug("Global exception handlers configured");
    }

    #endregion

    #region Event Handlers

    /// <summary>
    /// Handles the shutdown request event from the keyboard hook service.
    /// </summary>
    /// <param name="sender">
    /// The event source, typically the <see cref="KeyboardHookService"/> instance.
    /// </param>
    /// <param name="e">
    /// An <see cref="EventArgs"/> containing the event data.
    /// </param>
    /// <remarks>
    /// <para>
    /// This method is invoked when the user presses the configured shutdown hotkey combination.
    /// It initiates a graceful application shutdown.
    /// </para>
    /// <para>
    /// <strong>Thread Safety:</strong> This method may be called from a background thread
    /// (the keyboard hook thread). The <see cref="Shutdown()"/> method is thread-safe and
    /// will marshal the shutdown to the UI thread automatically.
    /// </para>
    /// </remarks>
    private void OnShutdownRequested(object? sender, EventArgs e)
    {
        logger.LogInformation("Shutdown requested via keyboard hotkey");

        // Shutdown() is thread-safe and will marshal to the UI thread if needed
        Shutdown();
    }

    #endregion
}