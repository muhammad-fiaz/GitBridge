using System;

namespace GitBridge.Core.Models;

/// <summary>
/// Notification settings for the application.
/// </summary>
public class NotificationSettings
{
    /// <summary>
    /// Enable or disable all notifications.
    /// </summary>
    public bool EnableNotifications { get; set; } = true;

    /// <summary>
    /// Enable sound alerts for notifications.
    /// </summary>
    public bool EnableSoundAlerts { get; set; } = true;

    /// <summary>
    /// Sound volume (0.0 to 1.0).
    /// </summary>
    public double SoundVolume { get; set; } = 0.7;

    /// <summary>
    /// Notify on migration completion.
    /// </summary>
    public bool NotifyOnMigrationComplete { get; set; } = true;

    /// <summary>
    /// Notify on migration failure.
    /// </summary>
    public bool NotifyOnMigrationFailed { get; set; } = true;

    /// <summary>
    /// Notify when updates are available.
    /// </summary>
    public bool NotifyOnUpdateAvailable { get; set; } = true;

    /// <summary>
    /// Auto-check for updates on startup.
    /// </summary>
    public bool AutoCheckUpdates { get; set; } = true;

    /// <summary>
    /// Update check interval in hours.
    /// </summary>
    public int UpdateCheckIntervalHours { get; set; } = 24;

    /// <summary>
    /// Last update check time.
    /// </summary>
    public DateTimeOffset? LastUpdateCheck { get; set; }
}
