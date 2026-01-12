namespace GitBridge.Core.Abstractions;

/// <summary>
/// Service for managing application auto-start functionality.
/// </summary>
public interface IAutoStartService
{
    /// <summary>
    /// Gets whether auto-start is currently enabled.
    /// </summary>
    bool IsEnabled { get; }

    /// <summary>
    /// Gets whether auto-start is supported on the current platform.
    /// </summary>
    bool IsSupported { get; }

    /// <summary>
    /// Enables auto-start for the application.
    /// </summary>
    /// <param name="startMinimized">Whether to start minimized.</param>
    /// <returns>True if successful.</returns>
    Task<bool> EnableAsync(bool startMinimized = false);

    /// <summary>
    /// Disables auto-start for the application.
    /// </summary>
    /// <returns>True if successful.</returns>
    Task<bool> DisableAsync();

    /// <summary>
    /// Gets whether the application was started via auto-start.
    /// </summary>
    bool WasAutoStarted { get; }
}
