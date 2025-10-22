# SafeKeyboard

SafeKeyboard is a lightweight, robust Windows WPF application designed to create a secure, non-interactive desktop session. It effectively blocks all keyboard input and hides the desktop across all connected monitors, making it ideal for kiosk environments, public terminals, or situations requiring controlled user access.

The application is built on modern .NET, showcasing best practices in software architecture, including dependency injection, testability, and structured logging.

## Features

- **Global Keyboard Interception:** Blocks all keyboard input at the system level with proper exception handling and thread safety, including key combinations like `Alt+Tab`, `Ctrl+Shift+Esc`, and the `Windows` key.
- **Secure Shutdown Hotkey:** The only allowed key combination is `Ctrl+Alt+F4`, which triggers a graceful application shutdown with comprehensive cleanup and resource disposal.
- **Multi-Monitor Support:** Automatically detects all connected displays and creates seamless, black, topmost windows with proper resource management and lifecycle handling.
- **Robust and Resilient:** Built with comprehensive error handling, structured logging, and proper disposal patterns to ensure stability in production environments.
- **Thread-Safe Architecture:** Implements proper locking and WPF dispatcher marshaling for reliable multi-threaded operation across all components.
- **Clean Architecture:** Demonstrates excellent separation of concerns with dependency injection and testable design patterns.
- **Testable Native Code:** Includes a full suite of unit tests for the Windows API interop layer with proper mocking strategies and WPF context management.

## Technology Stack

- **Framework:** .NET 9 (WPF)
- **Dependency Injection:** `Microsoft.Extensions.Hosting` v9.0.10
- **Logging:** `Serilog` v9.0.0 with enrichers and sinks
- **Unit Testing:** `NUnit` v4.4.0 & `Moq` v4.20.72
- **Additional Dependencies:** WindowsAPICodePack v8.0.11

## Development Practices

- **Modern C# Features:** Utilizes .NET 9 features including nullable reference types and implicit usings for enhanced code safety and readability
- **Comprehensive Error Handling:** Implements proper exception handling at all levels with graceful degradation and user-friendly error messages
- **Structured Logging:** Uses Serilog with enrichment for detailed diagnostics, troubleshooting, and audit trails
- **Resource Management:** Proper implementation of IDisposable pattern with finalizers for native resources and GC handle cleanup
- **Thread Safety:** Carefully designed concurrent access patterns for shared state with proper locking mechanisms
- **Input Validation:** Comprehensive parameter validation with appropriate exception types and meaningful error messages
- **Documentation:** Extensive XML documentation on all public APIs with usage examples and technical details

## Architecture

The solution follows a clean, service-oriented architecture, with responsibilities divided into distinct components:

- **`App.xaml.cs` (WPF Application):** The main application entry point. It operates as a "faceless" or service-like application by setting `ShutdownMode` to `OnExplicitShutdown` and not defining a startup window. It is responsible for initializing the application host, managing the lifecycle of all services, and handling global exceptions.
- **`WindowManager.cs`:** Responsible for detecting all system monitors and creating/managing the black fullscreen windows. It uses P/Invoke calls to get monitor information and position the windows.
- **`KeyboardHookService.cs`:** Implements the low-level global keyboard hook (`WH_KEYBOARD_LL`). It intercepts all keystrokes, suppresses them, and listens for the specific `Ctrl+Alt+F4` shutdown combination.
- **`NativeInterop.cs`:** A static class that centralizes all P/Invoke (Platform Invocation) calls to the native Windows User32 and Kernel32 APIs. This isolates unsafe native code and provides a clear boundary.
- **`SafeKeyboard.Tests`:** A separate NUnit project containing comprehensive unit tests. It features a robust testing strategy that includes mocking the native Windows API via an `INativeInterop` interface and managing a global WPF `Application` context (`GlobalWpfContext.cs`) to enable stable, thread-safe testing of UI-related components.

## Getting Started

### Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- Visual Studio 2022 or another .NET-capable IDE

### Building and Running

1.  **Clone the repository:**
    ```bash
    git clone https://github.com/ahmadmdabit/SafeKeyboard.git
    cd SafeKeyboard
    ```

2.  **Restore dependencies:**
    ```bash
    dotnet restore
    ```

3.  **Run the application:**
    ```bash
    dotnet run --project SafeKeyboard/SafeKeyboard.csproj
    ```

The application will start, and all screens will turn black. To exit, press **`Ctrl+Alt+F4`**.

## Testing

The solution includes a comprehensive test suite (`SafeKeyboard.Tests`) that provides excellent coverage for the application's logic, including the tricky native interop and UI-related components.

### Testing Strategy

- **Unit Tests:** Core business logic, such as the `KeyboardHookService` and `WindowManager`, is tested in isolation.
- **Mocking:** Dependencies, including the `ILogger` and the native Windows API, are mocked using `Moq` and a custom `INativeInterop` wrapper. This allows for testing logic without actual native calls.
- **WPF UI Testing:** A custom test framework using a global `[SetUpFixture]` creates a single, shared WPF `Application` context for all tests. This allows for testing UI components and dispatcher-related logic (like `WindowManager`) in a stable, thread-safe manner, which is a common challenge in testing WPF applications.

### Running Tests

To run the full suite of tests, execute the following command in the root directory:


```bash
# Run all tests
dotnet test

# Run with coverage
dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=opencover

# Run specific test class
dotnet test --filter "FullyQualifiedName~WindowManagerConstructorTests"

# Run with verbose output
dotnet test --logger "console;verbosity=detailed"
```

## License

This project is licensed under the **MIT License**. See the [LICENSE.txt](LICENSE.txt) file for details.
