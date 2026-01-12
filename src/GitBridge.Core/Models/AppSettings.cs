using GitBridge.Core.Abstractions;

namespace GitBridge.Core.Models;

/// <summary>
/// Represents application settings.
/// </summary>
public sealed class AppSettings
{
    /// <summary>
    /// Gets or sets the unique identifier.
    /// </summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    #region Appearance Settings

    /// <summary>
    /// Gets or sets the UI theme (Light, Dark, System).
    /// </summary>
    public string Theme { get; set; } = "System";

    #endregion

    #region Provider Settings

    /// <summary>
    /// Gets or sets the default source provider ID.
    /// </summary>
    public Guid? DefaultSourceProviderId { get; set; }

    /// <summary>
    /// Gets or sets the default destination provider ID.
    /// </summary>
    public Guid? DefaultDestinationProviderId { get; set; }

    #endregion

    #region Directory Settings

    /// <summary>
    /// Gets or sets the default temporary directory for clone operations.
    /// </summary>
    public string? DefaultTempDirectory { get; set; }

    /// <summary>
    /// Gets or sets the default cache directory.
    /// </summary>
    public string? DefaultCacheDirectory { get; set; }

    /// <summary>
    /// Gets or sets the default log directory.
    /// </summary>
    public string? DefaultLogDirectory { get; set; }

    /// <summary>
    /// Gets or sets the default data directory.
    /// </summary>
    public string? DefaultDataDirectory { get; set; }

    #endregion

    #region Window Settings

    /// <summary>
    /// Gets or sets the main window width.
    /// </summary>
    public double WindowWidth { get; set; } = 1200;

    /// <summary>
    /// Gets or sets the main window height.
    /// </summary>
    public double WindowHeight { get; set; } = 800;

    /// <summary>
    /// Gets or sets the main window X position.
    /// </summary>
    public double? WindowX { get; set; }

    /// <summary>
    /// Gets or sets the main window Y position.
    /// </summary>
    public double? WindowY { get; set; }

    /// <summary>
    /// Gets or sets whether the main window is maximized.
    /// </summary>
    public bool IsMaximized { get; set; }

    #endregion

    #region Migration Settings

    /// <summary>
    /// Gets or sets whether to show detailed Git output.
    /// </summary>
    public bool ShowDetailedGitOutput { get; set; }

    /// <summary>
    /// Gets or sets whether to confirm before migration.
    /// </summary>
    public bool ConfirmBeforeMigration { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to auto-cleanup temp directories.
    /// </summary>
    public bool AutoCleanupTempDirectories { get; set; } = true;

    /// <summary>
    /// Gets or sets the maximum number of concurrent migrations.
    /// </summary>
    public int MaxConcurrentMigrations { get; set; } = 3;

    /// <summary>
    /// Gets or sets the maximum number of history entries to keep.
    /// </summary>
    public int MaxHistoryEntries { get; set; } = 1000;

    /// <summary>
    /// Gets or sets whether to skip projects without Git initialization.
    /// </summary>
    public bool AutoSkipNonGitProjects { get; set; }

    /// <summary>
    /// Gets or sets whether to show warnings for non-Git projects.
    /// </summary>
    public bool ShowNonGitProjectWarnings { get; set; } = true;

    #endregion

    #region Logging Settings

    /// <summary>
    /// Gets or sets the application log level.
    /// </summary>
    public AppLogLevel LogLevel { get; set; } = AppLogLevel.Information;

    /// <summary>
    /// Gets or sets whether file logging is enabled.
    /// </summary>
    public bool EnableFileLogging { get; set; } = true;

    /// <summary>
    /// Gets or sets whether console logging is enabled.
    /// </summary>
    public bool EnableConsoleLogging { get; set; } = true;

    /// <summary>
    /// Gets or sets the maximum log file size in MB.
    /// </summary>
    public int MaxLogFileSizeMb { get; set; } = 10;

    /// <summary>
    /// Gets or sets the number of days to retain log files.
    /// </summary>
    public int LogRetentionDays { get; set; } = 30;

    #endregion

    #region System Tray Settings

    /// <summary>
    /// Gets or sets whether the system tray icon is enabled.
    /// </summary>
    public bool EnableTrayIcon { get; set; }

    /// <summary>
    /// Gets or sets whether to minimize to system tray.
    /// </summary>
    public bool MinimizeToTray { get; set; }

    /// <summary>
    /// Gets or sets whether to close to system tray.
    /// </summary>
    public bool CloseToTray { get; set; }

    /// <summary>
    /// Gets or sets whether to show tray notifications.
    /// </summary>
    public bool ShowTrayNotifications { get; set; } = true;

    #endregion

    #region Auto-Start Settings

    /// <summary>
    /// Gets or sets whether auto-start is enabled.
    /// </summary>
    public bool EnableAutoStart { get; set; }

    /// <summary>
    /// Gets or sets whether to start minimized when auto-started.
    /// </summary>
    public bool StartMinimized { get; set; }

    #endregion

    #region Update Settings

    /// <summary>
    /// Gets or sets whether to check for updates automatically.
    /// </summary>
    public bool CheckForUpdatesAutomatically { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to check for pre-release updates.
    /// </summary>
    public bool CheckForPreReleaseUpdates { get; set; }

    #endregion

    #region Metadata

    /// <summary>
    /// Gets or sets when these settings were last modified.
    /// </summary>
    public DateTimeOffset ModifiedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// Gets or sets the first launch date.
    /// </summary>
    public DateTimeOffset? FirstLaunchDate { get; set; }

    /// <summary>
    /// Gets or sets the last launch date.
    /// </summary>
    public DateTimeOffset? LastLaunchDate { get; set; }

    /// <summary>
    /// Gets or sets the application launch count.
    /// </summary>
    public int LaunchCount { get; set; }

    #endregion
}
