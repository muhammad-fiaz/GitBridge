using GitBridge.Core.Abstractions;
using Microsoft.Extensions.Logging;

namespace GitBridge.Core.Services;

/// <summary>
/// Service for managing application logging configuration.
/// </summary>
public class LoggingService : ILoggingService
{
    private readonly ILoggerFactory _loggerFactory;
    private readonly ILogger<LoggingService> _logger;
    private AppLogLevel _currentLogLevel = AppLogLevel.Information;
    private string _logDirectory;
    private bool _isFileLoggingEnabled = true;
    private string _currentLogFile;
    private StreamWriter? _fileWriter;
    private readonly object _lock = new();

    public LoggingService(ILoggerFactory loggerFactory)
    {
        _loggerFactory = loggerFactory ?? throw new ArgumentNullException(nameof(loggerFactory));
        _logger = loggerFactory.CreateLogger<LoggingService>();

        // Set default log directory
        _logDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GitBridge",
            "logs");

        EnsureLogDirectoryExists();
        _currentLogFile = GetNewLogFileName();
    }

    /// <inheritdoc />
    public AppLogLevel CurrentLogLevel => _currentLogLevel;

    /// <inheritdoc />
    public string LogDirectory => _logDirectory;

    /// <inheritdoc />
    public string CurrentLogFile => _currentLogFile;

    /// <inheritdoc />
    public bool IsFileLoggingEnabled => _isFileLoggingEnabled;

    /// <inheritdoc />
    public void SetLogLevel(AppLogLevel level)
    {
        _currentLogLevel = level;
        _logger.LogInformation("Log level changed to {LogLevel}", level);
    }

    /// <inheritdoc />
    public void SetLogDirectory(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("Log directory path cannot be null or empty.", nameof(path));
        }

        lock (_lock)
        {
            _logDirectory = path;
            EnsureLogDirectoryExists();
            _currentLogFile = GetNewLogFileName();

            // Close existing writer and create new one
            CloseFileWriter();
        }

        _logger.LogInformation("Log directory changed to {LogDirectory}", path);
    }

    /// <inheritdoc />
    public void SetFileLoggingEnabled(bool enabled)
    {
        lock (_lock)
        {
            _isFileLoggingEnabled = enabled;

            if (!enabled)
            {
                CloseFileWriter();
            }
        }

        _logger.LogInformation("File logging {Status}", enabled ? "enabled" : "disabled");
    }

    /// <inheritdoc />
    public string[] GetLogFiles()
    {
        if (!Directory.Exists(_logDirectory))
        {
            return [];
        }

        return Directory.GetFiles(_logDirectory, "*.log")
            .OrderByDescending(f => File.GetLastWriteTime(f))
            .ToArray();
    }

    /// <inheritdoc />
    public int ClearOldLogs(int daysToKeep = 7)
    {
        if (!Directory.Exists(_logDirectory))
        {
            return 0;
        }

        var cutoffDate = DateTime.Now.AddDays(-daysToKeep);
        var deletedCount = 0;

        foreach (var file in Directory.GetFiles(_logDirectory, "*.log"))
        {
            try
            {
                var fileInfo = new FileInfo(file);
                if (fileInfo.LastWriteTime < cutoffDate && file != _currentLogFile)
                {
                    File.Delete(file);
                    deletedCount++;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to delete log file {File}", file);
            }
        }

        _logger.LogInformation("Cleared {Count} old log files", deletedCount);
        return deletedCount;
    }

    /// <inheritdoc />
    public long GetLogFilesSize()
    {
        if (!Directory.Exists(_logDirectory))
        {
            return 0;
        }

        return Directory.GetFiles(_logDirectory, "*.log")
            .Sum(f => new FileInfo(f).Length);
    }

    /// <summary>
    /// Writes a log entry to the file.
    /// </summary>
    /// <param name="level">The log level.</param>
    /// <param name="message">The log message.</param>
    /// <param name="exception">Optional exception.</param>
    public void WriteToFile(AppLogLevel level, string message, Exception? exception = null)
    {
        if (!_isFileLoggingEnabled || level < _currentLogLevel)
        {
            return;
        }

        lock (_lock)
        {
            try
            {
                EnsureFileWriter();
                var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
                var logEntry = $"[{timestamp}] [{level}] {message}";

                if (exception != null)
                {
                    logEntry += $"\n{exception}";
                }

                _fileWriter?.WriteLine(logEntry);
                _fileWriter?.Flush();
            }
            catch (Exception ex)
            {
                // Don't log to file if file logging fails - avoid infinite loop
                Console.Error.WriteLine($"Failed to write to log file: {ex.Message}");
            }
        }
    }

    private void EnsureLogDirectoryExists()
    {
        if (!Directory.Exists(_logDirectory))
        {
            Directory.CreateDirectory(_logDirectory);
        }
    }

    private string GetNewLogFileName()
    {
        var timestamp = DateTime.Now.ToString("yyyy-MM-dd");
        return Path.Combine(_logDirectory, $"gitbridge-{timestamp}.log");
    }

    private void EnsureFileWriter()
    {
        if (_fileWriter == null)
        {
            var file = new FileStream(_currentLogFile, FileMode.Append, FileAccess.Write, FileShare.Read);
            _fileWriter = new StreamWriter(file) { AutoFlush = true };
        }
    }

    private void CloseFileWriter()
    {
        _fileWriter?.Dispose();
        _fileWriter = null;
    }

    /// <summary>
    /// Converts AppLogLevel to Microsoft.Extensions.Logging.LogLevel.
    /// </summary>
    public static LogLevel ToMicrosoftLogLevel(AppLogLevel level)
    {
        return level switch
        {
            AppLogLevel.Trace => LogLevel.Trace,
            AppLogLevel.Debug => LogLevel.Debug,
            AppLogLevel.Information => LogLevel.Information,
            AppLogLevel.Warning => LogLevel.Warning,
            AppLogLevel.Error => LogLevel.Error,
            AppLogLevel.Critical => LogLevel.Critical,
            AppLogLevel.None => LogLevel.None,
            _ => LogLevel.Information
        };
    }

    /// <summary>
    /// Converts Microsoft.Extensions.Logging.LogLevel to AppLogLevel.
    /// </summary>
    public static AppLogLevel FromMicrosoftLogLevel(LogLevel level)
    {
        return level switch
        {
            LogLevel.Trace => AppLogLevel.Trace,
            LogLevel.Debug => AppLogLevel.Debug,
            LogLevel.Information => AppLogLevel.Information,
            LogLevel.Warning => AppLogLevel.Warning,
            LogLevel.Error => AppLogLevel.Error,
            LogLevel.Critical => AppLogLevel.Critical,
            LogLevel.None => AppLogLevel.None,
            _ => AppLogLevel.Information
        };
    }
}
