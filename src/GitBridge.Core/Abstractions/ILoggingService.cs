namespace GitBridge.Core.Abstractions;

/// <summary>
/// Represents the logging level.
/// </summary>
public enum AppLogLevel
{
    /// <summary>Trace level logging (most verbose).</summary>
    Trace = 0,
    /// <summary>Debug level logging.</summary>
    Debug = 1,
    /// <summary>Information level logging.</summary>
    Information = 2,
    /// <summary>Warning level logging.</summary>
    Warning = 3,
    /// <summary>Error level logging.</summary>
    Error = 4,
    /// <summary>Critical level logging.</summary>
    Critical = 5,
    /// <summary>No logging.</summary>
    None = 6
}

/// <summary>
/// Service for managing application logging configuration.
/// </summary>
public interface ILoggingService
{
    /// <summary>
    /// Gets the current log level.
    /// </summary>
    AppLogLevel CurrentLogLevel { get; }

    /// <summary>
    /// Gets the current log directory path.
    /// </summary>
    string LogDirectory { get; }

    /// <summary>
    /// Gets the current log file path.
    /// </summary>
    string CurrentLogFile { get; }

    /// <summary>
    /// Gets whether file logging is enabled.
    /// </summary>
    bool IsFileLoggingEnabled { get; }

    /// <summary>
    /// Sets the minimum log level.
    /// </summary>
    /// <param name="level">The minimum log level.</param>
    void SetLogLevel(AppLogLevel level);

    /// <summary>
    /// Sets the log directory path.
    /// </summary>
    /// <param name="path">The directory path for log files.</param>
    void SetLogDirectory(string path);

    /// <summary>
    /// Enables or disables file logging.
    /// </summary>
    /// <param name="enabled">Whether file logging should be enabled.</param>
    void SetFileLoggingEnabled(bool enabled);

    /// <summary>
    /// Gets log files in the log directory.
    /// </summary>
    /// <returns>Array of log file paths.</returns>
    string[] GetLogFiles();

    /// <summary>
    /// Clears old log files, keeping only the most recent ones.
    /// </summary>
    /// <param name="daysToKeep">Number of days of logs to keep.</param>
    /// <returns>Number of files deleted.</returns>
    int ClearOldLogs(int daysToKeep = 7);

    /// <summary>
    /// Gets the total size of all log files in bytes.
    /// </summary>
    /// <returns>Total size in bytes.</returns>
    long GetLogFilesSize();
}
