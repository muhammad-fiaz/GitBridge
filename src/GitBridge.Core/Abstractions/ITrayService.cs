namespace GitBridge.Core.Abstractions;

/// <summary>
/// Service for managing system tray functionality.
/// </summary>
public interface ITrayService
{
    /// <summary>
    /// Gets whether the tray icon is currently visible.
    /// </summary>
    bool IsVisible { get; }

    /// <summary>
    /// Gets or sets whether the application should minimize to tray.
    /// </summary>
    bool MinimizeToTray { get; set; }

    /// <summary>
    /// Gets or sets whether to show notifications in the tray.
    /// </summary>
    bool ShowNotifications { get; set; }

    /// <summary>
    /// Shows the tray icon.
    /// </summary>
    void Show();

    /// <summary>
    /// Hides the tray icon.
    /// </summary>
    void Hide();

    /// <summary>
    /// Shows a notification balloon.
    /// </summary>
    /// <param name="title">The notification title.</param>
    /// <param name="message">The notification message.</param>
    /// <param name="icon">The notification icon type.</param>
    void ShowNotification(string title, string message, TrayNotificationIcon icon = TrayNotificationIcon.Info);

    /// <summary>
    /// Updates the tray icon tooltip text.
    /// </summary>
    /// <param name="tooltip">The tooltip text.</param>
    void SetTooltip(string tooltip);

    /// <summary>
    /// Event raised when the tray icon is clicked.
    /// </summary>
    event EventHandler? TrayIconClicked;

    /// <summary>
    /// Event raised when the tray icon is double-clicked.
    /// </summary>
    event EventHandler? TrayIconDoubleClicked;

    /// <summary>
    /// Disposes the tray service resources.
    /// </summary>
    void Dispose();
}

/// <summary>
/// Notification icon types for tray notifications.
/// </summary>
public enum TrayNotificationIcon
{
    /// <summary>
    /// No icon.
    /// </summary>
    None,

    /// <summary>
    /// Information icon.
    /// </summary>
    Info,

    /// <summary>
    /// Warning icon.
    /// </summary>
    Warning,

    /// <summary>
    /// Error icon.
    /// </summary>
    Error,

    /// <summary>
    /// Success icon.
    /// </summary>
    Success
}
