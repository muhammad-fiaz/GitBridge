namespace GitBridge.Core.Abstractions;

/// <summary>
/// Service for managing application paths and directories.
/// </summary>
public interface IAppPathService
{
    /// <summary>
    /// Gets the application identifier.
    /// </summary>
    string AppId { get; }

    /// <summary>
    /// Gets the application data directory.
    /// </summary>
    string AppDataDirectory { get; }

    /// <summary>
    /// Gets or sets the cache directory.
    /// </summary>
    string CacheDirectory { get; set; }

    /// <summary>
    /// Gets or sets the temporary directory for migrations.
    /// </summary>
    string TempDirectory { get; set; }

    /// <summary>
    /// Gets or sets the log directory.
    /// </summary>
    string LogDirectory { get; set; }

    /// <summary>
    /// Gets or sets the configuration directory.
    /// </summary>
    string ConfigDirectory { get; set; }

    /// <summary>
    /// Gets the database file path.
    /// </summary>
    string DatabasePath { get; }

    /// <summary>
    /// Gets the application configuration file path.
    /// </summary>
    string ConfigFilePath { get; }

    /// <summary>
    /// Ensures all required directories exist.
    /// </summary>
    void EnsureDirectoriesExist();

    /// <summary>
    /// Resets all paths to their default values.
    /// </summary>
    void ResetToDefaults();

    /// <summary>
    /// Clears the cache directory.
    /// </summary>
    /// <returns>Number of files deleted.</returns>
    int ClearCache();

    /// <summary>
    /// Clears the temp directory.
    /// </summary>
    /// <returns>Number of files deleted.</returns>
    int ClearTemp();

    /// <summary>
    /// Gets the size of a directory in bytes.
    /// </summary>
    /// <param name="directoryPath">The directory path.</param>
    /// <returns>Size in bytes.</returns>
    long GetDirectorySize(string directoryPath);
}
